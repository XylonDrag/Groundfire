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
        private Font font;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            Ensure();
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
            bool showButton = false;
            if (KaamoPirateOutposts.IsOwned && GarageUI.GarageOpen && GarageUI.Instance != null
                && GameManager.Instance != null && GameManager.CurrentWorld == WorldId.Kaamo
                && GarageUI.Instance.CurrentGarageTown == TownId.KaamoJackpot)
            {
                showButton = true;
            }
            if (storageButtonGO != null && storageButtonGO.activeSelf != showButton)
            {
                storageButtonGO.SetActive(showButton);
            }
            if (!showButton && panelGO != null && panelGO.activeSelf)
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
                new Color(0.12f, 0.12f, 0.18f, 0.95f), new Color(0.85f, 0.65f, 0.15f),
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

            GameObject panel = CreatePanel(panelGO.transform, new Color(0.08f, 0.08f, 0.12f, 0.98f), "Panel");
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(720f, 560f);
            VerticalLayoutGroup layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(16, 16, 14, 14);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            GameObject titleGO = CreateLabel(panel.transform, "KAAMO CLUB — YOUR STATION", 26,
                new Color(0.85f, 0.65f, 0.15f));
            LayoutElement titleSize = titleGO.AddComponent<LayoutElement>();
            titleSize.minHeight = 36f;

            GameObject subGO = CreateLabel(panel.transform,
                "Stored items stay here until you take them back. Taking back is free.", 18, Color.white);
            LayoutElement subSize = subGO.AddComponent<LayoutElement>();
            subSize.minHeight = 28f;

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
            viewportGO.AddComponent<Mask>().showMaskGraphic = false;
            Image viewportImage = viewportGO.AddComponent<Image>();
            viewportImage.color = new Color(0f, 0f, 0f, 0f);
            scroll.viewport = viewportRect;

            GameObject contentGO = new GameObject("Content", typeof(RectTransform));
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRect = contentGO.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.offsetMin = new Vector2(0f, 0f);
            contentRect.offsetMax = new Vector2(0f, 0f);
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
                new Color(0.12f, 0.12f, 0.18f, 0.95f), Color.white,
                delegate { panelGO.SetActive(false); });
            LayoutElement closeSize = closeGO.AddComponent<LayoutElement>();
            closeSize.minHeight = 56f;

            panelGO.SetActive(false);
        }

        private void OpenPanel()
        {
            RebuildRows();
            if (panelGO != null)
            {
                panelGO.SetActive(true);
            }
        }

        private void RebuildRows()
        {
            if (contentRoot == null)
            {
                return;
            }
            for (int i = contentRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(contentRoot.GetChild(i).gameObject);
            }

            // Stored first (TAKE), then storable (STORE), per section.
            AddSection("STORED — EQUIPMENT");
            for (int i = 0; i < KaamoClubStorage.StoredEquipment.Count; i++)
            {
                string id = KaamoClubStorage.StoredEquipment[i];
                AddRow(KaamoClubStorage.EquipmentDisplayName(id), "TAKE",
                    delegate { KaamoClubStorage.TakeEquipment(id); RebuildRows(); });
            }
            AddSection("STORED — WEAPONS");
            for (int i = 0; i < KaamoClubStorage.StoredWeapons.Count; i++)
            {
                string id = KaamoClubStorage.StoredWeapons[i];
                AddRow(KaamoClubStorage.WeaponDisplayName(id), "TAKE",
                    delegate { KaamoClubStorage.TakeWeapon(id); RebuildRows(); });
            }
            AddSection("STORED — SHIPS");
            for (int i = 0; i < KaamoClubStorage.StoredVehicles.Count; i++)
            {
                VehicleSaveData entry = KaamoClubStorage.StoredVehicles[i];
                AddRow(KaamoClubStorage.VehicleDisplayName(entry.id), "TAKE",
                    delegate { KaamoClubStorage.TakeVehicle(entry.id); RebuildRows(); });
            }
            for (int i = 0; i < KaamoClubStorage.StoredModVehicles.Count; i++)
            {
                string modId = KaamoClubStorage.StoredModVehicles[i];
                AddRow(KaamoClubStorage.ModVehicleDisplayName(modId), "TAKE",
                    delegate { KaamoClubStorage.TakeModVehicle(modId); RebuildRows(); });
            }
            AddSection("STORED — COMMODITIES");
            for (int i = 0; i < KaamoClubStorage.StoredCommodities.Count; i++)
            {
                CargoEntry entry = KaamoClubStorage.StoredCommodities[i];
                AddRow(CommodityData.DisplayName(entry.commodity) + " x" + entry.qty, "TAKE",
                    delegate
                    {
                        if (!KaamoClubStorage.TakeCommodity(entry.commodity) && HUD.IsCreated)
                        {
                            HUD.Instance.ShowMessage("Not enough cargo room to take that back.", 3f);
                        }
                        RebuildRows();
                    });
            }

            AddSection("STORE — EQUIPMENT (owned, not fitted)");
            List<string> ownedEquipment = EquipmentLoadoutStore.OwnedIds;
            if (ownedEquipment != null)
            {
                for (int i = 0; i < ownedEquipment.Count; i++)
                {
                    string id = ownedEquipment[i];
                    if (!KaamoClubStorage.CanStoreEquipment(id))
                    {
                        continue;
                    }
                    AddRow(KaamoClubStorage.EquipmentDisplayName(id), "STORE",
                        delegate { KaamoClubStorage.StoreEquipment(id); RebuildRows(); });
                }
            }
            AddSection("STORE — WEAPONS (owned, not fitted)");
            List<string> ownedWeapons = WeaponLoadoutStore.OwnedIds;
            if (ownedWeapons != null)
            {
                for (int i = 0; i < ownedWeapons.Count; i++)
                {
                    string id = ownedWeapons[i];
                    if (!KaamoClubStorage.CanStoreWeapon(id))
                    {
                        continue;
                    }
                    AddRow(KaamoClubStorage.WeaponDisplayName(id), "STORE",
                        delegate { KaamoClubStorage.StoreWeapon(id); RebuildRows(); });
                }
            }
            AddSection("STORE — SHIPS (owned, not the current one)");
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.OwnedVehicles != null)
            {
                for (int i = 0; i < gm.OwnedVehicles.Count; i++)
                {
                    VehicleId vehicleId = gm.OwnedVehicles[i].id;
                    if (!KaamoClubStorage.CanStoreVehicle(vehicleId))
                    {
                        continue;
                    }
                    AddRow(KaamoClubStorage.VehicleDisplayName(vehicleId), "STORE",
                        delegate { KaamoClubStorage.StoreVehicle(vehicleId); RebuildRows(); });
                }
            }
            AddSection("STORE — COMMODITIES (whole stack)");
            EconomyManager economy = EconomyManager.Instance;
            if (economy != null)
            {
                foreach (CommodityId commodity in Enum.GetValues(typeof(CommodityId)))
                {
                    if (!KaamoClubStorage.CanStoreCommodity(commodity))
                    {
                        continue;
                    }
                    int qty = economy.GetCargo(commodity);
                    AddRow(CommodityData.DisplayName(commodity) + " x" + qty, "STORE",
                        delegate { KaamoClubStorage.StoreCommodity(commodity); RebuildRows(); });
                }
            }

            if (contentRoot.childCount == 0)
            {
                AddRow("Nothing stored, nothing to store.", null, null);
            }
        }

        private void AddSection(string title)
        {
            GameObject labelGO = CreateLabel(contentRoot, title, 20, new Color(0.85f, 0.65f, 0.15f));
            LayoutElement size = labelGO.AddComponent<LayoutElement>();
            size.minHeight = 30f;
        }

        private void AddRow(string name, string buttonLabel, Action onTap)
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

            GameObject nameGO = CreateLabel(rowGO.transform, name, 20, Color.white);
            LayoutElement nameSize = nameGO.AddComponent<LayoutElement>();
            nameSize.flexibleWidth = 1f;
            nameSize.minHeight = 48f;

            if (buttonLabel != null && onTap != null)
            {
                GameObject buttonGO = CreateButton(rowGO.transform, buttonLabel, 20,
                    new Color(0.12f, 0.12f, 0.18f, 0.95f), Color.white, onTap);
                LayoutElement buttonSize = buttonGO.AddComponent<LayoutElement>();
                buttonSize.minWidth = 110f;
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