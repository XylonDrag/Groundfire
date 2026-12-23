using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// 2026-12-02 (Jesse): in-flight loadout — view the current
    /// vehicle's fitted equipment and the cargo hold (the owned-
    /// but-unfitted pool) and fit / unequip while playing, without
    /// docking. The panel opens any time during gameplay — flying,
    /// driving, diving, in space, in the mine — from the HUD EQUIP
    /// button, and the game does NOT pause while it is open (live
    /// play continues; the dim blocker just swallows touches
    /// outside the panel). It reuses the garage's exact rules and
    /// effects path (EquipmentLoadoutStore.Fit / Unequip, the same
    /// one-per-category rule with Compressor / Cabin stacking, the
    /// 20-slot cap with the same refusal message, PersistEquipment
    /// + the live-vehicle reapply from GarageUI), so a fit or
    /// unequip takes effect the moment it is tapped — cloak,
    /// booster, shield pools and all. Equipment only, never
    /// weapons (slot-based, a different system). Hidden while the
    /// hangar is open (the hangar's own Equip tab covers it there)
    /// and closed by pause / photo mode / main menu with the rest
    /// of the controls (MobileControls.SetVisible).
    ///
    /// Shape: the DEST picker's modal (own canvas at sortingOrder
    /// 120, dim fullscreen blocker, centred panel, ScrollRect +
    /// RectMask2D — the stencil Mask failed on Jesse's phone in
    /// fix2, so no Mask is used anywhere here either). Rows are
    /// rebuilt fresh on every open and after every fit / unequip.
    /// </summary>
    public class LoadoutPanel : MonoBehaviour
    {
        public static LoadoutPanel Instance { get; private set; }

        public static bool IsOpen
        {
            get { return Instance != null && Instance.panelObj != null && Instance.panelObj.activeSelf; }
        }

        public static void Ensure()
        {
            if (Instance != null)
            {
                return;
            }
            GameObject go = new GameObject("LoadoutPanel");
            Instance = go.AddComponent<LoadoutPanel>();
        }

        public static void Show()
        {
            Ensure();
            if (Instance != null)
            {
                Instance.ShowInternal();
            }
        }

        public static void Hide()
        {
            if (Instance != null)
            {
                Instance.HideInternal();
            }
        }

        public static void HideIfOpen()
        {
            if (IsOpen)
            {
                Hide();
            }
        }

        public static void Toggle()
        {
            if (IsOpen)
            {
                Hide();
            }
            else
            {
                Show();
            }
        }

        private GameObject panelObj;
        private Transform contentTransform;
        private Text subtitleText;

        private void Awake()
        {
            Instance = this;
            BuildPanel();
            panelObj.SetActive(false);
        }

        private void Update()
        {
            // The hangar opening underneath the panel must never
            // leave it open over the hangar UI — the hangar's own
            // Equip tab takes over from here. (Pause / photo /
            // main menu close it through MobileControls.SetVisible.)
            if (panelObj != null && panelObj.activeSelf && GarageUI.GarageOpen)
            {
                HideInternal();
            }
        }

        private void ShowInternal()
        {
            if (panelObj == null)
            {
                return;
            }
            // One modal at a time — the pickers and the ring
            // popup close so they can never stack over this panel.
            MobileControls controls = MobileControls.Instance;
            if (controls != null)
            {
                controls.ClosePickers();
            }
            SkyRingCourse.ClosePopup();
            RebuildRows();
            panelObj.SetActive(true);
        }

        private void HideInternal()
        {
            if (panelObj != null)
            {
                panelObj.SetActive(false);
            }
        }

        private void BuildPanel()
        {
            panelObj = new GameObject("LoadoutPanelRoot");
            panelObj.transform.SetParent(transform, false);
            Canvas canvas = panelObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            CanvasScaler scaler = panelObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            panelObj.AddComponent<GraphicRaycaster>();
            RectTransform rootRect = panelObj.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            // Dim blocker: taps outside the panel close it.
            GameObject blockerObj = new GameObject("LoadoutBlocker");
            blockerObj.transform.SetParent(panelObj.transform, false);
            Image blockerImage = blockerObj.AddComponent<Image>();
            blockerImage.color = new Color(0f, 0f, 0f, 0.45f);
            RectTransform blockerRect = blockerObj.GetComponent<RectTransform>();
            blockerRect.anchorMin = Vector2.zero;
            blockerRect.anchorMax = Vector2.one;
            blockerRect.offsetMin = Vector2.zero;
            blockerRect.offsetMax = Vector2.zero;
            Button blockerButton = blockerObj.AddComponent<Button>();
            blockerButton.onClick.AddListener(HideInternal);

            // Centred panel.
            GameObject panel = new GameObject("LoadoutPanelBox");
            panel.transform.SetParent(panelObj.transform, false);
            Image panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0.08f, 0.10f, 0.14f, 0.95f);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(680f, 600f);
            panelRect.anchoredPosition = Vector2.zero;

            // Title.
            Text titleText = CreateLabel(panel.transform, "LOADOUT", 22);
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -14f);
            titleRect.sizeDelta = new Vector2(0f, 36f);

            // Subtitle: vehicle name + cargo tonnage.
            subtitleText = CreateLabel(panel.transform, "", 16);
            subtitleText.color = new Color(0.75f, 0.78f, 0.82f, 1f);
            RectTransform subtitleRect = subtitleText.rectTransform;
            subtitleRect.anchorMin = new Vector2(0f, 1f);
            subtitleRect.anchorMax = new Vector2(1f, 1f);
            subtitleRect.pivot = new Vector2(0.5f, 1f);
            subtitleRect.anchoredPosition = new Vector2(0f, -52f);
            subtitleRect.sizeDelta = new Vector2(0f, 26f);

            // X button, top-right of the panel.
            Button closeButton = CreatePanelButton(panel.transform, "X", 44f, 18,
                new Color(0.12f, 0.14f, 0.18f, 0.90f));
            RectTransform closeRect = closeButton.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-10f, -10f);
            closeRect.sizeDelta = new Vector2(44f, 44f);
            closeButton.onClick.AddListener(HideInternal);

            // Scrollable row list (DEST picker pattern).
            GameObject scrollObj = new GameObject("LoadoutScroll",
                typeof(RectTransform), typeof(ScrollRect));
            scrollObj.transform.SetParent(panel.transform, false);
            RectTransform scrollRectT = scrollObj.GetComponent<RectTransform>();
            scrollRectT.anchorMin = new Vector2(0f, 0f);
            scrollRectT.anchorMax = new Vector2(1f, 1f);
            scrollRectT.offsetMin = new Vector2(10f, 10f);
            scrollRectT.offsetMax = new Vector2(-10f, -92f);
            ScrollRect scroll = scrollObj.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            GameObject viewportObj = new GameObject("LoadoutViewport",
                typeof(RectTransform));
            viewportObj.transform.SetParent(scrollObj.transform, false);
            RectTransform viewportRect = viewportObj.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            Image viewportImage = viewportObj.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0f);
            viewportObj.AddComponent<RectMask2D>();

            GameObject contentObj = new GameObject("LoadoutContent",
                typeof(RectTransform));
            contentObj.transform.SetParent(viewportObj.transform, false);
            RectTransform contentRect = contentObj.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup contentLayout = contentObj.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 6f;
            contentLayout.padding = new RectOffset(4, 4, 4, 4);
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            ContentSizeFitter fitter = contentObj.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewportRect;
            scroll.content = contentRect;
            contentTransform = contentObj.transform;
        }

        private void RebuildRows()
        {
            if (contentTransform == null)
            {
                return;
            }
            for (int i = contentTransform.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(contentTransform.GetChild(i).gameObject);
            }

            GameManager gameManager = GameManager.Instance;
            string key = EquipmentLoadoutStore.KeyForCurrentVehicle();
            List<string> fitted = EquipmentLoadoutStore.FittedIds(key);
            List<string> owned = EquipmentLoadoutStore.OwnedIds;

            // Subtitle: vehicle + cargo tonnage.
            string vehicleName = gameManager != null
                ? gameManager.EffectiveVehicleData().DisplayName
                : "Vehicle";
            EconomyManager economy = EconomyManager.Instance;
            subtitleText.text = vehicleName + " — "
                + SlotEnvironments.Label(SlotEnvironments.Current)
                + " slots"
                + (economy != null
                    ? " · Cargo " + economy.CargoUsed + "/"
                        + economy.CargoCapacity
                    : "");

            // FITTED section.
            AddSectionHeader("FITTED — "
                + SlotEnvironments.Label(SlotEnvironments.Current)
                + " " + fitted.Count + "/"
                + VehicleSlots.ForKey(key).Equipment);
            if (fitted.Count == 0)
            {
                AddEmptyRow("Nothing fitted.");
            }
            else
            {
                for (int i = 0; i < fitted.Count; i++)
                {
                    EquipmentDef def = EquipmentCatalogue.Find(fitted[i]);
                    if (def == null)
                    {
                        continue;
                    }
                    string id = def.Id;
                    AddItemRow(def, "UNEQUIP", new Color(0.55f, 0.18f, 0.16f, 0.95f),
                        delegate { OnUnequipClicked(id); });
                }
            }

            // IN CARGO section: owned but not fitted on this vehicle.
            // Build #236: ownership is a COUNT — one row per distinct
            // id, showing its SPARE copies (owned minus fitted). An
            // item fitted once but owned twice still shows one cargo
            // row for the spare copy; duplicates never render as
            // duplicate rows.
            List<EquipmentDef> cargo = new List<EquipmentDef>();
            List<int> cargoCounts = new List<int>();
            int cargoTotal = 0;
            List<string> seenIds = new List<string>();
            for (int i = 0; i < owned.Count; i++)
            {
                string id = owned[i];
                if (seenIds.Contains(id))
                {
                    continue;
                }
                seenIds.Add(id);
                int spare = EquipmentLoadoutStore.OwnedCount(id);
                for (int j = 0; j < fitted.Count; j++)
                {
                    if (fitted[j] == id)
                    {
                        spare--;
                    }
                }
                if (spare < 1)
                {
                    continue;
                }
                EquipmentDef def = EquipmentCatalogue.Find(id);
                if (def != null)
                {
                    cargo.Add(def);
                    cargoCounts.Add(spare);
                    cargoTotal += spare;
                }
            }
            AddSectionHeader("IN CARGO — " + cargoTotal);
            if (cargo.Count == 0)
            {
                AddEmptyRow("Cargo hold is empty.");
            }
            else
            {
                for (int i = 0; i < cargo.Count; i++)
                {
                    EquipmentDef def = cargo[i];
                    string id = def.Id;
                    int count = cargoCounts[i];
                    AddItemRow(def, "FIT", new Color(0.16f, 0.45f, 0.20f, 0.95f),
                        delegate { OnFitClicked(id); }, count);
                }
            }
        }

        private void AddSectionHeader(string text)
        {
            GameObject go = new GameObject("LoadoutSection", typeof(RectTransform));
            go.transform.SetParent(contentTransform, false);
            Text label = CreateLabel(go.transform, text, 16);
            label.color = new Color(1f, 0.8f, 0.25f, 1f);
            label.alignment = TextAnchor.MiddleLeft;
            RectTransform rect = label.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, 30f);
            LayoutElement element = go.AddComponent<LayoutElement>();
            element.preferredHeight = 30f;
        }

        private void AddEmptyRow(string text)
        {
            GameObject go = new GameObject("LoadoutEmpty", typeof(RectTransform));
            go.transform.SetParent(contentTransform, false);
            Text label = CreateLabel(go.transform, text, 14);
            label.color = new Color(0.65f, 0.68f, 0.72f, 1f);
            label.alignment = TextAnchor.MiddleLeft;
            RectTransform rect = label.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(8f, 0f);
            rect.sizeDelta = new Vector2(0f, 28f);
            LayoutElement element = go.AddComponent<LayoutElement>();
            element.preferredHeight = 28f;
        }

        private void AddItemRow(EquipmentDef def, string actionLabel, Color actionColor,
            UnityEngine.Events.UnityAction onAction, int count = 0)
        {
            GameObject row = new GameObject("LoadoutRow", typeof(RectTransform));
            row.transform.SetParent(contentTransform, false);
            Image rowImage = row.AddComponent<Image>();
            rowImage.color = new Color(0.12f, 0.14f, 0.18f, 0.85f);
            LayoutElement element = row.AddComponent<LayoutElement>();
            element.preferredHeight = 52f;

            // Build #236: a cargo row shows its spare-copy count
            // ("×3"); fitted rows pass no count and show the plain
            // name (one row per fitted copy).
            Text nameText = CreateLabel(row.transform,
                count > 1 ? def.Name + " ×" + count : def.Name, 16);
            nameText.alignment = TextAnchor.MiddleLeft;
            RectTransform nameRect = nameText.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0.5f);
            nameRect.anchorMax = new Vector2(0f, 0.5f);
            nameRect.pivot = new Vector2(0f, 0.5f);
            nameRect.anchoredPosition = new Vector2(10f, 12f);
            nameRect.sizeDelta = new Vector2(500f, 24f);

            Text effectText = CreateLabel(row.transform,
                GarageUI.EquipmentEffectSummary(def) + "  ·  "
                + GarageUI.EquipmentCategoryLabel(def.Category), 12);
            effectText.color = new Color(0.70f, 0.73f, 0.77f, 1f);
            effectText.alignment = TextAnchor.MiddleLeft;
            RectTransform effectRect = effectText.rectTransform;
            effectRect.anchorMin = new Vector2(0f, 0.5f);
            effectRect.anchorMax = new Vector2(0f, 0.5f);
            effectRect.pivot = new Vector2(0f, 0.5f);
            effectRect.anchoredPosition = new Vector2(10f, -12f);
            effectRect.sizeDelta = new Vector2(500f, 20f);

            Button actionButton = CreatePanelButton(row.transform, actionLabel, 40f, 14, actionColor);
            RectTransform actionRect = actionButton.GetComponent<RectTransform>();
            actionRect.anchorMin = new Vector2(1f, 0.5f);
            actionRect.anchorMax = new Vector2(1f, 0.5f);
            actionRect.pivot = new Vector2(1f, 0.5f);
            actionRect.anchoredPosition = new Vector2(-10f, 0f);
            actionRect.sizeDelta = new Vector2(110f, 40f);
            actionButton.onClick.AddListener(onAction);
        }

        private void OnFitClicked(string equipmentId)
        {
            AudioManager.PlayClick();
            EquipmentDef def = EquipmentCatalogue.Find(equipmentId);
            if (def == null)
            {
                return;
            }
            string key = EquipmentLoadoutStore.KeyForCurrentVehicle();
            // Build #496 (Jesse): manual FIT — empty category
            // spot, or a strictly higher-tier swap displacing
            // the fitted same-category item to cargo.
            // Equal/lower: unequip first, as build #487.
            EquipmentDef displaced;
            bool fittedNow = EquipmentLoadoutStore
                .FitOrHigherTierSwap(key, equipmentId,
                    SlotEnvironments.Current, out displaced,
                    out _);
            string replacedName = fittedNow && displaced != null
                ? displaced.Name : null;
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.PersistEquipment();
            }
            ReapplyEquipmentToLiveVehicle();
            RebuildRows();
            // Build #496 (Jesse): an occupied category spot
            // refuses an equal/lower-tier item; name the
            // fitted item that must be unequipped first.
            string occupantName = null;
            if (!fittedNow)
            {
                for (int e = 0; e < SlotEnvironments.All.Length
                    && occupantName == null; e++)
                {
                    System.Collections.Generic.List<EquipmentDef> same =
                        EquipmentLoadoutStore.FittedOfCategory(key,
                            def.Category, SlotEnvironments.All[e]);
                    for (int j = 0; j < same.Count; j++)
                    {
                        if (same[j].Id != def.Id)
                        {
                            occupantName = same[j].Name;
                            break;
                        }
                    }
                }
            }
            ShowToast(fittedNow
                ? replacedName != null
                    ? "Fitted " + def.Name + " — replaced "
                        + replacedName + " (it goes to cargo)."
                    : "Fitted " + def.Name + "."
                : occupantName != null
                    ? occupantName + " is fitted in that spot — "
                        + "unequip it first (only a higher-tier "
                        + "item swaps in automatically)."
                    : SlotEnvironments.Label(SlotEnvironments.Current)
                        + " equipment slots are full — unequip one first.");
        }

        private void OnUnequipClicked(string equipmentId)
        {
            AudioManager.PlayClick();
            string key = EquipmentLoadoutStore.KeyForCurrentVehicle();
            EquipmentLoadoutStore.Unequip(key, equipmentId);
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.PersistEquipment();
            }
            ReapplyEquipmentToLiveVehicle();
            RebuildRows();
            ShowToast("Unequipped.");
        }

        /// <summary>GarageUI.ReapplyEquipmentToLiveVehicle, exactly:
        /// rebuild the live player vehicle from its upgraded +
        /// equipped stats, so a fit / unequip takes effect at once
        /// instead of waiting for the next respawn.</summary>
        private static void ReapplyEquipmentToLiveVehicle()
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

        private static void ShowToast(string message)
        {
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(message, 2f);
            }
        }

        private static Font UiFont()
        {
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static Text CreateLabel(Transform parent, string content, int fontSize)
        {
            GameObject go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.font = UiFont();
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = content;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreatePanelButton(Transform parent, string label, float height,
            int fontSize, Color color)
        {
            GameObject go = new GameObject("PanelButton");
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = new Color(
                Mathf.Min(1f, color.r + 0.12f), Mathf.Min(1f, color.g + 0.12f),
                Mathf.Min(1f, color.b + 0.12f), color.a);
            colors.pressedColor = new Color(0.85f, 0.55f, 0.10f, 0.95f);
            button.colors = colors;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(110f, height);
            Text labelText = CreateLabel(go.transform, label, fontSize);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }
    }
}
