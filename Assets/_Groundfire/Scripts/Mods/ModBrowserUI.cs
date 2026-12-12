using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// In-game mod browser (Groundfire mod system, 2026-11-28).
    /// Standalone code-built canvas (legacy UnityEngine.UI, Arial,
    /// 1280x720 reference — same pattern as MainMenuUI/GarageUI),
    /// sorting order 110 so it sits above the garage (100) and the
    /// main menu (60). Reachable from the main menu (MODS button) and
    /// from the garage (Mods tab).
    ///
    /// Lists installed mods (name + status), tap BUY/EQUIP to buy or
    /// select one. RESCAN re-reads the Mods folder. IMPORT FILES
    /// attempts the Android system file picker (ACTION_GET_CONTENT);
    /// see TryOpenFilePicker — the picker is best-effort only.
    ///
    /// PRIMARY import path (documented in the UI): drop a mod folder
    /// — or a .zip of one — into the Groundfire/Mods folder on the
    /// device, then tap RESCAN. A mod folder needs a mesh (.obj,
    /// .aem or .glb) and optionally textures (.png/.jpg/.aei) and a
    /// mod.json (name/price/stats). A GLB's embedded texture is
    /// used when the folder has no diffuse file of its own.
    /// </summary>
    public class ModBrowserUI : MonoBehaviour
    {
        private static ModBrowserUI instance;
        public static ModBrowserUI Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("ModBrowserUI");
                    instance = go.AddComponent<ModBrowserUI>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }
        public bool IsShowing { get; private set; }

        private GameObject canvasObj;
        private Transform contentRoot;
        private Text statusText;
        private Text pathText;
        private Font defaultFont;
        // Build #360 (Jesse): Owned / For Sale filter, like the
        // hangar lists. 0 = All, 1 = Owned, 2 = For Sale (not
        // owned yet — BUY / GET (FREE) rows). Reset on Show.
        private int ownershipFilter;

        private static readonly Color panelColor = new Color(0.10f, 0.10f, 0.12f, 0.97f);
        private static readonly Color rowColor = new Color(0.16f, 0.16f, 0.19f, 1.0f);
        private static readonly Color rowSelectedColor = new Color(0.25f, 0.35f, 0.45f, 1.0f);
        private static readonly Color textColor = new Color(0.92f, 0.92f, 0.90f, 1.0f);
        private static readonly Color mutedColor = new Color(0.65f, 0.65f, 0.62f, 1.0f);
        private static readonly Color messageColor = new Color(1.0f, 0.85f, 0.30f, 1.0f);
        private static readonly Color buttonNormal = new Color(0.22f, 0.24f, 0.28f, 1.0f);
        private static readonly Color buyColor = new Color(0.15f, 0.45f, 0.25f, 1.0f);
        private static readonly Color closeColor = new Color(0.50f, 0.18f, 0.16f, 1.0f);

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            BuildUI();
            SetVisible(false);
        }

        public void Show()
        {
            ownershipFilter = 0;
            IsShowing = true;
            ModManager.Scan();
            Refresh();
            SetVisible(true);
        }

        public void Hide()
        {
            IsShowing = false;
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            if (canvasObj != null)
            {
                canvasObj.SetActive(visible);
            }
        }

        public void Refresh()
        {
            if (contentRoot == null)
            {
                return;
            }
            for (int i = contentRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(contentRoot.GetChild(i).gameObject);
            }
            if (pathText != null)
            {
                pathText.text = "Mods folder: " + ModManager.ModsRoot;
            }
            if (ModManager.Mods.Count == 0)
            {
                AddInfoRow("No mods installed yet. Drop a mod folder into the Mods folder above, then tap RESCAN.");
                return;
            }
            // Build #360 (Jesse): All / Owned / For Sale chips
            // with counts.
            int ownedMods = 0;
            for (int i = 0; i < ModManager.Mods.Count; i++)
            {
                if (ModManager.IsOwned(ModManager.Mods[i].Id)) ownedMods++;
            }
            string[] filterLabels = new string[]
            {
                "All (" + ModManager.Mods.Count + ")",
                "Owned (" + ownedMods + ")",
                "For Sale (" + (ModManager.Mods.Count - ownedMods) + ")"
            };
            GameObject filterRow = AddRow(rowColor, 64f);
            for (int f = 0; f < filterLabels.Length; f++)
            {
                int filter = f;
                Button chip = CreateButton(filterRow.transform, filterLabels[f], 18,
                    f == ownershipFilter ? rowSelectedColor : buttonNormal,
                    delegate { ownershipFilter = filter; Refresh(); });
                LayoutElement chipSize = chip.gameObject.AddComponent<LayoutElement>();
                chipSize.minHeight = 56f;
                chipSize.flexibleWidth = 1f;
            }
            int shownMods = 0;
            for (int i = 0; i < ModManager.Mods.Count; i++)
            {
                ModVehicleDef def = ModManager.Mods[i];
                bool owned = ModManager.IsOwned(def.Id);
                if (ownershipFilter == 1 && !owned) continue;
                if (ownershipFilter == 2 && owned) continue;
                shownMods++;
                bool selected = ModManager.SelectedModId == def.Id;
                string stats = def.DisplayName
                    + "\nTop speed " + def.TopSpeed + " m/s   Armor " + def.MaxHealth
                    + " HP   Cargo " + def.CargoCapacity + "   Weapon: " + def.WeaponName
                    + " (" + def.MeshKind + ")";
                // 2026-12-01: per-mod music — show which mods carry
                // their own background track (mod.json "music").
                if (!string.IsNullOrEmpty(def.MusicPath))
                {
                    stats += "\nMusic: " + Path.GetFileName(def.MusicPath);
                }
                if (selected)
                {
                    stats += "\nCURRENT VEHICLE";
                }
                else if (owned)
                {
                    stats += "\nOwned";
                }
                else
                {
                    stats += def.Price > 0 ? "\nPrice: " + def.Price + " cr" : "\nFree";
                }

                GameObject rowGO = AddRow(selected ? rowSelectedColor : rowColor, 110f);
                // 2026-11-29 chip icons: same resolver as the garage
                // rows — icon from inside the mod folder, else a
                // shipped icon by mod id, else the generic chip.
                VehicleIcons.AddIconChip(rowGO.transform, VehicleIcons.ForMod(def));
                Text info = CreateText(rowGO.transform, stats, 20, textColor, TextAnchor.MiddleLeft);
                LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
                infoSize.flexibleWidth = 1f;

                ModVehicleDef rowDef = def;
                if (!owned)
                {
                    string label = def.Price > 0 ? "BUY " + def.Price + " cr" : "GET (FREE)";
                    Button buyButton = CreateButton(rowGO.transform, label, 22, buyColor,
                        delegate { BuyAndEquip(rowDef); });
                    AddFixedSize(buyButton.gameObject, 200f, 64f);
                    GameManager gm = GameManager.Instance;
                    buyButton.interactable = gm == null || gm.Credits >= def.Price;
                }
                else if (!selected)
                {
                    Button equipButton = CreateButton(rowGO.transform, "EQUIP", 22, buttonNormal,
                        delegate { Equip(rowDef); });
                    AddFixedSize(equipButton.gameObject, 150f, 64f);
                }
                else
                {
                    Text current = CreateText(rowGO.transform, "EQUIPPED", 22, messageColor, TextAnchor.MiddleCenter);
                    AddFixedSize(current.gameObject, 150f, 64f);
                }
            }
            if (shownMods == 0)
            {
                AddInfoRow(ownershipFilter == 1
                    ? "No owned mods yet — tap All or For Sale."
                    : "Every installed mod is already owned.");
            }
        }

        private void BuyAndEquip(ModVehicleDef def)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null)
            {
                return;
            }
            if (def.Price > 0 && !gm.SpendCredits(def.Price))
            {
                ShowStatus("Not enough credits for " + def.DisplayName + ".");
                return;
            }
            ModManager.MarkOwned(def.Id);
            Equip(def);
        }

        private void Equip(ModVehicleDef def)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null)
            {
                return;
            }
            if (!ModManager.IsOwned(def.Id))
            {
                ShowStatus("Buy " + def.DisplayName + " first.");
                return;
            }
            gm.SetCurrentModVehicle(def.Id);
            ShowStatus("Equipped " + def.DisplayName + ".");
            Refresh();
        }

        private void Rescan()
        {
            ModManager.Scan();
            Refresh();
            ShowStatus("Rescanned — " + ModManager.Mods.Count + " mod(s) found.");
        }

        /// <summary>
        /// Attempts the Android system file picker (ACTION_GET_CONTENT)
        /// so Jesse can pick a .obj/.aem + textures and have them
        /// copied into the Mods folder.
        ///
        /// BEST-EFFORT ONLY, and NOT the primary import path: plain
        /// Unity C# cannot receive the picker's result — there is no
        /// onActivityResult without a native Android plugin, so a file
        /// picked here cannot be copied by this code. The picker is
        /// launched as a convenience (to browse to the files); the
        /// supported route is the Mods folder + RESCAN, which the hint
        /// text on this screen explains. Any failure (including
        /// non-Android) falls back to that route with a status line.
        /// </summary>
        private void TryOpenFilePicker()
        {
            if (Application.platform != RuntimePlatform.Android)
            {
                ShowStatus("File picker is Android-only. On this device, copy mod folders into the Mods folder and tap RESCAN.");
                return;
            }
            try
            {
                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaObject intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.GET_CONTENT"))
                {
                    intent.Call<AndroidJavaObject>("setType", "*/*");
                    intent.Call<AndroidJavaObject>("addCategory", "android.intent.category.OPENABLE");
                    activity.Call("startActivity", intent);
                }
                ShowStatus("Picker opened. NOTE: Unity cannot receive the picked file without a native plugin — copy the files into the Mods folder and tap RESCAN.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ModBrowserUI] File picker failed: " + e.Message);
                ShowStatus("Picker unavailable — copy mod folders into the Mods folder and tap RESCAN.");
            }
        }

        private void ShowStatus(string message)
        {
            if (statusText != null)
            {
                statusText.text = message;
            }
        }

        // ---------- code-built UI (legacy UnityEngine.UI only) ----------

        private void BuildUI()
        {
            defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            canvasObj = new GameObject("ModBrowserCanvas", typeof(RectTransform));
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            GameObject dimGO = CreatePanel(canvasObj.transform, new Color(0f, 0f, 0f, 0.55f), "Dim");
            RectTransform dimRect = dimGO.GetComponent<RectTransform>();
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;

            GameObject mainGO = CreatePanel(dimGO.transform, panelColor, "MainPanel");
            RectTransform mainRect = mainGO.GetComponent<RectTransform>();
            mainRect.anchorMin = new Vector2(0.02f, 0.03f);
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

            // Header row: title + close.
            GameObject headerGO = new GameObject("Header", typeof(RectTransform));
            headerGO.transform.SetParent(mainGO.transform, false);
            HorizontalLayoutGroup headerLayout = headerGO.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = true;
            LayoutElement headerSize = headerGO.AddComponent<LayoutElement>();
            headerSize.minHeight = 60f;
            headerSize.flexibleHeight = 0f;

            Text title = CreateText(headerGO.transform, "MOD VEHICLES", 28, textColor, TextAnchor.MiddleLeft);
            LayoutElement titleSize = title.gameObject.AddComponent<LayoutElement>();
            titleSize.flexibleWidth = 1f;
            titleSize.minHeight = 56f;

            Button closeButton = CreateButton(headerGO.transform, "CLOSE", 22, closeColor, Hide);
            LayoutElement closeSize = closeButton.gameObject.AddComponent<LayoutElement>();
            closeSize.minWidth = 150f;
            closeSize.minHeight = 56f;

            Text hint = CreateText(mainGO.transform,
                "How to add mods: drop a folder — or a .zip of one — with a mesh (.obj, .aem or .glb), plus textures (.png/.jpg/.aei) and an optional mod.json, into the Mods folder below, then tap RESCAN. A GLB can carry its own texture inside.",
                20, mutedColor, TextAnchor.MiddleLeft);
            LayoutElement hintSize = hint.gameObject.AddComponent<LayoutElement>();
            hintSize.minHeight = 56f;
            hintSize.flexibleHeight = 0f;

            pathText = CreateText(mainGO.transform, "", 18, mutedColor, TextAnchor.MiddleLeft);
            LayoutElement pathSize = pathText.gameObject.AddComponent<LayoutElement>();
            pathSize.minHeight = 32f;
            pathSize.flexibleHeight = 0f;

            // Button row: rescan / import / close handled by header.
            GameObject buttonRowGO = new GameObject("ButtonRow", typeof(RectTransform));
            buttonRowGO.transform.SetParent(mainGO.transform, false);
            HorizontalLayoutGroup buttonLayout = buttonRowGO.AddComponent<HorizontalLayoutGroup>();
            buttonLayout.spacing = 10f;
            buttonLayout.childControlWidth = true;
            buttonLayout.childControlHeight = true;
            buttonLayout.childForceExpandWidth = false;
            buttonLayout.childForceExpandHeight = true;
            LayoutElement buttonRowSize = buttonRowGO.AddComponent<LayoutElement>();
            buttonRowSize.minHeight = 64f;
            buttonRowSize.flexibleHeight = 0f;

            Button rescanButton = CreateButton(buttonRowGO.transform, "RESCAN", 22, buttonNormal, Rescan);
            AddFixedSize(rescanButton.gameObject, 180f, 60f);
            Button importButton = CreateButton(buttonRowGO.transform, "IMPORT FILES", 22, buttonNormal, TryOpenFilePicker);
            AddFixedSize(importButton.gameObject, 220f, 60f);
            statusText = CreateText(buttonRowGO.transform, "", 20, messageColor, TextAnchor.MiddleLeft);
            LayoutElement statusSize = statusText.gameObject.AddComponent<LayoutElement>();
            statusSize.flexibleWidth = 1f;
            statusSize.minHeight = 56f;

            BuildContentScroll(mainGO.transform);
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
            // 2026-11-29 fix3: RectMask2D, not stencil Mask — the Mask hid
            // all scroll content on the phone (same root cause as
            // GarageUI BuildContentScroll); RectMask2D needs no stencil.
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
        }

        private GameObject AddRow(Color bg, float minHeight)
        {
            GameObject rowGO = new GameObject("Row", typeof(RectTransform));
            rowGO.transform.SetParent(contentRoot, false);
            Image image = rowGO.AddComponent<Image>();
            image.color = bg;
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
            GameObject rowGO = AddRow(rowColor, 56f);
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

        private Button CreateButton(Transform parent, string label, int fontSize, Color normalColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject buttonGO = new GameObject("Button", typeof(RectTransform));
            buttonGO.transform.SetParent(parent, false);
            Image image = buttonGO.AddComponent<Image>();
            image.color = normalColor;
            Button button = buttonGO.AddComponent<Button>();
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = normalColor;
            colors.highlightedColor = new Color(0.32f, 0.35f, 0.42f, 1.0f);
            colors.pressedColor = new Color(0.15f, 0.17f, 0.21f, 1.0f);
            colors.disabledColor = new Color(0.13f, 0.13f, 0.14f, 1.0f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.1f;
            button.colors = colors;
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
