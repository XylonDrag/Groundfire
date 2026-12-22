using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Trading economy (DESIGN.md section 4). Single source of truth for
    /// prices: price = round(base * townMult * drift), drift = 1.0 +/- up to
    /// 10%, re-rolled per town on garage entry, seeded by town + visit count
    /// so prices are stable within a visit.
    ///
    /// Cargo ownership: this manager owns the cargo dictionary. Buy / Sell /
    /// AddCargo are the ONLY mutation paths (raider drops and mission
    /// delivery consumption also go through AddCargo). GameManager does NOT
    /// store cargo; on save it calls GetCargoForSave (returns the
    /// List&lt;CargoEntry&gt; that SaveData.cargo holds), on load it calls
    /// LoadCargoFromSave (see DEVIATIONS.md).
    ///
    /// Android-only scope: no desktop-specific behaviour in this class.
    /// No Update loop, no per-frame allocations.
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        // Drift bounds (DESIGN.md section 4): 1.0 +/- 10%.
        private const float DriftMin = 0.9f;
        private const float DriftMax = 1.1f;

        // Base cargo / upgrade effects come from VehicleData (W2):
        // VehicleData.Get(id).WithUpgrades(save).CargoCapacity is the
        // single source of truth for the DESIGN.md section 2/3 numbers.

        private readonly Dictionary<CommodityId, int> cargo = new Dictionary<CommodityId, int>();

        // Per-town state, indexed by (int)TownId — 3 towns + 3
        // stations (OilRig 3, SkyStation 4, WaterStation 5) + 8
        // ocean stations (2026-11-30: WaterStationNorth 6 ..
        // DeepStationAbyss 13) + 5 new-region towns (2026-11-30:
        // Timberfall 14 .. Stonepeak 18) + 3 mine stations
        // (2026-11-30: MineCentral 19 .. MineEastDrift 21) +
        // 22 Vossk mirror towns (2026-12-02 build 17: Vossk
        // Dusthaven 22 .. VosskMineEastDrift 43) + 22 Void mirror
        // towns (2026-12-05 build #151 — Void homeworld: Void
        // Dusthaven 44 .. VoidMineEastDrift 65) + 22 Mars mirror
        // towns (2026-12-07 build #210: MarsDusthaven 66 ..
        // MarsMineEastDrift 87) + 12 #253 underwater stations
        // (88 .. 99) + 22 Nivelian towns (2026-12-08 build #257:
        // NivelianNehebru 100 .. NivelianMineEastDrift 121) + 22
        // Midorian towns (MidorianVarHastra 122 ..
        // MidorianMineEastDrift 143) + 30 Pirate towns
        // (PirateJackSparrow 144 .. PirateMineEastDrift 173) +
        // 154 build #260 towns (2026-12-08: Octopod 174-195,
        // Grey 196-217, Bobolian 218-239, Ceti 240-261, Leonid
        // 262-283, Occular 284-305, OldOnes 306-327 - 22 each,
        // same order as Terran) + 22 build #264 towns
        // (2026-12-08: Kaamo 328-349 - 22, same order as
        // Terran) + 22 build #266 towns (2026-12-08: Water
        // 350-371 - 19 underwater stations + 3 dormant mine
        // slots) + 66 build #306 ocean towns (2026-12-08:
        // Nivelian/Midorian/Pirate/Octopod/Grey/Bobolian/Ceti/
        // Leonid/Occular/OldOnes/Kaamo 372-437 - 6 each) +
        // 120 build #307 towns (2026-12-09: Vossk2 438-465,
        // Nivelian2 466-493, Midorian2 494-521, Pirate2 522-557)
        // + 5 build #307 Water oil rigs (2026-12-09, Jesse
        // 01:11 EST: WaterOilRig 558 .. WaterOilRigFarNorth 562)
        // + 196 build #377 Sol planet towns (2026-12-12 —
        // Sol planet worlds: Mercury 563-590, Venus 591-618,
        // Jupiter 619-646, Saturn 647-674, Uranus 675-702,
        // Neptune 703-730, Pluto 731-758 - 28 each).
        // TownId count is 759.
        private const int TownCount = 13052; // build #416 Void Boss station
        // (History: before the #260 fix the arrays stopped at 66,
        // so a Mars / #253 / new-world town's price drift never
        // re-rolled (RerollPrices / DriftFor guard on TownCount)
        // and every such price sat at drift 1.0 — the new towns
        // share the existing price column pattern (drift 1.0,
        // like the #253 stations); no new price data is invented.
        // The constant was still stale at 372 after #306 added
        // 66 towns; #307 set it to the then-true total, 563;
        // #377 sets it to the true total, 759.)
        private readonly int[] visitCounts = new int[TownCount];
        private readonly float[,] drifts = new float[TownCount, CommodityData.CommodityCount];

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            for (int t = 0; t < TownCount; t++)
            {
                visitCounts[t] = 0;
                for (int c = 0; c < CommodityData.CommodityCount; c++)
                {
                    drifts[t, c] = 1.0f;
                }
            }

            // Cargo restore on load: GameManager fills SaveData.cargo itself
            // on save (BuildSaveData loops GetCargo), but ApplySaveData does
            // not restore cargo — this subscription is the restore path.
            // Subscribed here, unsubscribed in OnDestroy.
            GameManager.OnApplySaveData += OnApplySaveData;
        }

        private void OnDestroy()
        {
            GameManager.OnApplySaveData -= OnApplySaveData;
        }

        private void OnApplySaveData(SaveData data)
        {
            if (data != null)
            {
                LoadCargoFromSave(data.cargo);
            }
        }

        /// <summary>
        /// Price of one unit of a commodity in a town, from the current drift
        /// for that town. Towns never visited yet use drift 1.0.
        /// </summary>
        public int GetPrice(CommodityId commodity, TownId town)
        {
            float drift = DriftFor(commodity, town);
            float price = CommodityData.BasePrice(commodity)
                * CommodityData.TownMultiplier(commodity, town)
                * drift;
            return Mathf.Max(1, Mathf.RoundToInt(price));
        }

        /// <summary>
        /// Buy qty units at a town. Fails (false, nothing changes) when qty
        /// is invalid, cargo would overflow, or credits are insufficient.
        /// </summary>
        public bool Buy(CommodityId commodity, TownId town, int qty)
        {
            if (qty <= 0)
            {
                return false;
            }
            if (CargoUsed + qty > CargoCapacity)
            {
                return false;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return false;
            }
            int cost = GetPrice(commodity, town) * qty;
            if (!gameManager.SpendCredits(cost))
            {
                return false;
            }
            AddCargo(commodity, qty);
            return true;
        }

        /// <summary>
        /// Sell qty units at a town. Fails (false, nothing changes) when qty
        /// is invalid or the player does not hold that much.
        /// </summary>
        public bool Sell(CommodityId commodity, TownId town, int qty)
        {
            if (qty <= 0)
            {
                return false;
            }
            if (GetCargo(commodity) < qty)
            {
                return false;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return false;
            }
            int gain = GetPrice(commodity, town) * qty;
            gameManager.AddCredits(gain);
            AddCargo(commodity, -qty);
            return true;
        }

        public int GetCargo(CommodityId commodity)
        {
            int qty;
            if (cargo.TryGetValue(commodity, out qty))
            {
                return qty;
            }
            return 0;
        }

        /// <summary>
        /// Add (delta &gt; 0) or remove (delta &lt; 0) cargo. Holdings are
        /// clamped at zero; removing more than held just empties the stack.
        /// This is a mutation path alongside Buy/Sell (used by raider drops
        /// and mission delivery consumption). Build #417 (Jesse,
        /// cargo 225/60t screenshot): a positive add is clamped
        /// to the free room, so no caller can push the hold over
        /// capacity — callers pre-checked, but the asteroid core
        /// and the Khador refund did not. Returns the amount
        /// actually added (negative for a removal). Existing
        /// overfull cargo (save load, capacity shrink) is kept,
        /// never deleted here; GarageUI blocks leaving the
        /// hangar until it is sold/stored below full.
        /// </summary>
        public int AddCargo(CommodityId commodity, int delta)
        {
            if (delta == 0)
            {
                return 0;
            }
            if (delta > 0)
            {
                int room = CargoCapacity - CargoUsed;
                if (room < 0) room = 0;
                if (delta > room) delta = room;
                if (delta == 0) return 0;
            }
            int next = Mathf.Max(0, GetCargo(commodity) + delta);
            int applied = next - GetCargo(commodity);
            cargo[commodity] = next;
            return applied;
        }

        /// <summary>Build #417: tons over capacity (0 when the
        /// hold fits). Overfull happens when capacity shrinks
        /// under existing cargo or a save loads overfull.</summary>
        public int CargoOverfullBy
        {
            get
            {
                int over = CargoUsed - CargoCapacity;
                return over > 0 ? over : 0;
            }
        }

        public int CargoUsed
        {
            get
            {
                int used = 0;
                foreach (KeyValuePair<CommodityId, int> pair in cargo)
                {
                    used += pair.Value;
                }
                return used;
            }
        }

        /// <summary>
        /// Capacity of the current vehicle: base cargo plus +4 per Cargo
        /// upgrade level, via VehicleData.WithUpgrades (DESIGN.md §2/§3).
        /// Uses GameManager.EffectiveVehicleData so a selected mod
        /// vehicle reports its own cargo capacity.
        /// </summary>
        public int CargoCapacity
        {
            get
            {
                GameManager gameManager = GameManager.Instance;
                if (gameManager == null)
                {
                    return VehicleData.Get(VehicleId.Duster).CargoCapacity;
                }
                return gameManager.EffectiveVehicleData().CargoCapacity;
            }
        }

        /// <summary>Build #470 (Jesse): raw free tons, negative
        /// when overfull (capacity shrank under cargo / save
        /// loaded overfull). All cargo weights are whole tons
        /// (ints) — no floating-point boundary cases; an exact
        /// fit (tons == free) always fits.</summary>
        public int CargoFreeRaw { get { return CargoCapacity - CargoUsed; } }

        /// <summary>Build #470: free tons for pickups, clamped
        /// at 0 — an overfull hold takes nothing.</summary>
        public int CargoFree
        {
            get { int f = CargoFreeRaw; return f > 0 ? f : 0; }
        }

        /// <summary>Build #470: indivisible pickup (weapon /
        /// equipment drop) fits only if its whole tonnage fits
        /// the free space minus tonnage other homing tractor
        /// items have reserved. Exact fit counts.</summary>
        public bool CanFitIndivisible(int tons, int reservedByOthers)
        {
            return tons >= 0 && tons <= CargoFree - reservedByOthers;
        }

        /// <summary>Build #470: tons to free up before an
        /// indivisible pickup fits, counting overfull cargo
        /// (used 50 / cap 45, drop 10: free up 15, not 10).</summary>
        public int TonsToFreeFor(int tons, int reservedByOthers)
        {
            int need = tons - (CargoFreeRaw - reservedByOthers);
            return need > 0 ? need : 0;
        }

        /// <summary>
        /// Re-roll the price drift for a town. Called once per garage entry
        /// by GarageUI.OpenGarage (the single call site); increments that
        /// town's visit count and re-seeds from town + visit count, so the
        /// new prices are stable for the whole visit.
        /// </summary>
        public void RerollPrices(TownId town)
        {
            int t = (int)town;
            if (t < 0 || t >= TownCount)
            {
                return;
            }
            visitCounts[t]++;
            int seed = 1337 ^ (t * 374761393) ^ (visitCounts[t] * 668265263);
            System.Random rng = new System.Random(seed);
            for (int c = 0; c < CommodityData.CommodityCount; c++)
            {
                drifts[t, c] = DriftMin + (float)rng.NextDouble() * (DriftMax - DriftMin);
            }
        }

        /// <summary>
        /// Cheapest town to buy this commodity in, from current known prices
        /// (unvisited towns use drift 1.0). Ties go to the first town.
        /// </summary>
        public TownId BestBuyTown(CommodityId commodity)
        {
            TownId best = TownId.Dusthaven;
            int bestPrice = GetPrice(commodity, TownId.Dusthaven);
            for (int t = 1; t < TownCount; t++)
            {
                TownId town = (TownId)t;
                int price = GetPrice(commodity, town);
                if (price < bestPrice)
                {
                    bestPrice = price;
                    best = town;
                }
            }
            return best;
        }

        /// <summary>
        /// Most profitable town to sell this commodity in, from current known
        /// prices (unvisited towns use drift 1.0). Ties go to the first town.
        /// </summary>
        public TownId BestSellTown(CommodityId commodity)
        {
            TownId best = TownId.Dusthaven;
            int bestPrice = GetPrice(commodity, TownId.Dusthaven);
            for (int t = 1; t < TownCount; t++)
            {
                TownId town = (TownId)t;
                int price = GetPrice(commodity, town);
                if (price > bestPrice)
                {
                    bestPrice = price;
                    best = town;
                }
            }
            return best;
        }

        /// <summary>
        /// Export cargo for saving, as the List&lt;CargoEntry&gt; that
        /// SaveData.cargo holds (GameData.cs, W1 — JsonUtility cannot
        /// serialise a Dictionary). Called by GameManager.SaveGame.
        /// </summary>
        public List<CargoEntry> GetCargoForSave()
        {
            List<CargoEntry> entries = new List<CargoEntry>();
            foreach (KeyValuePair<CommodityId, int> pair in cargo)
            {
                if (pair.Value > 0)
                {
                    entries.Add(new CargoEntry { commodity = pair.Key, qty = pair.Value });
                }
            }
            return entries;
        }

        /// <summary>
        /// Restore cargo from a save. Called by GameManager.LoadGame.
        /// Null restores empty cargo; null entries and non-positive
        /// quantities are skipped. Never throws.
        /// </summary>
        public void LoadCargoFromSave(List<CargoEntry> entries)
        {
            cargo.Clear();
            if (entries == null)
            {
                return;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                CargoEntry entry = entries[i];
                if (entry != null && entry.qty > 0)
                {
                    cargo[entry.commodity] = entry.qty;
                }
            }
        }

        private float DriftFor(CommodityId commodity, TownId town)
        {
            int t = (int)town;
            int c = (int)commodity;
            if (t < 0 || t >= TownCount || c < 0 || c >= CommodityData.CommodityCount)
            {
                return 1.0f;
            }
            return drifts[t, c];
        }

    }
}
