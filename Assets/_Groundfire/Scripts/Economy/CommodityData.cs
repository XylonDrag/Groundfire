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
    /// 2026-12-02 (Deep Odyssey shop import): Deep's 42 goods from
    /// goods.txt, ids 96-133 appended in goods.txt order (38 new;
    /// Medicine, Collectible Figure, Electronics and Fuel Cell reuse
    /// ids 94, 21, 6 and 1 — see Enums.cs). Base price = the Deep MID
    /// price ((min+max)/2, halves rounded up). Total CommodityCount
    /// is 134.
    ///
    /// 2026-12-12 (Jesse, build #374): Space Commander: War and
    /// Trade's 15 cargo wares (locEN.txt tWare_*). Water,
    /// Chemicals, Medicines (= Medicine) and Electronics reuse
    /// ids 5, 29, 94 and 6; the other 11 (Oxygen, Metal Ores,
    /// Minerals, Uranium, Nutrients, Metal Parts, Nuclear Fuel,
    /// Space Suits, Hardware, Weapons, Ship Parts) take ids
    /// 134-144. Total CommodityCount is 145. Base prices are
    /// the comparable existing commodity's price (named per row
    /// in basePrices) — no SC prices exist in the workspace
    /// extraction. Audit of the other source games is in
    /// build374 ELECTRONICS_NOTES.md: GoF2 87/87, GoF1 7/7,
    /// Deep 42/42 already present; GoF3 has no commodities;
    /// GoF Alliances / Crash Drive 2 commodity lists are not
    /// in the workspace data.
    ///
    /// GOODS.TXT PRICE FIELDS (verified 2026-12-02 — read this
    /// before "fixing" a price): each row is
    /// id, type, f2, f3, f4, minPrice, maxPrice, [recipe...]. The
    /// price band is the 6th and 7th fields (e.g. PCR-Incubator
    /// 5,015–14,240; Eclipse 89,000–89,000; tooth whale 22–200).
    /// The 5th field (0–75) is NOT a price — it is some other
    /// per-good value (availability/size, not decoded). The design
    /// doc's nautilus example ("5–44 cr") reads the 5th+6th fields
    /// and is wrong on that one good: the consistent 6th/7th-field
    /// reading gives nautilus 44–156 (mid 100), and it is the only
    /// reading under which every row has min &lt; max (the 5th/6th
    /// reading gives tooth whale 30–22 and golden algae 30–27,
    /// min &gt; max) and under which the doc's own PCR-Incubator
    /// and Eclipse anchors match the file exactly. So the file's
    /// 6th/7th fields are used here, and the doc's nautilus
    /// example is the one discrepancy — flagged, not silently
    /// followed. Halves round up: (min+max+1)/2 in integer math.
    ///
    /// Deep categories below are a Groundfire adaptation (same
    /// approach as the GoF2 category table): raw catches are Food,
    /// manufactured goods take the closest category (Hydrogen =
    /// Energy, Phosphor / Bio Matter / PCR-Incubator / Daylight
    /// Lamp = Tech, Collagen / Nano Medibots = Medical, Cosmetics
    /// = Luxury, Intoxicant / Eclipse = Hazard, Clothes / Folding
    /// Shovel = General). No Deep production recipes are imported
    /// here — goods.txt recipes (e.g. PCR-Incubator needs goods
    /// 19+34+28+24) belong to a future Factory feature.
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
        // Build #496 (Jesse, v488 piece 2): +13 shot-fish
        // piece commodities (ids 240-252).
        public static int CommodityCount { get { return basePrices.Length; } }
        public static int RegisterCustom(string name, int price){ for(int i=0;i<displayNames.Length;i++) if(displayNames[i]==name){basePrices[i]=price; return i;} var bp=new System.Collections.Generic.List<int>(basePrices); bp.Add(price); basePrices=bp.ToArray(); var dn=new System.Collections.Generic.List<string>(displayNames); dn.Add(name); displayNames=dn.ToArray(); var co=new System.Collections.Generic.List<TradeCategory>(categoryOf); co.Add(TradeCategory.General); categoryOf=co.ToArray(); return basePrices.Length-1; }

        // 2026-12-08 (build #292 — Trading freeze): total towns in
        // the TownId enum. Must match EconomyManager.TownCount.
        // TownMultiplier's old bound was 65 (the 66-town era), so every
        // town past Void warned on every price lookup — see below.
        // 2026-12-12 (build #377 — Sol planet worlds): 563 -> 759
        // (the seven Sol planet worlds, TownIds 563..758).
        private const int TownCount = WorldData.TownIdCount; // v612: incl. unnamed Stranger/Tortuga/Eden towns 13079-13162

        private static int[] basePrices = new int[]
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
            2500,   // Secure Container (build #417: everything priced)
            5000,   // Secure Cabin (build #417: everything priced)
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
            100,   // Nautilus (Deep 0; 44–156)
            163,   // Gulper Eel (Deep 1; 70–255)
            87,   // Jellyfish (Deep 2; 40–133)
            124,   // Manta (Deep 3; 65–182)
            96,   // Fish Swarm (Deep 4; 53–138)
            135,   // Anglerfish (Deep 5; 53–216)
            241,   // Devilfish (Deep 6; 118–364)
            194,   // Marlin (Deep 7; 104–283)
            143,   // Bone Shark (Deep 8; 78–208)
            81,   // Goliath Shrimp (Deep 9; 39–122)
            112,   // Colorsquid (Deep 10; 59–164)
            142,   // Loricate Turtle (Deep 11; 40–244)
            111,   // Tooth Whale (Deep 12; 22–200)
            46,   // Golden Algae (Deep 13; 27–65)
            34,   // Blue Algae (Deep 14; 21–47)
            31,   // Brown Algae (Deep 15; 14–47)
            45,   // Red Algae (Deep 16; 27–62)
            32,   // Green Algae (Deep 17; 20–44)
            22,   // Dead Fish (Deep 18; 12–31)
            248,   // Hydrogen (Deep 19; 135–360)
            731,   // Leather (Deep 20; 399–1,062)
            708,   // Sushi (Deep 21; 420–996)
            1311,   // Paint (Deep 22; 750–1,872)
            858,   // Steak (Deep 23; 456–1,260)
            1675,   // Phosphor (Deep 24; 850–2,500)
            1750,   // Collagen (Deep 25; 900–2,600)
            2473,   // Fish Terrine (Deep 26; 1,916–3,030)
            1625,   // Bio Matter (Deep 28; 550–2,700)
            2523,   // Clothes (Deep 29; 1,626–3,420)
            2688,   // Cosmetics (Deep 31; 1,536–3,840)
            4056,   // Daylight Lamp (Deep 32; 2,490–5,622)
            28,   // Salt (Deep 33; 20–36)
            89,   // Solvent (Deep 35; 55–123)
            9628,   // PCR-Incubator (Deep 36; 5,015–14,240)
            105,   // Intoxicant (Deep 37; 10–200)
            89000,   // Eclipse (Deep 38; 89,000 fixed)
            504,   // Folding Shovel (Deep 39; 9–999)
            8144,   // Nano Medibots (Deep 41; 4,315–11,972)
            // 2026-12-12 (build #374): Space Commander wares,
            // ids 134-144. No SC ware prices in the workspace
            // extraction (locEN.txt names only), so each base
            // price IS the comparable existing commodity's base
            // price, named on the row — derived, not invented
            // from nothing, and no existing price moves.
            10,   // Oxygen (Space Cmdr; = Drinking Water)
            12,   // Metal Ores (Space Cmdr; = Scrap Metal)
            44,   // Minerals (Space Cmdr; = Cesogen)
            260,   // Uranium (Space Cmdr; = Radioactive Goods)
            25,   // Nutrients (Space Cmdr; = Food Rations)
            55,   // Metal Parts (Space Cmdr; = Machine Parts)
            360,   // Nuclear Fuel (Space Cmdr; = Noble Gas)
            2523,   // Space Suits (Space Cmdr; = Clothes)
            450,   // Hardware (Space Cmdr; = Mechanical Supplies)
            370,   // Weapons (Space Cmdr; = Explosives)
            450,   // Ship Parts (Space Cmdr; = Mechanical Supplies)
            // Build #485 (Jesse): GroundFire commodity prices (ids
            // 145-239) snapped to GoF2 commodity price tiers
            // (base = items_42 min price of nearest comparable good;
            // Spice = Buskat top-luxury tier 9,000).
            // Build #474 (Jesse): 15 sky commodities, ids
            // 145-159. Prices are Jewel's calls, scaled against
            // comparable goods (Cloud Water near Water, Rainbow
            // Prism Shards near Artefacts).
            20,   // Cloud Water (Sky, build #474)
            600,   // Storm Charge Cells (Sky, build #474)
            99,   // High-Altitude Ice Crystals (Sky, build #474)
            489,   // Aurora Gas (Sky, build #474)
            789,   // Jet Stream Silk (Sky, build #474)
            70,   // Sky Plankton (Sky, build #474)
            211,   // Floating Island Timber (Sky, build #474)
            360,   // Windstone (Sky, build #474)
            163,   // Ozone Canisters (Sky, build #474)
            875,   // Meteor Dust (Sky, build #474)
            578,   // Cloud Coral (Sky, build #474)
            414,   // Storm Petrel Feathers (Sky, build #474)
            380,   // High-Altitude Herbs (Sky, build #474)
            1070,   // Solar Sail Cloth (Sky, build #474)
            1200,   // Rainbow Prism Shards (Sky, build #474)
            // Build #474 (Jesse): underwater 160-174, ground
            // 175-189, space 190-204. Prices Jewel's calls.
            1400,   // Abyssal Pearls (build #474)
            320,   // Coral Shards (build #474)
            89,   // Kelp Fiber (build #474)
            600,   // Bioluminescent Gel (build #474)
            510,   // Hydrothermal Minerals (build #474)
            2500,   // Seabed Diamonds (build #474)
            1070,   // Trench Crystals (build #474)
            139,   // Sea Grapes (build #474)
            113,   // Brine Crystals (build #474)
            260,   // Volcanic Glass (build #474)
            414,   // Manganese Nodules (build #474)
            1400,   // Sunken Relics (build #474)
            380,   // Abyssal Oil (build #474)
            578,   // Methane Hydrate (build #474)
            270,   // Reef Resin (build #474)
            240,   // Desert Glass (build #474)
            163,   // Canyon Copper (build #474)
            44,   // Mesa Clay (build #474)
            35,   // Prairie Grain (build #474)
            150,   // Forest Resin (build #474)
            789,   // Mountain Crystal (build #474)
            600,   // Alluvial Gold (build #474)
            211,   // Obsidian Shards (build #474)
            510,   // Amber Nuggets (build #474)
            50,   // Cactus Fruit (build #474)
            211,   // Wild Honey (build #474)
            99,   // Timber Logs (build #474)
            70,   // Granite Blocks (build #474)
            40,   // Peat Moss (build #474)
            130,   // Clay Pigments (build #474)
            120,   // Asteroid Ice (build #474)
            460,   // Comet Gas (build #474)
            789,   // Solar Wind Particles (build #474)
            789,   // Nebula Dust (build #474)
            1400,   // Pulsar Crystals (build #474)
            163,   // Lunar Regolith (build #474)
            875,   // Helium-3 (build #474)
            1400,   // Zero-G Crystals (build #474)
            360,   // Interstellar Ice (build #474)
            5000,   // Antimatter Motes (build #474)
            2700,   // Quantum Foam (build #474)
            3800,   // Neutron Matter (build #474)
            1125,   // Cosmic Amber (build #474)
            578,   // Radiation Cells (build #474)
            789,   // Dark Ice (build #474)
            // Build #475 (Jesse): Spice Melange (205) +
            // Terran mine minerals (206-217). Prices
            // Jewel's calls; spice is the dearest regular
            // cargo in the game.
            9000,   // Spice Melange (build #475, Arrakis)
            89,   // Terran Iron Ore (build #475, Terran mine)
            163,   // Copper Vein Ore (build #475, Terran mine)
            120,   // Tin Vein Ore (build #475, Terran mine)
            70,   // Anthracite Coal (build #475, Terran mine)
            360,   // Quartz Crystals (build #475, Terran mine)
            789,   // Amethyst Geodes (build #475, Terran mine)
            1400,   // Emerald Vein Gems (build #475, Terran mine)
            2500,   // Ruby Vein Gems (build #475, Terran mine)
            2500,   // Sapphire Vein Gems (build #475, Terran mine)
            2500,   // Platinum Nuggets (build #475, Terran mine)
            875,   // Pitchblende Ore (build #475, Terran mine)
            2700,   // Terran Mithril Ore (build #475, Terran mine)
            4200,   // Diamond Vein Gems (build #475)
            1400,   // Opal Vein Gems (build #475)
            1400,   // Topaz Vein Gems (build #475)
            1400,   // Jade Vein Stone (build #475)
            875,   // Turquoise Vein Stone (build #475)
            1100,   // Garnet Vein Gems (build #475)
            1200,   // Peridot Vein Gems (build #475)
            1400,   // Aquamarine Vein Gems (build #475)
            800,   // Onyx Vein Stone (build #475)
            1400,   // Moonstone Vein Gems (build #475)
            260,   // Marble Blocks (build #475)
            139,   // Slate Sheets (build #475)
            163,   // Basalt Columns (build #475)
            113,   // Sandstone Blocks (build #475)
            99,   // Limestone Blocks (build #475)
            1400,   // Silver Vein Ore (build #475)
            218,   // Lead Vein Ore (build #475)
            260,   // Zinc Vein Ore (build #475)
            489,   // Nickel Vein Ore (build #475)
            600,   // Fossil Shells (build #475)
            2700,   // Dinosaur Bones (build #475)
            875,   // Petrified Wood (build #475)
            // Build #496 (Jesse): shot-fish pieces (ids
            // 240-252). Prices are Jewel's calls snapped to
            // GoF2 commodity price tiers (items_42 min prices:
            // 35 Doxtrite, 40 Alien Remains, 50 Medical
            // Supplies, 70 Sodil/Hypanium, 80 Gold/Pyresium),
            // set so a fish's whole piece yield (OceanFishing
            // PieceCount x this price) lands near its whole
            // Deep catch mid price — shooting pays about what
            // harpooning pays, in pieces you must tractor in.
            50,   // Silverswarm Fish Pieces (x2 = 100; whole 96)
            40,   // Jellyfish Bell Pieces (x2 = 80; whole 87)
            80,   // Gulper Eel Fillet Pieces (x2 = 160; whole 163)
            70,   // Anglerfish Lantern Pieces (x2 = 140; whole 135)
            50,   // Colorsquid Ink Pieces (x2 = 100; whole 112)
            40,   // Goliath Shrimp Meat Pieces (x2 = 80; whole 81)
            50,   // Bone Shark Fillet Pieces (x3 = 150; whole 143)
            80,   // Devilfish Wing Pieces (x3 = 240; whole 241)
            70,   // Marlin Steak Pieces (x3 = 210; whole 194)
            80,   // Tooth Whale Blubber Pieces (x4 = 320; whole 3 t x 111)
            70,   // Manta Wing Pieces (x2 = 140; whole 124)
            35,   // Nautilus Shell Pieces (x3 = 105; whole 100)
            50,   // Loricate Turtle Shell Pieces (x3 = 150; whole 142)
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

        // 2026-12-02 (Jesse, build #33): internal so the hangar can
        // filter the Trading tab by subcategory (CategoryOf below).
        // Same assembly as the rest of the game, so internal is enough.
        internal enum TradeCategory { Food, Medical, Drink, Industrial, Tech,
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

        // Trade category per commodity, ids 0-144. Legacy ids use
        // the legacyMultipliers table for PRICES (TownMultiplier
        // never reads their category), but CategoryOf drives the
        // hangar category pages, so legacy entries are their real
        // categories. 2026-12-12 (Jesse, build #374): they were
        // General placeholders, so Electronics (and Scrap Metal,
        // Fuel Cells, Food Rations, Med Kits, Machine Parts,
        // Water, Luxuries) only ever showed on the GENERAL page
        // (last, 11/11) and never under TECH etc. — Jesse could
        // not find Electronics in the Commodities tab.
        private static TradeCategory[] categoryOf = new TradeCategory[]
        {
            TradeCategory.Industrial,  // Scrap Metal (legacy id 0)
            TradeCategory.Energy,  // Fuel Cells (legacy id 1)
            TradeCategory.Food,  // Food Rations (legacy id 2)
            TradeCategory.Medical,  // Med Kits (legacy id 3)
            TradeCategory.Industrial,  // Machine Parts (legacy id 4)
            TradeCategory.Water,  // Water (legacy id 5)
            TradeCategory.Tech,  // Electronics (legacy id 6)
            TradeCategory.Luxury,  // Luxuries (legacy id 7)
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
            TradeCategory.Food,  // Nautilus (Deep 0)
            TradeCategory.Food,  // Gulper Eel (Deep 1)
            TradeCategory.Food,  // Jellyfish (Deep 2)
            TradeCategory.Food,  // Manta (Deep 3)
            TradeCategory.Food,  // Fish Swarm (Deep 4)
            TradeCategory.Food,  // Anglerfish (Deep 5)
            TradeCategory.Food,  // Devilfish (Deep 6)
            TradeCategory.Food,  // Marlin (Deep 7)
            TradeCategory.Food,  // Bone Shark (Deep 8)
            TradeCategory.Food,  // Goliath Shrimp (Deep 9)
            TradeCategory.Food,  // Colorsquid (Deep 10)
            TradeCategory.Food,  // Loricate Turtle (Deep 11)
            TradeCategory.Food,  // Tooth Whale (Deep 12)
            TradeCategory.Food,  // Golden Algae (Deep 13)
            TradeCategory.Food,  // Blue Algae (Deep 14)
            TradeCategory.Food,  // Brown Algae (Deep 15)
            TradeCategory.Food,  // Red Algae (Deep 16)
            TradeCategory.Food,  // Green Algae (Deep 17)
            TradeCategory.Food,  // Dead Fish (Deep 18)
            TradeCategory.Energy,  // Hydrogen (Deep 19)
            TradeCategory.Industrial,  // Leather (Deep 20)
            TradeCategory.Food,  // Sushi (Deep 21)
            TradeCategory.Industrial,  // Paint (Deep 22)
            TradeCategory.Food,  // Steak (Deep 23)
            TradeCategory.Tech,  // Phosphor (Deep 24)
            TradeCategory.Medical,  // Collagen (Deep 25)
            TradeCategory.Food,  // Fish Terrine (Deep 26)
            TradeCategory.Tech,  // Bio Matter (Deep 28)
            TradeCategory.General,  // Clothes (Deep 29)
            TradeCategory.Luxury,  // Cosmetics (Deep 31)
            TradeCategory.Tech,  // Daylight Lamp (Deep 32)
            TradeCategory.Industrial,  // Salt (Deep 33)
            TradeCategory.Industrial,  // Solvent (Deep 35)
            TradeCategory.Tech,  // PCR-Incubator (Deep 36)
            TradeCategory.Hazard,  // Intoxicant (Deep 37)
            TradeCategory.Hazard,  // Eclipse (Deep 38)
            TradeCategory.General,  // Folding Shovel (Deep 39)
            TradeCategory.Medical,  // Nano Medibots (Deep 41)
            TradeCategory.Water,  // Oxygen (Space Cmdr)
            TradeCategory.Industrial,  // Metal Ores (Space Cmdr)
            TradeCategory.Industrial,  // Minerals (Space Cmdr)
            TradeCategory.Hazard,  // Uranium (Space Cmdr)
            TradeCategory.Food,  // Nutrients (Space Cmdr)
            TradeCategory.Industrial,  // Metal Parts (Space Cmdr)
            TradeCategory.Energy,  // Nuclear Fuel (Space Cmdr)
            TradeCategory.General,  // Space Suits (Space Cmdr)
            TradeCategory.Industrial,  // Hardware (Space Cmdr)
            TradeCategory.Hazard,  // Weapons (Space Cmdr)
            TradeCategory.Industrial,  // Ship Parts (Space Cmdr)
            TradeCategory.Water,  // Cloud Water (Sky)
            TradeCategory.Energy,  // Storm Charge Cells (Sky)
            TradeCategory.Water,  // High-Altitude Ice Crystals (Sky)
            TradeCategory.Energy,  // Aurora Gas (Sky)
            TradeCategory.Luxury,  // Jet Stream Silk (Sky)
            TradeCategory.Food,  // Sky Plankton (Sky)
            TradeCategory.Industrial,  // Floating Island Timber (Sky)
            TradeCategory.Industrial,  // Windstone (Sky)
            TradeCategory.Industrial,  // Ozone Canisters (Sky)
            TradeCategory.Tech,  // Meteor Dust (Sky)
            TradeCategory.Luxury,  // Cloud Coral (Sky)
            TradeCategory.Luxury,  // Storm Petrel Feathers (Sky)
            TradeCategory.Medical,  // High-Altitude Herbs (Sky)
            TradeCategory.Tech,  // Solar Sail Cloth (Sky)
            TradeCategory.Luxury,  // Rainbow Prism Shards (Sky)
            TradeCategory.Luxury,  // Abyssal Pearls
            TradeCategory.Luxury,  // Coral Shards
            TradeCategory.Industrial,  // Kelp Fiber
            TradeCategory.Tech,  // Bioluminescent Gel
            TradeCategory.Industrial,  // Hydrothermal Minerals
            TradeCategory.Luxury,  // Seabed Diamonds
            TradeCategory.Tech,  // Trench Crystals
            TradeCategory.Food,  // Sea Grapes
            TradeCategory.Industrial,  // Brine Crystals
            TradeCategory.Industrial,  // Volcanic Glass
            TradeCategory.Industrial,  // Manganese Nodules
            TradeCategory.Luxury,  // Sunken Relics
            TradeCategory.Energy,  // Abyssal Oil
            TradeCategory.Energy,  // Methane Hydrate
            TradeCategory.Medical,  // Reef Resin
            TradeCategory.Industrial,  // Desert Glass
            TradeCategory.Industrial,  // Canyon Copper
            TradeCategory.Industrial,  // Mesa Clay
            TradeCategory.Food,  // Prairie Grain
            TradeCategory.Medical,  // Forest Resin
            TradeCategory.Luxury,  // Mountain Crystal
            TradeCategory.Luxury,  // Alluvial Gold
            TradeCategory.Industrial,  // Obsidian Shards
            TradeCategory.Luxury,  // Amber Nuggets
            TradeCategory.Food,  // Cactus Fruit
            TradeCategory.Food,  // Wild Honey
            TradeCategory.Industrial,  // Timber Logs
            TradeCategory.Industrial,  // Granite Blocks
            TradeCategory.Industrial,  // Peat Moss
            TradeCategory.Luxury,  // Clay Pigments
            TradeCategory.Water,  // Asteroid Ice
            TradeCategory.Energy,  // Comet Gas
            TradeCategory.Energy,  // Solar Wind Particles
            TradeCategory.Tech,  // Nebula Dust
            TradeCategory.Tech,  // Pulsar Crystals
            TradeCategory.Industrial,  // Lunar Regolith
            TradeCategory.Energy,  // Helium-3
            TradeCategory.Luxury,  // Zero-G Crystals
            TradeCategory.Water,  // Interstellar Ice
            TradeCategory.Hazard,  // Antimatter Motes
            TradeCategory.Tech,  // Quantum Foam
            TradeCategory.Hazard,  // Neutron Matter
            TradeCategory.Luxury,  // Cosmic Amber
            TradeCategory.Energy,  // Radiation Cells
            TradeCategory.Water,  // Dark Ice
            TradeCategory.Luxury,  // Spice Melange
            TradeCategory.Industrial,  // Terran Iron Ore
            TradeCategory.Industrial,  // Copper Vein Ore
            TradeCategory.Industrial,  // Tin Vein Ore
            TradeCategory.Energy,  // Anthracite Coal
            TradeCategory.Tech,  // Quartz Crystals
            TradeCategory.Luxury,  // Amethyst Geodes
            TradeCategory.Luxury,  // Emerald Vein Gems
            TradeCategory.Luxury,  // Ruby Vein Gems
            TradeCategory.Luxury,  // Sapphire Vein Gems
            TradeCategory.Luxury,  // Platinum Nuggets
            TradeCategory.Hazard,  // Pitchblende Ore
            TradeCategory.Luxury,  // Terran Mithril Ore
            TradeCategory.Luxury,  // Diamond Vein Gems
            TradeCategory.Luxury,  // Opal Vein Gems
            TradeCategory.Luxury,  // Topaz Vein Gems
            TradeCategory.Luxury,  // Jade Vein Stone
            TradeCategory.Luxury,  // Turquoise Vein Stone
            TradeCategory.Luxury,  // Garnet Vein Gems
            TradeCategory.Luxury,  // Peridot Vein Gems
            TradeCategory.Luxury,  // Aquamarine Vein Gems
            TradeCategory.Luxury,  // Onyx Vein Stone
            TradeCategory.Luxury,  // Moonstone Vein Gems
            TradeCategory.Industrial,  // Marble Blocks
            TradeCategory.Industrial,  // Slate Sheets
            TradeCategory.Industrial,  // Basalt Columns
            TradeCategory.Industrial,  // Sandstone Blocks
            TradeCategory.Industrial,  // Limestone Blocks
            TradeCategory.Luxury,  // Silver Vein Ore
            TradeCategory.Industrial,  // Lead Vein Ore
            TradeCategory.Industrial,  // Zinc Vein Ore
            TradeCategory.Industrial,  // Nickel Vein Ore
            TradeCategory.Luxury,  // Fossil Shells
            TradeCategory.Luxury,  // Dinosaur Bones
            TradeCategory.Luxury,  // Petrified Wood
            // Build #496: shot-fish pieces — meat is Food,
            // lantern/ink/shell pieces are Luxury, blubber
            // is Industrial (Jewel's calls).
            TradeCategory.Food,  // Silverswarm Fish Pieces
            TradeCategory.Food,  // Jellyfish Bell Pieces
            TradeCategory.Food,  // Gulper Eel Fillet Pieces
            TradeCategory.Luxury,  // Anglerfish Lantern Pieces
            TradeCategory.Luxury,  // Colorsquid Ink Pieces
            TradeCategory.Food,  // Goliath Shrimp Meat Pieces
            TradeCategory.Food,  // Bone Shark Fillet Pieces
            TradeCategory.Food,  // Devilfish Wing Pieces
            TradeCategory.Food,  // Marlin Steak Pieces
            TradeCategory.Industrial,  // Tooth Whale Blubber Pieces
            TradeCategory.Food,  // Manta Wing Pieces
            TradeCategory.Luxury,  // Nautilus Shell Pieces
            TradeCategory.Luxury,  // Loricate Turtle Shell Pieces
        };

        private static string[] displayNames = new string[]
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
            "Nautilus",
            "Gulper Eel",
            "Jellyfish",
            "Manta",
            "Fish Swarm",
            "Anglerfish",
            "Devilfish",
            "Marlin",
            "Bone Shark",
            "Goliath Shrimp",
            "Colorsquid",
            "Loricate Turtle",
            "Tooth Whale",
            "Golden Algae",
            "Blue Algae",
            "Brown Algae",
            "Red Algae",
            "Green Algae",
            "Dead Fish",
            "Hydrogen",
            "Leather",
            "Sushi",
            "Paint",
            "Steak",
            "Phosphor",
            "Collagen",
            "Fish Terrine",
            "Bio Matter",
            "Clothes",
            "Cosmetics",
            "Daylight Lamp",
            "Salt",
            "Solvent",
            "PCR-Incubator",
            "Intoxicant",
            "Eclipse",
            "Folding Shovel",
            "Nano Medibots",
            "Oxygen",
            "Metal Ores",
            "Minerals",
            "Uranium",
            "Nutrients",
            "Metal Parts",
            "Nuclear Fuel",
            "Space Suits",
            "Hardware",
            "Weapons",
            "Ship Parts",
            "Cloud Water",
            "Storm Charge Cells",
            "High-Altitude Ice Crystals",
            "Aurora Gas",
            "Jet Stream Silk",
            "Sky Plankton",
            "Floating Island Timber",
            "Windstone",
            "Ozone Canisters",
            "Meteor Dust",
            "Cloud Coral",
            "Storm Petrel Feathers",
            "High-Altitude Herbs",
            "Solar Sail Cloth",
            "Rainbow Prism Shards",
            "Abyssal Pearls",
            "Coral Shards",
            "Kelp Fiber",
            "Bioluminescent Gel",
            "Hydrothermal Minerals",
            "Seabed Diamonds",
            "Trench Crystals",
            "Sea Grapes",
            "Brine Crystals",
            "Volcanic Glass",
            "Manganese Nodules",
            "Sunken Relics",
            "Abyssal Oil",
            "Methane Hydrate",
            "Reef Resin",
            "Desert Glass",
            "Canyon Copper",
            "Mesa Clay",
            "Prairie Grain",
            "Forest Resin",
            "Mountain Crystal",
            "Alluvial Gold",
            "Obsidian Shards",
            "Amber Nuggets",
            "Cactus Fruit",
            "Wild Honey",
            "Timber Logs",
            "Granite Blocks",
            "Peat Moss",
            "Clay Pigments",
            "Asteroid Ice",
            "Comet Gas",
            "Solar Wind Particles",
            "Nebula Dust",
            "Pulsar Crystals",
            "Lunar Regolith",
            "Helium-3",
            "Zero-G Crystals",
            "Interstellar Ice",
            "Antimatter Motes",
            "Quantum Foam",
            "Neutron Matter",
            "Cosmic Amber",
            "Radiation Cells",
            "Dark Ice",
            "Spice Melange",
            "Terran Iron Ore",
            "Copper Vein Ore",
            "Tin Vein Ore",
            "Anthracite Coal",
            "Quartz Crystals",
            "Amethyst Geodes",
            "Emerald Vein Gems",
            "Ruby Vein Gems",
            "Sapphire Vein Gems",
            "Platinum Nuggets",
            "Pitchblende Ore",
            "Terran Mithril Ore",
            "Diamond Vein Gems",
            "Opal Vein Gems",
            "Topaz Vein Gems",
            "Jade Vein Stone",
            "Turquoise Vein Stone",
            "Garnet Vein Gems",
            "Peridot Vein Gems",
            "Aquamarine Vein Gems",
            "Onyx Vein Stone",
            "Moonstone Vein Gems",
            "Marble Blocks",
            "Slate Sheets",
            "Basalt Columns",
            "Sandstone Blocks",
            "Limestone Blocks",
            "Silver Vein Ore",
            "Lead Vein Ore",
            "Zinc Vein Ore",
            "Nickel Vein Ore",
            "Fossil Shells",
            "Dinosaur Bones",
            "Petrified Wood",
            // Build #496 (Jesse): shot-fish pieces, ids
            // 240-252 (names are Jewel's calls).
            "Silverswarm Fish Pieces",
            "Jellyfish Bell Pieces",
            "Gulper Eel Fillet Pieces",
            "Anglerfish Lantern Pieces",
            "Colorsquid Ink Pieces",
            "Goliath Shrimp Meat Pieces",
            "Bone Shark Fillet Pieces",
            "Devilfish Wing Pieces",
            "Marlin Steak Pieces",
            "Tooth Whale Blubber Pieces",
            "Manta Wing Pieces",
            "Nautilus Shell Pieces",
            "Loricate Turtle Shell Pieces",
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
            // 2026-12-05 (build #151 — Void homeworld): the bound
            // was 43 — every Void town (44..65) warned and fell
            // back to 1.0f, so Void prices never had a town
            // multiplier at all. Void towns share column 5 like
            // the Vossk mirrors (see below).
            // 2026-12-08 (build #292 — Trading freeze): the bound
            // was still 65, but there are 372 towns now. Every town
            // past Void (Mars 66..87 and all newer worlds) fell
            // into this warning branch, so one Trading tab open
            // fired ~81,000 Debug.LogWarnings — BestBuyTown and
            // BestSellTown scan all 372 towns per commodity, 134
            // commodities — and froze the game on the main thread.
            // Towns 66..562 are VALID towns; they have no dedicated
            // price column, so they keep multiplier 1.0 (no new
            // price data invented, prices unchanged) — they just no
            // longer log. Only a truly out-of-range id still warns.
            // 2026-12-09 (build #307): the bound was still 372,
            // so the 120 copy towns (438..557) and the 5 Water oil
            // rigs (558..562) warned on every price lookup — the
            // same #292 shape (BestBuyTown / BestSellTown scan all
            // towns per commodity). The five rigs map like every
            // other post-Void rig (MarsOilRig, NivelianOilRig…):
            // multiplier 1.0 via the t > 65 branch below. Only the
            // Terran OilRig (t = 3) ever reads the OilRig price
            // column (index 3); Vossk/Void rigs read column 5.
            // 2026-12-12 (build #377 — Sol planet worlds): the
            // 196 Sol planet towns (563..758) are valid towns
            // the same way — multiplier 1.0 via the t > 65
            // branch, no warning.
            if (c < 0 || c >= basePrices.Length || t < 0 || t >= TownCount)
            {
                Debug.LogWarning("[CommodityData] Unknown commodity/town: " + c + "/" + t);
                return 1.0f;
            }
            // Build #474 (Jesse): sky commodities are cheap at
            // sky stations (where they are harvested) and dear
            // elsewhere. Checked by town NAME so every world's
            // sky station counts, not just the original column.
            if (c >= 145)
            {
                // Cheap at its own environment's stations,
                // dear elsewhere (Jewel's calls).
                string townName = town.ToString();
                bool skyTown = townName.Contains("SkyStation");
                bool waterTown = townName.Contains("WaterStation")
                    || townName.Contains("DeepStation");
                bool spaceTown = townName.Contains("Station")
                    && !skyTown && !waterTown;
                bool groundTown = !townName.Contains("Station");
                if (c <= 159) return skyTown ? 0.7f : 1.15f;
                if (c <= 174) return waterTown ? 0.7f : 1.15f;
                if (c <= 189) return groundTown ? 0.7f : 1.15f;
                if (c <= 204) return spaceTown ? 0.7f : 1.15f;
                // Build #496 (Jesse): shot-fish pieces cheap
                // at water / deep stations (where they are
                // shot), dearer elsewhere — the underwater
                // commodities' rule.
                if (c >= 240)
                    return waterTown ? 0.7f : 1.15f;
                // Build #475 (Jesse): spice cheap on Arrakis,
                // dear everywhere else; mine minerals cheap
                // at the mine stations, dearer elsewhere.
                if (c == 205)
                    return townName.StartsWith("Arrakis")
                        ? 0.7f : 1.3f;
                bool mineTown = townName.Contains("MineCentral")
                    || townName.Contains("MineWestDrift")
                    || townName.Contains("MineEastDrift");
                return mineTown ? 0.7f : 1.15f;
            }
            if (t > 65)
            {
                return 1.0f;
            }
            // The eight ocean stations (TownIds 6-13), the five
            // new-region towns (TownIds 14-18), the three mine
            // stations (TownIds 19-21), all 22 Vossk mirror
            // towns (TownIds 22-43, build 17) and all 22 Void
            // mirror towns (TownIds 44-65, build #151) share the
            // WaterStation price column (index 5) — the multiplier
            // tables have 6 columns, one per original town/station.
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

        /// <summary>2026-12-02 (Jesse, build #33): the trade
        /// category of a commodity, for the Trading subcategory
        /// chips. Legacy ids 0-7 carry their real categories
        /// since build #374 (Electronics = Tech). Out-of-range
        /// ids read General instead of throwing.</summary>
        internal static TradeCategory CategoryOf(CommodityId commodity)
        {
            int index = (int)commodity;
            if (index < 0 || index >= categoryOf.Length)
            {
                return TradeCategory.General;
            }
            return categoryOf[index];
        }

        /// <summary>2026-12-02 (Jesse, build #33): chip label for
        /// a trade category (same all-caps style as the equipment
        /// category labels).</summary>
        internal static string TradeCategoryLabel(TradeCategory category)
        {
            switch (category)
            {
                case TradeCategory.Food: return "FOOD";
                case TradeCategory.Medical: return "MEDICAL";
                case TradeCategory.Drink: return "DRINK";
                case TradeCategory.Industrial: return "INDUSTRIAL";
                case TradeCategory.Tech: return "TECH";
                case TradeCategory.Luxury: return "LUXURY";
                case TradeCategory.Hazard: return "HAZARD";
                case TradeCategory.Energy: return "ENERGY";
                case TradeCategory.Water: return "WATER";
                default: return "GENERAL";
            }
        }
    }
}
