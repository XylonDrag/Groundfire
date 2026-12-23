namespace Groundfire
{
    /// <summary>
    /// Short origin tag for garage items that are not vehicles (Jesse,
    /// 2026-11-30): where a primary / secondary / turret weapon, a piece
    /// of equipment, or a commodity came from — the game its data was
    /// extracted from, or built in-game for Groundfire's own legacy
    /// goods. Same tag style as VehicleOrigin.cs ("GoF2", "GoF1",
    /// "Deep", "Built in-game"), shown next to the item name on the
    /// Weapons, Equip and Trading tabs, with a per-tab origin filter
    /// (ItemOriginFilter) so the user can view one game's items without
    /// scrolling the whole list.
    ///
    /// Derived from data already in the tree, never hand-typed per
    /// item: WeaponCatalogue / EquipmentCatalogue ids carry gof2_ /
    /// gof1_ / deep_ / gf_ prefixes (verified 2026-12-02: 80/18/16 weapons,
    /// 66/3/28/4 equipment — every catalogue id matches one of the
    /// four; gf_ is Groundfire-native, built in-game, like the legacy
    /// commodities); CommodityData ids are 0-7 legacy (Groundfire's own
    /// hand-tuned goods from the design doc), 8-93 GoF2, 94-95 GoF1
    /// (Medicine, Gemstones), 96-133 Deep. No weapon, equipment or commodity is a
    /// download or Jesse-made, so those two vehicle categories never
    /// occur here — the filter options per tab are only the origins
    /// that tab actually contains.
    ///
    /// Legacy-commodity note: seven of the eight legacy goods are
    /// Groundfire's own and tagged "Built in-game". Electronics
    /// (legacy id 6) IS GoF2's Electronics at GoF2's price (also
    /// GoF1, Deep and Space Commander goods under the same name),
    /// so since build #374 it is tagged "GoF2" — tagged Built
    /// in-game, the GoF2 origin filter hid it and Jesse could
    /// not find Electronics in the Commodities tab.
    ///
    /// Space Commander wares (build #374): ids 134-144 tag
    /// "Space Cmdr" (same short label as the vehicle category).
    /// SC's Water / Chemicals / Medicines / Electronics reuse
    /// existing ids and keep those rows' tags.
    /// </summary>
    public static class ItemOrigin
    {
        public const string GoF2 = "GoF2";
        public const string GoF1 = "GoF1";
        public const string Deep = "Deep";
        public const string BuiltInGame = "Built in-game";
        // Build #451 (Jesse): ALL new equipment (ground /
        // driving incl. dune gear, sky, space, underwater)
        // is categorized in the hangar under GroundFire.
        public const string GroundFire = "GroundFire";
        public const string SpaceCommander = "Space Cmdr";
        public const string Unknown = "Origin unknown";

        /// <summary>Origin tag for a catalogue weapon (any role —
        /// turrets are WeaponDefs too, so they are tagged by the same
        /// weapon origin). Never null.</summary>
        public static string ForWeapon(WeaponDef def)
        {
            if (def == null)
            {
                return Unknown;
            }
            return FromIdPrefix(def.Id);
        }

        /// <summary>Origin tag for a catalogue equipment item. Never
        /// null.</summary>
        public static string ForEquipment(EquipmentDef def)
        {
            if (def == null)
            {
                return Unknown;
            }
            return FromIdPrefix(def.Id);
        }

        /// <summary>Origin tag for a commodity, from its id band:
        /// 0-7 legacy (Groundfire's own, except Electronics id 6
        /// = GoF2's good, build #374), 8-93 GoF2, 94-95 GoF1,
        /// 96-133 Deep (2026-12-02 shop import), 134-144 Space
        /// Commander (2026-12-12, build #374).
        /// Never null.</summary>
        public static string ForCommodity(CommodityId id)
        {
            int v = (int)id;
            if (v == 6)
            {
                return GoF2;
            }
            if (v >= 0 && v <= 7)
            {
                return BuiltInGame;
            }
            if (v >= 8 && v <= 93)
            {
                return GoF2;
            }
            if (v >= 94 && v <= 95)
            {
                return GoF1;
            }
            if (v >= 96 && v <= 133)
            {
                return Deep;
            }
            // Build #474 (Jesse): sky commodities are
            // GroundFire-native, like the legacy goods.
            // Build #496: shot-fish pieces (240-252) are
            // GroundFire-native too.
            if (v >= 145 && v <= 252)
            {
                return BuiltInGame;
            }
            if (v >= 134 && v <= 144)
            {
                return SpaceCommander;
            }
            return Unknown;
        }

        /// <summary>Button label for a filter value. "Built in-game"
        /// is the full tag text; the filter bar is wide enough for it
        /// at font 18 (four buttons share ~600 px).</summary>
        public static string Label(ItemOriginFilter filter)
        {
            switch (filter)
            {
                case ItemOriginFilter.GoF2:
                    return GoF2;
                case ItemOriginFilter.GoF1:
                    return GoF1;
                case ItemOriginFilter.Deep:
                    return Deep;
                case ItemOriginFilter.BuiltInGame:
                    return BuiltInGame;
                case ItemOriginFilter.GroundFire:
                    return GroundFire;
                case ItemOriginFilter.SpaceCommander:
                    return SpaceCommander;
                default:
                    return "All";
            }
        }

        /// <summary>True when an item with this origin tag passes the
        /// filter. All passes everything; any other value passes only
        /// its own tag.</summary>
        public static bool Passes(ItemOriginFilter filter, string originTag)
        {
            if (filter == ItemOriginFilter.All)
            {
                return true;
            }
            return originTag == Label(filter);
        }

        private static string FromIdPrefix(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Unknown;
            }
            if (id.StartsWith("gof2_"))
            {
                return GoF2;
            }
            if (id.StartsWith("gof1_"))
            {
                return GoF1;
            }
            if (id.StartsWith("deep_"))
            {
                return Deep;
            }
            // Build #451 (Jesse): the new equipment sets are
            // GroundFire category in the hangar.
            if (id.StartsWith("gf_weapon_")
                || id.StartsWith("gf_scatter_")
                || id.StartsWith("gf_ground_")
                || id.StartsWith("gf_sky_")
                || id.StartsWith("gf_space_")
                || id.StartsWith("gf_underwater_"))
            {
                return GroundFire;
            }
            if (id.StartsWith("gf_"))
            {
                return BuiltInGame;
            }
            return Unknown;
        }
    }

    /// <summary>
    /// Origin filter for the Weapons / Equip / Trading tabs. One value
    /// per tab is kept on GarageUI (weaponsFilter / equipmentFilter /
    /// tradingFilter), so switching tabs keeps each tab's filter. The
    /// filter bar only offers the origins its tab actually contains
    /// (Weapons / Equip: All, GoF2, GoF1, Deep; Commodities: All,
    /// Built in-game, GoF2, GoF1, Deep, Space Cmdr).
    /// </summary>
    public enum ItemOriginFilter { All, GoF2, GoF1, Deep, BuiltInGame, SpaceCommander, GroundFire }
}
