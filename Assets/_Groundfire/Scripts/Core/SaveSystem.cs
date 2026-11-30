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

        private const string HasSaveKey = "hasSave";
        private const string ActiveSlotKey = "activeSaveSlot";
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

        /// <summary>True when any slot 1–15 holds a valid save.</summary>
        public static bool AnySave()
        {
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
