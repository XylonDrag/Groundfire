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
        /// are now lists. (2026-12-07, Jesse, build #232: "Allow
        /// the user to equip multiples of every primary and
        /// secondary weapon") — EVERY fitted slot fires: the gun
        /// fires all fitted primaries per trigger pull and the
        /// missiles launch all fitted secondaries per tap/hold,
        /// each with its own stats. The same weapon id may sit in
        /// more than one slot (buy once, fit many times).</summary>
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

        /// <summary>First fitted primary — slot 0. The gun fires
        /// EVERY fitted primary (VehicleWeapon, build #232), slot 0
        /// first; slot 0 is also the one CurrentDamage /
        /// CurrentRange read for the NPC-health and mining scaling.</summary>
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

        /// <summary>First fitted secondary — slot 0. The missiles
        /// launch EVERY fitted secondary (VehicleMissileSystem,
        /// build #232), slot 0 first; slot 0 is also the one the
        /// lock range reads when only one is fitted.</summary>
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

        /// <summary>How many copies of one weapon id sit in the
        /// fitted primary slots (build #232: the same id may be
        /// fitted more than once — the garage shows "FITTED ×N").</summary>
        public static int FittedPrimaryCopies(string key, string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return 0;
            }
            int count = 0;
            List<string> primaries = FittedPrimaries(key);
            for (int i = 0; i < primaries.Count; i++)
            {
                if (primaries[i] == weaponId)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>How many copies of one weapon id sit in the
        /// fitted secondary slots (build #232).</summary>
        public static int FittedSecondaryCopies(string key, string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return 0;
            }
            int count = 0;
            List<string> secondaries = FittedSecondaries(key);
            for (int i = 0; i < secondaries.Count; i++)
            {
                if (secondaries[i] == weaponId)
                {
                    count++;
                }
            }
            return count;
        }

        public static WeaponDef FittedTurret(string key, int slot)
        {
            WeaponLoadout loadout = GetLoadout(key);
            string id = slot == 1 ? loadout.turretSlot1 : loadout.turretSlot2;
            return WeaponCatalogue.Find(id);
        }

        /// <summary>Equips an owned primary in the first free slot
        /// (null/empty id = clear all primaries, back to the stock
        /// gun). The same weapon id may be fitted in more than one
        /// slot (build #232, Jesse: multiples of every weapon —
        /// buy once, fit many times). Returns false only when all
        /// 10 slots are full — the caller reports it.</summary>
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
        /// missiles). The same weapon id may be fitted in more than
        /// one slot (build #232, Jesse: multiples of every weapon).
        /// Returns false only when all 4 slots are full.</summary>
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

        /// <summary>Auto-equip on vehicle switch (2026-12-05, Jesse,
        /// build #127: "make sure that every single vehicle is able
        /// to be equipped with primary secondary weapons turrets all
        /// equipment everything"). The #25 equipment auto-equip
        /// (EquipmentLoadoutStore) moved equipment to the new
        /// vehicle on switch, but weapons never followed — so every
        /// vehicle the player switched to showed the stock gun,
        /// stock missiles and empty turret slots, and the hangar
        /// looked weaponless ("Primary weapons, secondary weapons,
        /// and turrets all seem to be missing from the hangars").
        /// This is the weapons half of that rule: (1) the last
        /// vehicle's fitted weapons first, in slot order, into the
        /// new vehicle's free slots (never displacing what the new
        /// vehicle already has fitted — a copy, like equipment: the
        /// old vehicle keeps its loadout); (2) the best owned
        /// weapons of each role into the slots left (by damage,
        /// then fire rate, then price — a total order, so the pick
        /// is deterministic). Same-vehicle re-applies skip it (the
        /// caller reads the old key before the switch; see
        /// GameManager.SetCurrentVehicle). Runs BEFORE the respawn,
        /// so the new vehicle is built with the fitted stats.
        /// Mod vehicles use their own key ("mod:&lt;id&gt;") and the
        /// same uniform slots — there is no per-vehicle gate
        /// anywhere in this file, so every vehicle in the roster
        /// can equip everything.</summary>
        public static void AutoEquipOnSwitch(string oldKey, string newKey)
        {
            if (string.IsNullOrEmpty(oldKey) || string.IsNullOrEmpty(newKey)
                || oldKey == newKey)
            {
                return;
            }
            // (1) The last vehicle's loadout first, in slot order.
            // FitPrimary / FitSecondary only ever append into a
            // free slot (false when full), so the new vehicle's own
            // fitted weapons are never displaced.
            List<string> lastPrimaries = FittedPrimaries(oldKey);
            for (int i = 0; i < lastPrimaries.Count; i++)
            {
                if (IsOwned(lastPrimaries[i]))
                {
                    FitPrimary(newKey, lastPrimaries[i]);
                }
            }
            List<string> lastSecondaries = FittedSecondaries(oldKey);
            for (int i = 0; i < lastSecondaries.Count; i++)
            {
                if (IsOwned(lastSecondaries[i]))
                {
                    FitSecondary(newKey, lastSecondaries[i]);
                }
            }
            // FitTurret REPLACES, so turrets go through the
            // non-replacing helper below.
            WeaponDef oldTurret1 = FittedTurret(oldKey, 1);
            if (oldTurret1 != null && IsOwned(oldTurret1.Id))
            {
                TryFitTurretWithoutReplacing(newKey, oldTurret1.Id);
            }
            WeaponDef oldTurret2 = FittedTurret(oldKey, 2);
            if (oldTurret2 != null && IsOwned(oldTurret2.Id))
            {
                TryFitTurretWithoutReplacing(newKey, oldTurret2.Id);
            }
            // (2) Fill the slots left with the highest-tier owned
            // weapons of each role.
            FillRoleFromOwned(newKey, WeaponRole.Primary);
            FillRoleFromOwned(newKey, WeaponRole.Secondary);
            FillRoleFromOwned(newKey, WeaponRole.Turret);
        }

        /// <summary>Fits an owned turret without replacing anything:
        /// skips it when it is already fitted or both slots are
        /// full. Used by the switch auto-equip, where the new
        /// vehicle's fitted turrets are never displaced.</summary>
        private static bool TryFitTurretWithoutReplacing(string key, string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return false;
            }
            WeaponDef fitted1 = FittedTurret(key, 1);
            WeaponDef fitted2 = FittedTurret(key, 2);
            if ((fitted1 != null && fitted1.Id == weaponId)
                || (fitted2 != null && fitted2.Id == weaponId))
            {
                return false;
            }
            if (fitted1 == null)
            {
                FitTurret(key, 1, weaponId);
                return true;
            }
            if (fitted2 == null)
            {
                FitTurret(key, 2, weaponId);
                return true;
            }
            return false;
        }

        private static void FillRoleFromOwned(string key, WeaponRole role)
        {
            int capacity = role == WeaponRole.Primary ? MaxPrimarySlots
                : role == WeaponRole.Secondary ? MaxSecondarySlots
                : MaxTurretSlots;
            List<WeaponDef> candidates = new List<WeaponDef>();
            for (int i = 0; i < owned.Count; i++)
            {
                WeaponDef def = WeaponCatalogue.Find(owned[i]);
                if (def == null || def.Role != role)
                {
                    continue;
                }
                candidates.Add(def);
            }
            candidates.Sort(CompareTier);
            for (int i = 0; i < candidates.Count; i++)
            {
                if (FittedCount(key, role) >= capacity)
                {
                    return;
                }
                if (role == WeaponRole.Primary)
                {
                    if (!FittedPrimaries(key).Contains(candidates[i].Id))
                    {
                        FitPrimary(key, candidates[i].Id);
                    }
                }
                else if (role == WeaponRole.Secondary)
                {
                    if (!FittedSecondaries(key).Contains(candidates[i].Id))
                    {
                        FitSecondary(key, candidates[i].Id);
                    }
                }
                else
                {
                    TryFitTurretWithoutReplacing(key, candidates[i].Id);
                }
            }
        }

        private static int FittedCount(string key, WeaponRole role)
        {
            if (role == WeaponRole.Primary)
            {
                return FittedPrimaryCount(key);
            }
            if (role == WeaponRole.Secondary)
            {
                return FittedSecondaryCount(key);
            }
            int count = 0;
            if (FittedTurret(key, 1) != null)
            {
                count++;
            }
            if (FittedTurret(key, 2) != null)
            {
                count++;
            }
            return count;
        }

        /// <summary>"Highest tier" within one role, best first:
        /// damage, then fire rate, then price, then id — a total
        /// order, so the pick is deterministic.</summary>
        private static int CompareTier(WeaponDef a, WeaponDef b)
        {
            if (a == null || b == null)
            {
                return a == null ? (b == null ? 0 : 1) : -1;
            }
            int byDamage = b.Damage.CompareTo(a.Damage);
            if (byDamage != 0)
            {
                return byDamage;
            }
            int byRate = b.FireRate.CompareTo(a.FireRate);
            if (byRate != 0)
            {
                return byRate;
            }
            int byPrice = b.Price.CompareTo(a.Price);
            if (byPrice != 0)
            {
                return byPrice;
            }
            return string.CompareOrdinal(a.Id, b.Id);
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
                            // Build #232: duplicates round-trip — the
                            // same id may sit in more than one slot,
                            // so no Contains dedupe here (old saves
                            // never carry duplicates anyway).
                            if (!string.IsNullOrEmpty(id))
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
                            // Build #232: duplicates round-trip (see
                            // primaries above).
                            if (!string.IsNullOrEmpty(id))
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
    /// caps, 2026-11-30). Build #232 (Jesse, 2026-12-07): EVERY
    /// fitted primary fires and EVERY fitted secondary launches —
    /// the lists are the volley, not slot 0 plus spares. The same
    /// weapon id may appear more than once in a list.</summary>
    public class WeaponLoadout
    {
        public List<string> primaries = new List<string>();
        public List<string> secondaries = new List<string>();
        public string turretSlot1;
        public string turretSlot2;
    }
}
