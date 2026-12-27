using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Equip Presets (build #444, Jesse: "Add a section for
    /// Equip Presets where the user can save and load there
    /// favorite ship configurations with weapons, equipment,
    /// and cargo").
    ///
    /// A preset captures the CURRENT vehicle's fitted weapons
    /// and equipment in ALL THREE Space / Ground / Underwater
    /// sets (stock-missile state included) plus the cargo
    /// manifest in the hold. Loading applies it to the current
    /// vehicle — any vehicle, not just the one it was saved
    /// from:
    ///   * weapons / equipment fit only when OWNED (spare
    ///     copies are first pulled from this station's
    ///     storage), this vehicle's slot caps apply, and
    ///     anything skipped is counted in the report — a
    ///     preset never creates an item;
    ///   * cargo swaps through this station's storage: excess
    ///     over the preset manifest is stored here, deficits
    ///     are taken from storage here, and whatever storage
    ///     cannot supply is reported missing — cargo is never
    ///     created or deleted, it only moves between the hold
    ///     and this station's storage.
    /// Presets persist in SaveData.equipPresets (additive);
    /// GameManager moves the store in/out and patches the slot
    /// file on save / load / delete (PersistEquipPresets).
    /// Max 20 presets (Jewel's call).
    /// </summary>
    /// <summary>On-disk preset file shape (import/export):
    /// a format tag, a version, and every preset.</summary>
    [Serializable]
    public class EquipPresetFile
    {
        public string format;
        public int version;
        public List<EquipPresetSave> presets =
            new List<EquipPresetSave>();
    }

    public static class EquipPresetStore
    {
        public const int MaxPresets = 20;
        public const int MaxNameLength = 40;

        private static readonly List<EquipPresetSave> presets =
            new List<EquipPresetSave>();

        public static List<EquipPresetSave> Presets
        {
            get { return presets; }
        }

        public static EquipPresetSave Find(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }
            for (int i = 0; i < presets.Count; i++)
            {
                if (presets[i] != null
                    && string.Equals(presets[i].name, name,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return presets[i];
                }
            }
            return null;
        }

        public static void ResetForNewGame()
        {
            presets.Clear();
        }

        public static void LoadFromSave(SaveData data)
        {
            presets.Clear();
            if (data == null || data.equipPresets == null)
            {
                return;
            }
            for (int i = 0; i < data.equipPresets.Count
                && presets.Count < MaxPresets; i++)
            {
                EquipPresetSave preset = data.equipPresets[i];
                if (preset == null
                    || string.IsNullOrEmpty(preset.name))
                {
                    continue;
                }
                presets.Add(ClonePreset(preset));
            }
        }

        public static void WriteToSave(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            data.equipPresets = new List<EquipPresetSave>();
            for (int i = 0; i < presets.Count; i++)
            {
                data.equipPresets.Add(ClonePreset(presets[i]));
            }
        }

        /// <summary>Save the current vehicle's configuration
        /// under a name. An existing preset of the same name
        /// (any case) is replaced in place; a new name past
        /// MaxPresets is refused with an error.</summary>
        public static bool SaveCurrent(string name,
            string vehicleName, out bool replaced,
            out string error)
        {
            replaced = false;
            error = null;
            name = (name ?? "").Trim();
            if (name.Length == 0)
            {
                error = "Give the preset a name first.";
                return false;
            }
            if (name.Length > MaxNameLength)
            {
                name = name.Substring(0, MaxNameLength).Trim();
            }
            EquipPresetSave existing = Find(name);
            if (existing == null && presets.Count >= MaxPresets)
            {
                error = "Equip Presets is full (" + MaxPresets
                    + ") — delete one first.";
                return false;
            }
            string key =
                WeaponLoadoutStore.KeyForCurrentVehicle();
            EquipPresetSave preset = new EquipPresetSave();
            preset.name = name;
            preset.vehicleKey = key;
            preset.vehicleName = vehicleName ?? "";
            preset.weapons =
                WeaponLoadoutStore.CapturePresetLoadout(key);
            preset.equipment =
                EquipmentLoadoutStore.CapturePresetLoadout(key);
            preset.cargo = new List<CargoEntry>();
            EconomyManager economy = EconomyManager.Instance;
            if (economy != null)
            {
                preset.cargo = economy.GetCargoForSave();
                preset.cargo.Sort(delegate (CargoEntry a,
                    CargoEntry b)
                {
                    return ((int)a.commodity).CompareTo(
                        (int)b.commodity);
                });
            }
            if (existing != null)
            {
                presets[presets.IndexOf(existing)] = preset;
                replaced = true;
            }
            else
            {
                presets.Add(preset);
            }
            return true;
        }

        public static bool Delete(string name)
        {
            EquipPresetSave preset = Find(name);
            if (preset == null)
            {
                return false;
            }
            presets.Remove(preset);
            return true;
        }

        /// <summary>Load a preset onto the current vehicle.
        /// Always succeeds as far as it can; the report names
        /// what fitted, what was skipped (unowned / over this
        /// vehicle's caps) and what cargo storage could not
        /// supply. Caller persists + reapplies equipment.</summary>
        public static void Apply(EquipPresetSave preset,
            out string report)
        {
            string key =
                WeaponLoadoutStore.KeyForCurrentVehicle();
            PullStoredGear(preset);
            int weaponSlots;
            int weaponSkipped;
            WeaponLoadoutStore.ApplyPresetLoadout(key,
                preset != null ? preset.weapons : null,
                out weaponSlots, out weaponSkipped);
            int equipmentFitted;
            int equipmentSkipped;
            EquipmentLoadoutStore.ApplyPresetLoadout(key,
                preset != null ? preset.equipment : null,
                out equipmentFitted, out equipmentSkipped);
            int cargoStored;
            int cargoTaken;
            int cargoMissing;
            int cargoDesired;
            SwapCargo(preset, out cargoStored, out cargoTaken,
                out cargoMissing, out cargoDesired);
            report = "Loaded preset '"
                + (preset != null ? preset.name : "?") + "': "
                + weaponSlots + " weapon slots, "
                + equipmentFitted + " equipment, cargo "
                + (cargoDesired - cargoMissing) + "/"
                + cargoDesired + " t";
            if (cargoStored > 0)
            {
                report += " (" + cargoStored
                    + " t excess stored here)";
            }
            if (cargoTaken > 0)
            {
                report += " (" + cargoTaken
                    + " t taken from storage)";
            }
            int skipped = weaponSkipped + equipmentSkipped;
            if (skipped > 0)
            {
                report += ". Skipped " + skipped
                    + " item copies (not owned, or over this "
                    + "vehicle's slots)";
            }
            if (cargoMissing > 0)
            {
                report += ". " + cargoMissing
                    + " t of preset cargo is not in this "
                    + "station's storage";
            }
            report += ".";
        }

        /// <summary>Pull spare copies of the preset's gear out
        /// of this station's storage so they can fit: weapons
        /// up to the largest quantity any set wants, equipment
        /// one copy (one owned copy fits every set).</summary>
        private static void PullStoredGear(
            EquipPresetSave preset)
        {
            if (preset == null)
            {
                return;
            }
            Dictionary<string, int> weaponWant =
                new Dictionary<string, int>();
            if (preset.weapons != null)
            {
                List<List<string>> expanded =
                    new List<List<string>>
                    {
                        preset.weapons.primariesSpace,
                        preset.weapons.primariesGround,
                        preset.weapons.primariesSky,
                        preset.weapons.primariesUnderwater,
                        preset.weapons.secondariesSpace,
                        preset.weapons.secondariesGround,
                        preset.weapons.secondariesSky,
                        preset.weapons.secondariesUnderwater
                    };
                for (int l = 0; l < expanded.Count; l++)
                {
                    CountWant(weaponWant, expanded[l], false);
                }
                CountWant(weaponWant, preset.weapons.turretsSpace,
                    true);
                CountWant(weaponWant,
                    preset.weapons.turretsGround, true);
                CountWant(weaponWant,
                    preset.weapons.turretsSky, true);
                CountWant(weaponWant,
                    preset.weapons.turretsUnderwater, true);
            }
            foreach (KeyValuePair<string, int> pair in weaponWant)
            {
                int owned =
                    WeaponLoadoutStore.OwnedCount(pair.Key);
                if (owned < pair.Value)
                {
                    KaamoClubStorage.TakeWeaponQuantity(pair.Key,
                        pair.Value - owned);
                }
            }
            if (preset.equipment != null)
            {
                HashSet<string> equipmentIds =
                    new HashSet<string>();
                AddIds(equipmentIds, preset.equipment.fittedSpace);
                AddIds(equipmentIds,
                    preset.equipment.fittedGround);
                AddIds(equipmentIds,
                    preset.equipment.fittedSky);
                AddIds(equipmentIds,
                    preset.equipment.fittedUnderwater);
                foreach (string id in equipmentIds)
                {
                    if (EquipmentLoadoutStore.OwnedCount(id) < 1)
                    {
                        KaamoClubStorage.TakeEquipmentQuantity(
                            id, 1);
                    }
                }
            }
        }

        private static void CountWant(
            Dictionary<string, int> want, List<string> ids,
            bool turret)
        {
            if (ids == null)
            {
                return;
            }
            Dictionary<string, int> here =
                new Dictionary<string, int>();
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i];
                if (string.IsNullOrEmpty(id))
                {
                    continue;
                }
                int n;
                here.TryGetValue(id, out n);
                here[id] = n + 1;
            }
            foreach (KeyValuePair<string, int> pair in here)
            {
                // One owned turret copy fits both slots.
                int need = turret ? 1 : pair.Value;
                int current;
                want.TryGetValue(pair.Key, out current);
                if (need > current)
                {
                    want[pair.Key] = need;
                }
            }
        }

        private static void AddIds(HashSet<string> into,
            List<string> ids)
        {
            if (ids == null)
            {
                return;
            }
            for (int i = 0; i < ids.Count; i++)
            {
                if (!string.IsNullOrEmpty(ids[i]))
                {
                    into.Add(ids[i]);
                }
            }
        }

        /// <summary>Cargo half of a preset load: excess over
        /// the manifest moves into this station's storage,
        /// deficits are taken back out of it. Nothing is
        /// created or deleted; missing = tons storage could
        /// not supply (or that do not fit this hold).</summary>
        private static void SwapCargo(EquipPresetSave preset,
            out int stored, out int taken, out int missing,
            out int desiredTons)
        {
            stored = 0;
            taken = 0;
            missing = 0;
            desiredTons = 0;
            Dictionary<CommodityId, int> desired =
                new Dictionary<CommodityId, int>();
            if (preset != null && preset.cargo != null)
            {
                for (int i = 0; i < preset.cargo.Count; i++)
                {
                    CargoEntry entry = preset.cargo[i];
                    if (entry == null || entry.qty <= 0
                        || (int)entry.commodity < 0
                        || (int)entry.commodity
                            >= CommodityData.CommodityCount)
                    {
                        continue;
                    }
                    int n;
                    desired.TryGetValue(entry.commodity, out n);
                    desired[entry.commodity] = n + entry.qty;
                    desiredTons += entry.qty * EconomyManager.CargoTonsPerItem; // v581: 1 t per unit
                }
            }
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null)
            {
                missing = desiredTons;
                return;
            }
            for (int c = 0; c < CommodityData.CommodityCount; c++)
            {
                CommodityId commodity = (CommodityId)c;
                int want;
                desired.TryGetValue(commodity, out want);
                int excess = economy.GetCargo(commodity) - want;
                if (excess > 0)
                {
                    stored += KaamoClubStorage
                        .StoreCommodityQuantity(commodity, excess);
                }
            }
            foreach (KeyValuePair<CommodityId, int> pair
                in desired)
            {
                int deficit = pair.Value
                    - economy.GetCargo(pair.Key);
                if (deficit > 0)
                {
                    taken += KaamoClubStorage
                        .TakeCommodityQuantity(pair.Key, deficit);
                }
            }
            foreach (KeyValuePair<CommodityId, int> pair
                in desired)
            {
                int shortBy = pair.Value
                    - economy.GetCargo(pair.Key);
                if (shortBy > 0)
                {
                    missing += shortBy;
                }
            }
        }


        // ---- import / export (Jesse, 2026-12-26) ----
        // All presets travel as one JSON file. INTERNAL is the
        // game's own PresetExports folder (like SaveExports);
        // EXTERNAL is the player's chosen folder, handled by
        // ExternalFolderIO under its Presets subfolder. Import
        // only adds/replaces preset definitions — loading one
        // still fits owned items only, so an imported preset
        // never creates weapons, equipment or cargo.

        public const string ExportFileName = "equip_presets.json";
        public const string InternalFolderName = "PresetExports";
        private const int MaxPresetFileChars = 5000000;
        private const int MaxListEntries = 512;

        public static string InternalFolderPath
        {
            get
            {
                return Application.persistentDataPath + "/"
                    + InternalFolderName;
            }
        }

        public static string ExportJson()
        {
            EquipPresetFile file = new EquipPresetFile();
            file.format = "equip-presets";
            file.version = 1;
            file.presets = new List<EquipPresetSave>();
            for (int i = 0; i < presets.Count; i++)
            {
                file.presets.Add(ClonePreset(presets[i]));
            }
            return JsonUtility.ToJson(file, true);
        }

        /// <summary>Parses an exported preset file (the wrapper
        /// shape ExportJson writes, or one bare preset object).
        /// Every preset is sanitised: names trimmed/capped,
        /// duplicate names dropped, list sizes capped, invalid
        /// cargo entries removed and quantities clamped.</summary>
        public static bool TryParsePresets(string json,
            out List<EquipPresetSave> parsed, out string error)
        {
            parsed = new List<EquipPresetSave>();
            error = null;
            if (string.IsNullOrEmpty(json)
                || json.Length > MaxPresetFileChars)
            {
                error = "empty or oversized file";
                return false;
            }
            List<EquipPresetSave> raw = null;
            try
            {
                if (json.IndexOf("\"presets\"",
                        StringComparison.Ordinal) >= 0)
                {
                    EquipPresetFile file =
                        JsonUtility.FromJson<EquipPresetFile>(json);
                    if (file != null && (string.IsNullOrEmpty(
                            file.format)
                        || file.format == "equip-presets"))
                    {
                        raw = file.presets;
                    }
                }
                else
                {
                    EquipPresetSave single = JsonUtility
                        .FromJson<EquipPresetSave>(json);
                    if (single != null)
                    {
                        raw = new List<EquipPresetSave> { single };
                    }
                }
            }
            catch (Exception)
            {
                raw = null;
            }
            if (raw == null || raw.Count == 0)
            {
                error = "no presets in file";
                return false;
            }
            HashSet<string> seen = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < raw.Count; i++)
            {
                EquipPresetSave preset = SanitizePreset(raw[i]);
                if (preset != null && seen.Add(preset.name))
                {
                    parsed.Add(preset);
                }
            }
            if (parsed.Count == 0)
            {
                error = "no valid presets in file";
                return false;
            }
            return true;
        }

        private static EquipPresetSave SanitizePreset(
            EquipPresetSave raw)
        {
            if (raw == null || string.IsNullOrEmpty(raw.name)
                || raw.name.Trim().Length == 0)
            {
                return null;
            }
            EquipPresetSave preset = ClonePreset(raw);
            preset.name = preset.name.Trim();
            if (preset.name.Length > MaxNameLength)
            {
                preset.name = preset.name
                    .Substring(0, MaxNameLength).Trim();
            }
            if (preset.name.Length == 0)
            {
                return null;
            }
            preset.vehicleKey = CapText(preset.vehicleKey, 120);
            preset.vehicleName = CapText(preset.vehicleName, 80);
            WeaponLoadoutSave w = preset.weapons;
            w.primaries = CapList(w.primaries);
            w.secondaries = CapList(w.secondaries);
            w.turrets = CapList(w.turrets);
            w.primariesSpace = CapList(w.primariesSpace);
            w.primariesGround = CapList(w.primariesGround);
            w.primariesSky = CapList(w.primariesSky);
            w.primariesUnderwater = CapList(w.primariesUnderwater);
            w.secondariesSpace = CapList(w.secondariesSpace);
            w.secondariesGround = CapList(w.secondariesGround);
            w.secondariesSky = CapList(w.secondariesSky);
            w.secondariesUnderwater =
                CapList(w.secondariesUnderwater);
            w.turretsSpace = CapList(w.turretsSpace);
            w.turretsGround = CapList(w.turretsGround);
            w.turretsSky = CapList(w.turretsSky);
            w.turretsUnderwater = CapList(w.turretsUnderwater);
            EquipmentLoadoutSave e = preset.equipment;
            e.fitted = CapList(e.fitted);
            e.fittedSpace = CapList(e.fittedSpace);
            e.fittedGround = CapList(e.fittedGround);
            e.fittedSky = CapList(e.fittedSky);
            e.fittedUnderwater = CapList(e.fittedUnderwater);
            List<CargoEntry> cargo = new List<CargoEntry>();
            Dictionary<CommodityId, int> merged =
                new Dictionary<CommodityId, int>();
            for (int i = 0; i < preset.cargo.Count; i++)
            {
                CargoEntry entry = preset.cargo[i];
                if (entry == null || entry.qty <= 0
                    || (int)entry.commodity < 0
                    || (int)entry.commodity
                        >= CommodityData.CommodityCount)
                {
                    continue;
                }
                int qty = Math.Min(entry.qty, 100000);
                int have;
                merged.TryGetValue(entry.commodity, out have);
                merged[entry.commodity] =
                    Math.Min(have + qty, 100000);
            }
            foreach (KeyValuePair<CommodityId, int> pair in merged)
            {
                cargo.Add(new CargoEntry
                {
                    commodity = pair.Key,
                    qty = pair.Value
                });
            }
            preset.cargo = cargo;
            return preset;
        }

        private static string CapText(string text, int max)
        {
            text = (text ?? "").Trim();
            return text.Length > max
                ? text.Substring(0, max).Trim() : text;
        }

        private static List<string> CapList(List<string> ids)
        {
            if (ids == null)
            {
                return new List<string>();
            }
            if (ids.Count > MaxListEntries)
            {
                ids.RemoveRange(MaxListEntries,
                    ids.Count - MaxListEntries);
            }
            for (int i = 0; i < ids.Count; i++)
            {
                ids[i] = CapText(ids[i], 120);
            }
            return ids;
        }

        /// <summary>Merges parsed presets into the store. With
        /// overwrite false, a same-name preset or a full store
        /// imports NOTHING and needsConfirm is set, so the
        /// caller can ask and retry with overwrite true (same
        /// names replaced, new names added until MaxPresets,
        /// the rest skipped and counted).</summary>
        public static bool ImportPresets(
            List<EquipPresetSave> incoming, bool overwrite,
            out bool needsConfirm, out string report)
        {
            needsConfirm = false;
            report = null;
            if (incoming == null || incoming.Count == 0)
            {
                report = "No presets to import.";
                return false;
            }
            int conflicts = 0;
            int newNames = 0;
            for (int i = 0; i < incoming.Count; i++)
            {
                if (Find(incoming[i].name) != null)
                {
                    conflicts++;
                }
                else
                {
                    newNames++;
                }
            }
            int freeSlots = MaxPresets - presets.Count;
            int overflow = Math.Max(0, newNames - freeSlots);
            if (!overwrite && (conflicts > 0 || overflow > 0))
            {
                needsConfirm = true;
                report = incoming.Count + " preset(s) in file: "
                    + conflicts + " would replace a preset of "
                    + "the same name"
                    + (overflow > 0
                        ? ", " + overflow + " would not fit ("
                            + MaxPresets + " max) and would be "
                            + "skipped"
                        : "")
                    + ". Tap CONFIRM IMPORT to go ahead.";
                return false;
            }
            int added = 0;
            int replaced = 0;
            int skipped = 0;
            for (int i = 0; i < incoming.Count; i++)
            {
                EquipPresetSave existing = Find(incoming[i].name);
                if (existing != null)
                {
                    presets[presets.IndexOf(existing)] =
                        ClonePreset(incoming[i]);
                    replaced++;
                }
                else if (presets.Count < MaxPresets)
                {
                    presets.Add(ClonePreset(incoming[i]));
                    added++;
                }
                else
                {
                    skipped++;
                }
            }
            report = "Imported presets: " + added + " added, "
                + replaced + " replaced"
                + (skipped > 0
                    ? ", " + skipped + " skipped (store full)"
                    : "")
                + " — " + presets.Count + "/" + MaxPresets
                + " saved.";
            return added + replaced > 0;
        }

        /// <summary>Exports every preset to the internal
        /// PresetExports folder, picking a free _2/_3 name
        /// instead of overwriting (same rule as save export).</summary>
        public static bool ExportInternal(out string message)
        {
            message = null;
            if (presets.Count == 0)
            {
                message = "No presets saved yet — nothing "
                    + "to export.";
                return false;
            }
            try
            {
                Directory.CreateDirectory(InternalFolderPath);
                string stem = ExportFileName.Substring(0,
                    ExportFileName.Length - 5);
                for (int suffix = 1; suffix <= 99; suffix++)
                {
                    string candidate = suffix == 1
                        ? ExportFileName
                        : stem + "_" + suffix + ".json";
                    string path = InternalFolderPath + "/"
                        + candidate;
                    if (File.Exists(path))
                    {
                        continue;
                    }
                    File.WriteAllText(path, ExportJson(),
                        Encoding.UTF8);
                    message = "Exported " + presets.Count
                        + " preset(s) to " + candidate + " in the "
                        + "internal " + InternalFolderName
                        + " folder.";
                    return true;
                }
                message = "PresetExports already holds 99 "
                    + "preset files — clear some out first.";
                return false;
            }
            catch (Exception e)
            {
                message = "Preset export failed: " + e.Message;
                return false;
            }
        }

        /// <summary>Valid preset files in the internal folder
        /// (name + preset count), for the import list. Files
        /// that are not preset files are not shown.</summary>
        public static List<KeyValuePair<string, int>>
            ListInternalImportFiles()
        {
            List<KeyValuePair<string, int>> result =
                new List<KeyValuePair<string, int>>();
            try
            {
                if (!Directory.Exists(InternalFolderPath))
                {
                    return result;
                }
                string[] paths = Directory.GetFiles(
                    InternalFolderPath, "*.json");
                Array.Sort(paths, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < paths.Length; i++)
                {
                    List<EquipPresetSave> parsed;
                    string error;
                    if (ReadInternalFile(
                            Path.GetFileName(paths[i]),
                            out parsed, out error))
                    {
                        result.Add(new KeyValuePair<string, int>(
                            Path.GetFileName(paths[i]),
                            parsed.Count));
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[EquipPresets] Internal list "
                    + "failed: " + e.Message);
            }
            return result;
        }

        public static bool ReadInternalFile(string name,
            out List<EquipPresetSave> parsed, out string error)
        {
            parsed = null;
            error = null;
            try
            {
                string safeName = Path.GetFileName(name ?? "");
                string path = InternalFolderPath + "/" + safeName;
                if (safeName.Length == 0 || !File.Exists(path))
                {
                    error = safeName + " was not found in the "
                        + "internal " + InternalFolderName
                        + " folder";
                    return false;
                }
                return TryParsePresets(
                    File.ReadAllText(path, Encoding.UTF8),
                    out parsed, out error);
            }
            catch (Exception e)
            {
                error = "could not read " + name + " ("
                    + e.Message + ")";
                return false;
            }
        }

        // ---- summary counts for the hangar rows ----

        public static int WeaponSlotCount(EquipPresetSave preset)
        {
            if (preset == null || preset.weapons == null)
            {
                return 0;
            }
            WeaponLoadoutSave w = preset.weapons;
            return DistinctCount(w.primariesSpace)
                + DistinctCount(w.primariesGround)
                + DistinctCount(w.primariesSky)
                + DistinctCount(w.primariesUnderwater)
                + DistinctCount(w.secondariesSpace)
                + DistinctCount(w.secondariesGround)
                + DistinctCount(w.secondariesSky)
                + DistinctCount(w.secondariesUnderwater)
                + NonEmptyCount(w.turretsSpace)
                + NonEmptyCount(w.turretsGround)
                + NonEmptyCount(w.turretsSky)
                + NonEmptyCount(w.turretsUnderwater);
        }

        public static int EquipmentCount(EquipPresetSave preset)
        {
            if (preset == null || preset.equipment == null)
            {
                return 0;
            }
            EquipmentLoadoutSave e = preset.equipment;
            return CountOf(e.fittedSpace)
                + CountOf(e.fittedGround)
                + CountOf(e.fittedSky)
                + CountOf(e.fittedUnderwater);
        }

        public static int CargoTons(EquipPresetSave preset)
        {
            int tons = 0;
            if (preset != null && preset.cargo != null)
            {
                for (int i = 0; i < preset.cargo.Count; i++)
                {
                    if (preset.cargo[i] != null
                        && preset.cargo[i].qty > 0)
                    {
                        tons += preset.cargo[i].qty * EconomyManager.CargoTonsPerItem; // v581
                    }
                }
            }
            return tons;
        }

        public static int CargoTypes(EquipPresetSave preset)
        {
            int types = 0;
            if (preset != null && preset.cargo != null)
            {
                for (int i = 0; i < preset.cargo.Count; i++)
                {
                    if (preset.cargo[i] != null
                        && preset.cargo[i].qty > 0)
                    {
                        types++;
                    }
                }
            }
            return types;
        }

        private static int CountOf(List<string> ids)
        {
            return ids != null ? ids.Count : 0;
        }

        private static int NonEmptyCount(List<string> ids)
        {
            int n = 0;
            if (ids != null)
            {
                for (int i = 0; i < ids.Count; i++)
                {
                    if (!string.IsNullOrEmpty(ids[i]))
                    {
                        n++;
                    }
                }
            }
            return n;
        }

        private static int DistinctCount(List<string> ids)
        {
            HashSet<string> seen = new HashSet<string>();
            AddIds(seen, ids);
            return seen.Count;
        }

        private static EquipPresetSave ClonePreset(
            EquipPresetSave preset)
        {
            EquipPresetSave copy = new EquipPresetSave();
            copy.name = preset.name;
            copy.vehicleKey = preset.vehicleKey;
            copy.vehicleName = preset.vehicleName;
            copy.weapons = CloneWeapons(preset.weapons);
            copy.equipment = CloneEquipment(preset.equipment);
            copy.cargo = new List<CargoEntry>();
            if (preset.cargo != null)
            {
                for (int i = 0; i < preset.cargo.Count; i++)
                {
                    CargoEntry entry = preset.cargo[i];
                    if (entry != null)
                    {
                        copy.cargo.Add(new CargoEntry
                        {
                            commodity = entry.commodity,
                            qty = entry.qty
                        });
                    }
                }
            }
            return copy;
        }

        private static List<string> CloneList(List<string> ids)
        {
            return ids != null
                ? new List<string>(ids) : new List<string>();
        }

        private static WeaponLoadoutSave CloneWeapons(
            WeaponLoadoutSave w)
        {
            WeaponLoadoutSave copy = new WeaponLoadoutSave();
            if (w == null)
            {
                return copy;
            }
            copy.vehicleKey = w.vehicleKey;
            copy.primary = w.primary;
            copy.secondary = w.secondary;
            copy.primaries = CloneList(w.primaries);
            copy.secondaries = CloneList(w.secondaries);
            copy.turrets = CloneList(w.turrets);
            copy.defaultSecondary = w.defaultSecondary;
            copy.hasEnvSets = w.hasEnvSets;
            copy.primariesSpace = CloneList(w.primariesSpace);
            copy.primariesGround = CloneList(w.primariesGround);
            copy.primariesUnderwater =
                CloneList(w.primariesUnderwater);
            copy.primariesSky = CloneList(w.primariesSky);
            copy.secondariesSpace = CloneList(w.secondariesSpace);
            copy.secondariesGround =
                CloneList(w.secondariesGround);
            copy.secondariesUnderwater =
                CloneList(w.secondariesUnderwater);
            copy.secondariesSky =
                CloneList(w.secondariesSky);
            copy.turretsSpace = CloneList(w.turretsSpace);
            copy.turretsGround = CloneList(w.turretsGround);
            copy.turretsUnderwater =
                CloneList(w.turretsUnderwater);
            copy.turretsSky = CloneList(w.turretsSky);
            copy.defaultSecondarySpace = w.defaultSecondarySpace;
            copy.defaultSecondaryGround =
                w.defaultSecondaryGround;
            copy.defaultSecondaryUnderwater =
                w.defaultSecondaryUnderwater;
            copy.defaultSecondarySky = w.defaultSecondarySky;
            copy.stockMissilesUnequipped =
                w.stockMissilesUnequipped;
            copy.stockMissilesUnequippedSpace =
                w.stockMissilesUnequippedSpace;
            copy.stockMissilesUnequippedGround =
                w.stockMissilesUnequippedGround;
            copy.stockMissilesUnequippedUnderwater =
                w.stockMissilesUnequippedUnderwater;
            copy.stockMissilesUnequippedSky =
                w.stockMissilesUnequippedSky;
            return copy;
        }

        private static EquipmentLoadoutSave CloneEquipment(
            EquipmentLoadoutSave e)
        {
            EquipmentLoadoutSave copy = new EquipmentLoadoutSave();
            if (e == null)
            {
                return copy;
            }
            copy.vehicleKey = e.vehicleKey;
            copy.fitted = CloneList(e.fitted);
            copy.hasEnvSets = e.hasEnvSets;
            copy.fittedSpace = CloneList(e.fittedSpace);
            copy.fittedGround = CloneList(e.fittedGround);
            copy.fittedUnderwater = CloneList(e.fittedUnderwater);
            copy.fittedSky = CloneList(e.fittedSky);
            return copy;
        }
    }
}
