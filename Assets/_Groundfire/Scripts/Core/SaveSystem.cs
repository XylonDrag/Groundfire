using System;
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

        private const string HasSaveKey = "hasSave";
        private const string ActiveSlotKey = "activeSaveSlot";
        private const string AutosaveSourceSlotKey = "autosaveSourceSlot";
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

        public static string FileNameForSlot(int slot)
        {
            slot = Mathf.Clamp(slot, 1, SlotCount);
            if (slot == 1)
            {
                return "groundfire_save.json";
            }
            return "groundfire_save_slot" + slot.ToString("D2") + ".json";
        }

        public static string SavePathForSlot(int slot)
        {
            return Application.persistentDataPath + "/" + FileNameForSlot(slot);
        }

        public static string SavePath
        {
            get { return SavePathForSlot(ActiveSlot); }
        }

        public static void Save(SaveData data)
        {
            SaveToSlot(data, ActiveSlot);
        }

        public static void SaveToSlot(SaveData data, int slot)
        {
            if (data == null)
            {
                Debug.LogWarning("[SaveSystem] Save called with null data; nothing written.");
                return;
            }
            try
            {
                data.version = CurrentSaveVersion;
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(SavePathForSlot(slot), json);
                if (slot == 1)
                {
                    PlayerPrefs.SetInt(HasSaveKey, 1);
                    PlayerPrefs.Save();
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Save failed: " + e.Message);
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

        // ---------- load ----------

        public static SaveData Load()
        {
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
            if (HasAutosave())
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
        /// True only when the active slot holds a valid save. Slot 1
        /// keeps the original PlayerPrefs-flag requirement; slots 2–15
        /// (which never had a flag) check file + parse only.
        /// </summary>
        public static bool HasSave()
        {
            return HasSaveInSlot(ActiveSlot);
        }

        public static bool HasSaveInSlot(int slot)
        {
            slot = Mathf.Clamp(slot, 1, SlotCount);
            if (slot == 1 && PlayerPrefs.GetInt(HasSaveKey, 0) != 1)
            {
                return false;
            }
            if (!File.Exists(SavePathForSlot(slot)))
            {
                return false;
            }
            SaveData data;
            return TryLoadFromPath(SavePathForSlot(slot), out data) && data != null;
        }

        private static bool TryLoad(out SaveData data)
        {
            return TryLoadFromPath(SavePath, out data);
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
                if (string.IsNullOrEmpty(json))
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
                Debug.LogWarning("[SaveSystem] Load failed (corrupt or unreadable save): " + e.Message);
                data = null;
                return false;
            }
        }
    }
}
