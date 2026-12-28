using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Groundfire
{
    // v589 (Jesse): CUSTOM CONTROLS — user layout editor.
    // Drag any gameplay button, per-button + global size, style
    // (default/round/square/beveled/diamond/outline-only), fill
    // colour + solid-fill opacity, border/outline colour + opacity
    // + width, label colour/size. Named presets save inside the
    // game (PlayerPrefs + persistentDataPath file) and import /
    // export to the chosen external folder (ExternalFolderIO) or
    // the internal folder. Applied after every scheme layout, so
    // scheme picks never wipe a custom layout. STOP is movable
    // only by the user here; its default never changes.
    public class CustomControls : MonoBehaviour
    {
        [Serializable] public class Entry { public string id; public float x, y, scale = 1f; }
        [Serializable] public class Preset
        {
            public string name = "My Layout"; public bool enabled;
            public int style; public float size = 1f;
            public float fillR = .1f, fillG = .12f, fillB = .16f, fillA = .85f;
            public float borderR = 1f, borderG = .72f, borderB = .15f, borderA = 1f, borderWidth = 2f;
            public float labelR = 1f, labelG = 1f, labelB = 1f, labelA = 1f, labelScale = 1f;
            public List<Entry> entries = new List<Entry>();
        }
        [Serializable] private class PresetBook { public List<Preset> presets = new List<Preset>(); public string active = ""; }

        private static CustomControls instance;
        public static CustomControls Instance { get { if (instance == null) { var go = new GameObject("CustomControls"); instance = go.AddComponent<CustomControls>(); } return instance; } }
        private PresetBook book; private Preset current;
        private GameObject root; private Text status, selectedLabel, presetLabel;
        private readonly Dictionary<string, RectTransform> proxies = new Dictionary<string, RectTransform>();
        private readonly Dictionary<string, Vector2> baseSize = new Dictionary<string, Vector2>();
        private string selectedId; private int presetIndex;
        private static readonly string[] StyleNames = { "DEFAULT", "ROUND", "SQUARE", "BEVELED", "DIAMOND", "OUTLINE ONLY" };
        private static readonly Color[] Palette = { new Color(.1f,.12f,.16f), Color.black, Color.white, new Color(.85f,.55f,.1f), new Color(.8f,.1f,.1f), new Color(.1f,.35f,.85f), new Color(.1f,.7f,.3f), new Color(.55f,.2f,.8f), new Color(.9f,.3f,.6f), new Color(.1f,.75f,.8f) };
        private int fillPal, borderPal, labelPal;
        private readonly Dictionary<int, Sprite> sprites = new Dictionary<int, Sprite>();

        private string InternalDir { get { return Path.Combine(Application.persistentDataPath, "CustomControls"); } }
        private void Awake() { if (instance != null && instance != this) { Destroy(gameObject); return; } instance = this; DontDestroyOnLoad(gameObject); LoadBook(); }
        private void LoadBook()
        {
            try { book = JsonUtility.FromJson<PresetBook>(PlayerPrefs.GetString("Groundfire.CustomControls", "")); } catch { book = null; }
            if (book == null) book = new PresetBook();
            current = book.presets.Find(p => p.name == book.active);
            if (current == null) { current = new Preset(); book.presets.Add(current); book.active = current.name; }
            presetIndex = Mathf.Max(0, book.presets.IndexOf(current));
        }
        private void SaveBook() { book.active = current.name; PlayerPrefs.SetString("Groundfire.CustomControls", JsonUtility.ToJson(book)); PlayerPrefs.Save(); try { Directory.CreateDirectory(InternalDir); File.WriteAllText(Path.Combine(InternalDir, Safe(current.name) + ".json"), JsonUtility.ToJson(current, true)); } catch { } }
        private static string Safe(string s) { foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return string.IsNullOrEmpty(s) ? "layout" : s; }

        // ---- applying to the real HUD ----
        private static List<RectTransform> GameplayButtons()
        {
            var list = new List<RectTransform>();
            var canvas = GameObject.Find("TouchCanvas"); if (canvas == null) return list;
            foreach (Transform t in canvas.transform)
            {
                if (t.GetComponent<Button>() == null && t.name != "JoystickRing" && t.name != "RightStickRing") continue;
                if (t.name.Contains("Panel") || t.name.Contains("Dialog") || t.name.Contains("Picker")) continue;
                list.Add(t.GetComponent<RectTransform>());
            }
            return list;
        }
        public static void ApplyToHud() { if (instance != null) instance.Apply(); }
        private void Apply()
        {
            if (current == null || !current.enabled) return;
            foreach (var rect in GameplayButtons())
            {
                if (!baseSize.ContainsKey(rect.name)) baseSize[rect.name] = rect.sizeDelta;
                var e = current.entries.Find(x => x.id == rect.name);
                if (e != null)
                {
                    rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f);
                    rect.anchoredPosition = new Vector2((e.x - .5f) * 1280f, (e.y - .5f) * 720f);
                    rect.sizeDelta = baseSize[rect.name] * current.size * Mathf.Max(.3f, e.scale);
                }
                var img = rect.GetComponent<Image>();
                if (img != null && current.style > 0)
                {
                    img.sprite = StyleSprite(current.style); img.type = Image.Type.Simple;
                    img.color = new Color(current.fillR, current.fillG, current.fillB, current.style == 5 ? 0f : current.fillA);
                    var ol = rect.GetComponent<Outline>(); if (ol == null) ol = rect.gameObject.AddComponent<Outline>();
                    ol.effectColor = new Color(current.borderR, current.borderG, current.borderB, current.borderA);
                    ol.effectDistance = new Vector2(current.borderWidth, -current.borderWidth); ol.enabled = current.borderWidth > 0f;
                }
                foreach (var txt in rect.GetComponentsInChildren<Text>(true))
                { txt.color = new Color(current.labelR, current.labelG, current.labelB, current.labelA); }
            }
        }
        private Sprite StyleSprite(int style)
        {
            if (sprites.ContainsKey(style)) return sprites[style];
            int n = 128; var tex = new Texture2D(n, n); var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = (x / (float)(n - 1)) * 2f - 1f, v = (y / (float)(n - 1)) * 2f - 1f; float d;
                if (style == 1) d = Mathf.Sqrt(u * u + v * v);
                else if (style == 4) d = Mathf.Abs(u) + Mathf.Abs(v);
                else if (style == 3) d = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) + .25f * Mathf.Max(0f, Mathf.Abs(u) + Mathf.Abs(v) - 1.2f);
                else d = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));
                px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01((1f - d) * 24f));
            }
            tex.SetPixels(px); tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f)); sprites[style] = s; return s;
        }

        // ---- editor UI ----
        public void Open() { if (root == null) Build(); root.SetActive(true); RefreshProxies(); RefreshLabels(); }
        private void Close() { SaveBook(); Apply(); if (root != null) root.SetActive(false); }
        private void Build()
        {
            var canvasObj = new GameObject("CustomControlsCanvas"); canvasObj.transform.SetParent(transform, false);
            var canvas = canvasObj.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 130;
            var scaler = canvasObj.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            canvasObj.AddComponent<GraphicRaycaster>();
            root = Panel(canvasObj.transform, new Color(0, 0, 0, .55f)); Stretch(root.GetComponent<RectTransform>());
            var side = Panel(root.transform, new Color(.07f, .08f, .1f, .97f));
            var sr = side.GetComponent<RectTransform>(); sr.anchorMin = sr.anchorMax = new Vector2(1, .5f); sr.pivot = new Vector2(1, .5f); sr.sizeDelta = new Vector2(330, 720);
            float y = 8f;
            Label(side.transform, "CUSTOM CONTROLS", 24, ref y);
            presetLabel = Label(side.transform, "", 16, ref y);
            Row(side.transform, ref y, "PRESET <", () => CyclePreset(-1), "PRESET >", () => CyclePreset(1));
            Row(side.transform, ref y, "NEW PRESET", NewPreset, "DELETE", DeletePreset);
            Row(side.transform, ref y, "ENABLED: ON/OFF", () => { current.enabled = !current.enabled; Changed(); }, "RESET LAYOUT", () => { current.entries.Clear(); Changed(); RefreshProxies(); });
            selectedLabel = Label(side.transform, "Drag a button. Tap to select.", 15, ref y);
            Row(side.transform, ref y, "BUTTON SIZE -", () => SelScale(-.1f), "BUTTON SIZE +", () => SelScale(0.1f));
            Row(side.transform, ref y, "ALL SIZE -", () => { current.size = Mathf.Clamp(current.size - .1f, .4f, 2f); Changed(); RefreshProxies(); }, "ALL SIZE +", () => { current.size = Mathf.Clamp(current.size + .1f, .4f, 2f); Changed(); RefreshProxies(); });
            Row(side.transform, ref y, "STYLE <", () => Style(-1), "STYLE >", () => Style(1));
            Row(side.transform, ref y, "FILL COLOUR", () => { fillPal = (fillPal + 1) % Palette.Length; SetFill(Palette[fillPal]); }, "BORDER COLOUR", () => { borderPal = (borderPal + 1) % Palette.Length; var c = Palette[borderPal]; current.borderR = c.r; current.borderG = c.g; current.borderB = c.b; Changed(); });
            Row(side.transform, ref y, "LABEL COLOUR", () => { labelPal = (labelPal + 1) % Palette.Length; var c = Palette[labelPal]; current.labelR = c.r; current.labelG = c.g; current.labelB = c.b; Changed(); }, "FILL OPACITY", () => { current.fillA = Cycle01(current.fillA); Changed(); });
            Row(side.transform, ref y, "BORDER OPACITY", () => { current.borderA = Cycle01(current.borderA); Changed(); }, "BORDER WIDTH", () => { current.borderWidth = current.borderWidth >= 6 ? 0 : current.borderWidth + 1; Changed(); });
            Row(side.transform, ref y, "LABEL OPACITY", () => { current.labelA = Cycle01(current.labelA); Changed(); }, "SAVE PRESET", () => { SaveBook(); Say("Saved preset " + current.name + " (internal)."); });
            Row(side.transform, ref y, "EXPORT INTERNAL", ExportInternal, "IMPORT INTERNAL", ImportInternal);
            Row(side.transform, ref y, "EXPORT EXTERNAL", ExportExternal, "IMPORT EXTERNAL", ImportExternal);
            Row(side.transform, ref y, "CHOOSE FOLDER", ChooseFolder, "CLOSE", Close);
            status = Label(side.transform, "", 14, ref y);
        }
        private static float Cycle01(float v) { v += .15f; return v > 1.01f ? 0f : Mathf.Min(1f, v); }
        private void SetFill(Color c) { current.fillR = c.r; current.fillG = c.g; current.fillB = c.b; if (current.style == 0) current.style = 2; Changed(); }
        private void Style(int d) { current.style = (current.style + d + StyleNames.Length) % StyleNames.Length; Changed(); RefreshProxies(); }
        private void SelScale(float d) { var e = EntryFor(selectedId, true); if (e != null) { e.scale = Mathf.Clamp(e.scale + d, .3f, 2.5f); Changed(); RefreshProxies(); } }
        private Entry EntryFor(string id, bool create)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var e = current.entries.Find(x => x.id == id);
            if (e == null && create) { e = new Entry { id = id, x = .5f, y = .5f }; current.entries.Add(e); }
            return e;
        }
        private void Changed() { current.enabled = true; SaveBook(); Apply(); RefreshLabels(); }
        private void Say(string s) { if (status != null) status.text = s; }
        private void RefreshLabels()
        {
            if (presetLabel != null) presetLabel.text = "Preset: " + current.name + (current.enabled ? " (ON)" : " (OFF)") + "\nStyle: " + StyleNames[current.style] + "  Size: " + current.size.ToString("0.0") + "\nFill opacity " + current.fillA.ToString("0.00") + "  Border " + current.borderWidth + "px/" + current.borderA.ToString("0.00");
            if (selectedLabel != null) selectedLabel.text = string.IsNullOrEmpty(selectedId) ? "Drag a button. Tap to select." : "Selected: " + selectedId;
        }
        private void CyclePreset(int d) { presetIndex = (presetIndex + d + book.presets.Count) % book.presets.Count; current = book.presets[presetIndex]; Changed(); RefreshProxies(); }
        private void NewPreset() { current = new Preset { name = "Layout " + (book.presets.Count + 1) }; book.presets.Add(current); presetIndex = book.presets.Count - 1; Changed(); RefreshProxies(); }
        private void DeletePreset() { if (book.presets.Count <= 1) { Say("Keep at least one preset."); return; } book.presets.Remove(current); presetIndex = 0; current = book.presets[0]; Changed(); RefreshProxies(); }

        private void RefreshProxies()
        {
            foreach (var kv in proxies) if (kv.Value != null) Destroy(kv.Value.gameObject);
            proxies.Clear();
            var buttons = GameplayButtons();
            if (buttons.Count == 0) Say("Open in-game to see buttons; style/preset settings still save.");
            foreach (var rect in buttons)
            {
                if (!baseSize.ContainsKey(rect.name)) baseSize[rect.name] = rect.sizeDelta;
                var e = EntryFor(rect.name, false);
                Vector2 center;
                if (e != null) center = new Vector2(e.x * 1280f, e.y * 720f);
                else { var corners = new Vector3[4]; rect.GetWorldCorners(corners); Vector2 sp = RectTransformUtility.WorldToScreenPoint(null, (corners[0] + corners[2]) * .5f); center = new Vector2(sp.x / Mathf.Max(1, Screen.width) * 1280f, sp.y / Mathf.Max(1, Screen.height) * 720f); }
                var go = Panel(root.transform, new Color(current.fillR, current.fillG, current.fillB, Mathf.Max(.25f, current.fillA)));
                go.name = "Proxy_" + rect.name;
                var pr = go.GetComponent<RectTransform>(); pr.anchorMin = pr.anchorMax = new Vector2(0, 0); pr.pivot = new Vector2(.5f, .5f);
                pr.anchoredPosition = center; pr.sizeDelta = baseSize[rect.name] * current.size * (e != null ? e.scale : 1f);
                var img = go.GetComponent<Image>(); if (current.style > 0) img.sprite = StyleSprite(current.style);
                var ol = go.AddComponent<Outline>(); ol.effectColor = new Color(current.borderR, current.borderG, current.borderB, current.borderA); ol.effectDistance = new Vector2(Mathf.Max(1, current.borderWidth), -Mathf.Max(1, current.borderWidth));
                var label = TextIn(go.transform, rect.name, 13); Stretch(label.rectTransform);
                var drag = go.AddComponent<ProxyDrag>(); drag.owner = this; drag.id = rect.name;
                proxies[rect.name] = pr;
            }
            // side panel stays on top
            root.transform.GetChild(0).SetAsLastSibling();
        }
        public void OnProxyDrag(string id, Vector2 screenPos)
        {
            selectedId = id; var e = EntryFor(id, true);
            e.x = Mathf.Clamp01(screenPos.x / Mathf.Max(1, Screen.width)); e.y = Mathf.Clamp01(screenPos.y / Mathf.Max(1, Screen.height));
            if (proxies.ContainsKey(id)) proxies[id].anchoredPosition = new Vector2(e.x * 1280f, e.y * 720f);
            RefreshLabels();
        }
        public void OnProxyEnd() { Changed(); }

        // ---- import / export ----
        private void ExportInternal() { SaveBook(); Say("Exported internal: CustomControls/" + Safe(current.name) + ".json"); }
        private void ImportInternal()
        {
            try { Directory.CreateDirectory(InternalDir); var files = Directory.GetFiles(InternalDir, "*.json"); if (files.Length == 0) { Say("No internal preset files."); return; } ImportJson(File.ReadAllText(files[files.Length - 1])); }
            catch (Exception ex) { Say("Import failed: " + ex.Message); }
        }
        private void ChooseFolder() { ExternalFolderIO.PickFolder((ok, msg) => Say(ok ? "Folder: " + ExternalFolderIO.FolderDisplayName : msg)); }
        private void ExportExternal()
        {
            if (!ExternalFolderIO.FolderReady) { ChooseFolder(); Say("Choose a folder, then EXPORT EXTERNAL again."); return; }
            bool ok = ExternalFolderIO.Write("CustomControls", Safe(current.name) + ".json", "application/json", System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(current, true)), true);
            Say(ok ? "Exported to external folder." : "External export failed.");
        }
        private void ImportExternal()
        {
            if (!ExternalFolderIO.FolderReady) { ChooseFolder(); Say("Choose a folder, then IMPORT EXTERNAL again."); return; }
            var entries = ExternalFolderIO.ListEntries("CustomControls");
            foreach (var en in entries) if (en.Name.EndsWith(".json")) { var bytes = ExternalFolderIO.Read("CustomControls", en.Name); if (bytes != null) { ImportJson(System.Text.Encoding.UTF8.GetString(bytes)); return; } }
            Say("No preset .json in external CustomControls folder.");
        }
        private void ImportJson(string json)
        {
            var p = JsonUtility.FromJson<Preset>(json); if (p == null) { Say("Bad preset file."); return; }
            if (p.entries == null) p.entries = new List<Entry>();
            book.presets.RemoveAll(x => x.name == p.name); book.presets.Add(p); current = p; presetIndex = book.presets.Count - 1;
            Changed(); RefreshProxies(); Say("Imported preset " + p.name + ".");
        }

        // ---- small UI helpers ----
        private static GameObject Panel(Transform parent, Color c) { var go = new GameObject("Panel", typeof(RectTransform)); go.transform.SetParent(parent, false); go.AddComponent<Image>().color = c; return go; }
        private static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        private static Text TextIn(Transform parent, string s, int size) { var go = new GameObject("Text", typeof(RectTransform)); go.transform.SetParent(parent, false); var t = go.AddComponent<Text>(); t.text = s; t.fontSize = size; t.color = Color.white; t.alignment = TextAnchor.MiddleCenter; t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return t; }
        private Text Label(Transform parent, string s, int size, ref float y) { var t = TextIn(parent, s, size); t.alignment = TextAnchor.UpperLeft; Place(t.rectTransform, 12, 318, y, y + 44); y += 46; return t; }
        private void Row(Transform parent, ref float y, string a, Action ca, string b, Action cb)
        { Btn(parent, a, 12, 162, y, ca); Btn(parent, b, 168, 318, y, cb); y += 42; }
        private void Btn(Transform parent, string s, float x0, float x1, float y, Action cb)
        {
            var go = Panel(parent, new Color(.16f, .16f, .19f, 1f)); Place(go.GetComponent<RectTransform>(), x0, x1, y, y + 38);
            var btn = go.AddComponent<Button>(); btn.onClick.AddListener(() => cb());
            var t = TextIn(go.transform, s, 14); Stretch(t.rectTransform);
        }
        private static void Place(RectTransform r, float x0, float x1, float y0, float y1)
        { r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x0, -y0); r.sizeDelta = new Vector2(x1 - x0, y1 - y0); }

        private class ProxyDrag : MonoBehaviour, IDragHandler, IPointerDownHandler, IEndDragHandler
        {
            public CustomControls owner; public string id;
            public void OnPointerDown(PointerEventData e) { owner.OnProxyDrag(id, e.position); }
            public void OnDrag(PointerEventData e) { owner.OnProxyDrag(id, e.position); }
            public void OnEndDrag(PointerEventData e) { owner.OnProxyEnd(); }
        }
    }
}
