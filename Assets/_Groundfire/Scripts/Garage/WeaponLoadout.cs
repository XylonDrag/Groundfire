using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Fitted + owned garage weapons, per vehicle (2026-11-29,
    /// Jesse: primary / secondary / turrets "can all be bought in
    /// the garages. Just like the ships"). Runtime store only — the
    /// serializable shape lives in GameData.cs (WeaponLoadoutSave);
    /// GameManager moves the store in/out of SaveData.
    ///
    /// Vehicle key: a built-in's VehicleId name ("Batmobile"), or
    /// "mod:&lt;mod id&gt;" for a mod vehicle. A key with no entry
    /// means "stock everywhere" — except the Batmobile, whose
    /// default loadout carries one turret EQUIPPED (Jesse: "add a
    /// turret to the starting car"): slot 1 = Hammerhead D1
    /// (gof2_047, the cheapest GoF2 turret), slot 2 empty, and the
    /// Hammerhead owned from the start. Every other vehicle starts
    /// with 0 turrets equipped (2 slots, both empty) and no owned
    /// weapons.
    ///
    /// Stock fallbacks (no fitted weapon): the gun is the vehicle's
    /// own VehicleData weapon (Light MG 10 dmg / 8/s on the
    /// Batmobile); missiles are the stock lock-on missiles at 4x
    /// gun damage (VehicleMissileSystem); turrets: none.
    /// </summary>
    public static class WeaponLoadoutStore
    {
        /// <summary>Free starter turret: Hammerhead D1 (GoF2 #47).</summary>
        public const string DefaultBatmobileTurret = "gof2_047";

        /// <summary>Uniform slot caps (2026-11-30, Jesse: "for the
        /// time being allow all vehicles to equip ten primary
        /// weapons, four secondary weapons, and two turrets"). One
        /// rule for every vehicle — no per-vehicle data. Turrets
        /// were already 2; primaries / secondaries were 1 each and
        /// are now lists. Only slot 0 of each list drives the gun /
        /// missiles — the extra slots are fitted, saved and shown,
        /// without changing how the vehicle fires.</summary>
        public const int MaxPrimarySlots = 10;
        public const int MaxSecondarySlots = 4;
        public const int MaxTurretSlots = 2;

        /// <summary>Bumped on every loadout/ownership change; the
        /// turret system watches it to rebuild its visuals.</summary>
        public static int Version { get; private set; }

        private static readonly List<string> owned = new List<string>();
        private static readonly Dictionary<string, WeaponLoadout> loadouts =
            new Dictionary<string, WeaponLoadout>();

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

        /// <summary>Loadout for a key, creating the default when
        /// none exists (Batmobile: turret 1 fitted, see above).</summary>
        public static WeaponLoadout GetLoadout(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                key = VehicleId.Batmobile.ToString();
            }
            WeaponLoadout loadout;
            if (!loadouts.TryGetValue(key, out loadout))
            {
                loadout = new WeaponLoadout();
                if (key == VehicleId.Batmobile.ToString())
                {
                    loadout.turretSlot1 = DefaultBatmobileTurret;
                    if (!owned.Contains(DefaultBatmobileTurret))
                    {
                        owned.Add(DefaultBatmobileTurret);
                    }
                }
                loadouts[key] = loadout;
            }
            return loadout;
        }

        public static bool IsOwned(string weaponId)
        {
            return !string.IsNullOrEmpty(weaponId) && owned.Contains(weaponId);
        }

        public static bool Own(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId) || owned.Contains(weaponId))
            {
                return false;
            }
            owned.Add(weaponId);
            Version++;
            return true;
        }

        /// <summary>First fitted primary — the one the gun fires
        /// (VehicleWeapon). Slots 2-10 are fitted and saved but do
        /// not change the gun: one gun, one shot, as before.</summary>
        public static WeaponDef FittedPrimary(string key)
        {
            return FittedPrimary(key, 0);
        }

        /// <summary>Fitted primary in one slot (0-based, 0-9).</summary>
        public static WeaponDef FittedPrimary(string key, int slot)
        {
            List<string> primaries = FittedPrimaries(key);
            if (slot < 0 || slot >= primaries.Count)
            {
                return null;
            }
            return WeaponCatalogue.Find(primaries[slot]);
        }

        /// <summary>Fitted primary ids for a key (a copy — never null).</summary>
        public static List<string> FittedPrimaries(string key)
        {
            WeaponLoadout loadout = GetLoadout(key);
            return loadout.primaries != null
                ? new List<string>(loadout.primaries)
                : new List<string>();
        }

        public static int FittedPrimaryCount(string key)
        {
            return FittedPrimaries(key).Count;
        }

        /// <summary>First fitted secondary — the one the missiles
        /// launch (VehicleMissileSystem). Slots 2-4 are fitted and
        /// saved but do not change the launch: one missile type per
        /// launch, as before.</summary>
        public static WeaponDef FittedSecondary(string key)
        {
            return FittedSecondary(key, 0);
        }

        /// <summary>Fitted secondary in one slot (0-based, 0-3).</summary>
        public static WeaponDef FittedSecondary(string key, int slot)
        {
            List<string> secondaries = FittedSecondaries(key);
            if (slot < 0 || slot >= secondaries.Count)
            {
                return null;
            }
            return WeaponCatalogue.Find(secondaries[slot]);
        }

        /// <summary>Fitted secondary ids for a key (a copy — never null).</summary>
        public static List<string> FittedSecondaries(string key)
        {
            WeaponLoadout loadout = GetLoadout(key);
            return loadout.secondaries != null
                ? new List<string>(loadout.secondaries)
                : new List<string>();
        }

        public static int FittedSecondaryCount(string key)
        {
            return FittedSecondaries(key).Count;
        }

        public static WeaponDef FittedTurret(string key, int slot)
        {
            WeaponLoadout loadout = GetLoadout(key);
            string id = slot == 1 ? loadout.turretSlot1 : loadout.turretSlot2;
            return WeaponCatalogue.Find(id);
        }

        /// <summary>Equips an owned primary in the first free slot
        /// (null/empty id = clear all primaries, back to the stock
        /// gun). Returns false when the weapon is already fitted or
        /// all 10 slots are full — the caller reports it.</summary>
        public static bool FitPrimary(string key, string weaponId)
        {
            WeaponLoadout loadout = GetLoadout(key);
            if (string.IsNullOrEmpty(weaponId))
            {
                if (loadout.primaries == null || loadout.primaries.Count == 0)
                {
                    return true;
                }
                loadout.primaries.Clear();
                Version++;
                return true;
            }
            if (loadout.primaries == null)
            {
                loadout.primaries = new List<string>();
            }
            if (loadout.primaries.Contains(weaponId))
            {
                return false;
            }
            if (loadout.primaries.Count >= MaxPrimarySlots)
            {
                return false;
            }
            loadout.primaries.Add(weaponId);
            Version++;
            return true;
        }

        /// <summary>Equips an owned secondary in the first free slot
        /// (null/empty id = clear all secondaries, back to the stock
        /// missiles). Returns false when already fitted or all 4
        /// slots are full.</summary>
        public static bool FitSecondary(string key, string weaponId)
        {
            WeaponLoadout loadout = GetLoadout(key);
            if (string.IsNullOrEmpty(weaponId))
            {
                if (loadout.secondaries == null || loadout.secondaries.Count == 0)
                {
                    return true;
                }
                loadout.secondaries.Clear();
                Version++;
                return true;
            }
            if (loadout.secondaries == null)
            {
                loadout.secondaries = new List<string>();
            }
            if (loadout.secondaries.Contains(weaponId))
            {
                return false;
            }
            if (loadout.secondaries.Count >= MaxSecondarySlots)
            {
                return false;
            }
            loadout.secondaries.Add(weaponId);
            Version++;
            return true;
        }

        /// <summary>Unequips the primary in one slot (0-based).</summary>
        public static void UnequipPrimary(string key, int slot)
        {
            WeaponLoadout loadout = GetLoadout(key);
            if (loadout.primaries == null || slot < 0 || slot >= loadout.primaries.Count)
            {
                return;
            }
            loadout.primaries.RemoveAt(slot);
            Version++;
        }

        /// <summary>Unequips the secondary in one slot (0-based).</summary>
        public static void UnequipSecondary(string key, int slot)
        {
            WeaponLoadout loadout = GetLoadout(key);
            if (loadout.secondaries == null || slot < 0 || slot >= loadout.secondaries.Count)
            {
                return;
            }
            loadout.secondaries.RemoveAt(slot);
            Version++;
        }

        /// <summary>Equips an owned turret in slot 1 or 2. Fitting
        /// the same turret into the other slot moves it (one turret
        /// cannot sit in both slots at once).</summary>
        public static void FitTurret(string key, int slot, string weaponId)
        {
            WeaponLoadout loadout = GetLoadout(key);
            if (slot == 1)
            {
                if (loadout.turretSlot2 == weaponId)
                {
                    loadout.turretSlot2 = null;
                }
                loadout.turretSlot1 = weaponId;
            }
            else
            {
                if (loadout.turretSlot1 == weaponId)
                {
                    loadout.turretSlot1 = null;
                }
                loadout.turretSlot2 = weaponId;
            }
            Version++;
        }

        public static void UnequipTurret(string key, int slot)
        {
            WeaponLoadout loadout = GetLoadout(key);
            if (slot == 1)
            {
                loadout.turretSlot1 = null;
            }
            else
            {
                loadout.turretSlot2 = null;
            }
            Version++;
        }

        /// <summary>New Game: only the Batmobile default survives
        /// (its free Hammerhead D1, re-created on first access).</summary>
        public static void ResetForNewGame()
        {
            owned.Clear();
            loadouts.Clear();
            Version++;
        }

        public static void LoadFromSave(SaveData data)
        {
            owned.Clear();
            loadouts.Clear();
            if (data == null)
            {
                Version++;
                return;
            }
            if (data.ownedWeaponIds != null)
            {
                for (int i = 0; i < data.ownedWeaponIds.Count; i++)
                {
                    string id = data.ownedWeaponIds[i];
                    if (!string.IsNullOrEmpty(id) && !owned.Contains(id))
                    {
                        owned.Add(id);
                    }
                }
            }
            if (data.weaponLoadouts != null)
            {
                for (int i = 0; i < data.weaponLoadouts.Count; i++)
                {
                    WeaponLoadoutSave saved = data.weaponLoadouts[i];
                    if (saved == null || string.IsNullOrEmpty(saved.vehicleKey))
                    {
                        continue;
                    }
                    WeaponLoadout loadout = new WeaponLoadout();
                    // 2026-11-30 (slot caps): primaries/secondaries are
                    // lists now (10/4). Old saves carry only the single
                    // primary/secondary — they migrate into slot 0.
                    if (saved.primaries != null && saved.primaries.Count > 0)
                    {
                        for (int j = 0; j < saved.primaries.Count
                            && loadout.primaries.Count < MaxPrimarySlots; j++)
                        {
                            string id = saved.primaries[j];
                            if (!string.IsNullOrEmpty(id) && !loadout.primaries.Contains(id))
                            {
                                loadout.primaries.Add(id);
                            }
                        }
                    }
                    else if (!string.IsNullOrEmpty(saved.primary))
                    {
                        loadout.primaries.Add(saved.primary);
                    }
                    if (saved.secondaries != null && saved.secondaries.Count > 0)
                    {
                        for (int j = 0; j < saved.secondaries.Count
                            && loadout.secondaries.Count < MaxSecondarySlots; j++)
                        {
                            string id = saved.secondaries[j];
                            if (!string.IsNullOrEmpty(id) && !loadout.secondaries.Contains(id))
                            {
                                loadout.secondaries.Add(id);
                            }
                        }
                    }
                    else if (!string.IsNullOrEmpty(saved.secondary))
                    {
                        loadout.secondaries.Add(saved.secondary);
                    }
                    if (saved.turrets != null && saved.turrets.Count > 0)
                    {
                        loadout.turretSlot1 = saved.turrets[0];
                    }
                    if (saved.turrets != null && saved.turrets.Count > 1)
                    {
                        loadout.turretSlot2 = saved.turrets[1];
                    }
                    loadouts[saved.vehicleKey] = loadout;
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
            data.ownedWeaponIds = new List<string>(owned);
            data.weaponLoadouts = new List<WeaponLoadoutSave>();
            foreach (KeyValuePair<string, WeaponLoadout> pair in loadouts)
            {
                WeaponLoadout loadout = pair.Value;
                if (loadout == null)
                {
                    continue;
                }
                WeaponLoadoutSave saved = new WeaponLoadoutSave();
                saved.vehicleKey = pair.Key;
                saved.primaries = loadout.primaries != null
                    ? new List<string>(loadout.primaries)
                    : new List<string>();
                saved.secondaries = loadout.secondaries != null
                    ? new List<string>(loadout.secondaries)
                    : new List<string>();
                // Legacy single fields carry slot 0 (old saves read
                // these; see LoadFromSave).
                saved.primary = saved.primaries.Count > 0 ? saved.primaries[0] : null;
                saved.secondary = saved.secondaries.Count > 0 ? saved.secondaries[0] : null;
                saved.turrets = new List<string>();
                saved.turrets.Add(loadout.turretSlot1);
                saved.turrets.Add(loadout.turretSlot2);
                data.weaponLoadouts.Add(saved);
            }
        }
    }

    /// <summary>Runtime fitted-weapon state for one vehicle: up to
    /// 10 primaries, 4 secondaries, 2 turrets (WeaponLoadoutStore
    /// caps, 2026-11-30). Only slot 0 of each list drives the gun /
    /// missiles — the rest are fitted, saved and shown, as the caps
    /// require, without changing how the vehicle fires.</summary>
    public class WeaponLoadout
    {
        public List<string> primaries = new List<string>();
        public List<string> secondaries = new List<string>();
        public string turretSlot1;
        public string turretSlot2;
    }
}
