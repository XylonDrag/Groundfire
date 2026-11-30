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

        public static WeaponDef FittedPrimary(string key)
        {
            return WeaponCatalogue.Find(GetLoadout(key).primary);
        }

        public static WeaponDef FittedSecondary(string key)
        {
            return WeaponCatalogue.Find(GetLoadout(key).secondary);
        }

        public static WeaponDef FittedTurret(string key, int slot)
        {
            WeaponLoadout loadout = GetLoadout(key);
            string id = slot == 1 ? loadout.turretSlot1 : loadout.turretSlot2;
            return WeaponCatalogue.Find(id);
        }

        /// <summary>Equips an owned primary on a vehicle (null/empty
        /// id = back to the stock gun).</summary>
        public static void FitPrimary(string key, string weaponId)
        {
            GetLoadout(key).primary = weaponId;
            Version++;
        }

        public static void FitSecondary(string key, string weaponId)
        {
            GetLoadout(key).secondary = weaponId;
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
                    loadout.primary = saved.primary;
                    loadout.secondary = saved.secondary;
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
                saved.primary = loadout.primary;
                saved.secondary = loadout.secondary;
                saved.turrets = new List<string>();
                saved.turrets.Add(loadout.turretSlot1);
                saved.turrets.Add(loadout.turretSlot2);
                data.weaponLoadouts.Add(saved);
            }
        }
    }

    /// <summary>Runtime fitted-weapon state for one vehicle.</summary>
    public class WeaponLoadout
    {
        public string primary;
        public string secondary;
        public string turretSlot1;
        public string turretSlot2;
    }
}
