// Groundfire — Dune system data (build #390 / v382, Jesse).
//
// The Dune System: 24 planet worlds from the Dune Known Universe
// map (Arrakis .. Sikun, map order). Planet list credit: map by
// Jumping Puzzle (/u/Garrus1138), Daniels gazetteer — see
// CreditsUI. Arrakis ground towns are from Jesse's Northern Polar
// Regions map (Arrakeen, Carthag, Sietch Tabr, Tsimpo, Atsum,
// Hole-in-the-Rock, Gara Kulon, Tuck's Sietch); other planets'
// town names are creative names in the standing new-world style.
// Everything Dune is data-driven from this table + WorldData slot
// arithmetic — no per-planet code anywhere.
using UnityEngine;

namespace Groundfire
{
    public static class DuneData
    {
        public struct PlanetInfo
        {
            public WorldId World;
            public string Name;
            public string Subtitle;
            public Color AccentColor;
            public string[] GroundTowns; // 8, slot order 0,1,2,14-18
            public string SkyStationName;
        }

        public static readonly PlanetInfo[] Planets = new PlanetInfo[]
        {
            new PlanetInfo
            {
                World = WorldId.Arrakis,
                Name = "Arrakis",
                Subtitle = "9 stations — spice desert, amber skies, no ocean",
                AccentColor = new Color(0.85f, 0.55f, 0.20f, 1f),
                GroundTowns = new string[] { "Arrakeen", "Carthag", "Sietch Tabr", "Tsimpo", "Atsum", "Hole-in-the-Rock", "Gara Kulon", "Tuck's Sietch" },
                SkyStationName = "Arrakis Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Caladan,
                Name = "Caladan",
                Subtitle = "19 stations — ocean world, green-blue skies",
                AccentColor = new Color(0.20f, 0.55f, 0.45f, 1f),
                GroundTowns = new string[] { "Castle Caladan", "Cala City", "Dan", "Caladan Port", "Atreides Landing", "Seacliff", "Rainharbor", "Verdant Reach" },
                SkyStationName = "Caladan Highport",
            },
            new PlanetInfo
            {
                World = WorldId.GiediPrime,
                Name = "Giedi Prime",
                Subtitle = "19 stations — industrial world, grey skies",
                AccentColor = new Color(0.35f, 0.35f, 0.38f, 1f),
                GroundTowns = new string[] { "Harko Village", "Barony", "Giedi Works", "Black Sun Port", "Foundry Row", "Smog Harbor", "Harkonnen Landing", "Iron District" },
                SkyStationName = "Giedi Prime Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Ix,
                Name = "Ix",
                Subtitle = "19 stations — machine world, steel-blue skies",
                AccentColor = new Color(0.45f, 0.65f, 0.85f, 1f),
                GroundTowns = new string[] { "Ixian Works", "Vernius Landing", "Machine Port", "Suboid District", "Gearhaven", "Circuit Row", "Ix Prime", "Forge Deep" },
                SkyStationName = "Ix Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Kaitain,
                Name = "Kaitain",
                Subtitle = "19 stations — imperial capital, gold skies",
                AccentColor = new Color(0.95f, 0.80f, 0.30f, 1f),
                GroundTowns = new string[] { "Corrinth City", "Imperial Palace", "Kaitain Port", "Golden Lion Court", "Sardaukar Landing", "Crown District", "Throne Reach", "Imperial Gardens" },
                SkyStationName = "Kaitain Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Poritrin,
                Name = "Poritrin",
                Subtitle = "19 stations — frontier world, ochre skies",
                AccentColor = new Color(0.70f, 0.50f, 0.30f, 1f),
                GroundTowns = new string[] { "Poritrin Port", "Zensunni Landing", "Dustmarket", "Chainbreak", "Freehold", "Slave Coast", "New Dawn", "Poritrin Prime" },
                SkyStationName = "Poritrin Highport",
            },
            new PlanetInfo
            {
                World = WorldId.SalusaSecundus,
                Name = "Salusa Secundus",
                Subtitle = "19 stations — prison world, rust skies",
                AccentColor = new Color(0.60f, 0.30f, 0.20f, 1f),
                GroundTowns = new string[] { "Salusa Port", "Imperial Prison", "Sardaukar Barracks", "Ashfall", "Exile Landing", "Hard Ground", "Cell Block Prime", "Warden's Reach" },
                SkyStationName = "Salusa Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Tleilax,
                Name = "Tleilax",
                Subtitle = "19 stations — Bene Tleilax world, green skies",
                AccentColor = new Color(0.40f, 0.70f, 0.35f, 1f),
                GroundTowns = new string[] { "Bandar", "Tleilaxu Port", "Axolotl District", "Face Dancer Row", "Master's Landing", "Vat Gardens", "Thalidei Reach", "Tleilax Prime" },
                SkyStationName = "Tleilax Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Richese,
                Name = "Richese",
                Subtitle = "19 stations — machine world, violet skies",
                AccentColor = new Color(0.55f, 0.45f, 0.75f, 1f),
                GroundTowns = new string[] { "Richese Works", "Count's Landing", "Gear Port", "Miniature District", "Violet Forge", "Richese Prime", "Automaton Row", "Clockwork Harbor" },
                SkyStationName = "Richese Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Chusuk,
                Name = "Chusuk",
                Subtitle = "19 stations — music world, warm skies",
                AccentColor = new Color(0.85f, 0.65f, 0.45f, 1f),
                GroundTowns = new string[] { "Chusuk Port", "Baliset District", "Songhaven", "String Market", "Melody Landing", "Chusuk Prime", "Harmony Reach", "Lute Harbor" },
                SkyStationName = "Chusuk Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Hagal,
                Name = "Hagal",
                Subtitle = "19 stations — jewel world, pale skies",
                AccentColor = new Color(0.75f, 0.75f, 0.80f, 1f),
                GroundTowns = new string[] { "Hagal Port", "Gem Market", "Crystal Landing", "Jewel District", "Facet Reach", "Hagal Prime", "Opal Harbor", "Diamond Row" },
                SkyStationName = "Hagal Highport",
            },
            new PlanetInfo
            {
                World = WorldId.OldEarth,
                Name = "Old Earth",
                Subtitle = "19 stations — ancient homeworld, blue skies",
                AccentColor = new Color(0.30f, 0.60f, 0.85f, 1f),
                GroundTowns = new string[] { "Old Earth Port", "Terra Landing", "Ancient Capital", "Blue Marble", "First Shore", "Old World District", "Heritage Reach", "Earth Prime" },
                SkyStationName = "Old Earth Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Grumman,
                Name = "Grumman",
                Subtitle = "19 stations — frontier world, sage skies",
                AccentColor = new Color(0.50f, 0.60f, 0.40f, 1f),
                GroundTowns = new string[] { "Grumman Port", "Moritani Landing", "Frontier Market", "Sage Reach", "Grumman Prime", "Border District", "Green Harbor", "Outpost Row" },
                SkyStationName = "Grumman Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Gamont,
                Name = "Gamont",
                Subtitle = "19 stations — pleasure world, rose skies",
                AccentColor = new Color(0.90f, 0.45f, 0.60f, 1f),
                GroundTowns = new string[] { "Gamont Port", "Pleasure District", "Rose Harbor", "Gamont Prime", "Delight Landing", "Velvet Row", "Garden Reach", "Festival Coast" },
                SkyStationName = "Gamont Highport",
            },
            new PlanetInfo
            {
                World = WorldId.BelaTegeuse,
                Name = "Bela Tegeuse",
                Subtitle = "19 stations — quiet world, soft green skies",
                AccentColor = new Color(0.65f, 0.75f, 0.55f, 1f),
                GroundTowns = new string[] { "Bela Tegeuse Port", "Quiet Landing", "Soft Green Reach", "Bela Prime", "Meadow District", "Still Harbor", "Gentle Coast", "Tegeuse Market" },
                SkyStationName = "Bela Tegeuse Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Ishia,
                Name = "Ishia",
                Subtitle = "19 stations — coastal world, teal skies",
                AccentColor = new Color(0.40f, 0.75f, 0.70f, 1f),
                GroundTowns = new string[] { "Ishia Port", "Teal Harbor", "Ishia Prime", "Coastal District", "Lagoon Landing", "Pearl Reach", "Tide Market", "Ishia Landing" },
                SkyStationName = "Ishia Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Rossak,
                Name = "Rossak",
                Subtitle = "19 stations — jungle world, emerald skies",
                AccentColor = new Color(0.25f, 0.65f, 0.30f, 1f),
                GroundTowns = new string[] { "Rossak Port", "Jungle Landing", "Sorceress District", "Emerald Reach", "Rossak Prime", "Canopy Market", "Vine Harbor", "Deep Green" },
                SkyStationName = "Rossak Highport",
            },
            new PlanetInfo
            {
                World = WorldId.AlDhanab,
                Name = "Al Dhanab",
                Subtitle = "19 stations — desert world, sand skies",
                AccentColor = new Color(0.80f, 0.60f, 0.35f, 1f),
                GroundTowns = new string[] { "Al Dhanab Port", "Sand Market", "Dune Landing", "Al Dhanab Prime", "Oasis District", "Caravan Reach", "Amber Harbor", "Desert Gate" },
                SkyStationName = "Al Dhanab Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Logi,
                Name = "Logi",
                Subtitle = "19 stations — frontier world, lavender skies",
                AccentColor = new Color(0.60f, 0.50f, 0.85f, 1f),
                GroundTowns = new string[] { "Logi Port", "Lavender Reach", "Logi Prime", "Frontier District", "Star Market", "Logi Landing", "Violet Harbor", "Outpost Prime" },
                SkyStationName = "Logi Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Ecaz,
                Name = "Ecaz",
                Subtitle = "19 stations — fogwood world, misty green skies",
                AccentColor = new Color(0.55f, 0.80f, 0.45f, 1f),
                GroundTowns = new string[] { "Ecaz Port", "Fogwood Landing", "Mist District", "Ecaz Prime", "Semuta Market", "Green Harbor", "Fog Reach", "Woodland Coast" },
                SkyStationName = "Ecaz Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Ishkal,
                Name = "Ishkal",
                Subtitle = "19 stations — rocky world, copper skies",
                AccentColor = new Color(0.70f, 0.40f, 0.25f, 1f),
                GroundTowns = new string[] { "Ishkal Port", "Copper Landing", "Rock District", "Ishkal Prime", "Canyon Market", "Stone Reach", "Cliff Harbor", "Ore Row" },
                SkyStationName = "Ishkal Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Corrin,
                Name = "Corrin",
                Subtitle = "19 stations — battle world, ember skies",
                AccentColor = new Color(0.85f, 0.35f, 0.25f, 1f),
                GroundTowns = new string[] { "Corrin Port", "Battle Landing", "Ember District", "Corrin Prime", "Butlerian Memorial", "War Market", "Ash Reach", "Victory Harbor" },
                SkyStationName = "Corrin Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Harmonthep,
                Name = "Harmonthep",
                Subtitle = "19 stations — frontier world, slate skies",
                AccentColor = new Color(0.45f, 0.55f, 0.65f, 1f),
                GroundTowns = new string[] { "Harmonthep Port", "Slate Landing", "Frontier District", "Harmonthep Prime", "Grey Harbor", "Border Market", "Stone Reach", "Outpost Row" },
                SkyStationName = "Harmonthep Highport",
            },
            new PlanetInfo
            {
                World = WorldId.Sikun,
                Name = "Sikun",
                Subtitle = "19 stations — frontier world, indigo skies",
                AccentColor = new Color(0.35f, 0.45f, 0.80f, 1f),
                GroundTowns = new string[] { "Sikun Port", "Indigo Landing", "Sikun Prime", "Frontier District", "Star Harbor", "Sikun Market", "Deep Blue Reach", "Outpost Prime" },
                SkyStationName = "Sikun Highport",
            },
        };

        public static PlanetInfo For(WorldId world)
        {
            return Planets[WorldData.DuneIndex(world)];
        }

        // Build #402: Dune + GoF2 generic planets share this
        // table shape; ForAny/NameFor/AccentFor/TownName read
        // whichever table owns the world.
        public static PlanetInfo ForAny(WorldId world)
        {
            if (world == WorldId.StrangerThings)
                return StrangerData.Planet; // v599
            if (world == WorldId.Gof1Tortuga)
                return ExtraData.TortugaPlanet; // v608
            if (world == WorldId.Gof1EdenPrime)
                return ExtraData.EdenPrimePlanet; // v608
            return WorldData.IsExtraWorld(world)
                ? ExtraData.For(world)
                : WorldData.IsNeoxWorld(world)
                ? NeoxData.For(world)
                : WorldData.IsGof2World(world)
                ? Gof2Data.For(world) : For(world);
        }

        public static string NameFor(WorldId world)
        {
            return WorldData.IsGenericPlanetWorld(world)
                ? ForAny(world).Name : world.ToString();
        }

        public static Color AccentFor(WorldId world)
        {
            return WorldData.IsGenericPlanetWorld(world)
                ? ForAny(world).AccentColor : Color.white;
        }

        // Display name of any Dune town (28-slot layout): ground
        // towns from the table, stations named for the planet.
        public static string TownName(TownId town)
        {
            WorldId world = WorldData.GenericWorldOfTown(town);
            PlanetInfo info = ForAny(world);
            int slot = WorldData.GenericTownSlot(town);
            // Build #405 (Jesse): Kappa ocean carries copies of
            // the Terran Outpost underwater stations, with the
            // Deep station names identical across Kappa, Terran
            // Outpost and Earth (Faithful Rebels = South Deep).
            if (world == WorldId.DeepKappaColonialNavy
                || world == WorldId.DeepKappaRebel
                || world == WorldId.DeepKappaPirate
                || world == WorldId.DeepKappaAquarianMysteriousMarineSpecies
                || world == WorldId.Gof1OogutjeriPlanet2)
            {
                switch (slot)
                {
                    case 5: return "Water Station";
                    case 6: return "North Water Station";
                    case 7: return "East Water Station";
                    case 8: return "West Water Station";
                    case 9: return "North Deep Station";
                    case 10: return "East Deep Station";
                    case 11: return "West Deep Station";
                    case 12: return "Faithful Rebels";
                    case 13: return "Abyss Deep Station";
                    case 22: return "Far North Water Station";
                    case 23: return "North-East Deep Station";
                    case 24: return "North-West Deep Station";
                    case 25: return "South-East Deep Station";
                    case 26: return "South-West Deep Station";
                    case 27: return "Far South Deep Station";
                }
            }
            switch (slot)
            {
                case 0: return info.GroundTowns[0];
                case 1: return info.GroundTowns[1];
                case 2: return info.GroundTowns[2];
                case 3: return info.Name + " Oil Rig";
                case 4: return info.SkyStationName;
                case 5: return info.Name + " Water Station";
                case 6: return info.Name + " Water Station North";
                case 7: return info.Name + " Water Station East";
                case 8: return info.Name + " Water Station West";
                case 9: return info.Name + " Deep Station North";
                case 10: return info.Name + " Deep Station East";
                case 11: return info.Name + " Deep Station West";
                case 12: return info.Name + " Deep Station South";
                case 13: return info.Name + " Deep Station Abyss";
                case 14: return info.GroundTowns[3];
                case 15: return info.GroundTowns[4];
                case 16: return info.GroundTowns[5];
                case 17: return info.GroundTowns[6];
                case 18: return info.GroundTowns[7];
                case 19: return info.Name + " Mine Central";
                case 20: return info.Name + " Mine West Drift";
                case 21: return info.Name + " Mine East Drift";
                case 22: return info.Name + " Water Station Far North";
                case 23: return info.Name + " Deep Station North East";
                case 24: return info.Name + " Deep Station North West";
                case 25: return info.Name + " Deep Station South East";
                case 26: return info.Name + " Deep Station South West";
                default: return info.Name + " Deep Station Far South";
            }
        }
    }
}
