using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{

    /// <summary>
    /// Kaamo Club storage UI (2026-12-09, build #308, Jesse: once
    /// the Kaamo Club is the player's own station, anything stored
    /// there stays until taken back, GoF2-style).
    ///
    /// A standalone canvas — GarageUI.cs is NOT edited (build #307
    /// owns it). A STORAGE button appears at the bottom-left of the
    /// screen while the garage is open at the Kaamo Club (town
    /// KaamoJackpot, Kaamo world, club awarded); the garage's own
    /// buttons all live in the right-half main panel, and the HUD is
    /// hidden while the garage is open, so the bottom-left corner is
    /// clear. Tapping it opens the storage panel: every storable item
    /// with a STORE button, every stored item with a TAKE button.
    /// The panel rebuilds after each store/take. Stored items are
    /// never auto-sold or lost (KaamoClubStorage).
    ///
    /// The button only appears once the club is owned: before the
    /// award the Kaamo Club is a normal station with no storage, and
    /// the button's appearance is itself the visible mark that the
    /// station is now the player's (alongside the radar's
    /// "Kaamo Club (Yours)" label).
    /// </summary>
    public class KaamoClubStorageUI : MonoBehaviour
    {
        private static KaamoClubStorageUI s_instance;

        private Canvas canvas;
        private GameObject storageButtonGO;
        private GameObject panelGO;
        private Transform contentRoot;
        private ScrollRect contentScroll;
        private Font font;
        // Build #358 (Jesse): Storage follows the hangar-wide
        // category paging — a full-height category list, then
        // one section per page with Back / Forward (wrapping).
        private Text categoryPageTitle;
        // Build #362: owned / pirates-present toggle row.
        private Text titleText;
        private Text subtitleText;
        private Text toggleStateText;
        private Text toggleButtonText;
        private bool categoryListOpen = true;
        private int categoryPageIndex;
        // Build #417 (Jesse): hangar subcategories inside each
        // storage category, plus a quantity selector driving
        // every TAKE / STORE button.
        private bool subcategoryListOpen;
        private int subcategoryPageIndex;
        private string selectedSubcategoryKey = "all";
        private string selectedSubcategoryLabel = "All";
        private int qtyMode = 1; // 1, 5, 10, or -1 = MAX
        private GameObject toggleGO;
        private Text statusText;
        private readonly List<Button> qtyButtons = new List<Button>();

        private class SubcategoryEntry
        {
            public string label;
            public string detail;
            public string key;
        }

        // Display order (Jesse): Ships, Weapons, Equipment,
        // Commodities — Stored group first, then Store group.
        // Values are the internal section indices the detail
        // builder dispatches on (0 stored equip, 1 stored
        // weapons, 2 stored ships, 3 stored commodities,
        // 4 store equip, 5 store weapons, 6 store ships,
        // 7 store commodities).
        private static readonly int[] CategoryOrder =
            new int[] { 2, 1, 0, 3, 6, 5, 4, 7 };

        private int InternalCategory
        {
            get { return CategoryOrder[categoryPageIndex]; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            Ensure();
        }

        // Build #354: GarageUI's GoF2 Storage tab opens this same
        // dialog (the old bottom-left STORAGE button would cover
        // the new bottom bar, so the tab replaces it).
        public static void OpenStoragePanel()
        {
            Ensure();
            if (s_instance != null)
            {
                s_instance.OpenPanel();
            }
        }

        public static void Ensure()
        {
            if (s_instance != null)
            {
                return;
            }
            KaamoClubStorage.EnsureSubscribed();
            GameObject go = new GameObject("KaamoClubStorageUI");
            s_instance = go.AddComponent<KaamoClubStorageUI>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Destroy(gameObject);
                return;
            }
            s_instance = this;
            KaamoClubStorage.EnsureSubscribed();
            BuildUI();
        }

        private void Update()
        {
            // Build #354: no standalone button — GarageUI's Storage
            // tab (owned Kaamo only) opens the panel instead.
            bool showButton = false;
            // Build #362: the panel (toggle + storage) belongs to
            // the Kaamo Club hangar in BOTH states; it only closes
            // when the garage leaves the club.
            if (storageButtonGO != null && storageButtonGO.activeSelf != showButton)
            {
                storageButtonGO.SetActive(showButton);
            }
            // Build #417: storage at any station/garage — the
            // panel closes when the garage does.
            if (!GarageUI.GarageOpen && panelGO != null && panelGO.activeSelf)
            {
                panelGO.SetActive(false);
            }
        }

        private void BuildUI()
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject canvasGO = new GameObject("KaamoStorageCanvas", typeof(RectTransform));
            canvasGO.transform.SetParent(transform, false);
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the garage canvas (100) so the button and panel
            // sit on top of it and take touches first.
            canvas.sortingOrder = 101;
            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            // STORAGE button, bottom-left: the garage's main panel is
            // the right half of the screen and the HUD hides while the
            // garage is open, so this corner is clear of every other
            // button (Jesse's button rule).
            storageButtonGO = CreateButton(canvasGO.transform, "STORAGE", 24,
                new Color(0.045f, 0.14f, 0.29f, 0.98f), new Color(0.85f, 0.65f, 0.15f),
                delegate { OpenPanel(); });
            RectTransform buttonRect = storageButtonGO.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0f, 0f);
            buttonRect.anchorMax = new Vector2(0f, 0f);
            buttonRect.anchoredPosition = new Vector2(120f, 52f);
            buttonRect.sizeDelta = new Vector2(200f, 64f);
            storageButtonGO.SetActive(false);

            // Panel root (full-screen, hidden until opened).
            panelGO = new GameObject("StoragePanelRoot", typeof(RectTransform));
            panelGO.transform.SetParent(canvasGO.transform, false);
            RectTransform panelRootRect = panelGO.GetComponent<RectTransform>();
            panelRootRect.anchorMin = Vector2.zero;
            panelRootRect.anchorMax = Vector2.one;
            panelRootRect.offsetMin = Vector2.zero;
            panelRootRect.offsetMax = Vector2.zero;

            GameObject dimGO = CreatePanel(panelGO.transform, new Color(0f, 0f, 0f, 0.6f), "Dim");
            RectTransform dimRect = dimGO.GetComponent<RectTransform>();
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;

            GameObject panel = CreatePanel(panelGO.transform, new Color(0.015f, 0.035f, 0.075f, 0.985f), "Panel");
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(1240f, 680f);
            VerticalLayoutGroup layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(16, 16, 14, 14);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            GameObject titleGO = CreateLabel(panel.transform, "KAAMO CLUB — YOUR STATION", 26,
                new Color(0.85f, 0.65f, 0.15f));
            titleText = titleGO.GetComponent<Text>();
            LayoutElement titleSize = titleGO.AddComponent<LayoutElement>();
            titleSize.minHeight = 36f;

            GameObject subGO = CreateLabel(panel.transform,
                "Stored items stay here until you take them back. Taking back is free.", 18, Color.white);
            subtitleText = subGO.GetComponent<Text>();
            LayoutElement subSize = subGO.AddComponent<LayoutElement>();
            subSize.minHeight = 28f;

            // Build #362 (Jesse): owned / pirates-present toggle,
            // Kaamo Club hangar only (this dialog only opens
            // there). Current state on the left, toggle button on
            // the right. Stored items stay stored and accessible
            // in both states once the club has been owned.
            toggleGO = new GameObject("KaamoStateToggle", typeof(RectTransform));
            toggleGO.transform.SetParent(panel.transform, false);
            HorizontalLayoutGroup toggleLayout = toggleGO.AddComponent<HorizontalLayoutGroup>();
            toggleLayout.spacing = 10f;
            toggleLayout.childControlWidth = true;
            toggleLayout.childControlHeight = true;
            toggleLayout.childForceExpandWidth = false;
            toggleLayout.childForceExpandHeight = true;
            LayoutElement toggleSize = toggleGO.AddComponent<LayoutElement>();
            toggleSize.minHeight = 60f;
            Image toggleImage = toggleGO.AddComponent<Image>();
            toggleImage.color = new Color(0.02f, 0.08f, 0.18f, 1f);
            GameObject toggleStateGO = CreateLabel(toggleGO.transform,
                "Kaamo Club: OWNED", 21, new Color(1.0f, 0.85f, 0.30f));
            toggleStateText = toggleStateGO.GetComponent<Text>();
            LayoutElement toggleStateSize = toggleStateGO.AddComponent<LayoutElement>();
            toggleStateSize.flexibleWidth = 1f;
            toggleStateSize.minHeight = 56f;
            GameObject toggleButtonGO = CreateButton(toggleGO.transform,
                "Toggle: Pirates Present", 20,
                new Color(0.62f, 0.42f, 0.10f, 1f), Color.white,
                delegate { OnToggleKaamoState(); });
            toggleButtonText = toggleButtonGO.GetComponentInChildren<Text>();
            LayoutElement toggleButtonSize = toggleButtonGO.AddComponent<LayoutElement>();
            toggleButtonSize.minWidth = 340f;
            toggleButtonSize.minHeight = 56f;

            GameObject navGO = new GameObject("CategoryPageBar", typeof(RectTransform));
            navGO.transform.SetParent(panel.transform, false);
            HorizontalLayoutGroup navLayout = navGO.AddComponent<HorizontalLayoutGroup>();
            navLayout.spacing = 8f;
            navLayout.childControlWidth = true;
            navLayout.childControlHeight = true;
            navLayout.childForceExpandWidth = false;
            navLayout.childForceExpandHeight = true;
            LayoutElement navSize = navGO.AddComponent<LayoutElement>();
            navSize.minHeight = 56f;
            Image navImage = navGO.AddComponent<Image>();
            navImage.color = new Color(0.02f, 0.08f, 0.18f, 1f);
            GameObject backGO = CreateButton(navGO.transform, "< Back", 20,
                new Color(0.045f, 0.14f, 0.29f, 0.98f), Color.white,
                delegate { OnCategoryPageBack(); });
            LayoutElement backSize = backGO.AddComponent<LayoutElement>();
            backSize.minWidth = 170f;
            backSize.minHeight = 52f;
            GameObject navTitleGO = CreateLabel(navGO.transform, "Storage — Categories",
                21, Color.white);
            categoryPageTitle = navTitleGO.GetComponent<Text>();
            categoryPageTitle.alignment = TextAnchor.MiddleCenter;
            LayoutElement navTitleSize = navTitleGO.AddComponent<LayoutElement>();
            navTitleSize.flexibleWidth = 1f;
            navTitleSize.minHeight = 52f;
            GameObject forwardGO = CreateButton(navGO.transform, "Forward >", 20,
                new Color(0.62f, 0.42f, 0.10f, 1f), Color.white,
                delegate { OnCategoryPageForward(); });
            LayoutElement forwardSize = forwardGO.AddComponent<LayoutElement>();
            forwardSize.minWidth = 170f;
            forwardSize.minHeight = 52f;

            // Build #417 (Jesse): quantity selector for every
            // TAKE / STORE button (x1 / x5 / x10 / MAX, the
            // hangar purchase quantities) + a status line for
            // moved / cargo-full messages inside the panel.
            GameObject qtyGO = new GameObject("QuantityRow", typeof(RectTransform));
            qtyGO.transform.SetParent(panel.transform, false);
            HorizontalLayoutGroup qtyLayout = qtyGO.AddComponent<HorizontalLayoutGroup>();
            qtyLayout.spacing = 8f;
            qtyLayout.childControlWidth = true;
            qtyLayout.childControlHeight = true;
            qtyLayout.childForceExpandWidth = true;
            qtyLayout.childForceExpandHeight = true;
            LayoutElement qtySize = qtyGO.AddComponent<LayoutElement>();
            qtySize.minHeight = 52f;
            int[] qtyModes = new int[] { 1, 5, 10, -1 };
            string[] qtyLabels = new string[] { "Qty x1", "x5", "x10", "MAX" };
            for (int i = 0; i < qtyModes.Length; i++)
            {
                int mode = qtyModes[i];
                GameObject qtyButtonGO = CreateButton(qtyGO.transform, qtyLabels[i], 20,
                    new Color(0.045f, 0.14f, 0.29f, 0.98f), Color.white,
                    delegate { SetQtyMode(mode); });
                qtyButtons.Add(qtyButtonGO.GetComponent<Button>());
            }
            GameObject statusGO = CreateLabel(panel.transform, "", 18,
                new Color(1.0f, 0.85f, 0.30f));
            statusText = statusGO.GetComponent<Text>();
            LayoutElement statusSize = statusGO.AddComponent<LayoutElement>();
            statusSize.minHeight = 28f;

            // Scrollable row list.
            GameObject scrollGO = new GameObject("Scroll", typeof(RectTransform));
            scrollGO.transform.SetParent(panel.transform, false);
            ScrollRect scroll = scrollGO.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            LayoutElement scrollSize = scrollGO.AddComponent<LayoutElement>();
            scrollSize.flexibleHeight = 1f;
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
            // Build #353 ROOT CAUSE (Jesse: stored items not
            // showing): this viewport used a stencil-based Mask —
            // the exact failure GarageUI documented 2026-11-29,
            // where the ENTIRE scroll content drew nothing on
            // Jesse's phone while unmasked siblings rendered fine.
            // The rows were built; the Mask's stencil path clipped
            // them all away. RectMask2D clips by rectangle and
            // needs no stencil buffer. The alpha-0 Image stays as
            // the ScrollRect drag/raycast target.
            viewportGO.AddComponent<RectMask2D>();
            scroll.viewport = viewportRect;
            contentScroll = scroll;

            GameObject contentGO = new GameObject("Content", typeof(RectTransform));
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRect = contentGO.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            // Build #353: top pivot + zero anchored position, the
            // GarageUI/CreditsUI scroll pattern — the default
            // centre pivot grew the list half above the viewport.
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup contentLayout = contentGO.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 4f;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            ContentSizeFitter fitter = contentGO.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = contentRect;
            contentRoot = contentGO.transform;

            GameObject closeGO = CreateButton(panel.transform, "CLOSE", 22,
                new Color(0.045f, 0.14f, 0.29f, 0.98f), Color.white,
                delegate { panelGO.SetActive(false); });
            LayoutElement closeSize = closeGO.AddComponent<LayoutElement>();
            closeSize.minHeight = 56f;

            panelGO.SetActive(false);
        }

        // Build #362: flip the club between owned and
        // pirates-present. Storage contents and access are
        // untouched (KaamoPirateOutposts.SetClubOwned); the
        // dialog and the hangar behind it refresh in place.
        private void OnToggleKaamoState()
        {
            KaamoPirateOutposts.SetClubOwned(!KaamoPirateOutposts.IsOwned);
            RefreshAfterChange();
        }

        private void RefreshToggleRow()
        {
            bool atKaamo = KaamoClubStorage.AtKaamoClubTown;
            if (toggleGO != null) toggleGO.SetActive(atKaamo);
            if (!atKaamo)
            {
                string station = GarageUI.Instance != null
                    ? GarageUI.Instance.CurrentStationDisplayName()
                    : KaamoClubStorage.CurrentTown.ToString();
                if (titleText != null) titleText.text = "STORAGE — " + station;
                if (subtitleText != null)
                {
                    subtitleText.text = "Stored items stay at this station "
                        + "until you take them back. Taking back is free.";
                }
                return;
            }
            bool owned = KaamoPirateOutposts.IsOwned;
            if (titleText != null)
            {
                titleText.text = owned
                    ? "KAAMO CLUB — YOUR STATION"
                    : "KAAMO CLUB — PIRATES PRESENT";
            }
            if (subtitleText != null)
            {
                subtitleText.text = KaamoPirateOutposts.StorageAccessGranted
                    ? "Stored items stay here until you take them back. Taking back is free."
                    : "Destroy the pirate outposts to unlock storage.";
            }
            if (toggleStateText != null)
            {
                toggleStateText.text = owned
                    ? "Kaamo Club: OWNED"
                    : "Kaamo Club: PIRATES PRESENT";
            }
            if (toggleButtonText != null)
            {
                // Build #413 (Jesse): no toggling to Owned until
                // the pirate outposts there are destroyed — the
                // button says what is left instead of promising a
                // claim it would refuse.
                toggleButtonText.text = owned
                    ? "Toggle: Pirates Present"
                    : KaamoPirateOutposts.OutpostsRemaining > 0
                        ? "Destroy Outposts First ("
                            + KaamoPirateOutposts.OutpostsRemaining
                            + " of " + KaamoPirateOutposts.OutpostCount
                            + " left)"
                        : "Toggle: Owned";
            }
        }

        private void OpenPanel()
        {
            categoryListOpen = true;
            subcategoryListOpen = false;
            categoryPageIndex = 0;
            subcategoryPageIndex = 0;
            selectedSubcategoryKey = "all";
            selectedSubcategoryLabel = "All";
            SetStorageMessage("");
            // Activate first so layout runs on a live hierarchy,
            // then build rows and pin the list to the top.
            if (panelGO != null)
            {
                panelGO.SetActive(true);
            }
            RebuildRows();
        }

        private void RefreshAfterChange()
        {
            // Build #368 (Jesse): store/take/toggle rebuilds keep
            // the list on the current item, not back at the top.
            RebuildRows(true);
            if (GarageUI.Instance != null)
            {
                GarageUI.Instance.RefreshAfterStorageChange();
            }
        }


        private string[] CategoryLabels()
        {
            return new string[]
            {
                "Stored — Ships", "Stored — Weapons", "Stored — Equipment",
                "Stored — Commodities",
                "Store — Ships", "Store — Weapons", "Store — Equipment",
                "Store — Commodities"
            };
        }

        private int DistinctCount(List<string> ids)
        {
            List<string> seen = new List<string>();
            if (ids != null)
            {
                for (int i = 0; i < ids.Count; i++)
                {
                    if (!seen.Contains(ids[i])) seen.Add(ids[i]);
                }
            }
            return seen.Count;
        }

        private int StoreIdCount(List<string> owned, bool equipment)
        {
            List<string> seen = new List<string>();
            int count = 0;
            if (owned != null)
            {
                for (int i = 0; i < owned.Count; i++)
                {
                    string id = owned[i];
                    if (seen.Contains(id)) continue;
                    seen.Add(id);
                    int spare = equipment
                        ? KaamoClubStorage.SpareEquipmentCount(id)
                        : KaamoClubStorage.SpareWeaponCount(id);
                    if (spare > 0) count++;
                }
            }
            return count;
        }

        private string CategoryDetail(int displayIndex)
        {
            switch (CategoryOrder[displayIndex])
            {
                case 0: return DistinctCount(KaamoClubStorage.StoredEquipment) + " stored · TAKE";
                case 1: return DistinctCount(KaamoClubStorage.StoredWeapons) + " stored · TAKE";
                case 2: return (KaamoClubStorage.StoredVehicles.Count
                    + KaamoClubStorage.StoredModVehicles.Count) + " stored · TAKE";
                case 3: return KaamoClubStorage.StoredCommodities.Count + " stored · TAKE";
                case 4: return StoreIdCount(EquipmentLoadoutStore.OwnedIds, true)
                    + " spare · STORE free";
                case 5: return StoreIdCount(WeaponLoadoutStore.OwnedIds, false)
                    + " spare · STORE free";
                case 6:
                {
                    int count = 0;
                    GameManager gm = GameManager.Instance;
                    if (gm != null && gm.OwnedVehicles != null)
                    {
                        for (int i = 0; i < gm.OwnedVehicles.Count; i++)
                        {
                            if (gm.OwnedVehicles[i] != null) count++;
                        }
                    }
                    if (ModManager.OwnedModIds != null) count += ModManager.OwnedModIds.Count;
                    return count + " owned · STORE free";
                }
                default:
                {
                    int count = 0;
                    foreach (CommodityId commodity in Enum.GetValues(typeof(CommodityId)))
                    {
                        if (KaamoClubStorage.CanStoreCommodity(commodity)) count++;
                    }
                    return count + " in cargo · STORE free";
                }
            }
        }

        private void RefreshCategoryPageTitle()
        {
            if (categoryPageTitle == null) return;
            string[] labels = CategoryLabels();
            if (categoryListOpen)
            {
                categoryPageTitle.text = "Storage — Categories";
            }
            else if (subcategoryListOpen)
            {
                categoryPageTitle.text = "Storage · " + labels[categoryPageIndex]
                    + " — Categories";
            }
            else
            {
                List<SubcategoryEntry> entries = SubcategoryEntries();
                categoryPageTitle.text = "Storage · " + labels[categoryPageIndex]
                    + " · " + selectedSubcategoryLabel
                    + " (" + (subcategoryPageIndex + 1) + "/" + entries.Count + ")";
            }
        }

        private void OnCategoryPageBack()
        {
            if (!categoryListOpen && !subcategoryListOpen)
            {
                subcategoryListOpen = true;
                RebuildRows();
            }
            else if (subcategoryListOpen)
            {
                subcategoryListOpen = false;
                categoryListOpen = true;
                RebuildRows();
            }
            else if (panelGO != null)
            {
                panelGO.SetActive(false);
            }
        }

        private void OnCategoryPageForward()
        {
            if (categoryListOpen)
            {
                categoryListOpen = false;
                subcategoryListOpen = true;
                subcategoryPageIndex = 0;
            }
            else if (subcategoryListOpen)
            {
                OpenSubcategory(subcategoryPageIndex);
                return;
            }
            else
            {
                // Forward wraps through the subcategories.
                List<SubcategoryEntry> entries = SubcategoryEntries();
                OpenSubcategory((subcategoryPageIndex + 1) % entries.Count);
                return;
            }
            RebuildRows();
        }

        private void OpenSubcategory(int index)
        {
            List<SubcategoryEntry> entries = SubcategoryEntries();
            if (entries.Count == 0) return;
            subcategoryPageIndex = Mathf.Clamp(index, 0, entries.Count - 1);
            selectedSubcategoryKey = entries[subcategoryPageIndex].key;
            selectedSubcategoryLabel = entries[subcategoryPageIndex].label;
            subcategoryListOpen = false;
            categoryListOpen = false;
            RebuildRows();
        }

        private void AddCategoryRow(int index, string label, string detail,
            Action onOpen = null)
        {
            GameObject rowGO = new GameObject("CategoryRow", typeof(RectTransform));
            rowGO.transform.SetParent(contentRoot, false);
            HorizontalLayoutGroup rowLayout = rowGO.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 10f;
            rowLayout.padding = new RectOffset(10, 6, 10, 6);
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = true;
            LayoutElement rowSize = rowGO.AddComponent<LayoutElement>();
            rowSize.minHeight = 64f;
            Image rowImage = rowGO.AddComponent<Image>();
            rowImage.color = index == categoryPageIndex
                ? new Color(0.08f, 0.22f, 0.42f, 1f)
                : new Color(0.035f, 0.075f, 0.13f, 1f);
            Button rowButton = rowGO.AddComponent<Button>();
            rowButton.targetGraphic = rowImage;
            rowButton.onClick.AddListener(delegate
            {
                if (onOpen != null)
                {
                    onOpen();
                    return;
                }
                categoryPageIndex = index;
                categoryListOpen = false;
                subcategoryListOpen = true;
                subcategoryPageIndex = 0;
                selectedSubcategoryKey = "all";
                selectedSubcategoryLabel = "All";
                RebuildRows();
            });
            GameObject nameGO = CreateLabel(rowGO.transform, label + "\n" + detail,
                20, Color.white);
            LayoutElement nameSize = nameGO.AddComponent<LayoutElement>();
            nameSize.flexibleWidth = 1f;
            nameSize.minHeight = 56f;
            GameObject openGO = CreateLabel(rowGO.transform, "OPEN >", 20,
                new Color(1.0f, 0.85f, 0.30f));
            openGO.GetComponent<Text>().alignment = TextAnchor.MiddleRight;
            LayoutElement openSize = openGO.AddComponent<LayoutElement>();
            openSize.minWidth = 120f;
            openSize.minHeight = 56f;
        }


        // ---- hangar subcategories (build #417, Jesse) ----
        // Same subcategories as the regular hangar category
        // pages, counted over what is stored / storable here.

        private List<string> DistinctIds(List<string> ids)
        {
            List<string> seen = new List<string>();
            if (ids != null)
            {
                for (int i = 0; i < ids.Count; i++)
                {
                    if (!seen.Contains(ids[i])) seen.Add(ids[i]);
                }
            }
            return seen;
        }

        private List<string> SpareIds(bool equipment)
        {
            List<string> owned = equipment
                ? EquipmentLoadoutStore.OwnedIds : WeaponLoadoutStore.OwnedIds;
            List<string> result = new List<string>();
            foreach (string id in DistinctIds(owned))
            {
                int spare = equipment
                    ? KaamoClubStorage.SpareEquipmentCount(id)
                    : KaamoClubStorage.SpareWeaponCount(id);
                if (spare > 0) result.Add(id);
            }
            return result;
        }

        private void AddSubcategory(List<SubcategoryEntry> entries,
            string label, int count, string unit, string key)
        {
            if (count <= 0 && key != "all") return;
            entries.Add(new SubcategoryEntry
            {
                label = label,
                detail = count + " " + unit,
                key = key,
            });
        }

        private List<SubcategoryEntry> SubcategoryEntries()
        {
            List<SubcategoryEntry> entries = new List<SubcategoryEntry>();
            int internalIndex = InternalCategory;
            bool store = internalIndex >= 4;
            int kind = internalIndex % 4; // 0 equip, 1 weapons, 2 ships, 3 commodities
            if (kind == 2)
            {
                List<VehicleId> ships = new List<VehicleId>();
                List<string> mods = new List<string>();
                if (!store)
                {
                    for (int i = 0; i < KaamoClubStorage.StoredVehicles.Count; i++)
                        ships.Add(KaamoClubStorage.StoredVehicles[i].id);
                    mods.AddRange(KaamoClubStorage.StoredModVehicles);
                }
                else
                {
                    GameManager gm = GameManager.Instance;
                    if (gm != null && gm.OwnedVehicles != null)
                    {
                        for (int i = 0; i < gm.OwnedVehicles.Count; i++)
                            if (gm.OwnedVehicles[i] != null) ships.Add(gm.OwnedVehicles[i].id);
                    }
                    if (ModManager.OwnedModIds != null) mods.AddRange(ModManager.OwnedModIds);
                }
                AddSubcategory(entries, "All", ships.Count + mods.Count,
                    "ships", "all");
                foreach (VehicleOrigin.OriginCategory category
                    in VehicleOrigin.FilterCategories)
                {
                    if (category == VehicleOrigin.OriginCategory.All) continue;
                    int count = 0;
                    for (int i = 0; i < ships.Count; i++)
                        if (VehicleOrigin.IsInCategory(ships[i], category)) count++;
                    for (int i = 0; i < mods.Count; i++)
                        if (VehicleOrigin.IsInCategoryForMod(
                            ModManager.FindDef(mods[i]), category)) count++;
                    AddSubcategory(entries, VehicleOrigin.Label(category),
                        count, "ships", "origin:" + category);
                }
            }
            else if (kind == 1 || kind == 0)
            {
                bool equipment = kind == 0;
                List<string> ids = store ? SpareIds(equipment)
                    : DistinctIds(equipment
                        ? KaamoClubStorage.StoredEquipment
                        : KaamoClubStorage.StoredWeapons);
                AddSubcategory(entries, "All", ids.Count,
                    equipment ? "items" : "weapons", "all");
                // Build #417 (Jesse): PRIMARY / SECONDARY / TURRETS first for stored/store
                // weapons, right after All.
                if (!equipment)
                {
                    WeaponRole[] roles = new WeaponRole[]
                    {
                        WeaponRole.Primary, WeaponRole.Secondary, WeaponRole.Turret
                    };
                    string[] roleLabels = new string[]
                    {
                        "PRIMARY", "SECONDARY", "TURRETS"
                    };
                    for (int r = 0; r < roles.Length; r++)
                    {
                        int count = 0;
                        for (int i = 0; i < ids.Count; i++)
                        {
                            WeaponDef def = WeaponCatalogue.Find(ids[i]);
                            if (def != null && def.Role == roles[r]) count++;
                        }
                        AddSubcategory(entries, roleLabels[r], count,
                            "weapons", "role:" + roles[r]);
                    }
                }
                foreach (ItemPurpose purpose in ItemPurposes.All)
                {
                    int count = 0;
                    for (int i = 0; i < ids.Count; i++)
                    {
                        ItemPurpose itemPurpose = equipment
                            ? ItemPurposes.ForEquipment(EquipmentCatalogue.Find(ids[i]))
                            : ItemPurposes.ForWeapon(WeaponCatalogue.Find(ids[i]));
                        if (itemPurpose == purpose) count++;
                    }
                    AddSubcategory(entries,
                        ItemPurposes.Label(purpose).ToUpperInvariant(), count,
                        equipment ? "items" : "weapons", "purpose:" + purpose);
                }
                if (equipment)
                {
                    List<EquipmentCategory> order = new List<EquipmentCategory>();
                    for (int i = 0; i < EquipmentCatalogue.All.Length; i++)
                    {
                        if (!order.Contains(EquipmentCatalogue.All[i].Category))
                            order.Add(EquipmentCatalogue.All[i].Category);
                    }
                    foreach (EquipmentCategory category in order)
                    {
                        int count = 0;
                        for (int i = 0; i < ids.Count; i++)
                        {
                            EquipmentDef def = EquipmentCatalogue.Find(ids[i]);
                            if (def != null && def.Category == category) count++;
                        }
                        AddSubcategory(entries,
                            GarageUI.EquipmentCategoryLabel(category), count,
                            "items", "equipcat:" + category);
                    }
                }
            }
            else
            {
                List<CommodityId> commodities = new List<CommodityId>();
                if (!store)
                {
                    for (int i = 0; i < KaamoClubStorage.StoredCommodities.Count; i++)
                        commodities.Add(KaamoClubStorage.StoredCommodities[i].commodity);
                }
                else
                {
                    foreach (CommodityId commodity
                        in Enum.GetValues(typeof(CommodityId)))
                    {
                        if (KaamoClubStorage.CanStoreCommodity(commodity))
                            commodities.Add(commodity);
                    }
                }
                AddSubcategory(entries, "All", commodities.Count,
                    "commodities", "all");
                foreach (CommodityData.TradeCategory category
                    in Enum.GetValues(typeof(CommodityData.TradeCategory)))
                {
                    int count = 0;
                    for (int i = 0; i < commodities.Count; i++)
                        if (CommodityData.CategoryOf(commodities[i]) == category)
                            count++;
                    AddSubcategory(entries,
                        CommodityData.TradeCategoryLabel(category), count,
                        "commodities", "trade:" + category);
                }
            }
            return entries;
        }

        private bool ShipMatches(VehicleId id)
        {
            if (selectedSubcategoryKey == "all") return true;
            VehicleOrigin.OriginCategory category;
            return selectedSubcategoryKey.StartsWith("origin:")
                && Enum.TryParse(selectedSubcategoryKey.Substring(7), out category)
                && VehicleOrigin.IsInCategory(id, category);
        }

        private bool ModShipMatches(string modId)
        {
            if (selectedSubcategoryKey == "all") return true;
            VehicleOrigin.OriginCategory category;
            return selectedSubcategoryKey.StartsWith("origin:")
                && Enum.TryParse(selectedSubcategoryKey.Substring(7), out category)
                && VehicleOrigin.IsInCategoryForMod(ModManager.FindDef(modId), category);
        }

        private bool ItemMatches(string id, bool equipment)
        {
            if (selectedSubcategoryKey == "all") return true;
            if (selectedSubcategoryKey.StartsWith("purpose:"))
            {
                ItemPurpose purpose;
                if (!Enum.TryParse(selectedSubcategoryKey.Substring(8), out purpose))
                    return false;
                return (equipment
                    ? ItemPurposes.ForEquipment(EquipmentCatalogue.Find(id))
                    : ItemPurposes.ForWeapon(WeaponCatalogue.Find(id))) == purpose;
            }
            if (!equipment && selectedSubcategoryKey.StartsWith("role:"))
            {
                WeaponRole role;
                WeaponDef def = WeaponCatalogue.Find(id);
                return def != null
                    && Enum.TryParse(selectedSubcategoryKey.Substring(5), out role)
                    && def.Role == role;
            }
            if (equipment && selectedSubcategoryKey.StartsWith("equipcat:"))
            {
                EquipmentCategory category;
                EquipmentDef def = EquipmentCatalogue.Find(id);
                return def != null
                    && Enum.TryParse(selectedSubcategoryKey.Substring(9), out category)
                    && def.Category == category;
            }
            return false;
        }

        private bool CommodityMatches(CommodityId commodity)
        {
            if (selectedSubcategoryKey == "all") return true;
            CommodityData.TradeCategory category;
            return selectedSubcategoryKey.StartsWith("trade:")
                && Enum.TryParse(selectedSubcategoryKey.Substring(6), out category)
                && CommodityData.CategoryOf(commodity) == category;
        }

        // ---- quantity / take all / store all (build #417) ----

        private void SetQtyMode(int mode)
        {
            qtyMode = mode;
            RefreshQtyButtons();
            RebuildRows(true);
        }

        private void RefreshQtyButtons()
        {
            int[] modes = new int[] { 1, 5, 10, -1 };
            for (int i = 0; i < qtyButtons.Count && i < modes.Length; i++)
            {
                Image image = qtyButtons[i].GetComponent<Image>();
                if (image != null)
                {
                    image.color = modes[i] == qtyMode
                        ? new Color(0.62f, 0.42f, 0.10f, 1f)
                        : new Color(0.045f, 0.14f, 0.29f, 0.98f);
                }
            }
        }

        private int QtyFor(int available)
        {
            if (available <= 0) return 0;
            return qtyMode < 0 ? available : Mathf.Min(qtyMode, available);
        }

        private string QtyLabel(string verb, int qty)
        {
            return qty > 1 ? verb + " x" + qty : verb;
        }

        private void SetStorageMessage(string message)
        {
            if (statusText != null) statusText.text = message;
        }

        private string CargoFullMessage(int moved, int requested, string name)
        {
            EconomyManager economy = EconomyManager.Instance;
            string hold = economy != null
                ? " (" + economy.CargoUsed + " / " + economy.CargoCapacity + " t)"
                : "";
            return "Cargo full" + hold + " — took " + moved + " of "
                + requested + "x " + name + "; the rest stays stored.";
        }

        private void AddAllRow()
        {
            bool store = InternalCategory >= 4;
            string label = (store ? "STORE ALL" : "TAKE ALL")
                + (selectedSubcategoryKey == "all"
                    ? "" : " — " + selectedSubcategoryLabel);
            GameObject rowGO = new GameObject("AllRow", typeof(RectTransform));
            rowGO.transform.SetParent(contentRoot, false);
            HorizontalLayoutGroup rowLayout = rowGO.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 10f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = true;
            LayoutElement rowSize = rowGO.AddComponent<LayoutElement>();
            rowSize.minHeight = 56f;
            GameObject buttonGO = CreateButton(rowGO.transform, label, 21,
                new Color(0.62f, 0.42f, 0.10f, 1f), Color.white,
                delegate { OnTakeStoreAll(); });
            LayoutElement buttonSize = buttonGO.AddComponent<LayoutElement>();
            buttonSize.minHeight = 52f;
            buttonSize.flexibleWidth = 1f;
        }

        private int TotalOwnedVehicleCount()
        {
            int count = 0;
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.OwnedVehicles != null)
            {
                for (int i = 0; i < gm.OwnedVehicles.Count; i++)
                    if (gm.OwnedVehicles[i] != null) count++;
            }
            if (ModManager.OwnedModIds != null) count += ModManager.OwnedModIds.Count;
            return count;
        }

        private void OnTakeStoreAll()
        {
            int internalIndex = InternalCategory;
            bool store = internalIndex >= 4;
            int kind = internalIndex % 4;
            int moved = 0;
            string note = "";
            if (kind == 2 && !store)
            {
                List<VehicleId> ships = new List<VehicleId>();
                for (int i = 0; i < KaamoClubStorage.StoredVehicles.Count; i++)
                    if (ShipMatches(KaamoClubStorage.StoredVehicles[i].id))
                        ships.Add(KaamoClubStorage.StoredVehicles[i].id);
                for (int i = 0; i < ships.Count; i++)
                    if (KaamoClubStorage.TakeVehicle(ships[i])) moved++;
                List<string> mods = new List<string>();
                for (int i = 0; i < KaamoClubStorage.StoredModVehicles.Count; i++)
                    if (ModShipMatches(KaamoClubStorage.StoredModVehicles[i]))
                        mods.Add(KaamoClubStorage.StoredModVehicles[i]);
                for (int i = 0; i < mods.Count; i++)
                    if (KaamoClubStorage.TakeModVehicle(mods[i])) moved++;
            }
            else if (kind == 2 && store)
            {
                GameManager gm = GameManager.Instance;
                List<VehicleId> ships = new List<VehicleId>();
                if (gm != null && gm.OwnedVehicles != null)
                {
                    for (int i = 0; i < gm.OwnedVehicles.Count; i++)
                    {
                        if (gm.OwnedVehicles[i] != null
                            && ShipMatches(gm.OwnedVehicles[i].id)
                            && gm.OwnedVehicles[i].id != gm.CurrentVehicle)
                            ships.Add(gm.OwnedVehicles[i].id);
                    }
                }
                for (int i = 0; i < ships.Count && TotalOwnedVehicleCount() > 1; i++)
                    if (KaamoClubStorage.StoreVehicle(ships[i])) moved++;
                List<string> mods = new List<string>();
                if (ModManager.OwnedModIds != null)
                {
                    for (int i = 0; i < ModManager.OwnedModIds.Count; i++)
                    {
                        string modId = ModManager.OwnedModIds[i];
                        if (ModShipMatches(modId)
                            && ModManager.SelectedModId != modId)
                            mods.Add(modId);
                    }
                }
                for (int i = 0; i < mods.Count && TotalOwnedVehicleCount() > 1; i++)
                    if (KaamoClubStorage.StoreModVehicle(mods[i])) moved++;
                // Current vehicle last, only if another remains.
                if (gm != null && TotalOwnedVehicleCount() > 1)
                {
                    if (!string.IsNullOrEmpty(ModManager.SelectedModId)
                        && ModShipMatches(ModManager.SelectedModId))
                    {
                        StoreModVehicleFromDialog(ModManager.SelectedModId, false);
                        moved++;
                    }
                    else if (string.IsNullOrEmpty(ModManager.SelectedModId)
                        && ShipMatches(gm.CurrentVehicle))
                    {
                        StoreVehicleFromDialog(gm.CurrentVehicle, false);
                        moved++;
                    }
                }
                if (TotalOwnedVehicleCount() <= 1)
                    note = " Your last vehicle stays with you.";
            }
            else if (kind == 0 || kind == 1)
            {
                bool equipment = kind == 0;
                List<string> ids = store ? SpareIds(equipment)
                    : DistinctIds(equipment
                        ? KaamoClubStorage.StoredEquipment
                        : KaamoClubStorage.StoredWeapons);
                for (int i = 0; i < ids.Count; i++)
                {
                    if (!ItemMatches(ids[i], equipment)) continue;
                    moved += store
                        ? (equipment
                            ? KaamoClubStorage.StoreEquipmentQuantity(ids[i], int.MaxValue)
                            : KaamoClubStorage.StoreWeaponQuantity(ids[i], int.MaxValue))
                        : (equipment
                            ? KaamoClubStorage.TakeEquipmentQuantity(ids[i], int.MaxValue)
                            : KaamoClubStorage.TakeWeaponQuantity(ids[i], int.MaxValue));
                }
            }
            else if (!store)
            {
                List<CargoEntry> entries =
                    new List<CargoEntry>(KaamoClubStorage.StoredCommodities);
                int wanted = 0;
                for (int i = 0; i < entries.Count; i++)
                {
                    if (!CommodityMatches(entries[i].commodity)) continue;
                    wanted += entries[i].qty;
                    moved += KaamoClubStorage.TakeCommodityQuantity(
                        entries[i].commodity, entries[i].qty);
                }
                if (moved < wanted)
                {
                    note = " " + CargoFullMessage(moved, wanted, "commodities");
                }
            }
            else
            {
                foreach (CommodityId commodity
                    in Enum.GetValues(typeof(CommodityId)))
                {
                    if (!CommodityMatches(commodity)) continue;
                    moved += KaamoClubStorage.StoreCommodityQuantity(
                        commodity, int.MaxValue);
                }
            }
            SetStorageMessage((store ? "Stored " : "Took ") + moved
                + " item(s)." + note);
            RefreshAfterChange();
        }

        private void RebuildRows(bool preserveScroll = false)
        {
            RectTransform scrollContent = contentScroll != null ? contentScroll.content : null;
            float scrollOffset = preserveScroll && scrollContent != null
                ? scrollContent.anchoredPosition.y : 0f;
            if (contentRoot == null)
            {
                return;
            }
            for (int i = contentRoot.childCount - 1; i >= 0; i--)
            {
                // DestroyImmediate (GarageUI lesson): a deferred
                // Destroy leaves old rows in this frame's forced
                // layout, inflating the height the restored
                // scroll offset is clamped against.
                DestroyImmediate(contentRoot.GetChild(i).gameObject);
            }

            RefreshCategoryPageTitle();
            RefreshToggleRow();
            RefreshQtyButtons();
            if (KaamoClubStorage.AtKaamoClubTown
                && !KaamoPirateOutposts.StorageAccessGranted)
            {
                // Build #362: never owned and nothing stored — the
                // toggle above is the way in; storage unlocks on
                // owning the club and is never locked again.
                AddRow("Storage is locked until the Kaamo Club is yours.", null, null);
                AddRow("Destroy the five pirate outposts and their pirates, or tap Toggle: Owned.", null, null);
            }
            else if (categoryListOpen)
            {
                string[] labels = CategoryLabels();
                for (int i = 0; i < labels.Length; i++)
                {
                    AddCategoryRow(i, labels[i], CategoryDetail(i));
                }
            }
            else if (subcategoryListOpen)
            {
                List<SubcategoryEntry> entries = SubcategoryEntries();
                for (int i = 0; i < entries.Count; i++)
                {
                    int index = i;
                    AddCategoryRow(i, entries[i].label, entries[i].detail,
                        delegate { OpenSubcategory(index); });
                }
            }
            else
            {
            AddAllRow();
            // One stored/storable section per category page.
            // Build #353: stored equipment/weapons aggregate by id
            // with a copy count (one TAKE moves one copy); STORE
            // rows list each id once with its spare-copy count.
            if (InternalCategory == 0)
            {
            AddSection("STORED \u2014 EQUIPMENT");
            AddStoredIdRows(KaamoClubStorage.StoredEquipment, true);
            }
            if (InternalCategory == 1)
            {
            AddSection("STORED \u2014 WEAPONS");
            AddStoredIdRows(KaamoClubStorage.StoredWeapons, false);
            }
            if (InternalCategory == 2)
            {
            AddSection("STORED \u2014 SHIPS");
            for (int i = 0; i < KaamoClubStorage.StoredVehicles.Count; i++)
            {
                VehicleSaveData entry = KaamoClubStorage.StoredVehicles[i];
                if (!ShipMatches(entry.id)) continue;
                AddRow(KaamoClubStorage.VehicleDisplayName(entry.id), "TAKE",
                    delegate { KaamoClubStorage.TakeVehicle(entry.id); RefreshAfterChange(); },
                    VehicleIcons.ForVehicle(entry.id));
            }
            for (int i = 0; i < KaamoClubStorage.StoredModVehicles.Count; i++)
            {
                string modId = KaamoClubStorage.StoredModVehicles[i];
                if (!ModShipMatches(modId)) continue;
                AddRow(KaamoClubStorage.ModVehicleDisplayName(modId), "TAKE",
                    delegate { KaamoClubStorage.TakeModVehicle(modId); RefreshAfterChange(); },
                    VehicleIcons.ForMod(ModManager.FindDef(modId)));
            }
            }
            if (InternalCategory == 3)
            {
            AddSection("STORED \u2014 COMMODITIES");
            for (int i = 0; i < KaamoClubStorage.StoredCommodities.Count; i++)
            {
                CargoEntry entry = KaamoClubStorage.StoredCommodities[i];
                if (!CommodityMatches(entry.commodity)) continue;
                int takeQty = QtyFor(entry.qty);
                AddRow(CommodityData.DisplayName(entry.commodity) + " x" + entry.qty,
                    QtyLabel("TAKE", takeQty),
                    delegate
                    {
                        int moved = KaamoClubStorage.TakeCommodityQuantity(
                            entry.commodity, takeQty);
                        SetStorageMessage(moved < takeQty
                            ? CargoFullMessage(moved, takeQty,
                                CommodityData.DisplayName(entry.commodity))
                            : "Took " + moved + "x "
                                + CommodityData.DisplayName(entry.commodity) + ".");
                        RefreshAfterChange();
                    },
                    ItemIcons.ForCommodity(entry.commodity));
            }

            }
            if (InternalCategory == 4)
            {
            AddSection("STORE \u2014 EQUIPMENT (spare copies, free)");
            AddStoreIdRows(EquipmentLoadoutStore.OwnedIds, true);
            }
            if (InternalCategory == 5)
            {
            AddSection("STORE \u2014 WEAPONS (spare copies, free)");
            AddStoreIdRows(WeaponLoadoutStore.OwnedIds, false);
            }
            if (InternalCategory == 6)
            {
            AddSection("STORE \u2014 SHIPS (free; fitted gear stays fitted)");
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.OwnedVehicles != null)
            {
                for (int i = 0; i < gm.OwnedVehicles.Count; i++)
                {
                    if (gm.OwnedVehicles[i] == null)
                    {
                        continue;
                    }
                    VehicleId vehicleId = gm.OwnedVehicles[i].id;
                    if (!ShipMatches(vehicleId)) continue;
                    bool isCurrent = gm.CurrentVehicle == vehicleId
                        && string.IsNullOrEmpty(ModManager.SelectedModId);
                    string label = KaamoClubStorage.VehicleDisplayName(vehicleId)
                        + (isCurrent ? " (current)" : "");
                    AddRow(label, "STORE",
                        delegate { StoreVehicleFromDialog(vehicleId); },
                        VehicleIcons.ForVehicle(vehicleId));
                }
                List<string> ownedMods = ModManager.OwnedModIds;
                if (ownedMods != null)
                {
                    for (int i = 0; i < ownedMods.Count; i++)
                    {
                        string modId = ownedMods[i];
                        if (!ModShipMatches(modId)) continue;
                        string label = KaamoClubStorage.ModVehicleDisplayName(modId)
                            + (ModManager.SelectedModId == modId ? " (current)" : "");
                        AddRow(label, "STORE",
                            delegate { StoreModVehicleFromDialog(modId); },
                            VehicleIcons.ForMod(ModManager.FindDef(modId)));
                    }
                }
            }
            }
            if (InternalCategory == 7)
            {
            AddSection("STORE \u2014 COMMODITIES (free)");
            EconomyManager economy = EconomyManager.Instance;
            if (economy != null)
            {
                foreach (CommodityId commodity in Enum.GetValues(typeof(CommodityId)))
                {
                    if (!KaamoClubStorage.CanStoreCommodity(commodity))
                    {
                        continue;
                    }
                    if (!CommodityMatches(commodity)) continue;
                    int qty = economy.GetCargo(commodity);
                    int storeQty = QtyFor(qty);
                    AddRow(CommodityData.DisplayName(commodity) + " x" + qty,
                        QtyLabel("STORE", storeQty),
                        delegate
                        {
                            int moved = KaamoClubStorage.StoreCommodityQuantity(
                                commodity, storeQty);
                            SetStorageMessage("Stored " + moved + "x "
                                + CommodityData.DisplayName(commodity) + ".");
                            RefreshAfterChange();
                        },
                        ItemIcons.ForCommodity(commodity));
                }
            }

            }
            if (!categoryListOpen && !subcategoryListOpen
                && contentRoot.childCount <= 2)
            {
                AddRow("Nothing in this category.", null, null);
            }
            }
            // Build #353: force the layout now (rows built this
            // frame). Build #368: open/category changes start at
            // the top; store/take/toggle refreshes restore the
            // pixel scroll offset (clamped) so the current item
            // stays in view.
            RectTransform contentRect = contentRoot as RectTransform;
            if (contentRect != null)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
            }
            if (contentScroll != null && contentRect != null)
            {
                contentScroll.StopMovement();
                if (preserveScroll)
                {
                    float viewportHeight = contentScroll.viewport != null
                        ? contentScroll.viewport.rect.height : 0f;
                    float maxOffset = Mathf.Max(0f, contentRect.rect.height - viewportHeight);
                    contentRect.anchoredPosition = new Vector2(
                        contentRect.anchoredPosition.x,
                        Mathf.Clamp(scrollOffset, 0f, maxOffset));
                }
                else
                {
                    contentScroll.verticalNormalizedPosition = 1f;
                }
            }
        }

        private void AddStoredIdRows(List<string> stored, bool equipment)
        {
            List<string> seen = new List<string>();
            for (int i = 0; i < stored.Count; i++)
            {
                string id = stored[i];
                if (seen.Contains(id))
                {
                    continue;
                }
                seen.Add(id);
                int copies = 0;
                for (int j = 0; j < stored.Count; j++)
                {
                    if (stored[j] == id) copies++;
                }
                if (!ItemMatches(id, equipment)) continue;
                string name = equipment
                    ? KaamoClubStorage.EquipmentDisplayName(id)
                    : KaamoClubStorage.WeaponDisplayName(id);
                if (copies > 1)
                {
                    name += " x" + copies;
                }
                int takeQty = QtyFor(copies);
                AddRow(name, QtyLabel("TAKE", takeQty), delegate
                {
                    int moved = equipment
                        ? KaamoClubStorage.TakeEquipmentQuantity(id, takeQty)
                        : KaamoClubStorage.TakeWeaponQuantity(id, takeQty);
                    SetStorageMessage("Took " + moved + "x " + name + ".");
                    RefreshAfterChange();
                }, StorageItemIcon(id, equipment));
            }
        }

        private void AddStoreIdRows(List<string> owned, bool equipment)
        {
            if (owned == null)
            {
                return;
            }
            List<string> seen = new List<string>();
            for (int i = 0; i < owned.Count; i++)
            {
                string id = owned[i];
                if (seen.Contains(id))
                {
                    continue;
                }
                seen.Add(id);
                int spare = equipment
                    ? KaamoClubStorage.SpareEquipmentCount(id)
                    : KaamoClubStorage.SpareWeaponCount(id);
                if (spare <= 0)
                {
                    continue;
                }
                if (!ItemMatches(id, equipment)) continue;
                string name = equipment
                    ? KaamoClubStorage.EquipmentDisplayName(id)
                    : KaamoClubStorage.WeaponDisplayName(id);
                if (spare > 1)
                {
                    name += " (spare x" + spare + ")";
                }
                int storeQty = QtyFor(spare);
                AddRow(name, QtyLabel("STORE", storeQty), delegate
                {
                    int moved = equipment
                        ? KaamoClubStorage.StoreEquipmentQuantity(id, storeQty)
                        : KaamoClubStorage.StoreWeaponQuantity(id, storeQty);
                    SetStorageMessage("Stored " + moved + "x " + name + ".");
                    RefreshAfterChange();
                }, StorageItemIcon(id, equipment));
            }
        }

        // Build #353 (Jesse): store any owned vehicle from the
        // hangar, including the current one — storing the current
        // vehicle swaps to another owned vehicle first, so the
        // player is never vehicle-less. Refuses only when it is
        // the player's ONLY vehicle. Fitted equipment/weapons stay
        // fitted to the stored vehicle (loadout is keyed by
        // vehicle id and returns with it on TAKE).
        private void StoreVehicleFromDialog(VehicleId vehicleId,
            bool refresh = true)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.OwnedVehicles == null)
            {
                return;
            }
            bool isCurrent = gm.CurrentVehicle == vehicleId
                && string.IsNullOrEmpty(ModManager.SelectedModId);
            if (isCurrent)
            {
                VehicleSaveData fallback = null;
                for (int i = 0; i < gm.OwnedVehicles.Count; i++)
                {
                    if (gm.OwnedVehicles[i] != null && gm.OwnedVehicles[i].id != vehicleId)
                    {
                        fallback = gm.OwnedVehicles[i];
                        break;
                    }
                }
                if (fallback == null)
                {
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage("Cannot store your only vehicle.", 3f);
                    }
                    return;
                }
                if (!KaamoClubStorage.StoreSoldVehicle(vehicleId))
                {
                    return;
                }
                gm.SetCurrentVehicle(fallback.id);
            }
            else if (!KaamoClubStorage.StoreVehicle(vehicleId))
            {
                return;
            }
            if (refresh) RefreshAfterChange();
        }

        private void StoreModVehicleFromDialog(string modId,
            bool refresh = true)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || !KaamoClubStorage.CanStoreModVehicle(modId))
            {
                return;
            }
            bool isCurrent = ModManager.SelectedModId == modId;
            if (isCurrent)
            {
                VehicleSaveData fallback = null;
                if (gm.OwnedVehicles != null)
                {
                    for (int i = 0; i < gm.OwnedVehicles.Count; i++)
                    {
                        if (gm.OwnedVehicles[i] != null)
                        {
                            fallback = gm.OwnedVehicles[i];
                            break;
                        }
                    }
                }
                if (fallback == null)
                {
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage("Cannot store your only vehicle.", 3f);
                    }
                    return;
                }
                if (!KaamoClubStorage.StoreModVehicle(modId))
                {
                    return;
                }
                gm.SetCurrentVehicle(fallback.id);
            }
            else if (!KaamoClubStorage.StoreModVehicle(modId))
            {
                return;
            }
            if (refresh) RefreshAfterChange();
        }

        private void AddSection(string title)
        {
            GameObject labelGO = CreateLabel(contentRoot, title, 20, new Color(0.85f, 0.65f, 0.15f));
            LayoutElement size = labelGO.AddComponent<LayoutElement>();
            size.minHeight = 30f;
        }

        // 2026-12-19 (Jesse, build #417): the appropriate icon
        // for a stored/storable equipment or weapon id — the
        // same icon its hangar row shows (actual GoF1/GoF2
        // icons where staged, role/placeholder chip otherwise).
        private static Sprite StorageItemIcon(string id, bool equipment)
        {
            return equipment
                ? ItemIcons.ForEquipment(id)
                : ItemIcons.ForWeapon(WeaponCatalogue.Find(id));
        }

        // Build #417: 44 px icon chip for the 48 px storage rows
        // (the hangar chip is 88 px on 110 px rows).
        private static void AddStorageIcon(Transform parent, Sprite sprite)
        {
            GameObject iconGO = new GameObject("Icon", typeof(RectTransform));
            iconGO.transform.SetParent(parent, false);
            Image image = iconGO.AddComponent<Image>();
            if (sprite != null)
            {
                image.sprite = sprite;
                image.preserveAspect = true;
            }
            else
            {
                image.color = new Color(0.16f, 0.16f, 0.19f, 1f);
            }
            LayoutElement size = iconGO.AddComponent<LayoutElement>();
            size.minWidth = 44f;
            size.minHeight = 44f;
            size.flexibleWidth = 0f;
            size.flexibleHeight = 0f;
        }

        private void AddRow(string name, string buttonLabel, Action onTap,
            Sprite icon = null)
        {
            GameObject rowGO = new GameObject("Row", typeof(RectTransform));
            rowGO.transform.SetParent(contentRoot, false);
            HorizontalLayoutGroup rowLayout = rowGO.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 10f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = true;
            LayoutElement rowSize = rowGO.AddComponent<LayoutElement>();
            rowSize.minHeight = 48f;

            if (icon != null)
            {
                AddStorageIcon(rowGO.transform, icon);
            }

            GameObject nameGO = CreateLabel(rowGO.transform, name, 20, Color.white);
            LayoutElement nameSize = nameGO.AddComponent<LayoutElement>();
            nameSize.flexibleWidth = 1f;
            nameSize.minHeight = 48f;

            if (buttonLabel != null && onTap != null)
            {
                GameObject buttonGO = CreateButton(rowGO.transform, buttonLabel, 20,
                    new Color(0.045f, 0.14f, 0.29f, 0.98f), Color.white, onTap);
                LayoutElement buttonSize = buttonGO.AddComponent<LayoutElement>();
                buttonSize.minWidth = 150f;
                buttonSize.minHeight = 48f;
            }
        }

        private GameObject CreatePanel(Transform parent, Color color, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            return go;
        }

        private GameObject CreateLabel(Transform parent, string text, int fontSize, Color color)
        {
            GameObject go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text label = go.AddComponent<Text>();
            label.font = font;
            label.fontSize = fontSize;
            label.color = color;
            label.text = text;
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return go;
        }

        private GameObject CreateButton(Transform parent, string label, int fontSize,
            Color background, Color textColor, Action onTap)
        {
            GameObject go = new GameObject("Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = background;
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = background;
            colors.highlightedColor = new Color(0.25f, 0.25f, 0.35f, 0.95f);
            colors.pressedColor = new Color(0.85f, 0.65f, 0.15f, 0.95f);
            button.colors = colors;
            GameObject textGO = new GameObject("Text", typeof(RectTransform));
            textGO.transform.SetParent(go.transform, false);
            RectTransform textRect = textGO.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            Text text = textGO.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.color = textColor;
            text.text = label;
            text.alignment = TextAnchor.MiddleCenter;
            if (onTap != null)
            {
                button.onClick.AddListener(delegate { onTap(); });
            }
            return go;
        }
    }

}