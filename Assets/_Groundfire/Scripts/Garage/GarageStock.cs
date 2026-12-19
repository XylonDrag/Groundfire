namespace Groundfire
{
    /// <summary>
    /// Garage/station vehicle stock by faction (Jesse, build #412):
    /// Terran, Vossk, Nivelian and Midorian hangars/stations stock
    /// primarily their own faction's ships with a random miscellany
    /// of others; the Void stocks only Void ships; Dune stocks ONLY
    /// Dune vehicles; underwater stations stock only underwater
    /// vehicles; every other hangar/station stocks a random mixture.
    /// Owned vehicles, the current vehicle and the Cloud Cutter
    /// starter are always listed everywhere, so stock can never
    /// strand the player away from a vehicle they own or fly.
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
            switch (KindForTown(town))
            {
                case StockKind.Terran:
                    return "Stock here: primarily Terran ships, plus a random miscellany. Owned vehicles always listed.";
                case StockKind.Vossk:
                    return "Stock here: primarily Vossk ships, plus a random miscellany. Owned vehicles always listed.";
                case StockKind.Nivelian:
                    return "Stock here: primarily Nivelian ships, plus a random miscellany. Owned vehicles always listed.";
                case StockKind.Midorian:
                    return "Stock here: primarily Midorian ships, plus a random miscellany. Owned vehicles always listed.";
                case StockKind.Void:
                    return "Stock here: Void ships only. Owned vehicles always listed.";
                case StockKind.Dune:
                    return "Stock here: Dune vehicles only. Owned vehicles always listed.";
                case StockKind.Underwater:
                    return "Stock here: underwater vehicles only. Owned vehicles always listed.";
                default:
                    return "Stock here: a random mixture of vehicles. Owned vehicles always listed.";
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

        public static bool IsStocked(VehicleId id, TownId town,
            bool ownedOrCurrent)
        {
            if (town == TownId.VoidBossStation) return true;
            if (ownedOrCurrent || id == VehicleId.CloudCutter) return true;
            StockKind kind = KindForTown(town);
            // Oscar Mayer Wienermobile (Jesse 2026-12-19):
            // regular and faction garages only — not Void,
            // Dune or water garages (their only-own rules
            // stand). Owned/current handled above.
            if (id == VehicleId.OscarMayerWienermobile)
                return kind != StockKind.Void
                    && kind != StockKind.Dune
                    && kind != StockKind.Underwater;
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
                case StockKind.Other:
                    return Roll(town, (int)id) < 220;
                default:
                    if (faction == kind) return true;
                    return Roll(town, (int)id) < MiscPerMille(kind);
            }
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
            return def != null
                && (town == TownId.VoidBossStation || !def.NotBuyable)
                && IsItemStocked(def.Id, def.Name, town, owned);
        }

        public static bool IsEquipmentStocked(EquipmentDef def,
            TownId town, bool owned)
        {
            return def != null
                && IsItemStocked(def.Id, def.Name, town, owned);
        }

        public static bool IsCommodityStocked(CommodityId commodity,
            TownId town, bool owned)
        {
            // Build #416 (Jesse: Khador Drive requires Energy
            // Cells like GoF2): cells are the drive's fuel, so
            // every garage/station stocks them (Jewel's call) —
            // random stock must never strand the drive.
            if (commodity == CommodityId.EnergyCells) return true;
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
            if (ownedOrCurrent || town == TownId.VoidBossStation) return true;
            StockKind kind = KindForTown(town);
            // Mods carry no faction data: they join the miscellany /
            // random mixture, never the Void/Dune/underwater-only lists.
            switch (kind)
            {
                case StockKind.Void:
                case StockKind.Dune:
                case StockKind.Underwater:
                    return false;
                case StockKind.Other:
                    return Roll(town, StringSalt(def.Id)) < 220;
                default:
                    return Roll(town, StringSalt(def.Id))
                        < MiscPerMille(kind);
            }
        }
    }
}
