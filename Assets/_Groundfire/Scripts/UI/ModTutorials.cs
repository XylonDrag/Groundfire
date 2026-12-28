using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Groundfire
{
    // 2026-12-28 (Jesse): mod tutorials in Options + custom item mods.
    [Serializable]
    public class CustomItemMod
    {
        public string format = "GroundfireItemMod";
        public string game = "Groundfire";
        public string kind = "Primary"; // Equipment Primary Secondary Turret Cargo
        public string id = "";
        public string name = "My Custom Item";
        public string author = "";
        public string category = "Shield";
        public int price = 1000;
        public float damage = 50f;
        public float fireRate = 2f;
        public float range = 1200f;
        public float effect = 100f;
        public string notes = "";
    }

    public static class CustomItemMods
    {
        public static string InternalDir { get { return Application.persistentDataPath + "/ItemMods"; } }
        private static bool loaded;
        public static readonly List<CustomItemMod> All = new List<CustomItemMod>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoLoad() { EnsureLoaded(); }
        public static void EnsureLoaded()
        {
            if (loaded) return; loaded = true;
            try
            {
                Directory.CreateDirectory(InternalDir);
                foreach (string f in Directory.GetFiles(InternalDir, "*.json"))
                {
                    CustomItemMod m = Parse(File.ReadAllText(f));
                    if (m != null) Register(m, false);
                }
            }
            catch (Exception e) { Debug.LogWarning("[ItemMods] " + e.Message); }
        }

        public static CustomItemMod Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                CustomItemMod m = JsonUtility.FromJson<CustomItemMod>(json);
                if (m == null || string.IsNullOrEmpty(m.name)) return null;
                if (string.IsNullOrEmpty(m.id))
                    m.id = "custom_" + m.name.ToLowerInvariant().Replace(" ", "_");
                return m;
            }
            catch { return null; }
        }

        public static string ToJson(CustomItemMod m, string game)
        {
            CustomItemMod c = Parse(JsonUtility.ToJson(m));
            c.game = game;
            c.format = game == "Groundfire" ? "GroundfireItemMod" :
                game == "GalaxyOnFire1" ? "GalaxyOnFire1ItemMod" :
                game == "GalaxyOnFire2Remake" ? "GalaxyOnFire2RemakeItemMod" :
                "GalaxyOnFire2ItemMod";
            return JsonUtility.ToJson(c, true);
        }

        public static bool Register(CustomItemMod m, bool saveInternal)
        {
            if (m == null) return false;
            EnsureLoaded();
            for (int i = All.Count - 1; i >= 0; i--)
                if (All[i].id == m.id) All.RemoveAt(i);
            All.Add(m);
            try
            {
                if (m.kind == "Cargo")
                {
                    CommodityData.RegisterCustom(m.name, Mathf.Max(1, m.price));
                }
                else if (m.kind == "Equipment")
                {
                    EquipmentCategory cat;
                    if (!Enum.TryParse(m.category, true, out cat)) cat = EquipmentCategory.Shield;
                    EquipmentEffectKind ek = EquipmentEffectKind.None;
                    Enum.TryParse(cat.ToString(), true, out ek);
                    var list = new List<EquipmentDef>(EquipmentCatalogue.All);
                    list.RemoveAll(d => d.Id == m.id);
                    list.Add(new EquipmentDef(m.id, 0, m.name, cat, ek, m.effect, 0,
                        Mathf.Max(0, m.price), Mathf.Max(0, m.price),
                        "Custom item mod" + (string.IsNullOrEmpty(m.author) ? "" : " by " + m.author) + ". " + m.notes));
                    EquipmentCatalogue.All = list.ToArray();
                }
                else
                {
                    WeaponRole role = m.kind == "Secondary" ? WeaponRole.Secondary :
                        m.kind == "Turret" ? WeaponRole.Turret : WeaponRole.Primary;
                    var list = new List<WeaponDef>(WeaponCatalogue.All);
                    list.RemoveAll(d => d.Id == m.id);
                    list.Add(new WeaponDef(m.id, 0, m.name, role,
                        Mathf.Max(0f, m.damage), Mathf.Max(0.01f, m.fireRate),
                        Mathf.Max(0, m.price), Mathf.Max(0, m.price), 0,
                        Mathf.Max(50f, m.range),
                        "Custom item mod" + (string.IsNullOrEmpty(m.author) ? "" : " by " + m.author) + ". " + m.notes));
                    WeaponCatalogue.All = list.ToArray();
                }
                if (saveInternal)
                {
                    Directory.CreateDirectory(InternalDir);
                    File.WriteAllText(Path.Combine(InternalDir, m.id + ".json"),
                        ToJson(m, "Groundfire"));
                }
                return true;
            }
            catch (Exception e) { Debug.LogWarning("[ItemMods] " + e.Message); return false; }
        }

        public static bool ExportExternal(CustomItemMod m, string game)
        {
            if (!ExternalFolderIO.FolderReady) return false;
            string file = m.id + "_" + game + ".json";
            return ExternalFolderIO.Write(ExternalFolderIO.ItemsSubFolder, file,
                "application/json", Encoding.UTF8.GetBytes(ToJson(m, game)), true);
        }

        public static int ImportExternal()
        {
            int n = 0;
            foreach (ExternalFolderIO.Entry e in
                ExternalFolderIO.ListEntries(ExternalFolderIO.ItemsSubFolder))
            {
                if (e.IsDirectory || !e.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) continue;
                byte[] b = ExternalFolderIO.Read(ExternalFolderIO.ItemsSubFolder, e.Name);
                if (b == null) continue;
                CustomItemMod m = Parse(Encoding.UTF8.GetString(b));
                if (m != null && Register(m, true)) n++;
            }
            return n;
        }

        // Round-trip self-test used by the tutorial screen.
        public static string SelfTest()
        {
            var kinds = new[] { "Equipment", "Primary", "Secondary", "Turret", "Cargo" };
            var games = new[] { "Groundfire", "GalaxyOnFire2", "GalaxyOnFire1", "GalaxyOnFire2Remake" };
            int ok = 0, total = 0;
            foreach (string k in kinds) foreach (string g in games)
            {
                total++;
                var m = new CustomItemMod { kind = k, name = "Self Test " + k, id = "selftest_" + k.ToLowerInvariant() };
                CustomItemMod back = Parse(ToJson(m, g));
                if (back != null && back.kind == k && back.game == g) ok++;
            }
            string err; bool ship = !ExternalFolderIO.ValidateModZip(new byte[]{1,2,3}, out err) && err != null;
            return "Item mod export/import round-trip: " + ok + "/" + total +
                " passed (5 kinds x 4 games). Ship/vehicle mod zip validator: " +
                (ship ? "rejects bad zips" : "FAILED") + ".";
        }
    }

    public class ModTutorials : MonoBehaviour
    {
        private static ModTutorials instance;
        public static ModTutorials Instance
        {
            get
            {
                if (instance == null)
                    instance = new GameObject("ModTutorials").AddComponent<ModTutorials>();
                return instance;
            }
        }
        private bool showing;
        private int page; // 0 ship tutorial 1 item tutorial 2 item maker
        private Vector2 scroll;
        private string status = "";
        private CustomItemMod draft = new CustomItemMod();
        private string priceText = "1000", damageText = "50", rateText = "2",
            rangeText = "1200", effectText = "100";
        private static readonly string[] Kinds =
            { "Equipment", "Primary", "Secondary", "Turret", "Cargo" };
        private static readonly string[] Games =
            { "Groundfire", "GalaxyOnFire2", "GalaxyOnFire1", "GalaxyOnFire2Remake" };
        private int gameIndex;

        public void Open() { showing = true; CustomItemMods.EnsureLoaded(); }
        public void Close() { showing = false; }

        private void Shot(float x, float y, float w, string title, string[] lines)
        {
            // Illustrated screenshot card: a labelled mock of the real screen.
            GUI.Box(new Rect(x, y, w, 150), "");
            GUI.Box(new Rect(x, y, w, 26), title);
            for (int i = 0; i < lines.Length; i++)
                GUI.Button(new Rect(x + 10, y + 36 + i * 34, w - 20, 28), lines[i]);
        }

        private void OnGUI()
        {
            if (!showing) return;
            float W = Screen.width, H = Screen.height;
            GUI.Box(new Rect(0, 0, W, H), "");
            GUI.Label(new Rect(20, 10, W - 40, 40),
                page == 0 ? "TUTORIAL: SHIP / VEHICLE MODS" :
                page == 1 ? "TUTORIAL: CUSTOM ITEM MODS" : "CUSTOM ITEM MOD MAKER");
            if (GUI.Button(new Rect(W - 130, 10, 110, 40), "CLOSE")) Close();
            if (GUI.Button(new Rect(20, 55, 180, 40), "SHIP MODS")) page = 0;
            if (GUI.Button(new Rect(210, 55, 180, 40), "ITEM MODS")) page = 1;
            if (GUI.Button(new Rect(400, 55, 180, 40), "MAKE ITEM")) page = 2;

            scroll = GUI.BeginScrollView(new Rect(20, 105, W - 40, H - 165),
                scroll, new Rect(0, 0, W - 70, 980));
            float w = W - 90;
            if (page == 0)
            {
                GUI.Label(new Rect(0, 0, w, 210),
                    "IMPORT A SHIP/VEHICLE MOD\n" +
                    "1. Get a mod .zip (mesh .obj/.glb/.aem + mod.json + texture).\n" +
                    "2. Hangar > MODS > IMPORT. Pick internal Mods folder, or CHOOSE FOLDER for an external folder, then tap the mod.\n" +
                    "3. It is validated (zip opens, mesh inside, no unsafe paths) and copied in. Mods are FREE.\n" +
                    "4. MOD MANAGER enables/disables/deletes. The vehicle then lists in hangars.\n\n" +
                    "EXPORT A SHIP/VEHICLE MOD\n" +
                    "1. Hangar > MODS > EXPORT, pick the vehicle.\n" +
                    "2. Choose Groundfire, Galaxy on Fire 2, or Galaxy on Fire 2 Remake format.\n" +
                    "3. Export internal (game Mods folder) or external (your chosen folder). Share the .zip.\n" +
                    "Hardpoints: a mod that already has hardpoints keeps them; only mods with none get defaults.");
                Shot(0, 220, Mathf.Min(420, w), "Screenshot: Hangar > MODS",
                    new[] { "IMPORT", "EXPORT", "MOD MANAGER" });
                Shot(Mathf.Min(440, w * 0.55f), 220, Mathf.Min(420, w * 0.45f),
                    "Screenshot: Export format",
                    new[] { "Groundfire", "Galaxy on Fire 2", "GoF2 Remake" });
                if (GUI.Button(new Rect(0, 400, 420, 44), "VERIFY MOD IMPORT/EXPORT"))
                    status = CustomItemMods.SelfTest() +
                        " Ship mods installed: " + ModManager.AllMods.Count + ".";
            }
            else if (page == 1)
            {
                GUI.Label(new Rect(0, 0, w, 240),
                    "MAKE / IMPORT / EXPORT CUSTOM ITEM MODS\n" +
                    "Kinds: Equipment, Primary weapon, Secondary weapon, Turret, Cargo (commodity).\n" +
                    "1. MAKE ITEM tab: pick kind, name it, set price and stats, tap SAVE + USE IN GAME.\n" +
                    "   It appears in hangar Store/Cargo lists right away and is saved in the internal ItemMods folder.\n" +
                    "2. EXPORT INTERNAL saves the .json inside the game. EXPORT EXTERNAL writes it to your chosen\n" +
                    "   external folder (CHOOSE FOLDER first if none is set).\n" +
                    "3. Pick the target game before exporting: Groundfire, Galaxy on Fire 2, Galaxy on Fire 1,\n" +
                    "   or Galaxy on Fire 2 Remake. The file carries that game's format tag.\n" +
                    "4. IMPORT EXTERNAL reads every item .json in the external ItemMods folder and adds them in-game.\n" +
                    "   Files from any of the four games import the same way.\n" +
                    "Equipment uses Category + Effect; weapons/turrets use Damage/Fire rate/Range; cargo uses Price.");
                Shot(0, 250, Mathf.Min(420, w), "Screenshot: Make Item",
                    new[] { "Kind: Primary", "Name / Price / Damage", "SAVE + USE IN GAME" });
                Shot(Mathf.Min(440, w * 0.55f), 250, Mathf.Min(420, w * 0.45f),
                    "Screenshot: Export item",
                    new[] { "Groundfire", "Galaxy on Fire 2 / 1", "GoF2 Remake" });
                if (GUI.Button(new Rect(0, 430, 420, 44), "VERIFY ITEM IMPORT/EXPORT"))
                    status = CustomItemMods.SelfTest();
            }
            else
            {
                float y = 0;
                GUI.Label(new Rect(0, y, 160, 34), "Kind:"); y += 38;
                for (int i = 0; i < Kinds.Length; i++)
                    if (GUI.Button(new Rect(i * 150, y, 140, 40),
                        (draft.kind == Kinds[i] ? "* " : "") + Kinds[i]))
                        draft.kind = Kinds[i];
                y += 55;
                GUI.Label(new Rect(0, y, 160, 34), "Name:"); 
                draft.name = GUI.TextField(new Rect(170, y, 420, 38), draft.name); y += 48;
                GUI.Label(new Rect(0, y, 160, 34), "Author:");
                draft.author = GUI.TextField(new Rect(170, y, 420, 38), draft.author); y += 48;
                GUI.Label(new Rect(0, y, 160, 34), "Category:");
                draft.category = GUI.TextField(new Rect(170, y, 420, 38), draft.category); y += 48;
                priceText = Field("Price", priceText, ref y);
                damageText = Field("Damage", damageText, ref y);
                rateText = Field("Fire rate", rateText, ref y);
                rangeText = Field("Range", rangeText, ref y);
                effectText = Field("Effect", effectText, ref y);
                GUI.Label(new Rect(0, y, 160, 34), "Export game:"); y += 38;
                for (int i = 0; i < Games.Length; i++)
                    if (GUI.Button(new Rect(i * 190, y, 180, 40),
                        (gameIndex == i ? "* " : "") + Games[i])) gameIndex = i;
                y += 55;
                if (GUI.Button(new Rect(0, y, 300, 48), "SAVE + USE IN GAME"))
                {
                    ApplyDraft();
                    status = CustomItemMods.Register(draft, true)
                        ? "Saved internally and added in-game: " + draft.name
                        : "Save failed.";
                }
                if (GUI.Button(new Rect(320, y, 300, 48), "EXPORT EXTERNAL"))
                {
                    ApplyDraft(); CustomItemMods.Register(draft, true);
                    status = CustomItemMods.ExportExternal(draft, Games[gameIndex])
                        ? "Exported external (" + Games[gameIndex] + "): " + draft.id
                        : "No external folder ready - CHOOSE FOLDER first.";
                }
                y += 60;
                if (GUI.Button(new Rect(0, y, 300, 48), "CHOOSE FOLDER"))
                    ExternalFolderIO.PickFolder((ok, msg) =>
                        status = ok ? "External folder: " + msg : msg);
                if (GUI.Button(new Rect(320, y, 300, 48), "IMPORT EXTERNAL"))
                    status = "Imported " + CustomItemMods.ImportExternal() + " item mod(s).";
            }
            GUI.EndScrollView();
            GUI.Label(new Rect(20, H - 55, W - 40, 50), status);
        }

        private string Field(string label, string value, ref float y)
        {
            GUI.Label(new Rect(0, y, 160, 34), label + ":");
            string v = GUI.TextField(new Rect(170, y, 220, 38), value);
            y += 48; return v;
        }
        private void ApplyDraft()
        {
            int p; float f;
            if (int.TryParse(priceText, out p)) draft.price = p;
            if (float.TryParse(damageText, out f)) draft.damage = f;
            if (float.TryParse(rateText, out f)) draft.fireRate = f;
            if (float.TryParse(rangeText, out f)) draft.range = f;
            if (float.TryParse(effectText, out f)) draft.effect = f;
            draft.id = "custom_" + draft.kind.ToLowerInvariant() + "_" +
                draft.name.ToLowerInvariant().Replace(" ", "_");
        }
    }
}
