using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Fitted + owned garage equipment, per vehicle (2026-11-30,
    /// Jesse: "Add all equipment and commodities from Galaxy on Fire 2").
    /// Runtime store only — the serializable shape lives in GameData.cs
    /// (EquipmentLoadoutSave); GameManager moves the store in/out of SaveData.
    /// Mirrors WeaponLoadoutStore exactly, so the two shops behave the same.
    ///
    /// Vehicle key: a built-in's VehicleId name ("Batmobile"), or
    /// "mod:&lt;mod id&gt;" for a mod vehicle. A key with no entry means
    /// "nothing fitted".
    ///
    /// Fit rule (GoF2): one item per EquipmentCategory — except Compressor
    /// and Cabin, which stack in GoF2 (the wiki gallery marks them M) and
    /// stack here too. Fitting a second item of the same (non-stacking)
    /// category replaces the first (e.g. a better shield replaces the old
    /// one; Overdrive replaces Overcharge and vice versa — the two weapon
    /// mods cannot stack in GoF2 either).
    ///
    /// Effects are NOT stored here: EquipmentEffects (EquipmentCatalogue.cs)
    /// reads the fitted ids live, so a fit / unequip takes effect without a
    /// reload — VehicleData.WithEquipment, VehicleController (boost),
    /// TargetLockSystem (lock range) and VehicleWeapon (gun mods) all read it.
    /// </summary>
    public static class EquipmentLoadoutStore
    {
        /// <summary>Bumped on every loadout/ownership change.</summary>
        public static int Version { get; private set; }

        /// <summary>Uniform equipment cap (2026-11-30, Jesse: "for
        /// the time being" 20 equipment slots per vehicle). One rule
        /// for every vehicle — no per-vehicle data. The one-per-
        /// category rule still applies (except Compressor / Cabin,
        /// which stack): 22 categories exist, so 20 fitted items is
        /// reachable without changing the category rule — and a
        /// same-category replacement never grows the list, so it is
        /// always allowed even at the cap.</summary>
        public const int MaxEquipmentSlots = 20;

        private static readonly List<string> owned = new List<string>();
        private static readonly Dictionary<string, List<string>> fittedByKey =
            new Dictionary<string, List<string>>();

        public static List<string> OwnedIds
        {
            get { return owned; }
        }

        public static string KeyForCurrentVehicle()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null)
            {
                return VehicleId.Batmobile.ToString();
            }
            if (!string.IsNullOrEmpty(ModManager.SelectedModId))
            {
                return "mod:" + ModManager.SelectedModId;
            }
            return gm.CurrentVehicle.ToString();
        }

        public static string KeyFor(VehicleId id)
        {
            return id.ToString();
        }

        public static string KeyForMod(string modId)
        {
            return "mod:" + modId;
        }

        /// <summary>Fitted equipment ids for a key (a copy — never null).
        /// A key with no entry means "nothing fitted".</summary>
        public static List<string> FittedIds(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                key = VehicleId.Batmobile.ToString();
            }
            List<string> fitted;
            if (!fittedByKey.TryGetValue(key, out fitted) || fitted == null)
            {
                return new List<string>();
            }
            return new List<string>(fitted);
        }

        /// <summary>Fitted defs of one category for a key (usually 0 or 1;
        /// more for the stacking categories).</summary>
        public static List<EquipmentDef> FittedOfCategory(string key, EquipmentCategory category)
        {
            List<EquipmentDef> result = new List<EquipmentDef>();
            List<string> fitted = FittedIds(key);
            for (int i = 0; i < fitted.Count; i++)
            {
                EquipmentDef def = EquipmentCatalogue.Find(fitted[i]);
                if (def != null && def.Category == category)
                {
                    result.Add(def);
                }
            }
            return result;
        }

        public static bool IsFitted(string key, string equipmentId)
        {
            return !string.IsNullOrEmpty(equipmentId) && FittedIds(key).Contains(equipmentId);
        }

        public static bool IsOwned(string equipmentId)
        {
            return !string.IsNullOrEmpty(equipmentId) && owned.Contains(equipmentId);
        }

        public static bool Own(string equipmentId)
        {
            if (string.IsNullOrEmpty(equipmentId) || owned.Contains(equipmentId))
            {
                return false;
            }
            owned.Add(equipmentId);
            Version++;
            return true;
        }

        /// <summary>True when Fit(key, id) would succeed: the item
        /// is already fitted (no-op), or the fit would not grow the
        /// list past the 20-slot cap. A same-category replacement
        /// never grows the list, so it is allowed even at the cap;
        /// a stacking Compressor / Cabin always grows it, so it is
        /// blocked at the cap.</summary>
        public static bool CanFit(string key, string equipmentId)
        {
            EquipmentDef def = EquipmentCatalogue.Find(equipmentId);
            if (def == null)
            {
                return false;
            }
            List<string> fitted = FittedIds(key);
            if (fitted.Contains(equipmentId))
            {
                return true;
            }
            if (fitted.Count < MaxEquipmentSlots)
            {
                return true;
            }
            if (def.Category == EquipmentCategory.Compressor
                || def.Category == EquipmentCategory.Cabin)
            {
                return false;
            }
            for (int i = 0; i < fitted.Count; i++)
            {
                EquipmentDef old = EquipmentCatalogue.Find(fitted[i]);
                if (old != null && old.Category == def.Category)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Equips an owned item on a vehicle. Same-category items
        /// are replaced, except Compressor and Cabin, which stack (GoF2).
        /// Returns false when the 20-slot cap blocks the fit (the caller
        /// reports it); a replacement never grows the list, so it is
        /// always allowed even at the cap.</summary>
        public static bool Fit(string key, string equipmentId)
        {
            EquipmentDef def = EquipmentCatalogue.Find(equipmentId);
            if (def == null)
            {
                return false;
            }
            if (string.IsNullOrEmpty(key))
            {
                key = VehicleId.Batmobile.ToString();
            }
            if (!CanFit(key, equipmentId))
            {
                return false;
            }
            List<string> fitted;
            if (!fittedByKey.TryGetValue(key, out fitted) || fitted == null)
            {
                fitted = new List<string>();
                fittedByKey[key] = fitted;
            }
            if (def.Category != EquipmentCategory.Compressor
                && def.Category != EquipmentCategory.Cabin)
            {
                for (int i = fitted.Count - 1; i >= 0; i--)
                {
                    EquipmentDef old = EquipmentCatalogue.Find(fitted[i]);
                    if (old != null && old.Category == def.Category)
                    {
                        fitted.RemoveAt(i);
                    }
                }
            }
            if (!fitted.Contains(equipmentId))
            {
                fitted.Add(equipmentId);
            }
            Version++;
            return true;
        }

        /// <summary>Unequips one fitted item (by id — the stacking categories
        /// can hold several, so the kind-level remove would be wrong).</summary>
        public static void Unequip(string key, string equipmentId)
        {
            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(equipmentId))
            {
                return;
            }
            List<string> fitted;
            if (!fittedByKey.TryGetValue(key, out fitted) || fitted == null)
            {
                return;
            }
            if (fitted.Remove(equipmentId))
            {
                Version++;
            }
        }

        /// <summary>New Game: nothing owned, nothing fitted.</summary>
        public static void ResetForNewGame()
        {
            owned.Clear();
            fittedByKey.Clear();
            Version++;
        }

        public static void LoadFromSave(SaveData data)
        {
            owned.Clear();
            fittedByKey.Clear();
            if (data == null)
            {
                Version++;
                return;
            }
            if (data.ownedEquipmentIds != null)
            {
                for (int i = 0; i < data.ownedEquipmentIds.Count; i++)
                {
                    string id = data.ownedEquipmentIds[i];
                    if (!string.IsNullOrEmpty(id) && !owned.Contains(id))
                    {
                        owned.Add(id);
                    }
                }
            }
            if (data.equipmentLoadouts != null)
            {
                for (int i = 0; i < data.equipmentLoadouts.Count; i++)
                {
                    EquipmentLoadoutSave saved = data.equipmentLoadouts[i];
                    if (saved == null || string.IsNullOrEmpty(saved.vehicleKey))
                    {
                        continue;
                    }
                    List<string> fitted = new List<string>();
                    if (saved.fitted != null)
                    {
                        for (int j = 0; j < saved.fitted.Count; j++)
                        {
                            string id = saved.fitted[j];
                            // 2026-11-30 (slot caps): a save can never
                            // legitimately hold more than 20 fitted
                            // items; truncate defensively (keep the
                            // first 20, in slot order).
                            if (!string.IsNullOrEmpty(id) && !fitted.Contains(id)
                                && fitted.Count < MaxEquipmentSlots)
                            {
                                fitted.Add(id);
                            }
                        }
                    }
                    fittedByKey[saved.vehicleKey] = fitted;
                }
            }
            Version++;
        }

        public static void WriteToSave(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            data.ownedEquipmentIds = new List<string>(owned);
            data.equipmentLoadouts = new List<EquipmentLoadoutSave>();
            foreach (KeyValuePair<string, List<string>> pair in fittedByKey)
            {
                if (pair.Value == null || pair.Value.Count == 0)
                {
                    continue;
                }
                EquipmentLoadoutSave saved = new EquipmentLoadoutSave();
                saved.vehicleKey = pair.Key;
                saved.fitted = new List<string>(pair.Value);
                data.equipmentLoadouts.Add(saved);
            }
        }
    }
}
