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
    /// Build #443 (Jesse): the stock missiles can be UNEQUIPPED
    /// per vehicle + environment set — with them off and no
    /// fitted secondary, the MISSILE tap fires nothing.
    /// Build #451 (Jesse): the default/stock missiles equip in
    /// the GROUND section only — Space and Underwater never
    /// have them, whatever an old save's flag says; a fitted
    /// secondary is needed there.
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
        /// each with its own stats.
        /// (2026-12-07, Jesse, build #236: the GoF2 SLOT-QUANTITY
        /// model — each fitted slot holds ONE weapon id + a
        /// QUANTITY; all quantities of one weapon live in that
        /// one slot, never spread across slots. A primary slot's
        /// quantity is how many of that gun are mounted (ALL fire
        /// per pull, #232, and the quantity never depletes — GoF2
        /// primaries are energy weapons). A secondary slot's
        /// quantity is AMMO: each launch consumes one, and the
        /// slot empties at 0. Buying more of a fitted weapon adds
        /// to its slot's quantity; buying an unfitted one stocks
        /// it in cargo. Ownership is a COUNT per id (build #236):
        /// the owned stockpile feeds the slots, and firing a
        /// secondary draws the stockpile down too, so spent ammo
        /// cannot be remounted for free. The same turret id may
        /// sit in BOTH turret slots at once — one turret per slot,
        /// no quantity.)</summary>
        // Build #416 (Jesse): these are STORAGE maxima only —
        // the per-vehicle caps come from VehicleSlots (varied
        // slots; the boss ship fits every weapon in the game).
        // Sized to the catalogue so grandfathered saves and the
        // boss loadout always fit in storage.
        public const int MaxPrimarySlots = 128;
        // Unlimited secondary weapons (Jesse, 2026-12-26):
        // no per-vehicle secondary slot cap anywhere; this
        // storage maximum is set far past any catalogue.
        public const int MaxSecondarySlots = 1000000;
        public const int MaxTurretSlots = 64;

        /// <summary>Bumped on every loadout/ownership change; the
        /// turret system watches it to rebuild its visuals.</summary>
        public static int Version { get; private set; }

        private static readonly List<string> owned = new List<string>();
        private static readonly Dictionary<string, WeaponLoadout> loadouts =
            new Dictionary<string, WeaponLoadout>();

        /// <summary>Build #417 (Jesse): fitted weapon sets are
        /// stored per environment — dictionary key
        /// "vehicle|env". Methods without an env argument act
        /// on the ACTIVE set (SlotEnvironments.Current), so
        /// firing, turrets and missiles follow the environment
        /// the ship is in; the hangar passes the selected set.</summary>
        private static string EnvKey(string key, SlotEnvironment env)
        {
            if (string.IsNullOrEmpty(key))
            {
                key = VehicleId.Batmobile.ToString();
            }
            return key + "|" + (int)env;
        }

        public static void NotifyEnvironmentChanged()
        {
            Version++;
        }

        /// <summary>Build #417 (Jesse): swap the fitted weapon
        /// sets (primary / secondary / turret) of two
        /// environments. Refuses (nothing moves, error names
        /// the role, count and cap) when either set exceeds
        /// the destination cap.</summary>
        public static bool CanSwapEnvironments(string key,
            SlotEnvironment a, SlotEnvironment b, out string error)
        {
            error = null;
            if (a == b) return true;
            // Build #459 (Jesse): a swap must never carry a
            // weapon out of its purpose set (space weapons
            // stay in Space, Deep in Underwater; the scatter
            // gun is all-purpose).
            for (int s = 0; s < 2; s++)
            {
                SlotEnvironment from = s == 0 ? a : b;
                SlotEnvironment to = s == 0 ? b : a;
                WeaponLoadout fromSet = GetLoadout(key, from);
                List<string> ids = new List<string>();
                for (int i = 0; i < fromSet.primaries.Count; i++)
                    ids.Add(fromSet.primaries[i].id);
                for (int i = 0; i < fromSet.secondaries.Count; i++)
                    ids.Add(fromSet.secondaries[i].id);
                for (int i = 0; i < fromSet.turrets.Count; i++)
                    ids.Add(fromSet.turrets[i]);
                for (int i = 0; i < ids.Count; i++)
                {
                    WeaponDef def = WeaponCatalogue.Find(ids[i]);
                    if (def != null
                        && !ItemPurposes.WeaponFits(def, to))
                    {
                        SlotEnvironment req;
                        ItemPurposes.RequiredEnvironment(
                            ItemPurposes.ForWeapon(def), out req);
                        error = def.Name + " is a "
                            + ItemPurposes.Label(
                                ItemPurposes.ForWeapon(def))
                            + " weapon — it fits in the "
                            + SlotEnvironments.Label(req)
                            + " set only, so this swap is "
                            + "refused. Unequip it first.";
                        return false;
                    }
                }
            }
            SlotProfile capA = VehicleSlots.ForKey(key, a);
            SlotProfile capB = VehicleSlots.ForKey(key, b);
            string[][] checks = new string[][]
            {
                new string[] { "primary",
                    FittedPrimaryCount(key, a).ToString(),
                    capB.Primary.ToString(), SlotEnvironments.Label(a),
                    SlotEnvironments.Label(b) },
                new string[] { "primary",
                    FittedPrimaryCount(key, b).ToString(),
                    capA.Primary.ToString(), SlotEnvironments.Label(b),
                    SlotEnvironments.Label(a) },
                // Unlimited secondaries: no secondary cap
                // check on an environment swap.
                new string[] { "turret",
                    FittedTurretCount(key, a).ToString(),
                    capB.Turret.ToString(), SlotEnvironments.Label(a),
                    SlotEnvironments.Label(b) },
                new string[] { "turret",
                    FittedTurretCount(key, b).ToString(),
                    capA.Turret.ToString(), SlotEnvironments.Label(b),
                    SlotEnvironments.Label(a) },
            };
            for (int i = 0; i < checks.Length; i++)
            {
                int count = int.Parse(checks[i][1]);
                int cap = int.Parse(checks[i][2]);
                if (count > cap)
                {
                    error = checks[i][3] + " " + checks[i][0]
                        + " slots (" + count + ") exceed the "
                        + checks[i][4] + " cap (" + cap
                        + ") — unequip " + (count - cap) + " first.";
                    return false;
                }
            }
            return true;
        }

        public static bool SwapEnvironments(string key,
            SlotEnvironment a, SlotEnvironment b, out string error)
        {
            if (!CanSwapEnvironments(key, a, b, out error))
            {
                return false;
            }
            if (a == b) return true;
            WeaponLoadout setA = GetLoadout(key, a);
            WeaponLoadout setB = GetLoadout(key, b);
            loadouts[EnvKey(key, a)] = setB;
            loadouts[EnvKey(key, b)] = setA;
            // Build #451: a swap never carries stock missiles
            // out of the Ground set.
            GetLoadout(key, SlotEnvironment.Space)
                .stockMissilesUnequipped = true;
            GetLoadout(key, SlotEnvironment.Sky)
                .stockMissilesUnequipped = true;
            GetLoadout(key, SlotEnvironment.Underwater)
                .stockMissilesUnequipped = true;
            Version++;
            return true;
        }

        /// <summary>Build #443 (Jesse): are the stock missiles
        /// (the fallback secondary when nothing is fitted)
        /// equipped on this vehicle + set? Build #451 (Jesse):
        /// the default missiles equip in the GROUND section
        /// only — Space / Underwater always read unequipped,
        /// whatever the saved flag says. Ground keeps the
        /// #443 equip/unequip choice (default equipped).</summary>
        public static bool StockMissilesEquipped(string key,
            SlotEnvironment env)
        {
            return env == SlotEnvironment.Ground
                && !GetLoadout(key, env).stockMissilesUnequipped;
        }

        public static bool StockMissilesEquipped(string key)
        {
            return StockMissilesEquipped(key,
                SlotEnvironments.Current);
        }

        /// <summary>Build #443 (Jesse): equip / unequip the
        /// stock missiles on this vehicle + set. Fitted
        /// secondaries are untouched either way.</summary>
        public static void SetStockMissilesEquipped(string key,
            SlotEnvironment env, bool equipped)
        {
            WeaponLoadout loadout = GetLoadout(key, env);
            // Build #451 (Jesse): equipping outside the Ground
            // set is refused — the flag is forced unequipped.
            bool target = env == SlotEnvironment.Ground
                ? !equipped : true;
            if (loadout.stockMissilesUnequipped == target)
            {
                return;
            }
            loadout.stockMissilesUnequipped = target;
            Version++;
        }

        /// <summary>Build #444 (Jesse): fitted weapon slots on
        /// this vehicle across ALL environment sets (primary +
        /// secondary + turret), plus the sets whose stock
        /// missiles are still equipped — the UNEQUIP ALL count.
        /// role null = every role.</summary>
        public static int FittedWeaponCountAllSets(string key,
            WeaponRole? role)
        {
            int count = 0;
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment env = SlotEnvironments.All[e];
                if (!role.HasValue || role.Value == WeaponRole.Primary)
                {
                    count += FittedPrimaryCount(key, env);
                }
                if (!role.HasValue
                    || role.Value == WeaponRole.Secondary)
                {
                    count += FittedSecondaryCount(key, env);
                    if (StockMissilesEquipped(key, env))
                    {
                        count++;
                    }
                }
                if (!role.HasValue || role.Value == WeaponRole.Turret)
                {
                    count += FittedTurretCount(key, env);
                }
            }
            return count;
        }

        /// <summary>Build #444 (Jesse): unequip every fitted
        /// weapon of one role (null = all roles) on this
        /// vehicle, in ALL environment sets. The secondary
        /// scope also unequips the stock missiles (build #443)
        /// so they do not just come back. Items stay owned.
        /// Returns how many fitted slots / stock sets were
        /// cleared.</summary>
        public static int UnequipAllWeapons(string key,
            WeaponRole? role)
        {
            int removed = 0;
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment env = SlotEnvironments.All[e];
                WeaponLoadout loadout = GetLoadout(key, env);
                if (!role.HasValue || role.Value == WeaponRole.Primary)
                {
                    removed += loadout.primaries.Count;
                    loadout.primaries.Clear();
                }
                if (!role.HasValue
                    || role.Value == WeaponRole.Secondary)
                {
                    removed += loadout.secondaries.Count;
                    loadout.secondaries.Clear();
                    loadout.defaultSecondary = null;
                    // Build #451: only the Ground set's stock
                    // missiles count as fitted.
                    if (env == SlotEnvironment.Ground
                        && !loadout.stockMissilesUnequipped)
                    {
                        removed++;
                    }
                    loadout.stockMissilesUnequipped = true;
                }
                if (!role.HasValue || role.Value == WeaponRole.Turret)
                {
                    for (int t = 0; t < loadout.turrets.Count; t++)
                    {
                        if (!string.IsNullOrEmpty(loadout.turrets[t]))
                        {
                            removed++;
                        }
                        loadout.turrets[t] = null;
                    }
                }
            }
            if (removed > 0)
            {
                Version++;
            }
            return removed;
        }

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
            return GetLoadout(key, SlotEnvironments.Current);
        }

        public static WeaponLoadout GetLoadout(string key,
            SlotEnvironment env)
        {
            if (string.IsNullOrEmpty(key))
            {
                key = VehicleId.Batmobile.ToString();
            }
            WeaponLoadout loadout;
            if (!loadouts.TryGetValue(EnvKey(key, env), out loadout))
            {
                loadout = new WeaponLoadout();
                // Build #412: the free starter turret follows
                // the starter — the Cloud Cutter now (the
                // Batmobile and Specter keep the default they
                // always had).
                // Build #459 (Jesse): the Hammerhead D1 is a
                // GoF2 space turret — it seeds the Space set
                // only, never Ground / Underwater.
                if (env == SlotEnvironment.Space
                    && (key == VehicleId.Batmobile.ToString()
                    || key == VehicleId.Gof2Specter.ToString()
                    || key == VehicleId.CloudCutter.ToString())
                    && VehicleSlots.ForKey(key, env).Turret > 0)
                {
                    loadout.turretSlot1 = DefaultBatmobileTurret;
                    if (!owned.Contains(DefaultBatmobileTurret))
                    {
                        owned.Add(DefaultBatmobileTurret);
                    }
                }
                loadouts[EnvKey(key, env)] = loadout;
            }
            return loadout;
        }


        /// <summary>v581 fix (Jesse, 2026-12-27: FILL EMPTY
        /// WEAPON SLOTS froze then crashed on v580): spare
        /// (unequipped) copy count for EVERY owned weapon in
        /// ONE pass over the loadouts that already exist.
        /// The old per-weapon spare scan walked the whole
        /// owned fleet (600+ vehicles on slot 15) x every
        /// set for every candidate, and GetLoadout CREATED a
        /// loadout entry for each vehicle/set it touched, so
        /// one button press did millions of dictionary
        /// operations, bloated the loadout table, and the
        /// persist that followed serialized all of it —
        /// freeze, then Android killed the game. This pass
        /// never creates a loadout and costs O(existing
        /// fitted slots). Spare rule unchanged: owned minus
        /// fitted, fitted per vehicle = largest single-set
        /// count (one copy fitted in every set counts once),
        /// summed over the given vehicle keys (null = every
        /// vehicle with a loadout).</summary>
        public static Dictionary<string, int>
            SpareWeaponCountsSnapshot(
                HashSet<string> vehicleKeys)
        {
            Dictionary<string, int> ownedCounts =
                new Dictionary<string, int>();
            for (int i = 0; i < owned.Count; i++)
            {
                int n;
                ownedCounts.TryGetValue(owned[i], out n);
                ownedCounts[owned[i]] = n + 1;
            }
            // vehicle -> weapon -> largest single-set count
            Dictionary<string, Dictionary<string, int>>
                bestByVehicle =
                new Dictionary<string, Dictionary<string, int>>();
            foreach (KeyValuePair<string, WeaponLoadout> pair
                in loadouts)
            {
                string vehicleKey = pair.Key;
                int bar = vehicleKey.LastIndexOf('|');
                if (bar > 0)
                {
                    vehicleKey = vehicleKey.Substring(0, bar);
                }
                if (vehicleKeys != null
                    && !vehicleKeys.Contains(vehicleKey))
                {
                    continue;
                }
                WeaponLoadout loadout = pair.Value;
                if (loadout == null) continue;
                Dictionary<string, int> envCounts =
                    new Dictionary<string, int>();
                AddSlotCounts(envCounts, loadout.primaries);
                AddSlotCounts(envCounts, loadout.secondaries);
                if (loadout.turrets != null)
                {
                    for (int i = 0; i < loadout.turrets.Count; i++)
                    {
                        string id = loadout.turrets[i];
                        if (string.IsNullOrEmpty(id)) continue;
                        int n;
                        envCounts.TryGetValue(id, out n);
                        envCounts[id] = n + 1;
                    }
                }
                Dictionary<string, int> best;
                if (!bestByVehicle.TryGetValue(vehicleKey,
                        out best))
                {
                    best = new Dictionary<string, int>();
                    bestByVehicle[vehicleKey] = best;
                }
                foreach (KeyValuePair<string, int> entry
                    in envCounts)
                {
                    int cur;
                    if (!best.TryGetValue(entry.Key, out cur)
                        || entry.Value > cur)
                    {
                        best[entry.Key] = entry.Value;
                    }
                }
            }
            Dictionary<string, int> spare =
                new Dictionary<string, int>();
            foreach (KeyValuePair<string, int> entry
                in ownedCounts)
            {
                int fitted = 0;
                foreach (Dictionary<string, int> best
                    in bestByVehicle.Values)
                {
                    int n;
                    if (best.TryGetValue(entry.Key, out n))
                    {
                        fitted += n;
                    }
                }
                int left = entry.Value - fitted;
                spare[entry.Key] = left > 0 ? left : 0;
            }
            return spare;
        }

        private static void AddSlotCounts(
            Dictionary<string, int> counts,
            List<WeaponSlot> slots)
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == null
                    || string.IsNullOrEmpty(slots[i].id))
                {
                    continue;
                }
                int n;
                counts.TryGetValue(slots[i].id, out n);
                counts[slots[i].id] = n + slots[i].qty;
            }
        }

        public static bool IsOwned(string weaponId)
        {
            return !string.IsNullOrEmpty(weaponId) && owned.Contains(weaponId);
        }

        /// <summary>How many copies of one weapon id are owned
        /// (build #236, Jesse: own multiple copies — ownership is
        /// a COUNT per id, stored as one list entry per copy. Old
        /// saves carry one entry per id, so they load as count 1.)</summary>
        public static int OwnedCount(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return 0;
            }
            int count = 0;
            for (int i = 0; i < owned.Count; i++)
            {
                if (owned[i] == weaponId)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>Buys another copy: adds one list entry per
        /// copy (build #236 — the old own-once refusal is gone, so
        /// buying the same id again always succeeds). Returns
        /// false only for a null / empty id.</summary>
        public static bool Own(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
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

        /// <summary>Fitted primary in one SLOT (0-based, 0-9) —
        /// the slot's weapon, not one copy of it (build #236:
        /// one slot holds one id + a quantity).</summary>
        public static WeaponDef FittedPrimary(string key, int slot)
        {
            return FittedPrimary(key, slot, SlotEnvironments.Current);
        }

        public static WeaponDef FittedPrimary(string key, int slot,
            SlotEnvironment env)
        {
            List<WeaponSlot> slots = FittedPrimarySlots(key, env);
            if (slot < 0 || slot >= slots.Count)
            {
                return null;
            }
            return WeaponCatalogue.Find(slots[slot].id);
        }

        /// <summary>Fitted primary ids for a key — the EXPANDED
        /// list, one entry per mounted copy, in slot order (a copy
        /// — never null). Build #236: the gun volley
        /// (VehicleWeapon) and the range scalers read this list,
        /// so a slot with quantity 3 appears here 3 times and
        /// fires 3 shots per pull, exactly as #232's three
        /// separate slots did. VehicleWeapon.cs is untouched.</summary>
        public static List<string> FittedPrimaries(string key)
        {
            return FittedPrimaries(key, SlotEnvironments.Current);
        }

        public static List<string> FittedPrimaries(string key,
            SlotEnvironment env)
        {
            List<string> expanded = new List<string>();
            List<WeaponSlot> slots = FittedPrimarySlots(key, env);
            for (int i = 0; i < slots.Count; i++)
            {
                for (int q = 0; q < slots[i].qty; q++)
                {
                    expanded.Add(slots[i].id);
                }
            }
            return expanded;
        }

        /// <summary>Fitted primary SLOTS for a key (a copy — never
        /// null). One entry per slot: the id + its quantity.</summary>
        public static List<WeaponSlot> FittedPrimarySlots(string key)
        {
            return FittedPrimarySlots(key, SlotEnvironments.Current);
        }

        public static List<WeaponSlot> FittedPrimarySlots(string key,
            SlotEnvironment env)
        {
            WeaponLoadout loadout = GetLoadout(key, env);
            if (loadout.primaries == null)
            {
                return new List<WeaponSlot>();
            }
            return new List<WeaponSlot>(loadout.primaries);
        }

        /// <summary>How many primary SLOTS are used (0-10) — the
        /// FIT gate and the slot-cap check. Not the copy count:
        /// one slot with quantity 3 uses 1 slot.</summary>
        public static int FittedPrimaryCount(string key)
        {
            return FittedPrimaryCount(key, SlotEnvironments.Current);
        }

        public static int FittedPrimaryCount(string key,
            SlotEnvironment env)
        {
            return FittedPrimarySlots(key, env).Count;
        }

        /// <summary>First fitted secondary — slot 0. The missiles
        /// launch EVERY fitted secondary (VehicleMissileSystem,
        /// build #232), slot 0 first; slot 0 is also the one the
        /// lock range reads when only one is fitted.</summary>
        public static WeaponDef FittedSecondary(string key)
        {
            return FittedSecondary(key, 0);
        }

        /// <summary>Fitted secondary in one SLOT (0-based, 0-3) —
        /// the slot's weapon, not one copy of it (build #236:
        /// one slot holds one id + a quantity, the ammo).</summary>
        public static WeaponDef FittedSecondary(string key, int slot)
        {
            return FittedSecondary(key, slot, SlotEnvironments.Current);
        }

        public static WeaponDef FittedSecondary(string key, int slot,
            SlotEnvironment env)
        {
            List<WeaponSlot> slots = FittedSecondarySlots(key, env);
            if (slot < 0 || slot >= slots.Count)
            {
                return null;
            }
            return WeaponCatalogue.Find(slots[slot].id);
        }

        /// <summary>Fitted secondary ids for a key — the EXPANDED
        /// list, one entry per copy of ammo, in slot order (a copy
        /// — never null). Build #236: the missile volley
        /// (VehicleMissileSystem) reads this list; the #237 dedup
        /// fires one per DISTINCT id per volley, and the depletion
        /// then consumes one ammo from that id's slot. A slot with
        /// quantity 5 appears here 5 times, fires 1 per tap, and
        /// drops to 4.</summary>
        public static List<string> FittedSecondaries(string key)
        {
            return FittedSecondaries(key, SlotEnvironments.Current);
        }

        public static List<string> FittedSecondaries(string key,
            SlotEnvironment env)
        {
            List<string> expanded = new List<string>();
            List<WeaponSlot> slots = FittedSecondarySlots(key, env);
            for (int i = 0; i < slots.Count; i++)
            {
                for (int q = 0; q < slots[i].qty; q++)
                {
                    expanded.Add(slots[i].id);
                }
            }
            return expanded;
        }

        /// <summary>Fitted secondary SLOTS for a key (a copy —
        /// never null). One entry per slot: the id + its ammo.</summary>
        public static List<WeaponSlot> FittedSecondarySlots(string key)
        {
            return FittedSecondarySlots(key, SlotEnvironments.Current);
        }

        public static List<WeaponSlot> FittedSecondarySlots(string key,
            SlotEnvironment env)
        {
            WeaponLoadout loadout = GetLoadout(key, env);
            if (loadout.secondaries == null)
            {
                return new List<WeaponSlot>();
            }
            return new List<WeaponSlot>(loadout.secondaries);
        }

        /// <summary>v581 (Jesse, 2026-12-27: "All the
        /// secondary weapons should show up for the
        /// appropriate category and mode in the cycle when
        /// hitting the toggle button"): the SEC TOGGLE /
        /// SEC FIRE cycle for one environment set — EVERY
        /// fitted secondary slot in that set whose weapon
        /// is a secondary and fits the set's purpose
        /// (all-purpose included, purpose-mismatched
        /// excluded), in slot order, deduplicated by id,
        /// with no count cap (unlimited secondaries since
        /// v572). Space / Sky / Ground / Underwater are
        /// the sets; Dune and the mines read the Ground
        /// set (SlotEnvironments.Current), so their cycle
        /// is the Ground cycle. A slot at 0 ammo is
        /// removed by the existing consume / unequip rule
        /// (ConsumeSecondaryAmmo / UnequipOneCopy), so a
        /// zero-ammo weapon is no longer fitted and does
        /// not show — that existing rule is kept, and a
        /// hand-edited qty-0 slot is excluded here too
        /// rather than firing for free. Unknown ids
        /// cannot show or fire and are skipped. The
        /// toggle, its label and the missile cycle all
        /// read this one list, so what shows is what
        /// SEC FIRE fires.</summary>
        public static List<WeaponSlot> CycleSecondarySlots(
            string key)
        {
            return CycleSecondarySlots(key,
                SlotEnvironments.Current);
        }

        public static List<WeaponSlot> CycleSecondarySlots(
            string key, SlotEnvironment env)
        {
            List<WeaponSlot> cycle = new List<WeaponSlot>();
            List<WeaponSlot> slots =
                FittedSecondarySlots(key, env);
            for (int i = 0; i < slots.Count; i++)
            {
                WeaponSlot slot = slots[i];
                if (slot == null
                    || string.IsNullOrEmpty(slot.id)
                    || slot.qty <= 0)
                {
                    continue;
                }
                WeaponDef def = WeaponCatalogue.Find(slot.id);
                if (def == null
                    || def.Role != WeaponRole.Secondary
                    || !ItemPurposes.WeaponFits(def, env))
                {
                    continue;
                }
                bool seen = false;
                for (int j = 0; j < cycle.Count; j++)
                {
                    if (cycle[j].id == slot.id)
                    {
                        seen = true;
                        break;
                    }
                }
                if (!seen)
                {
                    cycle.Add(new WeaponSlot(slot.id, slot.qty));
                }
            }
            return cycle;
        }

        /// <summary>How many secondary SLOTS are used (0-4) — the
        /// FIT gate and the slot-cap check. Not the ammo count:
        /// one slot with quantity 5 uses 1 slot.</summary>
        public static int FittedSecondaryCount(string key)
        {
            return FittedSecondaryCount(key, SlotEnvironments.Current);
        }

        public static int FittedSecondaryCount(string key,
            SlotEnvironment env)
        {
            return FittedSecondarySlots(key, env).Count;
        }

        /// <summary>Default secondary for a vehicle (build #239,
        /// Jesse, 2026-12-07: "let the user choose which secondary
        /// weapon is default. Like gof2"). The id of the fitted
        /// secondary the missile cycle starts at. Returns null
        /// when none is set, nothing is fitted, or the stored
        /// default is no longer fitted — the caller falls back to
        /// the first fitted secondary. The stored id is validated
        /// here, never trusted blind: unfitting the default (or
        /// loading an old save with a stale id) falls back cleanly
        /// instead of pointing the cycle at a weapon that is gone.</summary>
        public static string GetDefaultSecondary(string key)
        {
            return GetDefaultSecondary(key, SlotEnvironments.Current);
        }

        public static string GetDefaultSecondary(string key,
            SlotEnvironment env)
        {
            WeaponLoadout loadout = GetLoadout(key, env);
            if (loadout == null || string.IsNullOrEmpty(loadout.defaultSecondary))
            {
                return null;
            }
            // v581: the stored default only counts when it
            // is in the current set's cycle (fitted,
            // purpose-appropriate, ammo left); otherwise
            // the caller falls back to the cycle's first.
            List<WeaponSlot> slots = CycleSecondarySlots(key, env);
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].id == loadout.defaultSecondary)
                {
                    return loadout.defaultSecondary;
                }
            }
            return null;
        }

        /// <summary>Sets the default secondary for a vehicle
        /// (build #239 — the in-game toggle above SEC FIRE calls
        /// this). Only a FITTED secondary id is stored; anything
        /// else (unfitted, unknown, null) is ignored and the
        /// default stays what it was. Setting the same id again
        /// is a no-op. Bumps Version, so the missile system's
        /// cycle re-syncs to the new default on the next trigger
        /// and the HUD toggle re-reads its label.</summary>
        public static void SetDefaultSecondary(string key, string weaponId)
        {
            SetDefaultSecondary(key, weaponId,
                SlotEnvironments.Current);
        }

        public static void SetDefaultSecondary(string key,
            string weaponId, SlotEnvironment env)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return;
            }
            // v581: only a cycle secondary (fitted in this
            // set, purpose-appropriate) can become default.
            List<WeaponSlot> slots = CycleSecondarySlots(key, env);
            bool fitted = false;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].id == weaponId)
                {
                    fitted = true;
                    break;
                }
            }
            if (!fitted)
            {
                return;
            }
            WeaponLoadout loadout = GetLoadout(key, env);
            if (loadout.defaultSecondary == weaponId)
            {
                return;
            }
            loadout.defaultSecondary = weaponId;
            Version++;
        }

        /// <summary>The QUANTITY of one weapon id in its fitted
        /// primary slot (build #236: one slot per id, so this is
        /// the slot's qty — 0 when not fitted). The garage shows
        /// "FITTED ×N" from this.</summary>
        public static int FittedPrimaryCopies(string key, string weaponId)
        {
            return FittedPrimaryCopies(key, weaponId,
                SlotEnvironments.Current);
        }

        public static int FittedPrimaryCopies(string key,
            string weaponId, SlotEnvironment env)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return 0;
            }
            List<WeaponSlot> slots = FittedPrimarySlots(key, env);
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].id == weaponId)
                {
                    return slots[i].qty;
                }
            }
            return 0;
        }

        /// <summary>The QUANTITY (ammo) of one weapon id in its
        /// fitted secondary slot (build #236) — 0 when not fitted.</summary>
        public static int FittedSecondaryCopies(string key, string weaponId)
        {
            return FittedSecondaryCopies(key, weaponId,
                SlotEnvironments.Current);
        }

        public static int FittedSecondaryCopies(string key,
            string weaponId, SlotEnvironment env)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return 0;
            }
            List<WeaponSlot> slots = FittedSecondarySlots(key, env);
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].id == weaponId)
                {
                    return slots[i].qty;
                }
            }
            return 0;
        }

        /// <summary>Adds one bought copy to an already-fitted
        /// primary slot (build #236: buying more of a fitted
        /// weapon grows its slot's quantity). Returns false when
        /// the weapon has no slot on this vehicle — the caller
        /// fits it instead (FitPrimary, which mounts all owned).</summary>
        public static bool AddPrimaryCopy(string key, string weaponId)
        {
            return AddPrimaryCopy(key, weaponId,
                SlotEnvironments.Current);
        }

        public static bool AddPrimaryCopy(string key,
            string weaponId, SlotEnvironment env)
        {
            // Build #459 (Jesse): purpose set only.
            if (!ItemPurposes.WeaponFits(
                    WeaponCatalogue.Find(weaponId), env))
            {
                return false;
            }
            WeaponLoadout loadout = GetLoadout(key, env);
            if (loadout.primaries == null)
            {
                return false;
            }
            for (int i = 0; i < loadout.primaries.Count; i++)
            {
                if (loadout.primaries[i].id == weaponId)
                {
                    loadout.primaries[i].qty++;
                    Version++;
                    // Build #471: one more copy mounted — a
                    // recovered copy's cargo tonnage frees
                    // (copies are fungible; a bought copy has
                    // no entry and frees nothing).
                    EconomyManager.ReleaseLootedCargoCopies(
                        true, weaponId, 1);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Adds one bought copy to an already-fitted
        /// secondary slot (build #236: buying more ammo refills
        /// the slot). Returns false when the weapon has no slot
        /// on this vehicle — the caller fits it instead.</summary>
        public static bool AddSecondaryCopy(string key, string weaponId)
        {
            return AddSecondaryCopy(key, weaponId,
                SlotEnvironments.Current);
        }

        public static bool AddSecondaryCopy(string key,
            string weaponId, SlotEnvironment env)
        {
            // Build #459 (Jesse): purpose set only.
            if (!ItemPurposes.WeaponFits(
                    WeaponCatalogue.Find(weaponId), env))
            {
                return false;
            }
            WeaponLoadout loadout = GetLoadout(key, env);
            if (loadout.secondaries == null)
            {
                return false;
            }
            for (int i = 0; i < loadout.secondaries.Count; i++)
            {
                if (loadout.secondaries[i].id == weaponId)
                {
                    loadout.secondaries[i].qty++;
                    Version++;
                    // Build #471: as AddPrimaryCopy.
                    EconomyManager.ReleaseLootedCargoCopies(
                        true, weaponId, 1);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Consumes ONE ammo from a fitted secondary
        /// slot (build #236, GoF2: each launch costs one). The
        /// slot's quantity drops by one and the slot empties at 0
        /// — and the owned stockpile drops by one too, so spent
        /// ammo cannot be remounted for free by re-fitting (the
        /// fleet stock is the remaining total; each ship's slot
        /// is its own ammo, so firing on one ship draws the stock
        /// down for the fleet). Returns false when the weapon has
        /// no fitted slot. Called by VehicleMissileSystem after a
        /// launch that actually fired (after the #237 dedup), so a
        /// skipped duplicate consumes nothing.</summary>
        public static bool ConsumeSecondaryAmmo(string key, string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return false;
            }
            WeaponLoadout loadout = GetLoadout(key);
            if (loadout.secondaries == null)
            {
                return false;
            }
            for (int i = 0; i < loadout.secondaries.Count; i++)
            {
                if (loadout.secondaries[i].id != weaponId)
                {
                    continue;
                }
                if (loadout.secondaries[i].qty > 1)
                {
                    loadout.secondaries[i].qty--;
                }
                else
                {
                    loadout.secondaries.RemoveAt(i);
                }
                DisownOne(weaponId);
                Version++;
                return true;
            }
            return false;
        }

        /// <summary>Removes one owned copy from the stockpile
        /// (build #236: the other half of ConsumeSecondaryAmmo).
        /// No-op when nothing is owned — the slot and the stock
        /// can drift apart across vehicles (one purchase's copies
        /// mount on several vehicles at once, the #232 rule), so
        /// the stockpile is never driven below zero by firing.</summary>
        /// <summary>Build #438 (Jesse): removes up to count
        /// owned copies from the stockpile — the weapon sell
        /// (Ship/Vehicle unequipped list). Fitted slots are
        /// never touched; the caller caps count at the
        /// unequipped copies (owned minus fitted everywhere),
        /// so a sale cannot strip a fitted copy. Mirrors
        /// EquipmentLoadoutStore.RemoveOwnedCopies (#437).
        /// Returns how many copies were removed.</summary>
        public static int RemoveOwnedCopies(string weaponId,
            int count)
        {
            if (string.IsNullOrEmpty(weaponId) || count <= 0)
            {
                return 0;
            }
            int removed = 0;
            while (removed < count && owned.Remove(weaponId))
            {
                removed++;
            }
            if (removed > 0)
            {
                Version++;
                // Build #471 (Jesse): a sold tractor-recovered
                // copy frees its cargo tonnage.
                EconomyManager.ReleaseLootedCargoCopies(
                    true, weaponId, removed);
            }
            return removed;
        }

        private static void DisownOne(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return;
            }
            if (owned.Remove(weaponId))
            {
                Version++;
            }
        }

        public static WeaponDef FittedTurret(string key, int slot)
        {
            return FittedTurret(key, slot, SlotEnvironments.Current);
        }

        public static WeaponDef FittedTurret(string key, int slot,
            SlotEnvironment env)
        {
            WeaponLoadout loadout = GetLoadout(key, env);
            if (slot < 1 || slot > loadout.turrets.Count)
            {
                return null;
            }
            return WeaponCatalogue.Find(loadout.turrets[slot - 1]);
        }

        /// <summary>Build #416: fitted turret count (any slot).</summary>
        public static int FittedTurretCount(string key)
        {
            return FittedTurretCount(key, SlotEnvironments.Current);
        }

        public static int FittedTurretCount(string key,
            SlotEnvironment env)
        {
            int count = 0;
            List<string> turrets = GetLoadout(key, env).turrets;
            for (int i = 0; i < turrets.Count; i++)
            {
                if (!string.IsNullOrEmpty(turrets[i]))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>Mounts an owned primary in a free slot
        /// (null/empty id = clear all primaries, back to the stock
        /// gun). Build #236 (GoF2 slot-quantity model): one slot
        /// per weapon id — fitting mounts ALL owned copies into
        /// that one slot (quantity = OwnedCount). Fitting a weapon
        /// that already has a slot is a no-op (its quantity grows
        /// only by buying more, through AddPrimaryCopy). Returns
        /// false only when all 10 slots are full and the weapon
        /// has no slot — the caller reports it.</summary>
        public static bool FitPrimary(string key, string weaponId)
        {
            return FitPrimary(key, weaponId,
                SlotEnvironments.Current);
        }

        public static bool FitPrimary(string key, string weaponId,
            SlotEnvironment env)
        {
            WeaponLoadout loadout = GetLoadout(key, env);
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
            // Build #459 (Jesse): space weapons equip in the
            // Space set only, Deep in Underwater, scatter
            // anywhere. Buy auto-fit / auto-equip ride this.
            if (!ItemPurposes.WeaponFits(
                    WeaponCatalogue.Find(weaponId), env))
            {
                return false;
            }
            if (loadout.primaries == null)
            {
                loadout.primaries = new List<WeaponSlot>();
            }
            for (int i = 0; i < loadout.primaries.Count; i++)
            {
                if (loadout.primaries[i].id == weaponId)
                {
                    return true;
                }
            }
            if (loadout.primaries.Count >= VehicleSlots.ForKey(key, env).Primary)
            {
                return false;
            }
            int qty = OwnedCount(weaponId);
            if (qty < 1)
            {
                qty = 1;
            }
            loadout.primaries.Add(new WeaponSlot(weaponId, qty));
            Version++;
            // Build #471 (Jesse): fitting mounts every owned
            // copy, so tractor-recovered copies leave the
            // cargo hold (mounted gear is not cargo).
            EconomyManager.ReleaseAllLootedCargoCopies(
                true, weaponId);
            return true;
        }

        /// <summary>Mounts an owned secondary in a free slot
        /// (null/empty id = clear all secondaries, back to the
        /// stock missiles). Build #236 (GoF2 slot-quantity model):
        /// one slot per weapon id — fitting mounts ALL owned
        /// copies into that one slot as its ammo (quantity =
        /// OwnedCount). Fitting a weapon that already has a slot
        /// is a no-op (its ammo grows only by buying more, through
        /// AddSecondaryCopy). Returns false only when all 4 slots
        /// are full and the weapon has no slot.</summary>
        public static bool FitSecondary(string key, string weaponId)
        {
            return FitSecondary(key, weaponId,
                SlotEnvironments.Current);
        }

        public static bool FitSecondary(string key, string weaponId,
            SlotEnvironment env)
        {
            WeaponLoadout loadout = GetLoadout(key, env);
            if (string.IsNullOrEmpty(weaponId))
            {
                if (loadout.secondaries == null || loadout.secondaries.Count == 0)
                {
                    return true;
                }
                loadout.secondaries.Clear();
                // Build #239: clearing the secondaries clears the
                // default with them (GetDefaultSecondary would
                // fall back anyway — this keeps the save clean).
                loadout.defaultSecondary = null;
                Version++;
                return true;
            }
            // Build #459 (Jesse): purpose set only.
            if (!ItemPurposes.WeaponFits(
                    WeaponCatalogue.Find(weaponId), env))
            {
                return false;
            }
            if (loadout.secondaries == null)
            {
                loadout.secondaries = new List<WeaponSlot>();
            }
            for (int i = 0; i < loadout.secondaries.Count; i++)
            {
                if (loadout.secondaries[i].id == weaponId)
                {
                    return true;
                }
            }
            // Unlimited secondary weapons (Jesse): no slot
            // cap — every owned secondary can be fitted.
            int qty = OwnedCount(weaponId);
            if (qty < 1)
            {
                qty = 1;
            }
            loadout.secondaries.Add(new WeaponSlot(weaponId, qty));
            Version++;
            // Build #471 (Jesse): as FitPrimary — every owned
            // copy mounts, recovered copies leave the hold.
            EconomyManager.ReleaseAllLootedCargoCopies(
                true, weaponId);
            return true;
        }

        /// <summary>Unequips the primary in one slot (0-based).</summary>
        public static void UnequipPrimary(string key, int slot)
        {
            UnequipPrimary(key, slot, SlotEnvironments.Current);
        }

        public static void UnequipPrimary(string key, int slot,
            SlotEnvironment env)
        {
            WeaponLoadout loadout = GetLoadout(key, env);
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
            UnequipSecondary(key, slot, SlotEnvironments.Current);
        }

        public static void UnequipSecondary(string key, int slot,
            SlotEnvironment env)
        {
            WeaponLoadout loadout = GetLoadout(key, env);
            if (loadout.secondaries == null || slot < 0 || slot >= loadout.secondaries.Count)
            {
                return;
            }
            // Build #239: unequipping the default clears it (the
            // cycle falls back to the first fitted secondary).
            if (loadout.secondaries[slot].id == loadout.defaultSecondary)
            {
                loadout.defaultSecondary = null;
            }
            loadout.secondaries.RemoveAt(slot);
            Version++;
        }

        /// <summary>How many copies of one turret id sit in the
        /// two turret slots (build #236: the same turret may sit
        /// in both slots at once).</summary>
        public static int FittedTurretCopies(string key, string weaponId)
        {
            return FittedTurretCopies(key, weaponId,
                SlotEnvironments.Current);
        }

        public static int FittedTurretCopies(string key,
            string weaponId, SlotEnvironment env)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return 0;
            }
            int count = 0;
            List<string> turrets = GetLoadout(key, env).turrets;
            for (int i = 0; i < turrets.Count; i++)
            {
                if (turrets[i] == weaponId)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>Equips an owned turret in an EMPTY slot 1
        /// or 2 (build #487: occupied slot refuses a different
        /// turret — unequip first; build #496: the explicit
        /// FitOrHigherTierSwap is the one exception, for buy
        /// auto-fit / manual FIT with a higher-tier turret).
        /// Build
        /// #236 (Jesse: fit multiples of turrets too): the same
        /// turret id may now sit in BOTH slots at once — setting
        /// a slot only sets that slot, it no longer clears the
        /// other one. Fitting does not consume copies: one owned
        /// copy fits both slots. (The auto-equip helpers still
        /// keep distinct-fill — TryFitTurretWithoutReplacing skips
        /// an id that is already fitted anywhere, so the player
        /// chooses turret duplicates manually; primaries and
        /// secondaries mount all owned copies into one slot each,
        /// build #236.)</summary>
        public static void FitTurret(string key, int slot, string weaponId)
        {
            FitTurret(key, slot, weaponId, SlotEnvironments.Current);
        }

        public static void FitTurret(string key, int slot,
            string weaponId, SlotEnvironment env)
        {
            // Build #416: turret slots are per-vehicle (boss: every
            // turret in the game). Fitting past the vehicle's cap
            // is refused silently here; the garage gates/messages.
            if (slot < 1 || slot > VehicleSlots.ForKey(key, env).Turret)
            {
                return;
            }
            // Build #459 (Jesse): purpose set only (null id
            // = unequip, always allowed).
            if (!string.IsNullOrEmpty(weaponId)
                && !ItemPurposes.WeaponFits(
                    WeaponCatalogue.Find(weaponId), env))
            {
                return;
            }
            WeaponLoadout loadout = GetLoadout(key, env);
            while (loadout.turrets.Count < slot)
            {
                loadout.turrets.Add(null);
            }
            // Build #487 (Jesse): no item swapping here — an
            // occupied turret slot refuses a different turret
            // until the fitted one is unequipped (build #496
            // higher-tier swaps go through
            // FitOrHigherTierSwap, never this plain fit).
            // (Null id =
            // unequip, same id = no-op re-fit, both allowed.)
            if (!string.IsNullOrEmpty(weaponId)
                && !string.IsNullOrEmpty(loadout.turrets[slot - 1])
                && loadout.turrets[slot - 1] != weaponId)
            {
                return;
            }
            loadout.turrets[slot - 1] = weaponId;
            Version++;
            // Build #471 (Jesse): a fitted turret is mounted,
            // not cargo — one recovered copy's tonnage frees.
            if (!string.IsNullOrEmpty(weaponId))
            {
                EconomyManager.ReleaseLootedCargoCopies(
                    true, weaponId, 1);
            }
        }

        public static void UnequipTurret(string key, int slot)
        {
            UnequipTurret(key, slot, SlotEnvironments.Current);
        }

        public static void UnequipTurret(string key, int slot,
            SlotEnvironment env)
        {
            WeaponLoadout loadout = GetLoadout(key, env);
            if (slot >= 1 && slot <= loadout.turrets.Count)
            {
                loadout.turrets[slot - 1] = null;
                Version++;
            }
        }

        /// <summary>Build #496 (Jesse, latest word superseding
        /// build #487's no-swap rule for higher tiers only):
        /// strictly higher tier — the build #485 ranking,
        /// restored: damage, then fire rate, then price.
        /// Equal tier never swaps. Only meaningful within one
        /// role (primary / secondary / turret).</summary>
        public static bool IsHigherTier(WeaponDef a, WeaponDef b)
        {
            if (a == null || b == null || a.Id == b.Id) return false;
            if (a.Damage != b.Damage) return a.Damage > b.Damage;
            if (a.FireRate != b.FireRate) return a.FireRate > b.FireRate;
            return a.Price > b.Price;
        }

        /// <summary>Build #496 (Jesse): the lowest-tier fitted
        /// weapon of one role in one set (a different id than
        /// excludeId), or null when none is fitted. This is
        /// the weapon a higher-tier swap would displace.</summary>
        public static WeaponDef LowestFittedWeapon(string key,
            WeaponRole role, SlotEnvironment env,
            string excludeId)
        {
            WeaponDef low = null;
            if (role == WeaponRole.Turret)
            {
                int cap = VehicleSlots.ForKey(key, env).Turret;
                for (int slot = 1; slot <= cap; slot++)
                {
                    WeaponDef cur = FittedTurret(key, slot, env);
                    if (cur != null && cur.Id != excludeId
                        && (low == null || IsHigherTier(low, cur)))
                    {
                        low = cur;
                    }
                }
                return low;
            }
            List<WeaponSlot> slots = role == WeaponRole.Primary
                ? FittedPrimarySlots(key, env)
                : FittedSecondarySlots(key, env);
            for (int i = 0; i < slots.Count; i++)
            {
                WeaponDef cur = WeaponCatalogue.Find(slots[i].id);
                if (cur != null && cur.Id != excludeId
                    && (low == null || IsHigherTier(low, cur)))
                {
                    low = cur;
                }
            }
            return low;
        }

        /// <summary>Build #496 (Jesse): true when the weapon
        /// can fit into env either into an empty slot of its
        /// role (occupant = null) or by swapping out a fitted
        /// weapon of the same role — only when strictly
        /// higher tier than the displaced one: the lowest-
        /// tier fitted weapon of the role, or for a turret
        /// FIT 1 / FIT 2 (turretSlot &gt; 0) that slot's
        /// occupant. Equal/lower tier never swaps: false,
        /// and occupant names the weapon holding the spot.
        /// Purpose set only, exactly as the plain fits.</summary>
        public static bool CanFitOrHigherTierSwap(string key,
            string weaponId, SlotEnvironment env, int turretSlot,
            out WeaponDef occupant)
        {
            occupant = null;
            WeaponDef def = WeaponCatalogue.Find(weaponId);
            if (def == null
                || !ItemPurposes.WeaponFits(def, env))
            {
                return false;
            }
            SlotProfile profile = VehicleSlots.ForKey(key, env);
            if (def.Role == WeaponRole.Turret)
            {
                if (turretSlot > 0)
                {
                    if (turretSlot > profile.Turret)
                    {
                        return false;
                    }
                    WeaponDef inSlot =
                        FittedTurret(key, turretSlot, env);
                    if (inSlot == null || inSlot.Id == weaponId)
                    {
                        return true;
                    }
                    occupant = inSlot;
                    return IsHigherTier(def, inSlot);
                }
                for (int slot = 1; slot <= profile.Turret; slot++)
                {
                    if (FittedTurret(key, slot, env) == null)
                    {
                        return true;
                    }
                }
                occupant = LowestFittedWeapon(key, def.Role,
                    env, weaponId);
                return occupant != null
                    && IsHigherTier(def, occupant);
            }
            bool primary = def.Role == WeaponRole.Primary;
            int fitted = primary
                ? FittedPrimaryCount(key, env)
                : FittedSecondaryCount(key, env);
            int cap = primary ? profile.Primary : int.MaxValue;
            bool alreadyFitted = primary
                ? FittedPrimaryCopies(key, weaponId, env) > 0
                : FittedSecondaryCopies(key, weaponId, env) > 0;
            if (alreadyFitted || fitted < cap)
            {
                return true;
            }
            occupant = LowestFittedWeapon(key, def.Role, env,
                weaponId);
            return occupant != null
                && IsHigherTier(def, occupant);
        }

        /// <summary>Build #496 (Jesse): buy auto-fit / manual
        /// FIT entry point — fits into an empty slot of its
        /// role when one is open; otherwise, only when
        /// strictly higher tier, swaps out the lowest-tier
        /// fitted weapon of the same role in this set (a
        /// turret FIT 1 / FIT 2 swaps that slot's occupant)
        /// and takes its slot. The displaced weapon stays
        /// owned, i.e. it goes to cargo; displaced names it
        /// (null on an empty-slot fit). Equal/lower tier fits
        /// nothing and displaces nothing. The plain fits stay
        /// empty-slot-only, so auto-equip on switch, presets
        /// and save load never displace anything.</summary>
        public static bool FitOrHigherTierSwap(string key,
            string weaponId, SlotEnvironment env, int turretSlot,
            out WeaponDef displaced)
        {
            displaced = null;
            WeaponDef occupant;
            if (!CanFitOrHigherTierSwap(key, weaponId, env,
                    turretSlot, out occupant))
            {
                displaced = occupant;
                return false;
            }
            WeaponDef def = WeaponCatalogue.Find(weaponId);
            if (occupant == null)
            {
                if (def.Role == WeaponRole.Primary)
                {
                    return FitPrimary(key, weaponId, env);
                }
                if (def.Role == WeaponRole.Secondary)
                {
                    return FitSecondary(key, weaponId, env);
                }
                int cap = VehicleSlots.ForKey(key, env).Turret;
                int first = turretSlot > 0 ? turretSlot : 1;
                int last = turretSlot > 0 ? turretSlot : cap;
                for (int slot = first; slot <= last; slot++)
                {
                    WeaponDef inSlot =
                        FittedTurret(key, slot, env);
                    if (inSlot == null || inSlot.Id == weaponId)
                    {
                        FitTurret(key, slot, weaponId, env);
                        WeaponDef now =
                            FittedTurret(key, slot, env);
                        return now != null && now.Id == weaponId;
                    }
                }
                return false;
            }
            WeaponLoadout loadout = GetLoadout(key, env);
            if (def.Role == WeaponRole.Turret)
            {
                int cap = VehicleSlots.ForKey(key, env).Turret;
                int first = turretSlot > 0 ? turretSlot : 1;
                int last = turretSlot > 0 ? turretSlot : cap;
                for (int slot = first; slot <= last; slot++)
                {
                    WeaponDef inSlot =
                        FittedTurret(key, slot, env);
                    if (inSlot != null
                        && inSlot.Id == occupant.Id)
                    {
                        while (loadout.turrets.Count < slot)
                        {
                            loadout.turrets.Add(null);
                        }
                        loadout.turrets[slot - 1] = weaponId;
                        Version++;
                        EconomyManager.ReleaseLootedCargoCopies(
                            true, weaponId, 1);
                        displaced = occupant;
                        return true;
                    }
                }
                return false;
            }
            List<WeaponSlot> slots = def.Role == WeaponRole.Primary
                ? loadout.primaries : loadout.secondaries;
            if (slots == null)
            {
                return false;
            }
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].id == occupant.Id)
                {
                    int qty = OwnedCount(weaponId);
                    if (qty < 1)
                    {
                        qty = 1;
                    }
                    slots[i] = new WeaponSlot(weaponId, qty);
                    // A swapped-out default secondary hands
                    // the default to its replacement.
                    if (def.Role == WeaponRole.Secondary
                        && loadout.defaultSecondary == occupant.Id)
                    {
                        loadout.defaultSecondary = weaponId;
                    }
                    Version++;
                    EconomyManager.ReleaseAllLootedCargoCopies(
                        true, weaponId);
                    displaced = occupant;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Build #459 (Jesse): unequip ONE fitted
        /// copy of a weapon from one vehicle + set — primary /
        /// secondary slot quantity drops by one (slot removed
        /// at zero, default cleared), a turret slot clears.
        /// True when a copy was fitted there. The Store
        /// unequip-then-sell path rides this.</summary>
        public static bool UnequipOneCopy(string key,
            string weaponId, SlotEnvironment env)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return false;
            }
            WeaponLoadout loadout = GetLoadout(key, env);
            for (int i = 0; i < loadout.primaries.Count; i++)
            {
                if (loadout.primaries[i].id == weaponId)
                {
                    loadout.primaries[i].qty--;
                    if (loadout.primaries[i].qty < 1)
                    {
                        loadout.primaries.RemoveAt(i);
                    }
                    Version++;
                    return true;
                }
            }
            for (int i = 0; i < loadout.secondaries.Count; i++)
            {
                if (loadout.secondaries[i].id == weaponId)
                {
                    loadout.secondaries[i].qty--;
                    if (loadout.secondaries[i].qty < 1)
                    {
                        loadout.secondaries.RemoveAt(i);
                        if (loadout.defaultSecondary == weaponId)
                        {
                            loadout.defaultSecondary = null;
                        }
                    }
                    Version++;
                    return true;
                }
            }
            for (int i = 0; i < loadout.turrets.Count; i++)
            {
                if (loadout.turrets[i] == weaponId)
                {
                    loadout.turrets[i] = null;
                    Version++;
                    return true;
                }
            }
            return false;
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
            // Build #417: every environment set auto-equips.
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                AutoEquipOnSwitchEnv(oldKey, newKey,
                    SlotEnvironments.All[e]);
            }
        }

        private static void AutoEquipOnSwitchEnv(string oldKey,
            string newKey, SlotEnvironment env)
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
            List<string> lastPrimaries = FittedPrimaries(oldKey, env);
            for (int i = 0; i < lastPrimaries.Count; i++)
            {
                if (IsOwned(lastPrimaries[i]))
                {
                    FitPrimary(newKey, lastPrimaries[i], env);
                }
            }
            List<string> lastSecondaries = FittedSecondaries(oldKey, env);
            for (int i = 0; i < lastSecondaries.Count; i++)
            {
                if (IsOwned(lastSecondaries[i]))
                {
                    FitSecondary(newKey, lastSecondaries[i], env);
                }
            }
            // FitTurret REPLACES, so turrets go through the
            // non-replacing helper below.
            List<string> oldTurrets = GetLoadout(oldKey, env).turrets;
            for (int i = 0; i < oldTurrets.Count; i++)
            {
                if (!string.IsNullOrEmpty(oldTurrets[i])
                    && IsOwned(oldTurrets[i]))
                {
                    TryFitTurretWithoutReplacing(newKey, oldTurrets[i], env);
                }
            }
            // (2) Fill the slots left with the highest-tier owned
            // weapons of each role.
            FillRoleFromOwned(newKey, WeaponRole.Primary, env);
            FillRoleFromOwned(newKey, WeaponRole.Secondary, env);
            FillRoleFromOwned(newKey, WeaponRole.Turret, env);
        }

        /// <summary>Fits an owned turret without replacing anything:
        /// skips it when it is already fitted or both slots are
        /// full. Used by the switch auto-equip, where the new
        /// vehicle's fitted turrets are never displaced.</summary>
        private static bool TryFitTurretWithoutReplacing(string key,
            string weaponId, SlotEnvironment env)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return false;
            }
            if (FittedTurretCopies(key, weaponId, env) > 0)
            {
                return false;
            }
            int cap = VehicleSlots.ForKey(key, env).Turret;
            for (int slot = 1; slot <= cap; slot++)
            {
                if (FittedTurret(key, slot, env) == null)
                {
                    FitTurret(key, slot, weaponId, env);
                    return true;
                }
            }
            return false;
        }

        private static void FillRoleFromOwned(string key,
            WeaponRole role, SlotEnvironment env)
        {
            SlotProfile profile = VehicleSlots.ForKey(key, env);
            int capacity = role == WeaponRole.Primary ? profile.Primary
                : role == WeaponRole.Secondary ? int.MaxValue
                : profile.Turret;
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
                if (FittedCount(key, role, env) >= capacity)
                {
                    return;
                }
                if (role == WeaponRole.Primary)
                {
                    if (!FittedPrimaries(key, env).Contains(candidates[i].Id))
                    {
                        FitPrimary(key, candidates[i].Id, env);
                    }
                }
                else if (role == WeaponRole.Secondary)
                {
                    if (!FittedSecondaries(key, env).Contains(candidates[i].Id))
                    {
                        FitSecondary(key, candidates[i].Id, env);
                    }
                }
                else
                {
                    TryFitTurretWithoutReplacing(key, candidates[i].Id, env);
                }
            }
        }

        private static int FittedCount(string key, WeaponRole role,
            SlotEnvironment env)
        {
            if (role == WeaponRole.Primary)
            {
                return FittedPrimaryCount(key, env);
            }
            if (role == WeaponRole.Secondary)
            {
                return FittedSecondaryCount(key, env);
            }
            return FittedTurretCount(key, env);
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

        /// <summary>Build #444 (Jesse): snapshot this vehicle's
        /// fitted weapons in ALL environment sets for an Equip
        /// Preset — the WeaponLoadoutSave shape WriteToSave
        /// writes for one vehicle, legacy fields = active set.</summary>
        public static WeaponLoadoutSave CapturePresetLoadout(
            string key)
        {
            WeaponLoadoutSave saved = new WeaponLoadoutSave();
            saved.vehicleKey = key;
            saved.hasEnvSets = true;
            WeaponLoadout space = GetLoadout(key,
                SlotEnvironment.Space);
            WeaponLoadout ground = GetLoadout(key,
                SlotEnvironment.Ground);
            WeaponLoadout under = GetLoadout(key,
                SlotEnvironment.Underwater);
            WeaponLoadout sky = GetLoadout(key,
                SlotEnvironment.Sky);
            saved.primariesSpace = ExpandSlots(space.primaries);
            saved.primariesGround = ExpandSlots(ground.primaries);
            saved.primariesUnderwater =
                ExpandSlots(under.primaries);
            saved.primariesSky = ExpandSlots(sky.primaries);
            saved.secondariesSpace =
                ExpandSlots(space.secondaries);
            saved.secondariesGround =
                ExpandSlots(ground.secondaries);
            saved.secondariesUnderwater =
                ExpandSlots(under.secondaries);
            saved.secondariesSky =
                ExpandSlots(sky.secondaries);
            saved.turretsSpace = new List<string>(space.turrets);
            saved.turretsGround = new List<string>(ground.turrets);
            saved.turretsUnderwater =
                new List<string>(under.turrets);
            saved.turretsSky = new List<string>(sky.turrets);
            saved.defaultSecondarySpace = space.defaultSecondary;
            saved.defaultSecondaryGround = ground.defaultSecondary;
            saved.defaultSecondaryUnderwater =
                under.defaultSecondary;
            saved.defaultSecondarySky = sky.defaultSecondary;
            saved.stockMissilesUnequippedSpace =
                space.stockMissilesUnequipped;
            saved.stockMissilesUnequippedGround =
                ground.stockMissilesUnequipped;
            saved.stockMissilesUnequippedUnderwater =
                under.stockMissilesUnequipped;
            saved.stockMissilesUnequippedSky =
                sky.stockMissilesUnequipped;
            WeaponLoadout active = GetLoadout(key);
            saved.primaries = ExpandSlots(active.primaries);
            saved.secondaries = ExpandSlots(active.secondaries);
            saved.primary = saved.primaries.Count > 0
                ? saved.primaries[0] : null;
            saved.secondary = saved.secondaries.Count > 0
                ? saved.secondaries[0] : null;
            saved.turrets = new List<string>(active.turrets);
            saved.defaultSecondary = active.defaultSecondary;
            saved.stockMissilesUnequipped =
                active.stockMissilesUnequipped;
            return saved;
        }

        /// <summary>Build #444 (Jesse): apply an Equip Preset's
        /// weapons to this vehicle, replacing every set exactly
        /// as saved — subject to this vehicle's slot caps and
        /// ownership: an unowned / unknown / wrong-role weapon
        /// is skipped, a slot's quantity is capped at the owned
        /// copies, turret slot positions are kept. Nothing is
        /// created. fittedSlots counts fitted slots (turrets
        /// included); skippedCopies counts every copy that
        /// could not be fitted.</summary>
        public static void ApplyPresetLoadout(string key,
            WeaponLoadoutSave saved, out int fittedSlots,
            out int skippedCopies)
        {
            fittedSlots = 0;
            skippedCopies = 0;
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment env = SlotEnvironments.All[e];
                SlotProfile cap = VehicleSlots.ForKey(key, env);
                List<string> primaries = null;
                List<string> secondaries = null;
                List<string> turrets = null;
                string defaultSecondary = null;
                bool stockUnequipped = false;
                if (saved != null && saved.hasEnvSets)
                {
                    if (env == SlotEnvironment.Space)
                    {
                        primaries = saved.primariesSpace;
                        secondaries = saved.secondariesSpace;
                        turrets = saved.turretsSpace;
                        defaultSecondary =
                            saved.defaultSecondarySpace;
                        stockUnequipped =
                            saved.stockMissilesUnequippedSpace;
                    }
                    else if (env == SlotEnvironment.Ground)
                    {
                        primaries = saved.primariesGround;
                        secondaries = saved.secondariesGround;
                        turrets = saved.turretsGround;
                        defaultSecondary =
                            saved.defaultSecondaryGround;
                        stockUnequipped =
                            saved.stockMissilesUnequippedGround;
                    }
                    else if (env == SlotEnvironment.Sky)
                    {
                        primaries = saved.primariesSky;
                        secondaries = saved.secondariesSky;
                        turrets = saved.turretsSky;
                        defaultSecondary =
                            saved.defaultSecondarySky;
                        stockUnequipped =
                            saved.stockMissilesUnequippedSky;
                    }
                    else
                    {
                        primaries = saved.primariesUnderwater;
                        secondaries = saved.secondariesUnderwater;
                        turrets = saved.turretsUnderwater;
                        defaultSecondary =
                            saved.defaultSecondaryUnderwater;
                        stockUnequipped =
                            saved.stockMissilesUnequippedUnderwater;
                    }
                }
                else if (saved != null)
                {
                    primaries = saved.primaries;
                    secondaries = saved.secondaries;
                    turrets = saved.turrets;
                    defaultSecondary = saved.defaultSecondary;
                    stockUnequipped =
                        saved.stockMissilesUnequipped;
                }
                WeaponLoadout loadout = GetLoadout(key, env);
                int fittedHere;
                int skippedHere;
                loadout.primaries = BuildPresetSlots(primaries,
                    WeaponRole.Primary, cap.Primary, env,
                    out fittedHere, out skippedHere);
                fittedSlots += fittedHere;
                skippedCopies += skippedHere;
                loadout.secondaries = BuildPresetSlots(secondaries,
                    WeaponRole.Secondary, int.MaxValue, env,
                    out fittedHere, out skippedHere);
                fittedSlots += fittedHere;
                skippedCopies += skippedHere;
                loadout.turrets = new List<string>();
                if (turrets != null)
                {
                    for (int t = 0; t < turrets.Count; t++)
                    {
                        string id = turrets[t];
                        if (string.IsNullOrEmpty(id))
                        {
                            if (t < cap.Turret)
                            {
                                loadout.turrets.Add(null);
                            }
                            continue;
                        }
                        WeaponDef def = WeaponCatalogue.Find(id);
                        if (t >= cap.Turret || def == null
                            || def.Role != WeaponRole.Turret
                            || OwnedCount(id) < 1
                            // Build #459: wrong purpose set
                            // in a preset is skipped.
                            || !ItemPurposes.WeaponFits(def, env))
                        {
                            skippedCopies++;
                            if (t < cap.Turret)
                            {
                                loadout.turrets.Add(null);
                            }
                            continue;
                        }
                        loadout.turrets.Add(id);
                        fittedSlots++;
                    }
                }
                loadout.defaultSecondary = null;
                if (!string.IsNullOrEmpty(defaultSecondary))
                {
                    for (int s = 0;
                        s < loadout.secondaries.Count; s++)
                    {
                        if (loadout.secondaries[s].id
                            == defaultSecondary)
                        {
                            loadout.defaultSecondary =
                                defaultSecondary;
                        }
                    }
                }
                // Build #451: preset stock missiles land in
                // the Ground set only.
                loadout.stockMissilesUnequipped =
                    env == SlotEnvironment.Ground
                        ? stockUnequipped : true;
            }
            // Build #471 (Jesse): gear the preset just fitted
            // is mounted, not cargo — release recovered
            // copies' tonnage (primaries / secondaries mount
            // every copy; a turret slot mounts one).
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                WeaponLoadout fittedLoadout = GetLoadout(key,
                    SlotEnvironments.All[e]);
                for (int i = 0;
                    i < fittedLoadout.primaries.Count; i++)
                {
                    EconomyManager.ReleaseAllLootedCargoCopies(
                        true, fittedLoadout.primaries[i].id);
                }
                for (int i = 0;
                    i < fittedLoadout.secondaries.Count; i++)
                {
                    EconomyManager.ReleaseAllLootedCargoCopies(
                        true, fittedLoadout.secondaries[i].id);
                }
                for (int i = 0;
                    i < fittedLoadout.turrets.Count; i++)
                {
                    if (!string.IsNullOrEmpty(
                            fittedLoadout.turrets[i]))
                    {
                        EconomyManager.ReleaseLootedCargoCopies(
                            true, fittedLoadout.turrets[i], 1);
                    }
                }
            }
            Version++;
        }

        /// <summary>Build #444: one preset role list (expanded
        /// ids, one per copy) -> fitted slots, first-occurrence
        /// order, quantity capped at owned copies.</summary>
        private static List<WeaponSlot> BuildPresetSlots(
            List<string> expanded, WeaponRole role, int cap,
            SlotEnvironment env,
            out int fittedSlots, out int skippedCopies)
        {
            fittedSlots = 0;
            skippedCopies = 0;
            List<WeaponSlot> slots = new List<WeaponSlot>();
            if (expanded == null)
            {
                return slots;
            }
            List<string> order = new List<string>();
            Dictionary<string, int> counts =
                new Dictionary<string, int>();
            for (int i = 0; i < expanded.Count; i++)
            {
                string id = expanded[i];
                if (string.IsNullOrEmpty(id))
                {
                    continue;
                }
                int n;
                if (!counts.TryGetValue(id, out n))
                {
                    order.Add(id);
                    n = 0;
                }
                counts[id] = n + 1;
            }
            for (int i = 0; i < order.Count; i++)
            {
                string id = order[i];
                int want = counts[id];
                WeaponDef def = WeaponCatalogue.Find(id);
                int owned = OwnedCount(id);
                if (def == null || def.Role != role || owned < 1
                    || slots.Count >= cap
                    // Build #459: wrong purpose set skipped.
                    || !ItemPurposes.WeaponFits(def, env))
                {
                    skippedCopies += want;
                    continue;
                }
                int qty = want < owned ? want : owned;
                skippedCopies += want - qty;
                slots.Add(new WeaponSlot(id, qty));
                fittedSlots++;
            }
            return slots;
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
                    // Build #236: ownership is a COUNT — one list
                    // entry per copy, so duplicates are kept (old
                    // saves carry one entry per id and load as
                    // count 1, as before).
                    if (!string.IsNullOrEmpty(id))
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
                    // Build #417 (Jesse): per-environment sets.
                    // New saves carry hasEnvSets + three list
                    // groups; old saves migrate their single
                    // loadout into ALL THREE sets (deep copies —
                    // secondary ammo then drains per set, the
                    // owned stockpile stays shared). Fitted
                    // items past a smaller set cap load anyway
                    // (grandfathered).
                    for (int e = 0; e < SlotEnvironments.All.Length; e++)
                    {
                        SlotEnvironment env = SlotEnvironments.All[e];
                        WeaponLoadout loadout;
                        if (!saved.hasEnvSets)
                        {
                            loadout = ParseSavedLoadout(
                                saved.primaries, saved.secondaries,
                                saved.turrets, saved.defaultSecondary,
                                saved.primary, saved.secondary,
                                saved.stockMissilesUnequipped, env);
                        }
                        else if (env == SlotEnvironment.Space)
                        {
                            loadout = ParseSavedLoadout(
                                saved.primariesSpace,
                                saved.secondariesSpace,
                                saved.turretsSpace,
                                saved.defaultSecondarySpace, null, null,
                                saved.stockMissilesUnequippedSpace,
                                env);
                        }
                        else if (env == SlotEnvironment.Ground)
                        {
                            loadout = ParseSavedLoadout(
                                saved.primariesGround,
                                saved.secondariesGround,
                                saved.turretsGround,
                                saved.defaultSecondaryGround, null, null,
                                saved.stockMissilesUnequippedGround,
                                env);
                        }
                        else if (env == SlotEnvironment.Sky)
                        {
                            loadout = ParseSavedLoadout(
                                saved.primariesSky,
                                saved.secondariesSky,
                                saved.turretsSky,
                                saved.defaultSecondarySky, null, null,
                                saved.stockMissilesUnequippedSky,
                                env);
                        }
                        else
                        {
                            loadout = ParseSavedLoadout(
                                saved.primariesUnderwater,
                                saved.secondariesUnderwater,
                                saved.turretsUnderwater,
                                saved.defaultSecondaryUnderwater,
                                null, null,
                                saved.stockMissilesUnequippedUnderwater,
                                env);
                        }
                        loadouts[EnvKey(saved.vehicleKey, env)] = loadout;
                    }
                }
            }
            Version++;
        }

        /// <summary>One saved set -> runtime loadout (the
        /// pre-#417 LoadFromSave body): expanded lists collapse
        /// into slot quantities; legacy single fields migrate
        /// into slot 0; every saved turret loads.</summary>
        private static WeaponLoadout ParseSavedLoadout(
            List<string> primaries, List<string> secondaries,
            List<string> turrets, string defaultSecondary,
            string legacyPrimary, string legacySecondary,
            bool stockMissilesUnequipped, SlotEnvironment env)
        {
            WeaponLoadout loadout = new WeaponLoadout();
            if (primaries != null && primaries.Count > 0)
            {
                for (int j = 0; j < primaries.Count; j++)
                {
                    // Build #459 (Jesse): a weapon fitted in
                    // the wrong purpose set loads UNEQUIPPED
                    // (still owned — it sits in cargo, refit
                    // it in its own set). Nothing is lost.
                    if (!string.IsNullOrEmpty(primaries[j])
                        && ItemPurposes.WeaponFits(
                            WeaponCatalogue.Find(primaries[j]),
                            env))
                    {
                        AddLoadedCopy(loadout.primaries,
                            primaries[j], MaxPrimarySlots);
                    }
                }
            }
            else if (!string.IsNullOrEmpty(legacyPrimary)
                && ItemPurposes.WeaponFits(
                    WeaponCatalogue.Find(legacyPrimary), env))
            {
                loadout.primaries.Add(new WeaponSlot(legacyPrimary, 1));
            }
            if (secondaries != null && secondaries.Count > 0)
            {
                for (int j = 0; j < secondaries.Count; j++)
                {
                    if (!string.IsNullOrEmpty(secondaries[j])
                        && ItemPurposes.WeaponFits(
                            WeaponCatalogue.Find(secondaries[j]),
                            env))
                    {
                        AddLoadedCopy(loadout.secondaries,
                            secondaries[j], MaxSecondarySlots);
                    }
                }
            }
            else if (!string.IsNullOrEmpty(legacySecondary)
                && ItemPurposes.WeaponFits(
                    WeaponCatalogue.Find(legacySecondary), env))
            {
                loadout.secondaries.Add(
                    new WeaponSlot(legacySecondary, 1));
            }
            if (turrets != null)
            {
                for (int j = 0; j < turrets.Count
                    && j < MaxTurretSlots; j++)
                {
                    // Build #459: wrong-set turret loads as
                    // an empty slot (still owned).
                    loadout.turrets.Add(
                        !string.IsNullOrEmpty(turrets[j])
                        && ItemPurposes.WeaponFits(
                            WeaponCatalogue.Find(turrets[j]), env)
                            ? turrets[j] : null);
                }
            }
            loadout.defaultSecondary =
                !string.IsNullOrEmpty(defaultSecondary)
                && ItemPurposes.WeaponFits(
                    WeaponCatalogue.Find(defaultSecondary), env)
                    ? defaultSecondary : null;
            // Build #443: absent in old saves = false = stock
            // missiles equipped, exactly as before.
            loadout.stockMissilesUnequipped =
                stockMissilesUnequipped;
            return loadout;
        }

        /// <summary>Collapse helper for LoadFromSave (build #236):
        /// one loaded copy goes into its id's slot (new slot at the
        /// cap when the id has none yet, quantity 1). A #232 save
        /// with the same id in three slots becomes one slot with
        /// quantity 3; ids past the slot cap are dropped, as
        /// before.</summary>
        private static void AddLoadedCopy(List<WeaponSlot> slots, string id, int maxSlots)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].id == id)
                {
                    slots[i].qty++;
                    return;
                }
            }
            if (slots.Count < maxSlots)
            {
                slots.Add(new WeaponSlot(id, 1));
            }
        }

        public static void WriteToSave(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            data.ownedWeaponIds = new List<string>(owned);
            data.weaponLoadouts = new List<WeaponLoadoutSave>();
            List<string> vehicleKeys = new List<string>();
            foreach (KeyValuePair<string, WeaponLoadout> pair in loadouts)
            {
                string vehicleKey = pair.Key;
                int bar = vehicleKey.LastIndexOf('|');
                if (bar > 0) vehicleKey = vehicleKey.Substring(0, bar);
                if (!vehicleKeys.Contains(vehicleKey))
                {
                    vehicleKeys.Add(vehicleKey);
                }
            }
            for (int i = 0; i < vehicleKeys.Count; i++)
            {
                string key = vehicleKeys[i];
                WeaponLoadoutSave saved = new WeaponLoadoutSave();
                saved.vehicleKey = key;
                saved.hasEnvSets = true;
                WeaponLoadout space = GetLoadout(key, SlotEnvironment.Space);
                WeaponLoadout ground = GetLoadout(key, SlotEnvironment.Ground);
                WeaponLoadout under =
                    GetLoadout(key, SlotEnvironment.Underwater);
                WeaponLoadout sky =
                    GetLoadout(key, SlotEnvironment.Sky);
                saved.primariesSpace = ExpandSlots(space.primaries);
                saved.primariesGround = ExpandSlots(ground.primaries);
                saved.primariesUnderwater = ExpandSlots(under.primaries);
                saved.primariesSky = ExpandSlots(sky.primaries);
                saved.secondariesSpace = ExpandSlots(space.secondaries);
                saved.secondariesGround = ExpandSlots(ground.secondaries);
                saved.secondariesUnderwater =
                    ExpandSlots(under.secondaries);
                saved.secondariesSky =
                    ExpandSlots(sky.secondaries);
                saved.turretsSpace = new List<string>(space.turrets);
                saved.turretsGround = new List<string>(ground.turrets);
                saved.turretsUnderwater = new List<string>(under.turrets);
                saved.turretsSky = new List<string>(sky.turrets);
                saved.defaultSecondarySpace = space.defaultSecondary;
                saved.defaultSecondaryGround = ground.defaultSecondary;
                saved.defaultSecondaryUnderwater = under.defaultSecondary;
                saved.defaultSecondarySky = sky.defaultSecondary;
                saved.stockMissilesUnequippedSpace =
                    space.stockMissilesUnequipped;
                saved.stockMissilesUnequippedGround =
                    ground.stockMissilesUnequipped;
                saved.stockMissilesUnequippedUnderwater =
                    under.stockMissilesUnequipped;
                saved.stockMissilesUnequippedSky =
                    sky.stockMissilesUnequipped;
                // Legacy fields: the active set, for old readers.
                WeaponLoadout active = GetLoadout(key);
                saved.primaries = ExpandSlots(active.primaries);
                saved.secondaries = ExpandSlots(active.secondaries);
                saved.primary = saved.primaries.Count > 0
                    ? saved.primaries[0] : null;
                saved.secondary = saved.secondaries.Count > 0
                    ? saved.secondaries[0] : null;
                saved.turrets = new List<string>(active.turrets);
                while (saved.turrets.Count < 2)
                {
                    saved.turrets.Add(null);
                }
                saved.defaultSecondary = active.defaultSecondary;
                saved.stockMissilesUnequipped =
                    active.stockMissilesUnequipped;
                data.weaponLoadouts.Add(saved);
            }
        }

        /// <summary>Expands slots back to the save's expanded list
        /// (build #236): each slot contributes its id once per
        /// quantity, in slot order.</summary>
        private static List<string> ExpandSlots(List<WeaponSlot> slots)
        {
            List<string> expanded = new List<string>();
            if (slots == null)
            {
                return expanded;
            }
            for (int i = 0; i < slots.Count; i++)
            {
                for (int q = 0; q < slots[i].qty; q++)
                {
                    expanded.Add(slots[i].id);
                }
            }
            return expanded;
        }
    }

    /// <summary>One fitted slot (build #236, GoF2 slot-quantity
    /// model): a weapon id + its QUANTITY. A primary slot's
    /// quantity is how many of that gun are mounted (all fire per
    /// pull); a secondary slot's quantity is its ammo (one per
    /// launch). Quantity is always >= 1 while the slot exists.</summary>
    public class WeaponSlot
    {
        public string id;
        public int qty;

        public WeaponSlot(string id, int qty)
        {
            this.id = id;
            this.qty = qty < 1 ? 1 : qty;
        }
    }

    /// <summary>Runtime fitted-weapon state for one vehicle: up to
    /// 10 primary slots, 4 secondary slots, 2 turrets
    /// (WeaponLoadoutStore caps, 2026-11-30). Build #232 (Jesse,
    /// 2026-12-07): EVERY fitted primary fires and EVERY fitted
    /// secondary launches — the volley is the expanded list, not
    /// slot 0 plus spares. Build #236 (Jesse, 2026-12-07): each
    /// list holds one WeaponSlot per weapon id (quantity in the
    /// slot); the same id never appears twice in a list.</summary>
    public class WeaponLoadout
    {
        public List<WeaponSlot> primaries = new List<WeaponSlot>();
        public List<WeaponSlot> secondaries = new List<WeaponSlot>();
        // Build #416: turrets are a list (per-vehicle count; the
        // boss ship holds every turret). Slot 1/2 accessors keep
        // the old call sites working.
        public List<string> turrets = new List<string>();
        public string turretSlot1
        {
            get { return turrets.Count > 0 ? turrets[0] : null; }
            set
            {
                while (turrets.Count < 1) turrets.Add(null);
                turrets[0] = value;
            }
        }
        public string turretSlot2
        {
            get { return turrets.Count > 1 ? turrets[1] : null; }
            set
            {
                while (turrets.Count < 2) turrets.Add(null);
                turrets[1] = value;
            }
        }
        // Build #239 (Jesse, 2026-12-07): the per-vehicle DEFAULT
        // secondary id — the fitted secondary the missile cycle
        // starts at. Null = none set (first fitted is the
        // default). Validated on read: an id that is no longer
        // fitted is ignored (GetDefaultSecondary).
        public string defaultSecondary;
        // Build #443 (Jesse): true = the stock missiles (the
        // fallback secondary when nothing is fitted) are
        // unequipped on this vehicle + set, so the MISSILE tap
        // fires nothing until a secondary is fitted or the
        // stock missiles are re-equipped in the hangar.
        public bool stockMissilesUnequipped;
    }
}
