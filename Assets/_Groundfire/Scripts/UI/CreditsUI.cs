using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Credits (2026-11-29, Jesse): a scrollable in-game credits screen
    /// listing every author of every downloaded asset, plus the
    /// non-commercial / fan-made content in the game. Opened from the
    /// main menu CREDITS button.
    ///
    /// THE DATA LIVES IN ONE PLACE: <see cref="CreditsData.Entries"/>.
    /// Adding a future asset is a one-line change there — nothing in
    /// the UI code needs editing. Never guess an author: unknown stays
    /// "Author unknown".
    ///
    /// Authors verified from each file's own metadata (GLB asset.extras
    /// or the Sketchfab page): Sci-Fi Hanger — dylanheyes (CC-BY-4.0);
    /// Chernovan Nemesis — Swiss_Fox (CC-BY-NC-4.0); Lamborghini Terzo
    /// Millennio — SDC PERFORMANCE (CC-BY-NC-4.0); Merc Hovercar and
    /// Cyberpunk Hovercar — Karol Miklas (CC-BY-SA-4.0); Flying Car —
    /// skartemka (CC-BY-4.0); Sci-fi Car — Scarecrow_original
    /// (CC-BY-4.0); Cyberpunk Car — Truck — Sweet (CC-BY; the page
    /// says made by @Raffey); TRON citizen car — jimy-byerley
    /// (CC-BY-SA-4.0); Warthog — McCarthy3D (CC-BY); Flying-retro
    /// car — ErhensPrototype (CC-BY-4.0); Future car — Saqib.8031
    /// (CC-BY-4.0); Whaler future cars pack — Smileyhisart
    /// (CC-BY-4.0); Cyberpunk Car — Mert Tetik (CC-BY-4.0);
    /// Cyberpunk Car — rustard (CC-BY-4.0; a different model from
    /// Mert Tetik's Cyberpunk Car — same title, different author);
    /// Corvette moduled concept future car — kytyji (Sketchfab
    /// Standard, not a Creative Commons license); DeLorean Time
    /// Machine Police Car — Hover Mode — Sea Land Air (CC-BY-4.0);
    /// Futuristic Muscle car (Launch Control Ready) — Jungle Jim
    /// (CC-BY-4.0). Magic School Bus — Jesse (his own model; the
    /// source file was re-exported with trimesh, which stripped the
    /// author — credited per Jesse's own word, 2026-11-29). The Batmobile and
    /// DeLorean fan models name no original author in their files or
    /// notes (both OBJs say only "converted by Batman's Model
    /// Converter"), so they are "Author unknown". The Batman 1989
    /// Battle Medley is Jesse's own work (medley by Jesse; original
    /// 1989 score by Danny Elfman). Game created by Jesse Middleton
    /// A.K.A. Batman — a non-commercial fan project.
    ///
    /// Warthog note: the GLB was still downloading when this list was
    /// written — its entry comes from the Sketchfab page (author
    /// McCarthy3D, CC Attribution). The Cyberpunk Car — Truck is in
    /// the same boat (GLB not downloaded yet; entry from the Sketchfab
    /// page: uploader Sweet, CC Attribution, "Made by @Raffey").
    /// Verify both files' own asset.extras against these entries
    /// when the GLBs land.
    ///
    /// UI: legacy UnityEngine.UI only, built in code (same pattern as
    /// MainMenuUI / GarageUI). Arial via GetBuiltinResource, like the
    /// rest of the UI — it resolves on device; in the Editor it throws,
    /// which is the known quirk, not a game bug. The panel is a
    /// ScrollRect with one rich-text Text, so it reads on a phone in
    /// landscape; the full-screen dim blocks touches to the menu
    /// underneath. No scene edit needed: the singleton creates itself
    /// lazily from the main menu button (same as MainMenuUI.Instance).
    /// </summary>
    public static class CreditsData
    {
        public struct CreditEntry
        {
            public string Section;
            public string Asset;
            public string Author;
            public string License;
            public string Source;
            public string Note;

            public CreditEntry(string section, string asset, string author,
                string license, string source, string note)
            {
                Section = section;
                Asset = asset;
                Author = author;
                License = license;
                Source = source;
                Note = note;
            }
        }

        // ONE list — the whole credits screen is built from this.
        public static readonly CreditEntry[] Entries = new CreditEntry[]
        {
            new CreditEntry("THE GAME",
                "Groundfire", "Jesse", "Non-commercial fan project", "",
                "Game created by Jesse Middleton A.K.A. Batman"),
            // 2026-11-30 (Jesse, his wording): "Made using Muse,
            // used by my AI known as Jewel".
            new CreditEntry("THE GAME",
                "Made using Muse", "Jewel", "Non-commercial fan project", "",
                "Made using Muse, used by Jesse's AI known as Jewel"),
            new CreditEntry("MUSIC",
                "Batman 1989 Battle Medley", "Jesse", "Non-commercial fan work", "",
                "Medley by Jesse — original 1989 score by Danny Elfman"),
            new CreditEntry("DOWNLOADED MODELS",
                "Sci-Fi Hanger", "dylanheyes", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/sci-fi-hanger-8f10be0e8b5644e1845a2a5f12af5d6c", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "1989 Batmobile", "Author unknown", "Non-commercial fan work", "",
                "Fan-made model — original author not recorded"),
            new CreditEntry("DOWNLOADED MODELS",
                "1985 DeLorean DMC-12 Time Machine", "Author unknown", "Non-commercial fan work", "",
                "Fan-made model (Back to the Future) — original author not recorded"),
            new CreditEntry("DOWNLOADED MODELS",
                "Chernovan Nemesis", "Swiss_Fox", "CC-BY-NC-4.0 (non-commercial)",
                "https://sketchfab.com/3d-models/chernovan-nemesis-c6c91c73e93444f4b72d6c24db778e73", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Lamborghini Terzo Millennio", "SDC PERFORMANCE\u2122\uFE0F", "CC-BY-NC-4.0 (non-commercial)",
                "https://sketchfab.com/3d-models/free-lamborghini-terzo-millennio-7ad3dffa9d344c3c978eafcc220cb709", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Merc Hovercar", "Karol Miklas", "CC-BY-SA-4.0",
                "https://sketchfab.com/3d-models/free-merc-hovercar-oFfjKlslHqXgtKdKqEtpffmSv6h", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Cyberpunk Hovercar", "Karol Miklas", "CC-BY-SA-4.0",
                "https://sketchfab.com/3d-models/free-cyberpunk-hovercar-3205b1075bb44ffc826bce0c2a04d74c", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Flying Car", "skartemka", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/flying-car-d0efc1fe6c5c419896fe239d85c5e589", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Sci-fi Car", "Scarecrow_original", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/sci-fi-car-6531d5ad6b5e47d2ae31b27f55f90bd7", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Cyberpunk Car — Truck", "Sweet (@sweetmarni)", "CC-BY (CC Attribution)",
                "https://sketchfab.com/3d-models/cyberpunk-car-truck-fb1a7c81e37b47fbb6f79bd198b639aa",
                "Made by @Raffey (per the Sketchfab page)"),
            new CreditEntry("DOWNLOADED MODELS",
                "TRON citizen car", "jimy-byerley", "CC-BY-SA-4.0",
                "https://sketchfab.com/3d-models/tron-citizen-car-5c9c5fcf01114dfd9ce516929b4c69ab", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Warthog — Standard Edition", "McCarthy3D", "CC-BY (CC Attribution)",
                "https://sketchfab.com/3d-models/warthog-standard-edition-e2d23c845eb34df2a286915890bb621a", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Flying-retro car", "ErhensPrototype", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/flying-retro-car-c31bf03c71a0466e9c46853d6875d355", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Future car", "Saqib.8031", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/future-car-from-yt-saqib8031-a378577733754e96930c8f5ed723dced", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Whaler future cars pack", "Smileyhisart", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/whaler-future-cars-pack-0b120f47fef44bb5a8f9f87db63b6a14", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Cyberpunk Car", "Mert Tetik", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/cyberpunk-car-ae4c8e8009224158b7700435c4f536c4", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Cyberpunk Car", "rustard", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/cyberpunk-car-9e200b8898184b50ac01235d855b289c",
                "Different model from the Cyberpunk Car by Mert Tetik"),
            new CreditEntry("DOWNLOADED MODELS",
                "Corvette moduled concept future car", "kytyji", "Sketchfab Standard",
                "https://sketchfab.com/3d-models/corvette-moduled-concept-future-car-ab5f2ff0f3ba47d6a410e4cb63724c73", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "DeLorean Time Machine Police Car — Hover Mode", "Sea Land Air", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/delorean-time-machine-police-car-hover-mode-5187d91cf77244fd9718933f57efc100", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Futuristic Muscle car (Launch Control Ready)", "Jungle Jim", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/futuristic-muscle-car-launch-control-ready-47d7ffa796d84d1bbdebe9a007028e0e", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Magic School Bus", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse — author stripped by a trimesh re-export of the source file"),
            new CreditEntry("BUILT IN-GAME",
                "Duster / Bulwark / Mammoth", "Built in-game", "No external asset", "",
                "Built from primitives in code — no downloaded model"),
            new CreditEntry("BUILT IN-GAME",
                "Synthesized battle music & sound effects", "Jesse", "Created in code for Groundfire", "",
                "Original music loop and sound effects, synthesized at runtime"),
        };

        /// <summary>
        /// The full credits text as shown on screen (rich text: gold
        /// section headers and asset names). Plain (no-tag) lines are
        /// also available via <see cref="GetPlainLines"/> for checks.
        /// </summary>
        public static string BuildCreditsText()
        {
            StringBuilder sb = new StringBuilder();
            string section = null;
            bool first = true;
            foreach (CreditEntry e in Entries)
            {
                if (e.Section != section)
                {
                    section = e.Section;
                    if (!first)
                    {
                        sb.Append("\n");
                    }
                    sb.Append("<size=26><color=#FFB82E><b>");
                    sb.Append(section);
                    sb.Append("</b></color></size>\n\n");
                }
                first = false;
                sb.Append("<b><color=#FFC94D>");
                sb.Append(e.Asset);
                sb.Append("</color></b>\n");
                if (!string.IsNullOrEmpty(e.Note))
                {
                    sb.Append(e.Note);
                    sb.Append("\n");
                }
                sb.Append("Author: ");
                sb.Append(e.Author);
                sb.Append("\nLicense: ");
                sb.Append(e.License);
                sb.Append("\n");
                if (!string.IsNullOrEmpty(e.Source))
                {
                    sb.Append("Source: ");
                    sb.Append(e.Source);
                    sb.Append("\n");
                }
                sb.Append("\n");
            }
            return sb.ToString();
        }

        /// <summary>
        /// Every display string in the credits, one per line, without
        /// rich-text tags — for headless checks that the shipped text
        /// contains each author, license and source.
        /// </summary>
        public static List<string> GetPlainLines()
        {
            List<string> lines = new List<string>();
            string section = null;
            foreach (CreditEntry e in Entries)
            {
                if (e.Section != section)
                {
                    section = e.Section;
                    lines.Add(section);
                }
                lines.Add(e.Asset);
                if (!string.IsNullOrEmpty(e.Note))
                {
                    lines.Add(e.Note);
                }
                lines.Add("Author: " + e.Author);
                lines.Add("License: " + e.License);
                if (!string.IsNullOrEmpty(e.Source))
                {
                    lines.Add("Source: " + e.Source);
                }
            }
            return lines;
        }
    }

    public class CreditsUI : MonoBehaviour
    {
        private static CreditsUI instance;
        public static CreditsUI Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("CreditsUI");
                    instance = go.AddComponent<CreditsUI>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        public bool IsShowing { get; private set; }

        private GameObject canvasObj;
        private Font defaultFont;

        private static readonly Color panelColor = new Color(0.10f, 0.10f, 0.12f, 0.97f);
        private static readonly Color dimColor = new Color(0.0f, 0.0f, 0.0f, 0.70f);
        private static readonly Color textColor = new Color(0.92f, 0.92f, 0.90f, 1.0f);
        private static readonly Color goldColor = new Color(1.0f, 0.72f, 0.15f, 1.0f);
        private static readonly Color buttonNormal = new Color(0.22f, 0.24f, 0.28f, 1.0f);

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            BuildUI();
            SetVisible(false);
        }

        public void Show()
        {
            IsShowing = true;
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

        private void OnCloseClicked()
        {
            Hide();
        }

        // ---------- code-built UI (legacy UnityEngine.UI only) ----------

        private void BuildUI()
        {
            defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            canvasObj = new GameObject("CreditsCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the main menu (60), below the garage (100).
            canvas.sortingOrder = 70;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // Full-screen dim that blocks touches from reaching the menu.
            GameObject dimGO = CreatePanel(canvasObj.transform, dimColor, "Dim");
            RectTransform dimRect = dimGO.GetComponent<RectTransform>();
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;

            // Centred panel.
            GameObject mainGO = CreatePanel(dimGO.transform, panelColor, "MainPanel");
            RectTransform mainRect = mainGO.GetComponent<RectTransform>();
            mainRect.anchorMin = new Vector2(0.08f, 0.05f);
            mainRect.anchorMax = new Vector2(0.92f, 0.95f);
            mainRect.offsetMin = Vector2.zero;
            mainRect.offsetMax = Vector2.zero;
            VerticalLayoutGroup mainLayout = mainGO.AddComponent<VerticalLayoutGroup>();
            mainLayout.spacing = 6f;
            mainLayout.padding = new RectOffset(14, 14, 12, 12);
            mainLayout.childControlWidth = true;
            mainLayout.childControlHeight = true;
            mainLayout.childForceExpandWidth = true;
            mainLayout.childForceExpandHeight = false;

            // Header row: title + CLOSE.
            GameObject headerGO = new GameObject("Header", typeof(RectTransform));
            headerGO.transform.SetParent(mainGO.transform, false);
            HorizontalLayoutGroup headerLayout = headerGO.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = false;
            LayoutElement headerSize = headerGO.AddComponent<LayoutElement>();
            headerSize.minHeight = 56f;
            headerSize.flexibleWidth = 1f;

            Text title = CreateText(headerGO.transform, "CREDITS", 30, goldColor, TextAnchor.MiddleLeft);
            LayoutElement titleSize = title.gameObject.AddComponent<LayoutElement>();
            titleSize.flexibleWidth = 1f;

            Button closeButton = CreateButton(headerGO.transform, "CLOSE", 20, buttonNormal, OnCloseClicked);
            LayoutElement closeSize = closeButton.gameObject.AddComponent<LayoutElement>();
            closeSize.minWidth = 140f;
            closeSize.minHeight = 56f;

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

            Text body = CreateText(contentGO.transform, CreditsData.BuildCreditsText(), 20, textColor, TextAnchor.UpperLeft);
            body.supportRichText = true;
            LayoutElement bodySize = body.gameObject.AddComponent<LayoutElement>();
            bodySize.flexibleWidth = 1f;
        }

        private GameObject CreatePanel(Transform parent, Color color, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            return go;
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
            GameObject go = new GameObject("Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = normalColor;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = new Color(0.32f, 0.35f, 0.42f, 1.0f);
            colors.pressedColor = new Color(0.15f, 0.17f, 0.21f, 1.0f);
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 1.0f);
            button.colors = colors;
            button.onClick.AddListener(AudioManager.PlayClick);
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }
            Text labelText = CreateText(go.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }
    }
}
