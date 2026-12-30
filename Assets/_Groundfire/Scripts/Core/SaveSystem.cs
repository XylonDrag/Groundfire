using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Save/load for Groundfire (DESIGN.md section 8).
    /// JSON via UnityEngine.JsonUtility, files in
    /// Application.persistentDataPath.
    ///
    /// 2026-11-29 (Jesse): 15 save slots. Slot 1 IS the original
    /// "groundfire_save.json" — never renamed or moved, so existing
    /// progress stays in slot 1 with zero migration. Slots 2–15 are
    /// "groundfire_save_slot02.json" … "groundfire_save_slot15.json".
    /// Save/Load/HasSave operate on the ACTIVE slot; SetActiveSlot
    /// (persisted in PlayerPrefs "activeSaveSlot", default 1) chooses
    /// it. Once a slot is loaded or a New Game is started in one, ALL
    /// later saves go to that slot — no save ever writes to a
    /// different slot. PeekSlot reads any slot without changing the
    /// active one (for the slot-select screen).
    ///
    /// 2026-11-30 (Jesse): a dedicated AUTOSAVE slot. Every dock at
    /// any garage or station writes the full game state to
    /// "groundfire_save_autosave.json" — and ONLY there. The autosave
    /// is deliberately NOT a slot: it never passes through
    /// FileNameForSlot / SaveToSlot / SavePathForSlot (all of which
    /// clamp to 1–15), so no autosave can ever overwrite slots 1–15,
    /// and loading it never changes which slot later manual saves
    /// go to except through the recorded source slot (see
    /// AutosaveSourceSlot). Manual saves still go to slots 1–15
    /// only (pause SAVE, story step, New Game overwrite).
    ///
    /// SaveData itself lives in GameData.cs (W1). This class is deliberately
    /// shape-agnostic: it serialises whatever SaveData holds, except for
    /// two fields it reads for validation — see DEVIATIONS.md for the
    /// exact field-name contract (version, ownedVehicles).
    ///
    /// Failure contract: corrupt / missing / wrong-version save -&gt;
    /// Load() returns null and HasSave() returns false. Save/Load never throw.
    /// Android-only scope: no desktop-specific behaviour in this class.
    /// </summary>
    public static class SaveSystem
    {
        public const int SlotCount = 15;

        // 2026-11-30 (Jesse): the autosave is a separate file, NOT a
        // slot. Nothing in this class routes it through the
        // slot-clamped helpers below — that separation is the whole
        // guarantee that docking can never overwrite slots 1–15.
        public const string AutosaveFileName = "groundfire_save_autosave.json";

        // 2026-12-24 (build #523 / v515, Jesse): a dedicated
        // CRASH SAVE slot below the autosave on the load screen.
        // GameManager overwrites it with the full current state
        // every 60 seconds of gameplay, so a crash/lag-kill loses
        // at most a minute. Like the autosave it is its own file,
        // never a numbered slot, so the 60-second write can never
        // overwrite slots 1-15 or the dock autosave. Unlike the
        // autosave it IS importable/exportable (internal
        // SaveExports and the external folder, export-all
        // included) under this same file name.
        public const string CrashSaveFileName = "groundfire_save_crash.json";

        // 2026-12-01 (Jesse): save import/export. Exported saves
        // live in "<persistentDataPath>/SaveExports/" so the player
        // can reach them from a file manager
        // (Android/data/com.jesse.groundfire/files/SaveExports).
        // The same folder is the import source, so an export
        // round-trips. The autosave is never a slot, so it can
        // never be exported through here.
        public const string ExportFolderName = "SaveExports";

        /// <summary>The folder exported saves are written to / read from.</summary>
        public static string ExportFolderPath
        {
            get { return Application.persistentDataPath + "/" + ExportFolderName; }
        }

        /// <summary>
        /// The export folder as the player sees it in a file manager:
        /// the "/storage/emulated/0/" prefix is stripped on Android
        /// so the label reads
        /// "Android/data/com.jesse.groundfire/files/SaveExports".
        /// </summary>
        public static string ExportFolderDisplayPath
        {
            get
            {
                string path = ExportFolderPath;
                const string androidRoot = "/storage/emulated/0/";
                if (path.StartsWith(androidRoot))
                {
                    return path.Substring(androidRoot.Length);
                }
                return path;
            }
        }

        // 2026-12-23 (build #501 / v493, Jesse): the maxed
        // own-everything save ships INSIDE the APK as
        // Resources/Saves/groundfire_save_slot15.json, a bundled
        // TextAsset and is seeded into slot 15 on first use, so
        // a fresh install already has it on the LOAD screen.
        // Seeding only ever writes when slot 15's file is
        // ABSENT — an existing slot 15 (the player's own save,
        // even a corrupt one) is never overwritten. Once seeded
        // it is an ordinary slot-15 save: loading, saving over,
        // exporting and importing all behave as for any slot.
        public const int BundledSaveSlot = 15;
        private const string BundledSaveResourcePath =
            "Saves/groundfire_save_slot15";

        // 2026-12-23 (build #502 / v494, Jesse): a second
        // bundled save, Resources/Saves/
        // groundfire_save_slot14.json, in slot 14 — a fresh new game (starter
        // Cloud Cutter only, nothing else owned) carrying the
        // same credit balance as the slot-15 maxed save. Same
        // seeding rule: written only when slot 14 is absent.
        public const int StarterSaveSlot = 14;
        private const string StarterSaveResourcePath =
            "Saves/groundfire_save_slot14";
        private static bool bundledSeedAttempted;

        private const string HasSaveKey = "hasSave";
        private const string ActiveSlotKey = "activeSaveSlot";
        private const string AutosaveSourceSlotKey = "autosaveSourceSlot";
        private const string CrashSaveSourceSlotKey = "crashSaveSourceSlot";
        private const int CurrentSaveVersion = 1;

        private static int activeSlot = -1;

        /// <summary>
        /// The slot all saves/loads use until SetActiveSlot changes it.
        /// Persisted in PlayerPrefs; default 1.
        /// </summary>
        public static int ActiveSlot
        {
            get
            {
                if (activeSlot < 1 || activeSlot > SlotCount)
                {
                    activeSlot = Mathf.Clamp(PlayerPrefs.GetInt(ActiveSlotKey, 1), 1, SlotCount);
                }
                return activeSlot;
            }
        }

        public static void SetActiveSlot(int slot)
        {
            activeSlot = Mathf.Clamp(slot, 1, SlotCount);
            PlayerPrefs.SetInt(ActiveSlotKey, activeSlot);
            PlayerPrefs.Save();
        }

        // v588 (Jesse): slot 1's file is
        // groundfire_save_slot01.json like every other
        // slot (was groundfire_save.json). The legacy file
        // is moved to the new name on first access when
        // slot01 does not exist yet, so no save is lost;
        // importing a legacy-named file still works (the
        // importer reads whatever file is picked).
        private const string LegacySlot1FileName =
            "groundfire_save.json";
        private static bool slot1MigrationChecked;

        public static string FileNameForSlot(int slot)
        {
            slot = Mathf.Clamp(slot, 1, SlotCount);
            return "groundfire_save_slot" + slot.ToString("D2") + ".json";
        }

        public static string SavePathForSlot(int slot)
        {
            slot = Mathf.Clamp(slot, 1, SlotCount);
            string path = Application.persistentDataPath
                + "/" + FileNameForSlot(slot);
            if (slot == 1 && !slot1MigrationChecked)
            {
                slot1MigrationChecked = true;
                try
                {
                    string legacy = Application.persistentDataPath
                        + "/" + LegacySlot1FileName;
                    if (!File.Exists(path) && File.Exists(legacy))
                    {
                        File.Move(legacy, path);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[SaveSystem] slot01 "
                        + "migration failed: " + e.Message);
                }
            }
            return path;
        }

        public static string SavePath
        {
            get { return SavePathForSlot(ActiveSlot); }
        }

        public static bool Save(SaveData data)
        {
            return SaveToSlot(data, ActiveSlot);
        }

        /// <summary>
        /// Build #507 (Jesse): returns true only when the slot
        /// file was written AND reads back as a valid save, so
        /// callers never report "saved" for a failed write.
        /// Any slot 1-15 may be written/overwritten, including
        /// after loading the autosave.
        /// </summary>
        public static bool SaveToSlot(SaveData data, int slot)
        {
            if (data == null)
            {
                Debug.LogWarning("[SaveSystem] Save called with null data; nothing written.");
                return false;
            }
            slot = Mathf.Clamp(slot, 1, SlotCount);
            try
            {
                data.version = CurrentSaveVersion;
                string json = JsonUtility.ToJson(data, true);
                // Build #507 follow-up (Jesse): nothing from
                // Kaamo world/station was saving over any save.
                // Validate the serialized game BEFORE touching
                // the target slot, including that world 14 /
                // KaamoJackpot station dock state survives the
                // round-trip. A bad build therefore cannot
                // clobber the old save or falsely report success.
                SaveData parsed;
                if (!TryValidateSaveJson(json, out parsed)
                    || parsed == null
                    || parsed.currentWorld != data.currentWorld
                    || parsed.currentTown != data.currentTown
                    || parsed.dockedInHangar != data.dockedInHangar
                    || parsed.dockedGarageTown != data.dockedGarageTown
                    || parsed.credits != data.credits
                    || parsed.ownedVehicles.Count
                        != data.ownedVehicles.Count)
                {
                    Debug.LogError("[SaveSystem] Save to slot " + slot
                        + " failed pre-write validation for world "
                        + data.currentWorld + " town "
                        + data.currentTown + "; old save kept.");
                    return false;
                }
                File.WriteAllText(SavePathForSlot(slot), json);
                SaveData check;
                if (!TryLoadFromPath(SavePathForSlot(slot), out check)
                    || check == null
                    || check.currentWorld != data.currentWorld
                    || check.currentTown != data.currentTown
                    || check.dockedGarageTown != data.dockedGarageTown)
                {
                    Debug.LogError("[SaveSystem] Save to slot " + slot
                        + " did not read back as the same valid save.");
                    return false;
                }
                if (slot == 1)
                {
                    PlayerPrefs.SetInt(HasSaveKey, 1);
                    PlayerPrefs.Save();
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Save failed: " + e.Message);
                return false;
            }
        }

        // ---------- autosave (2026-11-30, Jesse) ----------
        //
        // The autosave is NOT a slot and never touches the slot
        // helpers: it writes straight to its own file, so it can
        // never overwrite slots 1–15, and it never changes
        // ActiveSlot. The slot the player was on when the autosave
        // was written is recorded in PlayerPrefs so loading the
        // autosave can put later manual saves back on that slot.

        public static string AutosavePath
        {
            get { return Application.persistentDataPath + "/" + AutosaveFileName; }
        }

        /// <summary>
        /// The slot the player was on when the autosave was last
        /// written, or -1 when no autosave has been written yet.
        /// </summary>
        public static int AutosaveSourceSlot
        {
            get
            {
                int slot = PlayerPrefs.GetInt(AutosaveSourceSlotKey, -1);
                return (slot >= 1 && slot <= SlotCount) ? slot : -1;
            }
        }

        /// <summary>
        /// Writes the full game state to the autosave file ONLY.
        /// Returns true on success. Never calls SaveToSlot/Save, so
        /// it cannot write to slots 1–15. Does not change ActiveSlot.
        /// </summary>
        public static bool SaveAutosave(SaveData data)
        {
            if (data == null)
            {
                Debug.LogWarning("[SaveSystem] SaveAutosave called with null data; nothing written.");
                return false;
            }
            try
            {
                data.version = CurrentSaveVersion;
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(AutosavePath, json);
                PlayerPrefs.SetInt(AutosaveSourceSlotKey, ActiveSlot);
                PlayerPrefs.Save();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Autosave failed: " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// Reads the autosave WITHOUT changing the active slot.
        /// Returns null when there is no autosave or it is corrupt.
        /// </summary>
        public static SaveData PeekAutosave()
        {
            SaveData data;
            if (!TryLoadFromPath(AutosavePath, out data))
            {
                return null;
            }
            return data;
        }

        /// <summary>True when the autosave file holds a valid save.</summary>
        public static bool HasAutosave()
        {
            if (!File.Exists(AutosavePath))
            {
                return false;
            }
            SaveData data;
            return TryLoadFromPath(AutosavePath, out data) && data != null;
        }

        // ---------- crash save (build #523 / v515, Jesse) ----------
        //
        // Same separation as the autosave: own file, never routed
        // through the slot-clamped helpers, never changes
        // ActiveSlot. The write is validated BEFORE the old crash
        // save is touched and lands via a temp file + replace, so
        // a crash DURING the 60-second write cannot leave a
        // half-written crash save behind — the previous one (or
        // the new one) is always whole.

        public static string CrashSavePath
        {
            get { return Application.persistentDataPath + "/" + CrashSaveFileName; }
        }

        /// <summary>The slot the player was on when the crash save
        /// was last written/imported, or -1 when none recorded.</summary>
        public static int CrashSaveSourceSlot
        {
            get
            {
                int slot = PlayerPrefs.GetInt(CrashSaveSourceSlotKey, -1);
                return (slot >= 1 && slot <= SlotCount) ? slot : -1;
            }
        }

        /// <summary>Writes the full game state to the crash-save
        /// file ONLY (the 60-second overwrite). Returns true on
        /// success; a failed/invalid build keeps the old crash
        /// save. Never touches slots 1-15 or the autosave.</summary>
        public static bool SaveCrashSave(SaveData data)
        {
            if (data == null)
            {
                Debug.LogWarning("[SaveSystem] SaveCrashSave called with null data; nothing written.");
                return false;
            }
            try
            {
                data.version = CurrentSaveVersion;
                string json = JsonUtility.ToJson(data, true);
                SaveData parsed;
                if (!TryValidateSaveJson(json, out parsed) || parsed == null
                    || parsed.currentWorld != data.currentWorld
                    || parsed.currentTown != data.currentTown
                    || parsed.credits != data.credits
                    || parsed.ownedVehicles.Count != data.ownedVehicles.Count)
                {
                    Debug.LogError("[SaveSystem] Crash save failed pre-write validation; old crash save kept.");
                    return false;
                }
                WriteFileAtomically(CrashSavePath, json);
                PlayerPrefs.SetInt(CrashSaveSourceSlotKey, ActiveSlot);
                PlayerPrefs.Save();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Crash save failed: " + e.Message);
                return false;
            }
        }

        // Temp file in the same folder, then replace — a crash
        // mid-write leaves the previous file whole.
        private static void WriteFileAtomically(string path, string contents)
        {
            string tempPath = path + ".tmp";
            File.WriteAllText(tempPath, contents);
            if (File.Exists(path))
            {
                try
                {
                    File.Replace(tempPath, path, null);
                    return;
                }
                catch (Exception)
                {
                    // Some Android filesystems refuse Replace;
                    // fall through to copy-overwrite.
                }
            }
            File.Copy(tempPath, path, true);
            File.Delete(tempPath);
        }

        /// <summary>Reads the crash save WITHOUT changing the
        /// active slot. Null when absent or corrupt.</summary>
        public static SaveData PeekCrashSave()
        {
            SaveData data;
            if (!TryLoadFromPath(CrashSavePath, out data))
            {
                return null;
            }
            return data;
        }

        /// <summary>True when the crash-save file holds a valid save.</summary>
        public static bool HasCrashSave()
        {
            if (!File.Exists(CrashSavePath))
            {
                return false;
            }
            SaveData data;
            return TryLoadFromPath(CrashSavePath, out data) && data != null;
        }

        /// <summary>True when a file name names the crash save
        /// (groundfire_save_crash.json, any case) — importing such
        /// a file targets the crash-save slot directly, internal
        /// and external alike.</summary>
        public static bool IsCrashSaveFileName(string name)
        {
            return !string.IsNullOrEmpty(name)
                && string.Equals(Path.GetFileName(name), CrashSaveFileName,
                    StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Writes validated JSON into the crash-save slot
        /// (import). Source slot follows the active slot, same as a
        /// 60-second write. Returns false, writing nothing, for
        /// invalid JSON.</summary>
        public static bool ImportCrashSave(string json)
        {
            try
            {
                SaveData data;
                if (!TryValidateSaveJson(json, out data))
                {
                    return false;
                }
                WriteFileAtomically(CrashSavePath, json);
                PlayerPrefs.SetInt(CrashSaveSourceSlotKey, ActiveSlot);
                PlayerPrefs.Save();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Crash-save import failed: " + e.Message);
                return false;
            }
        }

        /// <summary>Copies the crash save into the internal
        /// SaveExports folder (same _2, _3 naming as slot export).
        /// Only a valid crash save exports.</summary>
        public static bool ExportCrashSaveToFolder(out string exportedFileName)
        {
            exportedFileName = null;
            try
            {
                if (PeekCrashSave() == null)
                {
                    return false;
                }
                Directory.CreateDirectory(ExportFolderPath);
                string nameNoExt = Path.GetFileNameWithoutExtension(CrashSaveFileName);
                string candidate = CrashSaveFileName;
                int n = 2;
                while (File.Exists(ExportFolderPath + "/" + candidate))
                {
                    candidate = nameNoExt + "_" + n + ".json";
                    n++;
                }
                File.Copy(CrashSavePath, ExportFolderPath + "/" + candidate);
                exportedFileName = candidate;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Crash-save export failed: " + e.Message);
                return false;
            }
        }

        // ---------- bundled own-everything save (build #501) ----------

        /// <summary>
        /// Seeds the bundled maxed own-everything save into slot
        /// 15 when — and only when — slot 15 has no save file
        /// yet (fresh install). An existing slot-15 file is
        /// never overwritten; the one exception is the
        /// own-everything top-up below (Jesse, 2026-12-30:
        /// slot 15 always owns every vehicle, including ones
        /// added after the save was seeded), which only ever
        /// ADDS missing vehicles to a save that is still the
        /// maxed own-everything save. The bundled JSON is
        /// validated with the same contract as a load before
        /// anything is written,
        /// so a bad bundle can never create a corrupt slot.
        /// Runs at most once per session; called from the slot
        /// reads below so the LOAD screen, CONTINUE check and
        /// slot-15 load all see the seeded save. Never throws,
        /// never changes the active slot.
        /// </summary>
        public static void EnsureBundledSaveSeeded()
        {
            if (bundledSeedAttempted)
            {
                return;
            }
            bundledSeedAttempted = true;
            SeedBundledSave(BundledSaveSlot,
                BundledSaveResourcePath, "own-everything");
            TopUpSlot15OwnEverythingFile();
            SeedBundledSave(StarterSaveSlot,
                StarterSaveResourcePath, "starter");
        }

        private static void SeedBundledSave(int slot,
            string resourcePath, string label)
        {
            try
            {
                string path = SavePathForSlot(slot);
                if (File.Exists(path))
                {
                    return;
                }
                TextAsset bundled = Resources.Load<TextAsset>(
                    resourcePath);
                if (bundled == null || string.IsNullOrEmpty(bundled.text))
                {
                    Debug.LogWarning("[SaveSystem] Bundled " + label + " save missing from Resources; slot " + slot + " left empty.");
                    return;
                }
                SaveData data;
                if (!TryValidateSaveJson(bundled.text, out data))
                {
                    Debug.LogWarning("[SaveSystem] Bundled " + label + " save failed validation; slot " + slot + " left empty.");
                    return;
                }
                // Slot 15 seed: top the bundled roster up to
                // the full VehicleId list before writing, so a
                // fresh install owns every vehicle even if the
                // bundled JSON lags a newly added one.
                if (slot == BundledSaveSlot
                    && TopUpOwnEverythingVehicles(data) > 0)
                {
                    string topped = JsonUtility.ToJson(data, true);
                    SaveData check;
                    if (TryValidateSaveJson(topped, out check)
                        && check != null
                        && check.ownedVehicles.Count
                            == data.ownedVehicles.Count)
                    {
                        File.WriteAllText(path, topped);
                        Debug.Log("[SaveSystem] Seeded bundled " + label + " save into slot " + slot + " (topped up to " + data.ownedVehicles.Count + " vehicles).");
                        return;
                    }
                }
                File.WriteAllText(path, bundled.text);
                Debug.Log("[SaveSystem] Seeded bundled " + label + " save into slot " + slot + ".");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveSystem] Bundled save seeding failed: " + e.Message);
            }
        }

        /// <summary>
        /// Jesse standing rule (2026-12-30): save slot 15
        /// always includes ALL vehicles owned, because new
        /// vehicles keep being added. Adds every VehicleId
        /// missing from an own-everything save, maxed like
        /// the rest of the fleet and docked where the fleet
        /// is docked, so future vehicles join slot 15
        /// automatically on the next update — no bundled-JSON
        /// edit and no re-import needed. Only ever adds;
        /// never removes or changes an existing entry, and
        /// only fires while the save is still the maxed
        /// own-everything save (IsOwnEverythingSave), so an
        /// ordinary game saved over slot 15 is untouched.
        /// The GoF2 capital band (392-398: freighters,
        /// battleships, carrier) stays excluded — those are
        /// NPC capital hulls, not garage vehicles, and have
        /// never been in slot 15 (in Commercial that band is
        /// undefined, so every defined vehicle is owned).
        /// Returns how many vehicles were added.
        /// </summary>
        public static int TopUpOwnEverythingVehicles(SaveData data)
        {
            if (!IsOwnEverythingSave(data))
            {
                return 0;
            }
            HashSet<int> owned = new HashSet<int>();
            VehicleSaveData template = null;
            int templateScore = -1;
            Dictionary<int, int> dockedCounts =
                new Dictionary<int, int>();
            foreach (VehicleSaveData entry in data.ownedVehicles)
            {
                if (entry == null)
                {
                    continue;
                }
                owned.Add((int)entry.id);
                int score = entry.engineLv + entry.armorLv
                    + entry.cargoLv + entry.accelLv + entry.turnLv
                    + entry.damageLv + entry.fireRateLv
                    + entry.primarySlotLv + entry.secondarySlotLv
                    + entry.turretSlotLv + entry.equipmentSlotLv;
                if (score > templateScore)
                {
                    templateScore = score;
                    template = entry;
                }
                if (entry.dockedTownPlusOne > 0)
                {
                    int n;
                    dockedCounts.TryGetValue(
                        entry.dockedTownPlusOne, out n);
                    dockedCounts[entry.dockedTownPlusOne] = n + 1;
                }
            }
            if (template == null)
            {
                return 0;
            }
            // Dock new arrivals with the fleet (Kaamo Club
            // station, town 328 + 1, in the bundled save);
            // fall back to that when nothing is docked.
            int fleetDocked = 329;
            int bestDockedCount = 0;
            foreach (KeyValuePair<int, int> pair in dockedCounts)
            {
                if (pair.Value > bestDockedCount)
                {
                    bestDockedCount = pair.Value;
                    fleetDocked = pair.Key;
                }
            }
            int added = 0;
            foreach (VehicleId id in Enum.GetValues(typeof(VehicleId)))
            {
                int v = (int)id;
                if (v >= 392 && v <= 398)
                {
                    continue; // NPC capital band, see summary
                }
                if (owned.Contains(v))
                {
                    continue;
                }
                data.ownedVehicles.Add(new VehicleSaveData
                {
                    id = id,
                    engineLv = template.engineLv,
                    armorLv = template.armorLv,
                    cargoLv = template.cargoLv,
                    accelLv = template.accelLv,
                    turnLv = template.turnLv,
                    damageLv = template.damageLv,
                    fireRateLv = template.fireRateLv,
                    primarySlotLv = template.primarySlotLv,
                    secondarySlotLv = template.secondarySlotLv,
                    turretSlotLv = template.turretSlotLv,
                    equipmentSlotLv = template.equipmentSlotLv,
                    dockedTownPlusOne = id == data.currentVehicle
                        ? 0 : fleetDocked
                });
                owned.Add(v);
                added++;
            }
            if (added > 0)
            {
                Debug.Log("[SaveSystem] Slot 15 own-everything top-up: added " + added + " missing vehicle(s); fleet now " + data.ownedVehicles.Count + ".");
            }
            return added;
        }

        // Existing slot-15 file: if it is still the maxed
        // own-everything save and vehicles added since it was
        // seeded are missing, add them and write the file
        // back (validated before and after, atomic replace),
        // so the LOAD screen count and the load itself both
        // see the full fleet. Anything else — ordinary save,
        // corrupt file, nothing missing — is left byte-for-
        // byte alone. Never throws.
        private static void TopUpSlot15OwnEverythingFile()
        {
            try
            {
                string path = SavePathForSlot(BundledSaveSlot);
                if (!File.Exists(path))
                {
                    return;
                }
                SaveData data;
                if (!TryLoadFromPath(path, out data) || data == null)
                {
                    return;
                }
                int before = data.ownedVehicles != null
                    ? data.ownedVehicles.Count : 0;
                if (TopUpOwnEverythingVehicles(data) <= 0)
                {
                    return;
                }
                string json = JsonUtility.ToJson(data, true);
                SaveData parsed;
                if (!TryValidateSaveJson(json, out parsed)
                    || parsed == null
                    || parsed.credits != data.credits
                    || parsed.currentVehicle != data.currentVehicle
                    || parsed.currentTown != data.currentTown
                    || parsed.currentWorld != data.currentWorld
                    || parsed.ownedVehicles.Count
                        != data.ownedVehicles.Count
                    || parsed.ownedVehicles.Count <= before)
                {
                    Debug.LogWarning("[SaveSystem] Slot 15 top-up failed validation; existing slot 15 kept.");
                    return;
                }
                WriteFileAtomically(path, json);
                SaveData check;
                if (!TryLoadFromPath(path, out check)
                    || check == null
                    || check.ownedVehicles.Count
                        != data.ownedVehicles.Count)
                {
                    Debug.LogWarning("[SaveSystem] Slot 15 top-up did not read back as the full fleet.");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveSystem] Slot 15 top-up failed: " + e.Message);
            }
        }

        /// <summary>
        /// True when a save is (still) the maxed own-everything
        /// save — every vehicle owned and the bundled credit
        /// balance intact. Drives the "OWN EVERYTHING (MAXED)"
        /// slot-row label; a New Game or ordinary save written
        /// over slot 15 drops the label on its own.
        /// </summary>
        public static bool IsOwnEverythingSave(SaveData data)
        {
            return data != null
                && data.ownedVehicles != null
                && data.ownedVehicles.Count >= 390
                && data.credits >= 9999999999L;
        }

        /// <summary>
        /// True when a save is (still) the bundled starter save
        /// — only the Cloud Cutter owned, at the slot-15 credit
        /// balance. Drives the "STARTER + CREDITS" slot-row
        /// label; playing/saving over slot 14 drops it.
        /// </summary>
        public static bool IsStarterSave(SaveData data)
        {
            return data != null
                && data.ownedVehicles != null
                && data.ownedVehicles.Count <= 2
                && data.currentVehicle == VehicleId.CloudCutter
                && data.credits >= 9999999999L;
        }

        // ---------- load ----------

        public static SaveData Load()
        {
            if (ActiveSlot == BundledSaveSlot
                || ActiveSlot == StarterSaveSlot)
            {
                EnsureBundledSaveSeeded();
            }
            SaveData data;
            if (!TryLoad(out data))
            {
                return null;
            }
            return data;
        }

        /// <summary>
        /// Reads a slot WITHOUT changing the active slot (slot-select
        /// screen). Returns null when the slot is empty or corrupt.
        /// </summary>
        public static SaveData PeekSlot(int slot)
        {
            int clampedSlot = Mathf.Clamp(slot, 1, SlotCount);
            if (clampedSlot == BundledSaveSlot
                || clampedSlot == StarterSaveSlot)
            {
                EnsureBundledSaveSeeded();
            }
            SaveData data;
            if (!TryLoadFromPath(SavePathForSlot(slot), out data))
            {
                return null;
            }
            return data;
        }

        /// <summary>
        /// True when any slot 1–15 holds a valid save, or the
        /// autosave file holds one (so CONTINUE is offered to a
        /// player whose only save is the autosave).
        /// </summary>
        public static bool AnySave()
        {
            if (HasAutosave() || HasCrashSave())
            {
                return true;
            }
            for (int slot = 1; slot <= SlotCount; slot++)
            {
                if (HasSaveInSlot(slot))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// True only when the active slot holds a valid save.
        /// Build #507 (Jesse): every slot, slot 1 included,
        /// checks file + parse only — a valid slot-1 file is a
        /// save even when the legacy PlayerPrefs flag is missing
        /// (reinstall/restore/import), and the flag is healed.
        /// </summary>
        public static bool HasSave()
        {
            return HasSaveInSlot(ActiveSlot);
        }

        public static bool HasSaveInSlot(int slot)
        {
            slot = Mathf.Clamp(slot, 1, SlotCount);
            if (slot == BundledSaveSlot || slot == StarterSaveSlot)
            {
                EnsureBundledSaveSeeded();
            }
            if (!File.Exists(SavePathForSlot(slot)))
            {
                return false;
            }
            SaveData data;
            bool valid = TryLoadFromPath(SavePathForSlot(slot), out data)
                && data != null;
            if (valid && slot == 1
                && PlayerPrefs.GetInt(HasSaveKey, 0) != 1)
            {
                PlayerPrefs.SetInt(HasSaveKey, 1);
                PlayerPrefs.Save();
            }
            return valid;
        }

        private static bool TryLoad(out SaveData data)
        {
            return TryLoadFromPath(SavePath, out data);
        }

        /// <summary>
        /// Validates raw save JSON without touching any file: it
        /// must parse as a SaveData, carry the current version, and
        /// hold a non-null owned-vehicles list (the same contract a
        /// load enforces — see DEVIATIONS.md). The JSON must also
        /// actually contain the version and ownedVehicles fields:
        /// JsonUtility silently fills missing fields from the class
        /// initializers, so a parse alone cannot prove they were
        /// present. Used by loads and by import validation alike.
        /// </summary>
        public static bool TryValidateSaveJson(string json, out SaveData data)
        {
            data = null;
            try
            {
                if (string.IsNullOrEmpty(json))
                {
                    return false;
                }
                if (json.IndexOf("\"version\"") < 0 || json.IndexOf("\"ownedVehicles\"") < 0)
                {
                    return false;
                }
                data = JsonUtility.FromJson<SaveData>(json);
                if (data == null)
                {
                    return false;
                }
                if (data.version != CurrentSaveVersion)
                {
                    Debug.LogWarning("[SaveSystem] Unsupported save version: " + data.version + "; ignoring save.");
                    data = null;
                    return false;
                }
                if (data.ownedVehicles == null)
                {
                    Debug.LogWarning("[SaveSystem] Save has no owned-vehicles list; treating as corrupt.");
                    data = null;
                    return false;
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveSystem] Save validation failed: " + e.Message);
                data = null;
                return false;
            }
        }

        /// <summary>
        /// Names of the .json files in the export folder (file names
        /// only, sorted), for the import file list. Empty when the
        /// folder does not exist or holds no saves. Never throws.
        /// </summary>
        public static string[] ListExportFiles()
        {
            try
            {
                if (!Directory.Exists(ExportFolderPath))
                {
                    return new string[0];
                }
                string[] paths = Directory.GetFiles(ExportFolderPath, "*.json");
                string[] names = new string[paths.Length];
                for (int i = 0; i < paths.Length; i++)
                {
                    names[i] = Path.GetFileName(paths[i]);
                }
                Array.Sort(names, StringComparer.OrdinalIgnoreCase);
                return names;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveSystem] Could not list export folder: " + e.Message);
                return new string[0];
            }
        }

        /// <summary>
        /// Copies a slot's save file into the export folder. The
        /// file keeps the slot's own name (groundfire_save.json for
        /// slot 1, groundfire_save_slotNN.json otherwise); when that
        /// name is already taken, _2, _3, _4 … is appended before
        /// ".json" and the first free name wins. Only an occupied
        /// (valid) slot exports — an empty or corrupt slot returns
        /// false and writes nothing. On success exportedFileName
        /// holds the name that was actually written.
        /// </summary>
        public static bool ExportSlotToFolder(int slot, out string exportedFileName)
        {
            exportedFileName = null;
            try
            {
                slot = Mathf.Clamp(slot, 1, SlotCount);
                if (PeekSlot(slot) == null)
                {
                    return false;
                }
                Directory.CreateDirectory(ExportFolderPath);
                string baseName = FileNameForSlot(slot);
                string nameNoExt = Path.GetFileNameWithoutExtension(baseName);
                string candidate = baseName;
                int n = 2;
                while (File.Exists(ExportFolderPath + "/" + candidate))
                {
                    candidate = nameNoExt + "_" + n + ".json";
                    n++;
                }
                File.Copy(SavePathForSlot(slot), ExportFolderPath + "/" + candidate);
                exportedFileName = candidate;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Export failed: " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// Writes already-read JSON into a slot, after validating it
        /// with TryValidateSaveJson. Returns false and writes nothing
        /// when the JSON is not a valid Groundfire save, so a bad
        /// file can never overwrite a slot. On success the slot-1
        /// "has save" flag is set exactly as SaveToSlot does, so the
        /// imported save is offered by CONTINUE. The caller sets the
        /// active slot (same semantics as SaveGameToSlot).
        /// </summary>
        public static bool ImportSaveToSlot(string json, int slot)
        {
            try
            {
                slot = Mathf.Clamp(slot, 1, SlotCount);
                SaveData data;
                if (!TryValidateSaveJson(json, out data))
                {
                    return false;
                }
                File.WriteAllText(SavePathForSlot(slot), json);
                if (slot == 1)
                {
                    PlayerPrefs.SetInt(HasSaveKey, 1);
                    PlayerPrefs.Save();
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Import failed: " + e.Message);
                return false;
            }
        }

        private static bool TryLoadFromPath(string path, out SaveData data)
        {
            data = null;
            try
            {
                if (!File.Exists(path))
                {
                    return false;
                }
                string json = File.ReadAllText(path);
                return TryValidateSaveJson(json, out data);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveSystem] Load failed (corrupt or unreadable save): " + e.Message);
                data = null;
                return false;
            }
        }
    }
}
