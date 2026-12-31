using System;
using System.Collections.Generic;

using System;
using System.Collections.Generic;

namespace Groundfire
{
    /// <summary>
    /// Garage/station vehicle stock by faction (Jesse, build #412):
    /// Terran, Vossk, Nivelian and Midorian hangars/stations stock
    /// primarily their own faction's ships with a random miscellany
    /// of others; the Void stocks only Void ships; Dune stocks ONLY
    /// Dune vehicles; underwater stations stock only underwater
    /// vehicles; every other hangar/station stocks a random mixture.
    /// Owned vehicles list only where docked/stored (v496,
    /// Jesse — not carried everywhere); the current vehicle
    /// always lists.
    /// "Random" is a stable per-town hash: a given station's misc
    /// selection is the same on every visit (no reshuffle per open),
    /// but differs station to station.
    /// </summary>
    public static class GarageStock
    {
        public enum StockKind
        {
            Terran, Vossk, Nivelian, Midorian, Void, Dune,
            Underwater, Other
        }

        public static StockKind KindForTown(TownId town)
        {
            string name = town.ToString();
            if (name.Contains("WaterStation") || name.Contains("DeepStation"))
                return StockKind.Underwater;
            WorldId world = WorldData.WorldOf(town);
            switch (WorldMaterials.FactionBuildingKind(world))
            {
                case "Terran":
                case "Colonial": return StockKind.Terran;
                case "Vossk": return StockKind.Vossk;
                case "Nivelian": return StockKind.Nivelian;
                case "Midorian": return StockKind.Midorian;
                case "Void": return StockKind.Void;
                case "Dune": return StockKind.Dune;
                default: return StockKind.Other;
            }
        }

        public static string Describe(TownId town)
        {
            if (town == TownId.VoidBossStation)
                return "Stock here: EVERYTHING — every vehicle, weapon, equipment item and commodity in the game.";
            if (town == TownId.KaamoJackpot)
                return "Stock here: Kaamo Club — every vehicle for sale. Owned vehicles list only where docked/stored.";
            if (town == TownId.KaamoJackpot)
                return "Stock here: Kaamo Club — every vehicle for sale. Owned vehicles list only where docked/stored.";
            switch (KindForTown(town))
            {
                case StockKind.Terran:
                    return "Stock here: 15 vehicles for sale — primarily Terran ships, plus a random miscellany. Owned vehicles list only where docked/stored.";
                case StockKind.Vossk:
                    return "Stock here: 15 vehicles for sale — primarily Vossk ships, plus a random miscellany. Owned vehicles list only where docked/stored.";
                case StockKind.Nivelian:
                    return "Stock here: 15 vehicles for sale — primarily Nivelian ships, plus a random miscellany. Owned vehicles list only where docked/stored.";
                case StockKind.Midorian:
                    return "Stock here: 15 vehicles for sale — primarily Midorian ships, plus a random miscellany. Owned vehicles list only where docked/stored.";
                case StockKind.Void:
                    return "Stock here: Void ships only, up to 15 for sale. Owned vehicles list only where docked/stored.";
                case StockKind.Dune:
                    return "Stock here: Dune vehicles only, up to 15 for sale. Owned vehicles list only where docked/stored.";
                case StockKind.Underwater:
                    return "Stock here: underwater vehicles only, up to 15 for sale. Owned vehicles list only where docked/stored.";
                default:
                    return "Stock here: 15 vehicles for sale — a random mixture. Owned vehicles list only where docked/stored.";
            }
        }

        // Faction pool of a built-in vehicle, or Other. GoF2 ships
        // carry their faction in spec data (VehicleOrigin.FactionFor);
        // GoF3 hulls carry it in the enum name (Gof3Terran000 etc.);
        // Void/Dune/underwater are explicit sets.
        public static StockKind FactionOf(VehicleId id)
        {
            if (IsDuneVehicle(id)) return StockKind.Dune;
            if (VehicleOrigin.IsSubmarine(id)) return StockKind.Underwater;
            if (IsVoidVehicle(id)) return StockKind.Void;
            string name = id.ToString();
            if (name.StartsWith("Gof3Terran")) return StockKind.Terran;
            if (name.StartsWith("Gof3Vossk")) return StockKind.Vossk;
            if (name.StartsWith("Gof3Nivelian")) return StockKind.Nivelian;
            string faction = VehicleOrigin.FactionFor(id);
            if (faction.Contains("Terran")) return StockKind.Terran;
            if (faction.Contains("Vossk")) return StockKind.Vossk;
            if (faction.Contains("Nivelian")) return StockKind.Nivelian;
            if (faction.Contains("Midorian") || faction.Contains("Pirate"))
                return StockKind.Midorian;
            if (faction.Contains("Void")) return StockKind.Void;
            return StockKind.Other;
        }

        public static bool IsVoidVehicle(VehicleId id)
        {
            return id == VehicleId.VoidNecro
                || id == VehicleId.VoidCommandShip
                || id == VehicleId.VoidCarrierV2
                || id == VehicleId.Gof2VoidX
                || id == VehicleId.ShadowShip
                || id == VehicleId.ShadowVessel
                || id == VehicleId.ShadowScout
                || id == VehicleId.VoidDragonBossShip;
        }

        public static bool IsDuneVehicle(VehicleId id)
        {
            return id == VehicleId.Ornithopter
                || id == VehicleId.DuneHarvester;
        }

        // Miscellany rate (per mille of the non-faction roster) tuned
        // so faction ships are roughly 70% of a faction garage's
        // for-sale stock: misc count ~= 3/7 of the faction pool.
        private static int MiscPerMille(StockKind kind)
        {
            switch (kind)
            {
                case StockKind.Terran: return 60;
                case StockKind.Vossk: return 40;
                case StockKind.Nivelian: return 45;
                case StockKind.Midorian: return 30;
                default: return 0;
            }
        }

        // Stable hash in [0,1000): same station + vehicle, same answer.
        private static int Roll(TownId town, int salt)
        {
            unchecked
            {
                int h = (int)town * 374761393 + salt * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) % 1000;
            }
        }

        private static int StringSalt(string s)
        {
            unchecked
            {
                int h = 17;
                if (s != null)
                    for (int i = 0; i < s.Length; i++) h = h * 31 + s[i];
                return h;
            }
        }

        // ---- Build #417: only 15 vehicles for sale (Jesse
        // 2026-12-19, Rustport screenshot For Sale (385)) ----
        // Every hangar except the Void Boss hangar and the
        // Kaamo Club hangar stocks at most 15 unowned vehicles.
        // The selection is a stable per-town ranking of the
        // eligible pool (build #412 faction rules), built-ins
        // and mods together, so the same hangar shows the same
        // 15 on every visit; buying one lets the next ranked
        // vehicle take its place. Owned/current vehicles are
        // always listed on top of the 15 — they are not for
        // sale. The Cloud Cutter ranks first when unowned, so
        // the starter stays buyable everywhere (as before).
        public const int MaxForSaleVehicles = 15;

        public static bool UnlimitedVehicleStock(TownId town)
        {
            return town == TownId.VoidBossStation
                || town == TownId.KaamoJackpot;
        }

        // 2026-12-24 (Jesse): the whole die-cast collection
        // shows at Kaamo and Thynome (and the boss hangar).
        private static bool DieCastShowAllTown(TownId town)
        {
            return UnlimitedVehicleStock(town)
                || town == TownId.ThynomePort;
        }

        public static bool IsOwnedHere(VehicleId id, TownId town)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.OwnedVehicles == null) return false;
            if (string.IsNullOrEmpty(ModManager.SelectedModId)
                && gm.CurrentVehicle == id) return true;
            // 2026-12-24 (Jesse): only 18 Hot Wheels showed at
            // Kaamo — the whole die-cast collection lists there
            // (owned or not, docked anywhere, ground or space
            // twin), so an owned car is never hidden there.
            if (DieCastCatalog.IsDieCast(id)
                && DieCastShowAllTown(town)
                && IsOwnedBuiltin(id)) return true;
            // Save15 fleet sits at the Kaamo + Thynome SPACE
            // stations: their ground-town twins do not list it.
            if ((town == TownId.KaamoJackpot || town == TownId.ThynomePort)
                && !JumpGateSystem.IsInSpace) return false;
            for (int i = 0; i < gm.OwnedVehicles.Count; i++)
            {
                VehicleSaveData e = gm.OwnedVehicles[i];
                if (e != null && e.id == id
                    && e.dockedTownPlusOne == (int)town + 1) return true;
            }
            return KaamoClubStorage.IsVehicleStoredAt(id, town);
        }

        public static bool IsModOwnedHere(string modId, TownId town)
        {
            if (ModManager.SelectedModId == modId) return true;
            if ((town == TownId.KaamoJackpot || town == TownId.ThynomePort)
                && !JumpGateSystem.IsInSpace) return false;
            if (ModManager.DockedTownPlusOne(modId) == (int)town + 1)
                return true;
            return KaamoClubStorage.IsModStoredAt(modId, town);
        }

        private static bool IsOwnedBuiltin(VehicleId id)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.OwnedVehicles == null) return false;
            for (int i = 0; i < gm.OwnedVehicles.Count; i++)
            {
                if (gm.OwnedVehicles[i] != null
                    && gm.OwnedVehicles[i].id == id)
                    return true;
            }
            return false;
        }

        // Eligible for this town's for-sale pool at all (the
        // build #412 rules, without the old miscellany roll —
        // the 15-ranking below replaces it). Tier 0 = the
        // town's own faction (or every eligible vehicle at a
        // non-faction garage), tier 1 = miscellany.
        private static bool EligibleForSale(VehicleId id, TownId town,
            out int tier)
        {
            tier = 0;
            // v600 (Jesse, 2026-12-28): Stranger Things vehicles
            // are purchase-only on the Stranger Things planet.
            if (id == VehicleId.JimHopperPoliceBlazer || id == VehicleId.SurferBoyPizzaVan || id == VehicleId.MurraysTruck || id == VehicleId.BillysBlueCamaro)
                return IsStrangerExclusiveAt(id, town);
            if (id == VehicleId.CloudCutter) return true;
            StockKind kind = KindForTown(town);
            // Oscar Mayer Wienermobile (Jesse 2026-12-19) and
            // X-Wing T-65B (build #445): regular and faction
            // garages only — not Void, Dune or water garages
            // (their only-own rules stand). Owned/current
            // always listed (caller), Kaamo/Void Boss stock
            // everything (UnlimitedVehicleStock).
            if (id == VehicleId.OscarMayerWienermobile
                || id == VehicleId.JamesBondLotusEsprit
                || id == VehicleId.JamesBondLotusEspritOriginal
                || id == VehicleId.GreenRangerCar
                || id == VehicleId.RedRangerCar
                || id == VehicleId.XWingT65B
                || id == VehicleId.TieFighter)
            {
                tier = 1;
                return kind != StockKind.Void
                    && kind != StockKind.Dune
                    && kind != StockKind.Underwater;
            }
            StockKind faction = FactionOf(id);
            // Water vehicles stock ONLY at water stations, and
            // water stations stock only water vehicles (Jesse).
            if (faction == StockKind.Underwater)
                return kind == StockKind.Underwater;
            switch (kind)
            {
                case StockKind.Void: return faction == StockKind.Void;
                case StockKind.Dune: return faction == StockKind.Dune;
                case StockKind.Underwater:
                    return faction == StockKind.Underwater;
                case StockKind.Other: return true;
                default:
                    tier = faction == kind ? 0 : 1;
                    return true;
            }
        }

        private static bool ModEligibleForSale(ModVehicleDef def,
            TownId town, out int tier)
        {
            tier = 0;
            if (def == null) return false;
            StockKind kind = KindForTown(town);
            // Mods carry no faction data: miscellany at faction
            // garages, the random mixture elsewhere, never the
            // Void/Dune/underwater-only lists.
            switch (kind)
            {
                case StockKind.Void:
                case StockKind.Dune:
                case StockKind.Underwater:
                    return false;
                case StockKind.Other:
                    return true;
                default:
                    tier = 1;
                    return true;
            }
        }

        private class SaleCandidate
        {
            public VehicleId Id;
            public string ModId; // null = built-in
            public int Tier;
            public int Roll;
        }

        private static TownId s_saleTown;
        private static string s_saleKey;
        private static HashSet<VehicleId> s_saleBuiltins;
        private static HashSet<string> s_saleMods;

        // The town's for-sale selection (<= 15), cached against
        // the owned sets so buy/sell re-ranks at once.
        private static void EnsureSaleSelection(TownId town)
        {
            string key = "";
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.OwnedVehicles != null)
            {
                for (int i = 0; i < gm.OwnedVehicles.Count; i++)
                {
                    if (gm.OwnedVehicles[i] != null)
                        key += (int)gm.OwnedVehicles[i].id + ",";
                }
            }
            key += "|";
            for (int i = 0; i < ModManager.Mods.Count; i++)
            {
                ModVehicleDef def = ModManager.Mods[i];
                if (def != null)
                    key += def.Id + (ModManager.IsOwned(def.Id) ? "*" : "") + ",";
            }
            if (s_saleBuiltins != null && s_saleTown == town
                && s_saleKey == key)
                return;
            s_saleTown = town;
            s_saleKey = key;
            s_saleBuiltins = new HashSet<VehicleId>();
            s_saleMods = new HashSet<string>();
            List<SaleCandidate> pool = new List<SaleCandidate>();
            foreach (VehicleId id in Enum.GetValues(typeof(VehicleId)))
            {
                if (IsOwnedBuiltin(id)) continue;
                int tier;
                if (!EligibleForSale(id, town, out tier)) continue;
                pool.Add(new SaleCandidate
                {
                    Id = id,
                    ModId = null,
                    Tier = id == VehicleId.CloudCutter ? -1 : tier,
                    Roll = Roll(town, (int)id)
                });
            }
            for (int i = 0; i < ModManager.Mods.Count; i++)
            {
                ModVehicleDef def = ModManager.Mods[i];
                if (def == null || ModManager.IsOwned(def.Id)) continue;
                int tier;
                if (!ModEligibleForSale(def, town, out tier)) continue;
                pool.Add(new SaleCandidate
                {
                    Id = VehicleId.CloudCutter,
                    ModId = def.Id,
                    Tier = tier,
                    Roll = Roll(town, StringSalt(def.Id))
                });
            }
            pool.Sort(delegate (SaleCandidate a, SaleCandidate b)
            {
                if (a.Roll != b.Roll) return a.Roll - b.Roll;
                string an = a.ModId ?? a.Id.ToString();
                string bn = b.ModId ?? b.Id.ToString();
                return string.CompareOrdinal(an, bn);
            });
            // Faction garages: up to 11 own + up to 4 miscellany
            // (the old ~70/30 split, Jewel's call), then fill
            // any shortfall from either tier in rank order.
            StockKind kind = KindForTown(town);
            bool factionGarage = kind == StockKind.Terran
                || kind == StockKind.Vossk
                || kind == StockKind.Nivelian
                || kind == StockKind.Midorian;
            int ownQuota = factionGarage ? 11 : MaxForSaleVehicles;
            int miscQuota = factionGarage ? 4 : 0;
            int own = 0, misc = 0, taken = 0;
            for (int pass = 0; pass < 2 && taken < MaxForSaleVehicles; pass++)
            {
                for (int i = 0; i < pool.Count
                    && taken < MaxForSaleVehicles; i++)
                {
                    SaleCandidate c = pool[i];
                    bool already = c.ModId != null
                        ? s_saleMods.Contains(c.ModId)
                        : s_saleBuiltins.Contains(c.Id);
                    if (already) continue;
                    if (pass == 0)
                    {
                        if (c.Tier <= 0 && own >= ownQuota) continue;
                        if (c.Tier > 0 && misc >= miscQuota) continue;
                    }
                    if (c.ModId != null) s_saleMods.Add(c.ModId);
                    else s_saleBuiltins.Add(c.Id);
                    if (c.Tier <= 0) own++; else misc++;
                    taken++;
                }
            }
        }

        // 2026-12-25 (Jesse): the extra starting vehicle is
        // free at Dusthaven — always listed there (on top of
        // the 15 for sale) and priced FREE there, so existing
        // saves can pick it up at Dusthaven too. Everywhere
        // else its normal price/stock rules stand.
        public static bool IsFreeStarterAt(VehicleId id, TownId town)
        {
            return id == VehicleId.Batmobile && town == TownId.Dusthaven;
        }

        public static int EffectivePrice(VehicleId id, TownId town)
        {
            return IsFreeStarterAt(id, town)
                ? 0 : VehicleData.Get(id).Price;
        }

        // v600 (Jesse, 2026-12-28): all Stranger Things
        // vehicles purchase only on the Stranger Things
        // planet — its ground towns + sky Highport (not the
        // water/deep/mine stations, whose only-own rules
        // stand), never Void Boss unlimited stock.
        // v621 (Jesse, 2026-12-29): also buyable at the
        // Kaamo Club station.
        // Owned copies list where docked/stored as usual.
        public static bool IsStrangerExclusiveAt(VehicleId id, TownId town)
        {
            if (id != VehicleId.JimHopperPoliceBlazer && id != VehicleId.SurferBoyPizzaVan && id != VehicleId.MurraysTruck && id != VehicleId.BillysBlueCamaro) return false;
            if (town == TownId.KaamoJackpot)
                return JumpGateSystem.IsInSpace;
            if (WorldData.WorldOf(town) != WorldId.StrangerThings) return false;
            int slot = WorldData.GenericTownSlot(town);
            return slot == 0 || slot == 1 || slot == 2 || slot == 4
                || (slot >= 14 && slot <= 18);
        }

        public static bool IsStocked(VehicleId id, TownId town,
            bool ownedOrCurrent)
        {
            // v645: capital band 392-398 are NPC hulls, not
            // garage vehicles (capital purchase is Jesse's
            // pending call) — they were 7 of the 9 "For Sale"
            // at Kaamo on slot 15, with no row in the list.
            if ((int)id >= 392 && (int)id <= 398)
                return IsOwnedBuiltin(id) && IsOwnedHere(id, town);
            if (id == VehicleId.JimHopperPoliceBlazer || id == VehicleId.SurferBoyPizzaVan || id == VehicleId.MurraysTruck || id == VehicleId.BillysBlueCamaro)
                return IsStrangerExclusiveAt(id, town)
                    || (IsOwnedBuiltin(id) && IsOwnedHere(id, town));
            if (IsFreeStarterAt(id, town) && !IsOwnedBuiltin(id))
                return true;
            // 2026-12-24 (Jesse): every die-cast car shows at
            // Kaamo / the unlimited hangars, owned or for sale.
            if (DieCastCatalog.IsDieCast(id)
                && DieCastShowAllTown(town)) return true;
            if (UnlimitedVehicleStock(town))
            {
                // v645 (Jesse, 2026-12-30): Kaamo Club / Void Boss
                // stock EVERY vehicle for sale, owned ones
                // included — on slot 15 (653 owned) For Sale read
                // only the 9 unowned. Owned-elsewhere still does
                // not list under All/Owned (PassesVehicleOwnership
                // keeps the v496 docked-here rule there); the
                // Stranger-exclusive gate above still stands.
                return true;
            }
            // v496 (Jesse): owned vehicles are not carried
            // everywhere — only current / docked here / stored
            // here list. Others stay at their station.
            if (IsOwnedBuiltin(id)) return IsOwnedHere(id, town);
            EnsureSaleSelection(town);
            return s_saleBuiltins.Contains(id);
        }


        // ---- Build #413 item stock (Jesse 2026-12-18) ----
        // "All garages and stations should have random weapons
        // equipment and commodities. With the exception of faction
        // worlds they should carry primarily their own."
        // Items carry no faction field in the catalogues, so each
        // item has a faction AFFINITY: explicit where the data
        // names one (Signature: X equipment, GoF1 Vossk weapons,
        // system-named drinks/goods, Void crystals/essence),
        // otherwise a stable hash split across the four factions
        // (Jewel's call, flagged). A faction garage stocks ALL of
        // its own-affinity items plus a random miscellany of the
        // rest (~65-70% own); every other garage/station (incl.
        // Void, Dune, underwater -- the vehicle-only rules do not
        // extend to items) stocks a random ~40% selection. Same
        // stable per-town hash as vehicles: same station, same
        // stock every visit, different station to station.
        // Owned/fitted/in-cargo items are ALWAYS listed, so stock
        // can never strand fitting or selling what you hold.
        public static StockKind ItemAffinity(string id, string name)
        {
            string n = name ?? "";
            if (n.Contains("Signature: Terran")) return StockKind.Terran;
            if (n.Contains("Signature: Vossk")) return StockKind.Vossk;
            if (n.Contains("Signature: Nivelian")) return StockKind.Nivelian;
            if (n.Contains("Signature: Midorian")) return StockKind.Midorian;
            if (n.Contains("Signature: Void")) return StockKind.Void;
            if (n.Contains("Signature: Dune")) return StockKind.Dune;
            if (n.Contains("Signature: Dune")) return StockKind.Dune;
            if (n.Contains("Signature: Dune")) return StockKind.Dune;
            if (n.Contains("Signature: Dune")) return StockKind.Dune;
            if (n.Contains("Vossk") || n.Contains("V'ikka")
                || n.Contains("S'kloptorr") || n.Contains("Y'mirr")
                || n.Contains("Oom'bak") || n.Contains("K'ontrr")
                || n.Contains("Ni'mrrod")) return StockKind.Vossk;
            if (n.Contains("Suteo") || n.Contains("Behén")
                || n.Contains("Weymire") || n.Contains("Nesla"))
                return StockKind.Nivelian;
            if (n.Contains("Eanya") || n.Contains("Mido"))
                return StockKind.Midorian;
            if (n.Contains("Pan Whiskey") || n.Contains("Wolf-Reiser")
                || n.Contains("Aquila") || n.Contains("Buntta")
                || n.Contains("Union") || n.Contains("Vulpes")
                || n.Contains("Magnetar") || n.Contains("Prospero")
                || n.Contains("Pescal") || n.Contains("Augmenta"))
                return StockKind.Terran;
            if (n.Contains("Void Crystal") || n.Contains("Void Essence"))
                return StockKind.Void;
            int roll = Roll(0, StringSalt(id) ^ 0x2c1b);
            if (roll < 220) return StockKind.Terran;
            if (roll < 440) return StockKind.Vossk;
            if (roll < 660) return StockKind.Nivelian;
            if (roll < 880) return StockKind.Midorian;
            return StockKind.Other;
        }

        public static bool IsItemStocked(string id, string name,
            TownId town, bool owned)
        {
            if (owned || town == TownId.VoidBossStation) return true;
            StockKind kind = KindForTown(town);
            int salt = StringSalt(id) ^ 0x51ab;
            switch (kind)
            {
                case StockKind.Terran:
                case StockKind.Vossk:
                case StockKind.Nivelian:
                case StockKind.Midorian:
                    if (ItemAffinity(id, name) == kind) return true;
                    return Roll(town, salt) < 120;
                default:
                    return Roll(town, salt) < 400;
            }
        }

        public static bool IsWeaponStocked(WeaponDef def, TownId town,
            bool owned)
        {
            if (def == null)
            {
                return false;
            }
            // Build #452 (Jesse): GroundFire scatter guns
            // stocked at every regular / faction garage (same
            // gate as the GroundFire equipment, build #451),
            // never Void / Dune / water unless owned; Void
            // Boss stocks all. (Stock gate is Jewel's call.)
            // Build #460: new GroundFire weapons stocked like
            // the scatter guns; underwater weapons also at
            // water stations (Jewel's call, equipment pattern).
            if (def.Id != null && def.Id.StartsWith(
                    "gf_weapon_", System.StringComparison.Ordinal))
            {
                if (owned || town == TownId.VoidBossStation)
                {
                    return true;
                }
                StockKind wkind = KindForTown(town);
                if (wkind == StockKind.Void
                    || wkind == StockKind.Dune)
                {
                    return false;
                }
                if (wkind == StockKind.Underwater)
                {
                    return def.Id.StartsWith(
                        "gf_weapon_underwater_",
                        System.StringComparison.Ordinal);
                }
                return true;
            }
            if (def.IsScatterGun)
            {
                if (owned || town == TownId.VoidBossStation)
                {
                    return true;
                }
                StockKind kind = KindForTown(town);
                return kind != StockKind.Void
                    && kind != StockKind.Dune
                    && kind != StockKind.Underwater;
            }
            return (town == TownId.VoidBossStation || !def.NotBuyable)
                && IsItemStocked(def.Id, def.Name, town, owned);
        }

        public static bool IsEquipmentStocked(EquipmentDef def,
            TownId town, bool owned)
        {
            if (def == null)
            {
                return false;
            }
            // Build #451 (Jesse): the new GroundFire equipment
            // is stocked at every regular / faction garage (so
            // it can be found and bought), never at Void /
            // Dune stations; underwater gear also at water
            // stations, the rest not there. Owned always
            // listed, Void Boss stocks everything.
            // (Stock gate is Jewel's call.)
            if (EquipmentCatalogue.IsNewGroundFireEquipment(def))
            {
                if (owned || town == TownId.VoidBossStation)
                {
                    return true;
                }
                StockKind kind = KindForTown(town);
                // Build #495 (Jesse): Dune gear stocks at Dune
                // stations, Mine gear at the mine stations
                // (both also at regular garages below).
                if (kind == StockKind.Dune)
                {
                    return def.Id.Contains("_dune_");
                }
                if (kind == StockKind.Void)
                {
                    return false;
                }
                string tn = town.ToString();
                if (def.Id.Contains("_minegear_")
                    && (tn.Contains("MineCentral")
                        || tn.Contains("MineWestDrift")
                        || tn.Contains("MineEastDrift")))
                {
                    return true;
                }
                if (kind == StockKind.Underwater)
                {
                    return def.Id.StartsWith("gf_underwater_",
                        System.StringComparison.Ordinal);
                }
                return true;
            }
            return IsItemStocked(def.Id, def.Name, town, owned);
        }

        public static bool IsCommodityStocked(CommodityId commodity,
            TownId town, bool owned)
        {
            // Build #416 (Jesse: Khador Drive requires Energy
            // Cells like GoF2): cells are the drive's fuel, so
            // every garage/station stocks them (Jewel's call) —
            // random stock must never strand the drive.
            if (commodity == CommodityId.EnergyCells) return true;
            // Build #474 (Jesse): sky commodities are always
            // stocked at sky stations (their harvest market);
            // elsewhere the usual random stock applies.
            int cid = (int)commodity;
            // Build #475 (Jesse): spice always stocked on
            // Arrakis (its harvest market) and sellable
            // everywhere owned; mine minerals always stocked
            // at the mine stations.
            if (cid == 205)
            {
                if (owned) return true;
                return town.ToString().StartsWith("Arrakis");
            }
            if (cid >= 206 && cid <= 239)
            {
                if (owned) return true;
                string mn = town.ToString();
                return mn.Contains("MineCentral")
                    || mn.Contains("MineWestDrift")
                    || mn.Contains("MineEastDrift");
            }
            // Build #496 (Jesse): shot-fish pieces are always
            // stocked at water / deep stations (their harvest
            // market, like the underwater commodities);
            // elsewhere the usual random stock applies, and
            // owned pieces list everywhere (IsItemStocked).
            if (cid >= 240 && cid <= 252)
            {
                string fn = town.ToString();
                if (fn.Contains("WaterStation")
                    || fn.Contains("DeepStation"))
                {
                    return true;
                }
            }
            if (cid >= 145 && cid <= 204)
            {
                string tn = town.ToString();
                bool skyTown = tn.Contains("SkyStation");
                bool waterTown = tn.Contains("WaterStation")
                    || tn.Contains("DeepStation");
                bool spaceTown = tn.Contains("Station")
                    && !skyTown && !waterTown;
                bool groundTown = !tn.Contains("Station");
                if (cid <= 159 && skyTown) return true;
                if (cid >= 160 && cid <= 174 && waterTown)
                    return true;
                if (cid >= 175 && cid <= 189 && groundTown)
                    return true;
                if (cid >= 190 && spaceTown) return true;
            }
            return IsItemStocked("commodity_" + (int)commodity,
                CommodityData.DisplayName(commodity), town, owned);
        }

        public static string DescribeItems(TownId town)
        {
            if (town == TownId.VoidBossStation)
                return "Stock here: EVERYTHING — every weapon, equipment item and commodity in the game.";
            switch (KindForTown(town))
            {
                case StockKind.Terran:
                    return "Stock here: primarily Terran weapons, equipment and commodities, plus a random miscellany. Owned items always listed.";
                case StockKind.Vossk:
                    return "Stock here: primarily Vossk weapons, equipment and commodities, plus a random miscellany. Owned items always listed.";
                case StockKind.Nivelian:
                    return "Stock here: primarily Nivelian weapons, equipment and commodities, plus a random miscellany. Owned items always listed.";
                case StockKind.Midorian:
                    return "Stock here: primarily Midorian weapons, equipment and commodities, plus a random miscellany. Owned items always listed.";
                default:
                    return "Stock here: a random selection of weapons, equipment and commodities. Owned items always listed.";
            }
        }

        public static bool IsModStocked(ModVehicleDef def, TownId town,
            bool ownedOrCurrent)
        {
            if (def == null) return false;
            // v645 (Jesse): unlimited hangars stock every mod
            // vehicle for sale too, owned ones included.
            if (UnlimitedVehicleStock(town)) return true;
            if (ModManager.IsOwned(def.Id))
                return IsModOwnedHere(def.Id, town);
            EnsureSaleSelection(town);
            return s_saleMods.Contains(def.Id);
        }
    }
}
