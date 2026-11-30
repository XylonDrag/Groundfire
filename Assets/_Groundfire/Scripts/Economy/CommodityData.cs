using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Static commodity table (DESIGN.md section 4).
    /// Base prices and per-town multipliers. CommodityId / TownId enums live
    /// in Enums.cs (W1) and are referenced here, never redefined.
    ///
    /// 2026-11-30 (Jesse: "Add all equipment and commodities from Galaxy on
    /// Fire 2"): the 8 invented commodities (ids 0-7) are kept EXACTLY where
    /// they were — their values are stored in saves and must never move — and
    /// all 87 GoF2 commodities are appended after them. One GoF2 good needed
    /// no new id: GoF2's "Electronics" is the legacy id 6 under the same name,
    /// so its base price is now the GoF2 one (400, was the invented 90) and the
    /// other 86 GoF2 goods take ids 8-93, and the 2 Galaxy on Fire 1
    /// goods with no GoF2 equivalent (Medicine, Gemstones) take ids
    /// 94-95. Total CommodityCount is 96. GoF1's other 5 commodities
    /// need no new id: Electronics IS legacy id 6, Energy cells =
    /// GoF2 EnergyCells, Nanotec = GoF2 Nanotech, Chemicals and
    /// Biowaste exist under the same names.
    ///
    /// SOURCE (read, not invented): items_42
    /// (~/workspace/user/files/items_42_4eoj.bin, 233 records; Type 4 =
    /// Commodity, 87 records; names from the Item Mod Builder v2.html NAMES
    /// array, which come from gb.lang). Base price = the items_42 min price
    /// (fid 7), the same source the weapons catalogue uses. Two GoF2 price
    /// bands exist (stock iOS vs items_42 Android HD); items_42 is used here
    /// so commodities stay on the same scale as the weapons and equipment.
    /// Secure Container / Secure Cabin are $0 in both bins — mission-only
    /// items, never sold; the Trading tab skips price-0 goods (see GarageUI).
    ///
    /// Per-town multipliers: the 8 legacy rows are unchanged (the hand-tuned
    /// table from the design doc). The 86 GoF2 rows come from a category table
    /// (below) — GoF2 has per-station price RANGES, not town multipliers, so
    /// any multiplier scheme is a Groundfire adaptation, not GoF2 canon; the
    /// categories keep the flavour (water cheap at the rig / deep station and
    /// dear at the sky station, energy cheap on the rig, luxuries dear
    /// everywhere remote, shady goods cheapest at the deep station).
    /// Column order = TownId order (Dusthaven, IronFlats, Rustport, OilRig,
    /// SkyStation, WaterStation). The space dock garage reports Town =
    /// Dusthaven, so there is no seventh column. The eight ocean stations
    /// (2026-11-30: TownIds 6-13) share the WaterStation column (index 5)
    /// — no new price data invented; TownMultiplier maps any town index
    /// above 5 onto column 5. The five new-region towns (TownIds 14-18)
    /// and the three mine stations (TownIds 19-21) share it the same way.
    /// </summary>
    public static class CommodityData
    {
        public const int CommodityCount = 96;

        private static readonly int[] basePrices = new int[]
        {
            12,   // Scrap Metal (legacy id 0)
            40,   // Fuel Cells (legacy id 1)
            25,   // Food Rations (legacy id 2)
            60,   // Med Kits (legacy id 3)
            55,   // Machine Parts (legacy id 4)
            8,   // Water (legacy id 5)
            400,   // Electronics (legacy id 6)
            150,   // Luxuries (legacy id 7)
            10,   // Drinking Water
            50,   // Medical Supplies
            5,   // Space Waste
            1200,   // Artefacts
            2700,   // Rare Animals
            3800,   // Rare Plants
            20,   // Drugs
            1070,   // Luxury
            30,   // Premium Food
            3,   // Basic Food
            4200,   // Organs
            22000,   // Vossk Organs
            9000,   // Buskat
            100,   // Collectible Figure
            5,   // Digital Watch
            5,   // Towels
            6450,   // Implants
            370,   // Explosives
            1200,   // Documents
            0,   // Secure Container
            0,   // Secure Cabin
            130,   // Chemicals
            150,   // Plastics
            875,   // Nanotech
            1400,   // Energy Cells
            4,   // Biowaste
            260,   // Radioactive Goods
            450,   // Mechanical Supplies
            360,   // Noble Gas
            163,   // Microchips
            75,   // Com. Devices
            400,   // Optics
            270,   // Hydraulics
            40,   // Alien Remains
            139,   // Suteo Liqueur
            489,   // Pan Whiskey
            789,   // Behén Wine
            237,   // V'ikka Moonshine
            211,   // Eanya Tonic
            245,   // S'kloptorr Rum
            99,   // Wolf-Reiser Brandy
            320,   // Aquila Cocktail
            259,   // Buntta Apéritif
            1073,   // Weymire Punch
            89,   // Y'mirr Schnaps
            105,   // Union Draught
            113,   // Oom'bak Gin
            398,   // Vulpes Soup
            1100,   // Magnetar Juice
            453,   // Mido Distillate
            262,   // Prospero Flip
            258,   // Nesla Brandy
            829,   // Pescal Inartu Brew
            1125,   // Augmenta Fizz
            578,   // K'ontrr Dishwater
            510,   // Ni'mrrod Muck
            80,   // Gold
            150,   // Titanium
            10,   // Iron
            120,   // Orichalzine
            80,   // Pyresium
            70,   // Sodil
            35,   // Doxtrite
            44,   // Cesogen
            38,   // Perrius
            70,   // Hypanium
            40,   // Void Crystals
            414,   // Golden Core
            800,   // Titanium Core
            115,   // Iron Core
            600,   // Orichalzin Core
            460,   // Pyresium Core
            414,   // Sodil Core
            218,   // Doxtrit Core
            240,   // Cesogen Core
            257,   // Perrius Core
            380,   // Hypanium Core
            6500,   // Void Essence
            35,   // Green Plasma
            40,   // Blue Plasma
            50,   // Purple Plasma
            80,   // Red Plasma
            500000,   // K'mirkk Toad Mutagen
            775000,   // Chromo Plasma
            400,   // Novanium
            5000,   // Novanium Core
            180,   // Medicine (GoF1)
            800,   // Gemstones (GoF1)
        };

        // Legacy rows (ids 0-7): the hand-tuned table from the design doc,
        // unchanged. Row order = CommodityId order.
        private static readonly float[,] legacyMultipliers = new float[,] 
        {
            // Dusthaven, IronFlats, Rustport, OilRig, SkyStation, WaterStation
            { 0.8f, 1.3f, 1f, 1.2f, 1.1f, 0.9f },  // Scrap Metal
            { 1.2f, 0.8f, 1.1f, 0.8f, 1f, 1.2f },  // Fuel Cells
            { 1f, 1.2f, 0.8f, 1.3f, 1.2f, 1.3f },  // Food Rations
            { 1.3f, 1f, 0.9f, 1.2f, 1f, 1.1f },  // Med Kits
            { 0.9f, 1f, 1.3f, 0.9f, 1.1f, 1f },  // Machine Parts
            { 1.1f, 0.9f, 0.8f, 0.7f, 1.4f, 0.6f },  // Water
            { 0.8f, 1.2f, 1f, 1.1f, 0.9f, 1.2f },  // Electronics
            { 1f, 0.9f, 1.2f, 1.4f, 1.3f, 1.5f },  // Luxuries
        };

        private enum TradeCategory { Food, Medical, Drink, Industrial, Tech,
            Luxury, Hazard, Energy, Water, General }

        // One multiplier row per trade category (columns as above).
        private static readonly float[,] categoryMultipliers = new float[,] 
        {
            { 1f, 1.2f, 0.8f, 1.3f, 1.2f, 1.3f },  // Food
            { 1.3f, 1f, 0.9f, 1.2f, 1f, 1.1f },  // Medical
            { 1f, 1.1f, 0.9f, 1.2f, 1.3f, 1.2f },  // Drink
            { 0.9f, 0.8f, 1.1f, 1f, 1.1f, 1f },  // Industrial
            { 1f, 0.8f, 1.1f, 1f, 1.2f, 1.1f },  // Tech
            { 1f, 0.9f, 1.2f, 1.4f, 1.3f, 1.5f },  // Luxury
            { 1.2f, 1f, 0.9f, 1.1f, 1.3f, 0.8f },  // Hazard
            { 1.2f, 0.9f, 1.1f, 0.7f, 1f, 1.2f },  // Energy
            { 1.1f, 0.9f, 0.8f, 0.7f, 1.4f, 0.6f },  // Water
            { 1f, 1f, 1f, 1.1f, 1.1f, 1.1f },  // General
        };

        // Trade category per commodity, ids 0-93. Legacy ids use the
        // legacyMultipliers table above, so their entries are General
        // placeholders, never read.
        private static readonly TradeCategory[] categoryOf = new TradeCategory[]
        {
            TradeCategory.General,  // Scrap Metal (legacy — unused)
            TradeCategory.General,  // Fuel Cells (legacy — unused)
            TradeCategory.General,  // Food Rations (legacy — unused)
            TradeCategory.General,  // Med Kits (legacy — unused)
            TradeCategory.General,  // Machine Parts (legacy — unused)
            TradeCategory.General,  // Water (legacy — unused)
            TradeCategory.General,  // Electronics (legacy — unused)
            TradeCategory.General,  // Luxuries (legacy — unused)
            TradeCategory.Water,  // Drinking Water
            TradeCategory.Medical,  // Medical Supplies
            TradeCategory.Hazard,  // Space Waste
            TradeCategory.Luxury,  // Artefacts
            TradeCategory.Luxury,  // Rare Animals
            TradeCategory.Luxury,  // Rare Plants
            TradeCategory.Hazard,  // Drugs
            TradeCategory.Luxury,  // Luxury
            TradeCategory.Food,  // Premium Food
            TradeCategory.Food,  // Basic Food
            TradeCategory.Hazard,  // Organs
            TradeCategory.Hazard,  // Vossk Organs
            TradeCategory.Luxury,  // Buskat
            TradeCategory.Luxury,  // Collectible Figure
            TradeCategory.General,  // Digital Watch
            TradeCategory.General,  // Towels
            TradeCategory.Tech,  // Implants
            TradeCategory.Hazard,  // Explosives
            TradeCategory.General,  // Documents
            TradeCategory.General,  // Secure Container
            TradeCategory.General,  // Secure Cabin
            TradeCategory.Industrial,  // Chemicals
            TradeCategory.Industrial,  // Plastics
            TradeCategory.Tech,  // Nanotech
            TradeCategory.Energy,  // Energy Cells
            TradeCategory.Hazard,  // Biowaste
            TradeCategory.Hazard,  // Radioactive Goods
            TradeCategory.Industrial,  // Mechanical Supplies
            TradeCategory.Energy,  // Noble Gas
            TradeCategory.Tech,  // Microchips
            TradeCategory.Tech,  // Com. Devices
            TradeCategory.Tech,  // Optics
            TradeCategory.Industrial,  // Hydraulics
            TradeCategory.Hazard,  // Alien Remains
            TradeCategory.Drink,  // Suteo Liqueur
            TradeCategory.Drink,  // Pan Whiskey
            TradeCategory.Drink,  // Behén Wine
            TradeCategory.Drink,  // V'ikka Moonshine
            TradeCategory.Drink,  // Eanya Tonic
            TradeCategory.Drink,  // S'kloptorr Rum
            TradeCategory.Drink,  // Wolf-Reiser Brandy
            TradeCategory.Drink,  // Aquila Cocktail
            TradeCategory.Drink,  // Buntta Apéritif
            TradeCategory.Drink,  // Weymire Punch
            TradeCategory.Drink,  // Y'mirr Schnaps
            TradeCategory.Drink,  // Union Draught
            TradeCategory.Drink,  // Oom'bak Gin
            TradeCategory.Drink,  // Vulpes Soup
            TradeCategory.Drink,  // Magnetar Juice
            TradeCategory.Drink,  // Mido Distillate
            TradeCategory.Drink,  // Prospero Flip
            TradeCategory.Drink,  // Nesla Brandy
            TradeCategory.Drink,  // Pescal Inartu Brew
            TradeCategory.Drink,  // Augmenta Fizz
            TradeCategory.Drink,  // K'ontrr Dishwater
            TradeCategory.Drink,  // Ni'mrrod Muck
            TradeCategory.Industrial,  // Gold
            TradeCategory.Industrial,  // Titanium
            TradeCategory.Industrial,  // Iron
            TradeCategory.Industrial,  // Orichalzine
            TradeCategory.Industrial,  // Pyresium
            TradeCategory.Industrial,  // Sodil
            TradeCategory.Industrial,  // Doxtrite
            TradeCategory.Industrial,  // Cesogen
            TradeCategory.Industrial,  // Perrius
            TradeCategory.Industrial,  // Hypanium
            TradeCategory.Industrial,  // Void Crystals
            TradeCategory.Industrial,  // Golden Core
            TradeCategory.Industrial,  // Titanium Core
            TradeCategory.Industrial,  // Iron Core
            TradeCategory.Industrial,  // Orichalzin Core
            TradeCategory.Industrial,  // Pyresium Core
            TradeCategory.Industrial,  // Sodil Core
            TradeCategory.Industrial,  // Doxtrit Core
            TradeCategory.Industrial,  // Cesogen Core
            TradeCategory.Industrial,  // Perrius Core
            TradeCategory.Industrial,  // Hypanium Core
            TradeCategory.Industrial,  // Void Essence
            TradeCategory.Energy,  // Green Plasma
            TradeCategory.Energy,  // Blue Plasma
            TradeCategory.Energy,  // Purple Plasma
            TradeCategory.Energy,  // Red Plasma
            TradeCategory.Hazard,  // K'mirkk Toad Mutagen
            TradeCategory.Energy,  // Chromo Plasma
            TradeCategory.Industrial,  // Novanium
            TradeCategory.Industrial,  // Novanium Core
            TradeCategory.Medical,  // Medicine (GoF1)
            TradeCategory.Luxury,  // Gemstones (GoF1)
        };

        private static readonly string[] displayNames = new string[]
        {
            "Scrap Metal",
            "Fuel Cells",
            "Food Rations",
            "Med Kits",
            "Machine Parts",
            "Water",
            "Electronics",
            "Luxuries",
            "Drinking Water",
            "Medical Supplies",
            "Space Waste",
            "Artefacts",
            "Rare Animals",
            "Rare Plants",
            "Drugs",
            "Luxury",
            "Premium Food",
            "Basic Food",
            "Organs",
            "Vossk Organs",
            "Buskat",
            "Collectible Figure",
            "Digital Watch",
            "Towels",
            "Implants",
            "Explosives",
            "Documents",
            "Secure Container",
            "Secure Cabin",
            "Chemicals",
            "Plastics",
            "Nanotech",
            "Energy Cells",
            "Biowaste",
            "Radioactive Goods",
            "Mechanical Supplies",
            "Noble Gas",
            "Microchips",
            "Com. Devices",
            "Optics",
            "Hydraulics",
            "Alien Remains",
            "Suteo Liqueur",
            "Pan Whiskey",
            "Behén Wine",
            "V'ikka Moonshine",
            "Eanya Tonic",
            "S'kloptorr Rum",
            "Wolf-Reiser Brandy",
            "Aquila Cocktail",
            "Buntta Apéritif",
            "Weymire Punch",
            "Y'mirr Schnaps",
            "Union Draught",
            "Oom'bak Gin",
            "Vulpes Soup",
            "Magnetar Juice",
            "Mido Distillate",
            "Prospero Flip",
            "Nesla Brandy",
            "Pescal Inartu Brew",
            "Augmenta Fizz",
            "K'ontrr Dishwater",
            "Ni'mrrod Muck",
            "Gold",
            "Titanium",
            "Iron",
            "Orichalzine",
            "Pyresium",
            "Sodil",
            "Doxtrite",
            "Cesogen",
            "Perrius",
            "Hypanium",
            "Void Crystals",
            "Golden Core",
            "Titanium Core",
            "Iron Core",
            "Orichalzin Core",
            "Pyresium Core",
            "Sodil Core",
            "Doxtrit Core",
            "Cesogen Core",
            "Perrius Core",
            "Hypanium Core",
            "Void Essence",
            "Green Plasma",
            "Blue Plasma",
            "Purple Plasma",
            "Red Plasma",
            "K'mirkk Toad Mutagen",
            "Chromo Plasma",
            "Novanium",
            "Novanium Core",
            "Medicine",
            "Gemstones",
        };

        public static int BasePrice(CommodityId commodity)
        {
            int index = (int)commodity;
            if (index < 0 || index >= basePrices.Length)
            {
                Debug.LogWarning("[CommodityData] Unknown commodity id: " + index);
                return 10;
            }
            return basePrices[index];
        }

        public static float TownMultiplier(CommodityId commodity, TownId town)
        {
            int c = (int)commodity;
            int t = (int)town;
            if (c < 0 || c >= basePrices.Length || t < 0 || t > 21)
            {
                Debug.LogWarning("[CommodityData] Unknown commodity/town: " + c + "/" + t);
                return 1.0f;
            }
            // The eight ocean stations (TownIds 6-13), the five
            // new-region towns (TownIds 14-18) and the three mine
            // stations (TownIds 19-21) share the WaterStation
            // price column (index 5) — the multiplier tables have 6
            // columns, one per original town/station.
            int col = t > 5 ? 5 : t;
            if (c < 8)
            {
                return legacyMultipliers[c, col];
            }
            return categoryMultipliers[(int)categoryOf[c], col];
        }

        public static string DisplayName(CommodityId commodity)
        {
            int index = (int)commodity;
            if (index < 0 || index >= displayNames.Length)
            {
                return "Unknown";
            }
            return displayNames[index];
        }
    }
}
