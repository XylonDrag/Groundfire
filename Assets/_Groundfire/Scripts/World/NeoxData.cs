// Groundfire — Galaxy on Fire 3 Neox Sector data
// (build #403 / v395, Jesse, 2026-12-18).
//
// The 25 Neox locations from Jesse's Neox Sector map
// (1003618003_1_1c9n.png; his link
// https://share.google/hfij7jePVezR0vj7i — credited in
// CreditsUI): Anchorage (first colony), unlock steps 1-22
// (Lazuline .. Orpheus), then Shharrt and Rupture, which
// hold no step on the map. Map positions/nebulae are from
// the game's galaxy-map scene and unlock order/bosses from
// the game data, per the map itself. Each system is ONE
// planet/world named for the system (GoF3 locations are
// single sites; Mkkt Bkkt Club is the map's grey hub, built
// as a world so races/arena have a home). Galaxy Map order:
// after the 34 GoF2 systems, before Midorian, on their own
// "Galaxy on Fire 3 — Neox" category pages.
//
// Additive only: WorldIds 186-210, TownIds 5211-5910,
// offsets +3,720,000..+4,200,000 m. Each world lazy-builds
// through the generic-planet machinery (generic index
// 158-182). Accent by map area nebula: Trim blue (Sh'Gaal,
// Gr'Gath gang), Porros orange/brown (Khador, Grey Shadow
// gang), Mkkt Bkkt grey hub, Rigant green (Ti-Nung, Indigo
// Brink). Ground-town names are creative (the map names
// locations, not towns); the sky station carries the
// location name. Descriptions/bosses in subtitles are the
// map's. One jumpgate per system at its sole planet.
using UnityEngine;

namespace Groundfire
{
    public static class NeoxData
    {
        public struct SystemInfo
        {
            public string Name;
            public string Faction;
            public string Area;
            public string NpcKind;
            public Color AccentColor;
            public WorldId[] Members;
            public string[] MemberNames;
        }

        public static readonly DuneData.PlanetInfo[] Planets =
            new DuneData.PlanetInfo[]
        {
            new DuneData.PlanetInfo
            {
                World = WorldId.Anchorage,
                Name = "Anchorage",
                Subtitle = "Neox Sector, Trim — first colony, game start (first colony) — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.89f, 1f),
                GroundTowns = new string[] { "First Colony", "Anchorage Port", "Colony Landing", "Trim Gate District", "Anchorage Harbor", "Founders' Row", "Anchorage Market", "Blue Reach" },
                SkyStationName = "Anchorage Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Lazuline,
                Name = "Lazuline",
                Subtitle = "Neox Sector, Trim — blue anomaly on the outer border (step 1) — Inan Kazu — 19 stations",
                AccentColor = new Color(0.414f, 0.677f, 0.92f, 1f),
                GroundTowns = new string[] { "Anomaly Watch", "Lazuline Port", "Blue Border Landing", "Lazuline Reach", "Kazu's Rest", "Lazuline Market", "Outer Border District", "Lazuline Heights" },
                SkyStationName = "Lazuline Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.NajadenParadise,
                Name = "Najaden Paradise",
                Subtitle = "Neox Sector, Trim — tropical resort world (step 2) — Sh'Orhn, Kl'Tark — 19 stations",
                AccentColor = new Color(0.424f, 0.414f, 0.92f, 1f),
                GroundTowns = new string[] { "Paradise Beach", "Najaden Port", "Resort Landing", "Palm District", "Najaden Harbor", "Sh'Orhn Suites", "Najaden Market", "Paradise Heights" },
                SkyStationName = "Najaden Paradise Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Icicles,
                Name = "Icicles",
                Subtitle = "Neox Sector, Trim — pirate-infested ice belt (step 3) — Th'Rrshr, Denyse Cadler — 19 stations",
                AccentColor = new Color(0.414f, 0.768f, 0.92f, 1f),
                GroundTowns = new string[] { "Jack Sparrow", "Davey Jones", "One-Eyed Willie", "Captain Hook", "Blackbeard", "Captain Kidd", "Anne Bonny", "Henry Morgan" },
                SkyStationName = "Icicles Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Paragon,
                Name = "Paragon",
                Subtitle = "Neox Sector, Trim — strip-mined, disputed world (step 4) — Reid Sladek — 19 stations",
                AccentColor = new Color(0.414f, 0.495f, 0.92f, 1f),
                GroundTowns = new string[] { "Jack Sparrow", "Davey Jones", "One-Eyed Willie", "Captain Hook", "Blackbeard", "Captain Kidd", "Anne Bonny", "Henry Morgan" },
                SkyStationName = "Paragon Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.NeoVegas,
                Name = "Neo Vegas",
                Subtitle = "Neox Sector, Trim — casino hub in the Barrens (step 5) — Bl'Arek — 19 stations",
                AccentColor = new Color(0.414f, 0.859f, 0.92f, 1f),
                GroundTowns = new string[] { "Jack Sparrow", "Davey Jones", "One-Eyed Willie", "Captain Hook", "Blackbeard", "Captain Kidd", "Anne Bonny", "Henry Morgan" },
                SkyStationName = "Neo Vegas Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Geminus,
                Name = "Geminus",
                Subtitle = "Neox Sector, Trim — evacuated colony (step 6) — D'rak, Rkkt Bkkt, Ulrus — 19 stations",
                AccentColor = new Color(0.414f, 0.586f, 0.92f, 1f),
                GroundTowns = new string[] { "Jack Sparrow", "Davey Jones", "One-Eyed Willie", "Captain Hook", "Blackbeard", "Captain Kidd", "Anne Bonny", "Henry Morgan" },
                SkyStationName = "Geminus Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.PorrosPort,
                Name = "Porros Port",
                Subtitle = "Neox Sector, Trim — slipstream gate towards Porros (step 7) — Ica'Brn — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.89f, 1f),
                GroundTowns = new string[] { "Slipstream Port", "Porros Landing", "Gate District", "Porros Harbor", "Ica'Brn Dock", "Porros Market", "Transit Reach", "Porros Heights" },
                SkyStationName = "Porros Port Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.PhoenixStation,
                Name = "Phoenix Station",
                Subtitle = "Neox Sector, Trim — wrecked Vortex observatory (step 8) — Vh'arus Tengs — 19 stations",
                AccentColor = new Color(0.414f, 0.677f, 0.92f, 1f),
                GroundTowns = new string[] { "Phoenix Port", "Observatory Landing", "Vortex District", "Phoenix Harbor", "Tengs' Watch", "Phoenix Market", "Wreck Reach", "Phoenix Heights" },
                SkyStationName = "Phoenix Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Thorn,
                Name = "Thorn",
                Subtitle = "Neox Sector, Trim — abandoned Vossk fortress (step 9) — Sh'Gaal (big boss, Gr'Gath gang) — 19 stations",
                AccentColor = new Color(0.424f, 0.414f, 0.92f, 1f),
                GroundTowns = new string[] { "Thorn Port", "Fortress Landing", "Sh'Gaal Bastion", "Thorn District", "Gr'Gath Harbor", "Thorn Prime", "Thorn Market", "Thorn Reach" },
                SkyStationName = "Thorn Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Rhea,
                Name = "Rhea",
                Subtitle = "Neox Sector, Porros — Rings of Rhea, Rhea Splinters (step 10) — Sh'Tare, Surman Rod — 19 stations",
                AccentColor = new Color(0.92f, 0.535f, 0.414f, 1f),
                GroundTowns = new string[] { "Rhea Port", "Ring Landing", "Splinter District", "Rhea Harbor", "Sh'Tare Dock", "Rhea Market", "Surman Reach", "Rhea Heights" },
                SkyStationName = "Rhea Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.SurveyMain,
                Name = "Survey Main",
                Subtitle = "Neox Sector, Porros — Starfire base, Survey Post (step 11) — Th'ashiik — 19 stations",
                AccentColor = new Color(0.92f, 0.809f, 0.414f, 1f),
                GroundTowns = new string[] { "Survey Port", "Starfire Landing", "Survey District", "Survey Harbor", "Th'ashiik Post", "Survey Market", "Survey Reach", "Survey Heights" },
                SkyStationName = "Survey Main Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.SSpill,
                Name = "S'Spill",
                Subtitle = "Neox Sector, Porros — jump-route nexus (step 12) — Jaden Thee — 19 stations",
                AccentColor = new Color(0.92f, 0.444f, 0.414f, 1f),
                GroundTowns = new string[] { "Nexus Port", "S'Spill Landing", "Jump District", "S'Spill Harbor", "Thee's Crossing", "S'Spill Market", "Route Reach", "S'Spill Heights" },
                SkyStationName = "S'Spill Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Nova,
                Name = "Nova",
                Subtitle = "Neox Sector, Porros — star about to go supernova (step 13) — Korgus Rhena — 19 stations",
                AccentColor = new Color(0.92f, 0.718f, 0.414f, 1f),
                GroundTowns = new string[] { "Nova Port", "Supernova Landing", "Nova District", "Nova Harbor", "Rhena Watch", "Nova Market", "Nova Reach", "Nova Heights" },
                SkyStationName = "Nova Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Transit12,
                Name = "Transit 12",
                Subtitle = "Neox Sector, Porros — shattered planet (step 14) — Khador (big boss, Grey Shadow gang), Tsun Kha — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.475f, 1f),
                GroundTowns = new string[] { "Shattered Port", "Transit Landing", "Grey Shadow District", "Transit Harbor", "Khador's Lab", "Transit Market", "Transit Reach", "Transit Heights" },
                SkyStationName = "Transit 12 Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.QhufusThirst,
                Name = "Qhufu's Thirst",
                Subtitle = "Neox Sector, Porros — dust cloud, plague station (step 15) — Vhitarr — 19 stations",
                AccentColor = new Color(0.92f, 0.627f, 0.414f, 1f),
                GroundTowns = new string[] { "Jack Sparrow", "Davey Jones", "One-Eyed Willie", "Captain Hook", "Blackbeard", "Captain Kidd", "Anne Bonny", "Henry Morgan" },
                SkyStationName = "Qhufu's Thirst Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Colossus,
                Name = "Colossus",
                Subtitle = "Neox Sector, Porros — gas giant with buried wrecks (step 16) — Snotch, Nheeta — 19 stations",
                AccentColor = new Color(0.92f, 0.9f, 0.414f, 1f),
                GroundTowns = new string[] { "Jack Sparrow", "Davey Jones", "One-Eyed Willie", "Captain Hook", "Blackbeard", "Captain Kidd", "Anne Bonny", "Henry Morgan" },
                SkyStationName = "Colossus Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Cornucopia,
                Name = "Cornucopia",
                Subtitle = "Neox Sector, Porros — glow field held by the Vossk (step 17) — Mudshark — 19 stations",
                AccentColor = new Color(0.92f, 0.535f, 0.414f, 1f),
                GroundTowns = new string[] { "Glow Port", "Cornucopia Landing", "Glow District", "Cornucopia Harbor", "Mudshark Den", "Cornucopia Market", "Glow Reach", "Cornucopia Heights" },
                SkyStationName = "Cornucopia Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Sapphire,
                Name = "Sapphire",
                Subtitle = "Neox Sector, Porros — last water world (step 18) — Mortak, T'hebuk — 19 stations",
                AccentColor = new Color(0.92f, 0.809f, 0.414f, 1f),
                GroundTowns = new string[] { "Sapphire Port", "Last Water Landing", "Sapphire District", "Sapphire Harbor", "Mortak Dock", "Sapphire Market", "Water Reach", "Sapphire Heights" },
                SkyStationName = "Sapphire Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.MkktBkktClub,
                Name = "Mkkt Bkkt Club",
                Subtitle = "Neox Sector, Hub — races and arena events (grey hub, not a star system) (step 19) — 19 stations",
                AccentColor = new Color(0.62f, 0.62f, 0.65f, 1f),
                GroundTowns = new string[] { "Arena Gate", "Race Paddock", "Mkkt Bkkt Port", "Club Landing", "Gladiator District", "Mkkt Bkkt Market", "Champion Row", "Club Heights" },
                SkyStationName = "Mkkt Bkkt Club",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.IncidentAsh,
                Name = "Incident Ash",
                Subtitle = "Neox Sector, Rigant — Weasel, Incident Ash, Excavation Site (step 20) — Jodie Millstorm — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.586f, 1f),
                GroundTowns = new string[] { "Jack Sparrow", "Davey Jones", "One-Eyed Willie", "Captain Hook", "Blackbeard", "Captain Kidd", "Anne Bonny", "Henry Morgan" },
                SkyStationName = "Incident Ash Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.OrnothOrigin,
                Name = "Ornoth Origin",
                Subtitle = "Neox Sector, Rigant — Sanctum, Forlorn (step 21) — San-Kabaah — 19 stations",
                AccentColor = new Color(0.606f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Sanctum Port", "Ornoth Landing", "Forlorn District", "Ornoth Harbor", "San-Kabaah Rest", "Ornoth Market", "Origin Reach", "Ornoth Heights" },
                SkyStationName = "Ornoth Origin Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Orpheus,
                Name = "Orpheus",
                Subtitle = "Neox Sector, Rigant — Asteroid Field, Science Hub, Docks (step 22) — Dharvok — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.495f, 1f),
                GroundTowns = new string[] { "Science Port", "Orpheus Landing", "Hub District", "Orpheus Harbor", "Dharvok Dock", "Orpheus Market", "Asteroid Reach", "Orpheus Heights" },
                SkyStationName = "Orpheus Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Shharrt,
                Name = "Shharrt",
                Subtitle = "Neox Sector, Rigant — Obsidian Armory, Sh'urrn, Imperial Fleet (no step) — Rh'ash — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.768f, 1f),
                GroundTowns = new string[] { "Obsidian Port", "Armory Landing", "Shharrt District", "Imperial Harbor", "Rh'ash Bastion", "Shharrt Market", "Sh'urrn Reach", "Shharrt Heights" },
                SkyStationName = "Shharrt Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Rupture,
                Name = "Rupture",
                Subtitle = "Neox Sector, Rigant — Looking Glass, The Chasm, The Hive (no step) — Ti-Nung (big boss, Indigo Brink), R'Hakesh — 19 stations",
                AccentColor = new Color(0.424f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Jack Sparrow", "Davey Jones", "One-Eyed Willie", "Captain Hook", "Blackbeard", "Captain Kidd", "Anne Bonny", "Henry Morgan" },
                SkyStationName = "Rupture Station",
            },
        };

        public static readonly SystemInfo[] Systems =
            new SystemInfo[]
        {
            new SystemInfo
            {
                Name = "Anchorage System",
                Faction = "Galaxy on Fire 3 Neox — Trim",
                Area = "Trim",
                NpcKind = "Terran",
                AccentColor = new Color(0.414f, 0.92f, 0.89f, 1f),
                Members = new WorldId[] { WorldId.Anchorage },
                MemberNames = new string[] { "Anchorage" },
            },
            new SystemInfo
            {
                Name = "Lazuline System",
                Faction = "Galaxy on Fire 3 Neox — Trim",
                Area = "Trim",
                NpcKind = "Mixture",
                AccentColor = new Color(0.414f, 0.677f, 0.92f, 1f),
                Members = new WorldId[] { WorldId.Lazuline },
                MemberNames = new string[] { "Lazuline" },
            },
            new SystemInfo
            {
                Name = "Najaden Paradise System",
                Faction = "Galaxy on Fire 3 Neox — Trim",
                Area = "Trim",
                NpcKind = "Terran",
                AccentColor = new Color(0.424f, 0.414f, 0.92f, 1f),
                Members = new WorldId[] { WorldId.NajadenParadise },
                MemberNames = new string[] { "Najaden Paradise" },
            },
            new SystemInfo
            {
                Name = "Icicles System",
                Faction = "Galaxy on Fire 3 Neox — Trim",
                Area = "Trim",
                NpcKind = "Pirate",
                AccentColor = new Color(0.414f, 0.768f, 0.92f, 1f),
                Members = new WorldId[] { WorldId.Icicles },
                MemberNames = new string[] { "Icicles" },
            },
            new SystemInfo
            {
                Name = "Paragon System",
                Faction = "Galaxy on Fire 3 Neox — Trim",
                Area = "Trim",
                NpcKind = "Pirate",
                AccentColor = new Color(0.414f, 0.495f, 0.92f, 1f),
                Members = new WorldId[] { WorldId.Paragon },
                MemberNames = new string[] { "Paragon" },
            },
            new SystemInfo
            {
                Name = "Neo Vegas System",
                Faction = "Galaxy on Fire 3 Neox — Trim",
                Area = "Trim",
                NpcKind = "Pirate",
                AccentColor = new Color(0.414f, 0.859f, 0.92f, 1f),
                Members = new WorldId[] { WorldId.NeoVegas },
                MemberNames = new string[] { "Neo Vegas" },
            },
            new SystemInfo
            {
                Name = "Geminus System",
                Faction = "Galaxy on Fire 3 Neox — Trim",
                Area = "Trim",
                NpcKind = "Pirate",
                AccentColor = new Color(0.414f, 0.586f, 0.92f, 1f),
                Members = new WorldId[] { WorldId.Geminus },
                MemberNames = new string[] { "Geminus" },
            },
            new SystemInfo
            {
                Name = "Porros Port System",
                Faction = "Galaxy on Fire 3 Neox — Trim",
                Area = "Trim",
                NpcKind = "Mixture",
                AccentColor = new Color(0.414f, 0.92f, 0.89f, 1f),
                Members = new WorldId[] { WorldId.PorrosPort },
                MemberNames = new string[] { "Porros Port" },
            },
            new SystemInfo
            {
                Name = "Phoenix Station System",
                Faction = "Galaxy on Fire 3 Neox — Trim",
                Area = "Trim",
                NpcKind = "Mixture",
                AccentColor = new Color(0.414f, 0.677f, 0.92f, 1f),
                Members = new WorldId[] { WorldId.PhoenixStation },
                MemberNames = new string[] { "Phoenix Station" },
            },
            new SystemInfo
            {
                Name = "Thorn System",
                Faction = "Galaxy on Fire 3 Neox — Trim",
                Area = "Trim",
                NpcKind = "Vossk",
                AccentColor = new Color(0.424f, 0.414f, 0.92f, 1f),
                Members = new WorldId[] { WorldId.Thorn },
                MemberNames = new string[] { "Thorn" },
            },
            new SystemInfo
            {
                Name = "Rhea System",
                Faction = "Galaxy on Fire 3 Neox — Porros",
                Area = "Porros",
                NpcKind = "Mixture",
                AccentColor = new Color(0.92f, 0.535f, 0.414f, 1f),
                Members = new WorldId[] { WorldId.Rhea },
                MemberNames = new string[] { "Rhea" },
            },
            new SystemInfo
            {
                Name = "Survey Main System",
                Faction = "Galaxy on Fire 3 Neox — Porros",
                Area = "Porros",
                NpcKind = "Terran",
                AccentColor = new Color(0.92f, 0.809f, 0.414f, 1f),
                Members = new WorldId[] { WorldId.SurveyMain },
                MemberNames = new string[] { "Survey Main" },
            },
            new SystemInfo
            {
                Name = "S'Spill System",
                Faction = "Galaxy on Fire 3 Neox — Porros",
                Area = "Porros",
                NpcKind = "Mixture",
                AccentColor = new Color(0.92f, 0.444f, 0.414f, 1f),
                Members = new WorldId[] { WorldId.SSpill },
                MemberNames = new string[] { "S'Spill" },
            },
            new SystemInfo
            {
                Name = "Nova System",
                Faction = "Galaxy on Fire 3 Neox — Porros",
                Area = "Porros",
                NpcKind = "Mixture",
                AccentColor = new Color(0.92f, 0.718f, 0.414f, 1f),
                Members = new WorldId[] { WorldId.Nova },
                MemberNames = new string[] { "Nova" },
            },
            new SystemInfo
            {
                Name = "Transit 12 System",
                Faction = "Galaxy on Fire 3 Neox — Porros",
                Area = "Porros",
                NpcKind = "Grey",
                AccentColor = new Color(0.92f, 0.414f, 0.475f, 1f),
                Members = new WorldId[] { WorldId.Transit12 },
                MemberNames = new string[] { "Transit 12" },
            },
            new SystemInfo
            {
                Name = "Qhufu's Thirst System",
                Faction = "Galaxy on Fire 3 Neox — Porros",
                Area = "Porros",
                NpcKind = "Pirate",
                AccentColor = new Color(0.92f, 0.627f, 0.414f, 1f),
                Members = new WorldId[] { WorldId.QhufusThirst },
                MemberNames = new string[] { "Qhufu's Thirst" },
            },
            new SystemInfo
            {
                Name = "Colossus System",
                Faction = "Galaxy on Fire 3 Neox — Porros",
                Area = "Porros",
                NpcKind = "Pirate",
                AccentColor = new Color(0.92f, 0.9f, 0.414f, 1f),
                Members = new WorldId[] { WorldId.Colossus },
                MemberNames = new string[] { "Colossus" },
            },
            new SystemInfo
            {
                Name = "Cornucopia System",
                Faction = "Galaxy on Fire 3 Neox — Porros",
                Area = "Porros",
                NpcKind = "Vossk",
                AccentColor = new Color(0.92f, 0.535f, 0.414f, 1f),
                Members = new WorldId[] { WorldId.Cornucopia },
                MemberNames = new string[] { "Cornucopia" },
            },
            new SystemInfo
            {
                Name = "Sapphire System",
                Faction = "Galaxy on Fire 3 Neox — Porros",
                Area = "Porros",
                NpcKind = "Mixture",
                AccentColor = new Color(0.92f, 0.809f, 0.414f, 1f),
                Members = new WorldId[] { WorldId.Sapphire },
                MemberNames = new string[] { "Sapphire" },
            },
            new SystemInfo
            {
                Name = "Mkkt Bkkt Club System",
                Faction = "Galaxy on Fire 3 Neox — Hub",
                Area = "Hub",
                NpcKind = "Mixture",
                AccentColor = new Color(0.62f, 0.62f, 0.65f, 1f),
                Members = new WorldId[] { WorldId.MkktBkktClub },
                MemberNames = new string[] { "Mkkt Bkkt Club" },
            },
            new SystemInfo
            {
                Name = "Incident Ash System",
                Faction = "Galaxy on Fire 3 Neox — Rigant",
                Area = "Rigant",
                NpcKind = "Pirate",
                AccentColor = new Color(0.414f, 0.92f, 0.586f, 1f),
                Members = new WorldId[] { WorldId.IncidentAsh },
                MemberNames = new string[] { "Incident Ash" },
            },
            new SystemInfo
            {
                Name = "Ornoth Origin System",
                Faction = "Galaxy on Fire 3 Neox — Rigant",
                Area = "Rigant",
                NpcKind = "Mixture",
                AccentColor = new Color(0.606f, 0.92f, 0.414f, 1f),
                Members = new WorldId[] { WorldId.OrnothOrigin },
                MemberNames = new string[] { "Ornoth Origin" },
            },
            new SystemInfo
            {
                Name = "Orpheus System",
                Faction = "Galaxy on Fire 3 Neox — Rigant",
                Area = "Rigant",
                NpcKind = "Terran",
                AccentColor = new Color(0.414f, 0.92f, 0.495f, 1f),
                Members = new WorldId[] { WorldId.Orpheus },
                MemberNames = new string[] { "Orpheus" },
            },
            new SystemInfo
            {
                Name = "Shharrt System",
                Faction = "Galaxy on Fire 3 Neox — Rigant",
                Area = "Rigant",
                NpcKind = "Vossk",
                AccentColor = new Color(0.414f, 0.92f, 0.768f, 1f),
                Members = new WorldId[] { WorldId.Shharrt },
                MemberNames = new string[] { "Shharrt" },
            },
            new SystemInfo
            {
                Name = "Rupture System",
                Faction = "Galaxy on Fire 3 Neox — Rigant",
                Area = "Rigant",
                NpcKind = "Pirate",
                AccentColor = new Color(0.424f, 0.92f, 0.414f, 1f),
                Members = new WorldId[] { WorldId.Rupture },
                MemberNames = new string[] { "Rupture" },
            },
        };

        // One jumpgate per Neox system, at its sole planet
        // (parallel to Systems; every entry is that planet).
        public static WorldId GateWorldForSystem(int systemIndex)
        {
            return systemIndex >= 0 && systemIndex < Systems.Length
                ? Systems[systemIndex].Members[0] : (WorldId)(-1);
        }

        public static bool HasJumpGate(WorldId world)
        {
            return WorldData.IsNeoxWorld(world);
        }

        public static DuneData.PlanetInfo For(WorldId world)
        {
            return Planets[WorldData.NeoxIndex(world)];
        }

        public static string FactionFor(WorldId world)
        {
            for (int i = 0; i < Systems.Length; i++)
            {
                if (Systems[i].Members[0] == world)
                {
                    return Systems[i].Faction;
                }
            }
            return "Galaxy on Fire 3 Neox";
        }

        // NPC ship flavour by location (NpcSpawner.
        // PickNeoxShipId): Pirate / Vossk / Terran / Grey,
        // Mixture everywhere else.
        public static string NpcKindFor(WorldId world)
        {
            for (int i = 0; i < Systems.Length; i++)
            {
                if (Systems[i].Members[0] == world)
                {
                    return Systems[i].NpcKind;
                }
            }
            return "Mixture";
        }
    }
}
