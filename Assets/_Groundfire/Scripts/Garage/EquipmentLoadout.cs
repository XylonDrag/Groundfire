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
    /// stack here too. Build #496 (Jesse): a strictly higher-tier item
    /// of the same (non-stacking) category swaps the fitted one out to
    /// cargo on buy / manual FIT (FitOrHigherTierSwap); an equal/lower
    /// item never displaces — unequip first. Plain Fit stays
    /// empty-spot-only (auto-equip / presets / save load).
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
        /// which stack): 24 categories exist (22 + AntiCollision,
        /// build #45, + LavaShield, build #185), so 20 fitted items is reachable without
        /// changing the category rule — and a same-category
        /// replacement never grows the list, so it is always allowed
        /// even at the cap.</summary>
        // Build #416 (Jesse): storage maximum only — per-vehicle
        // caps come from VehicleSlots (boss: every equipment
        // item, category rule lifted via EquipAll).
        public const int MaxEquipmentSlots = 512;

        private static readonly List<string> owned = new List<string>();
        private static readonly Dictionary<string, List<string>> fittedByKey =
            new Dictionary<string, List<string>>();
        // Build #506 (perf): shared empty + cached keys so
        // per-frame equipment reads allocate nothing.
        private static readonly List<string> EmptyFitted =
            new List<string>();
        private static string cachedCurrentKey;
        private static VehicleId cachedCurrentVehicle;
        private static string cachedCurrentModId;
        private static bool cachedCurrentKeyReady;
        private static string cachedEnvKeyInput;
        private static SlotEnvironment cachedEnvKeyEnv;
        private static string cachedEnvKey;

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
            string modId = ModManager.SelectedModId;
            if (cachedCurrentKeyReady
                && cachedCurrentVehicle == gm.CurrentVehicle
                && cachedCurrentModId == modId)
            {
                return cachedCurrentKey;
            }
            cachedCurrentVehicle = gm.CurrentVehicle;
            cachedCurrentModId = modId;
            cachedCurrentKey = !string.IsNullOrEmpty(modId)
                ? "mod:" + modId
                : gm.CurrentVehicle.ToString();
            cachedCurrentKeyReady = true;
            return cachedCurrentKey;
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
            return FittedIds(key, SlotEnvironments.Current);
        }

        public static List<string> FittedIds(string key,
            SlotEnvironment env)
        {
            List<string> fitted;
            if (!fittedByKey.TryGetValue(EnvKey(key, env), out fitted)
                || fitted == null)
            {
                return new List<string>();
            }
            return new List<string>(fitted);
        }

        /// <summary>Build #506 (perf): no-copy fitted view for
        /// read-only per-frame callers. Callers must not mutate
        /// the returned list.</summary>
        public static List<string> FittedIdsView(string key,
            SlotEnvironment env)
        {
            List<string> fitted;
            return fittedByKey.TryGetValue(EnvKey(key, env), out fitted)
                && fitted != null ? fitted : EmptyFitted;
        }

        public static List<string> FittedIdsView(string key)
        {
            return FittedIdsView(key, SlotEnvironments.Current);
        }

        /// <summary>Build #506 (perf): first fitted def of a
        /// category without allocating a result list.</summary>
        public static EquipmentDef FirstFittedOfCategory(
            string key, EquipmentCategory category,
            SlotEnvironment env)
        {
            List<string> fitted = FittedIdsView(key, env);
            for (int i = 0; i < fitted.Count; i++)
            {
                EquipmentDef def = EquipmentCatalogue.Find(fitted[i]);
                if (def != null && def.Category == category)
                {
                    return def;
                }
            }
            return null;
        }

        /// <summary>Fitted defs of one category for a key (usually 0 or 1;
        /// more for the stacking categories).</summary>
        public static List<EquipmentDef> FittedOfCategory(string key, EquipmentCategory category)
        {
            return FittedOfCategory(key, category,
                SlotEnvironments.Current);
        }

        public static List<EquipmentDef> FittedOfCategory(string key,
            EquipmentCategory category, SlotEnvironment env)
        {
            List<EquipmentDef> result = new List<EquipmentDef>();
            List<string> fitted = FittedIdsView(key, env);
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
            return IsFitted(key, equipmentId,
                SlotEnvironments.Current);
        }

        public static bool IsFitted(string key, string equipmentId,
            SlotEnvironment env)
        {
            return !string.IsNullOrEmpty(equipmentId)
                && FittedIdsView(key, env).Contains(equipmentId);
        }

        /// <summary>Build #428 (Jesse): one-per-category
        /// equipment is present in only ONE environment slot
        /// set — a Khador Drive fitted in Space must not also
        /// sit in Ground or Underwater. Compressor / Cabin
        /// stack (GoF2), so they are exempt; the EquipAll boss
        /// ship equips everything in every set (prior rule),
        /// also exempt. Fitting a unique category in one set
        /// MOVES it: the same-category item leaves the other
        /// sets (it stays owned).</summary>
        public static bool CategoryUniqueAcrossEnvironments(
            EquipmentCategory category)
        {
            return category != EquipmentCategory.Compressor
                && category != EquipmentCategory.Cabin;
        }

        /// <summary>Build #428: true when a unique category is
        /// fitted in a DIFFERENT environment set of this
        /// vehicle; names that set and item (for the hangar
        /// message). False for stacking categories.</summary>
        public static bool CategoryFittedInOtherEnvironment(
            string key, EquipmentCategory category,
            SlotEnvironment env, out SlotEnvironment otherEnv,
            out EquipmentDef otherDef)
        {
            otherEnv = env;
            otherDef = null;
            if (!CategoryUniqueAcrossEnvironments(category))
            {
                return false;
            }
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment candidate = SlotEnvironments.All[e];
                if (candidate == env)
                {
                    continue;
                }
                List<EquipmentDef> fitted =
                    FittedOfCategory(key, category, candidate);
                if (fitted.Count > 0)
                {
                    otherEnv = candidate;
                    otherDef = fitted[0];
                    return true;
                }
            }
            return false;
        }

        public static bool IsOwned(string equipmentId)
        {
            return !string.IsNullOrEmpty(equipmentId) && owned.Contains(equipmentId);
        }

        /// <summary>How many copies of one equipment id are owned
        /// (build #236, Jesse: own multiple copies — ownership is
        /// a COUNT per id, stored as one list entry per copy. Old
        /// saves carry one entry per id, so they load as count 1.)</summary>
        public static int OwnedCount(string equipmentId)
        {
            if (string.IsNullOrEmpty(equipmentId))
            {
                return 0;
            }
            int count = 0;
            for (int i = 0; i < owned.Count; i++)
            {
                if (owned[i] == equipmentId)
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
        public static bool Own(string equipmentId)
        {
            if (string.IsNullOrEmpty(equipmentId))
            {
                return false;
            }
            owned.Add(equipmentId);
            Version++;
            return true;
        }

        /// <summary>Build #437 (Jesse): sell unequipped
        /// equipment — removes up to count owned copies of one
        /// id and returns how many were removed. The caller
        /// caps count at the unequipped (spare) copies
        /// (KaamoClubStorage.SpareEquipmentCount), so a fitted
        /// copy is never removed from under a ship; fitted
        /// lists are not touched here at all.</summary>
        public static int RemoveOwnedCopies(string equipmentId,
            int count)
        {
            if (string.IsNullOrEmpty(equipmentId) || count <= 0)
            {
                return 0;
            }
            int removed = 0;
            while (removed < count && owned.Remove(equipmentId))
            {
                removed++;
            }
            if (removed > 0)
            {
                Version++;
                // Build #471 (Jesse): a sold tractor-recovered
                // copy frees its cargo tonnage.
                EconomyManager.ReleaseLootedCargoCopies(
                    false, equipmentId, removed);
            }
            return removed;
        }

        /// <summary>True when Fit(key, id) would succeed.
        /// Build #487 (Jesse): NO item swapping in Fit itself —
        /// a plain fit only ever fills an EMPTY spot (build
        /// #496: the one exception is the explicit
        /// FitOrHigherTierSwap below, used only by buy
        /// auto-fit and manual FIT; auto-equip, presets and
        /// save load keep this no-swap rule exactly).
        /// A non-stacking category
        /// already fitted on this vehicle (this set, or any
        /// other set — unique categories live in one set only)
        /// blocks the fit until that item is unequipped, even
        /// at the slot cap and even for a higher-tier item.
        /// The same id fitted in THIS set may add another copy
        /// into a free slot (build #236); the same id fitted in
        /// another set blocks (unequip it there to move it).
        /// Stacking Compressor / Cabin and EquipAll vehicles
        /// displace nothing, so they only need a free slot.</summary>
        public static bool CanFit(string key, string equipmentId)
        {
            return CanFit(key, equipmentId,
                SlotEnvironments.Current);
        }

        public static bool CanFit(string key, string equipmentId,
            SlotEnvironment env)
        {
            EquipmentDef def = EquipmentCatalogue.Find(equipmentId);
            if (def == null)
            {
                return false;
            }
            // Build #451 (Jesse): new GroundFire equipment
            // fits ONLY in its own set (ground/sky = Ground,
            // space = Space, underwater = Underwater).
            SlotEnvironment requiredEnv;
            if (EquipmentCatalogue.RequiredSlotEnvironment(
                    def, out requiredEnv)
                && env != requiredEnv)
            {
                return false;
            }
            List<string> fitted = FittedIds(key, env);
            if (fitted.Count >= VehicleSlots.ForKey(key, env).Equipment)
            {
                return false;
            }
            if (VehicleSlots.ForKey(key, env).EquipAll
                || def.Category == EquipmentCategory.Compressor
                || def.Category == EquipmentCategory.Cabin)
            {
                return true;
            }
            // Build #487: category spot must be empty — a
            // different item of the category in this set, or
            // any item of the category in another set, blocks
            // the fit. Nothing is ever swapped out.
            for (int i = 0; i < fitted.Count; i++)
            {
                EquipmentDef old = EquipmentCatalogue.Find(fitted[i]);
                if (old != null && old.Category == def.Category
                    && old.Id != equipmentId)
                {
                    return false;
                }
            }
            SlotEnvironment otherEnv;
            EquipmentDef otherDef;
            if (CategoryFittedInOtherEnvironment(key,
                    def.Category, env, out otherEnv, out otherDef))
            {
                return false;
            }
            return true;
        }

        /// <summary>Equips an owned item on a vehicle into an
        /// EMPTY spot only (build #487, Jesse: no item swapping
        /// in the plain fit — a fitted item must be unequipped
        /// before a different one can take its category spot;
        /// CanFit refuses otherwise. Build #496: buy / manual
        /// FIT use FitOrHigherTierSwap for the higher-tier
        /// exception). Compressor and Cabin stack (GoF2).
        /// Build #236 (Jesse: fit multiples of equipment too): the
        /// same item id may now be fitted more than once — each
        /// Fit adds another copy to the fitted list (the
        /// replacement step skips the item itself, so a second
        /// copy does not evict the first). Fitting does not
        /// consume copies: one owned copy fits many slots, and
        /// the copies are a stockpile. Effects sum over the
        /// fitted list (EquipmentEffects.ForVehicle), so two
        /// copies of one item double its bonus — except
        /// AntiCollision (highest tier wins) and Lava Shield
        /// (a bool). Returns false when the slot cap or an
        /// occupied category spot blocks the fit (the caller
        /// reports it).</summary>
        public static bool Fit(string key, string equipmentId)
        {
            return Fit(key, equipmentId, SlotEnvironments.Current);
        }

        public static bool Fit(string key, string equipmentId,
            SlotEnvironment env)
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
            if (!CanFit(key, equipmentId, env))
            {
                return false;
            }
            List<string> fitted;
            if (!fittedByKey.TryGetValue(EnvKey(key, env), out fitted)
                || fitted == null)
            {
                fitted = new List<string>();
                fittedByKey[EnvKey(key, env)] = fitted;
            }
            fitted.Add(equipmentId);
            Version++;
            // Build #471 (Jesse): fitted equipment is mounted,
            // not cargo — one recovered copy's tonnage frees.
            EconomyManager.ReleaseLootedCargoCopies(
                false, equipmentId, 1);
            return true;
        }

        /// <summary>Build #496 (Jesse, latest word superseding
        /// build #487's no-swap rule for higher tiers only):
        /// strictly higher tier — the build #485 ranking,
        /// restored. Same order as CompareTier (primary stat,
        /// then EffectValue2, then Price, then catalogue
        /// index; harpoons inverted) but the id tiebreak does
        /// not count, so an equal-tier item never swaps out
        /// the fitted one. Only meaningful within one
        /// category.</summary>
        public static bool IsHigherTier(EquipmentDef a, EquipmentDef b)
        {
            if (a == null || b == null || a.Id == b.Id) return false;
            if (a.Category == EquipmentCategory.Harpoon)
            {
                if (a.EffectValue2 != b.EffectValue2) return a.EffectValue2 > b.EffectValue2;
                if (a.EffectValue != b.EffectValue) return a.EffectValue < b.EffectValue;
            }
            else
            {
                if (a.EffectValue != b.EffectValue) return a.EffectValue > b.EffectValue;
                if (a.EffectValue2 != b.EffectValue2) return a.EffectValue2 > b.EffectValue2;
            }
            if (a.Price != b.Price) return a.Price > b.Price;
            return a.Gof2Index > b.Gof2Index;
        }

        /// <summary>Build #496 (Jesse): true when the item can
        /// fit into env either into an empty category spot
        /// (CanFit, displaced = null) or by swapping out the
        /// fitted same-category item(s) — only when the new
        /// item is STRICTLY higher tier than every different
        /// item of that category fitted on this vehicle (any
        /// set; a unique category lives in one set only).
        /// Equal/lower tier never swaps: false, and occupant
        /// names the fitted item holding the spot. Stacking
        /// Compressor / Cabin and EquipAll vehicles never
        /// swap (they displace nothing — empty slot or
        /// cargo). The swap needs room in env: a free slot,
        /// or an occupant in env itself whose removal frees
        /// one (a swap never grows env past its cap).</summary>
        public static bool CanFitOrHigherTierSwap(string key,
            string equipmentId, SlotEnvironment env,
            out EquipmentDef occupant)
        {
            occupant = null;
            EquipmentDef def = EquipmentCatalogue.Find(equipmentId);
            if (def == null)
            {
                return false;
            }
            if (CanFit(key, equipmentId, env))
            {
                return true;
            }
            if (VehicleSlots.ForKey(key, env).EquipAll
                || def.Category == EquipmentCategory.Compressor
                || def.Category == EquipmentCategory.Cabin)
            {
                return false;
            }
            // Purpose set only, exactly as CanFit.
            SlotEnvironment requiredEnv;
            if (EquipmentCatalogue.RequiredSlotEnvironment(
                    def, out requiredEnv)
                && env != requiredEnv)
            {
                return false;
            }
            bool occupantInEnv = false;
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                List<EquipmentDef> same = FittedOfCategory(
                    key, def.Category, SlotEnvironments.All[e]);
                for (int i = 0; i < same.Count; i++)
                {
                    if (same[i].Id == equipmentId)
                    {
                        // Same id fitted in another set blocks
                        // (unequip there to move it) — a swap
                        // never moves the item itself. Same id
                        // in THIS set is fine (another copy).
                        if (SlotEnvironments.All[e] != env)
                        {
                            occupant = same[i];
                            return false;
                        }
                        continue;
                    }
                    if (occupant == null)
                    {
                        occupant = same[i];
                    }
                    if (SlotEnvironments.All[e] == env)
                    {
                        occupantInEnv = true;
                    }
                    if (!IsHigherTier(def, same[i]))
                    {
                        occupant = same[i];
                        return false;
                    }
                }
            }
            if (occupant == null)
            {
                // No category occupant at all — CanFit failed
                // on the slot cap, and there is nothing of
                // this category to swap out.
                return false;
            }
            if (!occupantInEnv
                && FittedIds(key, env).Count
                    >= VehicleSlots.ForKey(key, env).Equipment)
            {
                return false;
            }
            return true;
        }

        /// <summary>Build #496 (Jesse): buy auto-fit / manual
        /// FIT entry point — fits into an empty category spot
        /// when one is open; otherwise, only when strictly
        /// higher tier than the fitted same-category item(s),
        /// swaps them out (they stay owned, i.e. they go to
        /// cargo) and fits in their place. displaced names
        /// the first swapped-out item (null on an empty-spot
        /// fit); displacedCount counts every fitted copy
        /// removed. Equal/lower tier fits nothing and
        /// displaces nothing. Plain Fit / CanFit stay
        /// empty-spot-only, so auto-equip on switch, presets
        /// and save load never displace anything.</summary>
        public static bool FitOrHigherTierSwap(string key,
            string equipmentId, SlotEnvironment env,
            out EquipmentDef displaced, out int displacedCount)
        {
            displaced = null;
            displacedCount = 0;
            EquipmentDef occupant;
            if (!CanFitOrHigherTierSwap(key, equipmentId, env,
                    out occupant))
            {
                displaced = occupant;
                return false;
            }
            if (occupant == null)
            {
                return Fit(key, equipmentId, env);
            }
            EquipmentDef def = EquipmentCatalogue.Find(equipmentId);
            // Remove every different item of the category, in
            // every set (all verified lower tier above),
            // remembering them so a failed fit restores the
            // exact loadout instead of losing fitted gear.
            List<SlotEnvironment> removedEnvs =
                new List<SlotEnvironment>();
            List<string> removedIds = new List<string>();
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment other = SlotEnvironments.All[e];
                List<string> fitted;
                if (!fittedByKey.TryGetValue(EnvKey(key, other),
                        out fitted) || fitted == null)
                {
                    continue;
                }
                for (int i = fitted.Count - 1; i >= 0; i--)
                {
                    EquipmentDef old =
                        EquipmentCatalogue.Find(fitted[i]);
                    if (old != null && old.Category == def.Category
                        && old.Id != equipmentId)
                    {
                        removedEnvs.Add(other);
                        removedIds.Add(fitted[i]);
                        fitted.RemoveAt(i);
                    }
                }
            }
            if (Fit(key, equipmentId, env))
            {
                displaced = occupant;
                displacedCount = removedIds.Count;
                return true;
            }
            for (int i = 0; i < removedIds.Count; i++)
            {
                List<string> fitted;
                if (fittedByKey.TryGetValue(
                        EnvKey(key, removedEnvs[i]), out fitted)
                    && fitted != null)
                {
                    fitted.Add(removedIds[i]);
                }
            }
            Version++;
            return false;
        }

        /// <summary>Auto-equip on vehicle switch (2026-12-02, Jesse:
        /// "when the user switches vehicles all equipment should
        /// auto equip to the new vehicle" — build #25).
        ///
        /// Order: (1) the loadout from the last vehicle first, in
        /// slot order; (2) then the highest-tier owned items into
        /// any additional slots available. The pool is everything
        /// owned. The new vehicle's already-fitted items are kept
        /// as they are — a transferred item is skipped when its
        /// category is already filled there (non-stacking
        /// categories only; Compressor / Cabin stack). The transfer
        /// COPIES ids: the old vehicle keeps its fitted list (the
        /// same item may be fitted on several vehicles); nothing
        /// is moved or removed from the old vehicle. The 20-slot
        /// cap stands; a fit that would pass it is skipped.
        ///
        /// "Highest tier" ordering (deterministic, from the
        /// catalogue data — NOT pure price: GoF1 rows carry
        /// verbatim buy prices and Deep rows carry mid prices, so
        /// price alone would pick a 10 s cloak over a 20 s one and
        /// an 80-cap GoF1 shield over a 220-cap GoF2 shield):
        /// within a category the strongest primary stat wins
        /// (EffectValue — capacity, %, handling, duration, range;
        /// harpoons rank by paralysis first, tolerance second),
        /// then EffectValue2, then Price, then catalogue index,
        /// then id. Categories with no stat at all (EffectValue 0
        /// throughout — tractor beams, cabins, signatures …) rank
        /// by price alone, which is their tier ladder. Stacking
        /// categories (Compressor / Cabin) fit every owned item,
        /// best first, until the cap; every other category fits
        /// only its single best owned item.</summary>
        public static void AutoEquipOnSwitch(string oldKey, string newKey)
        {
            // Build #417: every environment set auto-equips —
            // Space, Ground and Underwater alike.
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
            List<string> lastLoadout = FittedIds(oldKey, env);
            for (int i = 0; i < lastLoadout.Count; i++)
            {
                string id = lastLoadout[i];
                if (!IsOwned(id))
                {
                    continue;
                }
                TryFitWithoutReplacing(newKey, id, env);
            }
            // Build #416: the boss ship equips EVERYTHING owned.
            if (VehicleSlots.ForKey(newKey, env).EquipAll)
            {
                for (int i = 0; i < owned.Count; i++)
                {
                    TryFitWithoutReplacing(newKey, owned[i], env);
                }
                return;
            }
            // (2) Fill the slots left with the highest-tier owned items.
            if (FittedIds(newKey, env).Count >= VehicleSlots.ForKey(newKey, env).Equipment)
            {
                return;
            }
            EquipmentCategory[] categories = (EquipmentCategory[])System.Enum.GetValues(
                typeof(EquipmentCategory));
            for (int c = 0; c < categories.Length; c++)
            {
                EquipmentCategory category = categories[c];
                List<string> nowFitted = FittedIds(newKey, env);
                if (nowFitted.Count >= VehicleSlots.ForKey(newKey, env).Equipment)
                {
                    return;
                }
                bool stacking = category == EquipmentCategory.Compressor
                    || category == EquipmentCategory.Cabin;
                if (!stacking)
                {
                    bool filled = false;
                    for (int i = 0; i < nowFitted.Count; i++)
                    {
                        EquipmentDef f = EquipmentCatalogue.Find(nowFitted[i]);
                        if (f != null && f.Category == category)
                        {
                            filled = true;
                            break;
                        }
                    }
                    if (filled)
                    {
                        continue;
                    }
                }
                List<EquipmentDef> candidates = new List<EquipmentDef>();
                for (int i = 0; i < owned.Count; i++)
                {
                    EquipmentDef def = EquipmentCatalogue.Find(owned[i]);
                    if (def == null || def.Category != category)
                    {
                        continue;
                    }
                    if (nowFitted.Contains(def.Id))
                    {
                        continue;
                    }
                    // Build #236: ownership is a COUNT, so the
                    // same id can appear twice in owned — the
                    // candidates stay distinct, or the duplicate
                    // would fail TryFitWithoutReplacing ("already
                    // fitted") and break this loop before the
                    // later items.
                    bool alreadyCandidate = false;
                    for (int k = 0; k < candidates.Count; k++)
                    {
                        if (candidates[k].Id == def.Id)
                        {
                            alreadyCandidate = true;
                            break;
                        }
                    }
                    if (alreadyCandidate)
                    {
                        continue;
                    }
                    candidates.Add(def);
                }
                candidates.Sort(CompareTier);
                for (int i = 0; i < candidates.Count; i++)
                {
                    // One per category (stacking categories fit the
                    // whole owned ladder, best first, until the cap).
                    if (!stacking && i > 0)
                    {
                        break;
                    }
                    if (!TryFitWithoutReplacing(newKey, candidates[i].Id, env))
                    {
                        break;
                    }
                    if (FittedIds(newKey, env).Count >= VehicleSlots.ForKey(newKey, env).Equipment)
                    {
                        return;
                    }
                }
            }
        }

        /// <summary>Fits an owned item without replacing anything:
        /// skips it when it is already fitted, when the 20-slot cap
        /// is reached, or (non-stacking categories only) when the
        /// category is already filled on the vehicle. Used by the
        /// switch auto-equip, where the new vehicle's fitted items
        /// are never displaced.</summary>
        private static bool TryFitWithoutReplacing(string key,
            string equipmentId, SlotEnvironment env)
        {
            EquipmentDef def = EquipmentCatalogue.Find(equipmentId);
            if (def == null)
            {
                return false;
            }
            List<string> fitted = FittedIds(key, env);
            if (fitted.Contains(equipmentId))
            {
                return false;
            }
            if (fitted.Count >= VehicleSlots.ForKey(key, env).Equipment)
            {
                return false;
            }
            if (!VehicleSlots.ForKey(key, env).EquipAll
                && def.Category != EquipmentCategory.Compressor
                && def.Category != EquipmentCategory.Cabin)
            {
                for (int i = 0; i < fitted.Count; i++)
                {
                    EquipmentDef old = EquipmentCatalogue.Find(fitted[i]);
                    if (old != null && old.Category == def.Category)
                    {
                        return false;
                    }
                }
                // Build #428 (Jesse): already fitted in another
                // environment set — auto-equip must not copy it
                // into this one (Space fills first).
                SlotEnvironment otherEnv;
                EquipmentDef otherDef;
                if (CategoryFittedInOtherEnvironment(key,
                        def.Category, env, out otherEnv,
                        out otherDef))
                {
                    return false;
                }
            }
            return Fit(key, equipmentId, env);
        }

        /// <summary>"Highest tier" within one category, best first:
        /// primary stat (EffectValue), then EffectValue2, then
        /// Price, then catalogue index, then id — a total order,
        /// so the pick is deterministic. Harpoons are the one
        /// inversion: tolerance (EffectValue) is better LOWER, so
        /// they rank by paralysis (EffectValue2) first and
        /// tolerance second.</summary>
        private static int CompareTier(EquipmentDef a, EquipmentDef b)
        {
            if (a == null || b == null)
            {
                return a == null ? (b == null ? 0 : 1) : -1;
            }
            if (a.Category == EquipmentCategory.Harpoon)
            {
                int byParalysis = b.EffectValue2.CompareTo(a.EffectValue2);
                if (byParalysis != 0)
                {
                    return byParalysis;
                }
                int byTolerance = a.EffectValue.CompareTo(b.EffectValue);
                if (byTolerance != 0)
                {
                    return byTolerance;
                }
            }
            else
            {
                int byValue = b.EffectValue.CompareTo(a.EffectValue);
                if (byValue != 0)
                {
                    return byValue;
                }
                int byValue2 = b.EffectValue2.CompareTo(a.EffectValue2);
                if (byValue2 != 0)
                {
                    return byValue2;
                }
            }
            int byPrice = b.Price.CompareTo(a.Price);
            if (byPrice != 0)
            {
                return byPrice;
            }
            int byIndex = b.Gof2Index.CompareTo(a.Gof2Index);
            if (byIndex != 0)
            {
                return byIndex;
            }
            return string.CompareOrdinal(a.Id, b.Id);
        }

        /// <summary>Unequips one fitted item (by id — the stacking categories
        /// can hold several, so the kind-level remove would be wrong).</summary>

        /// <summary>Build #415: consume one fitted copy (the
        /// Emergency System is single-use, GoF2) — removes it
        /// from the fitted list and from ownership. False when
        /// it was not fitted.</summary>
        public static bool ConsumeFitted(string key,
            string equipmentId)
        {
            return ConsumeFitted(key, equipmentId,
                SlotEnvironments.Current);
        }

        /// <summary>v595: consume from a named set — the
        /// Emergency System triggers wherever it is fitted
        /// (active set may differ), so consumption must
        /// remove it from the set that actually holds it,
        /// not only the active set.</summary>
        public static bool ConsumeFitted(string key,
            string equipmentId, SlotEnvironment env)
        {
            List<string> fitted;
            if (string.IsNullOrEmpty(key)
                || !fittedByKey.TryGetValue(
                    EnvKey(key, env), out fitted)
                || fitted == null || !fitted.Remove(equipmentId))
            {
                return false;
            }
            owned.Remove(equipmentId);
            Version++;
            return true;
        }

        /// <summary>Build #444 (Jesse): fitted equipment count
        /// on this vehicle across ALL environment sets — the
        /// UNEQUIP ALL count.</summary>
        public static int FittedCountAllSets(string key)
        {
            int count = 0;
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                count += FittedIds(key,
                    SlotEnvironments.All[e]).Count;
            }
            return count;
        }

        /// <summary>Build #444 (Jesse): unequip every fitted
        /// equipment item on this vehicle, in ALL environment
        /// sets. Items stay owned. Returns how many fitted
        /// items were cleared.</summary>
        public static int UnequipAll(string key)
        {
            int removed = 0;
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                List<string> fitted;
                if (fittedByKey.TryGetValue(
                        EnvKey(key, SlotEnvironments.All[e]),
                        out fitted)
                    && fitted != null)
                {
                    removed += fitted.Count;
                    fitted.Clear();
                }
            }
            if (removed > 0)
            {
                Version++;
            }
            return removed;
        }

        public static void Unequip(string key, string equipmentId)
        {
            Unequip(key, equipmentId, SlotEnvironments.Current);
        }

        public static void Unequip(string key, string equipmentId,
            SlotEnvironment env)
        {
            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(equipmentId))
            {
                return;
            }
            List<string> fitted;
            if (!fittedByKey.TryGetValue(EnvKey(key, env), out fitted)
                || fitted == null)
            {
                return;
            }
            if (fitted.Remove(equipmentId))
            {
                Version++;
            }
        }

        /// <summary>Build #417 (Jesse): fitted sets are stored
        /// per environment — dictionary key "vehicle|env".
        /// Methods without an env argument act on the ACTIVE
        /// set (SlotEnvironments.Current), so effects, buttons
        /// and the in-flight panel follow the environment the
        /// ship is in; the hangar passes the selected set.</summary>
        private static string EnvKey(string key, SlotEnvironment env)
        {
            if (string.IsNullOrEmpty(key))
            {
                key = VehicleId.Batmobile.ToString();
            }
            if (cachedEnvKey != null
                && cachedEnvKeyInput == key
                && cachedEnvKeyEnv == env)
            {
                return cachedEnvKey;
            }
            cachedEnvKeyInput = key;
            cachedEnvKeyEnv = env;
            cachedEnvKey = key + "|" + (int)env;
            return cachedEnvKey;
        }

        /// <summary>Environment changed under the ship: bump
        /// Version so watchers re-read the now-active set.</summary>
        public static void NotifyEnvironmentChanged()
        {
            Version++;
        }

        /// <summary>Build #417 (Jesse): swap the fitted
        /// equipment sets of two environments. Refuses (nothing
        /// moves, error names the count and cap) when either
        /// set exceeds the destination set's cap — grandfathered
        /// over-cap sets must be trimmed first.</summary>
        public static bool CanSwapEnvironments(string key,
            SlotEnvironment a, SlotEnvironment b, out string error)
        {
            error = null;
            if (a == b) return true;
            // Build #451 (Jesse): a swap must never carry
            // new GroundFire equipment out of its own set.
            for (int s = 0; s < 2; s++)
            {
                SlotEnvironment from = s == 0 ? a : b;
                SlotEnvironment to = s == 0 ? b : a;
                List<string> fromSet = FittedIds(key, from);
                for (int i = 0; i < fromSet.Count; i++)
                {
                    EquipmentDef fromDef =
                        EquipmentCatalogue.Find(fromSet[i]);
                    SlotEnvironment req;
                    if (EquipmentCatalogue
                            .RequiredSlotEnvironment(fromDef, out req)
                        && req != to)
                    {
                        error = fromDef.Name + " is "
                            + EquipmentCatalogue
                                .NewGearKindLabel(fromDef)
                            + " — it fits in the "
                            + SlotEnvironments.Label(req)
                            + " set only, so this swap is "
                            + "refused. Unequip it first.";
                        return false;
                    }
                }
            }
            int countA = FittedIds(key, a).Count;
            int countB = FittedIds(key, b).Count;
            int capA = VehicleSlots.ForKey(key, a).Equipment;
            int capB = VehicleSlots.ForKey(key, b).Equipment;
            if (countA > capB)
            {
                error = SlotEnvironments.Label(a) + " equipment ("
                    + countA + ") exceeds the "
                    + SlotEnvironments.Label(b) + " cap (" + capB
                    + ") — unequip " + (countA - capB) + " first.";
                return false;
            }
            if (countB > capA)
            {
                error = SlotEnvironments.Label(b) + " equipment ("
                    + countB + ") exceeds the "
                    + SlotEnvironments.Label(a) + " cap (" + capA
                    + ") — unequip " + (countB - capA) + " first.";
                return false;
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
            List<string> setA = FittedIds(key, a);
            List<string> setB = FittedIds(key, b);
            fittedByKey[EnvKey(key, a)] = setB;
            fittedByKey[EnvKey(key, b)] = setA;
            Version++;
            return true;
        }

        /// <summary>Build #444 (Jesse): snapshot this vehicle's
        /// fitted equipment in ALL environment sets for an
        /// Equip Preset.</summary>
        public static EquipmentLoadoutSave CapturePresetLoadout(
            string key)
        {
            EquipmentLoadoutSave saved =
                new EquipmentLoadoutSave();
            saved.vehicleKey = key;
            saved.hasEnvSets = true;
            saved.fittedSpace = FittedIds(key,
                SlotEnvironment.Space);
            saved.fittedGround = FittedIds(key,
                SlotEnvironment.Ground);
            saved.fittedUnderwater = FittedIds(key,
                SlotEnvironment.Underwater);
            saved.fittedSky = FittedIds(key,
                SlotEnvironment.Sky);
            saved.fitted = FittedIds(key);
            return saved;
        }

        /// <summary>Build #444 (Jesse): apply an Equip Preset's
        /// equipment to this vehicle, replacing every set as
        /// saved — subject to this vehicle's slot caps and
        /// ownership (unowned / unknown items skipped, nothing
        /// created) and the standing category rules: a unique
        /// category lives in one set only (first set wins,
        /// build #428) and one set holds one item per unique
        /// category (same-id duplicates kept, build #236);
        /// Compressor / Cabin stack freely; the EquipAll boss
        /// ship is exempt. fitted / skipped count copies.</summary>
        public static void ApplyPresetLoadout(string key,
            EquipmentLoadoutSave saved, out int fitted,
            out int skipped)
        {
            fitted = 0;
            skipped = 0;
            bool equipAll = VehicleSlots.ForKey(key,
                SlotEnvironment.Space).EquipAll;
            HashSet<EquipmentCategory> seenAcrossSets =
                new HashSet<EquipmentCategory>();
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment env = SlotEnvironments.All[e];
                int cap = VehicleSlots.ForKey(key, env).Equipment;
                List<string> source = null;
                if (saved != null && saved.hasEnvSets)
                {
                    source = env == SlotEnvironment.Space
                        ? saved.fittedSpace
                        : env == SlotEnvironment.Ground
                            ? saved.fittedGround
                            : env == SlotEnvironment.Sky
                                ? saved.fittedSky
                                : saved.fittedUnderwater;
                    // Build #460 migration: an old preset has
                    // no Sky list — its sky gear sat in Ground.
                    // Feed those ids to the Sky set instead
                    // (Ground loop skips them by purpose).
                    if (env == SlotEnvironment.Sky
                        && (source == null || source.Count == 0)
                        && saved.fittedGround != null)
                    {
                        source = saved.fittedGround;
                    }
                }
                else if (saved != null)
                {
                    source = saved.fitted;
                }
                List<string> set = new List<string>();
                Dictionary<EquipmentCategory, string> inSet =
                    new Dictionary<EquipmentCategory, string>();
                if (source != null)
                {
                    for (int i = 0; i < source.Count; i++)
                    {
                        string id = source[i];
                        EquipmentDef def = string.IsNullOrEmpty(id)
                            ? null : EquipmentCatalogue.Find(id);
                        // Build #451: new gear in the wrong
                        // preset set is skipped.
                        SlotEnvironment presetReq;
                        if (def == null || OwnedCount(id) < 1
                            || set.Count >= cap
                            || (EquipmentCatalogue
                                    .RequiredSlotEnvironment(
                                        def, out presetReq)
                                && env != presetReq))
                        {
                            if (!string.IsNullOrEmpty(id))
                            {
                                skipped++;
                            }
                            continue;
                        }
                        if (!equipAll
                            && CategoryUniqueAcrossEnvironments(
                                def.Category))
                        {
                            string existing;
                            if (inSet.TryGetValue(def.Category,
                                    out existing)
                                && existing != id)
                            {
                                skipped++;
                                continue;
                            }
                            if (!inSet.ContainsKey(def.Category)
                                && seenAcrossSets.Contains(
                                    def.Category))
                            {
                                skipped++;
                                continue;
                            }
                            inSet[def.Category] = id;
                            seenAcrossSets.Add(def.Category);
                        }
                        set.Add(id);
                        fitted++;
                    }
                }
                fittedByKey[EnvKey(key, env)] = set;
                // Build #471 (Jesse): gear the preset just
                // fitted is mounted, not cargo — release one
                // recovered copy's tonnage per fitted entry.
                for (int i = 0; i < set.Count; i++)
                {
                    EconomyManager.ReleaseLootedCargoCopies(
                        false, set[i], 1);
                }
            }
            Version++;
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
            if (data.equipmentLoadouts != null)
            {
                for (int i = 0; i < data.equipmentLoadouts.Count; i++)
                {
                    EquipmentLoadoutSave saved = data.equipmentLoadouts[i];
                    if (saved == null || string.IsNullOrEmpty(saved.vehicleKey))
                    {
                        continue;
                    }
                    // Build #417 (Jesse): per-environment sets.
                    // New saves carry hasEnvSets + three lists;
                    // old saves migrate their single fitted list
                    // into ALL THREE sets, so nothing fitted is
                    // lost in any environment. Every saved item
                    // loads even past a smaller set cap
                    // (grandfathered, storage maximum only).
                    // Build #510 (Jesse: KAHDOR missing over
                    // ocean): purpose-mismatched fitted gear
                    // (e.g. a Space-purpose Khador Drive saved
                    // in the Ground/Underwater set) used to be
                    // DROPPED on load, so the drive was owned
                    // but fitted nowhere and the KAHDOR button
                    // never showed. Now it migrates to its
                    // required set instead of being lost.
                    List<string> migrateIds = new List<string>();
                    List<SlotEnvironment> migrateEnvs =
                        new List<SlotEnvironment>();
                    for (int e = 0; e < SlotEnvironments.All.Length; e++)
                    {
                        SlotEnvironment env = SlotEnvironments.All[e];
                        List<string> source = !saved.hasEnvSets
                            ? saved.fitted
                            : env == SlotEnvironment.Space
                                ? saved.fittedSpace
                                : env == SlotEnvironment.Ground
                                    ? saved.fittedGround
                                    : env == SlotEnvironment.Sky
                                        ? saved.fittedSky
                                        : saved.fittedUnderwater;
                        // Build #460 migration: pre-Sky saves
                        // fitted sky gear in Ground — read the
                        // Ground list for Sky too; the purpose
                        // filter below keeps only sky gear
                        // here and drops it from Ground.
                        if (env == SlotEnvironment.Sky
                            && saved.hasEnvSets
                            && (source == null
                                || source.Count == 0))
                        {
                            source = saved.fittedGround;
                        }
                        List<string> fitted = new List<string>();
                        if (source != null)
                        {
                            for (int k = 0; k < source.Count; k++)
                            {
                                string id = source[k];
                                // Build #451: new gear loads
                                // fitted in its own set only
                                // (still owned elsewhere).
                                EquipmentDef loadDef =
                                    EquipmentCatalogue.Find(id);
                                SlotEnvironment loadReq;
                                bool hasReq = EquipmentCatalogue
                                    .RequiredSlotEnvironment(
                                        loadDef, out loadReq);
                                if (!string.IsNullOrEmpty(id)
                                    && fitted.Count < MaxEquipmentSlots
                                    && (!hasReq || env == loadReq))
                                {
                                    fitted.Add(id);
                                }
                                else if (!string.IsNullOrEmpty(id)
                                    && hasReq && env != loadReq
                                    && !migrateIds.Contains(id))
                                {
                                    migrateIds.Add(id);
                                    migrateEnvs.Add(loadReq);
                                }
                            }
                        }
                        fittedByKey[EnvKey(saved.vehicleKey, env)] = fitted;
                    }
                    for (int m = 0; m < migrateIds.Count; m++)
                    {
                        List<string> target = fittedByKey[EnvKey(
                            saved.vehicleKey, migrateEnvs[m])];
                        if (!target.Contains(migrateIds[m])
                            && target.Count < MaxEquipmentSlots)
                        {
                            target.Add(migrateIds[m]);
                        }
                    }
                    // Build #428 (Jesse): a unique category lives
                    // in one set only. Existing saves (incl. the
                    // old-save migration into all three sets)
                    // keep the first set that has it — Space,
                    // then Ground, then Underwater — and lose
                    // the copies in the later sets (still owned,
                    // refittable). EquipAll boss exempt.
                    if (!VehicleSlots.ForKey(saved.vehicleKey,
                            SlotEnvironment.Space).EquipAll)
                    {
                        HashSet<EquipmentCategory> seen =
                            new HashSet<EquipmentCategory>();
                        for (int e = 0;
                            e < SlotEnvironments.All.Length; e++)
                        {
                            List<string> set = fittedByKey[EnvKey(
                                saved.vehicleKey,
                                SlotEnvironments.All[e])];
                            for (int k = set.Count - 1; k >= 0; k--)
                            {
                                EquipmentDef def =
                                    EquipmentCatalogue.Find(set[k]);
                                if (def == null
                                    || !CategoryUniqueAcrossEnvironments(
                                        def.Category))
                                {
                                    continue;
                                }
                                if (seen.Contains(def.Category))
                                {
                                    set.RemoveAt(k);
                                }
                                else
                                {
                                    seen.Add(def.Category);
                                }
                            }
                        }
                    }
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
            List<string> vehicleKeys = new List<string>();
            foreach (KeyValuePair<string, List<string>> pair in fittedByKey)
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
                EquipmentLoadoutSave saved = new EquipmentLoadoutSave();
                saved.vehicleKey = key;
                saved.hasEnvSets = true;
                saved.fittedSpace = FittedIds(key, SlotEnvironment.Space);
                saved.fittedGround = FittedIds(key, SlotEnvironment.Ground);
                saved.fittedUnderwater =
                    FittedIds(key, SlotEnvironment.Underwater);
                saved.fittedSky =
                    FittedIds(key, SlotEnvironment.Sky);
                // Legacy field: the active set, for old readers.
                saved.fitted = FittedIds(key);
                data.equipmentLoadouts.Add(saved);
            }
        }
    }
}
