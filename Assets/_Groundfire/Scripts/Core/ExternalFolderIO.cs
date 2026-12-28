using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Build #480 (Jesse): export mods and saves to an external
    /// folder of the player's choice, and import them back.
    ///
    /// Android Storage Access Framework: CHOOSE FOLDER opens the
    /// system folder picker (ACTION_OPEN_DOCUMENT_TREE) through the
    /// GroundfireSaf androidlib (SafPickerActivity), which takes a
    /// PERSISTABLE read/write grant — the choice survives restarts
    /// and needs no storage permission. The tree URI is kept in
    /// PlayerPrefs; every operation re-checks the persisted grant
    /// and fails soft with a message when it is gone (folder
    /// deleted, SD card removed, grant revoked), so the player
    /// just picks a folder again.
    ///
    /// Layout inside the chosen folder:
    ///   Groundfire/Mods/&lt;mod-id&gt;.zip   (one zip per mod)
    ///   Groundfire/Saves/groundfire_save*.json
    /// Import scans those two subfolders, and also the chosen
    /// folder itself, so files dropped straight into it are found.
    ///
    /// Build v581 (Jesse): equipment presets get their own
    /// CHOOSE FOLDER. The preset folder is stored separately
    /// (its own PlayerPrefs keys + persistable grant), so
    /// changing it does not move the saves/mods folder. Until
    /// a preset folder is chosen, the shared external folder
    /// above is used, so existing setups keep working. Preset
    /// exports go straight into the chosen preset folder
    /// itself (exact folder, no subfolder); preset import
    /// lists that folder first and also the older
    /// Groundfire/Presets subfolder inside it, so exports
    /// made by earlier builds are still found.
    ///
    /// Validation before anything is written: saves must pass
    /// SaveSystem.TryValidateSaveJson; mod zips must open as a zip
    /// and contain a mesh (.obj/.aem/.glb) with no path-traversal
    /// entries — the same guards ModManager.ExtractZip applies,
    /// checked up front so a bad file never reaches the Mods
    /// folder. Overwrites are the caller's confirmation: every
    /// export/import here takes an explicit overwrite flag and
    /// refuses (writing nothing) when the target exists and the
    /// flag is false.
    /// </summary>
    public static class ExternalFolderIO
    {
        public const string ModsSubFolder = "Groundfire/Mods";
        public const string SavesSubFolder = "Groundfire/Saves";
        public const string PresetsSubFolder = "Groundfire/Presets";
        public const string ItemsSubFolder = "Groundfire/ItemMods";

        private const string TreeUriKey = "externalFolderTreeUri";
        private const string FolderNameKey = "externalFolderName";
        private const string PresetTreeUriKey =
            "presetFolderTreeUri";
        private const string PresetFolderNameKey =
            "presetFolderName";
        private const string BridgeClass = "com.jesse.groundfire.saf.SafBridge";

        public class Entry
        {
            public string Name;
            public string SubFolder;
            public long Size;
            public bool IsDirectory;
        }

        public static bool IsSupported
        {
            get { return Application.platform == RuntimePlatform.Android; }
        }

        public static string TreeUri
        {
            get { return PlayerPrefs.GetString(TreeUriKey, ""); }
        }

        public static bool HasFolder
        {
            get { return !string.IsNullOrEmpty(TreeUri); }
        }

        /// <summary>Chosen folder's display name, or "" if none.</summary>
        public static string FolderDisplayName
        {
            get
            {
                string name = PlayerPrefs.GetString(FolderNameKey, "");
                return string.IsNullOrEmpty(name) ? "chosen folder" : name;
            }
        }

        /// <summary>
        /// True when a folder is chosen AND the persistable grant
        /// is still held. False on non-Android.
        /// </summary>
        public static bool FolderReady
        {
            get { return TreeReady(TreeUri); }
        }

        private static bool TreeReady(string treeUri)
        {
            if (!IsSupported || string.IsNullOrEmpty(treeUri))
            {
                return false;
            }
            try
            {
                using (AndroidJavaClass bridge = new AndroidJavaClass(BridgeClass))
                using (AndroidJavaObject activity = UnityActivity())
                {
                    return bridge.CallStatic<bool>(
                        "hasPersistedPermission", activity, treeUri);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ExternalFolder] Permission check failed: " + e.Message);
                return false;
            }
        }

        // ---------- preset folder (v581, Jesse) ----------

        /// <summary>True once the player has picked a folder
        /// specifically for equip presets.</summary>
        public static bool HasPresetFolderChoice
        {
            get
            {
                return !string.IsNullOrEmpty(
                    PlayerPrefs.GetString(PresetTreeUriKey, ""));
            }
        }

        /// <summary>Folder preset import/export actually use:
        /// the preset folder if one was chosen, otherwise the
        /// shared external folder.</summary>
        private static string PresetTreeUri
        {
            get
            {
                string uri = PlayerPrefs.GetString(
                    PresetTreeUriKey, "");
                return string.IsNullOrEmpty(uri) ? TreeUri : uri;
            }
        }

        public static bool PresetFolderReady
        {
            get { return TreeReady(PresetTreeUri); }
        }

        /// <summary>Display name of the folder presets use, or
        /// "" if none is chosen at all.</summary>
        public static string PresetFolderDisplayName
        {
            get
            {
                if (HasPresetFolderChoice)
                {
                    string name = PlayerPrefs.GetString(
                        PresetFolderNameKey, "");
                    return string.IsNullOrEmpty(name)
                        ? "chosen folder" : name;
                }
                return HasFolder ? FolderDisplayName : "";
            }
        }

        private static AndroidJavaObject UnityActivity()
        {
            using (AndroidJavaClass unityPlayer =
                new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                return unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            }
        }

        // ---------- folder picking ----------

        private static Action<bool, string> pendingPickCallback;
        private static string pendingPickUriKey;
        private static string pendingPickNameKey;
        private static long pickStampBefore;
        private static float pickDeadline;

        /// <summary>
        /// Opens the system folder picker. The callback fires on
        /// the main thread with (true, folderName) on a choice, or
        /// (false, reason) on cancel/timeout. Plain Unity C# gets
        /// no onActivityResult, so a hidden runner polls the pick
        /// stamp the picker activity records.
        /// </summary>
        public static void PickFolder(Action<bool, string> callback)
        {
            PickFolderFor(callback, TreeUriKey, FolderNameKey);
        }

        /// <summary>v581 (Jesse): same system folder picker,
        /// stored as the equip-preset folder only. Cancelling
        /// writes nothing, so the previous folder stands.</summary>
        public static void PickPresetFolder(
            Action<bool, string> callback)
        {
            PickFolderFor(callback, PresetTreeUriKey,
                PresetFolderNameKey);
        }

        private static void PickFolderFor(
            Action<bool, string> callback, string uriKey,
            string nameKey)
        {
            if (!IsSupported)
            {
                if (callback != null)
                {
                    callback(false, "Folder picking is Android-only.");
                }
                return;
            }
            try
            {
                using (AndroidJavaClass bridge = new AndroidJavaClass(BridgeClass))
                using (AndroidJavaObject activity = UnityActivity())
                {
                    pickStampBefore = bridge.CallStatic<long>(
                        "lastPickStamp", activity);
                    pendingPickCallback = callback;
                    pendingPickUriKey = uriKey;
                    pendingPickNameKey = nameKey;
                    pickDeadline = Time.realtimeSinceStartup + 180f;
                    PickRunner.Ensure();
                    bridge.CallStatic("pickFolder", activity);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ExternalFolder] Picker failed: " + e.Message);
                pendingPickCallback = null;
                pendingPickUriKey = null;
                pendingPickNameKey = null;
                if (callback != null)
                {
                    callback(false, "Folder picker unavailable on this device.");
                }
            }
        }

        private class PickRunner : MonoBehaviour
        {
            private static PickRunner instance;

            public static void Ensure()
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("ExternalFolderPickRunner");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<PickRunner>();
                }
            }

            private void Update()
            {
                if (pendingPickCallback == null)
                {
                    return;
                }
                if (Time.realtimeSinceStartup > pickDeadline)
                {
                    Finish(false, "Folder pick timed out — nothing changed.");
                    return;
                }
                try
                {
                    using (AndroidJavaClass bridge = new AndroidJavaClass(BridgeClass))
                    using (AndroidJavaObject activity = UnityActivity())
                    {
                        long stamp = bridge.CallStatic<long>(
                            "lastPickStamp", activity);
                        if (stamp == pickStampBefore)
                        {
                            return;
                        }
                        if (bridge.CallStatic<bool>("lastPickCancelled", activity))
                        {
                            Finish(false, "Folder pick cancelled — nothing changed.");
                            return;
                        }
                        string uri = bridge.CallStatic<string>(
                            "chosenTreeUri", activity);
                        if (string.IsNullOrEmpty(uri))
                        {
                            Finish(false, "No folder was chosen.");
                            return;
                        }
                        string name = bridge.CallStatic<string>(
                            "displayName", activity, uri);
                        PlayerPrefs.SetString(
                            pendingPickUriKey ?? TreeUriKey, uri);
                        PlayerPrefs.SetString(
                            pendingPickNameKey ?? FolderNameKey,
                            string.IsNullOrEmpty(name) ? "chosen folder" : name);
                        PlayerPrefs.Save();
                        Finish(true,
                            PlayerPrefs.GetString(
                                pendingPickNameKey
                                    ?? FolderNameKey,
                                "chosen folder"));
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[ExternalFolder] Pick poll failed: " + e.Message);
                    Finish(false, "Folder pick failed — nothing changed.");
                }
            }

            private void Finish(bool ok, string message)
            {
                Action<bool, string> callback = pendingPickCallback;
                pendingPickCallback = null;
                pendingPickUriKey = null;
                pendingPickNameKey = null;
                if (callback != null)
                {
                    callback(ok, message);
                }
            }
        }

        // ---------- raw folder operations ----------

        public static List<Entry> ListEntries(string subFolder)
        {
            return ListEntriesIn(TreeUri, subFolder);
        }

        private static List<Entry> ListEntriesIn(string treeUri,
            string subFolder)
        {
            List<Entry> entries = new List<Entry>();
            if (!TreeReady(treeUri))
            {
                return entries;
            }
            try
            {
                using (AndroidJavaClass bridge = new AndroidJavaClass(BridgeClass))
                using (AndroidJavaObject activity = UnityActivity())
                {
                    string raw = bridge.CallStatic<string>(
                        "listEntries", activity, treeUri, subFolder ?? "");
                    if (string.IsNullOrEmpty(raw))
                    {
                        return entries;
                    }
                    string[] lines = raw.Split('\n');
                    foreach (string line in lines)
                    {
                        if (string.IsNullOrEmpty(line))
                        {
                            continue;
                        }
                        string[] parts = line.Split('\t');
                        if (parts.Length < 3)
                        {
                            continue;
                        }
                        long size;
                        long.TryParse(parts[2], out size);
                        entries.Add(new Entry
                        {
                            Name = parts[0],
                            SubFolder = subFolder ?? "",
                            Size = size,
                            IsDirectory = parts[1] ==
                                "vnd.android.document/directory"
                        });
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ExternalFolder] List failed: " + e.Message);
            }
            entries.Sort(delegate (Entry a, Entry b)
            {
                return string.Compare(a.Name, b.Name,
                    StringComparison.OrdinalIgnoreCase);
            });
            return entries;
        }

        public static bool Exists(string subFolder, string name)
        {
            return ExistsIn(TreeUri, subFolder, name);
        }

        private static bool ExistsIn(string treeUri,
            string subFolder, string name)
        {
            if (!TreeReady(treeUri))
            {
                return false;
            }
            try
            {
                using (AndroidJavaClass bridge = new AndroidJavaClass(BridgeClass))
                using (AndroidJavaObject activity = UnityActivity())
                {
                    return bridge.CallStatic<bool>(
                        "exists", activity, treeUri, subFolder ?? "", name);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ExternalFolder] Exists failed: " + e.Message);
                return false;
            }
        }

        public static bool Write(string subFolder, string name, string mime,
            byte[] data, bool overwrite)
        {
            return WriteTo(TreeUri, subFolder, name, mime, data,
                overwrite);
        }

        private static bool WriteTo(string treeUri,
            string subFolder, string name, string mime,
            byte[] data, bool overwrite)
        {
            if (!TreeReady(treeUri) || data == null)
            {
                return false;
            }
            try
            {
                using (AndroidJavaClass bridge = new AndroidJavaClass(BridgeClass))
                using (AndroidJavaObject activity = UnityActivity())
                {
                    return bridge.CallStatic<bool>("writeFile", activity, treeUri,
                        subFolder ?? "", name, mime, data, overwrite);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ExternalFolder] Write failed: " + e.Message);
                return false;
            }
        }

        public static byte[] Read(string subFolder, string name)
        {
            return ReadFrom(TreeUri, subFolder, name);
        }

        private static byte[] ReadFrom(string treeUri,
            string subFolder, string name)
        {
            if (!TreeReady(treeUri))
            {
                return null;
            }
            try
            {
                using (AndroidJavaClass bridge = new AndroidJavaClass(BridgeClass))
                using (AndroidJavaObject activity = UnityActivity())
                {
                    return bridge.CallStatic<byte[]>(
                        "readFile", activity, treeUri, subFolder ?? "", name);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ExternalFolder] Read failed: " + e.Message);
                return null;
            }
        }

        // ---------- mods ----------

        public static string ModZipName(ModVehicleDef def)
        {
            return def.Id + ".zip";
        }

        /// <summary>Zips a mod folder (all files, relative paths).</summary>
        public static byte[] ZipModFolder(ModVehicleDef def)
        {
            try
            {
                if (def == null || string.IsNullOrEmpty(def.FolderPath)
                    || !Directory.Exists(def.FolderPath))
                {
                    return null;
                }
                using (MemoryStream memory = new MemoryStream())
                {
                    using (ZipArchive archive = new ZipArchive(
                        memory, ZipArchiveMode.Create, true))
                    {
                        string[] files = Directory.GetFiles(
                            def.FolderPath, "*", SearchOption.AllDirectories);
                        foreach (string file in files)
                        {
                            string relative = file.Substring(
                                def.FolderPath.Length).TrimStart(
                                Path.DirectorySeparatorChar,
                                Path.AltDirectorySeparatorChar);
                            ZipArchiveEntry entry = archive.CreateEntry(
                                relative.Replace('\\', '/'),
                                System.IO.Compression.CompressionLevel.Optimal);
                            using (Stream target = entry.Open())
                            using (FileStream source = File.OpenRead(file))
                            {
                                source.CopyTo(target);
                            }
                        }
                    }
                    return memory.ToArray();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ExternalFolder] Zip mod failed: " + e.Message);
                return null;
            }
        }

        public static bool ExportMod(ModVehicleDef def, bool overwrite,
            out string message)
        {
            message = null;
            if (!FolderReady)
            {
                message = "Choose an external folder first.";
                return false;
            }
            byte[] zip = ZipModFolder(def);
            if (zip == null)
            {
                message = "Could not zip " + def.DisplayName + ".";
                return false;
            }
            string name = ModZipName(def);
            if (!Write(ModsSubFolder, name, "application/zip", zip, overwrite))
            {
                message = Exists(ModsSubFolder, name) && !overwrite
                    ? name + " already exists in " + FolderDisplayName + "."
                    : "Export of " + name + " failed.";
                return false;
            }
            message = "Exported " + name + " to " + FolderDisplayName
                + "/Groundfire/Mods.";
            return true;
        }

        /// <summary>
        /// Mod zips available to import: Groundfire/Mods first,
        /// then any .zip in the chosen folder itself.
        /// </summary>
        /// <summary>
        /// Build #481 (Jesse): writes an exported model zip into
        /// Groundfire/Mods in the chosen folder, picking a free
        /// _2/_3... name instead of overwriting anything already
        /// there. Returns the final file name, or null on failure.
        /// </summary>
        public static string WriteExportZip(string fileName, byte[] zipBytes)
        {
            if (!FolderReady || zipBytes == null
                || string.IsNullOrEmpty(fileName))
            {
                return null;
            }
            string stem = fileName.EndsWith(".zip",
                StringComparison.OrdinalIgnoreCase)
                ? fileName.Substring(0, fileName.Length - 4) : fileName;
            for (int suffix = 1; suffix <= 99; suffix++)
            {
                string candidate = suffix == 1
                    ? stem + ".zip" : stem + "_" + suffix + ".zip";
                if (Exists(ModsSubFolder, candidate))
                {
                    continue;
                }
                if (Write(ModsSubFolder, candidate,
                    "application/zip", zipBytes, false))
                {
                    return candidate;
                }
                return null;
            }
            return null;
        }

        public static List<Entry> ListImportableMods()
        {
            List<Entry> result = new List<Entry>();
            foreach (Entry entry in ListEntries(ModsSubFolder))
            {
                if (!entry.IsDirectory && entry.Name.EndsWith(
                    ".zip", StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(entry);
                }
            }
            foreach (Entry entry in ListEntries(""))
            {
                if (!entry.IsDirectory && entry.Name.EndsWith(
                    ".zip", StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(entry);
                }
            }
            return result;
        }

        /// <summary>
        /// Validates a mod zip without writing anything: it must
        /// open, hold a mesh (.obj/.aem/.glb), and carry no
        /// path-traversal entries.
        /// </summary>
        public static bool ValidateModZip(byte[] zipBytes, out string error)
        {
            error = null;
            if (zipBytes == null || zipBytes.Length == 0)
            {
                error = "empty file";
                return false;
            }
            try
            {
                using (MemoryStream memory = new MemoryStream(zipBytes))
                using (ZipArchive archive = new ZipArchive(
                    memory, ZipArchiveMode.Read))
                {
                    bool hasMesh = false;
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        string name = entry.FullName.Replace('\\', '/');
                        if (name.IndexOf("..", StringComparison.Ordinal) >= 0
                            || name.StartsWith("/", StringComparison.Ordinal))
                        {
                            error = "unsafe paths in zip";
                            return false;
                        }
                        string lower = name.ToLowerInvariant();
                        if (lower.EndsWith(".obj") || lower.EndsWith(".aem")
                            || lower.EndsWith(".glb"))
                        {
                            hasMesh = true;
                        }
                    }
                    if (!hasMesh)
                    {
                        error = "no mesh (.obj/.aem/.glb) in zip";
                        return false;
                    }
                    return true;
                }
            }
            catch (Exception e)
            {
                error = "not a readable zip (" + e.Message + ")";
                return false;
            }
        }

        /// <summary>
        /// Imports one mod zip from the external folder. The mod
        /// id is the zip file name. When that mod is already
        /// installed and overwrite is false, nothing is written
        /// and message says so — the caller confirms and retries
        /// with overwrite true, which replaces the installed
        /// folder. On success ModManager rescans.
        /// </summary>
        public static bool ImportMod(Entry entry, bool overwrite,
            out string message)
        {
            message = null;
            if (!FolderReady)
            {
                message = "Choose an external folder first.";
                return false;
            }
            string id = Path.GetFileNameWithoutExtension(entry.Name);
            if (string.IsNullOrEmpty(id))
            {
                message = "Bad mod file name: " + entry.Name;
                return false;
            }
            byte[] zipBytes = Read(entry.SubFolder, entry.Name);
            string error;
            if (!ValidateModZip(zipBytes, out error))
            {
                message = entry.Name + " was not imported — " + error + ".";
                return false;
            }
            string targetFolder = Path.Combine(ModManager.ModsRoot, id);
            if (Directory.Exists(targetFolder) && !overwrite)
            {
                message = "Mod '" + id + "' is already installed.";
                return false;
            }
            try
            {
                Directory.CreateDirectory(ModManager.ModsRoot);
                if (Directory.Exists(targetFolder))
                {
                    Directory.Delete(targetFolder, true);
                }
                string zipPath = Path.Combine(ModManager.ModsRoot, id + ".zip");
                File.WriteAllBytes(zipPath, zipBytes);
                ModManager.Scan();
                if (ModManager.FindDef(id) == null)
                {
                    message = entry.Name + " imported but no vehicle was "
                        + "found in it — check the mod contents.";
                    return false;
                }
                message = "Imported mod '" + id + "' from "
                    + FolderDisplayName + ".";
                return true;
            }
            catch (Exception e)
            {
                message = "Import of " + entry.Name + " failed: " + e.Message;
                return false;
            }
        }


        // ---------- equip presets ----------

        /// <summary>Exports every equip preset as one JSON file
        /// straight into the chosen preset folder itself (v581:
        /// exact folder, no subfolder). Overwrite is the
        /// caller's confirmation, same rule as saves and
        /// mods.</summary>
        public static bool ExportPresets(bool overwrite,
            out string message)
        {
            message = null;
            if (!PresetFolderReady)
            {
                message = "Choose a preset folder first.";
                return false;
            }
            if (EquipPresetStore.Presets.Count == 0)
            {
                message = "No presets saved yet — nothing "
                    + "to export.";
                return false;
            }
            byte[] bytes = Encoding.UTF8.GetBytes(
                EquipPresetStore.ExportJson());
            string name = EquipPresetStore.ExportFileName;
            if (!WriteTo(PresetTreeUri, "", name,
                    "application/json", bytes, overwrite))
            {
                message = PresetExportExists() && !overwrite
                    ? name + " already exists in "
                        + PresetFolderDisplayName + "."
                    : "Export of " + name + " failed.";
                return false;
            }
            message = "Exported " + EquipPresetStore.Presets.Count
                + " preset(s) to " + PresetFolderDisplayName
                + "/" + name + ".";
            return true;
        }

        /// <summary>True when the preset export file already
        /// sits in the chosen preset folder itself.</summary>
        public static bool PresetExportExists()
        {
            return ExistsIn(PresetTreeUri, "",
                EquipPresetStore.ExportFileName);
        }

        /// <summary>Valid preset files available to import: the
        /// chosen preset folder itself first (where v581+
        /// exports land), then the older Groundfire/Presets
        /// subfolder inside it, so earlier exports are still
        /// found. Files that do not parse as presets (saves
        /// dropped in the folder, for example) are not
        /// shown.</summary>
        public static List<Entry> ListImportablePresets()
        {
            List<Entry> result = new List<Entry>();
            List<Entry> candidates = new List<Entry>();
            candidates.AddRange(ListEntriesIn(PresetTreeUri, ""));
            candidates.AddRange(ListEntriesIn(PresetTreeUri,
                PresetsSubFolder));
            for (int i = 0; i < candidates.Count; i++)
            {
                Entry entry = candidates[i];
                if (entry.IsDirectory || !entry.Name.EndsWith(
                        ".json", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                List<EquipPresetSave> parsed;
                string error;
                if (ReadPresetFile(entry, out parsed, out error))
                {
                    entry.Size = parsed.Count;
                    result.Add(entry);
                }
            }
            return result;
        }

        public static bool ReadPresetFile(Entry entry,
            out List<EquipPresetSave> parsed, out string error)
        {
            parsed = null;
            error = null;
            byte[] bytes = ReadFrom(PresetTreeUri,
                entry.SubFolder, entry.Name);
            if (bytes == null || bytes.Length == 0)
            {
                error = "could not read " + entry.Name;
                return false;
            }
            return EquipPresetStore.TryParsePresets(
                Encoding.UTF8.GetString(bytes),
                out parsed, out error);
        }

        // ---------- saves ----------

        public static bool ExportSaveSlot(int slot, bool overwrite,
            out string message)
        {
            message = null;
            if (!FolderReady)
            {
                message = "Choose an external folder first.";
                return false;
            }
            if (SaveSystem.PeekSlot(slot) == null)
            {
                message = "Slot " + slot + " is empty — nothing to export.";
                return false;
            }
            string name = SaveSystem.FileNameForSlot(slot);
            byte[] bytes;
            try
            {
                bytes = File.ReadAllBytes(SaveSystem.SavePathForSlot(slot));
            }
            catch (Exception e)
            {
                message = "Could not read slot " + slot + ": " + e.Message;
                return false;
            }
            if (!Write(SavesSubFolder, name, "application/json",
                bytes, overwrite))
            {
                message = Exists(SavesSubFolder, name) && !overwrite
                    ? name + " already exists in " + FolderDisplayName + "."
                    : "Export of " + name + " failed.";
                return false;
            }
            message = "Exported " + name + " to " + FolderDisplayName
                + "/Groundfire/Saves.";
            return true;
        }

        /// <summary>Build #523 (Jesse): exports the crash save to
        /// the external folder under its own file name, confirming
        /// via the caller's overwrite flow like a slot export.</summary>
        public static bool ExportCrashSave(bool overwrite,
            out string message)
        {
            message = null;
            if (!FolderReady)
            {
                message = "Choose an external folder first.";
                return false;
            }
            if (!SaveSystem.HasCrashSave())
            {
                message = "No crash save yet — nothing to export.";
                return false;
            }
            string name = SaveSystem.CrashSaveFileName;
            byte[] bytes;
            try
            {
                bytes = File.ReadAllBytes(SaveSystem.CrashSavePath);
            }
            catch (Exception e)
            {
                message = "Could not read the crash save: " + e.Message;
                return false;
            }
            if (!Write(SavesSubFolder, name, "application/json",
                bytes, overwrite))
            {
                message = Exists(SavesSubFolder, name) && !overwrite
                    ? name + " already exists in " + FolderDisplayName + "."
                    : "Export of " + name + " failed.";
                return false;
            }
            message = "Exported " + name + " to " + FolderDisplayName
                + "/Groundfire/Saves.";
            return true;
        }

        /// <summary>
        /// Exports every occupied slot plus the autosave and the
        /// crash save (when valid). Returns how many files were
        /// written; conflicts lists names that already exist when
        /// overwrite is false.
        /// </summary>
        public static int ExportAllSaves(bool overwrite,
            out List<string> conflicts, out string message)
        {
            conflicts = new List<string>();
            message = null;
            if (!FolderReady)
            {
                message = "Choose an external folder first.";
                return 0;
            }
            int written = 0;
            for (int slot = 1; slot <= SaveSystem.SlotCount; slot++)
            {
                if (SaveSystem.PeekSlot(slot) == null)
                {
                    continue;
                }
                string name = SaveSystem.FileNameForSlot(slot);
                if (!overwrite && Exists(SavesSubFolder, name))
                {
                    conflicts.Add(name);
                    continue;
                }
                string slotMessage;
                if (ExportSaveSlot(slot, overwrite, out slotMessage))
                {
                    written++;
                }
            }
            if (SaveSystem.HasAutosave())
            {
                string name = SaveSystem.AutosaveFileName;
                if (!overwrite && Exists(SavesSubFolder, name))
                {
                    conflicts.Add(name);
                }
                else
                {
                    try
                    {
                        byte[] bytes = File.ReadAllBytes(SaveSystem.AutosavePath);
                        if (Write(SavesSubFolder, name, "application/json",
                            bytes, overwrite))
                        {
                            written++;
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[ExternalFolder] Autosave export "
                            + "failed: " + e.Message);
                    }
                }
            }
            // Build #523 (Jesse): the crash save rides along in
            // export-all, same conflict rule as the autosave.
            if (SaveSystem.HasCrashSave())
            {
                string name = SaveSystem.CrashSaveFileName;
                if (!overwrite && Exists(SavesSubFolder, name))
                {
                    conflicts.Add(name);
                }
                else
                {
                    string crashMessage;
                    if (ExportCrashSave(overwrite, out crashMessage))
                    {
                        written++;
                    }
                }
            }
            message = written == 0 && conflicts.Count == 0
                ? "No saves to export."
                : "Exported " + written + " save(s) to " + FolderDisplayName
                    + "/Groundfire/Saves.";
            return written;
        }

        /// <summary>
        /// Save files available to import: Groundfire/Saves first,
        /// then any .json in the chosen folder itself.
        /// </summary>
        public static List<Entry> ListImportableSaves()
        {
            List<Entry> result = new List<Entry>();
            foreach (Entry entry in ListEntries(SavesSubFolder))
            {
                if (!entry.IsDirectory && entry.Name.EndsWith(
                    ".json", StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(entry);
                }
            }
            foreach (Entry entry in ListEntries(""))
            {
                if (!entry.IsDirectory && entry.Name.EndsWith(
                    ".json", StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(entry);
                }
            }
            return result;
        }

        /// <summary>
        /// Build #504 (Jesse): slot number named by a save file
        /// (groundfire_save_slot14.json / groundfire_save_slot15.json,
        /// also slot05 style), or 0 when the name names no slot.
        /// Importing such a file targets that slot directly.
        /// </summary>
        public static int SlotFromSaveFileName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return 0;
            }
            string lower = name.ToLowerInvariant();
            int at = lower.IndexOf("_slot", StringComparison.Ordinal);
            if (at < 0 || !lower.StartsWith("groundfire_save",
                StringComparison.Ordinal))
            {
                return 0;
            }
            int i = at + 5;
            int slot = 0;
            bool any = false;
            while (i < lower.Length && char.IsDigit(lower[i]))
            {
                slot = slot * 10 + (lower[i] - '0');
                any = true;
                i++;
            }
            if (!any || slot < 1 || slot > SaveSystem.SlotCount)
            {
                return 0;
            }
            return slot;
        }

        /// <summary>
        /// Reads and validates an external save file. Returns the
        /// JSON only when it is a valid Groundfire save, so the
        /// caller can run its normal slot-pick + overwrite
        /// confirmations before anything is written.
        /// </summary>
        public static string ReadValidatedSave(Entry entry, out string error)
        {
            error = null;
            byte[] bytes = Read(entry.SubFolder, entry.Name);
            if (bytes == null || bytes.Length == 0)
            {
                error = "could not read " + entry.Name;
                return null;
            }
            string json = Encoding.UTF8.GetString(bytes);
            SaveData data;
            if (!SaveSystem.TryValidateSaveJson(json, out data))
            {
                error = entry.Name + " is not a valid Groundfire save";
                return null;
            }
            return json;
        }
    }
}
