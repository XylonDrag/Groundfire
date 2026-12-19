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
                || id == VehicleId.ShadowScout;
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
            if (ownedOrCurrent || id == VehicleId.CloudCutter) return true;
            StockKind kind = KindForTown(town);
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

        public static bool IsModStocked(ModVehicleDef def, TownId town,
            bool ownedOrCurrent)
        {
            if (def == null) return false;
            if (ownedOrCurrent) return true;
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
