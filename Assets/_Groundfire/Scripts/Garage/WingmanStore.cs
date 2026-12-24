// WingmanStore.cs — Groundfire (2026-12-08, build #262 — wingmen
// store in the hangars, Jesse: "purchase 3 to 100 wingmen and choose
// any race and or ships for the wingmen").
//
// The store owns the wingman roster (SaveData.ownedWingmen): buying,
// dismissing, naming, and the lounge hire. Live wingman behaviour
// (spawn, formation, orders, death/respawn) is WingmanManager's job;
// this file only owns the roster + the purchase.
//
// Design: ~/workspace/gof2_ground/build262/BUILD262_NOTES.md.
// Settled by Jesse: 3–100 owned (§2.2), any of the 12 races (§3.1),
// respawn for a fee (§4.6 — fee + timing set by Jewel's judgment on
// the short list: 2,500 cr, paid immediately, wingman rejoins right
// away). Implemented AS PROPOSED (Jesse decides, §10) and flagged as
// such: flat 5,000 cr per wingman (§2.3); ship eligibility keeps
// GoF2's exclusion list with the three relaxations (Vol Noor for Grey,
// Draaken for Leonid, Vossk ships for Vossk — §3.2); races with no
// eligible ship fly Pirate ships (GoF2 fallback, §3.2); dismissal is
// free with no refund (§2.2); per-wingman race+ship picks (§3.3).
//
// Grounded rosters (Vehicles/Gof2ShipSpecs.cs Faction strings, read
// 2026-12-08): terran 17, vossk 4, nivelian 9 + elite_nivelian 1,
// midorian 7, pirates 10; Vol Noor = Gof2VolNoor, Faction "retro";
// Draaken = VehicleId 93 (GoF1 ship 45). Excluded per the list:
// Most Wanted (Bloodstar, Blue Fyre, Gator Custom, Amboss), Black
// Guard (Specter, Scimitar), Special (Ghost, Dark Angel, Phantom,
// Wraith, VoidX — except Vol Noor for Grey), Kaamo-exclusive (Groza
// Mk II, Phantom XT, Kinzer RS, Berger Cross Special, Teneta R.E.D.,
// Darkzov), Deep Science (Cronus, Typhon, Nemesis). NOT enumerable
// from the tree and therefore NOT filtered: "ships introduced in
// DLCs" (§1.2) — no DLC flag exists on any ship record here. GoF3
// Nivelian ships are NOT in the Nivelian roster either — their
// faction is name-prefix only, ungrounded (§3.2). Voids fly Void
// ships (VoidX, VoidCarrierV2, VoidNecro, VoidCommandShip) —
// PROPOSED, GoF2 has no Void wingmen (§3.2). Vossk has 5 ships here,
// not 6: no "Vossk Carrier" VehicleId exists in the tree — the
// design's sixth Vossk ship (§3.2) has no id to offer.
//
// Credits use the garage's own path: GameManager.SpendCredits /
// GameManager.Credits (the same check LoungeUI and the garage buys
// use — no new currency path). Persistence follows the established
// save-hook pattern (LoungeAgents / FactionStanding): an in-memory
// roster copied into SaveData.ownedWingmen by OnBuildSaveData and
// restored by OnApplySaveData. The hooks self-install on scene load
// (RuntimeInitializeOnLoadMethod, like OceanStations) so a save
// loaded before any garage opens still restores the roster — every
// public entry point also calls EnsureSaveHooks as a backstop.
// New Game: ResetForNewGame clears the roster — the coordinator must
// call it from GameManager.StartNewGame (next to
// VehiclePaintStore.ResetForNewGame); without that call a New Game in
// the same session would keep the old roster (the 2026-12-01 paint
// bug pattern). WingmanStore.cs is Worker A's file — GameManager.cs
// is NOT touched here.
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Wingman store logic (build #262). Static — the roster lives in
    /// the save hooks, not in a scene object.
    /// </summary>
    public static class WingmanStore
    {
        /// <summary>Flat hire fee per wingman (design §2.3, PROPOSAL).
        /// Equals LoungeAgents.WingmanHirePrice by design — the lounge
        /// hire charges that const (see HireFromLounge), so the two
        /// prices cannot drift apart.</summary>
        public const int HireFeePerWingman = 5000;

        /// <summary>Respawn fee per destroyed wingman (design §4.6,
        /// SETTLED by Jesse's "use your judgment on the short list":
        /// 2,500 cr, half the 5,000 buy price, paid immediately on
        /// payment, wingman rejoins right away). Defined here so the
        /// respawn path (WingmanManager) charges the same figure; the
        /// store itself does not respawn.</summary>
        public const int RespawnFee = 2500;

        /// <summary>Maximum wingmen owned (Jesse, settled §2.2).</summary>
        private const int MaxOwned = 100;

        /// <summary>Minimum wingmen per purchase (Jesse, settled §2.2).</summary>
        private const int MinPurchase = 3;

        // ---------- roster + save hooks ----------

        private static List<WingmanSaveData> owned = new List<WingmanSaveData>();
        private static bool saveHooksInstalled;

        /// <summary>Idempotent. Self-installs on scene load (see
        /// Bootstrap); every public entry point also calls it, so the
        /// hooks are in place whichever way the store is first used.</summary>
        public static void EnsureSaveHooks()
        {
            if (saveHooksInstalled)
            {
                return;
            }
            saveHooksInstalled = true;
            GameManager.OnBuildSaveData += OnBuildSaveData;
            GameManager.OnApplySaveData += OnApplySaveData;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            EnsureSaveHooks();
        }

        private static void OnBuildSaveData(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            data.ownedWingmen = new List<WingmanSaveData>(owned);
        }

        private static void OnApplySaveData(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            owned = data.ownedWingmen != null
                ? new List<WingmanSaveData>(data.ownedWingmen)
                : new List<WingmanSaveData>();
        }

        /// <summary>New game: the roster is empty (same rule as the
        /// other garage stores' ResetForNewGame). Called from
        /// GameManager.StartNewGame by the coordinator — see the file
        /// header.</summary>
        public static void ResetForNewGame()
        {
            EnsureSaveHooks();
            owned.Clear();
        }

        // ---------- roster reads ----------

        /// <summary>Wingmen owned (SaveData.ownedWingmen.Count).</summary>
        public static int OwnedCount
        {
            get
            {
                EnsureSaveHooks();
                return owned.Count;
            }
        }

        /// <summary>Remaining headroom under the 100-owned cap.</summary>
        public static int Headroom
        {
            get { return Mathf.Max(0, MaxOwned - OwnedCount); }
        }

        /// <summary>All 12 species — the wingman race picker offers
        /// every race (Jesse: "any race", design §3.1).</summary>
        public static List<SpeciesId> WingmanRaces
        {
            get
            {
                return new List<SpeciesId>
                {
                    SpeciesId.Terrans, SpeciesId.Vossk, SpeciesId.Nivelians,
                    SpeciesId.Leonid, SpeciesId.Grey, SpeciesId.Octopod,
                    SpeciesId.Bobolian, SpeciesId.Cyborgs, SpeciesId.Voids,
                    SpeciesId.Ceti, SpeciesId.Occular, SpeciesId.OldOnes
                };
            }
        }

        /// <summary>The owned roster, in order (a copy — callers must
        /// not mutate it; buy/dismiss go through this store). The
        /// Wingmen tab renders this list; DismissWingman indexes into
        /// it. NOT part of the §8 API — added because the tab cannot
        /// show a roster it cannot read.</summary>
        public static List<WingmanSaveData> Roster
        {
            get
            {
                EnsureSaveHooks();
                return new List<WingmanSaveData>(owned);
            }
        }

        /// <summary>Mark one roster entry alive/dead by index (the only
        /// sanctioned mutation path for WingmanManager — the Roster
        /// copy must not be mutated by callers). Bounds-checked,
        /// no-op on a bad index. Persists via the next save through
        /// the store's save hooks.</summary>
        public static void SetWingmanAlive(int rosterIndex, bool alive)
        {
            EnsureSaveHooks();
            if (rosterIndex < 0 || rosterIndex >= owned.Count)
            {
                return;
            }
            WingmanSaveData data = owned[rosterIndex];
            if (data != null)
            {
                data.alive = alive;
            }
        }

        // ---------- ship eligibility (design §3.2, PROPOSAL) ----------

        // Terran: 17 GoF2 types minus Phantom (Special) and the three
        // Kaamo-exclusives (Groza Mk II, Phantom XT, Teneta R.E.D.).
        private static readonly VehicleId[] TerranShips = new VehicleId[]
        {
            VehicleId.Gof2Teneta, VehicleId.Gof2Inflict, VehicleId.Gof2Anaan,
            VehicleId.Gof2Ward, VehicleId.Gof2Groza, VehicleId.Gof2Hera,
            VehicleId.Gof2Taipan, VehicleId.Gof2Veteran, VehicleId.Gof2Furious,
            VehicleId.Gof2Razor6, VehicleId.Gof2Cormorant, VehicleId.Gof2Rhino,
            VehicleId.Gof2Gryphon
        };

        // Vossk: the 4 GoF2 Vossk ships + N'Tirrk (Gof2NTirrk,
        // Faction "vossk_prototype"). No Vossk Carrier VehicleId
        // exists in the tree (see the file header).
        private static readonly VehicleId[] VosskShips = new VehicleId[]
        {
            VehicleId.Gof2HSoc, VehicleId.Gof2SKanarr, VehicleId.Gof2KSuukk,
            VehicleId.Gof2Nasrrk, VehicleId.Gof2NTirrk
        };

        // Nivelian: 9 GoF2 types minus Blue Fyre (Most Wanted) and
        // Kinzer RS (Kaamo-exclusive). Ghost (elite_nivelian) is a
        // Special ship — excluded. 2026-12-08 (build #289, Jesse):
        // the Specter (Black Guard) is added by Jesse's direct
        // instruction — the Black Guard exclusion is relaxed for
        // Nivelian. Kept in GoF2 ship-number order (Specter = 63,
        // after NightOwl = 54).
        private static readonly VehicleId[] NivelianShips = new VehicleId[]
        {
            VehicleId.Gof2Dace, VehicleId.Gof2Type43, VehicleId.Gof2Kinzer,
            VehicleId.Gof2Hatsuyuki, VehicleId.Gof2Aegir, VehicleId.Gof2Salvhn,
            VehicleId.Gof2NightOwl, VehicleId.Gof2Specter
        };

        // Grey: Vol Noor only — the Special-ship exclusion is relaxed
        // for Grey (design §3.2), otherwise Grey has no ship at all.
        private static readonly VehicleId[] GreyShips = new VehicleId[]
        {
            VehicleId.Gof2VolNoor
        };

        // Leonid: Draaken only — the GoF1-only ship is allowed for
        // Leonid (design §3.2), otherwise Leonid has no ship at all.
        private static readonly VehicleId[] LeonidShips = new VehicleId[]
        {
            VehicleId.Draaken
        };

        // Pirate ships: 10 GoF2 types minus Bloodstar + Gator Custom
        // (Most Wanted) and Darkzov (Kaamo-exclusive). This is also
        // the GoF2 fallback for races with no eligible ship.
        private static readonly VehicleId[] PirateShips = new VehicleId[]
        {
            VehicleId.Gof2Hiro, VehicleId.Gof2Hernstein, VehicleId.Gof2Azov,
            VehicleId.Gof2Velasco, VehicleId.Gof2Tyrion, VehicleId.Gof2Mantis,
            VehicleId.Gof2Wasp
        };

        // Voids: Void ships (design §3.2, PROPOSED — GoF2 has no Void
        // wingmen).
        private static readonly VehicleId[] VoidShips = new VehicleId[]
        {
            VehicleId.Gof2VoidX, VehicleId.VoidCarrierV2,
            VehicleId.VoidNecro, VehicleId.VoidCommandShip
        };

        /// <summary>Ships a wingman of this race may fly (design §3.2).
        /// Races with no eligible ship (Octopod, Bobolian, Ceti,
        /// Occular, Old Ones, Cyborgs) fly Pirate ships — GoF2's
        /// fallback rule. A copy is returned so callers cannot mutate
        /// the rosters.</summary>
        public static List<VehicleId> EligibleShipsForRace(SpeciesId race)
        {
            switch (race)
            {
                case SpeciesId.Terrans: return new List<VehicleId>(TerranShips);
                case SpeciesId.Vossk: return new List<VehicleId>(VosskShips);
                case SpeciesId.Nivelians: return new List<VehicleId>(NivelianShips);
                case SpeciesId.Grey: return new List<VehicleId>(GreyShips);
                case SpeciesId.Leonid: return new List<VehicleId>(LeonidShips);
                case SpeciesId.Voids: return new List<VehicleId>(VoidShips);
                case SpeciesId.Octopod:
                case SpeciesId.Bobolian:
                case SpeciesId.Ceti:
                case SpeciesId.Occular:
                case SpeciesId.OldOnes:
                case SpeciesId.Cyborgs:
                    return new List<VehicleId>(PirateShips);
                default:
                    return new List<VehicleId>(PirateShips);
            }
        }

        /// <summary>Every flyable ship in the game (2026-12-08, build
        /// #289 — Jesse: "All" race for wingmen). The garage-roster
        /// rule (NpcSpawner.PickRandomVehicleId): every VehicleId
        /// with a real VehicleData table entry (HasVehicleDataEntry
        /// — NOT the DisplayName check: 21 real ships have display
        /// names identical to their enum names) — plus the wingman
        /// rule that the ship must fly, so ground vehicles and
        /// submarines are out (a bus / tank / sub in a flying
        /// formation is wrong — the same judgment as the traffic
        /// picker's CD2-car exclusion). Excluded bands: base cars
        /// 0–19, Magic School Buses 215–216, moon rovers 219–220,
        /// SeaQuest 221, SCMech 245, Crash Drive 2 cars 261–295,
        /// Tumblers + Batpod 296–300, Deep subs 204–214 and the 20
        /// new subs 334–353. (Warthog 20 / CyberpunkTruck 21 are
        /// not enum members at all — reserved numbers only.) Mod
        /// vehicles are not VehicleIds and are not listed. Sorted
        /// by display name — the list is long (~250 ships) and
        /// roster order would bury it. Built fresh on every call,
        /// so new garage vehicles join automatically; a copy is
        /// returned so callers cannot mutate anything.</summary>
        public static List<VehicleId> AllShips
        {
            get
            {
                List<VehicleId> ships = new List<VehicleId>();
                foreach (VehicleId id in System.Enum.GetValues(typeof(VehicleId)))
                {
                    if (IsExcludedFromAllShips(id))
                    {
                        continue;
                    }
                    if (HasVehicleDataEntry(id))
                    {
                        ships.Add(id);
                    }
                }
                ships.Sort(delegate (VehicleId a, VehicleId b)
                {
                    return string.CompareOrdinal(
                        VehicleData.Get(a).DisplayName,
                        VehicleData.Get(b).DisplayName);
                });
                return ships;
            }
        }

        /// <summary>Whether this id has a real VehicleData table
        /// row. VehicleData.Get returns a default entry for an id
        /// with no row (DisplayName == id, price 0, 30 / 16 / 1.2,
        /// 100 hull, Light MG 8 / 8) — the DisplayName check alone
        /// is NOT enough: 21 real ships (GoF1 Icarus / Hiro /
        /// Draaken / ..., B5 Whitestar / Excalibur / Liandra / ...)
        /// have display names identical to their enum names, so
        /// they would be wrongly dropped (the traffic picker's rule
        /// has that blind spot; the wingman list must not). The
        /// default is identified by its full stat tuple instead —
        /// no real entry in the tree matches it (verified
        /// 2026-12-08: 0 of 352 rows match).</summary>
        private static bool HasVehicleDataEntry(VehicleId id)
        {
            VehicleData data = VehicleData.Get(id);
            if (data == null)
            {
                return false;
            }
            return !(data.Price == 0 && data.TopSpeed == 30f && data.Accel == 16f
                && data.TurnRate == 1.2f && data.MaxHealth == 100f
                && data.WeaponName == "Light MG" && data.WeaponDamage == 8f
                && data.WeaponFireRate == 8f);
        }

        /// <summary>Ground vehicles and submarines — not flyable
        /// ships, so the "All" race never offers them. Bands from
        /// Core/Enums.cs (VehicleId): base cars, buses, rovers,
        /// SeaQuest, the mech, CD2 cars, Tumblers/Batpod, all subs.
        /// (Warthog 20 / CyberpunkTruck 21 are not enum members —
        /// reserved numbers only.)</summary>
        private static bool IsExcludedFromAllShips(VehicleId id)
        {
            int v = (int)id;
            if (v >= 0 && v <= 19)
            {
                return true;
            }
            if (v >= 204 && v <= 214)
            {
                return true;
            }
            if (v == 215 || v == 216 || v == 219 || v == 220 || v == 221 || v == 245)
            {
                return true;
            }
            if (v >= 261 && v <= 300)
            {
                return true;
            }
            if (v >= 334 && v <= 353)
            {
                return true;
            }
            // 2026-12-16 build #395 (v387, Jesse): the City
            // Destroyer is user-vehicle only, never an NPC —
            // the wingman "All" list must not offer it. It
            // stays buyable/flyable by the user in every garage.
            if (id == VehicleId.CityDestroyerID4)
            {
                return true;
            }
            // Build #527 (v519, Jesse 2026-12-24): the Void
            // Dragon is never an NPC outside the boss area
            // — only the Void Boss NPC — so the wingman
            // "All" list must not offer it. Player purchase/
            // ownership is unchanged.
            if (id == VehicleId.VoidDragonBossShip)
            {
                return true;
            }
            // 2026-12-24: die-cast ground cars, not wingman ships.
            if (DieCastCatalog.IsDieCast(id))
            {
                return true;
            }
            return false;
        }

        /// <summary>The race that flies this ship: the first race
        /// (in WingmanRaces order) whose eligible list contains
        /// it; Terrans when no race's list does (B5, GoF3, SC,
        /// Special and other ships no race flies). Used to store a
        /// valid SpeciesId for wingmen bought under "All" — the
        /// stored race is display + naming only (WingmanManager /
        /// NpcAI fly the shipId; SpawnWingman never reads race),
        /// so the first-roster rule keeps the roster label honest
        /// for roster ships and falls back to Terrans (the largest
        /// name pool) for the rest.</summary>
        public static SpeciesId RaceForShip(VehicleId ship)
        {
            List<SpeciesId> races = WingmanRaces;
            for (int i = 0; i < races.Count; i++)
            {
                if (EligibleShipsForRace(races[i]).Contains(ship))
                {
                    return races[i];
                }
            }
            return SpeciesId.Terrans;
        }

        // ---------- buying ----------

        /// <summary>Total price for a quantity: quantity × 5,000 cr
        /// (design §2.3, PROPOSAL — flat fee).</summary>
        public static int TotalPrice(int quantity)
        {
            return quantity * HireFeePerWingman;
        }

        /// <summary>Whether a purchase of this quantity is legal
        /// right now: 3–100, within the remaining headroom to 100
        /// owned, and affordable.</summary>
        public static bool CanBuy(int quantity)
        {
            EnsureSaveHooks();
            if (quantity < MinPurchase || quantity > MaxOwned)
            {
                return false;
            }
            if (quantity > Headroom)
            {
                return false;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return false;
            }
            return gameManager.Credits >= TotalPrice(quantity);
        }

        /// <summary>Buy wingmen: one WingmanSaveData per pick (race +
        /// ship + auto-generated name + alive). The quantity clamps
        /// to 3–100 and to the remaining headroom, and to the picks
        /// supplied (one pick per wingman — per-wingman picks,
        /// design §3.3 PROPOSAL). Atomic: if any pick's ship is not
        /// eligible for its race, or the credits check fails, nothing
        /// is bought and nothing is charged. Credits go through
        /// GameManager.SpendCredits — the garage's own path. The
        /// roster is persisted via the save hooks (next save writes
        /// it, same as every other garage purchase).</summary>
        public static bool BuyWingmen(int quantity, List<(SpeciesId race, VehicleId ship)> picks)
        {
            EnsureSaveHooks();
            if (picks == null)
            {
                return false;
            }
            int effective = Mathf.Clamp(quantity, MinPurchase, MaxOwned);
            effective = Mathf.Min(effective, Headroom);
            effective = Mathf.Min(effective, picks.Count);
            if (effective < MinPurchase)
            {
                return false;
            }
            for (int i = 0; i < effective; i++)
            {
                // 2026-12-08 (build #289 — "All" race): an "All"
                // pick is valid when the ship is in the All list and
                // the stored race is the ship's own race
                // (RaceForShip) — the UI builds "All" picks that
                // way. Per-race picks still need the ship eligible
                // for their race, exactly as before.
                if (!EligibleShipsForRace(picks[i].race).Contains(picks[i].ship)
                    && !(AllShips.Contains(picks[i].ship)
                        && picks[i].race == RaceForShip(picks[i].ship)))
                {
                    return false;
                }
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return false;
            }
            if (!gameManager.SpendCredits(TotalPrice(effective)))
            {
                return false;
            }
            for (int i = 0; i < effective; i++)
            {
                WingmanSaveData wingman = new WingmanSaveData();
                wingman.race = picks[i].race;
                wingman.shipId = picks[i].ship;
                wingman.name = GenerateName(picks[i].race);
                wingman.alive = true;
                owned.Add(wingman);
            }
            return true;
        }

        /// <summary>Dismiss an owned wingman (design §2.2, PROPOSAL):
        /// free, no refund. rosterIndex is the index into Roster.</summary>
        public static void DismissWingman(int rosterIndex)
        {
            EnsureSaveHooks();
            if (rosterIndex < 0 || rosterIndex >= owned.Count)
            {
                return;
            }
            owned.RemoveAt(rosterIndex);
        }

        // ---------- names ----------

        /// <summary>Auto-name a wingman of a race: an unused name from
        /// the race's list (FactionData.WingmanNames — GoF2 lounge
        /// pools where they exist). Unused means not already on the
        /// owned roster. If the whole pool is already used (a player
        /// buying 100 wingmen of a small-pool race), the name is a
        /// pool name with a number suffix so it stays unique.</summary>
        public static string GenerateName(SpeciesId race)
        {
            EnsureSaveHooks();
            string[] pool = FactionData.WingmanNames(race);
            if (pool == null || pool.Length == 0)
            {
                return "Pilot " + (OwnedCount + 1);
            }
            HashSet<string> used = new HashSet<string>();
            for (int i = 0; i < owned.Count; i++)
            {
                if (!string.IsNullOrEmpty(owned[i].name))
                {
                    used.Add(owned[i].name);
                }
            }
            List<string> free = new List<string>();
            for (int i = 0; i < pool.Length; i++)
            {
                if (!used.Contains(pool[i]))
                {
                    free.Add(pool[i]);
                }
            }
            if (free.Count > 0)
            {
                return free[UnityEngine.Random.Range(0, free.Count)];
            }
            int sameRace = 0;
            for (int i = 0; i < owned.Count; i++)
            {
                if (owned[i].race == race)
                {
                    sameRace++;
                }
            }
            return pool[UnityEngine.Random.Range(0, pool.Length)] + " #" + (sameRace + 1);
        }

        /// <summary>Display name for a wingman race ("Terrans",
        /// "Old Ones", ...).</summary>
        public static string RaceDisplayName(SpeciesId race)
        {
            return FactionData.SpeciesName(race);
        }

        // ---------- lounge connection (build #262, ONE roster) ----------

        /// <summary>Hire a lounge agent as a wingman (build #262 —
        /// the lounge hire goes through this store so there is ONE
        /// roster). The wingman is permanent ownership, NOT a
        /// 10-minute contract: no WingmanHireSeconds timer is recorded
        /// (the timer is a GoF2 rule, not adopted — design §1.1).
        /// Race comes from the agent's voice race, the ship is the
        /// first eligible ship for that race, the name is the agent's
        /// own name. Charges LoungeAgents.WingmanHirePrice (5,000 —
        /// the same figure as HireFeePerWingman) via
        /// GameManager.SpendCredits. Refuses when the 100-owned cap
        /// is reached. Returns false with a message on refusal; the
        /// caller shows the message.</summary>
        public static bool HireFromLounge(LoungeAgent agent, out string message)
        {
            EnsureSaveHooks();
            message = null;
            if (agent == null)
            {
                message = "No agent to hire.";
                return false;
            }
            if (OwnedCount >= MaxOwned)
            {
                message = "Your wingman roster is full (100). Dismiss a wingman to hire another.";
                return false;
            }
            SpeciesId race = LoungeAgents.SpeciesForVoiceRace(agent.VoiceRace);
            List<VehicleId> ships = EligibleShipsForRace(race);
            if (ships == null || ships.Count == 0)
            {
                message = "No ship is available for a " + RaceDisplayName(race) + " wingman.";
                return false;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || !gameManager.SpendCredits(LoungeAgents.WingmanHirePrice))
            {
                message = "Not enough credits to hire " + agent.Name + ".";
                return false;
            }
            WingmanSaveData wingman = new WingmanSaveData();
            wingman.race = race;
            wingman.shipId = ships[0];
            wingman.name = agent.Name;
            wingman.alive = true;
            owned.Add(wingman);
            message = agent.Name + " hired as a wingman.";
            return true;
        }
    }
}
