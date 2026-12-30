// Groundfire — shared enums + world layout constants (DESIGN.md §1, §10).
// Android-only build (scope change 2026-11-27). No desktop-specific code here.
using UnityEngine;

namespace Groundfire
{
    // 2026-11-29 (Jesse): ocean/sky/deep-water stations act as
    // garages. Appended AFTER the towns so old saves (which store
    // town as an int) are unaffected. The jump-gate/space agent's
    // space station appends after these.
    // 2026-11-30 (Jesse: new ground regions + ocean on all sides):
    // EIGHT ocean stations APPENDED (never insert - the int values
    // are stored in saves: SaveData.currentTown, MissionData
    // from/to). Floating stations (WaterStation*) sit at -1000 m
    // like the existing WaterStation; Deep stations sit at varying
    // depths (see WorldData station positions + gear notes in the
    // regions report). Economy arrays grow 6 -> 14 (see
    // EconomyManager / CommodityData — new towns share the
    // WaterStation price column, no new price data invented).
    // 2026-11-30 (Jesse: new towns in the five new regions): FIVE
    // ground towns APPENDED after the ocean stations (values 14-18,
    // never insert - the int values are stored in saves). Economy
    // arrays grow 14 -> 19; the new towns share the WaterStation
    // price column like the ocean stations (CommodityData).
    // 2026-11-30 (Jesse: underground mine): THREE mine stations
    // APPENDED after the new-region towns (values 19-21, never
    // insert - the int values are stored in saves). Economy arrays
    // grow 19 -> 22; the mine stations share the WaterStation price
    // column like the ocean stations (CommodityData).
    // 2026-12-02 (Jesse: galaxy map — Terran + Vossk homeworlds,
    // build 16 world layer): the homeworld a town belongs to.
    // Terran is 0, so old saves (no world field) read as Terran.
    // 2026-12-08 (build #260): seven new home worlds
    // APPENDED (never insert - the int values are stored in
    // saves): Octopod 7, Grey 8, Bobolian 9, Ceti 10,
    // Leonid 11, Occular 12, OldOnes 13.
    // 2026-12-08 (build #264): the Kaamo World APPENDED
    // (never insert): Kaamo 14.
    // 2026-12-08 (build #266): the Water World APPENDED
    // (never insert): Water 15.
    // 2026-12-09 (build #307): four duplicate home worlds
    // APPENDED (never insert - the int values are stored in
    // saves): Vossk2 16, Nivelian2 17, Midorian2 18, Pirate2 19.
    // 2026-12-12 (build #377 — Sol planet worlds): the seven
    // remaining Sol planets APPENDED as real landable worlds
    // (never insert): Mercury 20, Venus 21, Jupiter 22,
    // Saturn 23, Uranus 24, Neptune 25, Pluto 26. Mars is
    // Mars, as before.
    // 2026-12-13 (build #383 / v375 — Jesse: Earth must be a
    // SEPARATE world from Eden Prime/Terran): Earth APPENDED
    // (never insert) as WorldId 27, its own world at +540,000 m
    // (see EarthOffsetX below). Terran stays Eden Prime only;
    // the #382 dual-identity flag is gone.
    public enum WorldId { Terran, Vossk, Void, Mars, Nivelian, Midorian, Pirate, Octopod, Grey, Bobolian, Ceti, Leonid, Occular, OldOnes, Kaamo, Water, Vossk2, Nivelian2, Midorian2, Pirate2, Mercury, Venus, Jupiter, Saturn, Uranus, Neptune, Pluto, Earth, Arrakis, Caladan, GiediPrime, Ix, Kaitain, Poritrin, SalusaSecundus, Tleilax, Richese, Chusuk, Hagal, OldEarth, Grumman, Gamont, BelaTegeuse, Ishia, Rossak, AlDhanab, Logi, Ecaz, Ishkal, Corrin, Harmonthep, Sikun,
        // Build #402 (Jesse, 2026-12-18): the 134 new Galaxy
        // on Fire 2 planet worlds APPENDED (52-185, wiki
        // faction order; Kaamo already existed). Never insert.
        IoOmbak, DendraEkta, Carme, Nepis, TsojDelev, KalunAmir, GomeC, Nyrand, Alioth, DamarqueI, Kothar, Valadon, KoOn, Epigome, Arpalys, Isonoma, Dis, Unotok, Zepar, LonNion, Kanado, Decimus, Emisto, Binon, Coppolite, Taygete, Festus, Dima, Fejar, Maissa, Sobotnik, Kumppa, Teres, PluralZ, Marktesh, UrdaArcturius, Kappa, Suttnar, Tornard, Lopat, InariOnu, Orcon, Sorox, Oni, Thynome, BAkrram, EKkide, MakkeSIk, ARkOomk, BakWOk, VuS, BorMOkk, BakSOndorr, KanTarr, SPorrk, UkkaNIma, EkrrURra, KAne, Narsaxa, KkitSUkk, LIkirr, SInokk, FErr, BAkka, BErrokk, GaKkrr, TRryTRry, NArrki, MeTokka, PErrka, MaRrkka, MAnkk, VaLerrm, OMuarkk, BraMurr, PArrenkk, RrOstam, GUkkion, BaRrtu, KMirkk, Nehma, NesoAehma, Duhnu, NehSuhnu, LanManeh, Katashan, Nevan, Okana, Shelen, Genoh, Hamina, Gesehn, Aoeh, AhmaEsoh, Nehbru, Mahasa, Anesa, Gehlon, Poseho, Ehna, Himo, Bosmeh, Sahi, Siameh, KallstaOmba, Euclades, Dekato, PsaTori, SaoNoma, Naneroh, Valpatro, Luur, VarLupra, Tadram, DeuterIV, YrdalGedal, Heinsten, VarHastra, Kernstal, Midantha, Tergalon, PsaLeri, Merlur, SaoLaros, VarDestro, Quineros, SaoPerula, Merxde, Selbah, Valkyrie, Scion, Nosdron, Coromesk, Bervegor,
        // Build #403 (Jesse, 2026-12-18): the 25 Galaxy
        // on Fire 3 Neox Sector worlds APPENDED
        // (186-210, map unlock order). Never insert.
        Anchorage, Lazuline, NajadenParadise, Icicles, Paragon, NeoVegas, Geminus, PorrosPort, PhoenixStation, Thorn, Rhea, SurveyMain, SSpill, Nova, Transit12, QhufusThirst, Colossus, Cornucopia, Sapphire, MkktBkktClub, IncidentAsh, OrnothOrigin, Orpheus, Shharrt, Rupture,
        // Build #404 (Jesse): GoF1 + Alliances + Deep worlds APPENDED (211-465). Never insert.
        Gof1Vega15, Gof1Phoebos, Gof1Isinor12, Gof1Walhalla, Gof1IhIv, Gof1OdoruX, Gof1QSigruo, Gof1JeRe9, Gof1Arcturius, Gof1HweNroh2, Gof1Egayo, Gof1Nousys, Gof1Veneno, Gof1EkugudiDecimus, Gof1Stellar, Gof1StMartin, Gof1AbewaSecundus, Gof1Osome, Gof1SyacNyopua, Gof1Rift, Gof1Oyakia, Gof1Aikag9, Gof1NoassV, Gof1AfoarVii, Gof1ZionIi, Gof1Dotajou, Gof1Eop7, Gof1Gyro, Gof1Buk, Gof1AfosaoQuintus, Gof1Lequidi2, Gof1Efuku, Gof1Upoha, Gof1BoTeyV, Gof1Ruhisa, Gof1Danube, Gof1Platon, Gof1ErumSeaLambda, Gof1Trup, Gof1Agum9, Gof1Leria, Gof1Messina, Gof1BawQuio, Gof1Rahui, Gof1Alexandria, Gof1Valkyrie, Gof1EypXi, Gof1KoXoEpsilon, Gof1Tetuo7, Gof1LuoyIv, Gof1Mekka, Gof1Saggitarius, Gof1Koiss, Gof1Figawa4, Gof1OppayX, Gof1Nautilus, Gof1NewChicago, Gof1Idufae6, Gof1OtaruaOctavus, Gof1LordNelson, Gof1ZuxeGo, Gof1Pertess, Gof1Ness, Gof1Hazeka, Gof1Tomabori6, Gof1KatarIv, Gof1UzerIx, Gof1VascoDaGama, Gof1Iary, Gof1OmariMu, Gof1Kagoshima, Gof1Irotexo, Gof1PugeJoTertius, Gof1AudoaruVii, Gof1PortRoyal, Gof1PolpuRik, Gof1Itnou, Gof1Byac, Gof1UsohaNonus, Gof1Majesty, Gof1JokXor, Gof1KaxoIi, Gof1Uanuaquo, Gof1CehLibSextus, Gof1MurnmulPlanet1, Gof1MurnmulPlanet2, Gof1MurnmulPlanet3, Gof1MurnmulPlanet4, Gof1KutoquialPlanet1, Gof1KutoquialPlanet2, Gof1HeliosPlanet1, Gof1HeliosPlanet2, Gof1HeliosPlanet3, Gof1NoleralaPlanet1, Gof1NoleralaPlanet2, Gof1NoleralaPlanet3, Gof1CookPlanet1, Gof1CookPlanet2, Gof1CookPlanet3, Gof1CookPlanet4, Gof1UnkoPlanet1, Gof1UnkoPlanet2, Gof1UnkoPlanet3, Gof1Murrawain, Gof1KumbegoPlanet1, Gof1KumbegoPlanet2, Gof1KumbegoPlanet3, Gof1KumbegoPlanet4, Gof1CasiopeiaPlanet1, Gof1CasiopeiaPlanet2, Gof1CasiopeiaPlanet3, Gof1VespucciPlanet1, Gof1VespucciPlanet2, Gof1AlumeriamPlanet1, Gof1AlumeriamPlanet2, Gof1NumongenPlanet1, Gof1NumongenPlanet2, Gof1NumongenPlanet3, Gof1Nulu, Gof1UngeikalaPlanet1, Gof1UngeikalaPlanet2, Gof1UngeikalaPlanet3, Gof1Kumerapa, Gof1Monminda, Gof1NulakaiPlanet1, Gof1NulakaiPlanet2, Gof1NulakaiPlanet3, Gof1NulakaiPlanet4, Gof1NulakaiPlanet5, Gof1TjeykPlanet1, Gof1TjeykPlanet2, Gof1OogutoquiPlanet1, Gof1OogutoquiPlanet2, Gof1Lupus, Gof1MurnePlanet1, Gof1MurnePlanet2, Gof1MurnePlanet3, Gof1MurnePlanet4, Gof1NamakorowPlanet1, Gof1NamakorowPlanet2, Gof1KutoraminPlanet1, Gof1KutoraminPlanet2, Gof1KutoraminPlanet3, Gof1MitiungarPlanet1, Gof1MitiungarPlanet2, Gof1MitiungarPlanet3, Gof1Onuji, Gof1NoleromiPlanet1, Gof1NoleromiPlanet2, Gof1ArumaPlanet1, Gof1ArumaPlanet2, Gof1ArumaPlanet3, Gof1MudadindaPlanet1, Gof1MudadindaPlanet2, Gof1MudadindaPlanet3, Gof1MarePlanet1, Gof1MarePlanet2, Gof1MitjaliPlanet1, Gof1MitjaliPlanet2, Gof1Buriamako, Gof1MurnmoromPlanet1, Gof1MurnmoromPlanet2, Gof1OogutjeriPlanet1, Gof1OogutjeriPlanet2, Gof1PeesovPlanet1, Gof1PeesovPlanet2, Gof1PeesovPlanet3, Gof1MuriPlanet1, Gof1MuriPlanet2, Gof1TorosPlanet1, Gof1TorosPlanet2, Gof1Kudijeya, Gof1MurraparaPlanet1, Gof1MurraparaPlanet2, Gof1MurraparaPlanet3, Gof1NumbegoPlanet1, Gof1NumbegoPlanet2, Gof1NumbegoPlanet3, Gof1ZaiphabPlanet1, Gof1ZaiphabPlanet2, Gof1MitiuPlanet1, Gof1MitiuPlanet2, Gof1MitiuPlanet3, Gof1MitiuPlanet4, Gof1UnkoriallPlanet1, Gof1UnkoriallPlanet2, Gof1UnkoriallPlanet3, Gof1UnkoriallPlanet4, Gof1Murraonge, Gof1OuduaraonPlanet1, Gof1OuduaraonPlanet2, Gof1UngbuPlanet1, Gof1UngbuPlanet2, Gof1Inniu, Gof1NumPlanet1, Gof1NumPlanet2, Gof1NumPlanet3, Gof1KopereyaPlanet1, Gof1KopereyaPlanet2, Gof1KopereyaPlanet3, Gof1KopereyaPlanet4, Gof1KopereyaPlanet5, Gof1AloiPlanet1, Gof1AloiPlanet2, Gof1AloiPlanet3, Gof1AloiPlanet4, Gof1Murnminje, Gof1NgaraiyauPlanet1, Gof1NgaraiyauPlanet2, Gof1NgaraiyauPlanet3, Gof1Montorpun, Gof1FuryPlanet1, Gof1FuryPlanet2, Gof1FuryPlanet3, Gof1NordaparePlanet1, Gof1NordaparePlanet2, Gof1NordaparePlanet3, Gof1NordaparePlanet4, Gof1NordaparePlanet5, Gof1NumbaiPlanet1, Gof1NumbaiPlanet2, Gof1MinguPlanet1, Gof1MinguPlanet2, Gof1MinguPlanet3, Gof1Aries, Gof1NulPlanet1, Gof1NulPlanet2, Gof1MonakoraPlanet1, Gof1MonakoraPlanet2, Gof1Virgo, Gof1MukallontPlanet1, Gof1MukallontPlanet2, Gof1MukallontPlanet3, Gof1Turnminn, Gof1UngarbukaPlanet1, Gof1UngarbukaPlanet2, Gof1MirowaPlanet1, Gof1MirowaPlanet2, Gof1MirowaPlanet3, Gof1NungayaPlanet1, Gof1NungayaPlanet2, Gof1NungayaPlanet3, Gof1NungayaPlanet4, AlliancesTerranHomeSystem, AlliancesNivelianHomeSystem, AlliancesVosskHomeSystem, AlliancesShroudNebula, AlliancesInnerRealm, AlliancesVoidCluster, AlliancesBajeefawio1, AlliancesCitadel, DeepKappaColonialNavy, DeepKappaRebel, DeepKappaPirate, DeepKappaAquarianMysteriousMarineSpecies,
        // Build #416 (Jesse 2026-12-19): Void Boss system —
        // no planet, one Void-copy station, one boss NPC.
        VoidBoss = 466,
        // Build #516 (Jesse 2026-12-24): The Black Hole — one
        // space area, no station, no planet, giant black hole
        // + 15 ID4 alien fighters spawning out of it.
        BlackHole = 467,
        // v599 (Jesse 2026-12-28): Stranger system, planet
        // Stranger Things (Upside Down theme). Generic planet
        // world; town block 13079-13106 (generic index 439,
        // skipping 13051 = VoidBossStation).
        StrangerThings = 468,
        // v608 (Jesse 2026-12-29): Astere system missing
        // stations from his screenshot — Tortuga (Outlaw,
        // tech 2) and Eden Prime (Terran, tech 7) as generic
        // planet worlds; town blocks 13107-13134 / 13135-13162
        // (generic indices 440 / 441).
        Gof1Tortuga = 469,
        Gof1EdenPrime = 470 }

    // 2026-12-02 (Jesse: galaxy map, build 16 world layer): the
    // Vossk mirror towns, APPENDED (never insert — the int values
    // are stored in saves, same rule as every enum in this file).
    // Order mirrors the Terran towns exactly, so VosskX is always
    // Terran X + 22: VosskDusthaven = 22 ... VosskMineEastDrift =
    // 43. No Vossk town exists in the world yet (builds 2a/2b build
    // the copy) — the values exist now so the world layer, save
    // field and destination lists can be written against them.
    // 2026-12-08 (build #260): seven new home worlds
    // APPENDED (never insert - the int values are stored in
    // saves): Octopod 174-195, Grey 196-217, Bobolian
    // 218-239, Ceti 240-261, Leonid 262-283, Occular
    // 284-305, OldOnes 306-327 - 22 TownIds each, same
    // order as Terran (3 ground towns, OilRig, SkyStation,
    // 9 water/deep stations, 5 ground towns, 3 dormant mine
    // slots). Octopod's ground towns use "Octavia" (not
    // "Apocce") because "Apocce" is the Octopod sky station
    // display name. Total TownIds 328 (0-327).
    // 2026-12-08 (build #264): the Kaamo World APPENDED
    // (never insert - the int values are stored in saves):
    // Kaamo 328-349 - 22 TownIds, same order as Terran
    // (3 ground towns, OilRig, SkyStation, 9 water/deep
    // stations, 5 ground towns, 3 dormant mine slots).
    // Total TownIds 350 (0-349).
    // 2026-12-08 (build #266): the Water World APPENDED
    // (never insert - the int values are stored in saves):
    // Water 350-371 - 22 TownIds, all underwater stations
    // (19 stations 350-368 + 3 dormant mine slots 369-371;
    // NO ground towns, NO OilRig, NO SkyStation - the whole
    // planet is water). Total TownIds 372 (0-371).
    // 2026-12-09 (build #307): four duplicate home worlds
    // APPENDED (never insert - the int values are stored in
    // saves): Vossk2 438-465 (28), Nivelian2 466-493 (28),
    // Midorian2 494-521 (28), Pirate2 522-557 (36) - main
    // block in source order, then the 6 #253 ocean stations.
    // Total TownIds 558 (0-557).
    // 2026-12-09 (build #307, Jesse 01:11 EST - Water World
    // oil rigs across the ocean top): FIVE Water oil-rig
    // stations APPENDED (never insert - the int values are
    // stored in saves): WaterOilRig 558, WaterOilRigNorth
    // 559, WaterOilRigEast 560, WaterOilRigWest 561,
    // WaterOilRigFarNorth 562. Total TownIds 563 (0-562).
    // 2026-12-12 (build #377 — Sol planet worlds): seven Sol
    // planet worlds APPENDED (never insert - the int values
    // are stored in saves), 28 TownIds each in the Vossk2
    // block layout (slots 0-2 ground towns, 3 OilRig,
    // 4 SkyStation, 5-13 water/deep stations, 14-18 ground
    // towns, 19-21 mine slots, 22-27 the six #253 ocean
    // stations): Mercury 563-590, Venus 591-618, Jupiter
    // 619-646, Saturn 647-674, Uranus 675-702, Neptune
    // 703-730, Pluto 731-758. Total TownIds 759 (0-758).
    // 2026-12-13 (build #383 / v375 — Earth separate world):
    // Earth APPENDED (never insert), 28 TownIds 759-786 in the
    // same 28-slot Sol layout, Earth-prefixed enum names with
    // the Terran twins' names (EarthDusthaven .. EarthStonepeak
    // ground towns, then the station/mine/ocean slots in order).
    // Total TownIds 787 (0-786). Display names are the Terran
    // twins' (Dusthaven etc.) — see MissionData/GarageUI/
    // TargetLockSystem town-name tables.
    public enum TownId { Dusthaven, IronFlats, Rustport, OilRig, SkyStation, WaterStation, WaterStationNorth, WaterStationEast, WaterStationWest, DeepStationNorth, DeepStationEast, DeepStationWest, DeepStationSouth, DeepStationAbyss, Timberfall, Goldfield, Canopy, Frostholm, Stonepeak, MineCentral, MineWestDrift, MineEastDrift, VosskDusthaven, VosskIronFlats, VosskRustport, VosskOilRig, VosskSkyStation, VosskWaterStation, VosskWaterStationNorth, VosskWaterStationEast, VosskWaterStationWest, VosskDeepStationNorth, VosskDeepStationEast, VosskDeepStationWest, VosskDeepStationSouth, VosskDeepStationAbyss, VosskTimberfall, VosskGoldfield, VosskCanopy, VosskFrostholm, VosskStonepeak, VosskMineCentral, VosskMineWestDrift, VosskMineEastDrift, VoidDusthaven, VoidIronFlats, VoidRustport, VoidOilRig, VoidSkyStation, VoidWaterStation, VoidWaterStationNorth, VoidWaterStationEast, VoidWaterStationWest, VoidDeepStationNorth, VoidDeepStationEast, VoidDeepStationWest, VoidDeepStationSouth, VoidDeepStationAbyss, VoidTimberfall, VoidGoldfield, VoidCanopy, VoidFrostholm, VoidStonepeak, VoidMineCentral, VoidMineWestDrift, VoidMineEastDrift, MarsDusthaven, MarsIronFlats, MarsRustport, MarsOilRig, MarsSkyStation, MarsWaterStation, MarsWaterStationNorth, MarsWaterStationEast, MarsWaterStationWest, MarsDeepStationNorth, MarsDeepStationEast, MarsDeepStationWest, MarsDeepStationSouth, MarsDeepStationAbyss, MarsTimberfall, MarsGoldfield, MarsCanopy, MarsFrostholm, MarsStonepeak, MarsMineCentral, MarsMineWestDrift, MarsMineEastDrift, WaterStationFarNorth, DeepStationNorthEast, DeepStationNorthWest, DeepStationSouthEast, DeepStationSouthWest, DeepStationFarSouth, VosskWaterStationFarNorth, VosskDeepStationNorthEast, VosskDeepStationNorthWest, VosskDeepStationSouthEast, VosskDeepStationSouthWest, VosskDeepStationFarSouth, NivelianNehebru, NivelianKatashan, NivelianVelar, NivelianOilRig, NivelianSkyStation, NivelianWaterStation, NivelianWaterStationNorth, NivelianWaterStationEast, NivelianWaterStationWest, NivelianDeepStationNorth, NivelianDeepStationEast, NivelianDeepStationWest, NivelianDeepStationSouth, NivelianDeepStationAbyss, NivelianSylvara, NivelianAzzurra, NivelianCaelum, NivelianNivara, NivelianThalassa, NivelianMineCentral, NivelianMineWestDrift, NivelianMineEastDrift, MidorianVarHastra, MidorianSaoNoma, MidorianAurum, MidorianOilRig, MidorianSkyStation, MidorianWaterStation, MidorianWaterStationNorth, MidorianWaterStationEast, MidorianWaterStationWest, MidorianDeepStationNorth, MidorianDeepStationEast, MidorianDeepStationWest, MidorianDeepStationSouth, MidorianDeepStationAbyss, MidorianSolara, MidorianHelios, MidorianCitrine, MidorianTopaz, MidorianSaffron, MidorianMineCentral, MidorianMineWestDrift, MidorianMineEastDrift, PirateJackSparrow, PirateDaveyJones, PirateOneEyedWillie, PirateCaptainHook, PirateBlackbeard, PirateCaptainKidd, PirateAnneBonny, PirateHenryMorgan, PirateLongJohnSilver, PirateCaptainFlint, PirateHectorBarbossa, PirateDreadPirateRoberts, PirateCalicoJack, PirateBartholomewRoberts, PirateMaryRead, PirateEdwardLow, PirateOilRig, PirateSkyStation, PirateWaterStation, PirateWaterStationNorth, PirateWaterStationEast, PirateWaterStationWest, PirateDeepStationNorth, PirateDeepStationEast, PirateDeepStationWest, PirateDeepStationSouth, PirateDeepStationAbyss, PirateMineCentral, PirateMineWestDrift, PirateMineEastDrift, OctopodJinetali, OctopodOctavia, OctopodInkara, OctopodOilRig, OctopodSkyStation, OctopodWaterStation, OctopodWaterStationNorth, OctopodWaterStationEast, OctopodWaterStationWest, OctopodDeepStationNorth, OctopodDeepStationEast, OctopodDeepStationWest, OctopodDeepStationSouth, OctopodDeepStationAbyss, OctopodTentara, OctopodCephala, OctopodKrakara, OctopodNautila, OctopodAbyssa, OctopodMineCentral, OctopodMineWestDrift, OctopodMineEastDrift, GreyTorus, GreyKhador, GreyFeknor, GreyOilRig, GreySkyStation, GreyWaterStation, GreyWaterStationNorth, GreyWaterStationEast, GreyWaterStationWest, GreyDeepStationNorth, GreyDeepStationEast, GreyDeepStationWest, GreyDeepStationSouth, GreyDeepStationAbyss, GreyNetor, GreyZeta, GreyRoswell, GreyGreya, GreySaucer, GreyMineCentral, GreyMineWestDrift, GreyMineEastDrift, BobolianZoboon, BobolianJakk, BobolianUmnar, BobolianOilRig, BobolianSkyStation, BobolianWaterStation, BobolianWaterStationNorth, BobolianWaterStationEast, BobolianWaterStationWest, BobolianDeepStationNorth, BobolianDeepStationEast, BobolianDeepStationWest, BobolianDeepStationSouth, BobolianDeepStationAbyss, BobolianBobolia, BobolianTrada, BobolianBazaar, BobolianGrumpa, BobolianMercha, BobolianMineCentral, BobolianMineWestDrift, BobolianMineEastDrift, CetiKoiss, CetiHydra, CetiWhala, CetiOilRig, CetiSkyStation, CetiWaterStation, CetiWaterStationNorth, CetiWaterStationEast, CetiWaterStationWest, CetiDeepStationNorth, CetiDeepStationEast, CetiDeepStationWest, CetiDeepStationSouth, CetiDeepStationAbyss, CetiCetia, CetiCoral, CetiPearl, CetiTidea, CetiMarina, CetiMineCentral, CetiMineWestDrift, CetiMineEastDrift, LeonidLion, LeonidTiger, LeonidLeopard, LeonidOilRig, LeonidSkyStation, LeonidWaterStation, LeonidWaterStationNorth, LeonidWaterStationEast, LeonidWaterStationWest, LeonidDeepStationNorth, LeonidDeepStationEast, LeonidDeepStationWest, LeonidDeepStationSouth, LeonidDeepStationAbyss, LeonidJaguar, LeonidCheetah, LeonidPanther, LeonidLynx, LeonidPuma, LeonidMineCentral, LeonidMineWestDrift, LeonidMineEastDrift, OccularOcula, OccularIris, OccularPupil, OccularOilRig, OccularSkyStation, OccularWaterStation, OccularWaterStationNorth, OccularWaterStationEast, OccularWaterStationWest, OccularDeepStationNorth, OccularDeepStationEast, OccularDeepStationWest, OccularDeepStationSouth, OccularDeepStationAbyss, OccularRetina, OccularOptica, OccularLens, OccularVista, OccularGaze, OccularMineCentral, OccularMineWestDrift, OccularMineEastDrift, OldOnesCitadel, OldOnesRelic, OldOnesElder, OldOnesOilRig, OldOnesSkyStation, OldOnesWaterStation, OldOnesWaterStationNorth, OldOnesWaterStationEast, OldOnesWaterStationWest, OldOnesDeepStationNorth, OldOnesDeepStationEast, OldOnesDeepStationWest, OldOnesDeepStationSouth, OldOnesDeepStationAbyss, OldOnesMonolith, OldOnesCache, OldOnesPrecursor, OldOnesRuin, OldOnesAncient, OldOnesMineCentral, OldOnesMineWestDrift, OldOnesMineEastDrift, KaamoJackpot, KaamoRoulette, KaamoBlackjack, KaamoOilRig, KaamoSkyStation, KaamoWaterStation, KaamoWaterStationNorth, KaamoWaterStationEast, KaamoWaterStationWest, KaamoDeepStationNorth, KaamoDeepStationEast, KaamoDeepStationWest, KaamoDeepStationSouth, KaamoDeepStationAbyss, KaamoHighRoller, KaamoMonteCarlo, KaamoNeonRow, KaamoDoubleDown, KaamoSnakeEyes, KaamoMineCentral, KaamoMineWestDrift, KaamoMineEastDrift, WaterAbyss, WaterCoral, WaterReef, WaterKelp, WaterMarina, WaterLagoon, WaterAtoll, WaterNautilus, WaterBenthic, WaterShoal, WaterTrench, WaterMariana, WaterHydro, WaterPelagic, WaterHadal, WaterBrine, WaterVent, WaterChasm, WaterNadir, WaterMineCentral, WaterMineWestDrift, WaterMineEastDrift, NivelianWaterStationFarNorth, NivelianDeepStationNorthEast, NivelianDeepStationNorthWest, NivelianDeepStationSouthEast, NivelianDeepStationSouthWest, NivelianDeepStationFarSouth, MidorianWaterStationFarNorth, MidorianDeepStationNorthEast, MidorianDeepStationNorthWest, MidorianDeepStationSouthEast, MidorianDeepStationSouthWest, MidorianDeepStationFarSouth, PirateWaterStationFarNorth, PirateDeepStationNorthEast, PirateDeepStationNorthWest, PirateDeepStationSouthEast, PirateDeepStationSouthWest, PirateDeepStationFarSouth, OctopodWaterStationFarNorth, OctopodDeepStationNorthEast, OctopodDeepStationNorthWest, OctopodDeepStationSouthEast, OctopodDeepStationSouthWest, OctopodDeepStationFarSouth, GreyWaterStationFarNorth, GreyDeepStationNorthEast, GreyDeepStationNorthWest, GreyDeepStationSouthEast, GreyDeepStationSouthWest, GreyDeepStationFarSouth, BobolianWaterStationFarNorth, BobolianDeepStationNorthEast, BobolianDeepStationNorthWest, BobolianDeepStationSouthEast, BobolianDeepStationSouthWest, BobolianDeepStationFarSouth, CetiWaterStationFarNorth, CetiDeepStationNorthEast, CetiDeepStationNorthWest, CetiDeepStationSouthEast, CetiDeepStationSouthWest, CetiDeepStationFarSouth, LeonidWaterStationFarNorth, LeonidDeepStationNorthEast, LeonidDeepStationNorthWest, LeonidDeepStationSouthEast, LeonidDeepStationSouthWest, LeonidDeepStationFarSouth, OccularWaterStationFarNorth, OccularDeepStationNorthEast, OccularDeepStationNorthWest, OccularDeepStationSouthEast, OccularDeepStationSouthWest, OccularDeepStationFarSouth, OldOnesWaterStationFarNorth, OldOnesDeepStationNorthEast, OldOnesDeepStationNorthWest, OldOnesDeepStationSouthEast, OldOnesDeepStationSouthWest, OldOnesDeepStationFarSouth, KaamoWaterStationFarNorth, KaamoDeepStationNorthEast, KaamoDeepStationNorthWest, KaamoDeepStationSouthEast, KaamoDeepStationSouthWest, KaamoDeepStationFarSouth, Vossk2Dusthaven, Vossk2IronFlats, Vossk2Rustport, Vossk2OilRig, Vossk2SkyStation, Vossk2WaterStation, Vossk2WaterStationNorth, Vossk2WaterStationEast, Vossk2WaterStationWest, Vossk2DeepStationNorth, Vossk2DeepStationEast, Vossk2DeepStationWest, Vossk2DeepStationSouth, Vossk2DeepStationAbyss, Vossk2Timberfall, Vossk2Goldfield, Vossk2Canopy, Vossk2Frostholm, Vossk2Stonepeak, Vossk2MineCentral, Vossk2MineWestDrift, Vossk2MineEastDrift, Vossk2WaterStationFarNorth, Vossk2DeepStationNorthEast, Vossk2DeepStationNorthWest, Vossk2DeepStationSouthEast, Vossk2DeepStationSouthWest, Vossk2DeepStationFarSouth, Nivelian2Nehebru, Nivelian2Katashan, Nivelian2Velar, Nivelian2OilRig, Nivelian2SkyStation, Nivelian2WaterStation, Nivelian2WaterStationNorth, Nivelian2WaterStationEast, Nivelian2WaterStationWest, Nivelian2DeepStationNorth, Nivelian2DeepStationEast, Nivelian2DeepStationWest, Nivelian2DeepStationSouth, Nivelian2DeepStationAbyss, Nivelian2Sylvara, Nivelian2Azzurra, Nivelian2Caelum, Nivelian2Nivara, Nivelian2Thalassa, Nivelian2MineCentral, Nivelian2MineWestDrift, Nivelian2MineEastDrift, Nivelian2WaterStationFarNorth, Nivelian2DeepStationNorthEast, Nivelian2DeepStationNorthWest, Nivelian2DeepStationSouthEast, Nivelian2DeepStationSouthWest, Nivelian2DeepStationFarSouth, Midorian2VarHastra, Midorian2SaoNoma, Midorian2Aurum, Midorian2OilRig, Midorian2SkyStation, Midorian2WaterStation, Midorian2WaterStationNorth, Midorian2WaterStationEast, Midorian2WaterStationWest, Midorian2DeepStationNorth, Midorian2DeepStationEast, Midorian2DeepStationWest, Midorian2DeepStationSouth, Midorian2DeepStationAbyss, Midorian2Solara, Midorian2Helios, Midorian2Citrine, Midorian2Topaz, Midorian2Saffron, Midorian2MineCentral, Midorian2MineWestDrift, Midorian2MineEastDrift, Midorian2WaterStationFarNorth, Midorian2DeepStationNorthEast, Midorian2DeepStationNorthWest, Midorian2DeepStationSouthEast, Midorian2DeepStationSouthWest, Midorian2DeepStationFarSouth, Pirate2JackSparrow, Pirate2DaveyJones, Pirate2OneEyedWillie, Pirate2CaptainHook, Pirate2Blackbeard, Pirate2CaptainKidd, Pirate2AnneBonny, Pirate2HenryMorgan, Pirate2LongJohnSilver, Pirate2CaptainFlint, Pirate2HectorBarbossa, Pirate2DreadPirateRoberts, Pirate2CalicoJack, Pirate2BartholomewRoberts, Pirate2MaryRead, Pirate2EdwardLow, Pirate2OilRig, Pirate2SkyStation, Pirate2WaterStation, Pirate2WaterStationNorth, Pirate2WaterStationEast, Pirate2WaterStationWest, Pirate2DeepStationNorth, Pirate2DeepStationEast, Pirate2DeepStationWest, Pirate2DeepStationSouth, Pirate2DeepStationAbyss, Pirate2MineCentral, Pirate2MineWestDrift, Pirate2MineEastDrift, Pirate2WaterStationFarNorth, Pirate2DeepStationNorthEast, Pirate2DeepStationNorthWest, Pirate2DeepStationSouthEast, Pirate2DeepStationSouthWest, Pirate2DeepStationFarSouth, WaterOilRig, WaterOilRigNorth, WaterOilRigEast, WaterOilRigWest, WaterOilRigFarNorth, MercuryCaloris, MercuryHermes, MercuryCinder, MercuryOilRig, MercurySkyStation, MercuryWaterStation, MercuryWaterStationNorth, MercuryWaterStationEast, MercuryWaterStationWest, MercuryDeepStationNorth, MercuryDeepStationEast, MercuryDeepStationWest, MercuryDeepStationSouth, MercuryDeepStationAbyss, MercuryScorch, MercuryTwilight, MercuryUmbra, MercuryPerihelion, MercurySwift, MercuryMineCentral, MercuryMineWestDrift, MercuryMineEastDrift, MercuryWaterStationFarNorth, MercuryDeepStationNorthEast, MercuryDeepStationNorthWest, MercuryDeepStationSouthEast, MercuryDeepStationSouthWest, MercuryDeepStationFarSouth, VenusAphrodite, VenusIshtar, VenusVeil, VenusOilRig, VenusSkyStation, VenusWaterStation, VenusWaterStationNorth, VenusWaterStationEast, VenusWaterStationWest, VenusDeepStationNorth, VenusDeepStationEast, VenusDeepStationWest, VenusDeepStationSouth, VenusDeepStationAbyss, VenusAcidia, VenusHesperus, VenusPhosphor, VenusSulphur, VenusCythera, VenusMineCentral, VenusMineWestDrift, VenusMineEastDrift, VenusWaterStationFarNorth, VenusDeepStationNorthEast, VenusDeepStationNorthWest, VenusDeepStationSouthEast, VenusDeepStationSouthWest, VenusDeepStationFarSouth, JupiterIo, JupiterEuropa, JupiterGanymede, JupiterOilRig, JupiterSkyStation, JupiterWaterStation, JupiterWaterStationNorth, JupiterWaterStationEast, JupiterWaterStationWest, JupiterDeepStationNorth, JupiterDeepStationEast, JupiterDeepStationWest, JupiterDeepStationSouth, JupiterDeepStationAbyss, JupiterCallisto, JupiterAmalthea, JupiterHimalia, JupiterElara, JupiterPasiphae, JupiterMineCentral, JupiterMineWestDrift, JupiterMineEastDrift, JupiterWaterStationFarNorth, JupiterDeepStationNorthEast, JupiterDeepStationNorthWest, JupiterDeepStationSouthEast, JupiterDeepStationSouthWest, JupiterDeepStationFarSouth, SaturnTitan, SaturnEnceladus, SaturnRhea, SaturnOilRig, SaturnSkyStation, SaturnWaterStation, SaturnWaterStationNorth, SaturnWaterStationEast, SaturnWaterStationWest, SaturnDeepStationNorth, SaturnDeepStationEast, SaturnDeepStationWest, SaturnDeepStationSouth, SaturnDeepStationAbyss, SaturnIapetus, SaturnDione, SaturnTethys, SaturnMimas, SaturnPhoebe, SaturnMineCentral, SaturnMineWestDrift, SaturnMineEastDrift, SaturnWaterStationFarNorth, SaturnDeepStationNorthEast, SaturnDeepStationNorthWest, SaturnDeepStationSouthEast, SaturnDeepStationSouthWest, SaturnDeepStationFarSouth, UranusTitania, UranusOberon, UranusUmbriel, UranusOilRig, UranusSkyStation, UranusWaterStation, UranusWaterStationNorth, UranusWaterStationEast, UranusWaterStationWest, UranusDeepStationNorth, UranusDeepStationEast, UranusDeepStationWest, UranusDeepStationSouth, UranusDeepStationAbyss, UranusAriel, UranusMiranda, UranusPuck, UranusPortia, UranusRosalind, UranusMineCentral, UranusMineWestDrift, UranusMineEastDrift, UranusWaterStationFarNorth, UranusDeepStationNorthEast, UranusDeepStationNorthWest, UranusDeepStationSouthEast, UranusDeepStationSouthWest, UranusDeepStationFarSouth, NeptuneTriton, NeptuneProteus, NeptuneNereid, NeptuneOilRig, NeptuneSkyStation, NeptuneWaterStation, NeptuneWaterStationNorth, NeptuneWaterStationEast, NeptuneWaterStationWest, NeptuneDeepStationNorth, NeptuneDeepStationEast, NeptuneDeepStationWest, NeptuneDeepStationSouth, NeptuneDeepStationAbyss, NeptuneLarissa, NeptuneDespina, NeptuneGalatea, NeptuneNaiad, NeptuneSao, NeptuneMineCentral, NeptuneMineWestDrift, NeptuneMineEastDrift, NeptuneWaterStationFarNorth, NeptuneDeepStationNorthEast, NeptuneDeepStationNorthWest, NeptuneDeepStationSouthEast, NeptuneDeepStationSouthWest, NeptuneDeepStationFarSouth, PlutoCharon, PlutoStyx, PlutoNix, PlutoOilRig, PlutoSkyStation, PlutoWaterStation, PlutoWaterStationNorth, PlutoWaterStationEast, PlutoWaterStationWest, PlutoDeepStationNorth, PlutoDeepStationEast, PlutoDeepStationWest, PlutoDeepStationSouth, PlutoDeepStationAbyss, PlutoKerberos, PlutoHydra, PlutoTombaugh, PlutoHeart, PlutoKuiper, PlutoMineCentral, PlutoMineWestDrift, PlutoMineEastDrift, PlutoWaterStationFarNorth, PlutoDeepStationNorthEast, PlutoDeepStationNorthWest, PlutoDeepStationSouthEast, PlutoDeepStationSouthWest, PlutoDeepStationFarSouth, EarthDusthaven, EarthIronFlats, EarthRustport, EarthOilRig, EarthSkyStation, EarthWaterStation, EarthWaterStationNorth, EarthWaterStationEast, EarthWaterStationWest, EarthDeepStationNorth, EarthDeepStationEast, EarthDeepStationWest, EarthDeepStationSouth, EarthDeepStationAbyss, EarthTimberfall, EarthGoldfield, EarthCanopy, EarthFrostholm, EarthStonepeak, EarthMineCentral, EarthMineWestDrift, EarthMineEastDrift, EarthWaterStationFarNorth, EarthDeepStationNorthEast, EarthDeepStationNorthWest, EarthDeepStationSouthEast, EarthDeepStationSouthWest, EarthDeepStationFarSouth, ArrakisArrakeen, ArrakisCarthag, ArrakisSietchTabr, ArrakisOilRig, ArrakisSkyStation, ArrakisWaterStation, ArrakisWaterStationNorth, ArrakisWaterStationEast, ArrakisWaterStationWest, ArrakisDeepStationNorth, ArrakisDeepStationEast, ArrakisDeepStationWest, ArrakisDeepStationSouth, ArrakisDeepStationAbyss, ArrakisTsimpo, ArrakisAtsum, ArrakisHoleintheRock, ArrakisGaraKulon, ArrakisTucksSietch, ArrakisMineCentral, ArrakisMineWestDrift, ArrakisMineEastDrift, ArrakisWaterStationFarNorth, ArrakisDeepStationNorthEast, ArrakisDeepStationNorthWest, ArrakisDeepStationSouthEast, ArrakisDeepStationSouthWest, ArrakisDeepStationFarSouth, CaladanCastleCaladan, CaladanCalaCity, CaladanDan, CaladanOilRig, CaladanSkyStation, CaladanWaterStation, CaladanWaterStationNorth, CaladanWaterStationEast, CaladanWaterStationWest, CaladanDeepStationNorth, CaladanDeepStationEast, CaladanDeepStationWest, CaladanDeepStationSouth, CaladanDeepStationAbyss, CaladanCaladanPort, CaladanAtreidesLanding, CaladanSeacliff, CaladanRainharbor, CaladanVerdantReach, CaladanMineCentral, CaladanMineWestDrift, CaladanMineEastDrift, CaladanWaterStationFarNorth, CaladanDeepStationNorthEast, CaladanDeepStationNorthWest, CaladanDeepStationSouthEast, CaladanDeepStationSouthWest, CaladanDeepStationFarSouth, GiediPrimeHarkoVillage, GiediPrimeBarony, GiediPrimeGiediWorks, GiediPrimeOilRig, GiediPrimeSkyStation, GiediPrimeWaterStation, GiediPrimeWaterStationNorth, GiediPrimeWaterStationEast, GiediPrimeWaterStationWest, GiediPrimeDeepStationNorth, GiediPrimeDeepStationEast, GiediPrimeDeepStationWest, GiediPrimeDeepStationSouth, GiediPrimeDeepStationAbyss, GiediPrimeBlackSunPort, GiediPrimeFoundryRow, GiediPrimeSmogHarbor, GiediPrimeHarkonnenLanding, GiediPrimeIronDistrict, GiediPrimeMineCentral, GiediPrimeMineWestDrift, GiediPrimeMineEastDrift, GiediPrimeWaterStationFarNorth, GiediPrimeDeepStationNorthEast, GiediPrimeDeepStationNorthWest, GiediPrimeDeepStationSouthEast, GiediPrimeDeepStationSouthWest, GiediPrimeDeepStationFarSouth, IxIxianWorks, IxVerniusLanding, IxMachinePort, IxOilRig, IxSkyStation, IxWaterStation, IxWaterStationNorth, IxWaterStationEast, IxWaterStationWest, IxDeepStationNorth, IxDeepStationEast, IxDeepStationWest, IxDeepStationSouth, IxDeepStationAbyss, IxSuboidDistrict, IxGearhaven, IxCircuitRow, IxIxPrime, IxForgeDeep, IxMineCentral, IxMineWestDrift, IxMineEastDrift, IxWaterStationFarNorth, IxDeepStationNorthEast, IxDeepStationNorthWest, IxDeepStationSouthEast, IxDeepStationSouthWest, IxDeepStationFarSouth, KaitainCorrinthCity, KaitainImperialPalace, KaitainKaitainPort, KaitainOilRig, KaitainSkyStation, KaitainWaterStation, KaitainWaterStationNorth, KaitainWaterStationEast, KaitainWaterStationWest, KaitainDeepStationNorth, KaitainDeepStationEast, KaitainDeepStationWest, KaitainDeepStationSouth, KaitainDeepStationAbyss, KaitainGoldenLionCourt, KaitainSardaukarLanding, KaitainCrownDistrict, KaitainThroneReach, KaitainImperialGardens, KaitainMineCentral, KaitainMineWestDrift, KaitainMineEastDrift, KaitainWaterStationFarNorth, KaitainDeepStationNorthEast, KaitainDeepStationNorthWest, KaitainDeepStationSouthEast, KaitainDeepStationSouthWest, KaitainDeepStationFarSouth, PoritrinPoritrinPort, PoritrinZensunniLanding, PoritrinDustmarket, PoritrinOilRig, PoritrinSkyStation, PoritrinWaterStation, PoritrinWaterStationNorth, PoritrinWaterStationEast, PoritrinWaterStationWest, PoritrinDeepStationNorth, PoritrinDeepStationEast, PoritrinDeepStationWest, PoritrinDeepStationSouth, PoritrinDeepStationAbyss, PoritrinChainbreak, PoritrinFreehold, PoritrinSlaveCoast, PoritrinNewDawn, PoritrinPoritrinPrime, PoritrinMineCentral, PoritrinMineWestDrift, PoritrinMineEastDrift, PoritrinWaterStationFarNorth, PoritrinDeepStationNorthEast, PoritrinDeepStationNorthWest, PoritrinDeepStationSouthEast, PoritrinDeepStationSouthWest, PoritrinDeepStationFarSouth, SalusaSecundusSalusaPort, SalusaSecundusImperialPrison, SalusaSecundusSardaukarBarracks, SalusaSecundusOilRig, SalusaSecundusSkyStation, SalusaSecundusWaterStation, SalusaSecundusWaterStationNorth, SalusaSecundusWaterStationEast, SalusaSecundusWaterStationWest, SalusaSecundusDeepStationNorth, SalusaSecundusDeepStationEast, SalusaSecundusDeepStationWest, SalusaSecundusDeepStationSouth, SalusaSecundusDeepStationAbyss, SalusaSecundusAshfall, SalusaSecundusExileLanding, SalusaSecundusHardGround, SalusaSecundusCellBlockPrime, SalusaSecundusWardensReach, SalusaSecundusMineCentral, SalusaSecundusMineWestDrift, SalusaSecundusMineEastDrift, SalusaSecundusWaterStationFarNorth, SalusaSecundusDeepStationNorthEast, SalusaSecundusDeepStationNorthWest, SalusaSecundusDeepStationSouthEast, SalusaSecundusDeepStationSouthWest, SalusaSecundusDeepStationFarSouth, TleilaxBandar, TleilaxTleilaxuPort, TleilaxAxolotlDistrict, TleilaxOilRig, TleilaxSkyStation, TleilaxWaterStation, TleilaxWaterStationNorth, TleilaxWaterStationEast, TleilaxWaterStationWest, TleilaxDeepStationNorth, TleilaxDeepStationEast, TleilaxDeepStationWest, TleilaxDeepStationSouth, TleilaxDeepStationAbyss, TleilaxFaceDancerRow, TleilaxMastersLanding, TleilaxVatGardens, TleilaxThalideiReach, TleilaxTleilaxPrime, TleilaxMineCentral, TleilaxMineWestDrift, TleilaxMineEastDrift, TleilaxWaterStationFarNorth, TleilaxDeepStationNorthEast, TleilaxDeepStationNorthWest, TleilaxDeepStationSouthEast, TleilaxDeepStationSouthWest, TleilaxDeepStationFarSouth, RicheseRicheseWorks, RicheseCountsLanding, RicheseGearPort, RicheseOilRig, RicheseSkyStation, RicheseWaterStation, RicheseWaterStationNorth, RicheseWaterStationEast, RicheseWaterStationWest, RicheseDeepStationNorth, RicheseDeepStationEast, RicheseDeepStationWest, RicheseDeepStationSouth, RicheseDeepStationAbyss, RicheseMiniatureDistrict, RicheseVioletForge, RicheseRichesePrime, RicheseAutomatonRow, RicheseClockworkHarbor, RicheseMineCentral, RicheseMineWestDrift, RicheseMineEastDrift, RicheseWaterStationFarNorth, RicheseDeepStationNorthEast, RicheseDeepStationNorthWest, RicheseDeepStationSouthEast, RicheseDeepStationSouthWest, RicheseDeepStationFarSouth, ChusukChusukPort, ChusukBalisetDistrict, ChusukSonghaven, ChusukOilRig, ChusukSkyStation, ChusukWaterStation, ChusukWaterStationNorth, ChusukWaterStationEast, ChusukWaterStationWest, ChusukDeepStationNorth, ChusukDeepStationEast, ChusukDeepStationWest, ChusukDeepStationSouth, ChusukDeepStationAbyss, ChusukStringMarket, ChusukMelodyLanding, ChusukChusukPrime, ChusukHarmonyReach, ChusukLuteHarbor, ChusukMineCentral, ChusukMineWestDrift, ChusukMineEastDrift, ChusukWaterStationFarNorth, ChusukDeepStationNorthEast, ChusukDeepStationNorthWest, ChusukDeepStationSouthEast, ChusukDeepStationSouthWest, ChusukDeepStationFarSouth, HagalHagalPort, HagalGemMarket, HagalCrystalLanding, HagalOilRig, HagalSkyStation, HagalWaterStation, HagalWaterStationNorth, HagalWaterStationEast, HagalWaterStationWest, HagalDeepStationNorth, HagalDeepStationEast, HagalDeepStationWest, HagalDeepStationSouth, HagalDeepStationAbyss, HagalJewelDistrict, HagalFacetReach, HagalHagalPrime, HagalOpalHarbor, HagalDiamondRow, HagalMineCentral, HagalMineWestDrift, HagalMineEastDrift, HagalWaterStationFarNorth, HagalDeepStationNorthEast, HagalDeepStationNorthWest, HagalDeepStationSouthEast, HagalDeepStationSouthWest, HagalDeepStationFarSouth, OldEarthOldEarthPort, OldEarthTerraLanding, OldEarthAncientCapital, OldEarthOilRig, OldEarthSkyStation, OldEarthWaterStation, OldEarthWaterStationNorth, OldEarthWaterStationEast, OldEarthWaterStationWest, OldEarthDeepStationNorth, OldEarthDeepStationEast, OldEarthDeepStationWest, OldEarthDeepStationSouth, OldEarthDeepStationAbyss, OldEarthBlueMarble, OldEarthFirstShore, OldEarthOldWorldDistrict, OldEarthHeritageReach, OldEarthEarthPrime, OldEarthMineCentral, OldEarthMineWestDrift, OldEarthMineEastDrift, OldEarthWaterStationFarNorth, OldEarthDeepStationNorthEast, OldEarthDeepStationNorthWest, OldEarthDeepStationSouthEast, OldEarthDeepStationSouthWest, OldEarthDeepStationFarSouth, GrummanGrummanPort, GrummanMoritaniLanding, GrummanFrontierMarket, GrummanOilRig, GrummanSkyStation, GrummanWaterStation, GrummanWaterStationNorth, GrummanWaterStationEast, GrummanWaterStationWest, GrummanDeepStationNorth, GrummanDeepStationEast, GrummanDeepStationWest, GrummanDeepStationSouth, GrummanDeepStationAbyss, GrummanSageReach, GrummanGrummanPrime, GrummanBorderDistrict, GrummanGreenHarbor, GrummanOutpostRow, GrummanMineCentral, GrummanMineWestDrift, GrummanMineEastDrift, GrummanWaterStationFarNorth, GrummanDeepStationNorthEast, GrummanDeepStationNorthWest, GrummanDeepStationSouthEast, GrummanDeepStationSouthWest, GrummanDeepStationFarSouth, GamontGamontPort, GamontPleasureDistrict, GamontRoseHarbor, GamontOilRig, GamontSkyStation, GamontWaterStation, GamontWaterStationNorth, GamontWaterStationEast, GamontWaterStationWest, GamontDeepStationNorth, GamontDeepStationEast, GamontDeepStationWest, GamontDeepStationSouth, GamontDeepStationAbyss, GamontGamontPrime, GamontDelightLanding, GamontVelvetRow, GamontGardenReach, GamontFestivalCoast, GamontMineCentral, GamontMineWestDrift, GamontMineEastDrift, GamontWaterStationFarNorth, GamontDeepStationNorthEast, GamontDeepStationNorthWest, GamontDeepStationSouthEast, GamontDeepStationSouthWest, GamontDeepStationFarSouth, BelaTegeuseBelaTegeusePort, BelaTegeuseQuietLanding, BelaTegeuseSoftGreenReach, BelaTegeuseOilRig, BelaTegeuseSkyStation, BelaTegeuseWaterStation, BelaTegeuseWaterStationNorth, BelaTegeuseWaterStationEast, BelaTegeuseWaterStationWest, BelaTegeuseDeepStationNorth, BelaTegeuseDeepStationEast, BelaTegeuseDeepStationWest, BelaTegeuseDeepStationSouth, BelaTegeuseDeepStationAbyss, BelaTegeuseBelaPrime, BelaTegeuseMeadowDistrict, BelaTegeuseStillHarbor, BelaTegeuseGentleCoast, BelaTegeuseTegeuseMarket, BelaTegeuseMineCentral, BelaTegeuseMineWestDrift, BelaTegeuseMineEastDrift, BelaTegeuseWaterStationFarNorth, BelaTegeuseDeepStationNorthEast, BelaTegeuseDeepStationNorthWest, BelaTegeuseDeepStationSouthEast, BelaTegeuseDeepStationSouthWest, BelaTegeuseDeepStationFarSouth, IshiaIshiaPort, IshiaTealHarbor, IshiaIshiaPrime, IshiaOilRig, IshiaSkyStation, IshiaWaterStation, IshiaWaterStationNorth, IshiaWaterStationEast, IshiaWaterStationWest, IshiaDeepStationNorth, IshiaDeepStationEast, IshiaDeepStationWest, IshiaDeepStationSouth, IshiaDeepStationAbyss, IshiaCoastalDistrict, IshiaLagoonLanding, IshiaPearlReach, IshiaTideMarket, IshiaIshiaLanding, IshiaMineCentral, IshiaMineWestDrift, IshiaMineEastDrift, IshiaWaterStationFarNorth, IshiaDeepStationNorthEast, IshiaDeepStationNorthWest, IshiaDeepStationSouthEast, IshiaDeepStationSouthWest, IshiaDeepStationFarSouth, RossakRossakPort, RossakJungleLanding, RossakSorceressDistrict, RossakOilRig, RossakSkyStation, RossakWaterStation, RossakWaterStationNorth, RossakWaterStationEast, RossakWaterStationWest, RossakDeepStationNorth, RossakDeepStationEast, RossakDeepStationWest, RossakDeepStationSouth, RossakDeepStationAbyss, RossakEmeraldReach, RossakRossakPrime, RossakCanopyMarket, RossakVineHarbor, RossakDeepGreen, RossakMineCentral, RossakMineWestDrift, RossakMineEastDrift, RossakWaterStationFarNorth, RossakDeepStationNorthEast, RossakDeepStationNorthWest, RossakDeepStationSouthEast, RossakDeepStationSouthWest, RossakDeepStationFarSouth, AlDhanabAlDhanabPort, AlDhanabSandMarket, AlDhanabDuneLanding, AlDhanabOilRig, AlDhanabSkyStation, AlDhanabWaterStation, AlDhanabWaterStationNorth, AlDhanabWaterStationEast, AlDhanabWaterStationWest, AlDhanabDeepStationNorth, AlDhanabDeepStationEast, AlDhanabDeepStationWest, AlDhanabDeepStationSouth, AlDhanabDeepStationAbyss, AlDhanabAlDhanabPrime, AlDhanabOasisDistrict, AlDhanabCaravanReach, AlDhanabAmberHarbor, AlDhanabDesertGate, AlDhanabMineCentral, AlDhanabMineWestDrift, AlDhanabMineEastDrift, AlDhanabWaterStationFarNorth, AlDhanabDeepStationNorthEast, AlDhanabDeepStationNorthWest, AlDhanabDeepStationSouthEast, AlDhanabDeepStationSouthWest, AlDhanabDeepStationFarSouth, LogiLogiPort, LogiLavenderReach, LogiLogiPrime, LogiOilRig, LogiSkyStation, LogiWaterStation, LogiWaterStationNorth, LogiWaterStationEast, LogiWaterStationWest, LogiDeepStationNorth, LogiDeepStationEast, LogiDeepStationWest, LogiDeepStationSouth, LogiDeepStationAbyss, LogiFrontierDistrict, LogiStarMarket, LogiLogiLanding, LogiVioletHarbor, LogiOutpostPrime, LogiMineCentral, LogiMineWestDrift, LogiMineEastDrift, LogiWaterStationFarNorth, LogiDeepStationNorthEast, LogiDeepStationNorthWest, LogiDeepStationSouthEast, LogiDeepStationSouthWest, LogiDeepStationFarSouth, EcazEcazPort, EcazFogwoodLanding, EcazMistDistrict, EcazOilRig, EcazSkyStation, EcazWaterStation, EcazWaterStationNorth, EcazWaterStationEast, EcazWaterStationWest, EcazDeepStationNorth, EcazDeepStationEast, EcazDeepStationWest, EcazDeepStationSouth, EcazDeepStationAbyss, EcazEcazPrime, EcazSemutaMarket, EcazGreenHarbor, EcazFogReach, EcazWoodlandCoast, EcazMineCentral, EcazMineWestDrift, EcazMineEastDrift, EcazWaterStationFarNorth, EcazDeepStationNorthEast, EcazDeepStationNorthWest, EcazDeepStationSouthEast, EcazDeepStationSouthWest, EcazDeepStationFarSouth, IshkalIshkalPort, IshkalCopperLanding, IshkalRockDistrict, IshkalOilRig, IshkalSkyStation, IshkalWaterStation, IshkalWaterStationNorth, IshkalWaterStationEast, IshkalWaterStationWest, IshkalDeepStationNorth, IshkalDeepStationEast, IshkalDeepStationWest, IshkalDeepStationSouth, IshkalDeepStationAbyss, IshkalIshkalPrime, IshkalCanyonMarket, IshkalStoneReach, IshkalCliffHarbor, IshkalOreRow, IshkalMineCentral, IshkalMineWestDrift, IshkalMineEastDrift, IshkalWaterStationFarNorth, IshkalDeepStationNorthEast, IshkalDeepStationNorthWest, IshkalDeepStationSouthEast, IshkalDeepStationSouthWest, IshkalDeepStationFarSouth, CorrinCorrinPort, CorrinBattleLanding, CorrinEmberDistrict, CorrinOilRig, CorrinSkyStation, CorrinWaterStation, CorrinWaterStationNorth, CorrinWaterStationEast, CorrinWaterStationWest, CorrinDeepStationNorth, CorrinDeepStationEast, CorrinDeepStationWest, CorrinDeepStationSouth, CorrinDeepStationAbyss, CorrinCorrinPrime, CorrinButlerianMemorial, CorrinWarMarket, CorrinAshReach, CorrinVictoryHarbor, CorrinMineCentral, CorrinMineWestDrift, CorrinMineEastDrift, CorrinWaterStationFarNorth, CorrinDeepStationNorthEast, CorrinDeepStationNorthWest, CorrinDeepStationSouthEast, CorrinDeepStationSouthWest, CorrinDeepStationFarSouth, HarmonthepHarmonthepPort, HarmonthepSlateLanding, HarmonthepFrontierDistrict, HarmonthepOilRig, HarmonthepSkyStation, HarmonthepWaterStation, HarmonthepWaterStationNorth, HarmonthepWaterStationEast, HarmonthepWaterStationWest, HarmonthepDeepStationNorth, HarmonthepDeepStationEast, HarmonthepDeepStationWest, HarmonthepDeepStationSouth, HarmonthepDeepStationAbyss, HarmonthepHarmonthepPrime, HarmonthepGreyHarbor, HarmonthepBorderMarket, HarmonthepStoneReach, HarmonthepOutpostRow, HarmonthepMineCentral, HarmonthepMineWestDrift, HarmonthepMineEastDrift, HarmonthepWaterStationFarNorth, HarmonthepDeepStationNorthEast, HarmonthepDeepStationNorthWest, HarmonthepDeepStationSouthEast, HarmonthepDeepStationSouthWest, HarmonthepDeepStationFarSouth, SikunSikunPort, SikunIndigoLanding, SikunSikunPrime, SikunOilRig, SikunSkyStation, SikunWaterStation, SikunWaterStationNorth, SikunWaterStationEast, SikunWaterStationWest, SikunDeepStationNorth, SikunDeepStationEast, SikunDeepStationWest, SikunDeepStationSouth, SikunDeepStationAbyss, SikunFrontierDistrict, SikunStarHarbor, SikunSikunMarket, SikunDeepBlueReach, SikunOutpostPrime, SikunMineCentral, SikunMineWestDrift, SikunMineEastDrift, SikunWaterStationFarNorth, SikunDeepStationNorthEast, SikunDeepStationNorthWest, SikunDeepStationSouthEast, SikunDeepStationSouthWest, SikunDeepStationFarSouth,
        // Build #402: GoF2 towns 1459-5210 (134 worlds x
        // 28-slot layout). Never insert.
        IoOmbakPort, IoOmbakLanding, IoOmbakDistrict, IoOmbakReach, IoOmbakHarbor, IoOmbakPrime, IoOmbakMarket, IoOmbakHeights, IoOmbakStation01, IoOmbakStation02, IoOmbakStation03, IoOmbakStation04, IoOmbakStation05, IoOmbakStation06, IoOmbakStation07, IoOmbakStation08, IoOmbakStation09, IoOmbakStation10, IoOmbakStation11, IoOmbakStation12, IoOmbakStation13, IoOmbakStation14, IoOmbakStation15, IoOmbakStation16, IoOmbakStation17, IoOmbakStation18, IoOmbakStation19, IoOmbakStation20, DendraEktaPort, DendraEktaLanding, DendraEktaDistrict, DendraEktaReach, DendraEktaHarbor, DendraEktaPrime, DendraEktaMarket, DendraEktaHeights, DendraEktaStation01, DendraEktaStation02, DendraEktaStation03, DendraEktaStation04, DendraEktaStation05, DendraEktaStation06, DendraEktaStation07, DendraEktaStation08, DendraEktaStation09, DendraEktaStation10, DendraEktaStation11, DendraEktaStation12, DendraEktaStation13, DendraEktaStation14, DendraEktaStation15, DendraEktaStation16, DendraEktaStation17, DendraEktaStation18, DendraEktaStation19, DendraEktaStation20, CarmePort, CarmeLanding, CarmeDistrict, CarmeReach, CarmeHarbor, CarmePrime, CarmeMarket, CarmeHeights, CarmeStation01, CarmeStation02, CarmeStation03, CarmeStation04, CarmeStation05, CarmeStation06, CarmeStation07, CarmeStation08, CarmeStation09, CarmeStation10, CarmeStation11, CarmeStation12, CarmeStation13, CarmeStation14, CarmeStation15, CarmeStation16, CarmeStation17, CarmeStation18, CarmeStation19, CarmeStation20, NepisPort, NepisLanding, NepisDistrict, NepisReach, NepisHarbor, NepisPrime, NepisMarket, NepisHeights, NepisStation01, NepisStation02, NepisStation03, NepisStation04, NepisStation05, NepisStation06, NepisStation07, NepisStation08, NepisStation09, NepisStation10, NepisStation11, NepisStation12, NepisStation13, NepisStation14, NepisStation15, NepisStation16, NepisStation17, NepisStation18, NepisStation19, NepisStation20, TsojDelevPort, TsojDelevLanding, TsojDelevDistrict, TsojDelevReach, TsojDelevHarbor, TsojDelevPrime, TsojDelevMarket, TsojDelevHeights, TsojDelevStation01, TsojDelevStation02, TsojDelevStation03, TsojDelevStation04, TsojDelevStation05, TsojDelevStation06, TsojDelevStation07, TsojDelevStation08, TsojDelevStation09, TsojDelevStation10, TsojDelevStation11, TsojDelevStation12, TsojDelevStation13, TsojDelevStation14, TsojDelevStation15, TsojDelevStation16, TsojDelevStation17, TsojDelevStation18, TsojDelevStation19, TsojDelevStation20, KalunAmirPort, KalunAmirLanding, KalunAmirDistrict, KalunAmirReach, KalunAmirHarbor, KalunAmirPrime, KalunAmirMarket, KalunAmirHeights, KalunAmirStation01, KalunAmirStation02, KalunAmirStation03, KalunAmirStation04, KalunAmirStation05, KalunAmirStation06, KalunAmirStation07, KalunAmirStation08, KalunAmirStation09, KalunAmirStation10, KalunAmirStation11, KalunAmirStation12, KalunAmirStation13, KalunAmirStation14, KalunAmirStation15, KalunAmirStation16, KalunAmirStation17, KalunAmirStation18, KalunAmirStation19, KalunAmirStation20, GomeCPort, GomeCLanding, GomeCDistrict, GomeCReach, GomeCHarbor, GomeCPrime, GomeCMarket, GomeCHeights, GomeCStation01, GomeCStation02, GomeCStation03, GomeCStation04, GomeCStation05, GomeCStation06, GomeCStation07, GomeCStation08, GomeCStation09, GomeCStation10, GomeCStation11, GomeCStation12, GomeCStation13, GomeCStation14, GomeCStation15, GomeCStation16, GomeCStation17, GomeCStation18, GomeCStation19, GomeCStation20, NyrandPort, NyrandLanding, NyrandDistrict, NyrandReach, NyrandHarbor, NyrandPrime, NyrandMarket, NyrandHeights, NyrandStation01, NyrandStation02, NyrandStation03, NyrandStation04, NyrandStation05, NyrandStation06, NyrandStation07, NyrandStation08, NyrandStation09, NyrandStation10, NyrandStation11, NyrandStation12, NyrandStation13, NyrandStation14, NyrandStation15, NyrandStation16, NyrandStation17, NyrandStation18, NyrandStation19, NyrandStation20, AliothPort, AliothLanding, AliothDistrict, AliothReach, AliothHarbor, AliothPrime, AliothMarket, AliothHeights, AliothStation01, AliothStation02, AliothStation03, AliothStation04, AliothStation05, AliothStation06, AliothStation07, AliothStation08, AliothStation09, AliothStation10, AliothStation11, AliothStation12, AliothStation13, AliothStation14, AliothStation15, AliothStation16, AliothStation17, AliothStation18, AliothStation19, AliothStation20, DamarqueIPort, DamarqueILanding, DamarqueIDistrict, DamarqueIReach, DamarqueIHarbor, DamarqueIPrime, DamarqueIMarket, DamarqueIHeights, DamarqueIStation01, DamarqueIStation02, DamarqueIStation03, DamarqueIStation04, DamarqueIStation05, DamarqueIStation06, DamarqueIStation07, DamarqueIStation08, DamarqueIStation09, DamarqueIStation10, DamarqueIStation11, DamarqueIStation12, DamarqueIStation13, DamarqueIStation14, DamarqueIStation15, DamarqueIStation16, DamarqueIStation17, DamarqueIStation18, DamarqueIStation19, DamarqueIStation20, KotharPort, KotharLanding, KotharDistrict, KotharReach, KotharHarbor, KotharPrime, KotharMarket, KotharHeights, KotharStation01, KotharStation02, KotharStation03, KotharStation04, KotharStation05, KotharStation06, KotharStation07, KotharStation08, KotharStation09, KotharStation10, KotharStation11, KotharStation12, KotharStation13, KotharStation14, KotharStation15, KotharStation16, KotharStation17, KotharStation18, KotharStation19, KotharStation20, ValadonPort, ValadonLanding, ValadonDistrict, ValadonReach, ValadonHarbor, ValadonPrime, ValadonMarket, ValadonHeights, ValadonStation01, ValadonStation02, ValadonStation03, ValadonStation04, ValadonStation05, ValadonStation06, ValadonStation07, ValadonStation08, ValadonStation09, ValadonStation10, ValadonStation11, ValadonStation12, ValadonStation13, ValadonStation14, ValadonStation15, ValadonStation16, ValadonStation17, ValadonStation18, ValadonStation19, ValadonStation20, KoOnPort, KoOnLanding, KoOnDistrict, KoOnReach, KoOnHarbor, KoOnPrime, KoOnMarket, KoOnHeights, KoOnStation01, KoOnStation02, KoOnStation03, KoOnStation04, KoOnStation05, KoOnStation06, KoOnStation07, KoOnStation08, KoOnStation09, KoOnStation10, KoOnStation11, KoOnStation12, KoOnStation13, KoOnStation14, KoOnStation15, KoOnStation16, KoOnStation17, KoOnStation18, KoOnStation19, KoOnStation20, EpigomePort, EpigomeLanding, EpigomeDistrict, EpigomeReach, EpigomeHarbor, EpigomePrime, EpigomeMarket, EpigomeHeights, EpigomeStation01, EpigomeStation02, EpigomeStation03, EpigomeStation04, EpigomeStation05, EpigomeStation06, EpigomeStation07, EpigomeStation08, EpigomeStation09, EpigomeStation10, EpigomeStation11, EpigomeStation12, EpigomeStation13, EpigomeStation14, EpigomeStation15, EpigomeStation16, EpigomeStation17, EpigomeStation18, EpigomeStation19, EpigomeStation20, ArpalysPort, ArpalysLanding, ArpalysDistrict, ArpalysReach, ArpalysHarbor, ArpalysPrime, ArpalysMarket, ArpalysHeights, ArpalysStation01, ArpalysStation02, ArpalysStation03, ArpalysStation04, ArpalysStation05, ArpalysStation06, ArpalysStation07, ArpalysStation08, ArpalysStation09, ArpalysStation10, ArpalysStation11, ArpalysStation12, ArpalysStation13, ArpalysStation14, ArpalysStation15, ArpalysStation16, ArpalysStation17, ArpalysStation18, ArpalysStation19, ArpalysStation20, IsonomaPort, IsonomaLanding, IsonomaDistrict, IsonomaReach, IsonomaHarbor, IsonomaPrime, IsonomaMarket, IsonomaHeights, IsonomaStation01, IsonomaStation02, IsonomaStation03, IsonomaStation04, IsonomaStation05, IsonomaStation06, IsonomaStation07, IsonomaStation08, IsonomaStation09, IsonomaStation10, IsonomaStation11, IsonomaStation12, IsonomaStation13, IsonomaStation14, IsonomaStation15, IsonomaStation16, IsonomaStation17, IsonomaStation18, IsonomaStation19, IsonomaStation20, DisPort, DisLanding, DisDistrict, DisReach, DisHarbor, DisPrime, DisMarket, DisHeights, DisStation01, DisStation02, DisStation03, DisStation04, DisStation05, DisStation06, DisStation07, DisStation08, DisStation09, DisStation10, DisStation11, DisStation12, DisStation13, DisStation14, DisStation15, DisStation16, DisStation17, DisStation18, DisStation19, DisStation20, UnotokPort, UnotokLanding, UnotokDistrict, UnotokReach, UnotokHarbor, UnotokPrime, UnotokMarket, UnotokHeights, UnotokStation01, UnotokStation02, UnotokStation03, UnotokStation04, UnotokStation05, UnotokStation06, UnotokStation07, UnotokStation08, UnotokStation09, UnotokStation10, UnotokStation11, UnotokStation12, UnotokStation13, UnotokStation14, UnotokStation15, UnotokStation16, UnotokStation17, UnotokStation18, UnotokStation19, UnotokStation20, ZeparPort, ZeparLanding, ZeparDistrict, ZeparReach, ZeparHarbor, ZeparPrime, ZeparMarket, ZeparHeights, ZeparStation01, ZeparStation02, ZeparStation03, ZeparStation04, ZeparStation05, ZeparStation06, ZeparStation07, ZeparStation08, ZeparStation09, ZeparStation10, ZeparStation11, ZeparStation12, ZeparStation13, ZeparStation14, ZeparStation15, ZeparStation16, ZeparStation17, ZeparStation18, ZeparStation19, ZeparStation20, LonNionPort, LonNionLanding, LonNionDistrict, LonNionReach, LonNionHarbor, LonNionPrime, LonNionMarket, LonNionHeights, LonNionStation01, LonNionStation02, LonNionStation03, LonNionStation04, LonNionStation05, LonNionStation06, LonNionStation07, LonNionStation08, LonNionStation09, LonNionStation10, LonNionStation11, LonNionStation12, LonNionStation13, LonNionStation14, LonNionStation15, LonNionStation16, LonNionStation17, LonNionStation18, LonNionStation19, LonNionStation20, KanadoPort, KanadoLanding, KanadoDistrict, KanadoReach, KanadoHarbor, KanadoPrime, KanadoMarket, KanadoHeights, KanadoStation01, KanadoStation02, KanadoStation03, KanadoStation04, KanadoStation05, KanadoStation06, KanadoStation07, KanadoStation08, KanadoStation09, KanadoStation10, KanadoStation11, KanadoStation12, KanadoStation13, KanadoStation14, KanadoStation15, KanadoStation16, KanadoStation17, KanadoStation18, KanadoStation19, KanadoStation20, DecimusPort, DecimusLanding, DecimusDistrict, DecimusReach, DecimusHarbor, DecimusPrime, DecimusMarket, DecimusHeights, DecimusStation01, DecimusStation02, DecimusStation03, DecimusStation04, DecimusStation05, DecimusStation06, DecimusStation07, DecimusStation08, DecimusStation09, DecimusStation10, DecimusStation11, DecimusStation12, DecimusStation13, DecimusStation14, DecimusStation15, DecimusStation16, DecimusStation17, DecimusStation18, DecimusStation19, DecimusStation20, EmistoPort, EmistoLanding, EmistoDistrict, EmistoReach, EmistoHarbor, EmistoPrime, EmistoMarket, EmistoHeights, EmistoStation01, EmistoStation02, EmistoStation03, EmistoStation04, EmistoStation05, EmistoStation06, EmistoStation07, EmistoStation08, EmistoStation09, EmistoStation10, EmistoStation11, EmistoStation12, EmistoStation13, EmistoStation14, EmistoStation15, EmistoStation16, EmistoStation17, EmistoStation18, EmistoStation19, EmistoStation20, BinonPort, BinonLanding, BinonDistrict, BinonReach, BinonHarbor, BinonPrime, BinonMarket, BinonHeights, BinonStation01, BinonStation02, BinonStation03, BinonStation04, BinonStation05, BinonStation06, BinonStation07, BinonStation08, BinonStation09, BinonStation10, BinonStation11, BinonStation12, BinonStation13, BinonStation14, BinonStation15, BinonStation16, BinonStation17, BinonStation18, BinonStation19, BinonStation20, CoppolitePort, CoppoliteLanding, CoppoliteDistrict, CoppoliteReach, CoppoliteHarbor, CoppolitePrime, CoppoliteMarket, CoppoliteHeights, CoppoliteStation01, CoppoliteStation02, CoppoliteStation03, CoppoliteStation04, CoppoliteStation05, CoppoliteStation06, CoppoliteStation07, CoppoliteStation08, CoppoliteStation09, CoppoliteStation10, CoppoliteStation11, CoppoliteStation12, CoppoliteStation13, CoppoliteStation14, CoppoliteStation15, CoppoliteStation16, CoppoliteStation17, CoppoliteStation18, CoppoliteStation19, CoppoliteStation20, TaygetePort, TaygeteLanding, TaygeteDistrict, TaygeteReach, TaygeteHarbor, TaygetePrime, TaygeteMarket, TaygeteHeights, TaygeteStation01, TaygeteStation02, TaygeteStation03, TaygeteStation04, TaygeteStation05, TaygeteStation06, TaygeteStation07, TaygeteStation08, TaygeteStation09, TaygeteStation10, TaygeteStation11, TaygeteStation12, TaygeteStation13, TaygeteStation14, TaygeteStation15, TaygeteStation16, TaygeteStation17, TaygeteStation18, TaygeteStation19, TaygeteStation20, FestusPort, FestusLanding, FestusDistrict, FestusReach, FestusHarbor, FestusPrime, FestusMarket, FestusHeights, FestusStation01, FestusStation02, FestusStation03, FestusStation04, FestusStation05, FestusStation06, FestusStation07, FestusStation08, FestusStation09, FestusStation10, FestusStation11, FestusStation12, FestusStation13, FestusStation14, FestusStation15, FestusStation16, FestusStation17, FestusStation18, FestusStation19, FestusStation20, DimaPort, DimaLanding, DimaDistrict, DimaReach, DimaHarbor, DimaPrime, DimaMarket, DimaHeights, DimaStation01, DimaStation02, DimaStation03, DimaStation04, DimaStation05, DimaStation06, DimaStation07, DimaStation08, DimaStation09, DimaStation10, DimaStation11, DimaStation12, DimaStation13, DimaStation14, DimaStation15, DimaStation16, DimaStation17, DimaStation18, DimaStation19, DimaStation20, FejarPort, FejarLanding, FejarDistrict, FejarReach, FejarHarbor, FejarPrime, FejarMarket, FejarHeights, FejarStation01, FejarStation02, FejarStation03, FejarStation04, FejarStation05, FejarStation06, FejarStation07, FejarStation08, FejarStation09, FejarStation10, FejarStation11, FejarStation12, FejarStation13, FejarStation14, FejarStation15, FejarStation16, FejarStation17, FejarStation18, FejarStation19, FejarStation20, MaissaPort, MaissaLanding, MaissaDistrict, MaissaReach, MaissaHarbor, MaissaPrime, MaissaMarket, MaissaHeights, MaissaStation01, MaissaStation02, MaissaStation03, MaissaStation04, MaissaStation05, MaissaStation06, MaissaStation07, MaissaStation08, MaissaStation09, MaissaStation10, MaissaStation11, MaissaStation12, MaissaStation13, MaissaStation14, MaissaStation15, MaissaStation16, MaissaStation17, MaissaStation18, MaissaStation19, MaissaStation20, SobotnikPort, SobotnikLanding, SobotnikDistrict, SobotnikReach, SobotnikHarbor, SobotnikPrime, SobotnikMarket, SobotnikHeights, SobotnikStation01, SobotnikStation02, SobotnikStation03, SobotnikStation04, SobotnikStation05, SobotnikStation06, SobotnikStation07, SobotnikStation08, SobotnikStation09, SobotnikStation10, SobotnikStation11, SobotnikStation12, SobotnikStation13, SobotnikStation14, SobotnikStation15, SobotnikStation16, SobotnikStation17, SobotnikStation18, SobotnikStation19, SobotnikStation20, KumppaPort, KumppaLanding, KumppaDistrict, KumppaReach, KumppaHarbor, KumppaPrime, KumppaMarket, KumppaHeights, KumppaStation01, KumppaStation02, KumppaStation03, KumppaStation04, KumppaStation05, KumppaStation06, KumppaStation07, KumppaStation08, KumppaStation09, KumppaStation10, KumppaStation11, KumppaStation12, KumppaStation13, KumppaStation14, KumppaStation15, KumppaStation16, KumppaStation17, KumppaStation18, KumppaStation19, KumppaStation20, TeresPort, TeresLanding, TeresDistrict, TeresReach, TeresHarbor, TeresPrime, TeresMarket, TeresHeights, TeresStation01, TeresStation02, TeresStation03, TeresStation04, TeresStation05, TeresStation06, TeresStation07, TeresStation08, TeresStation09, TeresStation10, TeresStation11, TeresStation12, TeresStation13, TeresStation14, TeresStation15, TeresStation16, TeresStation17, TeresStation18, TeresStation19, TeresStation20, PluralZPort, PluralZLanding, PluralZDistrict, PluralZReach, PluralZHarbor, PluralZPrime, PluralZMarket, PluralZHeights, PluralZStation01, PluralZStation02, PluralZStation03, PluralZStation04, PluralZStation05, PluralZStation06, PluralZStation07, PluralZStation08, PluralZStation09, PluralZStation10, PluralZStation11, PluralZStation12, PluralZStation13, PluralZStation14, PluralZStation15, PluralZStation16, PluralZStation17, PluralZStation18, PluralZStation19, PluralZStation20, MarkteshPort, MarkteshLanding, MarkteshDistrict, MarkteshReach, MarkteshHarbor, MarkteshPrime, MarkteshMarket, MarkteshHeights, MarkteshStation01, MarkteshStation02, MarkteshStation03, MarkteshStation04, MarkteshStation05, MarkteshStation06, MarkteshStation07, MarkteshStation08, MarkteshStation09, MarkteshStation10, MarkteshStation11, MarkteshStation12, MarkteshStation13, MarkteshStation14, MarkteshStation15, MarkteshStation16, MarkteshStation17, MarkteshStation18, MarkteshStation19, MarkteshStation20, UrdaArcturiusPort, UrdaArcturiusLanding, UrdaArcturiusDistrict, UrdaArcturiusReach, UrdaArcturiusHarbor, UrdaArcturiusPrime, UrdaArcturiusMarket, UrdaArcturiusHeights, UrdaArcturiusStation01, UrdaArcturiusStation02, UrdaArcturiusStation03, UrdaArcturiusStation04, UrdaArcturiusStation05, UrdaArcturiusStation06, UrdaArcturiusStation07, UrdaArcturiusStation08, UrdaArcturiusStation09, UrdaArcturiusStation10, UrdaArcturiusStation11, UrdaArcturiusStation12, UrdaArcturiusStation13, UrdaArcturiusStation14, UrdaArcturiusStation15, UrdaArcturiusStation16, UrdaArcturiusStation17, UrdaArcturiusStation18, UrdaArcturiusStation19, UrdaArcturiusStation20, KappaPort, KappaLanding, KappaDistrict, KappaReach, KappaHarbor, KappaPrime, KappaMarket, KappaHeights, KappaStation01, KappaStation02, KappaStation03, KappaStation04, KappaStation05, KappaStation06, KappaStation07, KappaStation08, KappaStation09, KappaStation10, KappaStation11, KappaStation12, KappaStation13, KappaStation14, KappaStation15, KappaStation16, KappaStation17, KappaStation18, KappaStation19, KappaStation20, SuttnarPort, SuttnarLanding, SuttnarDistrict, SuttnarReach, SuttnarHarbor, SuttnarPrime, SuttnarMarket, SuttnarHeights, SuttnarStation01, SuttnarStation02, SuttnarStation03, SuttnarStation04, SuttnarStation05, SuttnarStation06, SuttnarStation07, SuttnarStation08, SuttnarStation09, SuttnarStation10, SuttnarStation11, SuttnarStation12, SuttnarStation13, SuttnarStation14, SuttnarStation15, SuttnarStation16, SuttnarStation17, SuttnarStation18, SuttnarStation19, SuttnarStation20, TornardPort, TornardLanding, TornardDistrict, TornardReach, TornardHarbor, TornardPrime, TornardMarket, TornardHeights, TornardStation01, TornardStation02, TornardStation03, TornardStation04, TornardStation05, TornardStation06, TornardStation07, TornardStation08, TornardStation09, TornardStation10, TornardStation11, TornardStation12, TornardStation13, TornardStation14, TornardStation15, TornardStation16, TornardStation17, TornardStation18, TornardStation19, TornardStation20, LopatPort, LopatLanding, LopatDistrict, LopatReach, LopatHarbor, LopatPrime, LopatMarket, LopatHeights, LopatStation01, LopatStation02, LopatStation03, LopatStation04, LopatStation05, LopatStation06, LopatStation07, LopatStation08, LopatStation09, LopatStation10, LopatStation11, LopatStation12, LopatStation13, LopatStation14, LopatStation15, LopatStation16, LopatStation17, LopatStation18, LopatStation19, LopatStation20, InariOnuPort, InariOnuLanding, InariOnuDistrict, InariOnuReach, InariOnuHarbor, InariOnuPrime, InariOnuMarket, InariOnuHeights, InariOnuStation01, InariOnuStation02, InariOnuStation03, InariOnuStation04, InariOnuStation05, InariOnuStation06, InariOnuStation07, InariOnuStation08, InariOnuStation09, InariOnuStation10, InariOnuStation11, InariOnuStation12, InariOnuStation13, InariOnuStation14, InariOnuStation15, InariOnuStation16, InariOnuStation17, InariOnuStation18, InariOnuStation19, InariOnuStation20, OrconPort, OrconLanding, OrconDistrict, OrconReach, OrconHarbor, OrconPrime, OrconMarket, OrconHeights, OrconStation01, OrconStation02, OrconStation03, OrconStation04, OrconStation05, OrconStation06, OrconStation07, OrconStation08, OrconStation09, OrconStation10, OrconStation11, OrconStation12, OrconStation13, OrconStation14, OrconStation15, OrconStation16, OrconStation17, OrconStation18, OrconStation19, OrconStation20, SoroxPort, SoroxLanding, SoroxDistrict, SoroxReach, SoroxHarbor, SoroxPrime, SoroxMarket, SoroxHeights, SoroxStation01, SoroxStation02, SoroxStation03, SoroxStation04, SoroxStation05, SoroxStation06, SoroxStation07, SoroxStation08, SoroxStation09, SoroxStation10, SoroxStation11, SoroxStation12, SoroxStation13, SoroxStation14, SoroxStation15, SoroxStation16, SoroxStation17, SoroxStation18, SoroxStation19, SoroxStation20, OniPort, OniLanding, OniDistrict, OniReach, OniHarbor, OniPrime, OniMarket, OniHeights, OniStation01, OniStation02, OniStation03, OniStation04, OniStation05, OniStation06, OniStation07, OniStation08, OniStation09, OniStation10, OniStation11, OniStation12, OniStation13, OniStation14, OniStation15, OniStation16, OniStation17, OniStation18, OniStation19, OniStation20, ThynomePort, ThynomeLanding, ThynomeDistrict, ThynomeReach, ThynomeHarbor, ThynomePrime, ThynomeMarket, ThynomeHeights, ThynomeStation01, ThynomeStation02, ThynomeStation03, ThynomeStation04, ThynomeStation05, ThynomeStation06, ThynomeStation07, ThynomeStation08, ThynomeStation09, ThynomeStation10, ThynomeStation11, ThynomeStation12, ThynomeStation13, ThynomeStation14, ThynomeStation15, ThynomeStation16, ThynomeStation17, ThynomeStation18, ThynomeStation19, ThynomeStation20, BAkrramPort, BAkrramLanding, BAkrramDistrict, BAkrramReach, BAkrramHarbor, BAkrramPrime, BAkrramMarket, BAkrramHeights, BAkrramStation01, BAkrramStation02, BAkrramStation03, BAkrramStation04, BAkrramStation05, BAkrramStation06, BAkrramStation07, BAkrramStation08, BAkrramStation09, BAkrramStation10, BAkrramStation11, BAkrramStation12, BAkrramStation13, BAkrramStation14, BAkrramStation15, BAkrramStation16, BAkrramStation17, BAkrramStation18, BAkrramStation19, BAkrramStation20, EKkidePort, EKkideLanding, EKkideDistrict, EKkideReach, EKkideHarbor, EKkidePrime, EKkideMarket, EKkideHeights, EKkideStation01, EKkideStation02, EKkideStation03, EKkideStation04, EKkideStation05, EKkideStation06, EKkideStation07, EKkideStation08, EKkideStation09, EKkideStation10, EKkideStation11, EKkideStation12, EKkideStation13, EKkideStation14, EKkideStation15, EKkideStation16, EKkideStation17, EKkideStation18, EKkideStation19, EKkideStation20, MakkeSIkPort, MakkeSIkLanding, MakkeSIkDistrict, MakkeSIkReach, MakkeSIkHarbor, MakkeSIkPrime, MakkeSIkMarket, MakkeSIkHeights, MakkeSIkStation01, MakkeSIkStation02, MakkeSIkStation03, MakkeSIkStation04, MakkeSIkStation05, MakkeSIkStation06, MakkeSIkStation07, MakkeSIkStation08, MakkeSIkStation09, MakkeSIkStation10, MakkeSIkStation11, MakkeSIkStation12, MakkeSIkStation13, MakkeSIkStation14, MakkeSIkStation15, MakkeSIkStation16, MakkeSIkStation17, MakkeSIkStation18, MakkeSIkStation19, MakkeSIkStation20, ARkOomkPort, ARkOomkLanding, ARkOomkDistrict, ARkOomkReach, ARkOomkHarbor, ARkOomkPrime, ARkOomkMarket, ARkOomkHeights, ARkOomkStation01, ARkOomkStation02, ARkOomkStation03, ARkOomkStation04, ARkOomkStation05, ARkOomkStation06, ARkOomkStation07, ARkOomkStation08, ARkOomkStation09, ARkOomkStation10, ARkOomkStation11, ARkOomkStation12, ARkOomkStation13, ARkOomkStation14, ARkOomkStation15, ARkOomkStation16, ARkOomkStation17, ARkOomkStation18, ARkOomkStation19, ARkOomkStation20, BakWOkPort, BakWOkLanding, BakWOkDistrict, BakWOkReach, BakWOkHarbor, BakWOkPrime, BakWOkMarket, BakWOkHeights, BakWOkStation01, BakWOkStation02, BakWOkStation03, BakWOkStation04, BakWOkStation05, BakWOkStation06, BakWOkStation07, BakWOkStation08, BakWOkStation09, BakWOkStation10, BakWOkStation11, BakWOkStation12, BakWOkStation13, BakWOkStation14, BakWOkStation15, BakWOkStation16, BakWOkStation17, BakWOkStation18, BakWOkStation19, BakWOkStation20, VuSPort, VuSLanding, VuSDistrict, VuSReach, VuSHarbor, VuSPrime, VuSMarket, VuSHeights, VuSStation01, VuSStation02, VuSStation03, VuSStation04, VuSStation05, VuSStation06, VuSStation07, VuSStation08, VuSStation09, VuSStation10, VuSStation11, VuSStation12, VuSStation13, VuSStation14, VuSStation15, VuSStation16, VuSStation17, VuSStation18, VuSStation19, VuSStation20, BorMOkkPort, BorMOkkLanding, BorMOkkDistrict, BorMOkkReach, BorMOkkHarbor, BorMOkkPrime, BorMOkkMarket, BorMOkkHeights, BorMOkkStation01, BorMOkkStation02, BorMOkkStation03, BorMOkkStation04, BorMOkkStation05, BorMOkkStation06, BorMOkkStation07, BorMOkkStation08, BorMOkkStation09, BorMOkkStation10, BorMOkkStation11, BorMOkkStation12, BorMOkkStation13, BorMOkkStation14, BorMOkkStation15, BorMOkkStation16, BorMOkkStation17, BorMOkkStation18, BorMOkkStation19, BorMOkkStation20, BakSOndorrPort, BakSOndorrLanding, BakSOndorrDistrict, BakSOndorrReach, BakSOndorrHarbor, BakSOndorrPrime, BakSOndorrMarket, BakSOndorrHeights, BakSOndorrStation01, BakSOndorrStation02, BakSOndorrStation03, BakSOndorrStation04, BakSOndorrStation05, BakSOndorrStation06, BakSOndorrStation07, BakSOndorrStation08, BakSOndorrStation09, BakSOndorrStation10, BakSOndorrStation11, BakSOndorrStation12, BakSOndorrStation13, BakSOndorrStation14, BakSOndorrStation15, BakSOndorrStation16, BakSOndorrStation17, BakSOndorrStation18, BakSOndorrStation19, BakSOndorrStation20, KanTarrPort, KanTarrLanding, KanTarrDistrict, KanTarrReach, KanTarrHarbor, KanTarrPrime, KanTarrMarket, KanTarrHeights, KanTarrStation01, KanTarrStation02, KanTarrStation03, KanTarrStation04, KanTarrStation05, KanTarrStation06, KanTarrStation07, KanTarrStation08, KanTarrStation09, KanTarrStation10, KanTarrStation11, KanTarrStation12, KanTarrStation13, KanTarrStation14, KanTarrStation15, KanTarrStation16, KanTarrStation17, KanTarrStation18, KanTarrStation19, KanTarrStation20, SPorrkPort, SPorrkLanding, SPorrkDistrict, SPorrkReach, SPorrkHarbor, SPorrkPrime, SPorrkMarket, SPorrkHeights, SPorrkStation01, SPorrkStation02, SPorrkStation03, SPorrkStation04, SPorrkStation05, SPorrkStation06, SPorrkStation07, SPorrkStation08, SPorrkStation09, SPorrkStation10, SPorrkStation11, SPorrkStation12, SPorrkStation13, SPorrkStation14, SPorrkStation15, SPorrkStation16, SPorrkStation17, SPorrkStation18, SPorrkStation19, SPorrkStation20, UkkaNImaPort, UkkaNImaLanding, UkkaNImaDistrict, UkkaNImaReach, UkkaNImaHarbor, UkkaNImaPrime, UkkaNImaMarket, UkkaNImaHeights, UkkaNImaStation01, UkkaNImaStation02, UkkaNImaStation03, UkkaNImaStation04, UkkaNImaStation05, UkkaNImaStation06, UkkaNImaStation07, UkkaNImaStation08, UkkaNImaStation09, UkkaNImaStation10, UkkaNImaStation11, UkkaNImaStation12, UkkaNImaStation13, UkkaNImaStation14, UkkaNImaStation15, UkkaNImaStation16, UkkaNImaStation17, UkkaNImaStation18, UkkaNImaStation19, UkkaNImaStation20, EkrrURraPort, EkrrURraLanding, EkrrURraDistrict, EkrrURraReach, EkrrURraHarbor, EkrrURraPrime, EkrrURraMarket, EkrrURraHeights, EkrrURraStation01, EkrrURraStation02, EkrrURraStation03, EkrrURraStation04, EkrrURraStation05, EkrrURraStation06, EkrrURraStation07, EkrrURraStation08, EkrrURraStation09, EkrrURraStation10, EkrrURraStation11, EkrrURraStation12, EkrrURraStation13, EkrrURraStation14, EkrrURraStation15, EkrrURraStation16, EkrrURraStation17, EkrrURraStation18, EkrrURraStation19, EkrrURraStation20, KAnePort, KAneLanding, KAneDistrict, KAneReach, KAneHarbor, KAnePrime, KAneMarket, KAneHeights, KAneStation01, KAneStation02, KAneStation03, KAneStation04, KAneStation05, KAneStation06, KAneStation07, KAneStation08, KAneStation09, KAneStation10, KAneStation11, KAneStation12, KAneStation13, KAneStation14, KAneStation15, KAneStation16, KAneStation17, KAneStation18, KAneStation19, KAneStation20, NarsaxaPort, NarsaxaLanding, NarsaxaDistrict, NarsaxaReach, NarsaxaHarbor, NarsaxaPrime, NarsaxaMarket, NarsaxaHeights, NarsaxaStation01, NarsaxaStation02, NarsaxaStation03, NarsaxaStation04, NarsaxaStation05, NarsaxaStation06, NarsaxaStation07, NarsaxaStation08, NarsaxaStation09, NarsaxaStation10, NarsaxaStation11, NarsaxaStation12, NarsaxaStation13, NarsaxaStation14, NarsaxaStation15, NarsaxaStation16, NarsaxaStation17, NarsaxaStation18, NarsaxaStation19, NarsaxaStation20, KkitSUkkPort, KkitSUkkLanding, KkitSUkkDistrict, KkitSUkkReach, KkitSUkkHarbor, KkitSUkkPrime, KkitSUkkMarket, KkitSUkkHeights, KkitSUkkStation01, KkitSUkkStation02, KkitSUkkStation03, KkitSUkkStation04, KkitSUkkStation05, KkitSUkkStation06, KkitSUkkStation07, KkitSUkkStation08, KkitSUkkStation09, KkitSUkkStation10, KkitSUkkStation11, KkitSUkkStation12, KkitSUkkStation13, KkitSUkkStation14, KkitSUkkStation15, KkitSUkkStation16, KkitSUkkStation17, KkitSUkkStation18, KkitSUkkStation19, KkitSUkkStation20, LIkirrPort, LIkirrLanding, LIkirrDistrict, LIkirrReach, LIkirrHarbor, LIkirrPrime, LIkirrMarket, LIkirrHeights, LIkirrStation01, LIkirrStation02, LIkirrStation03, LIkirrStation04, LIkirrStation05, LIkirrStation06, LIkirrStation07, LIkirrStation08, LIkirrStation09, LIkirrStation10, LIkirrStation11, LIkirrStation12, LIkirrStation13, LIkirrStation14, LIkirrStation15, LIkirrStation16, LIkirrStation17, LIkirrStation18, LIkirrStation19, LIkirrStation20, SInokkPort, SInokkLanding, SInokkDistrict, SInokkReach, SInokkHarbor, SInokkPrime, SInokkMarket, SInokkHeights, SInokkStation01, SInokkStation02, SInokkStation03, SInokkStation04, SInokkStation05, SInokkStation06, SInokkStation07, SInokkStation08, SInokkStation09, SInokkStation10, SInokkStation11, SInokkStation12, SInokkStation13, SInokkStation14, SInokkStation15, SInokkStation16, SInokkStation17, SInokkStation18, SInokkStation19, SInokkStation20, FErrPort, FErrLanding, FErrDistrict, FErrReach, FErrHarbor, FErrPrime, FErrMarket, FErrHeights, FErrStation01, FErrStation02, FErrStation03, FErrStation04, FErrStation05, FErrStation06, FErrStation07, FErrStation08, FErrStation09, FErrStation10, FErrStation11, FErrStation12, FErrStation13, FErrStation14, FErrStation15, FErrStation16, FErrStation17, FErrStation18, FErrStation19, FErrStation20, BAkkaPort, BAkkaLanding, BAkkaDistrict, BAkkaReach, BAkkaHarbor, BAkkaPrime, BAkkaMarket, BAkkaHeights, BAkkaStation01, BAkkaStation02, BAkkaStation03, BAkkaStation04, BAkkaStation05, BAkkaStation06, BAkkaStation07, BAkkaStation08, BAkkaStation09, BAkkaStation10, BAkkaStation11, BAkkaStation12, BAkkaStation13, BAkkaStation14, BAkkaStation15, BAkkaStation16, BAkkaStation17, BAkkaStation18, BAkkaStation19, BAkkaStation20, BErrokkPort, BErrokkLanding, BErrokkDistrict, BErrokkReach, BErrokkHarbor, BErrokkPrime, BErrokkMarket, BErrokkHeights, BErrokkStation01, BErrokkStation02, BErrokkStation03, BErrokkStation04, BErrokkStation05, BErrokkStation06, BErrokkStation07, BErrokkStation08, BErrokkStation09, BErrokkStation10, BErrokkStation11, BErrokkStation12, BErrokkStation13, BErrokkStation14, BErrokkStation15, BErrokkStation16, BErrokkStation17, BErrokkStation18, BErrokkStation19, BErrokkStation20, GaKkrrPort, GaKkrrLanding, GaKkrrDistrict, GaKkrrReach, GaKkrrHarbor, GaKkrrPrime, GaKkrrMarket, GaKkrrHeights, GaKkrrStation01, GaKkrrStation02, GaKkrrStation03, GaKkrrStation04, GaKkrrStation05, GaKkrrStation06, GaKkrrStation07, GaKkrrStation08, GaKkrrStation09, GaKkrrStation10, GaKkrrStation11, GaKkrrStation12, GaKkrrStation13, GaKkrrStation14, GaKkrrStation15, GaKkrrStation16, GaKkrrStation17, GaKkrrStation18, GaKkrrStation19, GaKkrrStation20, TRryTRryPort, TRryTRryLanding, TRryTRryDistrict, TRryTRryReach, TRryTRryHarbor, TRryTRryPrime, TRryTRryMarket, TRryTRryHeights, TRryTRryStation01, TRryTRryStation02, TRryTRryStation03, TRryTRryStation04, TRryTRryStation05, TRryTRryStation06, TRryTRryStation07, TRryTRryStation08, TRryTRryStation09, TRryTRryStation10, TRryTRryStation11, TRryTRryStation12, TRryTRryStation13, TRryTRryStation14, TRryTRryStation15, TRryTRryStation16, TRryTRryStation17, TRryTRryStation18, TRryTRryStation19, TRryTRryStation20, NArrkiPort, NArrkiLanding, NArrkiDistrict, NArrkiReach, NArrkiHarbor, NArrkiPrime, NArrkiMarket, NArrkiHeights, NArrkiStation01, NArrkiStation02, NArrkiStation03, NArrkiStation04, NArrkiStation05, NArrkiStation06, NArrkiStation07, NArrkiStation08, NArrkiStation09, NArrkiStation10, NArrkiStation11, NArrkiStation12, NArrkiStation13, NArrkiStation14, NArrkiStation15, NArrkiStation16, NArrkiStation17, NArrkiStation18, NArrkiStation19, NArrkiStation20, MeTokkaPort, MeTokkaLanding, MeTokkaDistrict, MeTokkaReach, MeTokkaHarbor, MeTokkaPrime, MeTokkaMarket, MeTokkaHeights, MeTokkaStation01, MeTokkaStation02, MeTokkaStation03, MeTokkaStation04, MeTokkaStation05, MeTokkaStation06, MeTokkaStation07, MeTokkaStation08, MeTokkaStation09, MeTokkaStation10, MeTokkaStation11, MeTokkaStation12, MeTokkaStation13, MeTokkaStation14, MeTokkaStation15, MeTokkaStation16, MeTokkaStation17, MeTokkaStation18, MeTokkaStation19, MeTokkaStation20, PErrkaPort, PErrkaLanding, PErrkaDistrict, PErrkaReach, PErrkaHarbor, PErrkaPrime, PErrkaMarket, PErrkaHeights, PErrkaStation01, PErrkaStation02, PErrkaStation03, PErrkaStation04, PErrkaStation05, PErrkaStation06, PErrkaStation07, PErrkaStation08, PErrkaStation09, PErrkaStation10, PErrkaStation11, PErrkaStation12, PErrkaStation13, PErrkaStation14, PErrkaStation15, PErrkaStation16, PErrkaStation17, PErrkaStation18, PErrkaStation19, PErrkaStation20, MaRrkkaPort, MaRrkkaLanding, MaRrkkaDistrict, MaRrkkaReach, MaRrkkaHarbor, MaRrkkaPrime, MaRrkkaMarket, MaRrkkaHeights, MaRrkkaStation01, MaRrkkaStation02, MaRrkkaStation03, MaRrkkaStation04, MaRrkkaStation05, MaRrkkaStation06, MaRrkkaStation07, MaRrkkaStation08, MaRrkkaStation09, MaRrkkaStation10, MaRrkkaStation11, MaRrkkaStation12, MaRrkkaStation13, MaRrkkaStation14, MaRrkkaStation15, MaRrkkaStation16, MaRrkkaStation17, MaRrkkaStation18, MaRrkkaStation19, MaRrkkaStation20, MAnkkPort, MAnkkLanding, MAnkkDistrict, MAnkkReach, MAnkkHarbor, MAnkkPrime, MAnkkMarket, MAnkkHeights, MAnkkStation01, MAnkkStation02, MAnkkStation03, MAnkkStation04, MAnkkStation05, MAnkkStation06, MAnkkStation07, MAnkkStation08, MAnkkStation09, MAnkkStation10, MAnkkStation11, MAnkkStation12, MAnkkStation13, MAnkkStation14, MAnkkStation15, MAnkkStation16, MAnkkStation17, MAnkkStation18, MAnkkStation19, MAnkkStation20, VaLerrmPort, VaLerrmLanding, VaLerrmDistrict, VaLerrmReach, VaLerrmHarbor, VaLerrmPrime, VaLerrmMarket, VaLerrmHeights, VaLerrmStation01, VaLerrmStation02, VaLerrmStation03, VaLerrmStation04, VaLerrmStation05, VaLerrmStation06, VaLerrmStation07, VaLerrmStation08, VaLerrmStation09, VaLerrmStation10, VaLerrmStation11, VaLerrmStation12, VaLerrmStation13, VaLerrmStation14, VaLerrmStation15, VaLerrmStation16, VaLerrmStation17, VaLerrmStation18, VaLerrmStation19, VaLerrmStation20, OMuarkkPort, OMuarkkLanding, OMuarkkDistrict, OMuarkkReach, OMuarkkHarbor, OMuarkkPrime, OMuarkkMarket, OMuarkkHeights, OMuarkkStation01, OMuarkkStation02, OMuarkkStation03, OMuarkkStation04, OMuarkkStation05, OMuarkkStation06, OMuarkkStation07, OMuarkkStation08, OMuarkkStation09, OMuarkkStation10, OMuarkkStation11, OMuarkkStation12, OMuarkkStation13, OMuarkkStation14, OMuarkkStation15, OMuarkkStation16, OMuarkkStation17, OMuarkkStation18, OMuarkkStation19, OMuarkkStation20, BraMurrPort, BraMurrLanding, BraMurrDistrict, BraMurrReach, BraMurrHarbor, BraMurrPrime, BraMurrMarket, BraMurrHeights, BraMurrStation01, BraMurrStation02, BraMurrStation03, BraMurrStation04, BraMurrStation05, BraMurrStation06, BraMurrStation07, BraMurrStation08, BraMurrStation09, BraMurrStation10, BraMurrStation11, BraMurrStation12, BraMurrStation13, BraMurrStation14, BraMurrStation15, BraMurrStation16, BraMurrStation17, BraMurrStation18, BraMurrStation19, BraMurrStation20, PArrenkkPort, PArrenkkLanding, PArrenkkDistrict, PArrenkkReach, PArrenkkHarbor, PArrenkkPrime, PArrenkkMarket, PArrenkkHeights, PArrenkkStation01, PArrenkkStation02, PArrenkkStation03, PArrenkkStation04, PArrenkkStation05, PArrenkkStation06, PArrenkkStation07, PArrenkkStation08, PArrenkkStation09, PArrenkkStation10, PArrenkkStation11, PArrenkkStation12, PArrenkkStation13, PArrenkkStation14, PArrenkkStation15, PArrenkkStation16, PArrenkkStation17, PArrenkkStation18, PArrenkkStation19, PArrenkkStation20, RrOstamPort, RrOstamLanding, RrOstamDistrict, RrOstamReach, RrOstamHarbor, RrOstamPrime, RrOstamMarket, RrOstamHeights, RrOstamStation01, RrOstamStation02, RrOstamStation03, RrOstamStation04, RrOstamStation05, RrOstamStation06, RrOstamStation07, RrOstamStation08, RrOstamStation09, RrOstamStation10, RrOstamStation11, RrOstamStation12, RrOstamStation13, RrOstamStation14, RrOstamStation15, RrOstamStation16, RrOstamStation17, RrOstamStation18, RrOstamStation19, RrOstamStation20, GUkkionPort, GUkkionLanding, GUkkionDistrict, GUkkionReach, GUkkionHarbor, GUkkionPrime, GUkkionMarket, GUkkionHeights, GUkkionStation01, GUkkionStation02, GUkkionStation03, GUkkionStation04, GUkkionStation05, GUkkionStation06, GUkkionStation07, GUkkionStation08, GUkkionStation09, GUkkionStation10, GUkkionStation11, GUkkionStation12, GUkkionStation13, GUkkionStation14, GUkkionStation15, GUkkionStation16, GUkkionStation17, GUkkionStation18, GUkkionStation19, GUkkionStation20, BaRrtuPort, BaRrtuLanding, BaRrtuDistrict, BaRrtuReach, BaRrtuHarbor, BaRrtuPrime, BaRrtuMarket, BaRrtuHeights, BaRrtuStation01, BaRrtuStation02, BaRrtuStation03, BaRrtuStation04, BaRrtuStation05, BaRrtuStation06, BaRrtuStation07, BaRrtuStation08, BaRrtuStation09, BaRrtuStation10, BaRrtuStation11, BaRrtuStation12, BaRrtuStation13, BaRrtuStation14, BaRrtuStation15, BaRrtuStation16, BaRrtuStation17, BaRrtuStation18, BaRrtuStation19, BaRrtuStation20, KMirkkPort, KMirkkLanding, KMirkkDistrict, KMirkkReach, KMirkkHarbor, KMirkkPrime, KMirkkMarket, KMirkkHeights, KMirkkStation01, KMirkkStation02, KMirkkStation03, KMirkkStation04, KMirkkStation05, KMirkkStation06, KMirkkStation07, KMirkkStation08, KMirkkStation09, KMirkkStation10, KMirkkStation11, KMirkkStation12, KMirkkStation13, KMirkkStation14, KMirkkStation15, KMirkkStation16, KMirkkStation17, KMirkkStation18, KMirkkStation19, KMirkkStation20, NehmaPort, NehmaLanding, NehmaDistrict, NehmaReach, NehmaHarbor, NehmaPrime, NehmaMarket, NehmaHeights, NehmaStation01, NehmaStation02, NehmaStation03, NehmaStation04, NehmaStation05, NehmaStation06, NehmaStation07, NehmaStation08, NehmaStation09, NehmaStation10, NehmaStation11, NehmaStation12, NehmaStation13, NehmaStation14, NehmaStation15, NehmaStation16, NehmaStation17, NehmaStation18, NehmaStation19, NehmaStation20, NesoAehmaPort, NesoAehmaLanding, NesoAehmaDistrict, NesoAehmaReach, NesoAehmaHarbor, NesoAehmaPrime, NesoAehmaMarket, NesoAehmaHeights, NesoAehmaStation01, NesoAehmaStation02, NesoAehmaStation03, NesoAehmaStation04, NesoAehmaStation05, NesoAehmaStation06, NesoAehmaStation07, NesoAehmaStation08, NesoAehmaStation09, NesoAehmaStation10, NesoAehmaStation11, NesoAehmaStation12, NesoAehmaStation13, NesoAehmaStation14, NesoAehmaStation15, NesoAehmaStation16, NesoAehmaStation17, NesoAehmaStation18, NesoAehmaStation19, NesoAehmaStation20, DuhnuPort, DuhnuLanding, DuhnuDistrict, DuhnuReach, DuhnuHarbor, DuhnuPrime, DuhnuMarket, DuhnuHeights, DuhnuStation01, DuhnuStation02, DuhnuStation03, DuhnuStation04, DuhnuStation05, DuhnuStation06, DuhnuStation07, DuhnuStation08, DuhnuStation09, DuhnuStation10, DuhnuStation11, DuhnuStation12, DuhnuStation13, DuhnuStation14, DuhnuStation15, DuhnuStation16, DuhnuStation17, DuhnuStation18, DuhnuStation19, DuhnuStation20, NehSuhnuPort, NehSuhnuLanding, NehSuhnuDistrict, NehSuhnuReach, NehSuhnuHarbor, NehSuhnuPrime, NehSuhnuMarket, NehSuhnuHeights, NehSuhnuStation01, NehSuhnuStation02, NehSuhnuStation03, NehSuhnuStation04, NehSuhnuStation05, NehSuhnuStation06, NehSuhnuStation07, NehSuhnuStation08, NehSuhnuStation09, NehSuhnuStation10, NehSuhnuStation11, NehSuhnuStation12, NehSuhnuStation13, NehSuhnuStation14, NehSuhnuStation15, NehSuhnuStation16, NehSuhnuStation17, NehSuhnuStation18, NehSuhnuStation19, NehSuhnuStation20, LanManehPort, LanManehLanding, LanManehDistrict, LanManehReach, LanManehHarbor, LanManehPrime, LanManehMarket, LanManehHeights, LanManehStation01, LanManehStation02, LanManehStation03, LanManehStation04, LanManehStation05, LanManehStation06, LanManehStation07, LanManehStation08, LanManehStation09, LanManehStation10, LanManehStation11, LanManehStation12, LanManehStation13, LanManehStation14, LanManehStation15, LanManehStation16, LanManehStation17, LanManehStation18, LanManehStation19, LanManehStation20, KatashanPort, KatashanLanding, KatashanDistrict, KatashanReach, KatashanHarbor, KatashanPrime, KatashanMarket, KatashanHeights, KatashanStation01, KatashanStation02, KatashanStation03, KatashanStation04, KatashanStation05, KatashanStation06, KatashanStation07, KatashanStation08, KatashanStation09, KatashanStation10, KatashanStation11, KatashanStation12, KatashanStation13, KatashanStation14, KatashanStation15, KatashanStation16, KatashanStation17, KatashanStation18, KatashanStation19, KatashanStation20, NevanPort, NevanLanding, NevanDistrict, NevanReach, NevanHarbor, NevanPrime, NevanMarket, NevanHeights, NevanStation01, NevanStation02, NevanStation03, NevanStation04, NevanStation05, NevanStation06, NevanStation07, NevanStation08, NevanStation09, NevanStation10, NevanStation11, NevanStation12, NevanStation13, NevanStation14, NevanStation15, NevanStation16, NevanStation17, NevanStation18, NevanStation19, NevanStation20, OkanaPort, OkanaLanding, OkanaDistrict, OkanaReach, OkanaHarbor, OkanaPrime, OkanaMarket, OkanaHeights, OkanaStation01, OkanaStation02, OkanaStation03, OkanaStation04, OkanaStation05, OkanaStation06, OkanaStation07, OkanaStation08, OkanaStation09, OkanaStation10, OkanaStation11, OkanaStation12, OkanaStation13, OkanaStation14, OkanaStation15, OkanaStation16, OkanaStation17, OkanaStation18, OkanaStation19, OkanaStation20, ShelenPort, ShelenLanding, ShelenDistrict, ShelenReach, ShelenHarbor, ShelenPrime, ShelenMarket, ShelenHeights, ShelenStation01, ShelenStation02, ShelenStation03, ShelenStation04, ShelenStation05, ShelenStation06, ShelenStation07, ShelenStation08, ShelenStation09, ShelenStation10, ShelenStation11, ShelenStation12, ShelenStation13, ShelenStation14, ShelenStation15, ShelenStation16, ShelenStation17, ShelenStation18, ShelenStation19, ShelenStation20, GenohPort, GenohLanding, GenohDistrict, GenohReach, GenohHarbor, GenohPrime, GenohMarket, GenohHeights, GenohStation01, GenohStation02, GenohStation03, GenohStation04, GenohStation05, GenohStation06, GenohStation07, GenohStation08, GenohStation09, GenohStation10, GenohStation11, GenohStation12, GenohStation13, GenohStation14, GenohStation15, GenohStation16, GenohStation17, GenohStation18, GenohStation19, GenohStation20, HaminaPort, HaminaLanding, HaminaDistrict, HaminaReach, HaminaHarbor, HaminaPrime, HaminaMarket, HaminaHeights, HaminaStation01, HaminaStation02, HaminaStation03, HaminaStation04, HaminaStation05, HaminaStation06, HaminaStation07, HaminaStation08, HaminaStation09, HaminaStation10, HaminaStation11, HaminaStation12, HaminaStation13, HaminaStation14, HaminaStation15, HaminaStation16, HaminaStation17, HaminaStation18, HaminaStation19, HaminaStation20, GesehnPort, GesehnLanding, GesehnDistrict, GesehnReach, GesehnHarbor, GesehnPrime, GesehnMarket, GesehnHeights, GesehnStation01, GesehnStation02, GesehnStation03, GesehnStation04, GesehnStation05, GesehnStation06, GesehnStation07, GesehnStation08, GesehnStation09, GesehnStation10, GesehnStation11, GesehnStation12, GesehnStation13, GesehnStation14, GesehnStation15, GesehnStation16, GesehnStation17, GesehnStation18, GesehnStation19, GesehnStation20, AoehPort, AoehLanding, AoehDistrict, AoehReach, AoehHarbor, AoehPrime, AoehMarket, AoehHeights, AoehStation01, AoehStation02, AoehStation03, AoehStation04, AoehStation05, AoehStation06, AoehStation07, AoehStation08, AoehStation09, AoehStation10, AoehStation11, AoehStation12, AoehStation13, AoehStation14, AoehStation15, AoehStation16, AoehStation17, AoehStation18, AoehStation19, AoehStation20, AhmaEsohPort, AhmaEsohLanding, AhmaEsohDistrict, AhmaEsohReach, AhmaEsohHarbor, AhmaEsohPrime, AhmaEsohMarket, AhmaEsohHeights, AhmaEsohStation01, AhmaEsohStation02, AhmaEsohStation03, AhmaEsohStation04, AhmaEsohStation05, AhmaEsohStation06, AhmaEsohStation07, AhmaEsohStation08, AhmaEsohStation09, AhmaEsohStation10, AhmaEsohStation11, AhmaEsohStation12, AhmaEsohStation13, AhmaEsohStation14, AhmaEsohStation15, AhmaEsohStation16, AhmaEsohStation17, AhmaEsohStation18, AhmaEsohStation19, AhmaEsohStation20, NehbruPort, NehbruLanding, NehbruDistrict, NehbruReach, NehbruHarbor, NehbruPrime, NehbruMarket, NehbruHeights, NehbruStation01, NehbruStation02, NehbruStation03, NehbruStation04, NehbruStation05, NehbruStation06, NehbruStation07, NehbruStation08, NehbruStation09, NehbruStation10, NehbruStation11, NehbruStation12, NehbruStation13, NehbruStation14, NehbruStation15, NehbruStation16, NehbruStation17, NehbruStation18, NehbruStation19, NehbruStation20, MahasaPort, MahasaLanding, MahasaDistrict, MahasaReach, MahasaHarbor, MahasaPrime, MahasaMarket, MahasaHeights, MahasaStation01, MahasaStation02, MahasaStation03, MahasaStation04, MahasaStation05, MahasaStation06, MahasaStation07, MahasaStation08, MahasaStation09, MahasaStation10, MahasaStation11, MahasaStation12, MahasaStation13, MahasaStation14, MahasaStation15, MahasaStation16, MahasaStation17, MahasaStation18, MahasaStation19, MahasaStation20, AnesaPort, AnesaLanding, AnesaDistrict, AnesaReach, AnesaHarbor, AnesaPrime, AnesaMarket, AnesaHeights, AnesaStation01, AnesaStation02, AnesaStation03, AnesaStation04, AnesaStation05, AnesaStation06, AnesaStation07, AnesaStation08, AnesaStation09, AnesaStation10, AnesaStation11, AnesaStation12, AnesaStation13, AnesaStation14, AnesaStation15, AnesaStation16, AnesaStation17, AnesaStation18, AnesaStation19, AnesaStation20, GehlonPort, GehlonLanding, GehlonDistrict, GehlonReach, GehlonHarbor, GehlonPrime, GehlonMarket, GehlonHeights, GehlonStation01, GehlonStation02, GehlonStation03, GehlonStation04, GehlonStation05, GehlonStation06, GehlonStation07, GehlonStation08, GehlonStation09, GehlonStation10, GehlonStation11, GehlonStation12, GehlonStation13, GehlonStation14, GehlonStation15, GehlonStation16, GehlonStation17, GehlonStation18, GehlonStation19, GehlonStation20, PosehoPort, PosehoLanding, PosehoDistrict, PosehoReach, PosehoHarbor, PosehoPrime, PosehoMarket, PosehoHeights, PosehoStation01, PosehoStation02, PosehoStation03, PosehoStation04, PosehoStation05, PosehoStation06, PosehoStation07, PosehoStation08, PosehoStation09, PosehoStation10, PosehoStation11, PosehoStation12, PosehoStation13, PosehoStation14, PosehoStation15, PosehoStation16, PosehoStation17, PosehoStation18, PosehoStation19, PosehoStation20, EhnaPort, EhnaLanding, EhnaDistrict, EhnaReach, EhnaHarbor, EhnaPrime, EhnaMarket, EhnaHeights, EhnaStation01, EhnaStation02, EhnaStation03, EhnaStation04, EhnaStation05, EhnaStation06, EhnaStation07, EhnaStation08, EhnaStation09, EhnaStation10, EhnaStation11, EhnaStation12, EhnaStation13, EhnaStation14, EhnaStation15, EhnaStation16, EhnaStation17, EhnaStation18, EhnaStation19, EhnaStation20, HimoPort, HimoLanding, HimoDistrict, HimoReach, HimoHarbor, HimoPrime, HimoMarket, HimoHeights, HimoStation01, HimoStation02, HimoStation03, HimoStation04, HimoStation05, HimoStation06, HimoStation07, HimoStation08, HimoStation09, HimoStation10, HimoStation11, HimoStation12, HimoStation13, HimoStation14, HimoStation15, HimoStation16, HimoStation17, HimoStation18, HimoStation19, HimoStation20, BosmehPort, BosmehLanding, BosmehDistrict, BosmehReach, BosmehHarbor, BosmehPrime, BosmehMarket, BosmehHeights, BosmehStation01, BosmehStation02, BosmehStation03, BosmehStation04, BosmehStation05, BosmehStation06, BosmehStation07, BosmehStation08, BosmehStation09, BosmehStation10, BosmehStation11, BosmehStation12, BosmehStation13, BosmehStation14, BosmehStation15, BosmehStation16, BosmehStation17, BosmehStation18, BosmehStation19, BosmehStation20, SahiPort, SahiLanding, SahiDistrict, SahiReach, SahiHarbor, SahiPrime, SahiMarket, SahiHeights, SahiStation01, SahiStation02, SahiStation03, SahiStation04, SahiStation05, SahiStation06, SahiStation07, SahiStation08, SahiStation09, SahiStation10, SahiStation11, SahiStation12, SahiStation13, SahiStation14, SahiStation15, SahiStation16, SahiStation17, SahiStation18, SahiStation19, SahiStation20, SiamehPort, SiamehLanding, SiamehDistrict, SiamehReach, SiamehHarbor, SiamehPrime, SiamehMarket, SiamehHeights, SiamehStation01, SiamehStation02, SiamehStation03, SiamehStation04, SiamehStation05, SiamehStation06, SiamehStation07, SiamehStation08, SiamehStation09, SiamehStation10, SiamehStation11, SiamehStation12, SiamehStation13, SiamehStation14, SiamehStation15, SiamehStation16, SiamehStation17, SiamehStation18, SiamehStation19, SiamehStation20, KallstaOmbaPort, KallstaOmbaLanding, KallstaOmbaDistrict, KallstaOmbaReach, KallstaOmbaHarbor, KallstaOmbaPrime, KallstaOmbaMarket, KallstaOmbaHeights, KallstaOmbaStation01, KallstaOmbaStation02, KallstaOmbaStation03, KallstaOmbaStation04, KallstaOmbaStation05, KallstaOmbaStation06, KallstaOmbaStation07, KallstaOmbaStation08, KallstaOmbaStation09, KallstaOmbaStation10, KallstaOmbaStation11, KallstaOmbaStation12, KallstaOmbaStation13, KallstaOmbaStation14, KallstaOmbaStation15, KallstaOmbaStation16, KallstaOmbaStation17, KallstaOmbaStation18, KallstaOmbaStation19, KallstaOmbaStation20, EucladesPort, EucladesLanding, EucladesDistrict, EucladesReach, EucladesHarbor, EucladesPrime, EucladesMarket, EucladesHeights, EucladesStation01, EucladesStation02, EucladesStation03, EucladesStation04, EucladesStation05, EucladesStation06, EucladesStation07, EucladesStation08, EucladesStation09, EucladesStation10, EucladesStation11, EucladesStation12, EucladesStation13, EucladesStation14, EucladesStation15, EucladesStation16, EucladesStation17, EucladesStation18, EucladesStation19, EucladesStation20, DekatoPort, DekatoLanding, DekatoDistrict, DekatoReach, DekatoHarbor, DekatoPrime, DekatoMarket, DekatoHeights, DekatoStation01, DekatoStation02, DekatoStation03, DekatoStation04, DekatoStation05, DekatoStation06, DekatoStation07, DekatoStation08, DekatoStation09, DekatoStation10, DekatoStation11, DekatoStation12, DekatoStation13, DekatoStation14, DekatoStation15, DekatoStation16, DekatoStation17, DekatoStation18, DekatoStation19, DekatoStation20, PsaToriPort, PsaToriLanding, PsaToriDistrict, PsaToriReach, PsaToriHarbor, PsaToriPrime, PsaToriMarket, PsaToriHeights, PsaToriStation01, PsaToriStation02, PsaToriStation03, PsaToriStation04, PsaToriStation05, PsaToriStation06, PsaToriStation07, PsaToriStation08, PsaToriStation09, PsaToriStation10, PsaToriStation11, PsaToriStation12, PsaToriStation13, PsaToriStation14, PsaToriStation15, PsaToriStation16, PsaToriStation17, PsaToriStation18, PsaToriStation19, PsaToriStation20, SaoNomaPort, SaoNomaLanding, SaoNomaDistrict, SaoNomaReach, SaoNomaHarbor, SaoNomaPrime, SaoNomaMarket, SaoNomaHeights, SaoNomaStation01, SaoNomaStation02, SaoNomaStation03, SaoNomaStation04, SaoNomaStation05, SaoNomaStation06, SaoNomaStation07, SaoNomaStation08, SaoNomaStation09, SaoNomaStation10, SaoNomaStation11, SaoNomaStation12, SaoNomaStation13, SaoNomaStation14, SaoNomaStation15, SaoNomaStation16, SaoNomaStation17, SaoNomaStation18, SaoNomaStation19, SaoNomaStation20, NanerohPort, NanerohLanding, NanerohDistrict, NanerohReach, NanerohHarbor, NanerohPrime, NanerohMarket, NanerohHeights, NanerohStation01, NanerohStation02, NanerohStation03, NanerohStation04, NanerohStation05, NanerohStation06, NanerohStation07, NanerohStation08, NanerohStation09, NanerohStation10, NanerohStation11, NanerohStation12, NanerohStation13, NanerohStation14, NanerohStation15, NanerohStation16, NanerohStation17, NanerohStation18, NanerohStation19, NanerohStation20, ValpatroPort, ValpatroLanding, ValpatroDistrict, ValpatroReach, ValpatroHarbor, ValpatroPrime, ValpatroMarket, ValpatroHeights, ValpatroStation01, ValpatroStation02, ValpatroStation03, ValpatroStation04, ValpatroStation05, ValpatroStation06, ValpatroStation07, ValpatroStation08, ValpatroStation09, ValpatroStation10, ValpatroStation11, ValpatroStation12, ValpatroStation13, ValpatroStation14, ValpatroStation15, ValpatroStation16, ValpatroStation17, ValpatroStation18, ValpatroStation19, ValpatroStation20, LuurPort, LuurLanding, LuurDistrict, LuurReach, LuurHarbor, LuurPrime, LuurMarket, LuurHeights, LuurStation01, LuurStation02, LuurStation03, LuurStation04, LuurStation05, LuurStation06, LuurStation07, LuurStation08, LuurStation09, LuurStation10, LuurStation11, LuurStation12, LuurStation13, LuurStation14, LuurStation15, LuurStation16, LuurStation17, LuurStation18, LuurStation19, LuurStation20, VarLupraPort, VarLupraLanding, VarLupraDistrict, VarLupraReach, VarLupraHarbor, VarLupraPrime, VarLupraMarket, VarLupraHeights, VarLupraStation01, VarLupraStation02, VarLupraStation03, VarLupraStation04, VarLupraStation05, VarLupraStation06, VarLupraStation07, VarLupraStation08, VarLupraStation09, VarLupraStation10, VarLupraStation11, VarLupraStation12, VarLupraStation13, VarLupraStation14, VarLupraStation15, VarLupraStation16, VarLupraStation17, VarLupraStation18, VarLupraStation19, VarLupraStation20, TadramPort, TadramLanding, TadramDistrict, TadramReach, TadramHarbor, TadramPrime, TadramMarket, TadramHeights, TadramStation01, TadramStation02, TadramStation03, TadramStation04, TadramStation05, TadramStation06, TadramStation07, TadramStation08, TadramStation09, TadramStation10, TadramStation11, TadramStation12, TadramStation13, TadramStation14, TadramStation15, TadramStation16, TadramStation17, TadramStation18, TadramStation19, TadramStation20, DeuterIVPort, DeuterIVLanding, DeuterIVDistrict, DeuterIVReach, DeuterIVHarbor, DeuterIVPrime, DeuterIVMarket, DeuterIVHeights, DeuterIVStation01, DeuterIVStation02, DeuterIVStation03, DeuterIVStation04, DeuterIVStation05, DeuterIVStation06, DeuterIVStation07, DeuterIVStation08, DeuterIVStation09, DeuterIVStation10, DeuterIVStation11, DeuterIVStation12, DeuterIVStation13, DeuterIVStation14, DeuterIVStation15, DeuterIVStation16, DeuterIVStation17, DeuterIVStation18, DeuterIVStation19, DeuterIVStation20, YrdalGedalPort, YrdalGedalLanding, YrdalGedalDistrict, YrdalGedalReach, YrdalGedalHarbor, YrdalGedalPrime, YrdalGedalMarket, YrdalGedalHeights, YrdalGedalStation01, YrdalGedalStation02, YrdalGedalStation03, YrdalGedalStation04, YrdalGedalStation05, YrdalGedalStation06, YrdalGedalStation07, YrdalGedalStation08, YrdalGedalStation09, YrdalGedalStation10, YrdalGedalStation11, YrdalGedalStation12, YrdalGedalStation13, YrdalGedalStation14, YrdalGedalStation15, YrdalGedalStation16, YrdalGedalStation17, YrdalGedalStation18, YrdalGedalStation19, YrdalGedalStation20, HeinstenPort, HeinstenLanding, HeinstenDistrict, HeinstenReach, HeinstenHarbor, HeinstenPrime, HeinstenMarket, HeinstenHeights, HeinstenStation01, HeinstenStation02, HeinstenStation03, HeinstenStation04, HeinstenStation05, HeinstenStation06, HeinstenStation07, HeinstenStation08, HeinstenStation09, HeinstenStation10, HeinstenStation11, HeinstenStation12, HeinstenStation13, HeinstenStation14, HeinstenStation15, HeinstenStation16, HeinstenStation17, HeinstenStation18, HeinstenStation19, HeinstenStation20, VarHastraPort, VarHastraLanding, VarHastraDistrict, VarHastraReach, VarHastraHarbor, VarHastraPrime, VarHastraMarket, VarHastraHeights, VarHastraStation01, VarHastraStation02, VarHastraStation03, VarHastraStation04, VarHastraStation05, VarHastraStation06, VarHastraStation07, VarHastraStation08, VarHastraStation09, VarHastraStation10, VarHastraStation11, VarHastraStation12, VarHastraStation13, VarHastraStation14, VarHastraStation15, VarHastraStation16, VarHastraStation17, VarHastraStation18, VarHastraStation19, VarHastraStation20, KernstalPort, KernstalLanding, KernstalDistrict, KernstalReach, KernstalHarbor, KernstalPrime, KernstalMarket, KernstalHeights, KernstalStation01, KernstalStation02, KernstalStation03, KernstalStation04, KernstalStation05, KernstalStation06, KernstalStation07, KernstalStation08, KernstalStation09, KernstalStation10, KernstalStation11, KernstalStation12, KernstalStation13, KernstalStation14, KernstalStation15, KernstalStation16, KernstalStation17, KernstalStation18, KernstalStation19, KernstalStation20, MidanthaPort, MidanthaLanding, MidanthaDistrict, MidanthaReach, MidanthaHarbor, MidanthaPrime, MidanthaMarket, MidanthaHeights, MidanthaStation01, MidanthaStation02, MidanthaStation03, MidanthaStation04, MidanthaStation05, MidanthaStation06, MidanthaStation07, MidanthaStation08, MidanthaStation09, MidanthaStation10, MidanthaStation11, MidanthaStation12, MidanthaStation13, MidanthaStation14, MidanthaStation15, MidanthaStation16, MidanthaStation17, MidanthaStation18, MidanthaStation19, MidanthaStation20, TergalonPort, TergalonLanding, TergalonDistrict, TergalonReach, TergalonHarbor, TergalonPrime, TergalonMarket, TergalonHeights, TergalonStation01, TergalonStation02, TergalonStation03, TergalonStation04, TergalonStation05, TergalonStation06, TergalonStation07, TergalonStation08, TergalonStation09, TergalonStation10, TergalonStation11, TergalonStation12, TergalonStation13, TergalonStation14, TergalonStation15, TergalonStation16, TergalonStation17, TergalonStation18, TergalonStation19, TergalonStation20, PsaLeriPort, PsaLeriLanding, PsaLeriDistrict, PsaLeriReach, PsaLeriHarbor, PsaLeriPrime, PsaLeriMarket, PsaLeriHeights, PsaLeriStation01, PsaLeriStation02, PsaLeriStation03, PsaLeriStation04, PsaLeriStation05, PsaLeriStation06, PsaLeriStation07, PsaLeriStation08, PsaLeriStation09, PsaLeriStation10, PsaLeriStation11, PsaLeriStation12, PsaLeriStation13, PsaLeriStation14, PsaLeriStation15, PsaLeriStation16, PsaLeriStation17, PsaLeriStation18, PsaLeriStation19, PsaLeriStation20, MerlurPort, MerlurLanding, MerlurDistrict, MerlurReach, MerlurHarbor, MerlurPrime, MerlurMarket, MerlurHeights, MerlurStation01, MerlurStation02, MerlurStation03, MerlurStation04, MerlurStation05, MerlurStation06, MerlurStation07, MerlurStation08, MerlurStation09, MerlurStation10, MerlurStation11, MerlurStation12, MerlurStation13, MerlurStation14, MerlurStation15, MerlurStation16, MerlurStation17, MerlurStation18, MerlurStation19, MerlurStation20, SaoLarosPort, SaoLarosLanding, SaoLarosDistrict, SaoLarosReach, SaoLarosHarbor, SaoLarosPrime, SaoLarosMarket, SaoLarosHeights, SaoLarosStation01, SaoLarosStation02, SaoLarosStation03, SaoLarosStation04, SaoLarosStation05, SaoLarosStation06, SaoLarosStation07, SaoLarosStation08, SaoLarosStation09, SaoLarosStation10, SaoLarosStation11, SaoLarosStation12, SaoLarosStation13, SaoLarosStation14, SaoLarosStation15, SaoLarosStation16, SaoLarosStation17, SaoLarosStation18, SaoLarosStation19, SaoLarosStation20, VarDestroPort, VarDestroLanding, VarDestroDistrict, VarDestroReach, VarDestroHarbor, VarDestroPrime, VarDestroMarket, VarDestroHeights, VarDestroStation01, VarDestroStation02, VarDestroStation03, VarDestroStation04, VarDestroStation05, VarDestroStation06, VarDestroStation07, VarDestroStation08, VarDestroStation09, VarDestroStation10, VarDestroStation11, VarDestroStation12, VarDestroStation13, VarDestroStation14, VarDestroStation15, VarDestroStation16, VarDestroStation17, VarDestroStation18, VarDestroStation19, VarDestroStation20, QuinerosPort, QuinerosLanding, QuinerosDistrict, QuinerosReach, QuinerosHarbor, QuinerosPrime, QuinerosMarket, QuinerosHeights, QuinerosStation01, QuinerosStation02, QuinerosStation03, QuinerosStation04, QuinerosStation05, QuinerosStation06, QuinerosStation07, QuinerosStation08, QuinerosStation09, QuinerosStation10, QuinerosStation11, QuinerosStation12, QuinerosStation13, QuinerosStation14, QuinerosStation15, QuinerosStation16, QuinerosStation17, QuinerosStation18, QuinerosStation19, QuinerosStation20, SaoPerulaPort, SaoPerulaLanding, SaoPerulaDistrict, SaoPerulaReach, SaoPerulaHarbor, SaoPerulaPrime, SaoPerulaMarket, SaoPerulaHeights, SaoPerulaStation01, SaoPerulaStation02, SaoPerulaStation03, SaoPerulaStation04, SaoPerulaStation05, SaoPerulaStation06, SaoPerulaStation07, SaoPerulaStation08, SaoPerulaStation09, SaoPerulaStation10, SaoPerulaStation11, SaoPerulaStation12, SaoPerulaStation13, SaoPerulaStation14, SaoPerulaStation15, SaoPerulaStation16, SaoPerulaStation17, SaoPerulaStation18, SaoPerulaStation19, SaoPerulaStation20, MerxdePort, MerxdeLanding, MerxdeDistrict, MerxdeReach, MerxdeHarbor, MerxdePrime, MerxdeMarket, MerxdeHeights, MerxdeStation01, MerxdeStation02, MerxdeStation03, MerxdeStation04, MerxdeStation05, MerxdeStation06, MerxdeStation07, MerxdeStation08, MerxdeStation09, MerxdeStation10, MerxdeStation11, MerxdeStation12, MerxdeStation13, MerxdeStation14, MerxdeStation15, MerxdeStation16, MerxdeStation17, MerxdeStation18, MerxdeStation19, MerxdeStation20, SelbahPort, SelbahLanding, SelbahDistrict, SelbahReach, SelbahHarbor, SelbahPrime, SelbahMarket, SelbahHeights, SelbahStation01, SelbahStation02, SelbahStation03, SelbahStation04, SelbahStation05, SelbahStation06, SelbahStation07, SelbahStation08, SelbahStation09, SelbahStation10, SelbahStation11, SelbahStation12, SelbahStation13, SelbahStation14, SelbahStation15, SelbahStation16, SelbahStation17, SelbahStation18, SelbahStation19, SelbahStation20, ValkyriePort, ValkyrieLanding, ValkyrieDistrict, ValkyrieReach, ValkyrieHarbor, ValkyriePrime, ValkyrieMarket, ValkyrieHeights, ValkyrieStation01, ValkyrieStation02, ValkyrieStation03, ValkyrieStation04, ValkyrieStation05, ValkyrieStation06, ValkyrieStation07, ValkyrieStation08, ValkyrieStation09, ValkyrieStation10, ValkyrieStation11, ValkyrieStation12, ValkyrieStation13, ValkyrieStation14, ValkyrieStation15, ValkyrieStation16, ValkyrieStation17, ValkyrieStation18, ValkyrieStation19, ValkyrieStation20, ScionPort, ScionLanding, ScionDistrict, ScionReach, ScionHarbor, ScionPrime, ScionMarket, ScionHeights, ScionStation01, ScionStation02, ScionStation03, ScionStation04, ScionStation05, ScionStation06, ScionStation07, ScionStation08, ScionStation09, ScionStation10, ScionStation11, ScionStation12, ScionStation13, ScionStation14, ScionStation15, ScionStation16, ScionStation17, ScionStation18, ScionStation19, ScionStation20, NosdronPort, NosdronLanding, NosdronDistrict, NosdronReach, NosdronHarbor, NosdronPrime, NosdronMarket, NosdronHeights, NosdronStation01, NosdronStation02, NosdronStation03, NosdronStation04, NosdronStation05, NosdronStation06, NosdronStation07, NosdronStation08, NosdronStation09, NosdronStation10, NosdronStation11, NosdronStation12, NosdronStation13, NosdronStation14, NosdronStation15, NosdronStation16, NosdronStation17, NosdronStation18, NosdronStation19, NosdronStation20, CoromeskPort, CoromeskLanding, CoromeskDistrict, CoromeskReach, CoromeskHarbor, CoromeskPrime, CoromeskMarket, CoromeskHeights, CoromeskStation01, CoromeskStation02, CoromeskStation03, CoromeskStation04, CoromeskStation05, CoromeskStation06, CoromeskStation07, CoromeskStation08, CoromeskStation09, CoromeskStation10, CoromeskStation11, CoromeskStation12, CoromeskStation13, CoromeskStation14, CoromeskStation15, CoromeskStation16, CoromeskStation17, CoromeskStation18, CoromeskStation19, CoromeskStation20, BervegorPort, BervegorLanding, BervegorDistrict, BervegorReach, BervegorHarbor, BervegorPrime, BervegorMarket, BervegorHeights, BervegorStation01, BervegorStation02, BervegorStation03, BervegorStation04, BervegorStation05, BervegorStation06, BervegorStation07, BervegorStation08, BervegorStation09, BervegorStation10, BervegorStation11, BervegorStation12, BervegorStation13, BervegorStation14, BervegorStation15, BervegorStation16, BervegorStation17, BervegorStation18, BervegorStation19, BervegorStation20,
        // Build #403: Neox towns 5211-5910 (25 worlds x
        // 28-slot layout). Never insert.
        AnchoragePort, AnchorageLanding, AnchorageDistrict, AnchorageReach, AnchorageHarbor, AnchoragePrime, AnchorageMarket, AnchorageHeights, AnchorageStation01, AnchorageStation02, AnchorageStation03, AnchorageStation04, AnchorageStation05, AnchorageStation06, AnchorageStation07, AnchorageStation08, AnchorageStation09, AnchorageStation10, AnchorageStation11, AnchorageStation12, AnchorageStation13, AnchorageStation14, AnchorageStation15, AnchorageStation16, AnchorageStation17, AnchorageStation18, AnchorageStation19, AnchorageStation20, LazulinePort, LazulineLanding, LazulineDistrict, LazulineReach, LazulineHarbor, LazulinePrime, LazulineMarket, LazulineHeights, LazulineStation01, LazulineStation02, LazulineStation03, LazulineStation04, LazulineStation05, LazulineStation06, LazulineStation07, LazulineStation08, LazulineStation09, LazulineStation10, LazulineStation11, LazulineStation12, LazulineStation13, LazulineStation14, LazulineStation15, LazulineStation16, LazulineStation17, LazulineStation18, LazulineStation19, LazulineStation20, NajadenParadisePort, NajadenParadiseLanding, NajadenParadiseDistrict, NajadenParadiseReach, NajadenParadiseHarbor, NajadenParadisePrime, NajadenParadiseMarket, NajadenParadiseHeights, NajadenParadiseStation01, NajadenParadiseStation02, NajadenParadiseStation03, NajadenParadiseStation04, NajadenParadiseStation05, NajadenParadiseStation06, NajadenParadiseStation07, NajadenParadiseStation08, NajadenParadiseStation09, NajadenParadiseStation10, NajadenParadiseStation11, NajadenParadiseStation12, NajadenParadiseStation13, NajadenParadiseStation14, NajadenParadiseStation15, NajadenParadiseStation16, NajadenParadiseStation17, NajadenParadiseStation18, NajadenParadiseStation19, NajadenParadiseStation20, IciclesPort, IciclesLanding, IciclesDistrict, IciclesReach, IciclesHarbor, IciclesPrime, IciclesMarket, IciclesHeights, IciclesStation01, IciclesStation02, IciclesStation03, IciclesStation04, IciclesStation05, IciclesStation06, IciclesStation07, IciclesStation08, IciclesStation09, IciclesStation10, IciclesStation11, IciclesStation12, IciclesStation13, IciclesStation14, IciclesStation15, IciclesStation16, IciclesStation17, IciclesStation18, IciclesStation19, IciclesStation20, ParagonPort, ParagonLanding, ParagonDistrict, ParagonReach, ParagonHarbor, ParagonPrime, ParagonMarket, ParagonHeights, ParagonStation01, ParagonStation02, ParagonStation03, ParagonStation04, ParagonStation05, ParagonStation06, ParagonStation07, ParagonStation08, ParagonStation09, ParagonStation10, ParagonStation11, ParagonStation12, ParagonStation13, ParagonStation14, ParagonStation15, ParagonStation16, ParagonStation17, ParagonStation18, ParagonStation19, ParagonStation20, NeoVegasPort, NeoVegasLanding, NeoVegasDistrict, NeoVegasReach, NeoVegasHarbor, NeoVegasPrime, NeoVegasMarket, NeoVegasHeights, NeoVegasStation01, NeoVegasStation02, NeoVegasStation03, NeoVegasStation04, NeoVegasStation05, NeoVegasStation06, NeoVegasStation07, NeoVegasStation08, NeoVegasStation09, NeoVegasStation10, NeoVegasStation11, NeoVegasStation12, NeoVegasStation13, NeoVegasStation14, NeoVegasStation15, NeoVegasStation16, NeoVegasStation17, NeoVegasStation18, NeoVegasStation19, NeoVegasStation20, GeminusPort, GeminusLanding, GeminusDistrict, GeminusReach, GeminusHarbor, GeminusPrime, GeminusMarket, GeminusHeights, GeminusStation01, GeminusStation02, GeminusStation03, GeminusStation04, GeminusStation05, GeminusStation06, GeminusStation07, GeminusStation08, GeminusStation09, GeminusStation10, GeminusStation11, GeminusStation12, GeminusStation13, GeminusStation14, GeminusStation15, GeminusStation16, GeminusStation17, GeminusStation18, GeminusStation19, GeminusStation20, PorrosPortPort, PorrosPortLanding, PorrosPortDistrict, PorrosPortReach, PorrosPortHarbor, PorrosPortPrime, PorrosPortMarket, PorrosPortHeights, PorrosPortStation01, PorrosPortStation02, PorrosPortStation03, PorrosPortStation04, PorrosPortStation05, PorrosPortStation06, PorrosPortStation07, PorrosPortStation08, PorrosPortStation09, PorrosPortStation10, PorrosPortStation11, PorrosPortStation12, PorrosPortStation13, PorrosPortStation14, PorrosPortStation15, PorrosPortStation16, PorrosPortStation17, PorrosPortStation18, PorrosPortStation19, PorrosPortStation20, PhoenixStationPort, PhoenixStationLanding, PhoenixStationDistrict, PhoenixStationReach, PhoenixStationHarbor, PhoenixStationPrime, PhoenixStationMarket, PhoenixStationHeights, PhoenixStationStation01, PhoenixStationStation02, PhoenixStationStation03, PhoenixStationStation04, PhoenixStationStation05, PhoenixStationStation06, PhoenixStationStation07, PhoenixStationStation08, PhoenixStationStation09, PhoenixStationStation10, PhoenixStationStation11, PhoenixStationStation12, PhoenixStationStation13, PhoenixStationStation14, PhoenixStationStation15, PhoenixStationStation16, PhoenixStationStation17, PhoenixStationStation18, PhoenixStationStation19, PhoenixStationStation20, ThornPort, ThornLanding, ThornDistrict, ThornReach, ThornHarbor, ThornPrime, ThornMarket, ThornHeights, ThornStation01, ThornStation02, ThornStation03, ThornStation04, ThornStation05, ThornStation06, ThornStation07, ThornStation08, ThornStation09, ThornStation10, ThornStation11, ThornStation12, ThornStation13, ThornStation14, ThornStation15, ThornStation16, ThornStation17, ThornStation18, ThornStation19, ThornStation20, RheaPort, RheaLanding, RheaDistrict, RheaReach, RheaHarbor, RheaPrime, RheaMarket, RheaHeights, RheaStation01, RheaStation02, RheaStation03, RheaStation04, RheaStation05, RheaStation06, RheaStation07, RheaStation08, RheaStation09, RheaStation10, RheaStation11, RheaStation12, RheaStation13, RheaStation14, RheaStation15, RheaStation16, RheaStation17, RheaStation18, RheaStation19, RheaStation20, SurveyMainPort, SurveyMainLanding, SurveyMainDistrict, SurveyMainReach, SurveyMainHarbor, SurveyMainPrime, SurveyMainMarket, SurveyMainHeights, SurveyMainStation01, SurveyMainStation02, SurveyMainStation03, SurveyMainStation04, SurveyMainStation05, SurveyMainStation06, SurveyMainStation07, SurveyMainStation08, SurveyMainStation09, SurveyMainStation10, SurveyMainStation11, SurveyMainStation12, SurveyMainStation13, SurveyMainStation14, SurveyMainStation15, SurveyMainStation16, SurveyMainStation17, SurveyMainStation18, SurveyMainStation19, SurveyMainStation20, SSpillPort, SSpillLanding, SSpillDistrict, SSpillReach, SSpillHarbor, SSpillPrime, SSpillMarket, SSpillHeights, SSpillStation01, SSpillStation02, SSpillStation03, SSpillStation04, SSpillStation05, SSpillStation06, SSpillStation07, SSpillStation08, SSpillStation09, SSpillStation10, SSpillStation11, SSpillStation12, SSpillStation13, SSpillStation14, SSpillStation15, SSpillStation16, SSpillStation17, SSpillStation18, SSpillStation19, SSpillStation20, NovaPort, NovaLanding, NovaDistrict, NovaReach, NovaHarbor, NovaPrime, NovaMarket, NovaHeights, NovaStation01, NovaStation02, NovaStation03, NovaStation04, NovaStation05, NovaStation06, NovaStation07, NovaStation08, NovaStation09, NovaStation10, NovaStation11, NovaStation12, NovaStation13, NovaStation14, NovaStation15, NovaStation16, NovaStation17, NovaStation18, NovaStation19, NovaStation20, Transit12Port, Transit12Landing, Transit12District, Transit12Reach, Transit12Harbor, Transit12Prime, Transit12Market, Transit12Heights, Transit12Station01, Transit12Station02, Transit12Station03, Transit12Station04, Transit12Station05, Transit12Station06, Transit12Station07, Transit12Station08, Transit12Station09, Transit12Station10, Transit12Station11, Transit12Station12, Transit12Station13, Transit12Station14, Transit12Station15, Transit12Station16, Transit12Station17, Transit12Station18, Transit12Station19, Transit12Station20, QhufusThirstPort, QhufusThirstLanding, QhufusThirstDistrict, QhufusThirstReach, QhufusThirstHarbor, QhufusThirstPrime, QhufusThirstMarket, QhufusThirstHeights, QhufusThirstStation01, QhufusThirstStation02, QhufusThirstStation03, QhufusThirstStation04, QhufusThirstStation05, QhufusThirstStation06, QhufusThirstStation07, QhufusThirstStation08, QhufusThirstStation09, QhufusThirstStation10, QhufusThirstStation11, QhufusThirstStation12, QhufusThirstStation13, QhufusThirstStation14, QhufusThirstStation15, QhufusThirstStation16, QhufusThirstStation17, QhufusThirstStation18, QhufusThirstStation19, QhufusThirstStation20, ColossusPort, ColossusLanding, ColossusDistrict, ColossusReach, ColossusHarbor, ColossusPrime, ColossusMarket, ColossusHeights, ColossusStation01, ColossusStation02, ColossusStation03, ColossusStation04, ColossusStation05, ColossusStation06, ColossusStation07, ColossusStation08, ColossusStation09, ColossusStation10, ColossusStation11, ColossusStation12, ColossusStation13, ColossusStation14, ColossusStation15, ColossusStation16, ColossusStation17, ColossusStation18, ColossusStation19, ColossusStation20, CornucopiaPort, CornucopiaLanding, CornucopiaDistrict, CornucopiaReach, CornucopiaHarbor, CornucopiaPrime, CornucopiaMarket, CornucopiaHeights, CornucopiaStation01, CornucopiaStation02, CornucopiaStation03, CornucopiaStation04, CornucopiaStation05, CornucopiaStation06, CornucopiaStation07, CornucopiaStation08, CornucopiaStation09, CornucopiaStation10, CornucopiaStation11, CornucopiaStation12, CornucopiaStation13, CornucopiaStation14, CornucopiaStation15, CornucopiaStation16, CornucopiaStation17, CornucopiaStation18, CornucopiaStation19, CornucopiaStation20, SapphirePort, SapphireLanding, SapphireDistrict, SapphireReach, SapphireHarbor, SapphirePrime, SapphireMarket, SapphireHeights, SapphireStation01, SapphireStation02, SapphireStation03, SapphireStation04, SapphireStation05, SapphireStation06, SapphireStation07, SapphireStation08, SapphireStation09, SapphireStation10, SapphireStation11, SapphireStation12, SapphireStation13, SapphireStation14, SapphireStation15, SapphireStation16, SapphireStation17, SapphireStation18, SapphireStation19, SapphireStation20, MkktBkktClubPort, MkktBkktClubLanding, MkktBkktClubDistrict, MkktBkktClubReach, MkktBkktClubHarbor, MkktBkktClubPrime, MkktBkktClubMarket, MkktBkktClubHeights, MkktBkktClubStation01, MkktBkktClubStation02, MkktBkktClubStation03, MkktBkktClubStation04, MkktBkktClubStation05, MkktBkktClubStation06, MkktBkktClubStation07, MkktBkktClubStation08, MkktBkktClubStation09, MkktBkktClubStation10, MkktBkktClubStation11, MkktBkktClubStation12, MkktBkktClubStation13, MkktBkktClubStation14, MkktBkktClubStation15, MkktBkktClubStation16, MkktBkktClubStation17, MkktBkktClubStation18, MkktBkktClubStation19, MkktBkktClubStation20, IncidentAshPort, IncidentAshLanding, IncidentAshDistrict, IncidentAshReach, IncidentAshHarbor, IncidentAshPrime, IncidentAshMarket, IncidentAshHeights, IncidentAshStation01, IncidentAshStation02, IncidentAshStation03, IncidentAshStation04, IncidentAshStation05, IncidentAshStation06, IncidentAshStation07, IncidentAshStation08, IncidentAshStation09, IncidentAshStation10, IncidentAshStation11, IncidentAshStation12, IncidentAshStation13, IncidentAshStation14, IncidentAshStation15, IncidentAshStation16, IncidentAshStation17, IncidentAshStation18, IncidentAshStation19, IncidentAshStation20, OrnothOriginPort, OrnothOriginLanding, OrnothOriginDistrict, OrnothOriginReach, OrnothOriginHarbor, OrnothOriginPrime, OrnothOriginMarket, OrnothOriginHeights, OrnothOriginStation01, OrnothOriginStation02, OrnothOriginStation03, OrnothOriginStation04, OrnothOriginStation05, OrnothOriginStation06, OrnothOriginStation07, OrnothOriginStation08, OrnothOriginStation09, OrnothOriginStation10, OrnothOriginStation11, OrnothOriginStation12, OrnothOriginStation13, OrnothOriginStation14, OrnothOriginStation15, OrnothOriginStation16, OrnothOriginStation17, OrnothOriginStation18, OrnothOriginStation19, OrnothOriginStation20, OrpheusPort, OrpheusLanding, OrpheusDistrict, OrpheusReach, OrpheusHarbor, OrpheusPrime, OrpheusMarket, OrpheusHeights, OrpheusStation01, OrpheusStation02, OrpheusStation03, OrpheusStation04, OrpheusStation05, OrpheusStation06, OrpheusStation07, OrpheusStation08, OrpheusStation09, OrpheusStation10, OrpheusStation11, OrpheusStation12, OrpheusStation13, OrpheusStation14, OrpheusStation15, OrpheusStation16, OrpheusStation17, OrpheusStation18, OrpheusStation19, OrpheusStation20, ShharrtPort, ShharrtLanding, ShharrtDistrict, ShharrtReach, ShharrtHarbor, ShharrtPrime, ShharrtMarket, ShharrtHeights, ShharrtStation01, ShharrtStation02, ShharrtStation03, ShharrtStation04, ShharrtStation05, ShharrtStation06, ShharrtStation07, ShharrtStation08, ShharrtStation09, ShharrtStation10, ShharrtStation11, ShharrtStation12, ShharrtStation13, ShharrtStation14, ShharrtStation15, ShharrtStation16, ShharrtStation17, ShharrtStation18, ShharrtStation19, ShharrtStation20, RupturePort, RuptureLanding, RuptureDistrict, RuptureReach, RuptureHarbor, RupturePrime, RuptureMarket, RuptureHeights, RuptureStation01, RuptureStation02, RuptureStation03, RuptureStation04, RuptureStation05, RuptureStation06, RuptureStation07, RuptureStation08, RuptureStation09, RuptureStation10, RuptureStation11, RuptureStation12, RuptureStation13, RuptureStation14, RuptureStation15, RuptureStation16, RuptureStation17, RuptureStation18, RuptureStation19, RuptureStation20,
        Gof1Vega15Port, Gof1Vega15Landing, Gof1Vega15District, Gof1Vega15Reach, Gof1Vega15Harbor, Gof1Vega15Prime, Gof1Vega15Market, Gof1Vega15Heights, Gof1Vega15Station01, Gof1Vega15Station02, Gof1Vega15Station03, Gof1Vega15Station04, Gof1Vega15Station05, Gof1Vega15Station06, Gof1Vega15Station07, Gof1Vega15Station08, Gof1Vega15Station09, Gof1Vega15Station10, Gof1Vega15Station11, Gof1Vega15Station12, Gof1Vega15Station13, Gof1Vega15Station14, Gof1Vega15Station15, Gof1Vega15Station16, Gof1Vega15Station17, Gof1Vega15Station18, Gof1Vega15Station19, Gof1Vega15Station20, Gof1PhoebosPort, Gof1PhoebosLanding, Gof1PhoebosDistrict, Gof1PhoebosReach, Gof1PhoebosHarbor, Gof1PhoebosPrime, Gof1PhoebosMarket, Gof1PhoebosHeights, Gof1PhoebosStation01, Gof1PhoebosStation02, Gof1PhoebosStation03, Gof1PhoebosStation04, Gof1PhoebosStation05, Gof1PhoebosStation06, Gof1PhoebosStation07, Gof1PhoebosStation08, Gof1PhoebosStation09, Gof1PhoebosStation10, Gof1PhoebosStation11, Gof1PhoebosStation12, Gof1PhoebosStation13, Gof1PhoebosStation14, Gof1PhoebosStation15, Gof1PhoebosStation16, Gof1PhoebosStation17, Gof1PhoebosStation18, Gof1PhoebosStation19, Gof1PhoebosStation20, Gof1Isinor12Port, Gof1Isinor12Landing, Gof1Isinor12District, Gof1Isinor12Reach, Gof1Isinor12Harbor, Gof1Isinor12Prime, Gof1Isinor12Market, Gof1Isinor12Heights, Gof1Isinor12Station01, Gof1Isinor12Station02, Gof1Isinor12Station03, Gof1Isinor12Station04, Gof1Isinor12Station05, Gof1Isinor12Station06, Gof1Isinor12Station07, Gof1Isinor12Station08, Gof1Isinor12Station09, Gof1Isinor12Station10, Gof1Isinor12Station11, Gof1Isinor12Station12, Gof1Isinor12Station13, Gof1Isinor12Station14, Gof1Isinor12Station15, Gof1Isinor12Station16, Gof1Isinor12Station17, Gof1Isinor12Station18, Gof1Isinor12Station19, Gof1Isinor12Station20, Gof1WalhallaPort, Gof1WalhallaLanding, Gof1WalhallaDistrict, Gof1WalhallaReach, Gof1WalhallaHarbor, Gof1WalhallaPrime, Gof1WalhallaMarket, Gof1WalhallaHeights, Gof1WalhallaStation01, Gof1WalhallaStation02, Gof1WalhallaStation03, Gof1WalhallaStation04, Gof1WalhallaStation05, Gof1WalhallaStation06, Gof1WalhallaStation07, Gof1WalhallaStation08, Gof1WalhallaStation09, Gof1WalhallaStation10, Gof1WalhallaStation11, Gof1WalhallaStation12, Gof1WalhallaStation13, Gof1WalhallaStation14, Gof1WalhallaStation15, Gof1WalhallaStation16, Gof1WalhallaStation17, Gof1WalhallaStation18, Gof1WalhallaStation19, Gof1WalhallaStation20, Gof1IhIvPort, Gof1IhIvLanding, Gof1IhIvDistrict, Gof1IhIvReach, Gof1IhIvHarbor, Gof1IhIvPrime, Gof1IhIvMarket, Gof1IhIvHeights, Gof1IhIvStation01, Gof1IhIvStation02, Gof1IhIvStation03, Gof1IhIvStation04, Gof1IhIvStation05, Gof1IhIvStation06, Gof1IhIvStation07, Gof1IhIvStation08, Gof1IhIvStation09, Gof1IhIvStation10, Gof1IhIvStation11, Gof1IhIvStation12, Gof1IhIvStation13, Gof1IhIvStation14, Gof1IhIvStation15, Gof1IhIvStation16, Gof1IhIvStation17, Gof1IhIvStation18, Gof1IhIvStation19, Gof1IhIvStation20, Gof1OdoruXPort, Gof1OdoruXLanding, Gof1OdoruXDistrict, Gof1OdoruXReach, Gof1OdoruXHarbor, Gof1OdoruXPrime, Gof1OdoruXMarket, Gof1OdoruXHeights, Gof1OdoruXStation01, Gof1OdoruXStation02, Gof1OdoruXStation03, Gof1OdoruXStation04, Gof1OdoruXStation05, Gof1OdoruXStation06, Gof1OdoruXStation07, Gof1OdoruXStation08, Gof1OdoruXStation09, Gof1OdoruXStation10, Gof1OdoruXStation11, Gof1OdoruXStation12, Gof1OdoruXStation13, Gof1OdoruXStation14, Gof1OdoruXStation15, Gof1OdoruXStation16, Gof1OdoruXStation17, Gof1OdoruXStation18, Gof1OdoruXStation19, Gof1OdoruXStation20, Gof1QSigruoPort, Gof1QSigruoLanding, Gof1QSigruoDistrict, Gof1QSigruoReach, Gof1QSigruoHarbor, Gof1QSigruoPrime, Gof1QSigruoMarket, Gof1QSigruoHeights, Gof1QSigruoStation01, Gof1QSigruoStation02, Gof1QSigruoStation03, Gof1QSigruoStation04, Gof1QSigruoStation05, Gof1QSigruoStation06, Gof1QSigruoStation07, Gof1QSigruoStation08, Gof1QSigruoStation09, Gof1QSigruoStation10, Gof1QSigruoStation11, Gof1QSigruoStation12, Gof1QSigruoStation13, Gof1QSigruoStation14, Gof1QSigruoStation15, Gof1QSigruoStation16, Gof1QSigruoStation17, Gof1QSigruoStation18, Gof1QSigruoStation19, Gof1QSigruoStation20, Gof1JeRe9Port, Gof1JeRe9Landing, Gof1JeRe9District, Gof1JeRe9Reach, Gof1JeRe9Harbor, Gof1JeRe9Prime, Gof1JeRe9Market, Gof1JeRe9Heights, Gof1JeRe9Station01, Gof1JeRe9Station02, Gof1JeRe9Station03, Gof1JeRe9Station04, Gof1JeRe9Station05, Gof1JeRe9Station06, Gof1JeRe9Station07, Gof1JeRe9Station08, Gof1JeRe9Station09, Gof1JeRe9Station10, Gof1JeRe9Station11, Gof1JeRe9Station12, Gof1JeRe9Station13, Gof1JeRe9Station14, Gof1JeRe9Station15, Gof1JeRe9Station16, Gof1JeRe9Station17, Gof1JeRe9Station18, Gof1JeRe9Station19, Gof1JeRe9Station20, Gof1ArcturiusPort, Gof1ArcturiusLanding, Gof1ArcturiusDistrict, Gof1ArcturiusReach, Gof1ArcturiusHarbor, Gof1ArcturiusPrime, Gof1ArcturiusMarket, Gof1ArcturiusHeights, Gof1ArcturiusStation01, Gof1ArcturiusStation02, Gof1ArcturiusStation03, Gof1ArcturiusStation04, Gof1ArcturiusStation05, Gof1ArcturiusStation06, Gof1ArcturiusStation07, Gof1ArcturiusStation08, Gof1ArcturiusStation09, Gof1ArcturiusStation10, Gof1ArcturiusStation11, Gof1ArcturiusStation12, Gof1ArcturiusStation13, Gof1ArcturiusStation14, Gof1ArcturiusStation15, Gof1ArcturiusStation16, Gof1ArcturiusStation17, Gof1ArcturiusStation18, Gof1ArcturiusStation19, Gof1ArcturiusStation20, Gof1HweNroh2Port, Gof1HweNroh2Landing, Gof1HweNroh2District, Gof1HweNroh2Reach, Gof1HweNroh2Harbor, Gof1HweNroh2Prime, Gof1HweNroh2Market, Gof1HweNroh2Heights, Gof1HweNroh2Station01, Gof1HweNroh2Station02, Gof1HweNroh2Station03, Gof1HweNroh2Station04, Gof1HweNroh2Station05, Gof1HweNroh2Station06, Gof1HweNroh2Station07, Gof1HweNroh2Station08, Gof1HweNroh2Station09, Gof1HweNroh2Station10, Gof1HweNroh2Station11, Gof1HweNroh2Station12, Gof1HweNroh2Station13, Gof1HweNroh2Station14, Gof1HweNroh2Station15, Gof1HweNroh2Station16, Gof1HweNroh2Station17, Gof1HweNroh2Station18, Gof1HweNroh2Station19, Gof1HweNroh2Station20, Gof1EgayoPort, Gof1EgayoLanding, Gof1EgayoDistrict, Gof1EgayoReach, Gof1EgayoHarbor, Gof1EgayoPrime, Gof1EgayoMarket, Gof1EgayoHeights, Gof1EgayoStation01, Gof1EgayoStation02, Gof1EgayoStation03, Gof1EgayoStation04, Gof1EgayoStation05, Gof1EgayoStation06, Gof1EgayoStation07, Gof1EgayoStation08, Gof1EgayoStation09, Gof1EgayoStation10, Gof1EgayoStation11, Gof1EgayoStation12, Gof1EgayoStation13, Gof1EgayoStation14, Gof1EgayoStation15, Gof1EgayoStation16, Gof1EgayoStation17, Gof1EgayoStation18, Gof1EgayoStation19, Gof1EgayoStation20, Gof1NousysPort, Gof1NousysLanding, Gof1NousysDistrict, Gof1NousysReach, Gof1NousysHarbor, Gof1NousysPrime, Gof1NousysMarket, Gof1NousysHeights, Gof1NousysStation01, Gof1NousysStation02, Gof1NousysStation03, Gof1NousysStation04, Gof1NousysStation05, Gof1NousysStation06, Gof1NousysStation07, Gof1NousysStation08, Gof1NousysStation09, Gof1NousysStation10, Gof1NousysStation11, Gof1NousysStation12, Gof1NousysStation13, Gof1NousysStation14, Gof1NousysStation15, Gof1NousysStation16, Gof1NousysStation17, Gof1NousysStation18, Gof1NousysStation19, Gof1NousysStation20, Gof1VenenoPort, Gof1VenenoLanding, Gof1VenenoDistrict, Gof1VenenoReach, Gof1VenenoHarbor, Gof1VenenoPrime, Gof1VenenoMarket, Gof1VenenoHeights, Gof1VenenoStation01, Gof1VenenoStation02, Gof1VenenoStation03, Gof1VenenoStation04, Gof1VenenoStation05, Gof1VenenoStation06, Gof1VenenoStation07, Gof1VenenoStation08, Gof1VenenoStation09, Gof1VenenoStation10, Gof1VenenoStation11, Gof1VenenoStation12, Gof1VenenoStation13, Gof1VenenoStation14, Gof1VenenoStation15, Gof1VenenoStation16, Gof1VenenoStation17, Gof1VenenoStation18, Gof1VenenoStation19, Gof1VenenoStation20, Gof1EkugudiDecimusPort, Gof1EkugudiDecimusLanding, Gof1EkugudiDecimusDistrict, Gof1EkugudiDecimusReach, Gof1EkugudiDecimusHarbor, Gof1EkugudiDecimusPrime, Gof1EkugudiDecimusMarket, Gof1EkugudiDecimusHeights, Gof1EkugudiDecimusStation01, Gof1EkugudiDecimusStation02, Gof1EkugudiDecimusStation03, Gof1EkugudiDecimusStation04, Gof1EkugudiDecimusStation05, Gof1EkugudiDecimusStation06, Gof1EkugudiDecimusStation07, Gof1EkugudiDecimusStation08, Gof1EkugudiDecimusStation09, Gof1EkugudiDecimusStation10, Gof1EkugudiDecimusStation11, Gof1EkugudiDecimusStation12, Gof1EkugudiDecimusStation13, Gof1EkugudiDecimusStation14, Gof1EkugudiDecimusStation15, Gof1EkugudiDecimusStation16, Gof1EkugudiDecimusStation17, Gof1EkugudiDecimusStation18, Gof1EkugudiDecimusStation19, Gof1EkugudiDecimusStation20, Gof1StellarPort, Gof1StellarLanding, Gof1StellarDistrict, Gof1StellarReach, Gof1StellarHarbor, Gof1StellarPrime, Gof1StellarMarket, Gof1StellarHeights, Gof1StellarStation01, Gof1StellarStation02, Gof1StellarStation03, Gof1StellarStation04, Gof1StellarStation05, Gof1StellarStation06, Gof1StellarStation07, Gof1StellarStation08, Gof1StellarStation09, Gof1StellarStation10, Gof1StellarStation11, Gof1StellarStation12, Gof1StellarStation13, Gof1StellarStation14, Gof1StellarStation15, Gof1StellarStation16, Gof1StellarStation17, Gof1StellarStation18, Gof1StellarStation19, Gof1StellarStation20, Gof1StMartinPort, Gof1StMartinLanding, Gof1StMartinDistrict, Gof1StMartinReach, Gof1StMartinHarbor, Gof1StMartinPrime, Gof1StMartinMarket, Gof1StMartinHeights, Gof1StMartinStation01, Gof1StMartinStation02, Gof1StMartinStation03, Gof1StMartinStation04, Gof1StMartinStation05, Gof1StMartinStation06, Gof1StMartinStation07, Gof1StMartinStation08, Gof1StMartinStation09, Gof1StMartinStation10, Gof1StMartinStation11, Gof1StMartinStation12, Gof1StMartinStation13, Gof1StMartinStation14, Gof1StMartinStation15, Gof1StMartinStation16, Gof1StMartinStation17, Gof1StMartinStation18, Gof1StMartinStation19, Gof1StMartinStation20, Gof1AbewaSecundusPort, Gof1AbewaSecundusLanding, Gof1AbewaSecundusDistrict, Gof1AbewaSecundusReach, Gof1AbewaSecundusHarbor, Gof1AbewaSecundusPrime, Gof1AbewaSecundusMarket, Gof1AbewaSecundusHeights, Gof1AbewaSecundusStation01, Gof1AbewaSecundusStation02, Gof1AbewaSecundusStation03, Gof1AbewaSecundusStation04, Gof1AbewaSecundusStation05, Gof1AbewaSecundusStation06, Gof1AbewaSecundusStation07, Gof1AbewaSecundusStation08, Gof1AbewaSecundusStation09, Gof1AbewaSecundusStation10, Gof1AbewaSecundusStation11, Gof1AbewaSecundusStation12, Gof1AbewaSecundusStation13, Gof1AbewaSecundusStation14, Gof1AbewaSecundusStation15, Gof1AbewaSecundusStation16, Gof1AbewaSecundusStation17, Gof1AbewaSecundusStation18, Gof1AbewaSecundusStation19, Gof1AbewaSecundusStation20, Gof1OsomePort, Gof1OsomeLanding, Gof1OsomeDistrict, Gof1OsomeReach, Gof1OsomeHarbor, Gof1OsomePrime, Gof1OsomeMarket, Gof1OsomeHeights, Gof1OsomeStation01, Gof1OsomeStation02, Gof1OsomeStation03, Gof1OsomeStation04, Gof1OsomeStation05, Gof1OsomeStation06, Gof1OsomeStation07, Gof1OsomeStation08, Gof1OsomeStation09, Gof1OsomeStation10, Gof1OsomeStation11, Gof1OsomeStation12, Gof1OsomeStation13, Gof1OsomeStation14, Gof1OsomeStation15, Gof1OsomeStation16, Gof1OsomeStation17, Gof1OsomeStation18, Gof1OsomeStation19, Gof1OsomeStation20, Gof1SyacNyopuaPort, Gof1SyacNyopuaLanding, Gof1SyacNyopuaDistrict, Gof1SyacNyopuaReach, Gof1SyacNyopuaHarbor, Gof1SyacNyopuaPrime, Gof1SyacNyopuaMarket, Gof1SyacNyopuaHeights, Gof1SyacNyopuaStation01, Gof1SyacNyopuaStation02, Gof1SyacNyopuaStation03, Gof1SyacNyopuaStation04, Gof1SyacNyopuaStation05, Gof1SyacNyopuaStation06, Gof1SyacNyopuaStation07, Gof1SyacNyopuaStation08, Gof1SyacNyopuaStation09, Gof1SyacNyopuaStation10, Gof1SyacNyopuaStation11, Gof1SyacNyopuaStation12, Gof1SyacNyopuaStation13, Gof1SyacNyopuaStation14, Gof1SyacNyopuaStation15, Gof1SyacNyopuaStation16, Gof1SyacNyopuaStation17, Gof1SyacNyopuaStation18, Gof1SyacNyopuaStation19, Gof1SyacNyopuaStation20, Gof1RiftPort, Gof1RiftLanding, Gof1RiftDistrict, Gof1RiftReach, Gof1RiftHarbor, Gof1RiftPrime, Gof1RiftMarket, Gof1RiftHeights, Gof1RiftStation01, Gof1RiftStation02, Gof1RiftStation03, Gof1RiftStation04, Gof1RiftStation05, Gof1RiftStation06, Gof1RiftStation07, Gof1RiftStation08, Gof1RiftStation09, Gof1RiftStation10, Gof1RiftStation11, Gof1RiftStation12, Gof1RiftStation13, Gof1RiftStation14, Gof1RiftStation15, Gof1RiftStation16, Gof1RiftStation17, Gof1RiftStation18, Gof1RiftStation19, Gof1RiftStation20, Gof1OyakiaPort, Gof1OyakiaLanding, Gof1OyakiaDistrict, Gof1OyakiaReach, Gof1OyakiaHarbor, Gof1OyakiaPrime, Gof1OyakiaMarket, Gof1OyakiaHeights, Gof1OyakiaStation01, Gof1OyakiaStation02, Gof1OyakiaStation03, Gof1OyakiaStation04, Gof1OyakiaStation05, Gof1OyakiaStation06, Gof1OyakiaStation07, Gof1OyakiaStation08, Gof1OyakiaStation09, Gof1OyakiaStation10, Gof1OyakiaStation11, Gof1OyakiaStation12, Gof1OyakiaStation13, Gof1OyakiaStation14, Gof1OyakiaStation15, Gof1OyakiaStation16, Gof1OyakiaStation17, Gof1OyakiaStation18, Gof1OyakiaStation19, Gof1OyakiaStation20, Gof1Aikag9Port, Gof1Aikag9Landing, Gof1Aikag9District, Gof1Aikag9Reach, Gof1Aikag9Harbor, Gof1Aikag9Prime, Gof1Aikag9Market, Gof1Aikag9Heights, Gof1Aikag9Station01, Gof1Aikag9Station02, Gof1Aikag9Station03, Gof1Aikag9Station04, Gof1Aikag9Station05, Gof1Aikag9Station06, Gof1Aikag9Station07, Gof1Aikag9Station08, Gof1Aikag9Station09, Gof1Aikag9Station10, Gof1Aikag9Station11, Gof1Aikag9Station12, Gof1Aikag9Station13, Gof1Aikag9Station14, Gof1Aikag9Station15, Gof1Aikag9Station16, Gof1Aikag9Station17, Gof1Aikag9Station18, Gof1Aikag9Station19, Gof1Aikag9Station20, Gof1NoassVPort, Gof1NoassVLanding, Gof1NoassVDistrict, Gof1NoassVReach, Gof1NoassVHarbor, Gof1NoassVPrime, Gof1NoassVMarket, Gof1NoassVHeights, Gof1NoassVStation01, Gof1NoassVStation02, Gof1NoassVStation03, Gof1NoassVStation04, Gof1NoassVStation05, Gof1NoassVStation06, Gof1NoassVStation07, Gof1NoassVStation08, Gof1NoassVStation09, Gof1NoassVStation10, Gof1NoassVStation11, Gof1NoassVStation12, Gof1NoassVStation13, Gof1NoassVStation14, Gof1NoassVStation15, Gof1NoassVStation16, Gof1NoassVStation17, Gof1NoassVStation18, Gof1NoassVStation19, Gof1NoassVStation20, Gof1AfoarViiPort, Gof1AfoarViiLanding, Gof1AfoarViiDistrict, Gof1AfoarViiReach, Gof1AfoarViiHarbor, Gof1AfoarViiPrime, Gof1AfoarViiMarket, Gof1AfoarViiHeights, Gof1AfoarViiStation01, Gof1AfoarViiStation02, Gof1AfoarViiStation03, Gof1AfoarViiStation04, Gof1AfoarViiStation05, Gof1AfoarViiStation06, Gof1AfoarViiStation07, Gof1AfoarViiStation08, Gof1AfoarViiStation09, Gof1AfoarViiStation10, Gof1AfoarViiStation11, Gof1AfoarViiStation12, Gof1AfoarViiStation13, Gof1AfoarViiStation14, Gof1AfoarViiStation15, Gof1AfoarViiStation16, Gof1AfoarViiStation17, Gof1AfoarViiStation18, Gof1AfoarViiStation19, Gof1AfoarViiStation20, Gof1ZionIiPort, Gof1ZionIiLanding, Gof1ZionIiDistrict, Gof1ZionIiReach, Gof1ZionIiHarbor, Gof1ZionIiPrime, Gof1ZionIiMarket, Gof1ZionIiHeights, Gof1ZionIiStation01, Gof1ZionIiStation02, Gof1ZionIiStation03, Gof1ZionIiStation04, Gof1ZionIiStation05, Gof1ZionIiStation06, Gof1ZionIiStation07, Gof1ZionIiStation08, Gof1ZionIiStation09, Gof1ZionIiStation10, Gof1ZionIiStation11, Gof1ZionIiStation12, Gof1ZionIiStation13, Gof1ZionIiStation14, Gof1ZionIiStation15, Gof1ZionIiStation16, Gof1ZionIiStation17, Gof1ZionIiStation18, Gof1ZionIiStation19, Gof1ZionIiStation20, Gof1DotajouPort, Gof1DotajouLanding, Gof1DotajouDistrict, Gof1DotajouReach, Gof1DotajouHarbor, Gof1DotajouPrime, Gof1DotajouMarket, Gof1DotajouHeights, Gof1DotajouStation01, Gof1DotajouStation02, Gof1DotajouStation03, Gof1DotajouStation04, Gof1DotajouStation05, Gof1DotajouStation06, Gof1DotajouStation07, Gof1DotajouStation08, Gof1DotajouStation09, Gof1DotajouStation10, Gof1DotajouStation11, Gof1DotajouStation12, Gof1DotajouStation13, Gof1DotajouStation14, Gof1DotajouStation15, Gof1DotajouStation16, Gof1DotajouStation17, Gof1DotajouStation18, Gof1DotajouStation19, Gof1DotajouStation20, Gof1Eop7Port, Gof1Eop7Landing, Gof1Eop7District, Gof1Eop7Reach, Gof1Eop7Harbor, Gof1Eop7Prime, Gof1Eop7Market, Gof1Eop7Heights, Gof1Eop7Station01, Gof1Eop7Station02, Gof1Eop7Station03, Gof1Eop7Station04, Gof1Eop7Station05, Gof1Eop7Station06, Gof1Eop7Station07, Gof1Eop7Station08, Gof1Eop7Station09, Gof1Eop7Station10, Gof1Eop7Station11, Gof1Eop7Station12, Gof1Eop7Station13, Gof1Eop7Station14, Gof1Eop7Station15, Gof1Eop7Station16, Gof1Eop7Station17, Gof1Eop7Station18, Gof1Eop7Station19, Gof1Eop7Station20, Gof1GyroPort, Gof1GyroLanding, Gof1GyroDistrict, Gof1GyroReach, Gof1GyroHarbor, Gof1GyroPrime, Gof1GyroMarket, Gof1GyroHeights, Gof1GyroStation01, Gof1GyroStation02, Gof1GyroStation03, Gof1GyroStation04, Gof1GyroStation05, Gof1GyroStation06, Gof1GyroStation07, Gof1GyroStation08, Gof1GyroStation09, Gof1GyroStation10, Gof1GyroStation11, Gof1GyroStation12, Gof1GyroStation13, Gof1GyroStation14, Gof1GyroStation15, Gof1GyroStation16, Gof1GyroStation17, Gof1GyroStation18, Gof1GyroStation19, Gof1GyroStation20, Gof1BukPort, Gof1BukLanding, Gof1BukDistrict, Gof1BukReach, Gof1BukHarbor, Gof1BukPrime, Gof1BukMarket, Gof1BukHeights, Gof1BukStation01, Gof1BukStation02, Gof1BukStation03, Gof1BukStation04, Gof1BukStation05, Gof1BukStation06, Gof1BukStation07, Gof1BukStation08, Gof1BukStation09, Gof1BukStation10, Gof1BukStation11, Gof1BukStation12, Gof1BukStation13, Gof1BukStation14, Gof1BukStation15, Gof1BukStation16, Gof1BukStation17, Gof1BukStation18, Gof1BukStation19, Gof1BukStation20, Gof1AfosaoQuintusPort, Gof1AfosaoQuintusLanding, Gof1AfosaoQuintusDistrict, Gof1AfosaoQuintusReach, Gof1AfosaoQuintusHarbor, Gof1AfosaoQuintusPrime, Gof1AfosaoQuintusMarket, Gof1AfosaoQuintusHeights, Gof1AfosaoQuintusStation01, Gof1AfosaoQuintusStation02, Gof1AfosaoQuintusStation03, Gof1AfosaoQuintusStation04, Gof1AfosaoQuintusStation05, Gof1AfosaoQuintusStation06, Gof1AfosaoQuintusStation07, Gof1AfosaoQuintusStation08, Gof1AfosaoQuintusStation09, Gof1AfosaoQuintusStation10, Gof1AfosaoQuintusStation11, Gof1AfosaoQuintusStation12, Gof1AfosaoQuintusStation13, Gof1AfosaoQuintusStation14, Gof1AfosaoQuintusStation15, Gof1AfosaoQuintusStation16, Gof1AfosaoQuintusStation17, Gof1AfosaoQuintusStation18, Gof1AfosaoQuintusStation19, Gof1AfosaoQuintusStation20, Gof1Lequidi2Port, Gof1Lequidi2Landing, Gof1Lequidi2District, Gof1Lequidi2Reach, Gof1Lequidi2Harbor, Gof1Lequidi2Prime, Gof1Lequidi2Market, Gof1Lequidi2Heights, Gof1Lequidi2Station01, Gof1Lequidi2Station02, Gof1Lequidi2Station03, Gof1Lequidi2Station04, Gof1Lequidi2Station05, Gof1Lequidi2Station06, Gof1Lequidi2Station07, Gof1Lequidi2Station08, Gof1Lequidi2Station09, Gof1Lequidi2Station10, Gof1Lequidi2Station11, Gof1Lequidi2Station12, Gof1Lequidi2Station13, Gof1Lequidi2Station14, Gof1Lequidi2Station15, Gof1Lequidi2Station16, Gof1Lequidi2Station17, Gof1Lequidi2Station18, Gof1Lequidi2Station19, Gof1Lequidi2Station20, Gof1EfukuPort, Gof1EfukuLanding, Gof1EfukuDistrict, Gof1EfukuReach, Gof1EfukuHarbor, Gof1EfukuPrime, Gof1EfukuMarket, Gof1EfukuHeights, Gof1EfukuStation01, Gof1EfukuStation02, Gof1EfukuStation03, Gof1EfukuStation04, Gof1EfukuStation05, Gof1EfukuStation06, Gof1EfukuStation07, Gof1EfukuStation08, Gof1EfukuStation09, Gof1EfukuStation10, Gof1EfukuStation11, Gof1EfukuStation12, Gof1EfukuStation13, Gof1EfukuStation14, Gof1EfukuStation15, Gof1EfukuStation16, Gof1EfukuStation17, Gof1EfukuStation18, Gof1EfukuStation19, Gof1EfukuStation20, Gof1UpohaPort, Gof1UpohaLanding, Gof1UpohaDistrict, Gof1UpohaReach, Gof1UpohaHarbor, Gof1UpohaPrime, Gof1UpohaMarket, Gof1UpohaHeights, Gof1UpohaStation01, Gof1UpohaStation02, Gof1UpohaStation03, Gof1UpohaStation04, Gof1UpohaStation05, Gof1UpohaStation06, Gof1UpohaStation07, Gof1UpohaStation08, Gof1UpohaStation09, Gof1UpohaStation10, Gof1UpohaStation11, Gof1UpohaStation12, Gof1UpohaStation13, Gof1UpohaStation14, Gof1UpohaStation15, Gof1UpohaStation16, Gof1UpohaStation17, Gof1UpohaStation18, Gof1UpohaStation19, Gof1UpohaStation20, Gof1BoTeyVPort, Gof1BoTeyVLanding, Gof1BoTeyVDistrict, Gof1BoTeyVReach, Gof1BoTeyVHarbor, Gof1BoTeyVPrime, Gof1BoTeyVMarket, Gof1BoTeyVHeights, Gof1BoTeyVStation01, Gof1BoTeyVStation02, Gof1BoTeyVStation03, Gof1BoTeyVStation04, Gof1BoTeyVStation05, Gof1BoTeyVStation06, Gof1BoTeyVStation07, Gof1BoTeyVStation08, Gof1BoTeyVStation09, Gof1BoTeyVStation10, Gof1BoTeyVStation11, Gof1BoTeyVStation12, Gof1BoTeyVStation13, Gof1BoTeyVStation14, Gof1BoTeyVStation15, Gof1BoTeyVStation16, Gof1BoTeyVStation17, Gof1BoTeyVStation18, Gof1BoTeyVStation19, Gof1BoTeyVStation20, Gof1RuhisaPort, Gof1RuhisaLanding, Gof1RuhisaDistrict, Gof1RuhisaReach, Gof1RuhisaHarbor, Gof1RuhisaPrime, Gof1RuhisaMarket, Gof1RuhisaHeights, Gof1RuhisaStation01, Gof1RuhisaStation02, Gof1RuhisaStation03, Gof1RuhisaStation04, Gof1RuhisaStation05, Gof1RuhisaStation06, Gof1RuhisaStation07, Gof1RuhisaStation08, Gof1RuhisaStation09, Gof1RuhisaStation10, Gof1RuhisaStation11, Gof1RuhisaStation12, Gof1RuhisaStation13, Gof1RuhisaStation14, Gof1RuhisaStation15, Gof1RuhisaStation16, Gof1RuhisaStation17, Gof1RuhisaStation18, Gof1RuhisaStation19, Gof1RuhisaStation20, Gof1DanubePort, Gof1DanubeLanding, Gof1DanubeDistrict, Gof1DanubeReach, Gof1DanubeHarbor, Gof1DanubePrime, Gof1DanubeMarket, Gof1DanubeHeights, Gof1DanubeStation01, Gof1DanubeStation02, Gof1DanubeStation03, Gof1DanubeStation04, Gof1DanubeStation05, Gof1DanubeStation06, Gof1DanubeStation07, Gof1DanubeStation08, Gof1DanubeStation09, Gof1DanubeStation10, Gof1DanubeStation11, Gof1DanubeStation12, Gof1DanubeStation13, Gof1DanubeStation14, Gof1DanubeStation15, Gof1DanubeStation16, Gof1DanubeStation17, Gof1DanubeStation18, Gof1DanubeStation19, Gof1DanubeStation20, Gof1PlatonPort, Gof1PlatonLanding, Gof1PlatonDistrict, Gof1PlatonReach, Gof1PlatonHarbor, Gof1PlatonPrime, Gof1PlatonMarket, Gof1PlatonHeights, Gof1PlatonStation01, Gof1PlatonStation02, Gof1PlatonStation03, Gof1PlatonStation04, Gof1PlatonStation05, Gof1PlatonStation06, Gof1PlatonStation07, Gof1PlatonStation08, Gof1PlatonStation09, Gof1PlatonStation10, Gof1PlatonStation11, Gof1PlatonStation12, Gof1PlatonStation13, Gof1PlatonStation14, Gof1PlatonStation15, Gof1PlatonStation16, Gof1PlatonStation17, Gof1PlatonStation18, Gof1PlatonStation19, Gof1PlatonStation20, Gof1ErumSeaLambdaPort, Gof1ErumSeaLambdaLanding, Gof1ErumSeaLambdaDistrict, Gof1ErumSeaLambdaReach, Gof1ErumSeaLambdaHarbor, Gof1ErumSeaLambdaPrime, Gof1ErumSeaLambdaMarket, Gof1ErumSeaLambdaHeights, Gof1ErumSeaLambdaStation01, Gof1ErumSeaLambdaStation02, Gof1ErumSeaLambdaStation03, Gof1ErumSeaLambdaStation04, Gof1ErumSeaLambdaStation05, Gof1ErumSeaLambdaStation06, Gof1ErumSeaLambdaStation07, Gof1ErumSeaLambdaStation08, Gof1ErumSeaLambdaStation09, Gof1ErumSeaLambdaStation10, Gof1ErumSeaLambdaStation11, Gof1ErumSeaLambdaStation12, Gof1ErumSeaLambdaStation13, Gof1ErumSeaLambdaStation14, Gof1ErumSeaLambdaStation15, Gof1ErumSeaLambdaStation16, Gof1ErumSeaLambdaStation17, Gof1ErumSeaLambdaStation18, Gof1ErumSeaLambdaStation19, Gof1ErumSeaLambdaStation20, Gof1TrupPort, Gof1TrupLanding, Gof1TrupDistrict, Gof1TrupReach, Gof1TrupHarbor, Gof1TrupPrime, Gof1TrupMarket, Gof1TrupHeights, Gof1TrupStation01, Gof1TrupStation02, Gof1TrupStation03, Gof1TrupStation04, Gof1TrupStation05, Gof1TrupStation06, Gof1TrupStation07, Gof1TrupStation08, Gof1TrupStation09, Gof1TrupStation10, Gof1TrupStation11, Gof1TrupStation12, Gof1TrupStation13, Gof1TrupStation14, Gof1TrupStation15, Gof1TrupStation16, Gof1TrupStation17, Gof1TrupStation18, Gof1TrupStation19, Gof1TrupStation20, Gof1Agum9Port, Gof1Agum9Landing, Gof1Agum9District, Gof1Agum9Reach, Gof1Agum9Harbor, Gof1Agum9Prime, Gof1Agum9Market, Gof1Agum9Heights, Gof1Agum9Station01, Gof1Agum9Station02, Gof1Agum9Station03, Gof1Agum9Station04, Gof1Agum9Station05, Gof1Agum9Station06, Gof1Agum9Station07, Gof1Agum9Station08, Gof1Agum9Station09, Gof1Agum9Station10, Gof1Agum9Station11, Gof1Agum9Station12, Gof1Agum9Station13, Gof1Agum9Station14, Gof1Agum9Station15, Gof1Agum9Station16, Gof1Agum9Station17, Gof1Agum9Station18, Gof1Agum9Station19, Gof1Agum9Station20, Gof1LeriaPort, Gof1LeriaLanding, Gof1LeriaDistrict, Gof1LeriaReach, Gof1LeriaHarbor, Gof1LeriaPrime, Gof1LeriaMarket, Gof1LeriaHeights, Gof1LeriaStation01, Gof1LeriaStation02, Gof1LeriaStation03, Gof1LeriaStation04, Gof1LeriaStation05, Gof1LeriaStation06, Gof1LeriaStation07, Gof1LeriaStation08, Gof1LeriaStation09, Gof1LeriaStation10, Gof1LeriaStation11, Gof1LeriaStation12, Gof1LeriaStation13, Gof1LeriaStation14, Gof1LeriaStation15, Gof1LeriaStation16, Gof1LeriaStation17, Gof1LeriaStation18, Gof1LeriaStation19, Gof1LeriaStation20, Gof1MessinaPort, Gof1MessinaLanding, Gof1MessinaDistrict, Gof1MessinaReach, Gof1MessinaHarbor, Gof1MessinaPrime, Gof1MessinaMarket, Gof1MessinaHeights, Gof1MessinaStation01, Gof1MessinaStation02, Gof1MessinaStation03, Gof1MessinaStation04, Gof1MessinaStation05, Gof1MessinaStation06, Gof1MessinaStation07, Gof1MessinaStation08, Gof1MessinaStation09, Gof1MessinaStation10, Gof1MessinaStation11, Gof1MessinaStation12, Gof1MessinaStation13, Gof1MessinaStation14, Gof1MessinaStation15, Gof1MessinaStation16, Gof1MessinaStation17, Gof1MessinaStation18, Gof1MessinaStation19, Gof1MessinaStation20, Gof1BawQuioPort, Gof1BawQuioLanding, Gof1BawQuioDistrict, Gof1BawQuioReach, Gof1BawQuioHarbor, Gof1BawQuioPrime, Gof1BawQuioMarket, Gof1BawQuioHeights, Gof1BawQuioStation01, Gof1BawQuioStation02, Gof1BawQuioStation03, Gof1BawQuioStation04, Gof1BawQuioStation05, Gof1BawQuioStation06, Gof1BawQuioStation07, Gof1BawQuioStation08, Gof1BawQuioStation09, Gof1BawQuioStation10, Gof1BawQuioStation11, Gof1BawQuioStation12, Gof1BawQuioStation13, Gof1BawQuioStation14, Gof1BawQuioStation15, Gof1BawQuioStation16, Gof1BawQuioStation17, Gof1BawQuioStation18, Gof1BawQuioStation19, Gof1BawQuioStation20, Gof1RahuiPort, Gof1RahuiLanding, Gof1RahuiDistrict, Gof1RahuiReach, Gof1RahuiHarbor, Gof1RahuiPrime, Gof1RahuiMarket, Gof1RahuiHeights, Gof1RahuiStation01, Gof1RahuiStation02, Gof1RahuiStation03, Gof1RahuiStation04, Gof1RahuiStation05, Gof1RahuiStation06, Gof1RahuiStation07, Gof1RahuiStation08, Gof1RahuiStation09, Gof1RahuiStation10, Gof1RahuiStation11, Gof1RahuiStation12, Gof1RahuiStation13, Gof1RahuiStation14, Gof1RahuiStation15, Gof1RahuiStation16, Gof1RahuiStation17, Gof1RahuiStation18, Gof1RahuiStation19, Gof1RahuiStation20, Gof1AlexandriaPort, Gof1AlexandriaLanding, Gof1AlexandriaDistrict, Gof1AlexandriaReach, Gof1AlexandriaHarbor, Gof1AlexandriaPrime, Gof1AlexandriaMarket, Gof1AlexandriaHeights, Gof1AlexandriaStation01, Gof1AlexandriaStation02, Gof1AlexandriaStation03, Gof1AlexandriaStation04, Gof1AlexandriaStation05, Gof1AlexandriaStation06, Gof1AlexandriaStation07, Gof1AlexandriaStation08, Gof1AlexandriaStation09, Gof1AlexandriaStation10, Gof1AlexandriaStation11, Gof1AlexandriaStation12, Gof1AlexandriaStation13, Gof1AlexandriaStation14, Gof1AlexandriaStation15, Gof1AlexandriaStation16, Gof1AlexandriaStation17, Gof1AlexandriaStation18, Gof1AlexandriaStation19, Gof1AlexandriaStation20, Gof1ValkyriePort, Gof1ValkyrieLanding, Gof1ValkyrieDistrict, Gof1ValkyrieReach, Gof1ValkyrieHarbor, Gof1ValkyriePrime, Gof1ValkyrieMarket, Gof1ValkyrieHeights, Gof1ValkyrieStation01, Gof1ValkyrieStation02, Gof1ValkyrieStation03, Gof1ValkyrieStation04, Gof1ValkyrieStation05, Gof1ValkyrieStation06, Gof1ValkyrieStation07, Gof1ValkyrieStation08, Gof1ValkyrieStation09, Gof1ValkyrieStation10, Gof1ValkyrieStation11, Gof1ValkyrieStation12, Gof1ValkyrieStation13, Gof1ValkyrieStation14, Gof1ValkyrieStation15, Gof1ValkyrieStation16, Gof1ValkyrieStation17, Gof1ValkyrieStation18, Gof1ValkyrieStation19, Gof1ValkyrieStation20, Gof1EypXiPort, Gof1EypXiLanding, Gof1EypXiDistrict, Gof1EypXiReach, Gof1EypXiHarbor, Gof1EypXiPrime, Gof1EypXiMarket, Gof1EypXiHeights, Gof1EypXiStation01, Gof1EypXiStation02, Gof1EypXiStation03, Gof1EypXiStation04, Gof1EypXiStation05, Gof1EypXiStation06, Gof1EypXiStation07, Gof1EypXiStation08, Gof1EypXiStation09, Gof1EypXiStation10, Gof1EypXiStation11, Gof1EypXiStation12, Gof1EypXiStation13, Gof1EypXiStation14, Gof1EypXiStation15, Gof1EypXiStation16, Gof1EypXiStation17, Gof1EypXiStation18, Gof1EypXiStation19, Gof1EypXiStation20, Gof1KoXoEpsilonPort, Gof1KoXoEpsilonLanding, Gof1KoXoEpsilonDistrict, Gof1KoXoEpsilonReach, Gof1KoXoEpsilonHarbor, Gof1KoXoEpsilonPrime, Gof1KoXoEpsilonMarket, Gof1KoXoEpsilonHeights, Gof1KoXoEpsilonStation01, Gof1KoXoEpsilonStation02, Gof1KoXoEpsilonStation03, Gof1KoXoEpsilonStation04, Gof1KoXoEpsilonStation05, Gof1KoXoEpsilonStation06, Gof1KoXoEpsilonStation07, Gof1KoXoEpsilonStation08, Gof1KoXoEpsilonStation09, Gof1KoXoEpsilonStation10, Gof1KoXoEpsilonStation11, Gof1KoXoEpsilonStation12, Gof1KoXoEpsilonStation13, Gof1KoXoEpsilonStation14, Gof1KoXoEpsilonStation15, Gof1KoXoEpsilonStation16, Gof1KoXoEpsilonStation17, Gof1KoXoEpsilonStation18, Gof1KoXoEpsilonStation19, Gof1KoXoEpsilonStation20, Gof1Tetuo7Port, Gof1Tetuo7Landing, Gof1Tetuo7District, Gof1Tetuo7Reach, Gof1Tetuo7Harbor, Gof1Tetuo7Prime, Gof1Tetuo7Market, Gof1Tetuo7Heights, Gof1Tetuo7Station01, Gof1Tetuo7Station02, Gof1Tetuo7Station03, Gof1Tetuo7Station04, Gof1Tetuo7Station05, Gof1Tetuo7Station06, Gof1Tetuo7Station07, Gof1Tetuo7Station08, Gof1Tetuo7Station09, Gof1Tetuo7Station10, Gof1Tetuo7Station11, Gof1Tetuo7Station12, Gof1Tetuo7Station13, Gof1Tetuo7Station14, Gof1Tetuo7Station15, Gof1Tetuo7Station16, Gof1Tetuo7Station17, Gof1Tetuo7Station18, Gof1Tetuo7Station19, Gof1Tetuo7Station20, Gof1LuoyIvPort, Gof1LuoyIvLanding, Gof1LuoyIvDistrict, Gof1LuoyIvReach, Gof1LuoyIvHarbor, Gof1LuoyIvPrime, Gof1LuoyIvMarket, Gof1LuoyIvHeights, Gof1LuoyIvStation01, Gof1LuoyIvStation02, Gof1LuoyIvStation03, Gof1LuoyIvStation04, Gof1LuoyIvStation05, Gof1LuoyIvStation06, Gof1LuoyIvStation07, Gof1LuoyIvStation08, Gof1LuoyIvStation09, Gof1LuoyIvStation10, Gof1LuoyIvStation11, Gof1LuoyIvStation12, Gof1LuoyIvStation13, Gof1LuoyIvStation14, Gof1LuoyIvStation15, Gof1LuoyIvStation16, Gof1LuoyIvStation17, Gof1LuoyIvStation18, Gof1LuoyIvStation19, Gof1LuoyIvStation20, Gof1MekkaPort, Gof1MekkaLanding, Gof1MekkaDistrict, Gof1MekkaReach, Gof1MekkaHarbor, Gof1MekkaPrime, Gof1MekkaMarket, Gof1MekkaHeights, Gof1MekkaStation01, Gof1MekkaStation02, Gof1MekkaStation03, Gof1MekkaStation04, Gof1MekkaStation05, Gof1MekkaStation06, Gof1MekkaStation07, Gof1MekkaStation08, Gof1MekkaStation09, Gof1MekkaStation10, Gof1MekkaStation11, Gof1MekkaStation12, Gof1MekkaStation13, Gof1MekkaStation14, Gof1MekkaStation15, Gof1MekkaStation16, Gof1MekkaStation17, Gof1MekkaStation18, Gof1MekkaStation19, Gof1MekkaStation20, Gof1SaggitariusPort, Gof1SaggitariusLanding, Gof1SaggitariusDistrict, Gof1SaggitariusReach, Gof1SaggitariusHarbor, Gof1SaggitariusPrime, Gof1SaggitariusMarket, Gof1SaggitariusHeights, Gof1SaggitariusStation01, Gof1SaggitariusStation02, Gof1SaggitariusStation03, Gof1SaggitariusStation04, Gof1SaggitariusStation05, Gof1SaggitariusStation06, Gof1SaggitariusStation07, Gof1SaggitariusStation08, Gof1SaggitariusStation09, Gof1SaggitariusStation10, Gof1SaggitariusStation11, Gof1SaggitariusStation12, Gof1SaggitariusStation13, Gof1SaggitariusStation14, Gof1SaggitariusStation15, Gof1SaggitariusStation16, Gof1SaggitariusStation17, Gof1SaggitariusStation18, Gof1SaggitariusStation19, Gof1SaggitariusStation20, Gof1KoissPort, Gof1KoissLanding, Gof1KoissDistrict, Gof1KoissReach, Gof1KoissHarbor, Gof1KoissPrime, Gof1KoissMarket, Gof1KoissHeights, Gof1KoissStation01, Gof1KoissStation02, Gof1KoissStation03, Gof1KoissStation04, Gof1KoissStation05, Gof1KoissStation06, Gof1KoissStation07, Gof1KoissStation08, Gof1KoissStation09, Gof1KoissStation10, Gof1KoissStation11, Gof1KoissStation12, Gof1KoissStation13, Gof1KoissStation14, Gof1KoissStation15, Gof1KoissStation16, Gof1KoissStation17, Gof1KoissStation18, Gof1KoissStation19, Gof1KoissStation20, Gof1Figawa4Port, Gof1Figawa4Landing, Gof1Figawa4District, Gof1Figawa4Reach, Gof1Figawa4Harbor, Gof1Figawa4Prime, Gof1Figawa4Market, Gof1Figawa4Heights, Gof1Figawa4Station01, Gof1Figawa4Station02, Gof1Figawa4Station03, Gof1Figawa4Station04, Gof1Figawa4Station05, Gof1Figawa4Station06, Gof1Figawa4Station07, Gof1Figawa4Station08, Gof1Figawa4Station09, Gof1Figawa4Station10, Gof1Figawa4Station11, Gof1Figawa4Station12, Gof1Figawa4Station13, Gof1Figawa4Station14, Gof1Figawa4Station15, Gof1Figawa4Station16, Gof1Figawa4Station17, Gof1Figawa4Station18, Gof1Figawa4Station19, Gof1Figawa4Station20, Gof1OppayXPort, Gof1OppayXLanding, Gof1OppayXDistrict, Gof1OppayXReach, Gof1OppayXHarbor, Gof1OppayXPrime, Gof1OppayXMarket, Gof1OppayXHeights, Gof1OppayXStation01, Gof1OppayXStation02, Gof1OppayXStation03, Gof1OppayXStation04, Gof1OppayXStation05, Gof1OppayXStation06, Gof1OppayXStation07, Gof1OppayXStation08, Gof1OppayXStation09, Gof1OppayXStation10, Gof1OppayXStation11, Gof1OppayXStation12, Gof1OppayXStation13, Gof1OppayXStation14, Gof1OppayXStation15, Gof1OppayXStation16, Gof1OppayXStation17, Gof1OppayXStation18, Gof1OppayXStation19, Gof1OppayXStation20, Gof1NautilusPort, Gof1NautilusLanding, Gof1NautilusDistrict, Gof1NautilusReach, Gof1NautilusHarbor, Gof1NautilusPrime, Gof1NautilusMarket, Gof1NautilusHeights, Gof1NautilusStation01, Gof1NautilusStation02, Gof1NautilusStation03, Gof1NautilusStation04, Gof1NautilusStation05, Gof1NautilusStation06, Gof1NautilusStation07, Gof1NautilusStation08, Gof1NautilusStation09, Gof1NautilusStation10, Gof1NautilusStation11, Gof1NautilusStation12, Gof1NautilusStation13, Gof1NautilusStation14, Gof1NautilusStation15, Gof1NautilusStation16, Gof1NautilusStation17, Gof1NautilusStation18, Gof1NautilusStation19, Gof1NautilusStation20, Gof1NewChicagoPort, Gof1NewChicagoLanding, Gof1NewChicagoDistrict, Gof1NewChicagoReach, Gof1NewChicagoHarbor, Gof1NewChicagoPrime, Gof1NewChicagoMarket, Gof1NewChicagoHeights, Gof1NewChicagoStation01, Gof1NewChicagoStation02, Gof1NewChicagoStation03, Gof1NewChicagoStation04, Gof1NewChicagoStation05, Gof1NewChicagoStation06, Gof1NewChicagoStation07, Gof1NewChicagoStation08, Gof1NewChicagoStation09, Gof1NewChicagoStation10, Gof1NewChicagoStation11, Gof1NewChicagoStation12, Gof1NewChicagoStation13, Gof1NewChicagoStation14, Gof1NewChicagoStation15, Gof1NewChicagoStation16, Gof1NewChicagoStation17, Gof1NewChicagoStation18, Gof1NewChicagoStation19, Gof1NewChicagoStation20, Gof1Idufae6Port, Gof1Idufae6Landing, Gof1Idufae6District, Gof1Idufae6Reach, Gof1Idufae6Harbor, Gof1Idufae6Prime, Gof1Idufae6Market, Gof1Idufae6Heights, Gof1Idufae6Station01, Gof1Idufae6Station02, Gof1Idufae6Station03, Gof1Idufae6Station04, Gof1Idufae6Station05, Gof1Idufae6Station06, Gof1Idufae6Station07, Gof1Idufae6Station08, Gof1Idufae6Station09, Gof1Idufae6Station10, Gof1Idufae6Station11, Gof1Idufae6Station12, Gof1Idufae6Station13, Gof1Idufae6Station14, Gof1Idufae6Station15, Gof1Idufae6Station16, Gof1Idufae6Station17, Gof1Idufae6Station18, Gof1Idufae6Station19, Gof1Idufae6Station20, Gof1OtaruaOctavusPort, Gof1OtaruaOctavusLanding, Gof1OtaruaOctavusDistrict, Gof1OtaruaOctavusReach, Gof1OtaruaOctavusHarbor, Gof1OtaruaOctavusPrime, Gof1OtaruaOctavusMarket, Gof1OtaruaOctavusHeights, Gof1OtaruaOctavusStation01, Gof1OtaruaOctavusStation02, Gof1OtaruaOctavusStation03, Gof1OtaruaOctavusStation04, Gof1OtaruaOctavusStation05, Gof1OtaruaOctavusStation06, Gof1OtaruaOctavusStation07, Gof1OtaruaOctavusStation08, Gof1OtaruaOctavusStation09, Gof1OtaruaOctavusStation10, Gof1OtaruaOctavusStation11, Gof1OtaruaOctavusStation12, Gof1OtaruaOctavusStation13, Gof1OtaruaOctavusStation14, Gof1OtaruaOctavusStation15, Gof1OtaruaOctavusStation16, Gof1OtaruaOctavusStation17, Gof1OtaruaOctavusStation18, Gof1OtaruaOctavusStation19, Gof1OtaruaOctavusStation20, Gof1LordNelsonPort, Gof1LordNelsonLanding, Gof1LordNelsonDistrict, Gof1LordNelsonReach, Gof1LordNelsonHarbor, Gof1LordNelsonPrime, Gof1LordNelsonMarket, Gof1LordNelsonHeights, Gof1LordNelsonStation01, Gof1LordNelsonStation02, Gof1LordNelsonStation03, Gof1LordNelsonStation04, Gof1LordNelsonStation05, Gof1LordNelsonStation06, Gof1LordNelsonStation07, Gof1LordNelsonStation08, Gof1LordNelsonStation09, Gof1LordNelsonStation10, Gof1LordNelsonStation11, Gof1LordNelsonStation12, Gof1LordNelsonStation13, Gof1LordNelsonStation14, Gof1LordNelsonStation15, Gof1LordNelsonStation16, Gof1LordNelsonStation17, Gof1LordNelsonStation18, Gof1LordNelsonStation19, Gof1LordNelsonStation20, Gof1ZuxeGoPort, Gof1ZuxeGoLanding, Gof1ZuxeGoDistrict, Gof1ZuxeGoReach, Gof1ZuxeGoHarbor, Gof1ZuxeGoPrime, Gof1ZuxeGoMarket, Gof1ZuxeGoHeights, Gof1ZuxeGoStation01, Gof1ZuxeGoStation02, Gof1ZuxeGoStation03, Gof1ZuxeGoStation04, Gof1ZuxeGoStation05, Gof1ZuxeGoStation06, Gof1ZuxeGoStation07, Gof1ZuxeGoStation08, Gof1ZuxeGoStation09, Gof1ZuxeGoStation10, Gof1ZuxeGoStation11, Gof1ZuxeGoStation12, Gof1ZuxeGoStation13, Gof1ZuxeGoStation14, Gof1ZuxeGoStation15, Gof1ZuxeGoStation16, Gof1ZuxeGoStation17, Gof1ZuxeGoStation18, Gof1ZuxeGoStation19, Gof1ZuxeGoStation20, Gof1PertessPort, Gof1PertessLanding, Gof1PertessDistrict, Gof1PertessReach, Gof1PertessHarbor, Gof1PertessPrime, Gof1PertessMarket, Gof1PertessHeights, Gof1PertessStation01, Gof1PertessStation02, Gof1PertessStation03, Gof1PertessStation04, Gof1PertessStation05, Gof1PertessStation06, Gof1PertessStation07, Gof1PertessStation08, Gof1PertessStation09, Gof1PertessStation10, Gof1PertessStation11, Gof1PertessStation12, Gof1PertessStation13, Gof1PertessStation14, Gof1PertessStation15, Gof1PertessStation16, Gof1PertessStation17, Gof1PertessStation18, Gof1PertessStation19, Gof1PertessStation20, Gof1NessPort, Gof1NessLanding, Gof1NessDistrict, Gof1NessReach, Gof1NessHarbor, Gof1NessPrime, Gof1NessMarket, Gof1NessHeights, Gof1NessStation01, Gof1NessStation02, Gof1NessStation03, Gof1NessStation04, Gof1NessStation05, Gof1NessStation06, Gof1NessStation07, Gof1NessStation08, Gof1NessStation09, Gof1NessStation10, Gof1NessStation11, Gof1NessStation12, Gof1NessStation13, Gof1NessStation14, Gof1NessStation15, Gof1NessStation16, Gof1NessStation17, Gof1NessStation18, Gof1NessStation19, Gof1NessStation20, Gof1HazekaPort, Gof1HazekaLanding, Gof1HazekaDistrict, Gof1HazekaReach, Gof1HazekaHarbor, Gof1HazekaPrime, Gof1HazekaMarket, Gof1HazekaHeights, Gof1HazekaStation01, Gof1HazekaStation02, Gof1HazekaStation03, Gof1HazekaStation04, Gof1HazekaStation05, Gof1HazekaStation06, Gof1HazekaStation07, Gof1HazekaStation08, Gof1HazekaStation09, Gof1HazekaStation10, Gof1HazekaStation11, Gof1HazekaStation12, Gof1HazekaStation13, Gof1HazekaStation14, Gof1HazekaStation15, Gof1HazekaStation16, Gof1HazekaStation17, Gof1HazekaStation18, Gof1HazekaStation19, Gof1HazekaStation20, Gof1Tomabori6Port, Gof1Tomabori6Landing, Gof1Tomabori6District, Gof1Tomabori6Reach, Gof1Tomabori6Harbor, Gof1Tomabori6Prime, Gof1Tomabori6Market, Gof1Tomabori6Heights, Gof1Tomabori6Station01, Gof1Tomabori6Station02, Gof1Tomabori6Station03, Gof1Tomabori6Station04, Gof1Tomabori6Station05, Gof1Tomabori6Station06, Gof1Tomabori6Station07, Gof1Tomabori6Station08, Gof1Tomabori6Station09, Gof1Tomabori6Station10, Gof1Tomabori6Station11, Gof1Tomabori6Station12, Gof1Tomabori6Station13, Gof1Tomabori6Station14, Gof1Tomabori6Station15, Gof1Tomabori6Station16, Gof1Tomabori6Station17, Gof1Tomabori6Station18, Gof1Tomabori6Station19, Gof1Tomabori6Station20, Gof1KatarIvPort, Gof1KatarIvLanding, Gof1KatarIvDistrict, Gof1KatarIvReach, Gof1KatarIvHarbor, Gof1KatarIvPrime, Gof1KatarIvMarket, Gof1KatarIvHeights, Gof1KatarIvStation01, Gof1KatarIvStation02, Gof1KatarIvStation03, Gof1KatarIvStation04, Gof1KatarIvStation05, Gof1KatarIvStation06, Gof1KatarIvStation07, Gof1KatarIvStation08, Gof1KatarIvStation09, Gof1KatarIvStation10, Gof1KatarIvStation11, Gof1KatarIvStation12, Gof1KatarIvStation13, Gof1KatarIvStation14, Gof1KatarIvStation15, Gof1KatarIvStation16, Gof1KatarIvStation17, Gof1KatarIvStation18, Gof1KatarIvStation19, Gof1KatarIvStation20, Gof1UzerIxPort, Gof1UzerIxLanding, Gof1UzerIxDistrict, Gof1UzerIxReach, Gof1UzerIxHarbor, Gof1UzerIxPrime, Gof1UzerIxMarket, Gof1UzerIxHeights, Gof1UzerIxStation01, Gof1UzerIxStation02, Gof1UzerIxStation03, Gof1UzerIxStation04, Gof1UzerIxStation05, Gof1UzerIxStation06, Gof1UzerIxStation07, Gof1UzerIxStation08, Gof1UzerIxStation09, Gof1UzerIxStation10, Gof1UzerIxStation11, Gof1UzerIxStation12, Gof1UzerIxStation13, Gof1UzerIxStation14, Gof1UzerIxStation15, Gof1UzerIxStation16, Gof1UzerIxStation17, Gof1UzerIxStation18, Gof1UzerIxStation19, Gof1UzerIxStation20, Gof1VascoDaGamaPort, Gof1VascoDaGamaLanding, Gof1VascoDaGamaDistrict, Gof1VascoDaGamaReach, Gof1VascoDaGamaHarbor, Gof1VascoDaGamaPrime, Gof1VascoDaGamaMarket, Gof1VascoDaGamaHeights, Gof1VascoDaGamaStation01, Gof1VascoDaGamaStation02, Gof1VascoDaGamaStation03, Gof1VascoDaGamaStation04, Gof1VascoDaGamaStation05, Gof1VascoDaGamaStation06, Gof1VascoDaGamaStation07, Gof1VascoDaGamaStation08, Gof1VascoDaGamaStation09, Gof1VascoDaGamaStation10, Gof1VascoDaGamaStation11, Gof1VascoDaGamaStation12, Gof1VascoDaGamaStation13, Gof1VascoDaGamaStation14, Gof1VascoDaGamaStation15, Gof1VascoDaGamaStation16, Gof1VascoDaGamaStation17, Gof1VascoDaGamaStation18, Gof1VascoDaGamaStation19, Gof1VascoDaGamaStation20, Gof1IaryPort, Gof1IaryLanding, Gof1IaryDistrict, Gof1IaryReach, Gof1IaryHarbor, Gof1IaryPrime, Gof1IaryMarket, Gof1IaryHeights, Gof1IaryStation01, Gof1IaryStation02, Gof1IaryStation03, Gof1IaryStation04, Gof1IaryStation05, Gof1IaryStation06, Gof1IaryStation07, Gof1IaryStation08, Gof1IaryStation09, Gof1IaryStation10, Gof1IaryStation11, Gof1IaryStation12, Gof1IaryStation13, Gof1IaryStation14, Gof1IaryStation15, Gof1IaryStation16, Gof1IaryStation17, Gof1IaryStation18, Gof1IaryStation19, Gof1IaryStation20, Gof1OmariMuPort, Gof1OmariMuLanding, Gof1OmariMuDistrict, Gof1OmariMuReach, Gof1OmariMuHarbor, Gof1OmariMuPrime, Gof1OmariMuMarket, Gof1OmariMuHeights, Gof1OmariMuStation01, Gof1OmariMuStation02, Gof1OmariMuStation03, Gof1OmariMuStation04, Gof1OmariMuStation05, Gof1OmariMuStation06, Gof1OmariMuStation07, Gof1OmariMuStation08, Gof1OmariMuStation09, Gof1OmariMuStation10, Gof1OmariMuStation11, Gof1OmariMuStation12, Gof1OmariMuStation13, Gof1OmariMuStation14, Gof1OmariMuStation15, Gof1OmariMuStation16, Gof1OmariMuStation17, Gof1OmariMuStation18, Gof1OmariMuStation19, Gof1OmariMuStation20, Gof1KagoshimaPort, Gof1KagoshimaLanding, Gof1KagoshimaDistrict, Gof1KagoshimaReach, Gof1KagoshimaHarbor, Gof1KagoshimaPrime, Gof1KagoshimaMarket, Gof1KagoshimaHeights, Gof1KagoshimaStation01, Gof1KagoshimaStation02, Gof1KagoshimaStation03, Gof1KagoshimaStation04, Gof1KagoshimaStation05, Gof1KagoshimaStation06, Gof1KagoshimaStation07, Gof1KagoshimaStation08, Gof1KagoshimaStation09, Gof1KagoshimaStation10, Gof1KagoshimaStation11, Gof1KagoshimaStation12, Gof1KagoshimaStation13, Gof1KagoshimaStation14, Gof1KagoshimaStation15, Gof1KagoshimaStation16, Gof1KagoshimaStation17, Gof1KagoshimaStation18, Gof1KagoshimaStation19, Gof1KagoshimaStation20, Gof1IrotexoPort, Gof1IrotexoLanding, Gof1IrotexoDistrict, Gof1IrotexoReach, Gof1IrotexoHarbor, Gof1IrotexoPrime, Gof1IrotexoMarket, Gof1IrotexoHeights, Gof1IrotexoStation01, Gof1IrotexoStation02, Gof1IrotexoStation03, Gof1IrotexoStation04, Gof1IrotexoStation05, Gof1IrotexoStation06, Gof1IrotexoStation07, Gof1IrotexoStation08, Gof1IrotexoStation09, Gof1IrotexoStation10, Gof1IrotexoStation11, Gof1IrotexoStation12, Gof1IrotexoStation13, Gof1IrotexoStation14, Gof1IrotexoStation15, Gof1IrotexoStation16, Gof1IrotexoStation17, Gof1IrotexoStation18, Gof1IrotexoStation19, Gof1IrotexoStation20, Gof1PugeJoTertiusPort, Gof1PugeJoTertiusLanding, Gof1PugeJoTertiusDistrict, Gof1PugeJoTertiusReach, Gof1PugeJoTertiusHarbor, Gof1PugeJoTertiusPrime, Gof1PugeJoTertiusMarket, Gof1PugeJoTertiusHeights, Gof1PugeJoTertiusStation01, Gof1PugeJoTertiusStation02, Gof1PugeJoTertiusStation03, Gof1PugeJoTertiusStation04, Gof1PugeJoTertiusStation05, Gof1PugeJoTertiusStation06, Gof1PugeJoTertiusStation07, Gof1PugeJoTertiusStation08, Gof1PugeJoTertiusStation09, Gof1PugeJoTertiusStation10, Gof1PugeJoTertiusStation11, Gof1PugeJoTertiusStation12, Gof1PugeJoTertiusStation13, Gof1PugeJoTertiusStation14, Gof1PugeJoTertiusStation15, Gof1PugeJoTertiusStation16, Gof1PugeJoTertiusStation17, Gof1PugeJoTertiusStation18, Gof1PugeJoTertiusStation19, Gof1PugeJoTertiusStation20, Gof1AudoaruViiPort, Gof1AudoaruViiLanding, Gof1AudoaruViiDistrict, Gof1AudoaruViiReach, Gof1AudoaruViiHarbor, Gof1AudoaruViiPrime, Gof1AudoaruViiMarket, Gof1AudoaruViiHeights, Gof1AudoaruViiStation01, Gof1AudoaruViiStation02, Gof1AudoaruViiStation03, Gof1AudoaruViiStation04, Gof1AudoaruViiStation05, Gof1AudoaruViiStation06, Gof1AudoaruViiStation07, Gof1AudoaruViiStation08, Gof1AudoaruViiStation09, Gof1AudoaruViiStation10, Gof1AudoaruViiStation11, Gof1AudoaruViiStation12, Gof1AudoaruViiStation13, Gof1AudoaruViiStation14, Gof1AudoaruViiStation15, Gof1AudoaruViiStation16, Gof1AudoaruViiStation17, Gof1AudoaruViiStation18, Gof1AudoaruViiStation19, Gof1AudoaruViiStation20, Gof1PortRoyalPort, Gof1PortRoyalLanding, Gof1PortRoyalDistrict, Gof1PortRoyalReach, Gof1PortRoyalHarbor, Gof1PortRoyalPrime, Gof1PortRoyalMarket, Gof1PortRoyalHeights, Gof1PortRoyalStation01, Gof1PortRoyalStation02, Gof1PortRoyalStation03, Gof1PortRoyalStation04, Gof1PortRoyalStation05, Gof1PortRoyalStation06, Gof1PortRoyalStation07, Gof1PortRoyalStation08, Gof1PortRoyalStation09, Gof1PortRoyalStation10, Gof1PortRoyalStation11, Gof1PortRoyalStation12, Gof1PortRoyalStation13, Gof1PortRoyalStation14, Gof1PortRoyalStation15, Gof1PortRoyalStation16, Gof1PortRoyalStation17, Gof1PortRoyalStation18, Gof1PortRoyalStation19, Gof1PortRoyalStation20, Gof1PolpuRikPort, Gof1PolpuRikLanding, Gof1PolpuRikDistrict, Gof1PolpuRikReach, Gof1PolpuRikHarbor, Gof1PolpuRikPrime, Gof1PolpuRikMarket, Gof1PolpuRikHeights, Gof1PolpuRikStation01, Gof1PolpuRikStation02, Gof1PolpuRikStation03, Gof1PolpuRikStation04, Gof1PolpuRikStation05, Gof1PolpuRikStation06, Gof1PolpuRikStation07, Gof1PolpuRikStation08, Gof1PolpuRikStation09, Gof1PolpuRikStation10, Gof1PolpuRikStation11, Gof1PolpuRikStation12, Gof1PolpuRikStation13, Gof1PolpuRikStation14, Gof1PolpuRikStation15, Gof1PolpuRikStation16, Gof1PolpuRikStation17, Gof1PolpuRikStation18, Gof1PolpuRikStation19, Gof1PolpuRikStation20, Gof1ItnouPort, Gof1ItnouLanding, Gof1ItnouDistrict, Gof1ItnouReach, Gof1ItnouHarbor, Gof1ItnouPrime, Gof1ItnouMarket, Gof1ItnouHeights, Gof1ItnouStation01, Gof1ItnouStation02, Gof1ItnouStation03, Gof1ItnouStation04, Gof1ItnouStation05, Gof1ItnouStation06, Gof1ItnouStation07, Gof1ItnouStation08, Gof1ItnouStation09, Gof1ItnouStation10, Gof1ItnouStation11, Gof1ItnouStation12, Gof1ItnouStation13, Gof1ItnouStation14, Gof1ItnouStation15, Gof1ItnouStation16, Gof1ItnouStation17, Gof1ItnouStation18, Gof1ItnouStation19, Gof1ItnouStation20, Gof1ByacPort, Gof1ByacLanding, Gof1ByacDistrict, Gof1ByacReach, Gof1ByacHarbor, Gof1ByacPrime, Gof1ByacMarket, Gof1ByacHeights, Gof1ByacStation01, Gof1ByacStation02, Gof1ByacStation03, Gof1ByacStation04, Gof1ByacStation05, Gof1ByacStation06, Gof1ByacStation07, Gof1ByacStation08, Gof1ByacStation09, Gof1ByacStation10, Gof1ByacStation11, Gof1ByacStation12, Gof1ByacStation13, Gof1ByacStation14, Gof1ByacStation15, Gof1ByacStation16, Gof1ByacStation17, Gof1ByacStation18, Gof1ByacStation19, Gof1ByacStation20, Gof1UsohaNonusPort, Gof1UsohaNonusLanding, Gof1UsohaNonusDistrict, Gof1UsohaNonusReach, Gof1UsohaNonusHarbor, Gof1UsohaNonusPrime, Gof1UsohaNonusMarket, Gof1UsohaNonusHeights, Gof1UsohaNonusStation01, Gof1UsohaNonusStation02, Gof1UsohaNonusStation03, Gof1UsohaNonusStation04, Gof1UsohaNonusStation05, Gof1UsohaNonusStation06, Gof1UsohaNonusStation07, Gof1UsohaNonusStation08, Gof1UsohaNonusStation09, Gof1UsohaNonusStation10, Gof1UsohaNonusStation11, Gof1UsohaNonusStation12, Gof1UsohaNonusStation13, Gof1UsohaNonusStation14, Gof1UsohaNonusStation15, Gof1UsohaNonusStation16, Gof1UsohaNonusStation17, Gof1UsohaNonusStation18, Gof1UsohaNonusStation19, Gof1UsohaNonusStation20, Gof1MajestyPort, Gof1MajestyLanding, Gof1MajestyDistrict, Gof1MajestyReach, Gof1MajestyHarbor, Gof1MajestyPrime, Gof1MajestyMarket, Gof1MajestyHeights, Gof1MajestyStation01, Gof1MajestyStation02, Gof1MajestyStation03, Gof1MajestyStation04, Gof1MajestyStation05, Gof1MajestyStation06, Gof1MajestyStation07, Gof1MajestyStation08, Gof1MajestyStation09, Gof1MajestyStation10, Gof1MajestyStation11, Gof1MajestyStation12, Gof1MajestyStation13, Gof1MajestyStation14, Gof1MajestyStation15, Gof1MajestyStation16, Gof1MajestyStation17, Gof1MajestyStation18, Gof1MajestyStation19, Gof1MajestyStation20, Gof1JokXorPort, Gof1JokXorLanding, Gof1JokXorDistrict, Gof1JokXorReach, Gof1JokXorHarbor, Gof1JokXorPrime, Gof1JokXorMarket, Gof1JokXorHeights, Gof1JokXorStation01, Gof1JokXorStation02, Gof1JokXorStation03, Gof1JokXorStation04, Gof1JokXorStation05, Gof1JokXorStation06, Gof1JokXorStation07, Gof1JokXorStation08, Gof1JokXorStation09, Gof1JokXorStation10, Gof1JokXorStation11, Gof1JokXorStation12, Gof1JokXorStation13, Gof1JokXorStation14, Gof1JokXorStation15, Gof1JokXorStation16, Gof1JokXorStation17, Gof1JokXorStation18, Gof1JokXorStation19, Gof1JokXorStation20, Gof1KaxoIiPort, Gof1KaxoIiLanding, Gof1KaxoIiDistrict, Gof1KaxoIiReach, Gof1KaxoIiHarbor, Gof1KaxoIiPrime, Gof1KaxoIiMarket, Gof1KaxoIiHeights, Gof1KaxoIiStation01, Gof1KaxoIiStation02, Gof1KaxoIiStation03, Gof1KaxoIiStation04, Gof1KaxoIiStation05, Gof1KaxoIiStation06, Gof1KaxoIiStation07, Gof1KaxoIiStation08, Gof1KaxoIiStation09, Gof1KaxoIiStation10, Gof1KaxoIiStation11, Gof1KaxoIiStation12, Gof1KaxoIiStation13, Gof1KaxoIiStation14, Gof1KaxoIiStation15, Gof1KaxoIiStation16, Gof1KaxoIiStation17, Gof1KaxoIiStation18, Gof1KaxoIiStation19, Gof1KaxoIiStation20, Gof1UanuaquoPort, Gof1UanuaquoLanding, Gof1UanuaquoDistrict, Gof1UanuaquoReach, Gof1UanuaquoHarbor, Gof1UanuaquoPrime, Gof1UanuaquoMarket, Gof1UanuaquoHeights, Gof1UanuaquoStation01, Gof1UanuaquoStation02, Gof1UanuaquoStation03, Gof1UanuaquoStation04, Gof1UanuaquoStation05, Gof1UanuaquoStation06, Gof1UanuaquoStation07, Gof1UanuaquoStation08, Gof1UanuaquoStation09, Gof1UanuaquoStation10, Gof1UanuaquoStation11, Gof1UanuaquoStation12, Gof1UanuaquoStation13, Gof1UanuaquoStation14, Gof1UanuaquoStation15, Gof1UanuaquoStation16, Gof1UanuaquoStation17, Gof1UanuaquoStation18, Gof1UanuaquoStation19, Gof1UanuaquoStation20, Gof1CehLibSextusPort, Gof1CehLibSextusLanding, Gof1CehLibSextusDistrict, Gof1CehLibSextusReach, Gof1CehLibSextusHarbor, Gof1CehLibSextusPrime, Gof1CehLibSextusMarket, Gof1CehLibSextusHeights, Gof1CehLibSextusStation01, Gof1CehLibSextusStation02, Gof1CehLibSextusStation03, Gof1CehLibSextusStation04, Gof1CehLibSextusStation05, Gof1CehLibSextusStation06, Gof1CehLibSextusStation07, Gof1CehLibSextusStation08, Gof1CehLibSextusStation09, Gof1CehLibSextusStation10, Gof1CehLibSextusStation11, Gof1CehLibSextusStation12, Gof1CehLibSextusStation13, Gof1CehLibSextusStation14, Gof1CehLibSextusStation15, Gof1CehLibSextusStation16, Gof1CehLibSextusStation17, Gof1CehLibSextusStation18, Gof1CehLibSextusStation19, Gof1CehLibSextusStation20, Gof1MurnmulPlanet1Port, Gof1MurnmulPlanet1Landing, Gof1MurnmulPlanet1District, Gof1MurnmulPlanet1Reach, Gof1MurnmulPlanet1Harbor, Gof1MurnmulPlanet1Prime, Gof1MurnmulPlanet1Market, Gof1MurnmulPlanet1Heights, Gof1MurnmulPlanet1Station01, Gof1MurnmulPlanet1Station02, Gof1MurnmulPlanet1Station03, Gof1MurnmulPlanet1Station04, Gof1MurnmulPlanet1Station05, Gof1MurnmulPlanet1Station06, Gof1MurnmulPlanet1Station07, Gof1MurnmulPlanet1Station08, Gof1MurnmulPlanet1Station09, Gof1MurnmulPlanet1Station10, Gof1MurnmulPlanet1Station11, Gof1MurnmulPlanet1Station12, Gof1MurnmulPlanet1Station13, Gof1MurnmulPlanet1Station14, Gof1MurnmulPlanet1Station15, Gof1MurnmulPlanet1Station16, Gof1MurnmulPlanet1Station17, Gof1MurnmulPlanet1Station18, Gof1MurnmulPlanet1Station19, Gof1MurnmulPlanet1Station20, Gof1MurnmulPlanet2Port, Gof1MurnmulPlanet2Landing, Gof1MurnmulPlanet2District, Gof1MurnmulPlanet2Reach, Gof1MurnmulPlanet2Harbor, Gof1MurnmulPlanet2Prime, Gof1MurnmulPlanet2Market, Gof1MurnmulPlanet2Heights, Gof1MurnmulPlanet2Station01, Gof1MurnmulPlanet2Station02, Gof1MurnmulPlanet2Station03, Gof1MurnmulPlanet2Station04, Gof1MurnmulPlanet2Station05, Gof1MurnmulPlanet2Station06, Gof1MurnmulPlanet2Station07, Gof1MurnmulPlanet2Station08, Gof1MurnmulPlanet2Station09, Gof1MurnmulPlanet2Station10, Gof1MurnmulPlanet2Station11, Gof1MurnmulPlanet2Station12, Gof1MurnmulPlanet2Station13, Gof1MurnmulPlanet2Station14, Gof1MurnmulPlanet2Station15, Gof1MurnmulPlanet2Station16, Gof1MurnmulPlanet2Station17, Gof1MurnmulPlanet2Station18, Gof1MurnmulPlanet2Station19, Gof1MurnmulPlanet2Station20, Gof1MurnmulPlanet3Port, Gof1MurnmulPlanet3Landing, Gof1MurnmulPlanet3District, Gof1MurnmulPlanet3Reach, Gof1MurnmulPlanet3Harbor, Gof1MurnmulPlanet3Prime, Gof1MurnmulPlanet3Market, Gof1MurnmulPlanet3Heights, Gof1MurnmulPlanet3Station01, Gof1MurnmulPlanet3Station02, Gof1MurnmulPlanet3Station03, Gof1MurnmulPlanet3Station04, Gof1MurnmulPlanet3Station05, Gof1MurnmulPlanet3Station06, Gof1MurnmulPlanet3Station07, Gof1MurnmulPlanet3Station08, Gof1MurnmulPlanet3Station09, Gof1MurnmulPlanet3Station10, Gof1MurnmulPlanet3Station11, Gof1MurnmulPlanet3Station12, Gof1MurnmulPlanet3Station13, Gof1MurnmulPlanet3Station14, Gof1MurnmulPlanet3Station15, Gof1MurnmulPlanet3Station16, Gof1MurnmulPlanet3Station17, Gof1MurnmulPlanet3Station18, Gof1MurnmulPlanet3Station19, Gof1MurnmulPlanet3Station20, Gof1MurnmulPlanet4Port, Gof1MurnmulPlanet4Landing, Gof1MurnmulPlanet4District, Gof1MurnmulPlanet4Reach, Gof1MurnmulPlanet4Harbor, Gof1MurnmulPlanet4Prime, Gof1MurnmulPlanet4Market, Gof1MurnmulPlanet4Heights, Gof1MurnmulPlanet4Station01, Gof1MurnmulPlanet4Station02, Gof1MurnmulPlanet4Station03, Gof1MurnmulPlanet4Station04, Gof1MurnmulPlanet4Station05, Gof1MurnmulPlanet4Station06, Gof1MurnmulPlanet4Station07, Gof1MurnmulPlanet4Station08, Gof1MurnmulPlanet4Station09, Gof1MurnmulPlanet4Station10, Gof1MurnmulPlanet4Station11, Gof1MurnmulPlanet4Station12, Gof1MurnmulPlanet4Station13, Gof1MurnmulPlanet4Station14, Gof1MurnmulPlanet4Station15, Gof1MurnmulPlanet4Station16, Gof1MurnmulPlanet4Station17, Gof1MurnmulPlanet4Station18, Gof1MurnmulPlanet4Station19, Gof1MurnmulPlanet4Station20, Gof1KutoquialPlanet1Port, Gof1KutoquialPlanet1Landing, Gof1KutoquialPlanet1District, Gof1KutoquialPlanet1Reach, Gof1KutoquialPlanet1Harbor, Gof1KutoquialPlanet1Prime, Gof1KutoquialPlanet1Market, Gof1KutoquialPlanet1Heights, Gof1KutoquialPlanet1Station01, Gof1KutoquialPlanet1Station02, Gof1KutoquialPlanet1Station03, Gof1KutoquialPlanet1Station04, Gof1KutoquialPlanet1Station05, Gof1KutoquialPlanet1Station06, Gof1KutoquialPlanet1Station07, Gof1KutoquialPlanet1Station08, Gof1KutoquialPlanet1Station09, Gof1KutoquialPlanet1Station10, Gof1KutoquialPlanet1Station11, Gof1KutoquialPlanet1Station12, Gof1KutoquialPlanet1Station13, Gof1KutoquialPlanet1Station14, Gof1KutoquialPlanet1Station15, Gof1KutoquialPlanet1Station16, Gof1KutoquialPlanet1Station17, Gof1KutoquialPlanet1Station18, Gof1KutoquialPlanet1Station19, Gof1KutoquialPlanet1Station20, Gof1KutoquialPlanet2Port, Gof1KutoquialPlanet2Landing, Gof1KutoquialPlanet2District, Gof1KutoquialPlanet2Reach, Gof1KutoquialPlanet2Harbor, Gof1KutoquialPlanet2Prime, Gof1KutoquialPlanet2Market, Gof1KutoquialPlanet2Heights, Gof1KutoquialPlanet2Station01, Gof1KutoquialPlanet2Station02, Gof1KutoquialPlanet2Station03, Gof1KutoquialPlanet2Station04, Gof1KutoquialPlanet2Station05, Gof1KutoquialPlanet2Station06, Gof1KutoquialPlanet2Station07, Gof1KutoquialPlanet2Station08, Gof1KutoquialPlanet2Station09, Gof1KutoquialPlanet2Station10, Gof1KutoquialPlanet2Station11, Gof1KutoquialPlanet2Station12, Gof1KutoquialPlanet2Station13, Gof1KutoquialPlanet2Station14, Gof1KutoquialPlanet2Station15, Gof1KutoquialPlanet2Station16, Gof1KutoquialPlanet2Station17, Gof1KutoquialPlanet2Station18, Gof1KutoquialPlanet2Station19, Gof1KutoquialPlanet2Station20, Gof1HeliosPlanet1Port, Gof1HeliosPlanet1Landing, Gof1HeliosPlanet1District, Gof1HeliosPlanet1Reach, Gof1HeliosPlanet1Harbor, Gof1HeliosPlanet1Prime, Gof1HeliosPlanet1Market, Gof1HeliosPlanet1Heights, Gof1HeliosPlanet1Station01, Gof1HeliosPlanet1Station02, Gof1HeliosPlanet1Station03, Gof1HeliosPlanet1Station04, Gof1HeliosPlanet1Station05, Gof1HeliosPlanet1Station06, Gof1HeliosPlanet1Station07, Gof1HeliosPlanet1Station08, Gof1HeliosPlanet1Station09, Gof1HeliosPlanet1Station10, Gof1HeliosPlanet1Station11, Gof1HeliosPlanet1Station12, Gof1HeliosPlanet1Station13, Gof1HeliosPlanet1Station14, Gof1HeliosPlanet1Station15, Gof1HeliosPlanet1Station16, Gof1HeliosPlanet1Station17, Gof1HeliosPlanet1Station18, Gof1HeliosPlanet1Station19, Gof1HeliosPlanet1Station20, Gof1HeliosPlanet2Port, Gof1HeliosPlanet2Landing, Gof1HeliosPlanet2District, Gof1HeliosPlanet2Reach, Gof1HeliosPlanet2Harbor, Gof1HeliosPlanet2Prime, Gof1HeliosPlanet2Market, Gof1HeliosPlanet2Heights, Gof1HeliosPlanet2Station01, Gof1HeliosPlanet2Station02, Gof1HeliosPlanet2Station03, Gof1HeliosPlanet2Station04, Gof1HeliosPlanet2Station05, Gof1HeliosPlanet2Station06, Gof1HeliosPlanet2Station07, Gof1HeliosPlanet2Station08, Gof1HeliosPlanet2Station09, Gof1HeliosPlanet2Station10, Gof1HeliosPlanet2Station11, Gof1HeliosPlanet2Station12, Gof1HeliosPlanet2Station13, Gof1HeliosPlanet2Station14, Gof1HeliosPlanet2Station15, Gof1HeliosPlanet2Station16, Gof1HeliosPlanet2Station17, Gof1HeliosPlanet2Station18, Gof1HeliosPlanet2Station19, Gof1HeliosPlanet2Station20, Gof1HeliosPlanet3Port, Gof1HeliosPlanet3Landing, Gof1HeliosPlanet3District, Gof1HeliosPlanet3Reach, Gof1HeliosPlanet3Harbor, Gof1HeliosPlanet3Prime, Gof1HeliosPlanet3Market, Gof1HeliosPlanet3Heights, Gof1HeliosPlanet3Station01, Gof1HeliosPlanet3Station02, Gof1HeliosPlanet3Station03, Gof1HeliosPlanet3Station04, Gof1HeliosPlanet3Station05, Gof1HeliosPlanet3Station06, Gof1HeliosPlanet3Station07, Gof1HeliosPlanet3Station08, Gof1HeliosPlanet3Station09, Gof1HeliosPlanet3Station10, Gof1HeliosPlanet3Station11, Gof1HeliosPlanet3Station12, Gof1HeliosPlanet3Station13, Gof1HeliosPlanet3Station14, Gof1HeliosPlanet3Station15, Gof1HeliosPlanet3Station16, Gof1HeliosPlanet3Station17, Gof1HeliosPlanet3Station18, Gof1HeliosPlanet3Station19, Gof1HeliosPlanet3Station20, Gof1NoleralaPlanet1Port, Gof1NoleralaPlanet1Landing, Gof1NoleralaPlanet1District, Gof1NoleralaPlanet1Reach, Gof1NoleralaPlanet1Harbor, Gof1NoleralaPlanet1Prime, Gof1NoleralaPlanet1Market, Gof1NoleralaPlanet1Heights, Gof1NoleralaPlanet1Station01, Gof1NoleralaPlanet1Station02, Gof1NoleralaPlanet1Station03, Gof1NoleralaPlanet1Station04, Gof1NoleralaPlanet1Station05, Gof1NoleralaPlanet1Station06, Gof1NoleralaPlanet1Station07, Gof1NoleralaPlanet1Station08, Gof1NoleralaPlanet1Station09, Gof1NoleralaPlanet1Station10, Gof1NoleralaPlanet1Station11, Gof1NoleralaPlanet1Station12, Gof1NoleralaPlanet1Station13, Gof1NoleralaPlanet1Station14, Gof1NoleralaPlanet1Station15, Gof1NoleralaPlanet1Station16, Gof1NoleralaPlanet1Station17, Gof1NoleralaPlanet1Station18, Gof1NoleralaPlanet1Station19, Gof1NoleralaPlanet1Station20, Gof1NoleralaPlanet2Port, Gof1NoleralaPlanet2Landing, Gof1NoleralaPlanet2District, Gof1NoleralaPlanet2Reach, Gof1NoleralaPlanet2Harbor, Gof1NoleralaPlanet2Prime, Gof1NoleralaPlanet2Market, Gof1NoleralaPlanet2Heights, Gof1NoleralaPlanet2Station01, Gof1NoleralaPlanet2Station02, Gof1NoleralaPlanet2Station03, Gof1NoleralaPlanet2Station04, Gof1NoleralaPlanet2Station05, Gof1NoleralaPlanet2Station06, Gof1NoleralaPlanet2Station07, Gof1NoleralaPlanet2Station08, Gof1NoleralaPlanet2Station09, Gof1NoleralaPlanet2Station10, Gof1NoleralaPlanet2Station11, Gof1NoleralaPlanet2Station12, Gof1NoleralaPlanet2Station13, Gof1NoleralaPlanet2Station14, Gof1NoleralaPlanet2Station15, Gof1NoleralaPlanet2Station16, Gof1NoleralaPlanet2Station17, Gof1NoleralaPlanet2Station18, Gof1NoleralaPlanet2Station19, Gof1NoleralaPlanet2Station20, Gof1NoleralaPlanet3Port, Gof1NoleralaPlanet3Landing, Gof1NoleralaPlanet3District, Gof1NoleralaPlanet3Reach, Gof1NoleralaPlanet3Harbor, Gof1NoleralaPlanet3Prime, Gof1NoleralaPlanet3Market, Gof1NoleralaPlanet3Heights, Gof1NoleralaPlanet3Station01, Gof1NoleralaPlanet3Station02, Gof1NoleralaPlanet3Station03, Gof1NoleralaPlanet3Station04, Gof1NoleralaPlanet3Station05, Gof1NoleralaPlanet3Station06, Gof1NoleralaPlanet3Station07, Gof1NoleralaPlanet3Station08, Gof1NoleralaPlanet3Station09, Gof1NoleralaPlanet3Station10, Gof1NoleralaPlanet3Station11, Gof1NoleralaPlanet3Station12, Gof1NoleralaPlanet3Station13, Gof1NoleralaPlanet3Station14, Gof1NoleralaPlanet3Station15, Gof1NoleralaPlanet3Station16, Gof1NoleralaPlanet3Station17, Gof1NoleralaPlanet3Station18, Gof1NoleralaPlanet3Station19, Gof1NoleralaPlanet3Station20, Gof1CookPlanet1Port, Gof1CookPlanet1Landing, Gof1CookPlanet1District, Gof1CookPlanet1Reach, Gof1CookPlanet1Harbor, Gof1CookPlanet1Prime, Gof1CookPlanet1Market, Gof1CookPlanet1Heights, Gof1CookPlanet1Station01, Gof1CookPlanet1Station02, Gof1CookPlanet1Station03, Gof1CookPlanet1Station04, Gof1CookPlanet1Station05, Gof1CookPlanet1Station06, Gof1CookPlanet1Station07, Gof1CookPlanet1Station08, Gof1CookPlanet1Station09, Gof1CookPlanet1Station10, Gof1CookPlanet1Station11, Gof1CookPlanet1Station12, Gof1CookPlanet1Station13, Gof1CookPlanet1Station14, Gof1CookPlanet1Station15, Gof1CookPlanet1Station16, Gof1CookPlanet1Station17, Gof1CookPlanet1Station18, Gof1CookPlanet1Station19, Gof1CookPlanet1Station20, Gof1CookPlanet2Port, Gof1CookPlanet2Landing, Gof1CookPlanet2District, Gof1CookPlanet2Reach, Gof1CookPlanet2Harbor, Gof1CookPlanet2Prime, Gof1CookPlanet2Market, Gof1CookPlanet2Heights, Gof1CookPlanet2Station01, Gof1CookPlanet2Station02, Gof1CookPlanet2Station03, Gof1CookPlanet2Station04, Gof1CookPlanet2Station05, Gof1CookPlanet2Station06, Gof1CookPlanet2Station07, Gof1CookPlanet2Station08, Gof1CookPlanet2Station09, Gof1CookPlanet2Station10, Gof1CookPlanet2Station11, Gof1CookPlanet2Station12, Gof1CookPlanet2Station13, Gof1CookPlanet2Station14, Gof1CookPlanet2Station15, Gof1CookPlanet2Station16, Gof1CookPlanet2Station17, Gof1CookPlanet2Station18, Gof1CookPlanet2Station19, Gof1CookPlanet2Station20, Gof1CookPlanet3Port, Gof1CookPlanet3Landing, Gof1CookPlanet3District, Gof1CookPlanet3Reach, Gof1CookPlanet3Harbor, Gof1CookPlanet3Prime, Gof1CookPlanet3Market, Gof1CookPlanet3Heights, Gof1CookPlanet3Station01, Gof1CookPlanet3Station02, Gof1CookPlanet3Station03, Gof1CookPlanet3Station04, Gof1CookPlanet3Station05, Gof1CookPlanet3Station06, Gof1CookPlanet3Station07, Gof1CookPlanet3Station08, Gof1CookPlanet3Station09, Gof1CookPlanet3Station10, Gof1CookPlanet3Station11, Gof1CookPlanet3Station12, Gof1CookPlanet3Station13, Gof1CookPlanet3Station14, Gof1CookPlanet3Station15, Gof1CookPlanet3Station16, Gof1CookPlanet3Station17, Gof1CookPlanet3Station18, Gof1CookPlanet3Station19, Gof1CookPlanet3Station20, Gof1CookPlanet4Port, Gof1CookPlanet4Landing, Gof1CookPlanet4District, Gof1CookPlanet4Reach, Gof1CookPlanet4Harbor, Gof1CookPlanet4Prime, Gof1CookPlanet4Market, Gof1CookPlanet4Heights, Gof1CookPlanet4Station01, Gof1CookPlanet4Station02, Gof1CookPlanet4Station03, Gof1CookPlanet4Station04, Gof1CookPlanet4Station05, Gof1CookPlanet4Station06, Gof1CookPlanet4Station07, Gof1CookPlanet4Station08, Gof1CookPlanet4Station09, Gof1CookPlanet4Station10, Gof1CookPlanet4Station11, Gof1CookPlanet4Station12, Gof1CookPlanet4Station13, Gof1CookPlanet4Station14, Gof1CookPlanet4Station15, Gof1CookPlanet4Station16, Gof1CookPlanet4Station17, Gof1CookPlanet4Station18, Gof1CookPlanet4Station19, Gof1CookPlanet4Station20, Gof1UnkoPlanet1Port, Gof1UnkoPlanet1Landing, Gof1UnkoPlanet1District, Gof1UnkoPlanet1Reach, Gof1UnkoPlanet1Harbor, Gof1UnkoPlanet1Prime, Gof1UnkoPlanet1Market, Gof1UnkoPlanet1Heights, Gof1UnkoPlanet1Station01, Gof1UnkoPlanet1Station02, Gof1UnkoPlanet1Station03, Gof1UnkoPlanet1Station04, Gof1UnkoPlanet1Station05, Gof1UnkoPlanet1Station06, Gof1UnkoPlanet1Station07, Gof1UnkoPlanet1Station08, Gof1UnkoPlanet1Station09, Gof1UnkoPlanet1Station10, Gof1UnkoPlanet1Station11, Gof1UnkoPlanet1Station12, Gof1UnkoPlanet1Station13, Gof1UnkoPlanet1Station14, Gof1UnkoPlanet1Station15, Gof1UnkoPlanet1Station16, Gof1UnkoPlanet1Station17, Gof1UnkoPlanet1Station18, Gof1UnkoPlanet1Station19, Gof1UnkoPlanet1Station20, Gof1UnkoPlanet2Port, Gof1UnkoPlanet2Landing, Gof1UnkoPlanet2District, Gof1UnkoPlanet2Reach, Gof1UnkoPlanet2Harbor, Gof1UnkoPlanet2Prime, Gof1UnkoPlanet2Market, Gof1UnkoPlanet2Heights, Gof1UnkoPlanet2Station01, Gof1UnkoPlanet2Station02, Gof1UnkoPlanet2Station03, Gof1UnkoPlanet2Station04, Gof1UnkoPlanet2Station05, Gof1UnkoPlanet2Station06, Gof1UnkoPlanet2Station07, Gof1UnkoPlanet2Station08, Gof1UnkoPlanet2Station09, Gof1UnkoPlanet2Station10, Gof1UnkoPlanet2Station11, Gof1UnkoPlanet2Station12, Gof1UnkoPlanet2Station13, Gof1UnkoPlanet2Station14, Gof1UnkoPlanet2Station15, Gof1UnkoPlanet2Station16, Gof1UnkoPlanet2Station17, Gof1UnkoPlanet2Station18, Gof1UnkoPlanet2Station19, Gof1UnkoPlanet2Station20, Gof1UnkoPlanet3Port, Gof1UnkoPlanet3Landing, Gof1UnkoPlanet3District, Gof1UnkoPlanet3Reach, Gof1UnkoPlanet3Harbor, Gof1UnkoPlanet3Prime, Gof1UnkoPlanet3Market, Gof1UnkoPlanet3Heights, Gof1UnkoPlanet3Station01, Gof1UnkoPlanet3Station02, Gof1UnkoPlanet3Station03, Gof1UnkoPlanet3Station04, Gof1UnkoPlanet3Station05, Gof1UnkoPlanet3Station06, Gof1UnkoPlanet3Station07, Gof1UnkoPlanet3Station08, Gof1UnkoPlanet3Station09, Gof1UnkoPlanet3Station10, Gof1UnkoPlanet3Station11, Gof1UnkoPlanet3Station12, Gof1UnkoPlanet3Station13, Gof1UnkoPlanet3Station14, Gof1UnkoPlanet3Station15, Gof1UnkoPlanet3Station16, Gof1UnkoPlanet3Station17, Gof1UnkoPlanet3Station18, Gof1UnkoPlanet3Station19, Gof1UnkoPlanet3Station20, Gof1MurrawainPort, Gof1MurrawainLanding, Gof1MurrawainDistrict, Gof1MurrawainReach, Gof1MurrawainHarbor, Gof1MurrawainPrime, Gof1MurrawainMarket, Gof1MurrawainHeights, Gof1MurrawainStation01, Gof1MurrawainStation02, Gof1MurrawainStation03, Gof1MurrawainStation04, Gof1MurrawainStation05, Gof1MurrawainStation06, Gof1MurrawainStation07, Gof1MurrawainStation08, Gof1MurrawainStation09, Gof1MurrawainStation10, Gof1MurrawainStation11, Gof1MurrawainStation12, Gof1MurrawainStation13, Gof1MurrawainStation14, Gof1MurrawainStation15, Gof1MurrawainStation16, Gof1MurrawainStation17, Gof1MurrawainStation18, Gof1MurrawainStation19, Gof1MurrawainStation20, Gof1KumbegoPlanet1Port, Gof1KumbegoPlanet1Landing, Gof1KumbegoPlanet1District, Gof1KumbegoPlanet1Reach, Gof1KumbegoPlanet1Harbor, Gof1KumbegoPlanet1Prime, Gof1KumbegoPlanet1Market, Gof1KumbegoPlanet1Heights, Gof1KumbegoPlanet1Station01, Gof1KumbegoPlanet1Station02, Gof1KumbegoPlanet1Station03, Gof1KumbegoPlanet1Station04, Gof1KumbegoPlanet1Station05, Gof1KumbegoPlanet1Station06, Gof1KumbegoPlanet1Station07, Gof1KumbegoPlanet1Station08, Gof1KumbegoPlanet1Station09, Gof1KumbegoPlanet1Station10, Gof1KumbegoPlanet1Station11, Gof1KumbegoPlanet1Station12, Gof1KumbegoPlanet1Station13, Gof1KumbegoPlanet1Station14, Gof1KumbegoPlanet1Station15, Gof1KumbegoPlanet1Station16, Gof1KumbegoPlanet1Station17, Gof1KumbegoPlanet1Station18, Gof1KumbegoPlanet1Station19, Gof1KumbegoPlanet1Station20, Gof1KumbegoPlanet2Port, Gof1KumbegoPlanet2Landing, Gof1KumbegoPlanet2District, Gof1KumbegoPlanet2Reach, Gof1KumbegoPlanet2Harbor, Gof1KumbegoPlanet2Prime, Gof1KumbegoPlanet2Market, Gof1KumbegoPlanet2Heights, Gof1KumbegoPlanet2Station01, Gof1KumbegoPlanet2Station02, Gof1KumbegoPlanet2Station03, Gof1KumbegoPlanet2Station04, Gof1KumbegoPlanet2Station05, Gof1KumbegoPlanet2Station06, Gof1KumbegoPlanet2Station07, Gof1KumbegoPlanet2Station08, Gof1KumbegoPlanet2Station09, Gof1KumbegoPlanet2Station10, Gof1KumbegoPlanet2Station11, Gof1KumbegoPlanet2Station12, Gof1KumbegoPlanet2Station13, Gof1KumbegoPlanet2Station14, Gof1KumbegoPlanet2Station15, Gof1KumbegoPlanet2Station16, Gof1KumbegoPlanet2Station17, Gof1KumbegoPlanet2Station18, Gof1KumbegoPlanet2Station19, Gof1KumbegoPlanet2Station20, Gof1KumbegoPlanet3Port, Gof1KumbegoPlanet3Landing, Gof1KumbegoPlanet3District, Gof1KumbegoPlanet3Reach, Gof1KumbegoPlanet3Harbor, Gof1KumbegoPlanet3Prime, Gof1KumbegoPlanet3Market, Gof1KumbegoPlanet3Heights, Gof1KumbegoPlanet3Station01, Gof1KumbegoPlanet3Station02, Gof1KumbegoPlanet3Station03, Gof1KumbegoPlanet3Station04, Gof1KumbegoPlanet3Station05, Gof1KumbegoPlanet3Station06, Gof1KumbegoPlanet3Station07, Gof1KumbegoPlanet3Station08, Gof1KumbegoPlanet3Station09, Gof1KumbegoPlanet3Station10, Gof1KumbegoPlanet3Station11, Gof1KumbegoPlanet3Station12, Gof1KumbegoPlanet3Station13, Gof1KumbegoPlanet3Station14, Gof1KumbegoPlanet3Station15, Gof1KumbegoPlanet3Station16, Gof1KumbegoPlanet3Station17, Gof1KumbegoPlanet3Station18, Gof1KumbegoPlanet3Station19, Gof1KumbegoPlanet3Station20, Gof1KumbegoPlanet4Port, Gof1KumbegoPlanet4Landing, Gof1KumbegoPlanet4District, Gof1KumbegoPlanet4Reach, Gof1KumbegoPlanet4Harbor, Gof1KumbegoPlanet4Prime, Gof1KumbegoPlanet4Market, Gof1KumbegoPlanet4Heights, Gof1KumbegoPlanet4Station01, Gof1KumbegoPlanet4Station02, Gof1KumbegoPlanet4Station03, Gof1KumbegoPlanet4Station04, Gof1KumbegoPlanet4Station05, Gof1KumbegoPlanet4Station06, Gof1KumbegoPlanet4Station07, Gof1KumbegoPlanet4Station08, Gof1KumbegoPlanet4Station09, Gof1KumbegoPlanet4Station10, Gof1KumbegoPlanet4Station11, Gof1KumbegoPlanet4Station12, Gof1KumbegoPlanet4Station13, Gof1KumbegoPlanet4Station14, Gof1KumbegoPlanet4Station15, Gof1KumbegoPlanet4Station16, Gof1KumbegoPlanet4Station17, Gof1KumbegoPlanet4Station18, Gof1KumbegoPlanet4Station19, Gof1KumbegoPlanet4Station20, Gof1CasiopeiaPlanet1Port, Gof1CasiopeiaPlanet1Landing, Gof1CasiopeiaPlanet1District, Gof1CasiopeiaPlanet1Reach, Gof1CasiopeiaPlanet1Harbor, Gof1CasiopeiaPlanet1Prime, Gof1CasiopeiaPlanet1Market, Gof1CasiopeiaPlanet1Heights, Gof1CasiopeiaPlanet1Station01, Gof1CasiopeiaPlanet1Station02, Gof1CasiopeiaPlanet1Station03, Gof1CasiopeiaPlanet1Station04, Gof1CasiopeiaPlanet1Station05, Gof1CasiopeiaPlanet1Station06, Gof1CasiopeiaPlanet1Station07, Gof1CasiopeiaPlanet1Station08, Gof1CasiopeiaPlanet1Station09, Gof1CasiopeiaPlanet1Station10, Gof1CasiopeiaPlanet1Station11, Gof1CasiopeiaPlanet1Station12, Gof1CasiopeiaPlanet1Station13, Gof1CasiopeiaPlanet1Station14, Gof1CasiopeiaPlanet1Station15, Gof1CasiopeiaPlanet1Station16, Gof1CasiopeiaPlanet1Station17, Gof1CasiopeiaPlanet1Station18, Gof1CasiopeiaPlanet1Station19, Gof1CasiopeiaPlanet1Station20, Gof1CasiopeiaPlanet2Port, Gof1CasiopeiaPlanet2Landing, Gof1CasiopeiaPlanet2District, Gof1CasiopeiaPlanet2Reach, Gof1CasiopeiaPlanet2Harbor, Gof1CasiopeiaPlanet2Prime, Gof1CasiopeiaPlanet2Market, Gof1CasiopeiaPlanet2Heights, Gof1CasiopeiaPlanet2Station01, Gof1CasiopeiaPlanet2Station02, Gof1CasiopeiaPlanet2Station03, Gof1CasiopeiaPlanet2Station04, Gof1CasiopeiaPlanet2Station05, Gof1CasiopeiaPlanet2Station06, Gof1CasiopeiaPlanet2Station07, Gof1CasiopeiaPlanet2Station08, Gof1CasiopeiaPlanet2Station09, Gof1CasiopeiaPlanet2Station10, Gof1CasiopeiaPlanet2Station11, Gof1CasiopeiaPlanet2Station12, Gof1CasiopeiaPlanet2Station13, Gof1CasiopeiaPlanet2Station14, Gof1CasiopeiaPlanet2Station15, Gof1CasiopeiaPlanet2Station16, Gof1CasiopeiaPlanet2Station17, Gof1CasiopeiaPlanet2Station18, Gof1CasiopeiaPlanet2Station19, Gof1CasiopeiaPlanet2Station20, Gof1CasiopeiaPlanet3Port, Gof1CasiopeiaPlanet3Landing, Gof1CasiopeiaPlanet3District, Gof1CasiopeiaPlanet3Reach, Gof1CasiopeiaPlanet3Harbor, Gof1CasiopeiaPlanet3Prime, Gof1CasiopeiaPlanet3Market, Gof1CasiopeiaPlanet3Heights, Gof1CasiopeiaPlanet3Station01, Gof1CasiopeiaPlanet3Station02, Gof1CasiopeiaPlanet3Station03, Gof1CasiopeiaPlanet3Station04, Gof1CasiopeiaPlanet3Station05, Gof1CasiopeiaPlanet3Station06, Gof1CasiopeiaPlanet3Station07, Gof1CasiopeiaPlanet3Station08, Gof1CasiopeiaPlanet3Station09, Gof1CasiopeiaPlanet3Station10, Gof1CasiopeiaPlanet3Station11, Gof1CasiopeiaPlanet3Station12, Gof1CasiopeiaPlanet3Station13, Gof1CasiopeiaPlanet3Station14, Gof1CasiopeiaPlanet3Station15, Gof1CasiopeiaPlanet3Station16, Gof1CasiopeiaPlanet3Station17, Gof1CasiopeiaPlanet3Station18, Gof1CasiopeiaPlanet3Station19, Gof1CasiopeiaPlanet3Station20, Gof1VespucciPlanet1Port, Gof1VespucciPlanet1Landing, Gof1VespucciPlanet1District, Gof1VespucciPlanet1Reach, Gof1VespucciPlanet1Harbor, Gof1VespucciPlanet1Prime, Gof1VespucciPlanet1Market, Gof1VespucciPlanet1Heights, Gof1VespucciPlanet1Station01, Gof1VespucciPlanet1Station02, Gof1VespucciPlanet1Station03, Gof1VespucciPlanet1Station04, Gof1VespucciPlanet1Station05, Gof1VespucciPlanet1Station06, Gof1VespucciPlanet1Station07, Gof1VespucciPlanet1Station08, Gof1VespucciPlanet1Station09, Gof1VespucciPlanet1Station10, Gof1VespucciPlanet1Station11, Gof1VespucciPlanet1Station12, Gof1VespucciPlanet1Station13, Gof1VespucciPlanet1Station14, Gof1VespucciPlanet1Station15, Gof1VespucciPlanet1Station16, Gof1VespucciPlanet1Station17, Gof1VespucciPlanet1Station18, Gof1VespucciPlanet1Station19, Gof1VespucciPlanet1Station20, Gof1VespucciPlanet2Port, Gof1VespucciPlanet2Landing, Gof1VespucciPlanet2District, Gof1VespucciPlanet2Reach, Gof1VespucciPlanet2Harbor, Gof1VespucciPlanet2Prime, Gof1VespucciPlanet2Market, Gof1VespucciPlanet2Heights, Gof1VespucciPlanet2Station01, Gof1VespucciPlanet2Station02, Gof1VespucciPlanet2Station03, Gof1VespucciPlanet2Station04, Gof1VespucciPlanet2Station05, Gof1VespucciPlanet2Station06, Gof1VespucciPlanet2Station07, Gof1VespucciPlanet2Station08, Gof1VespucciPlanet2Station09, Gof1VespucciPlanet2Station10, Gof1VespucciPlanet2Station11, Gof1VespucciPlanet2Station12, Gof1VespucciPlanet2Station13, Gof1VespucciPlanet2Station14, Gof1VespucciPlanet2Station15, Gof1VespucciPlanet2Station16, Gof1VespucciPlanet2Station17, Gof1VespucciPlanet2Station18, Gof1VespucciPlanet2Station19, Gof1VespucciPlanet2Station20, Gof1AlumeriamPlanet1Port, Gof1AlumeriamPlanet1Landing, Gof1AlumeriamPlanet1District, Gof1AlumeriamPlanet1Reach, Gof1AlumeriamPlanet1Harbor, Gof1AlumeriamPlanet1Prime, Gof1AlumeriamPlanet1Market, Gof1AlumeriamPlanet1Heights, Gof1AlumeriamPlanet1Station01, Gof1AlumeriamPlanet1Station02, Gof1AlumeriamPlanet1Station03, Gof1AlumeriamPlanet1Station04, Gof1AlumeriamPlanet1Station05, Gof1AlumeriamPlanet1Station06, Gof1AlumeriamPlanet1Station07, Gof1AlumeriamPlanet1Station08, Gof1AlumeriamPlanet1Station09, Gof1AlumeriamPlanet1Station10, Gof1AlumeriamPlanet1Station11, Gof1AlumeriamPlanet1Station12, Gof1AlumeriamPlanet1Station13, Gof1AlumeriamPlanet1Station14, Gof1AlumeriamPlanet1Station15, Gof1AlumeriamPlanet1Station16, Gof1AlumeriamPlanet1Station17, Gof1AlumeriamPlanet1Station18, Gof1AlumeriamPlanet1Station19, Gof1AlumeriamPlanet1Station20, Gof1AlumeriamPlanet2Port, Gof1AlumeriamPlanet2Landing, Gof1AlumeriamPlanet2District, Gof1AlumeriamPlanet2Reach, Gof1AlumeriamPlanet2Harbor, Gof1AlumeriamPlanet2Prime, Gof1AlumeriamPlanet2Market, Gof1AlumeriamPlanet2Heights, Gof1AlumeriamPlanet2Station01, Gof1AlumeriamPlanet2Station02, Gof1AlumeriamPlanet2Station03, Gof1AlumeriamPlanet2Station04, Gof1AlumeriamPlanet2Station05, Gof1AlumeriamPlanet2Station06, Gof1AlumeriamPlanet2Station07, Gof1AlumeriamPlanet2Station08, Gof1AlumeriamPlanet2Station09, Gof1AlumeriamPlanet2Station10, Gof1AlumeriamPlanet2Station11, Gof1AlumeriamPlanet2Station12, Gof1AlumeriamPlanet2Station13, Gof1AlumeriamPlanet2Station14, Gof1AlumeriamPlanet2Station15, Gof1AlumeriamPlanet2Station16, Gof1AlumeriamPlanet2Station17, Gof1AlumeriamPlanet2Station18, Gof1AlumeriamPlanet2Station19, Gof1AlumeriamPlanet2Station20, Gof1NumongenPlanet1Port, Gof1NumongenPlanet1Landing, Gof1NumongenPlanet1District, Gof1NumongenPlanet1Reach, Gof1NumongenPlanet1Harbor, Gof1NumongenPlanet1Prime, Gof1NumongenPlanet1Market, Gof1NumongenPlanet1Heights, Gof1NumongenPlanet1Station01, Gof1NumongenPlanet1Station02, Gof1NumongenPlanet1Station03, Gof1NumongenPlanet1Station04, Gof1NumongenPlanet1Station05, Gof1NumongenPlanet1Station06, Gof1NumongenPlanet1Station07, Gof1NumongenPlanet1Station08, Gof1NumongenPlanet1Station09, Gof1NumongenPlanet1Station10, Gof1NumongenPlanet1Station11, Gof1NumongenPlanet1Station12, Gof1NumongenPlanet1Station13, Gof1NumongenPlanet1Station14, Gof1NumongenPlanet1Station15, Gof1NumongenPlanet1Station16, Gof1NumongenPlanet1Station17, Gof1NumongenPlanet1Station18, Gof1NumongenPlanet1Station19, Gof1NumongenPlanet1Station20, Gof1NumongenPlanet2Port, Gof1NumongenPlanet2Landing, Gof1NumongenPlanet2District, Gof1NumongenPlanet2Reach, Gof1NumongenPlanet2Harbor, Gof1NumongenPlanet2Prime, Gof1NumongenPlanet2Market, Gof1NumongenPlanet2Heights, Gof1NumongenPlanet2Station01, Gof1NumongenPlanet2Station02, Gof1NumongenPlanet2Station03, Gof1NumongenPlanet2Station04, Gof1NumongenPlanet2Station05, Gof1NumongenPlanet2Station06, Gof1NumongenPlanet2Station07, Gof1NumongenPlanet2Station08, Gof1NumongenPlanet2Station09, Gof1NumongenPlanet2Station10, Gof1NumongenPlanet2Station11, Gof1NumongenPlanet2Station12, Gof1NumongenPlanet2Station13, Gof1NumongenPlanet2Station14, Gof1NumongenPlanet2Station15, Gof1NumongenPlanet2Station16, Gof1NumongenPlanet2Station17, Gof1NumongenPlanet2Station18, Gof1NumongenPlanet2Station19, Gof1NumongenPlanet2Station20, Gof1NumongenPlanet3Port, Gof1NumongenPlanet3Landing, Gof1NumongenPlanet3District, Gof1NumongenPlanet3Reach, Gof1NumongenPlanet3Harbor, Gof1NumongenPlanet3Prime, Gof1NumongenPlanet3Market, Gof1NumongenPlanet3Heights, Gof1NumongenPlanet3Station01, Gof1NumongenPlanet3Station02, Gof1NumongenPlanet3Station03, Gof1NumongenPlanet3Station04, Gof1NumongenPlanet3Station05, Gof1NumongenPlanet3Station06, Gof1NumongenPlanet3Station07, Gof1NumongenPlanet3Station08, Gof1NumongenPlanet3Station09, Gof1NumongenPlanet3Station10, Gof1NumongenPlanet3Station11, Gof1NumongenPlanet3Station12, Gof1NumongenPlanet3Station13, Gof1NumongenPlanet3Station14, Gof1NumongenPlanet3Station15, Gof1NumongenPlanet3Station16, Gof1NumongenPlanet3Station17, Gof1NumongenPlanet3Station18, Gof1NumongenPlanet3Station19, Gof1NumongenPlanet3Station20, Gof1NuluPort, Gof1NuluLanding, Gof1NuluDistrict, Gof1NuluReach, Gof1NuluHarbor, Gof1NuluPrime, Gof1NuluMarket, Gof1NuluHeights, Gof1NuluStation01, Gof1NuluStation02, Gof1NuluStation03, Gof1NuluStation04, Gof1NuluStation05, Gof1NuluStation06, Gof1NuluStation07, Gof1NuluStation08, Gof1NuluStation09, Gof1NuluStation10, Gof1NuluStation11, Gof1NuluStation12, Gof1NuluStation13, Gof1NuluStation14, Gof1NuluStation15, Gof1NuluStation16, Gof1NuluStation17, Gof1NuluStation18, Gof1NuluStation19, Gof1NuluStation20, Gof1UngeikalaPlanet1Port, Gof1UngeikalaPlanet1Landing, Gof1UngeikalaPlanet1District, Gof1UngeikalaPlanet1Reach, Gof1UngeikalaPlanet1Harbor, Gof1UngeikalaPlanet1Prime, Gof1UngeikalaPlanet1Market, Gof1UngeikalaPlanet1Heights, Gof1UngeikalaPlanet1Station01, Gof1UngeikalaPlanet1Station02, Gof1UngeikalaPlanet1Station03, Gof1UngeikalaPlanet1Station04, Gof1UngeikalaPlanet1Station05, Gof1UngeikalaPlanet1Station06, Gof1UngeikalaPlanet1Station07, Gof1UngeikalaPlanet1Station08, Gof1UngeikalaPlanet1Station09, Gof1UngeikalaPlanet1Station10, Gof1UngeikalaPlanet1Station11, Gof1UngeikalaPlanet1Station12, Gof1UngeikalaPlanet1Station13, Gof1UngeikalaPlanet1Station14, Gof1UngeikalaPlanet1Station15, Gof1UngeikalaPlanet1Station16, Gof1UngeikalaPlanet1Station17, Gof1UngeikalaPlanet1Station18, Gof1UngeikalaPlanet1Station19, Gof1UngeikalaPlanet1Station20, Gof1UngeikalaPlanet2Port, Gof1UngeikalaPlanet2Landing, Gof1UngeikalaPlanet2District, Gof1UngeikalaPlanet2Reach, Gof1UngeikalaPlanet2Harbor, Gof1UngeikalaPlanet2Prime, Gof1UngeikalaPlanet2Market, Gof1UngeikalaPlanet2Heights, Gof1UngeikalaPlanet2Station01, Gof1UngeikalaPlanet2Station02, Gof1UngeikalaPlanet2Station03, Gof1UngeikalaPlanet2Station04, Gof1UngeikalaPlanet2Station05, Gof1UngeikalaPlanet2Station06, Gof1UngeikalaPlanet2Station07, Gof1UngeikalaPlanet2Station08, Gof1UngeikalaPlanet2Station09, Gof1UngeikalaPlanet2Station10, Gof1UngeikalaPlanet2Station11, Gof1UngeikalaPlanet2Station12, Gof1UngeikalaPlanet2Station13, Gof1UngeikalaPlanet2Station14, Gof1UngeikalaPlanet2Station15, Gof1UngeikalaPlanet2Station16, Gof1UngeikalaPlanet2Station17, Gof1UngeikalaPlanet2Station18, Gof1UngeikalaPlanet2Station19, Gof1UngeikalaPlanet2Station20, Gof1UngeikalaPlanet3Port, Gof1UngeikalaPlanet3Landing, Gof1UngeikalaPlanet3District, Gof1UngeikalaPlanet3Reach, Gof1UngeikalaPlanet3Harbor, Gof1UngeikalaPlanet3Prime, Gof1UngeikalaPlanet3Market, Gof1UngeikalaPlanet3Heights, Gof1UngeikalaPlanet3Station01, Gof1UngeikalaPlanet3Station02, Gof1UngeikalaPlanet3Station03, Gof1UngeikalaPlanet3Station04, Gof1UngeikalaPlanet3Station05, Gof1UngeikalaPlanet3Station06, Gof1UngeikalaPlanet3Station07, Gof1UngeikalaPlanet3Station08, Gof1UngeikalaPlanet3Station09, Gof1UngeikalaPlanet3Station10, Gof1UngeikalaPlanet3Station11, Gof1UngeikalaPlanet3Station12, Gof1UngeikalaPlanet3Station13, Gof1UngeikalaPlanet3Station14, Gof1UngeikalaPlanet3Station15, Gof1UngeikalaPlanet3Station16, Gof1UngeikalaPlanet3Station17, Gof1UngeikalaPlanet3Station18, Gof1UngeikalaPlanet3Station19, Gof1UngeikalaPlanet3Station20, Gof1KumerapaPort, Gof1KumerapaLanding, Gof1KumerapaDistrict, Gof1KumerapaReach, Gof1KumerapaHarbor, Gof1KumerapaPrime, Gof1KumerapaMarket, Gof1KumerapaHeights, Gof1KumerapaStation01, Gof1KumerapaStation02, Gof1KumerapaStation03, Gof1KumerapaStation04, Gof1KumerapaStation05, Gof1KumerapaStation06, Gof1KumerapaStation07, Gof1KumerapaStation08, Gof1KumerapaStation09, Gof1KumerapaStation10, Gof1KumerapaStation11, Gof1KumerapaStation12, Gof1KumerapaStation13, Gof1KumerapaStation14, Gof1KumerapaStation15, Gof1KumerapaStation16, Gof1KumerapaStation17, Gof1KumerapaStation18, Gof1KumerapaStation19, Gof1KumerapaStation20, Gof1MonmindaPort, Gof1MonmindaLanding, Gof1MonmindaDistrict, Gof1MonmindaReach, Gof1MonmindaHarbor, Gof1MonmindaPrime, Gof1MonmindaMarket, Gof1MonmindaHeights, Gof1MonmindaStation01, Gof1MonmindaStation02, Gof1MonmindaStation03, Gof1MonmindaStation04, Gof1MonmindaStation05, Gof1MonmindaStation06, Gof1MonmindaStation07, Gof1MonmindaStation08, Gof1MonmindaStation09, Gof1MonmindaStation10, Gof1MonmindaStation11, Gof1MonmindaStation12, Gof1MonmindaStation13, Gof1MonmindaStation14, Gof1MonmindaStation15, Gof1MonmindaStation16, Gof1MonmindaStation17, Gof1MonmindaStation18, Gof1MonmindaStation19, Gof1MonmindaStation20, Gof1NulakaiPlanet1Port, Gof1NulakaiPlanet1Landing, Gof1NulakaiPlanet1District, Gof1NulakaiPlanet1Reach, Gof1NulakaiPlanet1Harbor, Gof1NulakaiPlanet1Prime, Gof1NulakaiPlanet1Market, Gof1NulakaiPlanet1Heights, Gof1NulakaiPlanet1Station01, Gof1NulakaiPlanet1Station02, Gof1NulakaiPlanet1Station03, Gof1NulakaiPlanet1Station04, Gof1NulakaiPlanet1Station05, Gof1NulakaiPlanet1Station06, Gof1NulakaiPlanet1Station07, Gof1NulakaiPlanet1Station08, Gof1NulakaiPlanet1Station09, Gof1NulakaiPlanet1Station10, Gof1NulakaiPlanet1Station11, Gof1NulakaiPlanet1Station12, Gof1NulakaiPlanet1Station13, Gof1NulakaiPlanet1Station14, Gof1NulakaiPlanet1Station15, Gof1NulakaiPlanet1Station16, Gof1NulakaiPlanet1Station17, Gof1NulakaiPlanet1Station18, Gof1NulakaiPlanet1Station19, Gof1NulakaiPlanet1Station20, Gof1NulakaiPlanet2Port, Gof1NulakaiPlanet2Landing, Gof1NulakaiPlanet2District, Gof1NulakaiPlanet2Reach, Gof1NulakaiPlanet2Harbor, Gof1NulakaiPlanet2Prime, Gof1NulakaiPlanet2Market, Gof1NulakaiPlanet2Heights, Gof1NulakaiPlanet2Station01, Gof1NulakaiPlanet2Station02, Gof1NulakaiPlanet2Station03, Gof1NulakaiPlanet2Station04, Gof1NulakaiPlanet2Station05, Gof1NulakaiPlanet2Station06, Gof1NulakaiPlanet2Station07, Gof1NulakaiPlanet2Station08, Gof1NulakaiPlanet2Station09, Gof1NulakaiPlanet2Station10, Gof1NulakaiPlanet2Station11, Gof1NulakaiPlanet2Station12, Gof1NulakaiPlanet2Station13, Gof1NulakaiPlanet2Station14, Gof1NulakaiPlanet2Station15, Gof1NulakaiPlanet2Station16, Gof1NulakaiPlanet2Station17, Gof1NulakaiPlanet2Station18, Gof1NulakaiPlanet2Station19, Gof1NulakaiPlanet2Station20, Gof1NulakaiPlanet3Port, Gof1NulakaiPlanet3Landing, Gof1NulakaiPlanet3District, Gof1NulakaiPlanet3Reach, Gof1NulakaiPlanet3Harbor, Gof1NulakaiPlanet3Prime, Gof1NulakaiPlanet3Market, Gof1NulakaiPlanet3Heights, Gof1NulakaiPlanet3Station01, Gof1NulakaiPlanet3Station02, Gof1NulakaiPlanet3Station03, Gof1NulakaiPlanet3Station04, Gof1NulakaiPlanet3Station05, Gof1NulakaiPlanet3Station06, Gof1NulakaiPlanet3Station07, Gof1NulakaiPlanet3Station08, Gof1NulakaiPlanet3Station09, Gof1NulakaiPlanet3Station10, Gof1NulakaiPlanet3Station11, Gof1NulakaiPlanet3Station12, Gof1NulakaiPlanet3Station13, Gof1NulakaiPlanet3Station14, Gof1NulakaiPlanet3Station15, Gof1NulakaiPlanet3Station16, Gof1NulakaiPlanet3Station17, Gof1NulakaiPlanet3Station18, Gof1NulakaiPlanet3Station19, Gof1NulakaiPlanet3Station20, Gof1NulakaiPlanet4Port, Gof1NulakaiPlanet4Landing, Gof1NulakaiPlanet4District, Gof1NulakaiPlanet4Reach, Gof1NulakaiPlanet4Harbor, Gof1NulakaiPlanet4Prime, Gof1NulakaiPlanet4Market, Gof1NulakaiPlanet4Heights, Gof1NulakaiPlanet4Station01, Gof1NulakaiPlanet4Station02, Gof1NulakaiPlanet4Station03, Gof1NulakaiPlanet4Station04, Gof1NulakaiPlanet4Station05, Gof1NulakaiPlanet4Station06, Gof1NulakaiPlanet4Station07, Gof1NulakaiPlanet4Station08, Gof1NulakaiPlanet4Station09, Gof1NulakaiPlanet4Station10, Gof1NulakaiPlanet4Station11, Gof1NulakaiPlanet4Station12, Gof1NulakaiPlanet4Station13, Gof1NulakaiPlanet4Station14, Gof1NulakaiPlanet4Station15, Gof1NulakaiPlanet4Station16, Gof1NulakaiPlanet4Station17, Gof1NulakaiPlanet4Station18, Gof1NulakaiPlanet4Station19, Gof1NulakaiPlanet4Station20, Gof1NulakaiPlanet5Port, Gof1NulakaiPlanet5Landing, Gof1NulakaiPlanet5District, Gof1NulakaiPlanet5Reach, Gof1NulakaiPlanet5Harbor, Gof1NulakaiPlanet5Prime, Gof1NulakaiPlanet5Market, Gof1NulakaiPlanet5Heights, Gof1NulakaiPlanet5Station01, Gof1NulakaiPlanet5Station02, Gof1NulakaiPlanet5Station03, Gof1NulakaiPlanet5Station04, Gof1NulakaiPlanet5Station05, Gof1NulakaiPlanet5Station06, Gof1NulakaiPlanet5Station07, Gof1NulakaiPlanet5Station08, Gof1NulakaiPlanet5Station09, Gof1NulakaiPlanet5Station10, Gof1NulakaiPlanet5Station11, Gof1NulakaiPlanet5Station12, Gof1NulakaiPlanet5Station13, Gof1NulakaiPlanet5Station14, Gof1NulakaiPlanet5Station15, Gof1NulakaiPlanet5Station16, Gof1NulakaiPlanet5Station17, Gof1NulakaiPlanet5Station18, Gof1NulakaiPlanet5Station19, Gof1NulakaiPlanet5Station20, Gof1TjeykPlanet1Port, Gof1TjeykPlanet1Landing, Gof1TjeykPlanet1District, Gof1TjeykPlanet1Reach, Gof1TjeykPlanet1Harbor, Gof1TjeykPlanet1Prime, Gof1TjeykPlanet1Market, Gof1TjeykPlanet1Heights, Gof1TjeykPlanet1Station01, Gof1TjeykPlanet1Station02, Gof1TjeykPlanet1Station03, Gof1TjeykPlanet1Station04, Gof1TjeykPlanet1Station05, Gof1TjeykPlanet1Station06, Gof1TjeykPlanet1Station07, Gof1TjeykPlanet1Station08, Gof1TjeykPlanet1Station09, Gof1TjeykPlanet1Station10, Gof1TjeykPlanet1Station11, Gof1TjeykPlanet1Station12, Gof1TjeykPlanet1Station13, Gof1TjeykPlanet1Station14, Gof1TjeykPlanet1Station15, Gof1TjeykPlanet1Station16, Gof1TjeykPlanet1Station17, Gof1TjeykPlanet1Station18, Gof1TjeykPlanet1Station19, Gof1TjeykPlanet1Station20, Gof1TjeykPlanet2Port, Gof1TjeykPlanet2Landing, Gof1TjeykPlanet2District, Gof1TjeykPlanet2Reach, Gof1TjeykPlanet2Harbor, Gof1TjeykPlanet2Prime, Gof1TjeykPlanet2Market, Gof1TjeykPlanet2Heights, Gof1TjeykPlanet2Station01, Gof1TjeykPlanet2Station02, Gof1TjeykPlanet2Station03, Gof1TjeykPlanet2Station04, Gof1TjeykPlanet2Station05, Gof1TjeykPlanet2Station06, Gof1TjeykPlanet2Station07, Gof1TjeykPlanet2Station08, Gof1TjeykPlanet2Station09, Gof1TjeykPlanet2Station10, Gof1TjeykPlanet2Station11, Gof1TjeykPlanet2Station12, Gof1TjeykPlanet2Station13, Gof1TjeykPlanet2Station14, Gof1TjeykPlanet2Station15, Gof1TjeykPlanet2Station16, Gof1TjeykPlanet2Station17, Gof1TjeykPlanet2Station18, Gof1TjeykPlanet2Station19, Gof1TjeykPlanet2Station20, Gof1OogutoquiPlanet1Port, Gof1OogutoquiPlanet1Landing, Gof1OogutoquiPlanet1District, Gof1OogutoquiPlanet1Reach, Gof1OogutoquiPlanet1Harbor, Gof1OogutoquiPlanet1Prime, Gof1OogutoquiPlanet1Market, Gof1OogutoquiPlanet1Heights, Gof1OogutoquiPlanet1Station01, Gof1OogutoquiPlanet1Station02, Gof1OogutoquiPlanet1Station03, Gof1OogutoquiPlanet1Station04, Gof1OogutoquiPlanet1Station05, Gof1OogutoquiPlanet1Station06, Gof1OogutoquiPlanet1Station07, Gof1OogutoquiPlanet1Station08, Gof1OogutoquiPlanet1Station09, Gof1OogutoquiPlanet1Station10, Gof1OogutoquiPlanet1Station11, Gof1OogutoquiPlanet1Station12, Gof1OogutoquiPlanet1Station13, Gof1OogutoquiPlanet1Station14, Gof1OogutoquiPlanet1Station15, Gof1OogutoquiPlanet1Station16, Gof1OogutoquiPlanet1Station17, Gof1OogutoquiPlanet1Station18, Gof1OogutoquiPlanet1Station19, Gof1OogutoquiPlanet1Station20, Gof1OogutoquiPlanet2Port, Gof1OogutoquiPlanet2Landing, Gof1OogutoquiPlanet2District, Gof1OogutoquiPlanet2Reach, Gof1OogutoquiPlanet2Harbor, Gof1OogutoquiPlanet2Prime, Gof1OogutoquiPlanet2Market, Gof1OogutoquiPlanet2Heights, Gof1OogutoquiPlanet2Station01, Gof1OogutoquiPlanet2Station02, Gof1OogutoquiPlanet2Station03, Gof1OogutoquiPlanet2Station04, Gof1OogutoquiPlanet2Station05, Gof1OogutoquiPlanet2Station06, Gof1OogutoquiPlanet2Station07, Gof1OogutoquiPlanet2Station08, Gof1OogutoquiPlanet2Station09, Gof1OogutoquiPlanet2Station10, Gof1OogutoquiPlanet2Station11, Gof1OogutoquiPlanet2Station12, Gof1OogutoquiPlanet2Station13, Gof1OogutoquiPlanet2Station14, Gof1OogutoquiPlanet2Station15, Gof1OogutoquiPlanet2Station16, Gof1OogutoquiPlanet2Station17, Gof1OogutoquiPlanet2Station18, Gof1OogutoquiPlanet2Station19, Gof1OogutoquiPlanet2Station20, Gof1LupusPort, Gof1LupusLanding, Gof1LupusDistrict, Gof1LupusReach, Gof1LupusHarbor, Gof1LupusPrime, Gof1LupusMarket, Gof1LupusHeights, Gof1LupusStation01, Gof1LupusStation02, Gof1LupusStation03, Gof1LupusStation04, Gof1LupusStation05, Gof1LupusStation06, Gof1LupusStation07, Gof1LupusStation08, Gof1LupusStation09, Gof1LupusStation10, Gof1LupusStation11, Gof1LupusStation12, Gof1LupusStation13, Gof1LupusStation14, Gof1LupusStation15, Gof1LupusStation16, Gof1LupusStation17, Gof1LupusStation18, Gof1LupusStation19, Gof1LupusStation20, Gof1MurnePlanet1Port, Gof1MurnePlanet1Landing, Gof1MurnePlanet1District, Gof1MurnePlanet1Reach, Gof1MurnePlanet1Harbor, Gof1MurnePlanet1Prime, Gof1MurnePlanet1Market, Gof1MurnePlanet1Heights, Gof1MurnePlanet1Station01, Gof1MurnePlanet1Station02, Gof1MurnePlanet1Station03, Gof1MurnePlanet1Station04, Gof1MurnePlanet1Station05, Gof1MurnePlanet1Station06, Gof1MurnePlanet1Station07, Gof1MurnePlanet1Station08, Gof1MurnePlanet1Station09, Gof1MurnePlanet1Station10, Gof1MurnePlanet1Station11, Gof1MurnePlanet1Station12, Gof1MurnePlanet1Station13, Gof1MurnePlanet1Station14, Gof1MurnePlanet1Station15, Gof1MurnePlanet1Station16, Gof1MurnePlanet1Station17, Gof1MurnePlanet1Station18, Gof1MurnePlanet1Station19, Gof1MurnePlanet1Station20, Gof1MurnePlanet2Port, Gof1MurnePlanet2Landing, Gof1MurnePlanet2District, Gof1MurnePlanet2Reach, Gof1MurnePlanet2Harbor, Gof1MurnePlanet2Prime, Gof1MurnePlanet2Market, Gof1MurnePlanet2Heights, Gof1MurnePlanet2Station01, Gof1MurnePlanet2Station02, Gof1MurnePlanet2Station03, Gof1MurnePlanet2Station04, Gof1MurnePlanet2Station05, Gof1MurnePlanet2Station06, Gof1MurnePlanet2Station07, Gof1MurnePlanet2Station08, Gof1MurnePlanet2Station09, Gof1MurnePlanet2Station10, Gof1MurnePlanet2Station11, Gof1MurnePlanet2Station12, Gof1MurnePlanet2Station13, Gof1MurnePlanet2Station14, Gof1MurnePlanet2Station15, Gof1MurnePlanet2Station16, Gof1MurnePlanet2Station17, Gof1MurnePlanet2Station18, Gof1MurnePlanet2Station19, Gof1MurnePlanet2Station20, Gof1MurnePlanet3Port, Gof1MurnePlanet3Landing, Gof1MurnePlanet3District, Gof1MurnePlanet3Reach, Gof1MurnePlanet3Harbor, Gof1MurnePlanet3Prime, Gof1MurnePlanet3Market, Gof1MurnePlanet3Heights, Gof1MurnePlanet3Station01, Gof1MurnePlanet3Station02, Gof1MurnePlanet3Station03, Gof1MurnePlanet3Station04, Gof1MurnePlanet3Station05, Gof1MurnePlanet3Station06, Gof1MurnePlanet3Station07, Gof1MurnePlanet3Station08, Gof1MurnePlanet3Station09, Gof1MurnePlanet3Station10, Gof1MurnePlanet3Station11, Gof1MurnePlanet3Station12, Gof1MurnePlanet3Station13, Gof1MurnePlanet3Station14, Gof1MurnePlanet3Station15, Gof1MurnePlanet3Station16, Gof1MurnePlanet3Station17, Gof1MurnePlanet3Station18, Gof1MurnePlanet3Station19, Gof1MurnePlanet3Station20, Gof1MurnePlanet4Port, Gof1MurnePlanet4Landing, Gof1MurnePlanet4District, Gof1MurnePlanet4Reach, Gof1MurnePlanet4Harbor, Gof1MurnePlanet4Prime, Gof1MurnePlanet4Market, Gof1MurnePlanet4Heights, Gof1MurnePlanet4Station01, Gof1MurnePlanet4Station02, Gof1MurnePlanet4Station03, Gof1MurnePlanet4Station04, Gof1MurnePlanet4Station05, Gof1MurnePlanet4Station06, Gof1MurnePlanet4Station07, Gof1MurnePlanet4Station08, Gof1MurnePlanet4Station09, Gof1MurnePlanet4Station10, Gof1MurnePlanet4Station11, Gof1MurnePlanet4Station12, Gof1MurnePlanet4Station13, Gof1MurnePlanet4Station14, Gof1MurnePlanet4Station15, Gof1MurnePlanet4Station16, Gof1MurnePlanet4Station17, Gof1MurnePlanet4Station18, Gof1MurnePlanet4Station19, Gof1MurnePlanet4Station20, Gof1NamakorowPlanet1Port, Gof1NamakorowPlanet1Landing, Gof1NamakorowPlanet1District, Gof1NamakorowPlanet1Reach, Gof1NamakorowPlanet1Harbor, Gof1NamakorowPlanet1Prime, Gof1NamakorowPlanet1Market, Gof1NamakorowPlanet1Heights, Gof1NamakorowPlanet1Station01, Gof1NamakorowPlanet1Station02, Gof1NamakorowPlanet1Station03, Gof1NamakorowPlanet1Station04, Gof1NamakorowPlanet1Station05, Gof1NamakorowPlanet1Station06, Gof1NamakorowPlanet1Station07, Gof1NamakorowPlanet1Station08, Gof1NamakorowPlanet1Station09, Gof1NamakorowPlanet1Station10, Gof1NamakorowPlanet1Station11, Gof1NamakorowPlanet1Station12, Gof1NamakorowPlanet1Station13, Gof1NamakorowPlanet1Station14, Gof1NamakorowPlanet1Station15, Gof1NamakorowPlanet1Station16, Gof1NamakorowPlanet1Station17, Gof1NamakorowPlanet1Station18, Gof1NamakorowPlanet1Station19, Gof1NamakorowPlanet1Station20, Gof1NamakorowPlanet2Port, Gof1NamakorowPlanet2Landing, Gof1NamakorowPlanet2District, Gof1NamakorowPlanet2Reach, Gof1NamakorowPlanet2Harbor, Gof1NamakorowPlanet2Prime, Gof1NamakorowPlanet2Market, Gof1NamakorowPlanet2Heights, Gof1NamakorowPlanet2Station01, Gof1NamakorowPlanet2Station02, Gof1NamakorowPlanet2Station03, Gof1NamakorowPlanet2Station04, Gof1NamakorowPlanet2Station05, Gof1NamakorowPlanet2Station06, Gof1NamakorowPlanet2Station07, Gof1NamakorowPlanet2Station08, Gof1NamakorowPlanet2Station09, Gof1NamakorowPlanet2Station10, Gof1NamakorowPlanet2Station11, Gof1NamakorowPlanet2Station12, Gof1NamakorowPlanet2Station13, Gof1NamakorowPlanet2Station14, Gof1NamakorowPlanet2Station15, Gof1NamakorowPlanet2Station16, Gof1NamakorowPlanet2Station17, Gof1NamakorowPlanet2Station18, Gof1NamakorowPlanet2Station19, Gof1NamakorowPlanet2Station20, Gof1KutoraminPlanet1Port, Gof1KutoraminPlanet1Landing, Gof1KutoraminPlanet1District, Gof1KutoraminPlanet1Reach, Gof1KutoraminPlanet1Harbor, Gof1KutoraminPlanet1Prime, Gof1KutoraminPlanet1Market, Gof1KutoraminPlanet1Heights, Gof1KutoraminPlanet1Station01, Gof1KutoraminPlanet1Station02, Gof1KutoraminPlanet1Station03, Gof1KutoraminPlanet1Station04, Gof1KutoraminPlanet1Station05, Gof1KutoraminPlanet1Station06, Gof1KutoraminPlanet1Station07, Gof1KutoraminPlanet1Station08, Gof1KutoraminPlanet1Station09, Gof1KutoraminPlanet1Station10, Gof1KutoraminPlanet1Station11, Gof1KutoraminPlanet1Station12, Gof1KutoraminPlanet1Station13, Gof1KutoraminPlanet1Station14, Gof1KutoraminPlanet1Station15, Gof1KutoraminPlanet1Station16, Gof1KutoraminPlanet1Station17, Gof1KutoraminPlanet1Station18, Gof1KutoraminPlanet1Station19, Gof1KutoraminPlanet1Station20, Gof1KutoraminPlanet2Port, Gof1KutoraminPlanet2Landing, Gof1KutoraminPlanet2District, Gof1KutoraminPlanet2Reach, Gof1KutoraminPlanet2Harbor, Gof1KutoraminPlanet2Prime, Gof1KutoraminPlanet2Market, Gof1KutoraminPlanet2Heights, Gof1KutoraminPlanet2Station01, Gof1KutoraminPlanet2Station02, Gof1KutoraminPlanet2Station03, Gof1KutoraminPlanet2Station04, Gof1KutoraminPlanet2Station05, Gof1KutoraminPlanet2Station06, Gof1KutoraminPlanet2Station07, Gof1KutoraminPlanet2Station08, Gof1KutoraminPlanet2Station09, Gof1KutoraminPlanet2Station10, Gof1KutoraminPlanet2Station11, Gof1KutoraminPlanet2Station12, Gof1KutoraminPlanet2Station13, Gof1KutoraminPlanet2Station14, Gof1KutoraminPlanet2Station15, Gof1KutoraminPlanet2Station16, Gof1KutoraminPlanet2Station17, Gof1KutoraminPlanet2Station18, Gof1KutoraminPlanet2Station19, Gof1KutoraminPlanet2Station20, Gof1KutoraminPlanet3Port, Gof1KutoraminPlanet3Landing, Gof1KutoraminPlanet3District, Gof1KutoraminPlanet3Reach, Gof1KutoraminPlanet3Harbor, Gof1KutoraminPlanet3Prime, Gof1KutoraminPlanet3Market, Gof1KutoraminPlanet3Heights, Gof1KutoraminPlanet3Station01, Gof1KutoraminPlanet3Station02, Gof1KutoraminPlanet3Station03, Gof1KutoraminPlanet3Station04, Gof1KutoraminPlanet3Station05, Gof1KutoraminPlanet3Station06, Gof1KutoraminPlanet3Station07, Gof1KutoraminPlanet3Station08, Gof1KutoraminPlanet3Station09, Gof1KutoraminPlanet3Station10, Gof1KutoraminPlanet3Station11, Gof1KutoraminPlanet3Station12, Gof1KutoraminPlanet3Station13, Gof1KutoraminPlanet3Station14, Gof1KutoraminPlanet3Station15, Gof1KutoraminPlanet3Station16, Gof1KutoraminPlanet3Station17, Gof1KutoraminPlanet3Station18, Gof1KutoraminPlanet3Station19, Gof1KutoraminPlanet3Station20, Gof1MitiungarPlanet1Port, Gof1MitiungarPlanet1Landing, Gof1MitiungarPlanet1District, Gof1MitiungarPlanet1Reach, Gof1MitiungarPlanet1Harbor, Gof1MitiungarPlanet1Prime, Gof1MitiungarPlanet1Market, Gof1MitiungarPlanet1Heights, Gof1MitiungarPlanet1Station01, Gof1MitiungarPlanet1Station02, Gof1MitiungarPlanet1Station03, Gof1MitiungarPlanet1Station04, Gof1MitiungarPlanet1Station05, Gof1MitiungarPlanet1Station06, Gof1MitiungarPlanet1Station07, Gof1MitiungarPlanet1Station08, Gof1MitiungarPlanet1Station09, Gof1MitiungarPlanet1Station10, Gof1MitiungarPlanet1Station11, Gof1MitiungarPlanet1Station12, Gof1MitiungarPlanet1Station13, Gof1MitiungarPlanet1Station14, Gof1MitiungarPlanet1Station15, Gof1MitiungarPlanet1Station16, Gof1MitiungarPlanet1Station17, Gof1MitiungarPlanet1Station18, Gof1MitiungarPlanet1Station19, Gof1MitiungarPlanet1Station20, Gof1MitiungarPlanet2Port, Gof1MitiungarPlanet2Landing, Gof1MitiungarPlanet2District, Gof1MitiungarPlanet2Reach, Gof1MitiungarPlanet2Harbor, Gof1MitiungarPlanet2Prime, Gof1MitiungarPlanet2Market, Gof1MitiungarPlanet2Heights, Gof1MitiungarPlanet2Station01, Gof1MitiungarPlanet2Station02, Gof1MitiungarPlanet2Station03, Gof1MitiungarPlanet2Station04, Gof1MitiungarPlanet2Station05, Gof1MitiungarPlanet2Station06, Gof1MitiungarPlanet2Station07, Gof1MitiungarPlanet2Station08, Gof1MitiungarPlanet2Station09, Gof1MitiungarPlanet2Station10, Gof1MitiungarPlanet2Station11, Gof1MitiungarPlanet2Station12, Gof1MitiungarPlanet2Station13, Gof1MitiungarPlanet2Station14, Gof1MitiungarPlanet2Station15, Gof1MitiungarPlanet2Station16, Gof1MitiungarPlanet2Station17, Gof1MitiungarPlanet2Station18, Gof1MitiungarPlanet2Station19, Gof1MitiungarPlanet2Station20, Gof1MitiungarPlanet3Port, Gof1MitiungarPlanet3Landing, Gof1MitiungarPlanet3District, Gof1MitiungarPlanet3Reach, Gof1MitiungarPlanet3Harbor, Gof1MitiungarPlanet3Prime, Gof1MitiungarPlanet3Market, Gof1MitiungarPlanet3Heights, Gof1MitiungarPlanet3Station01, Gof1MitiungarPlanet3Station02, Gof1MitiungarPlanet3Station03, Gof1MitiungarPlanet3Station04, Gof1MitiungarPlanet3Station05, Gof1MitiungarPlanet3Station06, Gof1MitiungarPlanet3Station07, Gof1MitiungarPlanet3Station08, Gof1MitiungarPlanet3Station09, Gof1MitiungarPlanet3Station10, Gof1MitiungarPlanet3Station11, Gof1MitiungarPlanet3Station12, Gof1MitiungarPlanet3Station13, Gof1MitiungarPlanet3Station14, Gof1MitiungarPlanet3Station15, Gof1MitiungarPlanet3Station16, Gof1MitiungarPlanet3Station17, Gof1MitiungarPlanet3Station18, Gof1MitiungarPlanet3Station19, Gof1MitiungarPlanet3Station20, Gof1OnujiPort, Gof1OnujiLanding, Gof1OnujiDistrict, Gof1OnujiReach, Gof1OnujiHarbor, Gof1OnujiPrime, Gof1OnujiMarket, Gof1OnujiHeights, Gof1OnujiStation01, Gof1OnujiStation02, Gof1OnujiStation03, Gof1OnujiStation04, Gof1OnujiStation05, Gof1OnujiStation06, Gof1OnujiStation07, Gof1OnujiStation08, Gof1OnujiStation09, Gof1OnujiStation10, Gof1OnujiStation11, Gof1OnujiStation12, Gof1OnujiStation13, Gof1OnujiStation14, Gof1OnujiStation15, Gof1OnujiStation16, Gof1OnujiStation17, Gof1OnujiStation18, Gof1OnujiStation19, Gof1OnujiStation20, Gof1NoleromiPlanet1Port, Gof1NoleromiPlanet1Landing, Gof1NoleromiPlanet1District, Gof1NoleromiPlanet1Reach, Gof1NoleromiPlanet1Harbor, Gof1NoleromiPlanet1Prime, Gof1NoleromiPlanet1Market, Gof1NoleromiPlanet1Heights, Gof1NoleromiPlanet1Station01, Gof1NoleromiPlanet1Station02, Gof1NoleromiPlanet1Station03, Gof1NoleromiPlanet1Station04, Gof1NoleromiPlanet1Station05, Gof1NoleromiPlanet1Station06, Gof1NoleromiPlanet1Station07, Gof1NoleromiPlanet1Station08, Gof1NoleromiPlanet1Station09, Gof1NoleromiPlanet1Station10, Gof1NoleromiPlanet1Station11, Gof1NoleromiPlanet1Station12, Gof1NoleromiPlanet1Station13, Gof1NoleromiPlanet1Station14, Gof1NoleromiPlanet1Station15, Gof1NoleromiPlanet1Station16, Gof1NoleromiPlanet1Station17, Gof1NoleromiPlanet1Station18, Gof1NoleromiPlanet1Station19, Gof1NoleromiPlanet1Station20, Gof1NoleromiPlanet2Port, Gof1NoleromiPlanet2Landing, Gof1NoleromiPlanet2District, Gof1NoleromiPlanet2Reach, Gof1NoleromiPlanet2Harbor, Gof1NoleromiPlanet2Prime, Gof1NoleromiPlanet2Market, Gof1NoleromiPlanet2Heights, Gof1NoleromiPlanet2Station01, Gof1NoleromiPlanet2Station02, Gof1NoleromiPlanet2Station03, Gof1NoleromiPlanet2Station04, Gof1NoleromiPlanet2Station05, Gof1NoleromiPlanet2Station06, Gof1NoleromiPlanet2Station07, Gof1NoleromiPlanet2Station08, Gof1NoleromiPlanet2Station09, Gof1NoleromiPlanet2Station10, Gof1NoleromiPlanet2Station11, Gof1NoleromiPlanet2Station12, Gof1NoleromiPlanet2Station13, Gof1NoleromiPlanet2Station14, Gof1NoleromiPlanet2Station15, Gof1NoleromiPlanet2Station16, Gof1NoleromiPlanet2Station17, Gof1NoleromiPlanet2Station18, Gof1NoleromiPlanet2Station19, Gof1NoleromiPlanet2Station20, Gof1ArumaPlanet1Port, Gof1ArumaPlanet1Landing, Gof1ArumaPlanet1District, Gof1ArumaPlanet1Reach, Gof1ArumaPlanet1Harbor, Gof1ArumaPlanet1Prime, Gof1ArumaPlanet1Market, Gof1ArumaPlanet1Heights, Gof1ArumaPlanet1Station01, Gof1ArumaPlanet1Station02, Gof1ArumaPlanet1Station03, Gof1ArumaPlanet1Station04, Gof1ArumaPlanet1Station05, Gof1ArumaPlanet1Station06, Gof1ArumaPlanet1Station07, Gof1ArumaPlanet1Station08, Gof1ArumaPlanet1Station09, Gof1ArumaPlanet1Station10, Gof1ArumaPlanet1Station11, Gof1ArumaPlanet1Station12, Gof1ArumaPlanet1Station13, Gof1ArumaPlanet1Station14, Gof1ArumaPlanet1Station15, Gof1ArumaPlanet1Station16, Gof1ArumaPlanet1Station17, Gof1ArumaPlanet1Station18, Gof1ArumaPlanet1Station19, Gof1ArumaPlanet1Station20, Gof1ArumaPlanet2Port, Gof1ArumaPlanet2Landing, Gof1ArumaPlanet2District, Gof1ArumaPlanet2Reach, Gof1ArumaPlanet2Harbor, Gof1ArumaPlanet2Prime, Gof1ArumaPlanet2Market, Gof1ArumaPlanet2Heights, Gof1ArumaPlanet2Station01, Gof1ArumaPlanet2Station02, Gof1ArumaPlanet2Station03, Gof1ArumaPlanet2Station04, Gof1ArumaPlanet2Station05, Gof1ArumaPlanet2Station06, Gof1ArumaPlanet2Station07, Gof1ArumaPlanet2Station08, Gof1ArumaPlanet2Station09, Gof1ArumaPlanet2Station10, Gof1ArumaPlanet2Station11, Gof1ArumaPlanet2Station12, Gof1ArumaPlanet2Station13, Gof1ArumaPlanet2Station14, Gof1ArumaPlanet2Station15, Gof1ArumaPlanet2Station16, Gof1ArumaPlanet2Station17, Gof1ArumaPlanet2Station18, Gof1ArumaPlanet2Station19, Gof1ArumaPlanet2Station20, Gof1ArumaPlanet3Port, Gof1ArumaPlanet3Landing, Gof1ArumaPlanet3District, Gof1ArumaPlanet3Reach, Gof1ArumaPlanet3Harbor, Gof1ArumaPlanet3Prime, Gof1ArumaPlanet3Market, Gof1ArumaPlanet3Heights, Gof1ArumaPlanet3Station01, Gof1ArumaPlanet3Station02, Gof1ArumaPlanet3Station03, Gof1ArumaPlanet3Station04, Gof1ArumaPlanet3Station05, Gof1ArumaPlanet3Station06, Gof1ArumaPlanet3Station07, Gof1ArumaPlanet3Station08, Gof1ArumaPlanet3Station09, Gof1ArumaPlanet3Station10, Gof1ArumaPlanet3Station11, Gof1ArumaPlanet3Station12, Gof1ArumaPlanet3Station13, Gof1ArumaPlanet3Station14, Gof1ArumaPlanet3Station15, Gof1ArumaPlanet3Station16, Gof1ArumaPlanet3Station17, Gof1ArumaPlanet3Station18, Gof1ArumaPlanet3Station19, Gof1ArumaPlanet3Station20, Gof1MudadindaPlanet1Port, Gof1MudadindaPlanet1Landing, Gof1MudadindaPlanet1District, Gof1MudadindaPlanet1Reach, Gof1MudadindaPlanet1Harbor, Gof1MudadindaPlanet1Prime, Gof1MudadindaPlanet1Market, Gof1MudadindaPlanet1Heights, Gof1MudadindaPlanet1Station01, Gof1MudadindaPlanet1Station02, Gof1MudadindaPlanet1Station03, Gof1MudadindaPlanet1Station04, Gof1MudadindaPlanet1Station05, Gof1MudadindaPlanet1Station06, Gof1MudadindaPlanet1Station07, Gof1MudadindaPlanet1Station08, Gof1MudadindaPlanet1Station09, Gof1MudadindaPlanet1Station10, Gof1MudadindaPlanet1Station11, Gof1MudadindaPlanet1Station12, Gof1MudadindaPlanet1Station13, Gof1MudadindaPlanet1Station14, Gof1MudadindaPlanet1Station15, Gof1MudadindaPlanet1Station16, Gof1MudadindaPlanet1Station17, Gof1MudadindaPlanet1Station18, Gof1MudadindaPlanet1Station19, Gof1MudadindaPlanet1Station20, Gof1MudadindaPlanet2Port, Gof1MudadindaPlanet2Landing, Gof1MudadindaPlanet2District, Gof1MudadindaPlanet2Reach, Gof1MudadindaPlanet2Harbor, Gof1MudadindaPlanet2Prime, Gof1MudadindaPlanet2Market, Gof1MudadindaPlanet2Heights, Gof1MudadindaPlanet2Station01, Gof1MudadindaPlanet2Station02, Gof1MudadindaPlanet2Station03, Gof1MudadindaPlanet2Station04, Gof1MudadindaPlanet2Station05, Gof1MudadindaPlanet2Station06, Gof1MudadindaPlanet2Station07, Gof1MudadindaPlanet2Station08, Gof1MudadindaPlanet2Station09, Gof1MudadindaPlanet2Station10, Gof1MudadindaPlanet2Station11, Gof1MudadindaPlanet2Station12, Gof1MudadindaPlanet2Station13, Gof1MudadindaPlanet2Station14, Gof1MudadindaPlanet2Station15, Gof1MudadindaPlanet2Station16, Gof1MudadindaPlanet2Station17, Gof1MudadindaPlanet2Station18, Gof1MudadindaPlanet2Station19, Gof1MudadindaPlanet2Station20, Gof1MudadindaPlanet3Port, Gof1MudadindaPlanet3Landing, Gof1MudadindaPlanet3District, Gof1MudadindaPlanet3Reach, Gof1MudadindaPlanet3Harbor, Gof1MudadindaPlanet3Prime, Gof1MudadindaPlanet3Market, Gof1MudadindaPlanet3Heights, Gof1MudadindaPlanet3Station01, Gof1MudadindaPlanet3Station02, Gof1MudadindaPlanet3Station03, Gof1MudadindaPlanet3Station04, Gof1MudadindaPlanet3Station05, Gof1MudadindaPlanet3Station06, Gof1MudadindaPlanet3Station07, Gof1MudadindaPlanet3Station08, Gof1MudadindaPlanet3Station09, Gof1MudadindaPlanet3Station10, Gof1MudadindaPlanet3Station11, Gof1MudadindaPlanet3Station12, Gof1MudadindaPlanet3Station13, Gof1MudadindaPlanet3Station14, Gof1MudadindaPlanet3Station15, Gof1MudadindaPlanet3Station16, Gof1MudadindaPlanet3Station17, Gof1MudadindaPlanet3Station18, Gof1MudadindaPlanet3Station19, Gof1MudadindaPlanet3Station20, Gof1MarePlanet1Port, Gof1MarePlanet1Landing, Gof1MarePlanet1District, Gof1MarePlanet1Reach, Gof1MarePlanet1Harbor, Gof1MarePlanet1Prime, Gof1MarePlanet1Market, Gof1MarePlanet1Heights, Gof1MarePlanet1Station01, Gof1MarePlanet1Station02, Gof1MarePlanet1Station03, Gof1MarePlanet1Station04, Gof1MarePlanet1Station05, Gof1MarePlanet1Station06, Gof1MarePlanet1Station07, Gof1MarePlanet1Station08, Gof1MarePlanet1Station09, Gof1MarePlanet1Station10, Gof1MarePlanet1Station11, Gof1MarePlanet1Station12, Gof1MarePlanet1Station13, Gof1MarePlanet1Station14, Gof1MarePlanet1Station15, Gof1MarePlanet1Station16, Gof1MarePlanet1Station17, Gof1MarePlanet1Station18, Gof1MarePlanet1Station19, Gof1MarePlanet1Station20, Gof1MarePlanet2Port, Gof1MarePlanet2Landing, Gof1MarePlanet2District, Gof1MarePlanet2Reach, Gof1MarePlanet2Harbor, Gof1MarePlanet2Prime, Gof1MarePlanet2Market, Gof1MarePlanet2Heights, Gof1MarePlanet2Station01, Gof1MarePlanet2Station02, Gof1MarePlanet2Station03, Gof1MarePlanet2Station04, Gof1MarePlanet2Station05, Gof1MarePlanet2Station06, Gof1MarePlanet2Station07, Gof1MarePlanet2Station08, Gof1MarePlanet2Station09, Gof1MarePlanet2Station10, Gof1MarePlanet2Station11, Gof1MarePlanet2Station12, Gof1MarePlanet2Station13, Gof1MarePlanet2Station14, Gof1MarePlanet2Station15, Gof1MarePlanet2Station16, Gof1MarePlanet2Station17, Gof1MarePlanet2Station18, Gof1MarePlanet2Station19, Gof1MarePlanet2Station20, Gof1MitjaliPlanet1Port, Gof1MitjaliPlanet1Landing, Gof1MitjaliPlanet1District, Gof1MitjaliPlanet1Reach, Gof1MitjaliPlanet1Harbor, Gof1MitjaliPlanet1Prime, Gof1MitjaliPlanet1Market, Gof1MitjaliPlanet1Heights, Gof1MitjaliPlanet1Station01, Gof1MitjaliPlanet1Station02, Gof1MitjaliPlanet1Station03, Gof1MitjaliPlanet1Station04, Gof1MitjaliPlanet1Station05, Gof1MitjaliPlanet1Station06, Gof1MitjaliPlanet1Station07, Gof1MitjaliPlanet1Station08, Gof1MitjaliPlanet1Station09, Gof1MitjaliPlanet1Station10, Gof1MitjaliPlanet1Station11, Gof1MitjaliPlanet1Station12, Gof1MitjaliPlanet1Station13, Gof1MitjaliPlanet1Station14, Gof1MitjaliPlanet1Station15, Gof1MitjaliPlanet1Station16, Gof1MitjaliPlanet1Station17, Gof1MitjaliPlanet1Station18, Gof1MitjaliPlanet1Station19, Gof1MitjaliPlanet1Station20, Gof1MitjaliPlanet2Port, Gof1MitjaliPlanet2Landing, Gof1MitjaliPlanet2District, Gof1MitjaliPlanet2Reach, Gof1MitjaliPlanet2Harbor, Gof1MitjaliPlanet2Prime, Gof1MitjaliPlanet2Market, Gof1MitjaliPlanet2Heights, Gof1MitjaliPlanet2Station01, Gof1MitjaliPlanet2Station02, Gof1MitjaliPlanet2Station03, Gof1MitjaliPlanet2Station04, Gof1MitjaliPlanet2Station05, Gof1MitjaliPlanet2Station06, Gof1MitjaliPlanet2Station07, Gof1MitjaliPlanet2Station08, Gof1MitjaliPlanet2Station09, Gof1MitjaliPlanet2Station10, Gof1MitjaliPlanet2Station11, Gof1MitjaliPlanet2Station12, Gof1MitjaliPlanet2Station13, Gof1MitjaliPlanet2Station14, Gof1MitjaliPlanet2Station15, Gof1MitjaliPlanet2Station16, Gof1MitjaliPlanet2Station17, Gof1MitjaliPlanet2Station18, Gof1MitjaliPlanet2Station19, Gof1MitjaliPlanet2Station20, Gof1BuriamakoPort, Gof1BuriamakoLanding, Gof1BuriamakoDistrict, Gof1BuriamakoReach, Gof1BuriamakoHarbor, Gof1BuriamakoPrime, Gof1BuriamakoMarket, Gof1BuriamakoHeights, Gof1BuriamakoStation01, Gof1BuriamakoStation02, Gof1BuriamakoStation03, Gof1BuriamakoStation04, Gof1BuriamakoStation05, Gof1BuriamakoStation06, Gof1BuriamakoStation07, Gof1BuriamakoStation08, Gof1BuriamakoStation09, Gof1BuriamakoStation10, Gof1BuriamakoStation11, Gof1BuriamakoStation12, Gof1BuriamakoStation13, Gof1BuriamakoStation14, Gof1BuriamakoStation15, Gof1BuriamakoStation16, Gof1BuriamakoStation17, Gof1BuriamakoStation18, Gof1BuriamakoStation19, Gof1BuriamakoStation20, Gof1MurnmoromPlanet1Port, Gof1MurnmoromPlanet1Landing, Gof1MurnmoromPlanet1District, Gof1MurnmoromPlanet1Reach, Gof1MurnmoromPlanet1Harbor, Gof1MurnmoromPlanet1Prime, Gof1MurnmoromPlanet1Market, Gof1MurnmoromPlanet1Heights, Gof1MurnmoromPlanet1Station01, Gof1MurnmoromPlanet1Station02, Gof1MurnmoromPlanet1Station03, Gof1MurnmoromPlanet1Station04, Gof1MurnmoromPlanet1Station05, Gof1MurnmoromPlanet1Station06, Gof1MurnmoromPlanet1Station07, Gof1MurnmoromPlanet1Station08, Gof1MurnmoromPlanet1Station09, Gof1MurnmoromPlanet1Station10, Gof1MurnmoromPlanet1Station11, Gof1MurnmoromPlanet1Station12, Gof1MurnmoromPlanet1Station13, Gof1MurnmoromPlanet1Station14, Gof1MurnmoromPlanet1Station15, Gof1MurnmoromPlanet1Station16, Gof1MurnmoromPlanet1Station17, Gof1MurnmoromPlanet1Station18, Gof1MurnmoromPlanet1Station19, Gof1MurnmoromPlanet1Station20, Gof1MurnmoromPlanet2Port, Gof1MurnmoromPlanet2Landing, Gof1MurnmoromPlanet2District, Gof1MurnmoromPlanet2Reach, Gof1MurnmoromPlanet2Harbor, Gof1MurnmoromPlanet2Prime, Gof1MurnmoromPlanet2Market, Gof1MurnmoromPlanet2Heights, Gof1MurnmoromPlanet2Station01, Gof1MurnmoromPlanet2Station02, Gof1MurnmoromPlanet2Station03, Gof1MurnmoromPlanet2Station04, Gof1MurnmoromPlanet2Station05, Gof1MurnmoromPlanet2Station06, Gof1MurnmoromPlanet2Station07, Gof1MurnmoromPlanet2Station08, Gof1MurnmoromPlanet2Station09, Gof1MurnmoromPlanet2Station10, Gof1MurnmoromPlanet2Station11, Gof1MurnmoromPlanet2Station12, Gof1MurnmoromPlanet2Station13, Gof1MurnmoromPlanet2Station14, Gof1MurnmoromPlanet2Station15, Gof1MurnmoromPlanet2Station16, Gof1MurnmoromPlanet2Station17, Gof1MurnmoromPlanet2Station18, Gof1MurnmoromPlanet2Station19, Gof1MurnmoromPlanet2Station20, Gof1OogutjeriPlanet1Port, Gof1OogutjeriPlanet1Landing, Gof1OogutjeriPlanet1District, Gof1OogutjeriPlanet1Reach, Gof1OogutjeriPlanet1Harbor, Gof1OogutjeriPlanet1Prime, Gof1OogutjeriPlanet1Market, Gof1OogutjeriPlanet1Heights, Gof1OogutjeriPlanet1Station01, Gof1OogutjeriPlanet1Station02, Gof1OogutjeriPlanet1Station03, Gof1OogutjeriPlanet1Station04, Gof1OogutjeriPlanet1Station05, Gof1OogutjeriPlanet1Station06, Gof1OogutjeriPlanet1Station07, Gof1OogutjeriPlanet1Station08, Gof1OogutjeriPlanet1Station09, Gof1OogutjeriPlanet1Station10, Gof1OogutjeriPlanet1Station11, Gof1OogutjeriPlanet1Station12, Gof1OogutjeriPlanet1Station13, Gof1OogutjeriPlanet1Station14, Gof1OogutjeriPlanet1Station15, Gof1OogutjeriPlanet1Station16, Gof1OogutjeriPlanet1Station17, Gof1OogutjeriPlanet1Station18, Gof1OogutjeriPlanet1Station19, Gof1OogutjeriPlanet1Station20, Gof1OogutjeriPlanet2Port, Gof1OogutjeriPlanet2Landing, Gof1OogutjeriPlanet2District, Gof1OogutjeriPlanet2Reach, Gof1OogutjeriPlanet2Harbor, Gof1OogutjeriPlanet2Prime, Gof1OogutjeriPlanet2Market, Gof1OogutjeriPlanet2Heights, Gof1OogutjeriPlanet2Station01, Gof1OogutjeriPlanet2Station02, Gof1OogutjeriPlanet2Station03, Gof1OogutjeriPlanet2Station04, Gof1OogutjeriPlanet2Station05, Gof1OogutjeriPlanet2Station06, Gof1OogutjeriPlanet2Station07, Gof1OogutjeriPlanet2Station08, Gof1OogutjeriPlanet2Station09, Gof1OogutjeriPlanet2Station10, Gof1OogutjeriPlanet2Station11, Gof1OogutjeriPlanet2Station12, Gof1OogutjeriPlanet2Station13, Gof1OogutjeriPlanet2Station14, Gof1OogutjeriPlanet2Station15, Gof1OogutjeriPlanet2Station16, Gof1OogutjeriPlanet2Station17, Gof1OogutjeriPlanet2Station18, Gof1OogutjeriPlanet2Station19, Gof1OogutjeriPlanet2Station20, Gof1PeesovPlanet1Port, Gof1PeesovPlanet1Landing, Gof1PeesovPlanet1District, Gof1PeesovPlanet1Reach, Gof1PeesovPlanet1Harbor, Gof1PeesovPlanet1Prime, Gof1PeesovPlanet1Market, Gof1PeesovPlanet1Heights, Gof1PeesovPlanet1Station01, Gof1PeesovPlanet1Station02, Gof1PeesovPlanet1Station03, Gof1PeesovPlanet1Station04, Gof1PeesovPlanet1Station05, Gof1PeesovPlanet1Station06, Gof1PeesovPlanet1Station07, Gof1PeesovPlanet1Station08, Gof1PeesovPlanet1Station09, Gof1PeesovPlanet1Station10, Gof1PeesovPlanet1Station11, Gof1PeesovPlanet1Station12, Gof1PeesovPlanet1Station13, Gof1PeesovPlanet1Station14, Gof1PeesovPlanet1Station15, Gof1PeesovPlanet1Station16, Gof1PeesovPlanet1Station17, Gof1PeesovPlanet1Station18, Gof1PeesovPlanet1Station19, Gof1PeesovPlanet1Station20, Gof1PeesovPlanet2Port, Gof1PeesovPlanet2Landing, Gof1PeesovPlanet2District, Gof1PeesovPlanet2Reach, Gof1PeesovPlanet2Harbor, Gof1PeesovPlanet2Prime, Gof1PeesovPlanet2Market, Gof1PeesovPlanet2Heights, Gof1PeesovPlanet2Station01, Gof1PeesovPlanet2Station02, Gof1PeesovPlanet2Station03, Gof1PeesovPlanet2Station04, Gof1PeesovPlanet2Station05, Gof1PeesovPlanet2Station06, Gof1PeesovPlanet2Station07, Gof1PeesovPlanet2Station08, Gof1PeesovPlanet2Station09, Gof1PeesovPlanet2Station10, Gof1PeesovPlanet2Station11, Gof1PeesovPlanet2Station12, Gof1PeesovPlanet2Station13, Gof1PeesovPlanet2Station14, Gof1PeesovPlanet2Station15, Gof1PeesovPlanet2Station16, Gof1PeesovPlanet2Station17, Gof1PeesovPlanet2Station18, Gof1PeesovPlanet2Station19, Gof1PeesovPlanet2Station20, Gof1PeesovPlanet3Port, Gof1PeesovPlanet3Landing, Gof1PeesovPlanet3District, Gof1PeesovPlanet3Reach, Gof1PeesovPlanet3Harbor, Gof1PeesovPlanet3Prime, Gof1PeesovPlanet3Market, Gof1PeesovPlanet3Heights, Gof1PeesovPlanet3Station01, Gof1PeesovPlanet3Station02, Gof1PeesovPlanet3Station03, Gof1PeesovPlanet3Station04, Gof1PeesovPlanet3Station05, Gof1PeesovPlanet3Station06, Gof1PeesovPlanet3Station07, Gof1PeesovPlanet3Station08, Gof1PeesovPlanet3Station09, Gof1PeesovPlanet3Station10, Gof1PeesovPlanet3Station11, Gof1PeesovPlanet3Station12, Gof1PeesovPlanet3Station13, Gof1PeesovPlanet3Station14, Gof1PeesovPlanet3Station15, Gof1PeesovPlanet3Station16, Gof1PeesovPlanet3Station17, Gof1PeesovPlanet3Station18, Gof1PeesovPlanet3Station19, Gof1PeesovPlanet3Station20, Gof1MuriPlanet1Port, Gof1MuriPlanet1Landing, Gof1MuriPlanet1District, Gof1MuriPlanet1Reach, Gof1MuriPlanet1Harbor, Gof1MuriPlanet1Prime, Gof1MuriPlanet1Market, Gof1MuriPlanet1Heights, Gof1MuriPlanet1Station01, Gof1MuriPlanet1Station02, Gof1MuriPlanet1Station03, Gof1MuriPlanet1Station04, Gof1MuriPlanet1Station05, Gof1MuriPlanet1Station06, Gof1MuriPlanet1Station07, Gof1MuriPlanet1Station08, Gof1MuriPlanet1Station09, Gof1MuriPlanet1Station10, Gof1MuriPlanet1Station11, Gof1MuriPlanet1Station12, Gof1MuriPlanet1Station13, Gof1MuriPlanet1Station14, Gof1MuriPlanet1Station15, Gof1MuriPlanet1Station16, Gof1MuriPlanet1Station17, Gof1MuriPlanet1Station18, Gof1MuriPlanet1Station19, Gof1MuriPlanet1Station20, Gof1MuriPlanet2Port, Gof1MuriPlanet2Landing, Gof1MuriPlanet2District, Gof1MuriPlanet2Reach, Gof1MuriPlanet2Harbor, Gof1MuriPlanet2Prime, Gof1MuriPlanet2Market, Gof1MuriPlanet2Heights, Gof1MuriPlanet2Station01, Gof1MuriPlanet2Station02, Gof1MuriPlanet2Station03, Gof1MuriPlanet2Station04, Gof1MuriPlanet2Station05, Gof1MuriPlanet2Station06, Gof1MuriPlanet2Station07, Gof1MuriPlanet2Station08, Gof1MuriPlanet2Station09, Gof1MuriPlanet2Station10, Gof1MuriPlanet2Station11, Gof1MuriPlanet2Station12, Gof1MuriPlanet2Station13, Gof1MuriPlanet2Station14, Gof1MuriPlanet2Station15, Gof1MuriPlanet2Station16, Gof1MuriPlanet2Station17, Gof1MuriPlanet2Station18, Gof1MuriPlanet2Station19, Gof1MuriPlanet2Station20, Gof1TorosPlanet1Port, Gof1TorosPlanet1Landing, Gof1TorosPlanet1District, Gof1TorosPlanet1Reach, Gof1TorosPlanet1Harbor, Gof1TorosPlanet1Prime, Gof1TorosPlanet1Market, Gof1TorosPlanet1Heights, Gof1TorosPlanet1Station01, Gof1TorosPlanet1Station02, Gof1TorosPlanet1Station03, Gof1TorosPlanet1Station04, Gof1TorosPlanet1Station05, Gof1TorosPlanet1Station06, Gof1TorosPlanet1Station07, Gof1TorosPlanet1Station08, Gof1TorosPlanet1Station09, Gof1TorosPlanet1Station10, Gof1TorosPlanet1Station11, Gof1TorosPlanet1Station12, Gof1TorosPlanet1Station13, Gof1TorosPlanet1Station14, Gof1TorosPlanet1Station15, Gof1TorosPlanet1Station16, Gof1TorosPlanet1Station17, Gof1TorosPlanet1Station18, Gof1TorosPlanet1Station19, Gof1TorosPlanet1Station20, Gof1TorosPlanet2Port, Gof1TorosPlanet2Landing, Gof1TorosPlanet2District, Gof1TorosPlanet2Reach, Gof1TorosPlanet2Harbor, Gof1TorosPlanet2Prime, Gof1TorosPlanet2Market, Gof1TorosPlanet2Heights, Gof1TorosPlanet2Station01, Gof1TorosPlanet2Station02, Gof1TorosPlanet2Station03, Gof1TorosPlanet2Station04, Gof1TorosPlanet2Station05, Gof1TorosPlanet2Station06, Gof1TorosPlanet2Station07, Gof1TorosPlanet2Station08, Gof1TorosPlanet2Station09, Gof1TorosPlanet2Station10, Gof1TorosPlanet2Station11, Gof1TorosPlanet2Station12, Gof1TorosPlanet2Station13, Gof1TorosPlanet2Station14, Gof1TorosPlanet2Station15, Gof1TorosPlanet2Station16, Gof1TorosPlanet2Station17, Gof1TorosPlanet2Station18, Gof1TorosPlanet2Station19, Gof1TorosPlanet2Station20, Gof1KudijeyaPort, Gof1KudijeyaLanding, Gof1KudijeyaDistrict, Gof1KudijeyaReach, Gof1KudijeyaHarbor, Gof1KudijeyaPrime, Gof1KudijeyaMarket, Gof1KudijeyaHeights, Gof1KudijeyaStation01, Gof1KudijeyaStation02, Gof1KudijeyaStation03, Gof1KudijeyaStation04, Gof1KudijeyaStation05, Gof1KudijeyaStation06, Gof1KudijeyaStation07, Gof1KudijeyaStation08, Gof1KudijeyaStation09, Gof1KudijeyaStation10, Gof1KudijeyaStation11, Gof1KudijeyaStation12, Gof1KudijeyaStation13, Gof1KudijeyaStation14, Gof1KudijeyaStation15, Gof1KudijeyaStation16, Gof1KudijeyaStation17, Gof1KudijeyaStation18, Gof1KudijeyaStation19, Gof1KudijeyaStation20, Gof1MurraparaPlanet1Port, Gof1MurraparaPlanet1Landing, Gof1MurraparaPlanet1District, Gof1MurraparaPlanet1Reach, Gof1MurraparaPlanet1Harbor, Gof1MurraparaPlanet1Prime, Gof1MurraparaPlanet1Market, Gof1MurraparaPlanet1Heights, Gof1MurraparaPlanet1Station01, Gof1MurraparaPlanet1Station02, Gof1MurraparaPlanet1Station03, Gof1MurraparaPlanet1Station04, Gof1MurraparaPlanet1Station05, Gof1MurraparaPlanet1Station06, Gof1MurraparaPlanet1Station07, Gof1MurraparaPlanet1Station08, Gof1MurraparaPlanet1Station09, Gof1MurraparaPlanet1Station10, Gof1MurraparaPlanet1Station11, Gof1MurraparaPlanet1Station12, Gof1MurraparaPlanet1Station13, Gof1MurraparaPlanet1Station14, Gof1MurraparaPlanet1Station15, Gof1MurraparaPlanet1Station16, Gof1MurraparaPlanet1Station17, Gof1MurraparaPlanet1Station18, Gof1MurraparaPlanet1Station19, Gof1MurraparaPlanet1Station20, Gof1MurraparaPlanet2Port, Gof1MurraparaPlanet2Landing, Gof1MurraparaPlanet2District, Gof1MurraparaPlanet2Reach, Gof1MurraparaPlanet2Harbor, Gof1MurraparaPlanet2Prime, Gof1MurraparaPlanet2Market, Gof1MurraparaPlanet2Heights, Gof1MurraparaPlanet2Station01, Gof1MurraparaPlanet2Station02, Gof1MurraparaPlanet2Station03, Gof1MurraparaPlanet2Station04, Gof1MurraparaPlanet2Station05, Gof1MurraparaPlanet2Station06, Gof1MurraparaPlanet2Station07, Gof1MurraparaPlanet2Station08, Gof1MurraparaPlanet2Station09, Gof1MurraparaPlanet2Station10, Gof1MurraparaPlanet2Station11, Gof1MurraparaPlanet2Station12, Gof1MurraparaPlanet2Station13, Gof1MurraparaPlanet2Station14, Gof1MurraparaPlanet2Station15, Gof1MurraparaPlanet2Station16, Gof1MurraparaPlanet2Station17, Gof1MurraparaPlanet2Station18, Gof1MurraparaPlanet2Station19, Gof1MurraparaPlanet2Station20, Gof1MurraparaPlanet3Port, Gof1MurraparaPlanet3Landing, Gof1MurraparaPlanet3District, Gof1MurraparaPlanet3Reach, Gof1MurraparaPlanet3Harbor, Gof1MurraparaPlanet3Prime, Gof1MurraparaPlanet3Market, Gof1MurraparaPlanet3Heights, Gof1MurraparaPlanet3Station01, Gof1MurraparaPlanet3Station02, Gof1MurraparaPlanet3Station03, Gof1MurraparaPlanet3Station04, Gof1MurraparaPlanet3Station05, Gof1MurraparaPlanet3Station06, Gof1MurraparaPlanet3Station07, Gof1MurraparaPlanet3Station08, Gof1MurraparaPlanet3Station09, Gof1MurraparaPlanet3Station10, Gof1MurraparaPlanet3Station11, Gof1MurraparaPlanet3Station12, Gof1MurraparaPlanet3Station13, Gof1MurraparaPlanet3Station14, Gof1MurraparaPlanet3Station15, Gof1MurraparaPlanet3Station16, Gof1MurraparaPlanet3Station17, Gof1MurraparaPlanet3Station18, Gof1MurraparaPlanet3Station19, Gof1MurraparaPlanet3Station20, Gof1NumbegoPlanet1Port, Gof1NumbegoPlanet1Landing, Gof1NumbegoPlanet1District, Gof1NumbegoPlanet1Reach, Gof1NumbegoPlanet1Harbor, Gof1NumbegoPlanet1Prime, Gof1NumbegoPlanet1Market, Gof1NumbegoPlanet1Heights, Gof1NumbegoPlanet1Station01, Gof1NumbegoPlanet1Station02, Gof1NumbegoPlanet1Station03, Gof1NumbegoPlanet1Station04, Gof1NumbegoPlanet1Station05, Gof1NumbegoPlanet1Station06, Gof1NumbegoPlanet1Station07, Gof1NumbegoPlanet1Station08, Gof1NumbegoPlanet1Station09, Gof1NumbegoPlanet1Station10, Gof1NumbegoPlanet1Station11, Gof1NumbegoPlanet1Station12, Gof1NumbegoPlanet1Station13, Gof1NumbegoPlanet1Station14, Gof1NumbegoPlanet1Station15, Gof1NumbegoPlanet1Station16, Gof1NumbegoPlanet1Station17, Gof1NumbegoPlanet1Station18, Gof1NumbegoPlanet1Station19, Gof1NumbegoPlanet1Station20, Gof1NumbegoPlanet2Port, Gof1NumbegoPlanet2Landing, Gof1NumbegoPlanet2District, Gof1NumbegoPlanet2Reach, Gof1NumbegoPlanet2Harbor, Gof1NumbegoPlanet2Prime, Gof1NumbegoPlanet2Market, Gof1NumbegoPlanet2Heights, Gof1NumbegoPlanet2Station01, Gof1NumbegoPlanet2Station02, Gof1NumbegoPlanet2Station03, Gof1NumbegoPlanet2Station04, Gof1NumbegoPlanet2Station05, Gof1NumbegoPlanet2Station06, Gof1NumbegoPlanet2Station07, Gof1NumbegoPlanet2Station08, Gof1NumbegoPlanet2Station09, Gof1NumbegoPlanet2Station10, Gof1NumbegoPlanet2Station11, Gof1NumbegoPlanet2Station12, Gof1NumbegoPlanet2Station13, Gof1NumbegoPlanet2Station14, Gof1NumbegoPlanet2Station15, Gof1NumbegoPlanet2Station16, Gof1NumbegoPlanet2Station17, Gof1NumbegoPlanet2Station18, Gof1NumbegoPlanet2Station19, Gof1NumbegoPlanet2Station20, Gof1NumbegoPlanet3Port, Gof1NumbegoPlanet3Landing, Gof1NumbegoPlanet3District, Gof1NumbegoPlanet3Reach, Gof1NumbegoPlanet3Harbor, Gof1NumbegoPlanet3Prime, Gof1NumbegoPlanet3Market, Gof1NumbegoPlanet3Heights, Gof1NumbegoPlanet3Station01, Gof1NumbegoPlanet3Station02, Gof1NumbegoPlanet3Station03, Gof1NumbegoPlanet3Station04, Gof1NumbegoPlanet3Station05, Gof1NumbegoPlanet3Station06, Gof1NumbegoPlanet3Station07, Gof1NumbegoPlanet3Station08, Gof1NumbegoPlanet3Station09, Gof1NumbegoPlanet3Station10, Gof1NumbegoPlanet3Station11, Gof1NumbegoPlanet3Station12, Gof1NumbegoPlanet3Station13, Gof1NumbegoPlanet3Station14, Gof1NumbegoPlanet3Station15, Gof1NumbegoPlanet3Station16, Gof1NumbegoPlanet3Station17, Gof1NumbegoPlanet3Station18, Gof1NumbegoPlanet3Station19, Gof1NumbegoPlanet3Station20, Gof1ZaiphabPlanet1Port, Gof1ZaiphabPlanet1Landing, Gof1ZaiphabPlanet1District, Gof1ZaiphabPlanet1Reach, Gof1ZaiphabPlanet1Harbor, Gof1ZaiphabPlanet1Prime, Gof1ZaiphabPlanet1Market, Gof1ZaiphabPlanet1Heights, Gof1ZaiphabPlanet1Station01, Gof1ZaiphabPlanet1Station02, Gof1ZaiphabPlanet1Station03, Gof1ZaiphabPlanet1Station04, Gof1ZaiphabPlanet1Station05, Gof1ZaiphabPlanet1Station06, Gof1ZaiphabPlanet1Station07, Gof1ZaiphabPlanet1Station08, Gof1ZaiphabPlanet1Station09, Gof1ZaiphabPlanet1Station10, Gof1ZaiphabPlanet1Station11, Gof1ZaiphabPlanet1Station12, Gof1ZaiphabPlanet1Station13, Gof1ZaiphabPlanet1Station14, Gof1ZaiphabPlanet1Station15, Gof1ZaiphabPlanet1Station16, Gof1ZaiphabPlanet1Station17, Gof1ZaiphabPlanet1Station18, Gof1ZaiphabPlanet1Station19, Gof1ZaiphabPlanet1Station20, Gof1ZaiphabPlanet2Port, Gof1ZaiphabPlanet2Landing, Gof1ZaiphabPlanet2District, Gof1ZaiphabPlanet2Reach, Gof1ZaiphabPlanet2Harbor, Gof1ZaiphabPlanet2Prime, Gof1ZaiphabPlanet2Market, Gof1ZaiphabPlanet2Heights, Gof1ZaiphabPlanet2Station01, Gof1ZaiphabPlanet2Station02, Gof1ZaiphabPlanet2Station03, Gof1ZaiphabPlanet2Station04, Gof1ZaiphabPlanet2Station05, Gof1ZaiphabPlanet2Station06, Gof1ZaiphabPlanet2Station07, Gof1ZaiphabPlanet2Station08, Gof1ZaiphabPlanet2Station09, Gof1ZaiphabPlanet2Station10, Gof1ZaiphabPlanet2Station11, Gof1ZaiphabPlanet2Station12, Gof1ZaiphabPlanet2Station13, Gof1ZaiphabPlanet2Station14, Gof1ZaiphabPlanet2Station15, Gof1ZaiphabPlanet2Station16, Gof1ZaiphabPlanet2Station17, Gof1ZaiphabPlanet2Station18, Gof1ZaiphabPlanet2Station19, Gof1ZaiphabPlanet2Station20, Gof1MitiuPlanet1Port, Gof1MitiuPlanet1Landing, Gof1MitiuPlanet1District, Gof1MitiuPlanet1Reach, Gof1MitiuPlanet1Harbor, Gof1MitiuPlanet1Prime, Gof1MitiuPlanet1Market, Gof1MitiuPlanet1Heights, Gof1MitiuPlanet1Station01, Gof1MitiuPlanet1Station02, Gof1MitiuPlanet1Station03, Gof1MitiuPlanet1Station04, Gof1MitiuPlanet1Station05, Gof1MitiuPlanet1Station06, Gof1MitiuPlanet1Station07, Gof1MitiuPlanet1Station08, Gof1MitiuPlanet1Station09, Gof1MitiuPlanet1Station10, Gof1MitiuPlanet1Station11, Gof1MitiuPlanet1Station12, Gof1MitiuPlanet1Station13, Gof1MitiuPlanet1Station14, Gof1MitiuPlanet1Station15, Gof1MitiuPlanet1Station16, Gof1MitiuPlanet1Station17, Gof1MitiuPlanet1Station18, Gof1MitiuPlanet1Station19, Gof1MitiuPlanet1Station20, Gof1MitiuPlanet2Port, Gof1MitiuPlanet2Landing, Gof1MitiuPlanet2District, Gof1MitiuPlanet2Reach, Gof1MitiuPlanet2Harbor, Gof1MitiuPlanet2Prime, Gof1MitiuPlanet2Market, Gof1MitiuPlanet2Heights, Gof1MitiuPlanet2Station01, Gof1MitiuPlanet2Station02, Gof1MitiuPlanet2Station03, Gof1MitiuPlanet2Station04, Gof1MitiuPlanet2Station05, Gof1MitiuPlanet2Station06, Gof1MitiuPlanet2Station07, Gof1MitiuPlanet2Station08, Gof1MitiuPlanet2Station09, Gof1MitiuPlanet2Station10, Gof1MitiuPlanet2Station11, Gof1MitiuPlanet2Station12, Gof1MitiuPlanet2Station13, Gof1MitiuPlanet2Station14, Gof1MitiuPlanet2Station15, Gof1MitiuPlanet2Station16, Gof1MitiuPlanet2Station17, Gof1MitiuPlanet2Station18, Gof1MitiuPlanet2Station19, Gof1MitiuPlanet2Station20, Gof1MitiuPlanet3Port, Gof1MitiuPlanet3Landing, Gof1MitiuPlanet3District, Gof1MitiuPlanet3Reach, Gof1MitiuPlanet3Harbor, Gof1MitiuPlanet3Prime, Gof1MitiuPlanet3Market, Gof1MitiuPlanet3Heights, Gof1MitiuPlanet3Station01, Gof1MitiuPlanet3Station02, Gof1MitiuPlanet3Station03, Gof1MitiuPlanet3Station04, Gof1MitiuPlanet3Station05, Gof1MitiuPlanet3Station06, Gof1MitiuPlanet3Station07, Gof1MitiuPlanet3Station08, Gof1MitiuPlanet3Station09, Gof1MitiuPlanet3Station10, Gof1MitiuPlanet3Station11, Gof1MitiuPlanet3Station12, Gof1MitiuPlanet3Station13, Gof1MitiuPlanet3Station14, Gof1MitiuPlanet3Station15, Gof1MitiuPlanet3Station16, Gof1MitiuPlanet3Station17, Gof1MitiuPlanet3Station18, Gof1MitiuPlanet3Station19, Gof1MitiuPlanet3Station20, Gof1MitiuPlanet4Port, Gof1MitiuPlanet4Landing, Gof1MitiuPlanet4District, Gof1MitiuPlanet4Reach, Gof1MitiuPlanet4Harbor, Gof1MitiuPlanet4Prime, Gof1MitiuPlanet4Market, Gof1MitiuPlanet4Heights, Gof1MitiuPlanet4Station01, Gof1MitiuPlanet4Station02, Gof1MitiuPlanet4Station03, Gof1MitiuPlanet4Station04, Gof1MitiuPlanet4Station05, Gof1MitiuPlanet4Station06, Gof1MitiuPlanet4Station07, Gof1MitiuPlanet4Station08, Gof1MitiuPlanet4Station09, Gof1MitiuPlanet4Station10, Gof1MitiuPlanet4Station11, Gof1MitiuPlanet4Station12, Gof1MitiuPlanet4Station13, Gof1MitiuPlanet4Station14, Gof1MitiuPlanet4Station15, Gof1MitiuPlanet4Station16, Gof1MitiuPlanet4Station17, Gof1MitiuPlanet4Station18, Gof1MitiuPlanet4Station19, Gof1MitiuPlanet4Station20, Gof1UnkoriallPlanet1Port, Gof1UnkoriallPlanet1Landing, Gof1UnkoriallPlanet1District, Gof1UnkoriallPlanet1Reach, Gof1UnkoriallPlanet1Harbor, Gof1UnkoriallPlanet1Prime, Gof1UnkoriallPlanet1Market, Gof1UnkoriallPlanet1Heights, Gof1UnkoriallPlanet1Station01, Gof1UnkoriallPlanet1Station02, Gof1UnkoriallPlanet1Station03, Gof1UnkoriallPlanet1Station04, Gof1UnkoriallPlanet1Station05, Gof1UnkoriallPlanet1Station06, Gof1UnkoriallPlanet1Station07, Gof1UnkoriallPlanet1Station08, Gof1UnkoriallPlanet1Station09, Gof1UnkoriallPlanet1Station10, Gof1UnkoriallPlanet1Station11, Gof1UnkoriallPlanet1Station12, Gof1UnkoriallPlanet1Station13, Gof1UnkoriallPlanet1Station14, Gof1UnkoriallPlanet1Station15, Gof1UnkoriallPlanet1Station16, Gof1UnkoriallPlanet1Station17, Gof1UnkoriallPlanet1Station18, Gof1UnkoriallPlanet1Station19, Gof1UnkoriallPlanet1Station20, Gof1UnkoriallPlanet2Port, Gof1UnkoriallPlanet2Landing, Gof1UnkoriallPlanet2District, Gof1UnkoriallPlanet2Reach, Gof1UnkoriallPlanet2Harbor, Gof1UnkoriallPlanet2Prime, Gof1UnkoriallPlanet2Market, Gof1UnkoriallPlanet2Heights, Gof1UnkoriallPlanet2Station01, Gof1UnkoriallPlanet2Station02, Gof1UnkoriallPlanet2Station03, Gof1UnkoriallPlanet2Station04, Gof1UnkoriallPlanet2Station05, Gof1UnkoriallPlanet2Station06, Gof1UnkoriallPlanet2Station07, Gof1UnkoriallPlanet2Station08, Gof1UnkoriallPlanet2Station09, Gof1UnkoriallPlanet2Station10, Gof1UnkoriallPlanet2Station11, Gof1UnkoriallPlanet2Station12, Gof1UnkoriallPlanet2Station13, Gof1UnkoriallPlanet2Station14, Gof1UnkoriallPlanet2Station15, Gof1UnkoriallPlanet2Station16, Gof1UnkoriallPlanet2Station17, Gof1UnkoriallPlanet2Station18, Gof1UnkoriallPlanet2Station19, Gof1UnkoriallPlanet2Station20, Gof1UnkoriallPlanet3Port, Gof1UnkoriallPlanet3Landing, Gof1UnkoriallPlanet3District, Gof1UnkoriallPlanet3Reach, Gof1UnkoriallPlanet3Harbor, Gof1UnkoriallPlanet3Prime, Gof1UnkoriallPlanet3Market, Gof1UnkoriallPlanet3Heights, Gof1UnkoriallPlanet3Station01, Gof1UnkoriallPlanet3Station02, Gof1UnkoriallPlanet3Station03, Gof1UnkoriallPlanet3Station04, Gof1UnkoriallPlanet3Station05, Gof1UnkoriallPlanet3Station06, Gof1UnkoriallPlanet3Station07, Gof1UnkoriallPlanet3Station08, Gof1UnkoriallPlanet3Station09, Gof1UnkoriallPlanet3Station10, Gof1UnkoriallPlanet3Station11, Gof1UnkoriallPlanet3Station12, Gof1UnkoriallPlanet3Station13, Gof1UnkoriallPlanet3Station14, Gof1UnkoriallPlanet3Station15, Gof1UnkoriallPlanet3Station16, Gof1UnkoriallPlanet3Station17, Gof1UnkoriallPlanet3Station18, Gof1UnkoriallPlanet3Station19, Gof1UnkoriallPlanet3Station20, Gof1UnkoriallPlanet4Port, Gof1UnkoriallPlanet4Landing, Gof1UnkoriallPlanet4District, Gof1UnkoriallPlanet4Reach, Gof1UnkoriallPlanet4Harbor, Gof1UnkoriallPlanet4Prime, Gof1UnkoriallPlanet4Market, Gof1UnkoriallPlanet4Heights, Gof1UnkoriallPlanet4Station01, Gof1UnkoriallPlanet4Station02, Gof1UnkoriallPlanet4Station03, Gof1UnkoriallPlanet4Station04, Gof1UnkoriallPlanet4Station05, Gof1UnkoriallPlanet4Station06, Gof1UnkoriallPlanet4Station07, Gof1UnkoriallPlanet4Station08, Gof1UnkoriallPlanet4Station09, Gof1UnkoriallPlanet4Station10, Gof1UnkoriallPlanet4Station11, Gof1UnkoriallPlanet4Station12, Gof1UnkoriallPlanet4Station13, Gof1UnkoriallPlanet4Station14, Gof1UnkoriallPlanet4Station15, Gof1UnkoriallPlanet4Station16, Gof1UnkoriallPlanet4Station17, Gof1UnkoriallPlanet4Station18, Gof1UnkoriallPlanet4Station19, Gof1UnkoriallPlanet4Station20, Gof1MurraongePort, Gof1MurraongeLanding, Gof1MurraongeDistrict, Gof1MurraongeReach, Gof1MurraongeHarbor, Gof1MurraongePrime, Gof1MurraongeMarket, Gof1MurraongeHeights, Gof1MurraongeStation01, Gof1MurraongeStation02, Gof1MurraongeStation03, Gof1MurraongeStation04, Gof1MurraongeStation05, Gof1MurraongeStation06, Gof1MurraongeStation07, Gof1MurraongeStation08, Gof1MurraongeStation09, Gof1MurraongeStation10, Gof1MurraongeStation11, Gof1MurraongeStation12, Gof1MurraongeStation13, Gof1MurraongeStation14, Gof1MurraongeStation15, Gof1MurraongeStation16, Gof1MurraongeStation17, Gof1MurraongeStation18, Gof1MurraongeStation19, Gof1MurraongeStation20, Gof1OuduaraonPlanet1Port, Gof1OuduaraonPlanet1Landing, Gof1OuduaraonPlanet1District, Gof1OuduaraonPlanet1Reach, Gof1OuduaraonPlanet1Harbor, Gof1OuduaraonPlanet1Prime, Gof1OuduaraonPlanet1Market, Gof1OuduaraonPlanet1Heights, Gof1OuduaraonPlanet1Station01, Gof1OuduaraonPlanet1Station02, Gof1OuduaraonPlanet1Station03, Gof1OuduaraonPlanet1Station04, Gof1OuduaraonPlanet1Station05, Gof1OuduaraonPlanet1Station06, Gof1OuduaraonPlanet1Station07, Gof1OuduaraonPlanet1Station08, Gof1OuduaraonPlanet1Station09, Gof1OuduaraonPlanet1Station10, Gof1OuduaraonPlanet1Station11, Gof1OuduaraonPlanet1Station12, Gof1OuduaraonPlanet1Station13, Gof1OuduaraonPlanet1Station14, Gof1OuduaraonPlanet1Station15, Gof1OuduaraonPlanet1Station16, Gof1OuduaraonPlanet1Station17, Gof1OuduaraonPlanet1Station18, Gof1OuduaraonPlanet1Station19, Gof1OuduaraonPlanet1Station20, Gof1OuduaraonPlanet2Port, Gof1OuduaraonPlanet2Landing, Gof1OuduaraonPlanet2District, Gof1OuduaraonPlanet2Reach, Gof1OuduaraonPlanet2Harbor, Gof1OuduaraonPlanet2Prime, Gof1OuduaraonPlanet2Market, Gof1OuduaraonPlanet2Heights, Gof1OuduaraonPlanet2Station01, Gof1OuduaraonPlanet2Station02, Gof1OuduaraonPlanet2Station03, Gof1OuduaraonPlanet2Station04, Gof1OuduaraonPlanet2Station05, Gof1OuduaraonPlanet2Station06, Gof1OuduaraonPlanet2Station07, Gof1OuduaraonPlanet2Station08, Gof1OuduaraonPlanet2Station09, Gof1OuduaraonPlanet2Station10, Gof1OuduaraonPlanet2Station11, Gof1OuduaraonPlanet2Station12, Gof1OuduaraonPlanet2Station13, Gof1OuduaraonPlanet2Station14, Gof1OuduaraonPlanet2Station15, Gof1OuduaraonPlanet2Station16, Gof1OuduaraonPlanet2Station17, Gof1OuduaraonPlanet2Station18, Gof1OuduaraonPlanet2Station19, Gof1OuduaraonPlanet2Station20, Gof1UngbuPlanet1Port, Gof1UngbuPlanet1Landing, Gof1UngbuPlanet1District, Gof1UngbuPlanet1Reach, Gof1UngbuPlanet1Harbor, Gof1UngbuPlanet1Prime, Gof1UngbuPlanet1Market, Gof1UngbuPlanet1Heights, Gof1UngbuPlanet1Station01, Gof1UngbuPlanet1Station02, Gof1UngbuPlanet1Station03, Gof1UngbuPlanet1Station04, Gof1UngbuPlanet1Station05, Gof1UngbuPlanet1Station06, Gof1UngbuPlanet1Station07, Gof1UngbuPlanet1Station08, Gof1UngbuPlanet1Station09, Gof1UngbuPlanet1Station10, Gof1UngbuPlanet1Station11, Gof1UngbuPlanet1Station12, Gof1UngbuPlanet1Station13, Gof1UngbuPlanet1Station14, Gof1UngbuPlanet1Station15, Gof1UngbuPlanet1Station16, Gof1UngbuPlanet1Station17, Gof1UngbuPlanet1Station18, Gof1UngbuPlanet1Station19, Gof1UngbuPlanet1Station20, Gof1UngbuPlanet2Port, Gof1UngbuPlanet2Landing, Gof1UngbuPlanet2District, Gof1UngbuPlanet2Reach, Gof1UngbuPlanet2Harbor, Gof1UngbuPlanet2Prime, Gof1UngbuPlanet2Market, Gof1UngbuPlanet2Heights, Gof1UngbuPlanet2Station01, Gof1UngbuPlanet2Station02, Gof1UngbuPlanet2Station03, Gof1UngbuPlanet2Station04, Gof1UngbuPlanet2Station05, Gof1UngbuPlanet2Station06, Gof1UngbuPlanet2Station07, Gof1UngbuPlanet2Station08, Gof1UngbuPlanet2Station09, Gof1UngbuPlanet2Station10, Gof1UngbuPlanet2Station11, Gof1UngbuPlanet2Station12, Gof1UngbuPlanet2Station13, Gof1UngbuPlanet2Station14, Gof1UngbuPlanet2Station15, Gof1UngbuPlanet2Station16, Gof1UngbuPlanet2Station17, Gof1UngbuPlanet2Station18, Gof1UngbuPlanet2Station19, Gof1UngbuPlanet2Station20, Gof1InniuPort, Gof1InniuLanding, Gof1InniuDistrict, Gof1InniuReach, Gof1InniuHarbor, Gof1InniuPrime, Gof1InniuMarket, Gof1InniuHeights, Gof1InniuStation01, Gof1InniuStation02, Gof1InniuStation03, Gof1InniuStation04, Gof1InniuStation05, Gof1InniuStation06, Gof1InniuStation07, Gof1InniuStation08, Gof1InniuStation09, Gof1InniuStation10, Gof1InniuStation11, Gof1InniuStation12, Gof1InniuStation13, Gof1InniuStation14, Gof1InniuStation15, Gof1InniuStation16, Gof1InniuStation17, Gof1InniuStation18, Gof1InniuStation19, Gof1InniuStation20, Gof1NumPlanet1Port, Gof1NumPlanet1Landing, Gof1NumPlanet1District, Gof1NumPlanet1Reach, Gof1NumPlanet1Harbor, Gof1NumPlanet1Prime, Gof1NumPlanet1Market, Gof1NumPlanet1Heights, Gof1NumPlanet1Station01, Gof1NumPlanet1Station02, Gof1NumPlanet1Station03, Gof1NumPlanet1Station04, Gof1NumPlanet1Station05, Gof1NumPlanet1Station06, Gof1NumPlanet1Station07, Gof1NumPlanet1Station08, Gof1NumPlanet1Station09, Gof1NumPlanet1Station10, Gof1NumPlanet1Station11, Gof1NumPlanet1Station12, Gof1NumPlanet1Station13, Gof1NumPlanet1Station14, Gof1NumPlanet1Station15, Gof1NumPlanet1Station16, Gof1NumPlanet1Station17, Gof1NumPlanet1Station18, Gof1NumPlanet1Station19, Gof1NumPlanet1Station20, Gof1NumPlanet2Port, Gof1NumPlanet2Landing, Gof1NumPlanet2District, Gof1NumPlanet2Reach, Gof1NumPlanet2Harbor, Gof1NumPlanet2Prime, Gof1NumPlanet2Market, Gof1NumPlanet2Heights, Gof1NumPlanet2Station01, Gof1NumPlanet2Station02, Gof1NumPlanet2Station03, Gof1NumPlanet2Station04, Gof1NumPlanet2Station05, Gof1NumPlanet2Station06, Gof1NumPlanet2Station07, Gof1NumPlanet2Station08, Gof1NumPlanet2Station09, Gof1NumPlanet2Station10, Gof1NumPlanet2Station11, Gof1NumPlanet2Station12, Gof1NumPlanet2Station13, Gof1NumPlanet2Station14, Gof1NumPlanet2Station15, Gof1NumPlanet2Station16, Gof1NumPlanet2Station17, Gof1NumPlanet2Station18, Gof1NumPlanet2Station19, Gof1NumPlanet2Station20, Gof1NumPlanet3Port, Gof1NumPlanet3Landing, Gof1NumPlanet3District, Gof1NumPlanet3Reach, Gof1NumPlanet3Harbor, Gof1NumPlanet3Prime, Gof1NumPlanet3Market, Gof1NumPlanet3Heights, Gof1NumPlanet3Station01, Gof1NumPlanet3Station02, Gof1NumPlanet3Station03, Gof1NumPlanet3Station04, Gof1NumPlanet3Station05, Gof1NumPlanet3Station06, Gof1NumPlanet3Station07, Gof1NumPlanet3Station08, Gof1NumPlanet3Station09, Gof1NumPlanet3Station10, Gof1NumPlanet3Station11, Gof1NumPlanet3Station12, Gof1NumPlanet3Station13, Gof1NumPlanet3Station14, Gof1NumPlanet3Station15, Gof1NumPlanet3Station16, Gof1NumPlanet3Station17, Gof1NumPlanet3Station18, Gof1NumPlanet3Station19, Gof1NumPlanet3Station20, Gof1KopereyaPlanet1Port, Gof1KopereyaPlanet1Landing, Gof1KopereyaPlanet1District, Gof1KopereyaPlanet1Reach, Gof1KopereyaPlanet1Harbor, Gof1KopereyaPlanet1Prime, Gof1KopereyaPlanet1Market, Gof1KopereyaPlanet1Heights, Gof1KopereyaPlanet1Station01, Gof1KopereyaPlanet1Station02, Gof1KopereyaPlanet1Station03, Gof1KopereyaPlanet1Station04, Gof1KopereyaPlanet1Station05, Gof1KopereyaPlanet1Station06, Gof1KopereyaPlanet1Station07, Gof1KopereyaPlanet1Station08, Gof1KopereyaPlanet1Station09, Gof1KopereyaPlanet1Station10, Gof1KopereyaPlanet1Station11, Gof1KopereyaPlanet1Station12, Gof1KopereyaPlanet1Station13, Gof1KopereyaPlanet1Station14, Gof1KopereyaPlanet1Station15, Gof1KopereyaPlanet1Station16, Gof1KopereyaPlanet1Station17, Gof1KopereyaPlanet1Station18, Gof1KopereyaPlanet1Station19, Gof1KopereyaPlanet1Station20, Gof1KopereyaPlanet2Port, Gof1KopereyaPlanet2Landing, Gof1KopereyaPlanet2District, Gof1KopereyaPlanet2Reach, Gof1KopereyaPlanet2Harbor, Gof1KopereyaPlanet2Prime, Gof1KopereyaPlanet2Market, Gof1KopereyaPlanet2Heights, Gof1KopereyaPlanet2Station01, Gof1KopereyaPlanet2Station02, Gof1KopereyaPlanet2Station03, Gof1KopereyaPlanet2Station04, Gof1KopereyaPlanet2Station05, Gof1KopereyaPlanet2Station06, Gof1KopereyaPlanet2Station07, Gof1KopereyaPlanet2Station08, Gof1KopereyaPlanet2Station09, Gof1KopereyaPlanet2Station10, Gof1KopereyaPlanet2Station11, Gof1KopereyaPlanet2Station12, Gof1KopereyaPlanet2Station13, Gof1KopereyaPlanet2Station14, Gof1KopereyaPlanet2Station15, Gof1KopereyaPlanet2Station16, Gof1KopereyaPlanet2Station17, Gof1KopereyaPlanet2Station18, Gof1KopereyaPlanet2Station19, Gof1KopereyaPlanet2Station20, Gof1KopereyaPlanet3Port, Gof1KopereyaPlanet3Landing, Gof1KopereyaPlanet3District, Gof1KopereyaPlanet3Reach, Gof1KopereyaPlanet3Harbor, Gof1KopereyaPlanet3Prime, Gof1KopereyaPlanet3Market, Gof1KopereyaPlanet3Heights, Gof1KopereyaPlanet3Station01, Gof1KopereyaPlanet3Station02, Gof1KopereyaPlanet3Station03, Gof1KopereyaPlanet3Station04, Gof1KopereyaPlanet3Station05, Gof1KopereyaPlanet3Station06, Gof1KopereyaPlanet3Station07, Gof1KopereyaPlanet3Station08, Gof1KopereyaPlanet3Station09, Gof1KopereyaPlanet3Station10, Gof1KopereyaPlanet3Station11, Gof1KopereyaPlanet3Station12, Gof1KopereyaPlanet3Station13, Gof1KopereyaPlanet3Station14, Gof1KopereyaPlanet3Station15, Gof1KopereyaPlanet3Station16, Gof1KopereyaPlanet3Station17, Gof1KopereyaPlanet3Station18, Gof1KopereyaPlanet3Station19, Gof1KopereyaPlanet3Station20, Gof1KopereyaPlanet4Port, Gof1KopereyaPlanet4Landing, Gof1KopereyaPlanet4District, Gof1KopereyaPlanet4Reach, Gof1KopereyaPlanet4Harbor, Gof1KopereyaPlanet4Prime, Gof1KopereyaPlanet4Market, Gof1KopereyaPlanet4Heights, Gof1KopereyaPlanet4Station01, Gof1KopereyaPlanet4Station02, Gof1KopereyaPlanet4Station03, Gof1KopereyaPlanet4Station04, Gof1KopereyaPlanet4Station05, Gof1KopereyaPlanet4Station06, Gof1KopereyaPlanet4Station07, Gof1KopereyaPlanet4Station08, Gof1KopereyaPlanet4Station09, Gof1KopereyaPlanet4Station10, Gof1KopereyaPlanet4Station11, Gof1KopereyaPlanet4Station12, Gof1KopereyaPlanet4Station13, Gof1KopereyaPlanet4Station14, Gof1KopereyaPlanet4Station15, Gof1KopereyaPlanet4Station16, Gof1KopereyaPlanet4Station17, Gof1KopereyaPlanet4Station18, Gof1KopereyaPlanet4Station19, Gof1KopereyaPlanet4Station20, Gof1KopereyaPlanet5Port, Gof1KopereyaPlanet5Landing, Gof1KopereyaPlanet5District, Gof1KopereyaPlanet5Reach, Gof1KopereyaPlanet5Harbor, Gof1KopereyaPlanet5Prime, Gof1KopereyaPlanet5Market, Gof1KopereyaPlanet5Heights, Gof1KopereyaPlanet5Station01, Gof1KopereyaPlanet5Station02, Gof1KopereyaPlanet5Station03, Gof1KopereyaPlanet5Station04, Gof1KopereyaPlanet5Station05, Gof1KopereyaPlanet5Station06, Gof1KopereyaPlanet5Station07, Gof1KopereyaPlanet5Station08, Gof1KopereyaPlanet5Station09, Gof1KopereyaPlanet5Station10, Gof1KopereyaPlanet5Station11, Gof1KopereyaPlanet5Station12, Gof1KopereyaPlanet5Station13, Gof1KopereyaPlanet5Station14, Gof1KopereyaPlanet5Station15, Gof1KopereyaPlanet5Station16, Gof1KopereyaPlanet5Station17, Gof1KopereyaPlanet5Station18, Gof1KopereyaPlanet5Station19, Gof1KopereyaPlanet5Station20, Gof1AloiPlanet1Port, Gof1AloiPlanet1Landing, Gof1AloiPlanet1District, Gof1AloiPlanet1Reach, Gof1AloiPlanet1Harbor, Gof1AloiPlanet1Prime, Gof1AloiPlanet1Market, Gof1AloiPlanet1Heights, Gof1AloiPlanet1Station01, Gof1AloiPlanet1Station02, Gof1AloiPlanet1Station03, Gof1AloiPlanet1Station04, Gof1AloiPlanet1Station05, Gof1AloiPlanet1Station06, Gof1AloiPlanet1Station07, Gof1AloiPlanet1Station08, Gof1AloiPlanet1Station09, Gof1AloiPlanet1Station10, Gof1AloiPlanet1Station11, Gof1AloiPlanet1Station12, Gof1AloiPlanet1Station13, Gof1AloiPlanet1Station14, Gof1AloiPlanet1Station15, Gof1AloiPlanet1Station16, Gof1AloiPlanet1Station17, Gof1AloiPlanet1Station18, Gof1AloiPlanet1Station19, Gof1AloiPlanet1Station20, Gof1AloiPlanet2Port, Gof1AloiPlanet2Landing, Gof1AloiPlanet2District, Gof1AloiPlanet2Reach, Gof1AloiPlanet2Harbor, Gof1AloiPlanet2Prime, Gof1AloiPlanet2Market, Gof1AloiPlanet2Heights, Gof1AloiPlanet2Station01, Gof1AloiPlanet2Station02, Gof1AloiPlanet2Station03, Gof1AloiPlanet2Station04, Gof1AloiPlanet2Station05, Gof1AloiPlanet2Station06, Gof1AloiPlanet2Station07, Gof1AloiPlanet2Station08, Gof1AloiPlanet2Station09, Gof1AloiPlanet2Station10, Gof1AloiPlanet2Station11, Gof1AloiPlanet2Station12, Gof1AloiPlanet2Station13, Gof1AloiPlanet2Station14, Gof1AloiPlanet2Station15, Gof1AloiPlanet2Station16, Gof1AloiPlanet2Station17, Gof1AloiPlanet2Station18, Gof1AloiPlanet2Station19, Gof1AloiPlanet2Station20, Gof1AloiPlanet3Port, Gof1AloiPlanet3Landing, Gof1AloiPlanet3District, Gof1AloiPlanet3Reach, Gof1AloiPlanet3Harbor, Gof1AloiPlanet3Prime, Gof1AloiPlanet3Market, Gof1AloiPlanet3Heights, Gof1AloiPlanet3Station01, Gof1AloiPlanet3Station02, Gof1AloiPlanet3Station03, Gof1AloiPlanet3Station04, Gof1AloiPlanet3Station05, Gof1AloiPlanet3Station06, Gof1AloiPlanet3Station07, Gof1AloiPlanet3Station08, Gof1AloiPlanet3Station09, Gof1AloiPlanet3Station10, Gof1AloiPlanet3Station11, Gof1AloiPlanet3Station12, Gof1AloiPlanet3Station13, Gof1AloiPlanet3Station14, Gof1AloiPlanet3Station15, Gof1AloiPlanet3Station16, Gof1AloiPlanet3Station17, Gof1AloiPlanet3Station18, Gof1AloiPlanet3Station19, Gof1AloiPlanet3Station20, Gof1AloiPlanet4Port, Gof1AloiPlanet4Landing, Gof1AloiPlanet4District, Gof1AloiPlanet4Reach, Gof1AloiPlanet4Harbor, Gof1AloiPlanet4Prime, Gof1AloiPlanet4Market, Gof1AloiPlanet4Heights, Gof1AloiPlanet4Station01, Gof1AloiPlanet4Station02, Gof1AloiPlanet4Station03, Gof1AloiPlanet4Station04, Gof1AloiPlanet4Station05, Gof1AloiPlanet4Station06, Gof1AloiPlanet4Station07, Gof1AloiPlanet4Station08, Gof1AloiPlanet4Station09, Gof1AloiPlanet4Station10, Gof1AloiPlanet4Station11, Gof1AloiPlanet4Station12, Gof1AloiPlanet4Station13, Gof1AloiPlanet4Station14, Gof1AloiPlanet4Station15, Gof1AloiPlanet4Station16, Gof1AloiPlanet4Station17, Gof1AloiPlanet4Station18, Gof1AloiPlanet4Station19, Gof1AloiPlanet4Station20, Gof1MurnminjePort, Gof1MurnminjeLanding, Gof1MurnminjeDistrict, Gof1MurnminjeReach, Gof1MurnminjeHarbor, Gof1MurnminjePrime, Gof1MurnminjeMarket, Gof1MurnminjeHeights, Gof1MurnminjeStation01, Gof1MurnminjeStation02, Gof1MurnminjeStation03, Gof1MurnminjeStation04, Gof1MurnminjeStation05, Gof1MurnminjeStation06, Gof1MurnminjeStation07, Gof1MurnminjeStation08, Gof1MurnminjeStation09, Gof1MurnminjeStation10, Gof1MurnminjeStation11, Gof1MurnminjeStation12, Gof1MurnminjeStation13, Gof1MurnminjeStation14, Gof1MurnminjeStation15, Gof1MurnminjeStation16, Gof1MurnminjeStation17, Gof1MurnminjeStation18, Gof1MurnminjeStation19, Gof1MurnminjeStation20, Gof1NgaraiyauPlanet1Port, Gof1NgaraiyauPlanet1Landing, Gof1NgaraiyauPlanet1District, Gof1NgaraiyauPlanet1Reach, Gof1NgaraiyauPlanet1Harbor, Gof1NgaraiyauPlanet1Prime, Gof1NgaraiyauPlanet1Market, Gof1NgaraiyauPlanet1Heights, Gof1NgaraiyauPlanet1Station01, Gof1NgaraiyauPlanet1Station02, Gof1NgaraiyauPlanet1Station03, Gof1NgaraiyauPlanet1Station04, Gof1NgaraiyauPlanet1Station05, Gof1NgaraiyauPlanet1Station06, Gof1NgaraiyauPlanet1Station07, Gof1NgaraiyauPlanet1Station08, Gof1NgaraiyauPlanet1Station09, Gof1NgaraiyauPlanet1Station10, Gof1NgaraiyauPlanet1Station11, Gof1NgaraiyauPlanet1Station12, Gof1NgaraiyauPlanet1Station13, Gof1NgaraiyauPlanet1Station14, Gof1NgaraiyauPlanet1Station15, Gof1NgaraiyauPlanet1Station16, Gof1NgaraiyauPlanet1Station17, Gof1NgaraiyauPlanet1Station18, Gof1NgaraiyauPlanet1Station19, Gof1NgaraiyauPlanet1Station20, Gof1NgaraiyauPlanet2Port, Gof1NgaraiyauPlanet2Landing, Gof1NgaraiyauPlanet2District, Gof1NgaraiyauPlanet2Reach, Gof1NgaraiyauPlanet2Harbor, Gof1NgaraiyauPlanet2Prime, Gof1NgaraiyauPlanet2Market, Gof1NgaraiyauPlanet2Heights, Gof1NgaraiyauPlanet2Station01, Gof1NgaraiyauPlanet2Station02, Gof1NgaraiyauPlanet2Station03, Gof1NgaraiyauPlanet2Station04, Gof1NgaraiyauPlanet2Station05, Gof1NgaraiyauPlanet2Station06, Gof1NgaraiyauPlanet2Station07, Gof1NgaraiyauPlanet2Station08, Gof1NgaraiyauPlanet2Station09, Gof1NgaraiyauPlanet2Station10, Gof1NgaraiyauPlanet2Station11, Gof1NgaraiyauPlanet2Station12, Gof1NgaraiyauPlanet2Station13, Gof1NgaraiyauPlanet2Station14, Gof1NgaraiyauPlanet2Station15, Gof1NgaraiyauPlanet2Station16, Gof1NgaraiyauPlanet2Station17, Gof1NgaraiyauPlanet2Station18, Gof1NgaraiyauPlanet2Station19, Gof1NgaraiyauPlanet2Station20, Gof1NgaraiyauPlanet3Port, Gof1NgaraiyauPlanet3Landing, Gof1NgaraiyauPlanet3District, Gof1NgaraiyauPlanet3Reach, Gof1NgaraiyauPlanet3Harbor, Gof1NgaraiyauPlanet3Prime, Gof1NgaraiyauPlanet3Market, Gof1NgaraiyauPlanet3Heights, Gof1NgaraiyauPlanet3Station01, Gof1NgaraiyauPlanet3Station02, Gof1NgaraiyauPlanet3Station03, Gof1NgaraiyauPlanet3Station04, Gof1NgaraiyauPlanet3Station05, Gof1NgaraiyauPlanet3Station06, Gof1NgaraiyauPlanet3Station07, Gof1NgaraiyauPlanet3Station08, Gof1NgaraiyauPlanet3Station09, Gof1NgaraiyauPlanet3Station10, Gof1NgaraiyauPlanet3Station11, Gof1NgaraiyauPlanet3Station12, Gof1NgaraiyauPlanet3Station13, Gof1NgaraiyauPlanet3Station14, Gof1NgaraiyauPlanet3Station15, Gof1NgaraiyauPlanet3Station16, Gof1NgaraiyauPlanet3Station17, Gof1NgaraiyauPlanet3Station18, Gof1NgaraiyauPlanet3Station19, Gof1NgaraiyauPlanet3Station20, Gof1MontorpunPort, Gof1MontorpunLanding, Gof1MontorpunDistrict, Gof1MontorpunReach, Gof1MontorpunHarbor, Gof1MontorpunPrime, Gof1MontorpunMarket, Gof1MontorpunHeights, Gof1MontorpunStation01, Gof1MontorpunStation02, Gof1MontorpunStation03, Gof1MontorpunStation04, Gof1MontorpunStation05, Gof1MontorpunStation06, Gof1MontorpunStation07, Gof1MontorpunStation08, Gof1MontorpunStation09, Gof1MontorpunStation10, Gof1MontorpunStation11, Gof1MontorpunStation12, Gof1MontorpunStation13, Gof1MontorpunStation14, Gof1MontorpunStation15, Gof1MontorpunStation16, Gof1MontorpunStation17, Gof1MontorpunStation18, Gof1MontorpunStation19, Gof1MontorpunStation20, Gof1FuryPlanet1Port, Gof1FuryPlanet1Landing, Gof1FuryPlanet1District, Gof1FuryPlanet1Reach, Gof1FuryPlanet1Harbor, Gof1FuryPlanet1Prime, Gof1FuryPlanet1Market, Gof1FuryPlanet1Heights, Gof1FuryPlanet1Station01, Gof1FuryPlanet1Station02, Gof1FuryPlanet1Station03, Gof1FuryPlanet1Station04, Gof1FuryPlanet1Station05, Gof1FuryPlanet1Station06, Gof1FuryPlanet1Station07, Gof1FuryPlanet1Station08, Gof1FuryPlanet1Station09, Gof1FuryPlanet1Station10, Gof1FuryPlanet1Station11, Gof1FuryPlanet1Station12, Gof1FuryPlanet1Station13, Gof1FuryPlanet1Station14, Gof1FuryPlanet1Station15, Gof1FuryPlanet1Station16, Gof1FuryPlanet1Station17, Gof1FuryPlanet1Station18, Gof1FuryPlanet1Station19, Gof1FuryPlanet1Station20, Gof1FuryPlanet2Port, Gof1FuryPlanet2Landing, Gof1FuryPlanet2District, Gof1FuryPlanet2Reach, Gof1FuryPlanet2Harbor, Gof1FuryPlanet2Prime, Gof1FuryPlanet2Market, Gof1FuryPlanet2Heights, Gof1FuryPlanet2Station01, Gof1FuryPlanet2Station02, Gof1FuryPlanet2Station03, Gof1FuryPlanet2Station04, Gof1FuryPlanet2Station05, Gof1FuryPlanet2Station06, Gof1FuryPlanet2Station07, Gof1FuryPlanet2Station08, Gof1FuryPlanet2Station09, Gof1FuryPlanet2Station10, Gof1FuryPlanet2Station11, Gof1FuryPlanet2Station12, Gof1FuryPlanet2Station13, Gof1FuryPlanet2Station14, Gof1FuryPlanet2Station15, Gof1FuryPlanet2Station16, Gof1FuryPlanet2Station17, Gof1FuryPlanet2Station18, Gof1FuryPlanet2Station19, Gof1FuryPlanet2Station20, Gof1FuryPlanet3Port, Gof1FuryPlanet3Landing, Gof1FuryPlanet3District, Gof1FuryPlanet3Reach, Gof1FuryPlanet3Harbor, Gof1FuryPlanet3Prime, Gof1FuryPlanet3Market, Gof1FuryPlanet3Heights, Gof1FuryPlanet3Station01, Gof1FuryPlanet3Station02, Gof1FuryPlanet3Station03, Gof1FuryPlanet3Station04, Gof1FuryPlanet3Station05, Gof1FuryPlanet3Station06, Gof1FuryPlanet3Station07, Gof1FuryPlanet3Station08, Gof1FuryPlanet3Station09, Gof1FuryPlanet3Station10, Gof1FuryPlanet3Station11, Gof1FuryPlanet3Station12, Gof1FuryPlanet3Station13, Gof1FuryPlanet3Station14, Gof1FuryPlanet3Station15, Gof1FuryPlanet3Station16, Gof1FuryPlanet3Station17, Gof1FuryPlanet3Station18, Gof1FuryPlanet3Station19, Gof1FuryPlanet3Station20, Gof1NordaparePlanet1Port, Gof1NordaparePlanet1Landing, Gof1NordaparePlanet1District, Gof1NordaparePlanet1Reach, Gof1NordaparePlanet1Harbor, Gof1NordaparePlanet1Prime, Gof1NordaparePlanet1Market, Gof1NordaparePlanet1Heights, Gof1NordaparePlanet1Station01, Gof1NordaparePlanet1Station02, Gof1NordaparePlanet1Station03, Gof1NordaparePlanet1Station04, Gof1NordaparePlanet1Station05, Gof1NordaparePlanet1Station06, Gof1NordaparePlanet1Station07, Gof1NordaparePlanet1Station08, Gof1NordaparePlanet1Station09, Gof1NordaparePlanet1Station10, Gof1NordaparePlanet1Station11, Gof1NordaparePlanet1Station12, Gof1NordaparePlanet1Station13, Gof1NordaparePlanet1Station14, Gof1NordaparePlanet1Station15, Gof1NordaparePlanet1Station16, Gof1NordaparePlanet1Station17, Gof1NordaparePlanet1Station18, Gof1NordaparePlanet1Station19, Gof1NordaparePlanet1Station20, Gof1NordaparePlanet2Port, Gof1NordaparePlanet2Landing, Gof1NordaparePlanet2District, Gof1NordaparePlanet2Reach, Gof1NordaparePlanet2Harbor, Gof1NordaparePlanet2Prime, Gof1NordaparePlanet2Market, Gof1NordaparePlanet2Heights, Gof1NordaparePlanet2Station01, Gof1NordaparePlanet2Station02, Gof1NordaparePlanet2Station03, Gof1NordaparePlanet2Station04, Gof1NordaparePlanet2Station05, Gof1NordaparePlanet2Station06, Gof1NordaparePlanet2Station07, Gof1NordaparePlanet2Station08, Gof1NordaparePlanet2Station09, Gof1NordaparePlanet2Station10, Gof1NordaparePlanet2Station11, Gof1NordaparePlanet2Station12, Gof1NordaparePlanet2Station13, Gof1NordaparePlanet2Station14, Gof1NordaparePlanet2Station15, Gof1NordaparePlanet2Station16, Gof1NordaparePlanet2Station17, Gof1NordaparePlanet2Station18, Gof1NordaparePlanet2Station19, Gof1NordaparePlanet2Station20, Gof1NordaparePlanet3Port, Gof1NordaparePlanet3Landing, Gof1NordaparePlanet3District, Gof1NordaparePlanet3Reach, Gof1NordaparePlanet3Harbor, Gof1NordaparePlanet3Prime, Gof1NordaparePlanet3Market, Gof1NordaparePlanet3Heights, Gof1NordaparePlanet3Station01, Gof1NordaparePlanet3Station02, Gof1NordaparePlanet3Station03, Gof1NordaparePlanet3Station04, Gof1NordaparePlanet3Station05, Gof1NordaparePlanet3Station06, Gof1NordaparePlanet3Station07, Gof1NordaparePlanet3Station08, Gof1NordaparePlanet3Station09, Gof1NordaparePlanet3Station10, Gof1NordaparePlanet3Station11, Gof1NordaparePlanet3Station12, Gof1NordaparePlanet3Station13, Gof1NordaparePlanet3Station14, Gof1NordaparePlanet3Station15, Gof1NordaparePlanet3Station16, Gof1NordaparePlanet3Station17, Gof1NordaparePlanet3Station18, Gof1NordaparePlanet3Station19, Gof1NordaparePlanet3Station20, Gof1NordaparePlanet4Port, Gof1NordaparePlanet4Landing, Gof1NordaparePlanet4District, Gof1NordaparePlanet4Reach, Gof1NordaparePlanet4Harbor, Gof1NordaparePlanet4Prime, Gof1NordaparePlanet4Market, Gof1NordaparePlanet4Heights, Gof1NordaparePlanet4Station01, Gof1NordaparePlanet4Station02, Gof1NordaparePlanet4Station03, Gof1NordaparePlanet4Station04, Gof1NordaparePlanet4Station05, Gof1NordaparePlanet4Station06, Gof1NordaparePlanet4Station07, Gof1NordaparePlanet4Station08, Gof1NordaparePlanet4Station09, Gof1NordaparePlanet4Station10, Gof1NordaparePlanet4Station11, Gof1NordaparePlanet4Station12, Gof1NordaparePlanet4Station13, Gof1NordaparePlanet4Station14, Gof1NordaparePlanet4Station15, Gof1NordaparePlanet4Station16, Gof1NordaparePlanet4Station17, Gof1NordaparePlanet4Station18, Gof1NordaparePlanet4Station19, Gof1NordaparePlanet4Station20, Gof1NordaparePlanet5Port, Gof1NordaparePlanet5Landing, Gof1NordaparePlanet5District, Gof1NordaparePlanet5Reach, Gof1NordaparePlanet5Harbor, Gof1NordaparePlanet5Prime, Gof1NordaparePlanet5Market, Gof1NordaparePlanet5Heights, Gof1NordaparePlanet5Station01, Gof1NordaparePlanet5Station02, Gof1NordaparePlanet5Station03, Gof1NordaparePlanet5Station04, Gof1NordaparePlanet5Station05, Gof1NordaparePlanet5Station06, Gof1NordaparePlanet5Station07, Gof1NordaparePlanet5Station08, Gof1NordaparePlanet5Station09, Gof1NordaparePlanet5Station10, Gof1NordaparePlanet5Station11, Gof1NordaparePlanet5Station12, Gof1NordaparePlanet5Station13, Gof1NordaparePlanet5Station14, Gof1NordaparePlanet5Station15, Gof1NordaparePlanet5Station16, Gof1NordaparePlanet5Station17, Gof1NordaparePlanet5Station18, Gof1NordaparePlanet5Station19, Gof1NordaparePlanet5Station20, Gof1NumbaiPlanet1Port, Gof1NumbaiPlanet1Landing, Gof1NumbaiPlanet1District, Gof1NumbaiPlanet1Reach, Gof1NumbaiPlanet1Harbor, Gof1NumbaiPlanet1Prime, Gof1NumbaiPlanet1Market, Gof1NumbaiPlanet1Heights, Gof1NumbaiPlanet1Station01, Gof1NumbaiPlanet1Station02, Gof1NumbaiPlanet1Station03, Gof1NumbaiPlanet1Station04, Gof1NumbaiPlanet1Station05, Gof1NumbaiPlanet1Station06, Gof1NumbaiPlanet1Station07, Gof1NumbaiPlanet1Station08, Gof1NumbaiPlanet1Station09, Gof1NumbaiPlanet1Station10, Gof1NumbaiPlanet1Station11, Gof1NumbaiPlanet1Station12, Gof1NumbaiPlanet1Station13, Gof1NumbaiPlanet1Station14, Gof1NumbaiPlanet1Station15, Gof1NumbaiPlanet1Station16, Gof1NumbaiPlanet1Station17, Gof1NumbaiPlanet1Station18, Gof1NumbaiPlanet1Station19, Gof1NumbaiPlanet1Station20, Gof1NumbaiPlanet2Port, Gof1NumbaiPlanet2Landing, Gof1NumbaiPlanet2District, Gof1NumbaiPlanet2Reach, Gof1NumbaiPlanet2Harbor, Gof1NumbaiPlanet2Prime, Gof1NumbaiPlanet2Market, Gof1NumbaiPlanet2Heights, Gof1NumbaiPlanet2Station01, Gof1NumbaiPlanet2Station02, Gof1NumbaiPlanet2Station03, Gof1NumbaiPlanet2Station04, Gof1NumbaiPlanet2Station05, Gof1NumbaiPlanet2Station06, Gof1NumbaiPlanet2Station07, Gof1NumbaiPlanet2Station08, Gof1NumbaiPlanet2Station09, Gof1NumbaiPlanet2Station10, Gof1NumbaiPlanet2Station11, Gof1NumbaiPlanet2Station12, Gof1NumbaiPlanet2Station13, Gof1NumbaiPlanet2Station14, Gof1NumbaiPlanet2Station15, Gof1NumbaiPlanet2Station16, Gof1NumbaiPlanet2Station17, Gof1NumbaiPlanet2Station18, Gof1NumbaiPlanet2Station19, Gof1NumbaiPlanet2Station20, Gof1MinguPlanet1Port, Gof1MinguPlanet1Landing, Gof1MinguPlanet1District, Gof1MinguPlanet1Reach, Gof1MinguPlanet1Harbor, Gof1MinguPlanet1Prime, Gof1MinguPlanet1Market, Gof1MinguPlanet1Heights, Gof1MinguPlanet1Station01, Gof1MinguPlanet1Station02, Gof1MinguPlanet1Station03, Gof1MinguPlanet1Station04, Gof1MinguPlanet1Station05, Gof1MinguPlanet1Station06, Gof1MinguPlanet1Station07, Gof1MinguPlanet1Station08, Gof1MinguPlanet1Station09, Gof1MinguPlanet1Station10, Gof1MinguPlanet1Station11, Gof1MinguPlanet1Station12, Gof1MinguPlanet1Station13, Gof1MinguPlanet1Station14, Gof1MinguPlanet1Station15, Gof1MinguPlanet1Station16, Gof1MinguPlanet1Station17, Gof1MinguPlanet1Station18, Gof1MinguPlanet1Station19, Gof1MinguPlanet1Station20, Gof1MinguPlanet2Port, Gof1MinguPlanet2Landing, Gof1MinguPlanet2District, Gof1MinguPlanet2Reach, Gof1MinguPlanet2Harbor, Gof1MinguPlanet2Prime, Gof1MinguPlanet2Market, Gof1MinguPlanet2Heights, Gof1MinguPlanet2Station01, Gof1MinguPlanet2Station02, Gof1MinguPlanet2Station03, Gof1MinguPlanet2Station04, Gof1MinguPlanet2Station05, Gof1MinguPlanet2Station06, Gof1MinguPlanet2Station07, Gof1MinguPlanet2Station08, Gof1MinguPlanet2Station09, Gof1MinguPlanet2Station10, Gof1MinguPlanet2Station11, Gof1MinguPlanet2Station12, Gof1MinguPlanet2Station13, Gof1MinguPlanet2Station14, Gof1MinguPlanet2Station15, Gof1MinguPlanet2Station16, Gof1MinguPlanet2Station17, Gof1MinguPlanet2Station18, Gof1MinguPlanet2Station19, Gof1MinguPlanet2Station20, Gof1MinguPlanet3Port, Gof1MinguPlanet3Landing, Gof1MinguPlanet3District, Gof1MinguPlanet3Reach, Gof1MinguPlanet3Harbor, Gof1MinguPlanet3Prime, Gof1MinguPlanet3Market, Gof1MinguPlanet3Heights, Gof1MinguPlanet3Station01, Gof1MinguPlanet3Station02, Gof1MinguPlanet3Station03, Gof1MinguPlanet3Station04, Gof1MinguPlanet3Station05, Gof1MinguPlanet3Station06, Gof1MinguPlanet3Station07, Gof1MinguPlanet3Station08, Gof1MinguPlanet3Station09, Gof1MinguPlanet3Station10, Gof1MinguPlanet3Station11, Gof1MinguPlanet3Station12, Gof1MinguPlanet3Station13, Gof1MinguPlanet3Station14, Gof1MinguPlanet3Station15, Gof1MinguPlanet3Station16, Gof1MinguPlanet3Station17, Gof1MinguPlanet3Station18, Gof1MinguPlanet3Station19, Gof1MinguPlanet3Station20, Gof1AriesPort, Gof1AriesLanding, Gof1AriesDistrict, Gof1AriesReach, Gof1AriesHarbor, Gof1AriesPrime, Gof1AriesMarket, Gof1AriesHeights, Gof1AriesStation01, Gof1AriesStation02, Gof1AriesStation03, Gof1AriesStation04, Gof1AriesStation05, Gof1AriesStation06, Gof1AriesStation07, Gof1AriesStation08, Gof1AriesStation09, Gof1AriesStation10, Gof1AriesStation11, Gof1AriesStation12, Gof1AriesStation13, Gof1AriesStation14, Gof1AriesStation15, Gof1AriesStation16, Gof1AriesStation17, Gof1AriesStation18, Gof1AriesStation19, Gof1AriesStation20, Gof1NulPlanet1Port, Gof1NulPlanet1Landing, Gof1NulPlanet1District, Gof1NulPlanet1Reach, Gof1NulPlanet1Harbor, Gof1NulPlanet1Prime, Gof1NulPlanet1Market, Gof1NulPlanet1Heights, Gof1NulPlanet1Station01, Gof1NulPlanet1Station02, Gof1NulPlanet1Station03, Gof1NulPlanet1Station04, Gof1NulPlanet1Station05, Gof1NulPlanet1Station06, Gof1NulPlanet1Station07, Gof1NulPlanet1Station08, Gof1NulPlanet1Station09, Gof1NulPlanet1Station10, Gof1NulPlanet1Station11, Gof1NulPlanet1Station12, Gof1NulPlanet1Station13, Gof1NulPlanet1Station14, Gof1NulPlanet1Station15, Gof1NulPlanet1Station16, Gof1NulPlanet1Station17, Gof1NulPlanet1Station18, Gof1NulPlanet1Station19, Gof1NulPlanet1Station20, Gof1NulPlanet2Port, Gof1NulPlanet2Landing, Gof1NulPlanet2District, Gof1NulPlanet2Reach, Gof1NulPlanet2Harbor, Gof1NulPlanet2Prime, Gof1NulPlanet2Market, Gof1NulPlanet2Heights, Gof1NulPlanet2Station01, Gof1NulPlanet2Station02, Gof1NulPlanet2Station03, Gof1NulPlanet2Station04, Gof1NulPlanet2Station05, Gof1NulPlanet2Station06, Gof1NulPlanet2Station07, Gof1NulPlanet2Station08, Gof1NulPlanet2Station09, Gof1NulPlanet2Station10, Gof1NulPlanet2Station11, Gof1NulPlanet2Station12, Gof1NulPlanet2Station13, Gof1NulPlanet2Station14, Gof1NulPlanet2Station15, Gof1NulPlanet2Station16, Gof1NulPlanet2Station17, Gof1NulPlanet2Station18, Gof1NulPlanet2Station19, Gof1NulPlanet2Station20, Gof1MonakoraPlanet1Port, Gof1MonakoraPlanet1Landing, Gof1MonakoraPlanet1District, Gof1MonakoraPlanet1Reach, Gof1MonakoraPlanet1Harbor, Gof1MonakoraPlanet1Prime, Gof1MonakoraPlanet1Market, Gof1MonakoraPlanet1Heights, Gof1MonakoraPlanet1Station01, Gof1MonakoraPlanet1Station02, Gof1MonakoraPlanet1Station03, Gof1MonakoraPlanet1Station04, Gof1MonakoraPlanet1Station05, Gof1MonakoraPlanet1Station06, Gof1MonakoraPlanet1Station07, Gof1MonakoraPlanet1Station08, Gof1MonakoraPlanet1Station09, Gof1MonakoraPlanet1Station10, Gof1MonakoraPlanet1Station11, Gof1MonakoraPlanet1Station12, Gof1MonakoraPlanet1Station13, Gof1MonakoraPlanet1Station14, Gof1MonakoraPlanet1Station15, Gof1MonakoraPlanet1Station16, Gof1MonakoraPlanet1Station17, Gof1MonakoraPlanet1Station18, Gof1MonakoraPlanet1Station19, Gof1MonakoraPlanet1Station20, Gof1MonakoraPlanet2Port, Gof1MonakoraPlanet2Landing, Gof1MonakoraPlanet2District, Gof1MonakoraPlanet2Reach, Gof1MonakoraPlanet2Harbor, Gof1MonakoraPlanet2Prime, Gof1MonakoraPlanet2Market, Gof1MonakoraPlanet2Heights, Gof1MonakoraPlanet2Station01, Gof1MonakoraPlanet2Station02, Gof1MonakoraPlanet2Station03, Gof1MonakoraPlanet2Station04, Gof1MonakoraPlanet2Station05, Gof1MonakoraPlanet2Station06, Gof1MonakoraPlanet2Station07, Gof1MonakoraPlanet2Station08, Gof1MonakoraPlanet2Station09, Gof1MonakoraPlanet2Station10, Gof1MonakoraPlanet2Station11, Gof1MonakoraPlanet2Station12, Gof1MonakoraPlanet2Station13, Gof1MonakoraPlanet2Station14, Gof1MonakoraPlanet2Station15, Gof1MonakoraPlanet2Station16, Gof1MonakoraPlanet2Station17, Gof1MonakoraPlanet2Station18, Gof1MonakoraPlanet2Station19, Gof1MonakoraPlanet2Station20, Gof1VirgoPort, Gof1VirgoLanding, Gof1VirgoDistrict, Gof1VirgoReach, Gof1VirgoHarbor, Gof1VirgoPrime, Gof1VirgoMarket, Gof1VirgoHeights, Gof1VirgoStation01, Gof1VirgoStation02, Gof1VirgoStation03, Gof1VirgoStation04, Gof1VirgoStation05, Gof1VirgoStation06, Gof1VirgoStation07, Gof1VirgoStation08, Gof1VirgoStation09, Gof1VirgoStation10, Gof1VirgoStation11, Gof1VirgoStation12, Gof1VirgoStation13, Gof1VirgoStation14, Gof1VirgoStation15, Gof1VirgoStation16, Gof1VirgoStation17, Gof1VirgoStation18, Gof1VirgoStation19, Gof1VirgoStation20, Gof1MukallontPlanet1Port, Gof1MukallontPlanet1Landing, Gof1MukallontPlanet1District, Gof1MukallontPlanet1Reach, Gof1MukallontPlanet1Harbor, Gof1MukallontPlanet1Prime, Gof1MukallontPlanet1Market, Gof1MukallontPlanet1Heights, Gof1MukallontPlanet1Station01, Gof1MukallontPlanet1Station02, Gof1MukallontPlanet1Station03, Gof1MukallontPlanet1Station04, Gof1MukallontPlanet1Station05, Gof1MukallontPlanet1Station06, Gof1MukallontPlanet1Station07, Gof1MukallontPlanet1Station08, Gof1MukallontPlanet1Station09, Gof1MukallontPlanet1Station10, Gof1MukallontPlanet1Station11, Gof1MukallontPlanet1Station12, Gof1MukallontPlanet1Station13, Gof1MukallontPlanet1Station14, Gof1MukallontPlanet1Station15, Gof1MukallontPlanet1Station16, Gof1MukallontPlanet1Station17, Gof1MukallontPlanet1Station18, Gof1MukallontPlanet1Station19, Gof1MukallontPlanet1Station20, Gof1MukallontPlanet2Port, Gof1MukallontPlanet2Landing, Gof1MukallontPlanet2District, Gof1MukallontPlanet2Reach, Gof1MukallontPlanet2Harbor, Gof1MukallontPlanet2Prime, Gof1MukallontPlanet2Market, Gof1MukallontPlanet2Heights, Gof1MukallontPlanet2Station01, Gof1MukallontPlanet2Station02, Gof1MukallontPlanet2Station03, Gof1MukallontPlanet2Station04, Gof1MukallontPlanet2Station05, Gof1MukallontPlanet2Station06, Gof1MukallontPlanet2Station07, Gof1MukallontPlanet2Station08, Gof1MukallontPlanet2Station09, Gof1MukallontPlanet2Station10, Gof1MukallontPlanet2Station11, Gof1MukallontPlanet2Station12, Gof1MukallontPlanet2Station13, Gof1MukallontPlanet2Station14, Gof1MukallontPlanet2Station15, Gof1MukallontPlanet2Station16, Gof1MukallontPlanet2Station17, Gof1MukallontPlanet2Station18, Gof1MukallontPlanet2Station19, Gof1MukallontPlanet2Station20, Gof1MukallontPlanet3Port, Gof1MukallontPlanet3Landing, Gof1MukallontPlanet3District, Gof1MukallontPlanet3Reach, Gof1MukallontPlanet3Harbor, Gof1MukallontPlanet3Prime, Gof1MukallontPlanet3Market, Gof1MukallontPlanet3Heights, Gof1MukallontPlanet3Station01, Gof1MukallontPlanet3Station02, Gof1MukallontPlanet3Station03, Gof1MukallontPlanet3Station04, Gof1MukallontPlanet3Station05, Gof1MukallontPlanet3Station06, Gof1MukallontPlanet3Station07, Gof1MukallontPlanet3Station08, Gof1MukallontPlanet3Station09, Gof1MukallontPlanet3Station10, Gof1MukallontPlanet3Station11, Gof1MukallontPlanet3Station12, Gof1MukallontPlanet3Station13, Gof1MukallontPlanet3Station14, Gof1MukallontPlanet3Station15, Gof1MukallontPlanet3Station16, Gof1MukallontPlanet3Station17, Gof1MukallontPlanet3Station18, Gof1MukallontPlanet3Station19, Gof1MukallontPlanet3Station20, Gof1TurnminnPort, Gof1TurnminnLanding, Gof1TurnminnDistrict, Gof1TurnminnReach, Gof1TurnminnHarbor, Gof1TurnminnPrime, Gof1TurnminnMarket, Gof1TurnminnHeights, Gof1TurnminnStation01, Gof1TurnminnStation02, Gof1TurnminnStation03, Gof1TurnminnStation04, Gof1TurnminnStation05, Gof1TurnminnStation06, Gof1TurnminnStation07, Gof1TurnminnStation08, Gof1TurnminnStation09, Gof1TurnminnStation10, Gof1TurnminnStation11, Gof1TurnminnStation12, Gof1TurnminnStation13, Gof1TurnminnStation14, Gof1TurnminnStation15, Gof1TurnminnStation16, Gof1TurnminnStation17, Gof1TurnminnStation18, Gof1TurnminnStation19, Gof1TurnminnStation20, Gof1UngarbukaPlanet1Port, Gof1UngarbukaPlanet1Landing, Gof1UngarbukaPlanet1District, Gof1UngarbukaPlanet1Reach, Gof1UngarbukaPlanet1Harbor, Gof1UngarbukaPlanet1Prime, Gof1UngarbukaPlanet1Market, Gof1UngarbukaPlanet1Heights, Gof1UngarbukaPlanet1Station01, Gof1UngarbukaPlanet1Station02, Gof1UngarbukaPlanet1Station03, Gof1UngarbukaPlanet1Station04, Gof1UngarbukaPlanet1Station05, Gof1UngarbukaPlanet1Station06, Gof1UngarbukaPlanet1Station07, Gof1UngarbukaPlanet1Station08, Gof1UngarbukaPlanet1Station09, Gof1UngarbukaPlanet1Station10, Gof1UngarbukaPlanet1Station11, Gof1UngarbukaPlanet1Station12, Gof1UngarbukaPlanet1Station13, Gof1UngarbukaPlanet1Station14, Gof1UngarbukaPlanet1Station15, Gof1UngarbukaPlanet1Station16, Gof1UngarbukaPlanet1Station17, Gof1UngarbukaPlanet1Station18, Gof1UngarbukaPlanet1Station19, Gof1UngarbukaPlanet1Station20, Gof1UngarbukaPlanet2Port, Gof1UngarbukaPlanet2Landing, Gof1UngarbukaPlanet2District, Gof1UngarbukaPlanet2Reach, Gof1UngarbukaPlanet2Harbor, Gof1UngarbukaPlanet2Prime, Gof1UngarbukaPlanet2Market, Gof1UngarbukaPlanet2Heights, Gof1UngarbukaPlanet2Station01, Gof1UngarbukaPlanet2Station02, Gof1UngarbukaPlanet2Station03, Gof1UngarbukaPlanet2Station04, Gof1UngarbukaPlanet2Station05, Gof1UngarbukaPlanet2Station06, Gof1UngarbukaPlanet2Station07, Gof1UngarbukaPlanet2Station08, Gof1UngarbukaPlanet2Station09, Gof1UngarbukaPlanet2Station10, Gof1UngarbukaPlanet2Station11, Gof1UngarbukaPlanet2Station12, Gof1UngarbukaPlanet2Station13, Gof1UngarbukaPlanet2Station14, Gof1UngarbukaPlanet2Station15, Gof1UngarbukaPlanet2Station16, Gof1UngarbukaPlanet2Station17, Gof1UngarbukaPlanet2Station18, Gof1UngarbukaPlanet2Station19, Gof1UngarbukaPlanet2Station20, Gof1MirowaPlanet1Port, Gof1MirowaPlanet1Landing, Gof1MirowaPlanet1District, Gof1MirowaPlanet1Reach, Gof1MirowaPlanet1Harbor, Gof1MirowaPlanet1Prime, Gof1MirowaPlanet1Market, Gof1MirowaPlanet1Heights, Gof1MirowaPlanet1Station01, Gof1MirowaPlanet1Station02, Gof1MirowaPlanet1Station03, Gof1MirowaPlanet1Station04, Gof1MirowaPlanet1Station05, Gof1MirowaPlanet1Station06, Gof1MirowaPlanet1Station07, Gof1MirowaPlanet1Station08, Gof1MirowaPlanet1Station09, Gof1MirowaPlanet1Station10, Gof1MirowaPlanet1Station11, Gof1MirowaPlanet1Station12, Gof1MirowaPlanet1Station13, Gof1MirowaPlanet1Station14, Gof1MirowaPlanet1Station15, Gof1MirowaPlanet1Station16, Gof1MirowaPlanet1Station17, Gof1MirowaPlanet1Station18, Gof1MirowaPlanet1Station19, Gof1MirowaPlanet1Station20, Gof1MirowaPlanet2Port, Gof1MirowaPlanet2Landing, Gof1MirowaPlanet2District, Gof1MirowaPlanet2Reach, Gof1MirowaPlanet2Harbor, Gof1MirowaPlanet2Prime, Gof1MirowaPlanet2Market, Gof1MirowaPlanet2Heights, Gof1MirowaPlanet2Station01, Gof1MirowaPlanet2Station02, Gof1MirowaPlanet2Station03, Gof1MirowaPlanet2Station04, Gof1MirowaPlanet2Station05, Gof1MirowaPlanet2Station06, Gof1MirowaPlanet2Station07, Gof1MirowaPlanet2Station08, Gof1MirowaPlanet2Station09, Gof1MirowaPlanet2Station10, Gof1MirowaPlanet2Station11, Gof1MirowaPlanet2Station12, Gof1MirowaPlanet2Station13, Gof1MirowaPlanet2Station14, Gof1MirowaPlanet2Station15, Gof1MirowaPlanet2Station16, Gof1MirowaPlanet2Station17, Gof1MirowaPlanet2Station18, Gof1MirowaPlanet2Station19, Gof1MirowaPlanet2Station20, Gof1MirowaPlanet3Port, Gof1MirowaPlanet3Landing, Gof1MirowaPlanet3District, Gof1MirowaPlanet3Reach, Gof1MirowaPlanet3Harbor, Gof1MirowaPlanet3Prime, Gof1MirowaPlanet3Market, Gof1MirowaPlanet3Heights, Gof1MirowaPlanet3Station01, Gof1MirowaPlanet3Station02, Gof1MirowaPlanet3Station03, Gof1MirowaPlanet3Station04, Gof1MirowaPlanet3Station05, Gof1MirowaPlanet3Station06, Gof1MirowaPlanet3Station07, Gof1MirowaPlanet3Station08, Gof1MirowaPlanet3Station09, Gof1MirowaPlanet3Station10, Gof1MirowaPlanet3Station11, Gof1MirowaPlanet3Station12, Gof1MirowaPlanet3Station13, Gof1MirowaPlanet3Station14, Gof1MirowaPlanet3Station15, Gof1MirowaPlanet3Station16, Gof1MirowaPlanet3Station17, Gof1MirowaPlanet3Station18, Gof1MirowaPlanet3Station19, Gof1MirowaPlanet3Station20, Gof1NungayaPlanet1Port, Gof1NungayaPlanet1Landing, Gof1NungayaPlanet1District, Gof1NungayaPlanet1Reach, Gof1NungayaPlanet1Harbor, Gof1NungayaPlanet1Prime, Gof1NungayaPlanet1Market, Gof1NungayaPlanet1Heights, Gof1NungayaPlanet1Station01, Gof1NungayaPlanet1Station02, Gof1NungayaPlanet1Station03, Gof1NungayaPlanet1Station04, Gof1NungayaPlanet1Station05, Gof1NungayaPlanet1Station06, Gof1NungayaPlanet1Station07, Gof1NungayaPlanet1Station08, Gof1NungayaPlanet1Station09, Gof1NungayaPlanet1Station10, Gof1NungayaPlanet1Station11, Gof1NungayaPlanet1Station12, Gof1NungayaPlanet1Station13, Gof1NungayaPlanet1Station14, Gof1NungayaPlanet1Station15, Gof1NungayaPlanet1Station16, Gof1NungayaPlanet1Station17, Gof1NungayaPlanet1Station18, Gof1NungayaPlanet1Station19, Gof1NungayaPlanet1Station20, Gof1NungayaPlanet2Port, Gof1NungayaPlanet2Landing, Gof1NungayaPlanet2District, Gof1NungayaPlanet2Reach, Gof1NungayaPlanet2Harbor, Gof1NungayaPlanet2Prime, Gof1NungayaPlanet2Market, Gof1NungayaPlanet2Heights, Gof1NungayaPlanet2Station01, Gof1NungayaPlanet2Station02, Gof1NungayaPlanet2Station03, Gof1NungayaPlanet2Station04, Gof1NungayaPlanet2Station05, Gof1NungayaPlanet2Station06, Gof1NungayaPlanet2Station07, Gof1NungayaPlanet2Station08, Gof1NungayaPlanet2Station09, Gof1NungayaPlanet2Station10, Gof1NungayaPlanet2Station11, Gof1NungayaPlanet2Station12, Gof1NungayaPlanet2Station13, Gof1NungayaPlanet2Station14, Gof1NungayaPlanet2Station15, Gof1NungayaPlanet2Station16, Gof1NungayaPlanet2Station17, Gof1NungayaPlanet2Station18, Gof1NungayaPlanet2Station19, Gof1NungayaPlanet2Station20, Gof1NungayaPlanet3Port, Gof1NungayaPlanet3Landing, Gof1NungayaPlanet3District, Gof1NungayaPlanet3Reach, Gof1NungayaPlanet3Harbor, Gof1NungayaPlanet3Prime, Gof1NungayaPlanet3Market, Gof1NungayaPlanet3Heights, Gof1NungayaPlanet3Station01, Gof1NungayaPlanet3Station02, Gof1NungayaPlanet3Station03, Gof1NungayaPlanet3Station04, Gof1NungayaPlanet3Station05, Gof1NungayaPlanet3Station06, Gof1NungayaPlanet3Station07, Gof1NungayaPlanet3Station08, Gof1NungayaPlanet3Station09, Gof1NungayaPlanet3Station10, Gof1NungayaPlanet3Station11, Gof1NungayaPlanet3Station12, Gof1NungayaPlanet3Station13, Gof1NungayaPlanet3Station14, Gof1NungayaPlanet3Station15, Gof1NungayaPlanet3Station16, Gof1NungayaPlanet3Station17, Gof1NungayaPlanet3Station18, Gof1NungayaPlanet3Station19, Gof1NungayaPlanet3Station20, Gof1NungayaPlanet4Port, Gof1NungayaPlanet4Landing, Gof1NungayaPlanet4District, Gof1NungayaPlanet4Reach, Gof1NungayaPlanet4Harbor, Gof1NungayaPlanet4Prime, Gof1NungayaPlanet4Market, Gof1NungayaPlanet4Heights, Gof1NungayaPlanet4Station01, Gof1NungayaPlanet4Station02, Gof1NungayaPlanet4Station03, Gof1NungayaPlanet4Station04, Gof1NungayaPlanet4Station05, Gof1NungayaPlanet4Station06, Gof1NungayaPlanet4Station07, Gof1NungayaPlanet4Station08, Gof1NungayaPlanet4Station09, Gof1NungayaPlanet4Station10, Gof1NungayaPlanet4Station11, Gof1NungayaPlanet4Station12, Gof1NungayaPlanet4Station13, Gof1NungayaPlanet4Station14, Gof1NungayaPlanet4Station15, Gof1NungayaPlanet4Station16, Gof1NungayaPlanet4Station17, Gof1NungayaPlanet4Station18, Gof1NungayaPlanet4Station19, Gof1NungayaPlanet4Station20, AlliancesTerranHomeSystemPort, AlliancesTerranHomeSystemLanding, AlliancesTerranHomeSystemDistrict, AlliancesTerranHomeSystemReach, AlliancesTerranHomeSystemHarbor, AlliancesTerranHomeSystemPrime, AlliancesTerranHomeSystemMarket, AlliancesTerranHomeSystemHeights, AlliancesTerranHomeSystemStation01, AlliancesTerranHomeSystemStation02, AlliancesTerranHomeSystemStation03, AlliancesTerranHomeSystemStation04, AlliancesTerranHomeSystemStation05, AlliancesTerranHomeSystemStation06, AlliancesTerranHomeSystemStation07, AlliancesTerranHomeSystemStation08, AlliancesTerranHomeSystemStation09, AlliancesTerranHomeSystemStation10, AlliancesTerranHomeSystemStation11, AlliancesTerranHomeSystemStation12, AlliancesTerranHomeSystemStation13, AlliancesTerranHomeSystemStation14, AlliancesTerranHomeSystemStation15, AlliancesTerranHomeSystemStation16, AlliancesTerranHomeSystemStation17, AlliancesTerranHomeSystemStation18, AlliancesTerranHomeSystemStation19, AlliancesTerranHomeSystemStation20, AlliancesNivelianHomeSystemPort, AlliancesNivelianHomeSystemLanding, AlliancesNivelianHomeSystemDistrict, AlliancesNivelianHomeSystemReach, AlliancesNivelianHomeSystemHarbor, AlliancesNivelianHomeSystemPrime, AlliancesNivelianHomeSystemMarket, AlliancesNivelianHomeSystemHeights, AlliancesNivelianHomeSystemStation01, AlliancesNivelianHomeSystemStation02, AlliancesNivelianHomeSystemStation03, AlliancesNivelianHomeSystemStation04, AlliancesNivelianHomeSystemStation05, AlliancesNivelianHomeSystemStation06, AlliancesNivelianHomeSystemStation07, AlliancesNivelianHomeSystemStation08, AlliancesNivelianHomeSystemStation09, AlliancesNivelianHomeSystemStation10, AlliancesNivelianHomeSystemStation11, AlliancesNivelianHomeSystemStation12, AlliancesNivelianHomeSystemStation13, AlliancesNivelianHomeSystemStation14, AlliancesNivelianHomeSystemStation15, AlliancesNivelianHomeSystemStation16, AlliancesNivelianHomeSystemStation17, AlliancesNivelianHomeSystemStation18, AlliancesNivelianHomeSystemStation19, AlliancesNivelianHomeSystemStation20, AlliancesVosskHomeSystemPort, AlliancesVosskHomeSystemLanding, AlliancesVosskHomeSystemDistrict, AlliancesVosskHomeSystemReach, AlliancesVosskHomeSystemHarbor, AlliancesVosskHomeSystemPrime, AlliancesVosskHomeSystemMarket, AlliancesVosskHomeSystemHeights, AlliancesVosskHomeSystemStation01, AlliancesVosskHomeSystemStation02, AlliancesVosskHomeSystemStation03, AlliancesVosskHomeSystemStation04, AlliancesVosskHomeSystemStation05, AlliancesVosskHomeSystemStation06, AlliancesVosskHomeSystemStation07, AlliancesVosskHomeSystemStation08, AlliancesVosskHomeSystemStation09, AlliancesVosskHomeSystemStation10, AlliancesVosskHomeSystemStation11, AlliancesVosskHomeSystemStation12, AlliancesVosskHomeSystemStation13, AlliancesVosskHomeSystemStation14, AlliancesVosskHomeSystemStation15, AlliancesVosskHomeSystemStation16, AlliancesVosskHomeSystemStation17, AlliancesVosskHomeSystemStation18, AlliancesVosskHomeSystemStation19, AlliancesVosskHomeSystemStation20, AlliancesShroudNebulaPort, AlliancesShroudNebulaLanding, AlliancesShroudNebulaDistrict, AlliancesShroudNebulaReach, AlliancesShroudNebulaHarbor, AlliancesShroudNebulaPrime, AlliancesShroudNebulaMarket, AlliancesShroudNebulaHeights, AlliancesShroudNebulaStation01, AlliancesShroudNebulaStation02, AlliancesShroudNebulaStation03, AlliancesShroudNebulaStation04, AlliancesShroudNebulaStation05, AlliancesShroudNebulaStation06, AlliancesShroudNebulaStation07, AlliancesShroudNebulaStation08, AlliancesShroudNebulaStation09, AlliancesShroudNebulaStation10, AlliancesShroudNebulaStation11, AlliancesShroudNebulaStation12, AlliancesShroudNebulaStation13, AlliancesShroudNebulaStation14, AlliancesShroudNebulaStation15, AlliancesShroudNebulaStation16, AlliancesShroudNebulaStation17, AlliancesShroudNebulaStation18, AlliancesShroudNebulaStation19, AlliancesShroudNebulaStation20, AlliancesInnerRealmPort, AlliancesInnerRealmLanding, AlliancesInnerRealmDistrict, AlliancesInnerRealmReach, AlliancesInnerRealmHarbor, AlliancesInnerRealmPrime, AlliancesInnerRealmMarket, AlliancesInnerRealmHeights, AlliancesInnerRealmStation01, AlliancesInnerRealmStation02, AlliancesInnerRealmStation03, AlliancesInnerRealmStation04, AlliancesInnerRealmStation05, AlliancesInnerRealmStation06, AlliancesInnerRealmStation07, AlliancesInnerRealmStation08, AlliancesInnerRealmStation09, AlliancesInnerRealmStation10, AlliancesInnerRealmStation11, AlliancesInnerRealmStation12, AlliancesInnerRealmStation13, AlliancesInnerRealmStation14, AlliancesInnerRealmStation15, AlliancesInnerRealmStation16, AlliancesInnerRealmStation17, AlliancesInnerRealmStation18, AlliancesInnerRealmStation19, AlliancesInnerRealmStation20, AlliancesVoidClusterPort, AlliancesVoidClusterLanding, AlliancesVoidClusterDistrict, AlliancesVoidClusterReach, AlliancesVoidClusterHarbor, AlliancesVoidClusterPrime, AlliancesVoidClusterMarket, AlliancesVoidClusterHeights, AlliancesVoidClusterStation01, AlliancesVoidClusterStation02, AlliancesVoidClusterStation03, AlliancesVoidClusterStation04, AlliancesVoidClusterStation05, AlliancesVoidClusterStation06, AlliancesVoidClusterStation07, AlliancesVoidClusterStation08, AlliancesVoidClusterStation09, AlliancesVoidClusterStation10, AlliancesVoidClusterStation11, AlliancesVoidClusterStation12, AlliancesVoidClusterStation13, AlliancesVoidClusterStation14, AlliancesVoidClusterStation15, AlliancesVoidClusterStation16, AlliancesVoidClusterStation17, AlliancesVoidClusterStation18, AlliancesVoidClusterStation19, AlliancesVoidClusterStation20, AlliancesBajeefawio1Port, AlliancesBajeefawio1Landing, AlliancesBajeefawio1District, AlliancesBajeefawio1Reach, AlliancesBajeefawio1Harbor, AlliancesBajeefawio1Prime, AlliancesBajeefawio1Market, AlliancesBajeefawio1Heights, AlliancesBajeefawio1Station01, AlliancesBajeefawio1Station02, AlliancesBajeefawio1Station03, AlliancesBajeefawio1Station04, AlliancesBajeefawio1Station05, AlliancesBajeefawio1Station06, AlliancesBajeefawio1Station07, AlliancesBajeefawio1Station08, AlliancesBajeefawio1Station09, AlliancesBajeefawio1Station10, AlliancesBajeefawio1Station11, AlliancesBajeefawio1Station12, AlliancesBajeefawio1Station13, AlliancesBajeefawio1Station14, AlliancesBajeefawio1Station15, AlliancesBajeefawio1Station16, AlliancesBajeefawio1Station17, AlliancesBajeefawio1Station18, AlliancesBajeefawio1Station19, AlliancesBajeefawio1Station20, AlliancesCitadelPort, AlliancesCitadelLanding, AlliancesCitadelDistrict, AlliancesCitadelReach, AlliancesCitadelHarbor, AlliancesCitadelPrime, AlliancesCitadelMarket, AlliancesCitadelHeights, AlliancesCitadelStation01, AlliancesCitadelStation02, AlliancesCitadelStation03, AlliancesCitadelStation04, AlliancesCitadelStation05, AlliancesCitadelStation06, AlliancesCitadelStation07, AlliancesCitadelStation08, AlliancesCitadelStation09, AlliancesCitadelStation10, AlliancesCitadelStation11, AlliancesCitadelStation12, AlliancesCitadelStation13, AlliancesCitadelStation14, AlliancesCitadelStation15, AlliancesCitadelStation16, AlliancesCitadelStation17, AlliancesCitadelStation18, AlliancesCitadelStation19, AlliancesCitadelStation20, DeepKappaColonialNavyPort, DeepKappaColonialNavyLanding, DeepKappaColonialNavyDistrict, DeepKappaColonialNavyReach, DeepKappaColonialNavyHarbor, DeepKappaColonialNavyPrime, DeepKappaColonialNavyMarket, DeepKappaColonialNavyHeights, DeepKappaColonialNavyStation01, DeepKappaColonialNavyStation02, DeepKappaColonialNavyStation03, DeepKappaColonialNavyStation04, DeepKappaColonialNavyStation05, DeepKappaColonialNavyStation06, DeepKappaColonialNavyStation07, DeepKappaColonialNavyStation08, DeepKappaColonialNavyStation09, DeepKappaColonialNavyStation10, DeepKappaColonialNavyStation11, DeepKappaColonialNavyStation12, DeepKappaColonialNavyStation13, DeepKappaColonialNavyStation14, DeepKappaColonialNavyStation15, DeepKappaColonialNavyStation16, DeepKappaColonialNavyStation17, DeepKappaColonialNavyStation18, DeepKappaColonialNavyStation19, DeepKappaColonialNavyStation20, DeepKappaRebelPort, DeepKappaRebelLanding, DeepKappaRebelDistrict, DeepKappaRebelReach, DeepKappaRebelHarbor, DeepKappaRebelPrime, DeepKappaRebelMarket, DeepKappaRebelHeights, DeepKappaRebelStation01, DeepKappaRebelStation02, DeepKappaRebelStation03, DeepKappaRebelStation04, DeepKappaRebelStation05, DeepKappaRebelStation06, DeepKappaRebelStation07, DeepKappaRebelStation08, DeepKappaRebelStation09, DeepKappaRebelStation10, DeepKappaRebelStation11, DeepKappaRebelStation12, DeepKappaRebelStation13, DeepKappaRebelStation14, DeepKappaRebelStation15, DeepKappaRebelStation16, DeepKappaRebelStation17, DeepKappaRebelStation18, DeepKappaRebelStation19, DeepKappaRebelStation20, DeepKappaPiratePort, DeepKappaPirateLanding, DeepKappaPirateDistrict, DeepKappaPirateReach, DeepKappaPirateHarbor, DeepKappaPiratePrime, DeepKappaPirateMarket, DeepKappaPirateHeights, DeepKappaPirateStation01, DeepKappaPirateStation02, DeepKappaPirateStation03, DeepKappaPirateStation04, DeepKappaPirateStation05, DeepKappaPirateStation06, DeepKappaPirateStation07, DeepKappaPirateStation08, DeepKappaPirateStation09, DeepKappaPirateStation10, DeepKappaPirateStation11, DeepKappaPirateStation12, DeepKappaPirateStation13, DeepKappaPirateStation14, DeepKappaPirateStation15, DeepKappaPirateStation16, DeepKappaPirateStation17, DeepKappaPirateStation18, DeepKappaPirateStation19, DeepKappaPirateStation20, DeepKappaAquarianMysteriousMarineSpeciesPort, DeepKappaAquarianMysteriousMarineSpeciesLanding, DeepKappaAquarianMysteriousMarineSpeciesDistrict, DeepKappaAquarianMysteriousMarineSpeciesReach, DeepKappaAquarianMysteriousMarineSpeciesHarbor, DeepKappaAquarianMysteriousMarineSpeciesPrime, DeepKappaAquarianMysteriousMarineSpeciesMarket, DeepKappaAquarianMysteriousMarineSpeciesHeights, DeepKappaAquarianMysteriousMarineSpeciesStation01, DeepKappaAquarianMysteriousMarineSpeciesStation02, DeepKappaAquarianMysteriousMarineSpeciesStation03, DeepKappaAquarianMysteriousMarineSpeciesStation04, DeepKappaAquarianMysteriousMarineSpeciesStation05, DeepKappaAquarianMysteriousMarineSpeciesStation06, DeepKappaAquarianMysteriousMarineSpeciesStation07, DeepKappaAquarianMysteriousMarineSpeciesStation08, DeepKappaAquarianMysteriousMarineSpeciesStation09, DeepKappaAquarianMysteriousMarineSpeciesStation10, DeepKappaAquarianMysteriousMarineSpeciesStation11, DeepKappaAquarianMysteriousMarineSpeciesStation12, DeepKappaAquarianMysteriousMarineSpeciesStation13, DeepKappaAquarianMysteriousMarineSpeciesStation14, DeepKappaAquarianMysteriousMarineSpeciesStation15, DeepKappaAquarianMysteriousMarineSpeciesStation16, DeepKappaAquarianMysteriousMarineSpeciesStation17, DeepKappaAquarianMysteriousMarineSpeciesStation18, DeepKappaAquarianMysteriousMarineSpeciesStation19, DeepKappaAquarianMysteriousMarineSpeciesStation20,
        // Build #416: the Void Boss station (only town).
        VoidBossStation = 13051 }

    // 2026-12-07 (build #253 — Jesse: more stations under the
    // water, spread out into the ocean): 12 new underwater
    // stations APPENDED (never insert — the int values are stored
    // in saves): 88-93 Terran, 94-99 Vossk (mirror +20,000 X).
    // Same floating-platform build as the existing stations.

    // 2026-11-30 (Jesse: new ground regions): the landmass is six
    // desert-sized regions (2000x2000 m each) in a 3x2 grid.
    // Desert keeps its towns/roads/shore exactly as-is; the five
    // new regions are Forest (W), Savanna (E), Jungle (N),
    // Winter (NW), Mountains (NE). Region rects are half-open
    // [min, max) so shared edges belong to exactly one region.
    public enum RegionId { Desert, Forest, Savanna, Jungle, Winter, Mountains }

    // 2026-11-30 (Jesse: "Add all equipment and commodities from Galaxy on
    // Fire 2"): the 8 invented commodities (ids 0-7) stay EXACTLY here — their
    // values are stored in saves and must never move. All 87 GoF2 commodities
    // follow: GoF2's "Electronics" is the legacy id 6 under the same name, so
    // the other 86 take ids 8-93; then the 2 Galaxy on Fire 1 goods with no
    // GoF2 equivalent (Medicine, Gemstones) take ids 94-95. Base prices +
    // per-town multipliers live in CommodityData.cs; the Trading tab drives
    // off CommodityCount (96).
    // 2026-12-02 (Deep Odyssey shop import): Deep's 42 goods from goods.txt
    // (JAR data/txt/goods.txt, names/descriptions in data/lang/cargo.lang,
    // order verified against both). 4 need no new id and are REUSED, never
    // duplicated: Medicine IS id 94 (GoF1), Collectible Figure IS id 21
    // (GoF2), Electronics IS legacy id 6, Fuel Cell IS legacy id 1
    // ("Fuel Cells"). The other 38 take ids 96-133, appended in goods.txt
    // order; CommodityCount is now 134. Reused ids keep their existing
    // Groundfire base price — Deep's own price band for each is much
    // higher (Medicine 930–2,316 vs GoF1 180; Collectible Figure
    // 999–9,999 vs GoF2 100; Electronics 193–297 vs legacy 400;
    // Fuel Cell 1,150–1,900 vs legacy 40) and re-pricing the shared id
    // would corrupt the GoF2/GoF1/legacy price; the Deep bands are
    // recorded in CommodityData.cs. New ids carry the Deep MID price
    // ((min+max)/2, halves rounded up) as the base price — see the
    // goods.txt price-field note in CommodityData.cs (the design doc's
    // nautilus example reads the wrong columns; the file's own
    // consistent price fields are used here).
    // 2026-12-12 (Jesse, build #374: "all commodities from all
    // the games we have used" + Electronics not seen in the
    // hangar): Space Commander: War and Trade's 15 cargo wares
    // (locEN.txt tWare_* in spacecommander_work) — 4 already in
    // the game as the same good and REUSED, never duplicated:
    // Water IS legacy id 5, Chemicals IS id 29 (GoF2), Medicines
    // IS Medicine id 94 (GoF1), Electronics IS legacy id 6. The
    // other 11 take ids 134-144, appended in locEN.txt order;
    // CommodityCount is now 145. No Space Commander ware prices
    // exist in the workspace extraction, so base prices are the
    // comparable existing commodity's price — derivation table
    // in CommodityData.cs.
    public enum CommodityId { Scrap, FuelCells, Rations, MedKits, MachineParts, Water, Electronics, Luxuries, DrinkingWater, MedicalSupplies, SpaceWaste, Artefacts, RareAnimals, RarePlants, Drugs, Luxury, PremiumFood, BasicFood, Organs, VosskOrgans, Buskat, CollectibleFigure, DigitalWatch, Towels, Implants, Explosives, Documents, SecureContainer, SecureCabin, Chemicals, Plastics, Nanotech, EnergyCells, Biowaste, RadioactiveGoods, MechanicalSupplies, NobleGas, Microchips, ComDevices, Optics, Hydraulics, AlienRemains, SuteoLiqueur, PanWhiskey, BehenWine, VikkaMoonshine, EanyaTonic, SkloptorrRum, WolfReiserBrandy, AquilaCocktail, BunttaAperitif, WeymirePunch, YmirrSchnaps, UnionDraught, OombakGin, VulpesSoup, MagnetarJuice, MidoDistillate, ProsperoFlip, NeslaBrandy, PescalInartuBrew, AugmentaFizz, KontrrDishwater, NimrrodMuck, Gold, Titanium, Iron, Orichalzine, Pyresium, Sodil, Doxtrite, Cesogen, Perrius, Hypanium, VoidCrystals, GoldenCore, TitaniumCore, IronCore, OrichalzinCore, PyresiumCore, SodilCore, DoxtritCore, CesogenCore, PerriusCore, HypaniumCore, VoidEssence, GreenPlasma, BluePlasma, PurplePlasma, RedPlasma, KmirkkToadMutagen, ChromoPlasma, Novanium, NovaniumCore, Medicine, Gemstones, Nautilus, GulperEel, Jellyfish, Manta, FishSwarm, Anglerfish, Devilfish, Marlin, BoneShark, GoliathShrimp, Colorsquid, LoricateTurtle, ToothWhale, GoldenAlgae, BlueAlgae, BrownAlgae, RedAlgae, GreenAlgae, DeadFish, Hydrogen, Leather, Sushi, Paint, Steak, Phosphor, Collagen, FishTerrine, BioMatter, Clothes, Cosmetics, DaylightLamp, Salt, Solvent, PcrIncubator, Intoxicant, Eclipse, FoldingShovel, NanoMedibots, Oxygen, MetalOres, Minerals, Uranium, Nutrients, MetalParts, NuclearFuel, SpaceSuits, Hardware, Weapons, ShipParts,
        // Build #474 (Jesse): 15 sky commodities, ids 145-159
        // appended (never insert — ids are stored in saves).
        // Harvested from sky nodes with sky harvester equipment
        // (SkyHarvest.cs), then tractor-beamed in like any drop.
        CloudWater, StormChargeCells, HighAltitudeIceCrystals, AuroraGas, JetStreamSilk, SkyPlankton, FloatingIslandTimber, Windstone, OzoneCanisters, MeteorDust, CloudCoral, StormPetrelFeathers, HighAltitudeHerbs, SolarSailCloth, RainbowPrismShards,
        // Build #474 (Jesse): 15 underwater (160-174), 15 ground
        // (175-189) and 15 space (190-204) commodities appended.
        AbyssalPearls, CoralShards, KelpFiber, BioluminescentGel, HydrothermalMinerals, SeabedDiamonds, TrenchCrystals, SeaGrapes, BrineCrystals, VolcanicGlass, ManganeseNodules, SunkenRelics, AbyssalOil, MethaneHydrate, ReefResin, DesertGlass, CanyonCopper, MesaClay, PrairieGrain, ForestResin, MountainCrystal, AlluvialGold, ObsidianShards, AmberNuggets, CactusFruit, WildHoney, TimberLogs, GraniteBlocks, PeatMoss, ClayPigments, AsteroidIce, CometGas, SolarWindParticles, NebulaDust, PulsarCrystals, LunarRegolith, Helium3, ZeroGCrystals, InterstellarIce, AntimatterMotes, QuantumFoam, NeutronMatter, CosmicAmber, RadiationCells, DarkIce,
        // Build #475 (Jesse): Spice Melange (205, Arrakis
        // only) + 12 Terran mine minerals (206-217).
        SpiceMelange, TerranIronOre, CopperVeinOre, TinVeinOre, AnthraciteCoal, QuartzCrystals, AmethystGeodes, EmeraldVeinGems, RubyVeinGems, SapphireVeinGems, PlatinumNuggets, PitchblendeOre, TerranMithrilOre,
        // Build #475 expansion: gems/stones/ores/fossils
        // 218-239.
        DiamondVeinGems, OpalVeinGems, TopazVeinGems, JadeVeinStone, TurquoiseVeinStone, GarnetVeinGems, PeridotVeinGems, AquamarineVeinGems, OnyxVeinStone, MoonstoneVeinGems, MarbleBlocks, SlateSheets, BasaltColumns, SandstoneBlocks, LimestoneBlocks, SilverVeinOre, LeadVeinOre, ZincVeinOre, NickelVeinOre, FossilShells, DinosaurBones, PetrifiedWood,
        // Build #496 (Jesse, v488 piece 2): shot-fish piece
        // commodities, ids 240-252 appended (never insert —
        // ids are stored in saves). One per OceanFishing
        // species, in EasyFish / Sharks / Whales array order.
        // A shot fish drops these as 1 t pieces (NpcCargoDrop
        // crates, tractor-beamed in like any drop); the whole
        // Deep catch commodities above stay the harpoon catch.
        FishSwarmPieces, JellyfishPieces, GulperEelPieces, AnglerfishPieces, ColorsquidPieces, GoliathShrimpPieces,
        BoneSharkPieces, DevilfishPieces, MarlinPieces,
        ToothWhalePieces, MantaPieces, NautilusPieces, LoricateTurtlePieces }

    // Build #518 (Jesse 2026-12-24): GoF2 basic mission types +
    // new Groundfire types APPENDED (ints stored in saves).
    public enum MissionType { Delivery, Bounty, Scan,
        Escort, DestroyPirates, SpaceWaste, CommodityRequest,
        MissingFolder, AsteroidMining, Patrol, Rescue,
        PassengerTransport, BlockadeRun, Salvage, Race,
        // Story campaign types APPENDED (v548, Jesse - never
        // insert, int values are stored in saves).
        Courier, PirateBattle, Boss, TestFlight }

    // 2026-11-29 garagevehicles: 17 converted GLB vehicles APPENDED (never
    // insert - the int values are stored in saves). Warthog = 20 and
    // CyberpunkTruck = 21 are the next values, reserved for when their
    // Sketchfab GLBs land (pending download, NOT in this build).
    // MagicSchoolBus = 215 and MagicSchoolBusNormal = 216 (explicit —
    // values 22-214 belong to the gof2/gof1/VoidCarrierV2/Space
    // Commander/GoF3/submarine bands; 215 was the hypothetical tanker1 /
    // Drive-1 slot, now claimed by the space bus, 216 by the normal bus
    // — Zephyr = 217, VolNoor = 218 (2026-11-30 GoF1); MoonRover = 219,
    // MoonHauler = 220 (2026-11-30 moon rovers); tanker1 /
    // Drive-1 start at 221+ if they ever land).
    public enum VehicleId { Duster, Bulwark, Mammoth, DeLorean, Batmobile,
        Nemesis, TerzoMillennio, MercHovercar, CyberpunkHovercar, FlyingCar,
        SciFiCar, TronCitizenCar, RetroCar, FutureCar, Whaler, CyberpunkCar,
        Corvette, MuscleCar, PoliceCar, CyberpunkCar2, MagicSchoolBus = 215,
        MagicSchoolBusNormal = 216,
    // 2026-11-29 gof2ships: 59 stock Galaxy on Fire 2 ships APPENDED (never
    // insert - the int values are stored in saves). Values 22..80 are claimed
    // by this file; the GoF1 / Space Commander / submarine / Drive agents start
    // at 81+. Dummies 13/14/15/50/53 (name "-" in ships.bin) are NOT ships.
        Gof2Betty = 22, Gof2Teneta = 23, Gof2Hiro = 24, Gof2Badger = 25,
        Gof2Dace = 26, Gof2Inflict = 27, Gof2Hector = 28, Gof2Anaan = 29,
        Gof2VoidX = 30, Gof2HSoc = 31, Gof2Phantom = 32, Gof2Hernstein = 33,
        Gof2Type43 = 34, Gof2Kinzer = 35, Gof2Ward = 36, Gof2Hatsuyuki = 37,
        Gof2NuyangII = 38, Gof2Cicero = 39, Gof2Aegir = 40, Gof2Groza = 41,
        Gof2Azov = 42, Gof2Velasco = 43, Gof2Tyrion = 44, Gof2Hera = 45,
        Gof2Taipan = 46, Gof2Veteran = 47, Gof2Mantis = 48, Gof2BergerCrossXT = 49,
        Gof2Salvhn = 50, Gof2Wasp = 51, Gof2Furious = 52, Gof2Razor6 = 53,
        Gof2NightOwl = 54, Gof2Cormorant = 55, Gof2Cronus = 56, Gof2Typhon = 57,
        Gof2SKanarr = 58, Gof2Nemesis = 59, Gof2KSuukk = 60, Gof2VolNoor = 61,
        Gof2Wraith = 62, Gof2Specter = 63, Gof2Bloodstar = 64, Gof2BlueFyre = 65,
        Gof2GatorCustom = 66, Gof2Amboss = 67, Gof2Scimitar = 68, Gof2Rhino = 69,
        Gof2Gryphon = 70, Gof2Nasrrk = 71, Gof2GrozaMkII = 72,
        Gof2BergerCrossSpecial = 73, Gof2KinzerRS = 74, Gof2PhantomXT = 75,
        Gof2TenetaRED = 76, Gof2Darkzov = 77, Gof2Ghost = 78, Gof2DarkAngel = 79,
        Gof2NTirrk = 80,
    // 2026-11-29 gof1ships: 17 Galaxy on Fire 1 ships APPENDED (never
    // insert - the int values are stored in saves). Values 81..97 are
    // claimed by this file; driveships2 (Void Carrier V2) = 98;
    // the Space Commander / submarine / Drive-1 agents start at 99+.
    // Warthog = 20 and CyberpunkTruck = 21 stay reserved (bare names -
    // their Sketchfab GLBs have not landed).
        Icarus = 81, Centaur = 82, Hiro = 83, Hawk = 84,
        HSoc = 85, Phantom = 86, Ward = 87, Groza = 88,
        Hera = 89, Razor6 = 90, Fury = 91, Wraith = 92,
        Draaken = 93, Rhino = 94, Gryphon = 95, Nasrrk = 96,
        Skanarr = 97,
        // 2026-11-29 driveships2: Void Carrier V2 = 98 (first value of
        // the agreed 98+ band; gof2ships claimed 22..80, gof1ships
        // 81..97). Warthog = 20 and CyberpunkTruck = 21 stay reserved
        // (bare names — their Sketchfab GLBs have not landed).
    // 2026-11-29 spacecommander: 26 Space Commander War and Trade ships
    // APPENDED (never insert - the int values are stored in saves).
    // Values 99..124, roster order. GoF3 starts at 125; submarine at 204.
    // All 26 converted from the official Play v1.7.1 base.apk —
    // no PENDING patch remains (the 9 ships missing from v1.5.3
    // were all recovered from base.apk).
        VoidCarrierV2 = 98,
        SCVulture = 99, SCHawk, SCEagle, SCHornet, SCCobra, SCManta, SCBlackSwan,
        SCViper, SCMamba, SCPretorian, SCCaesar, SCBrutus, SCTriad, SCQuad,
        SCDoomRider, SCExecutor, SCApocalypse, SCGodzilla, SCRodan, SCGidorah,
        SCGorilla, SCRhino, SCHippo, SCRex, SCBronto, SCMule,
    // 2026-11-29 driveships (GoF3): 79 Galaxy on Fire 3: Manticore
    // ships APPENDED (never insert - the int values are stored in
    // saves). Values 125..203 are claimed by this file; the submarine
    // agent starts at 204+. Space Commander took 99..124, driveships2
    // VoidCarrierV2 = 98 sits earlier in the file, right after
    // CyberpunkCar2; Warthog = 20 and CyberpunkTruck = 21 stay
    // reserved (bare names - their Sketchfab GLBs have not landed).
        Gof3Inouac600 = 125, Gof3Inouac601 = 126, Gof3Nivelian201 = 127, Gof3Nivelian201Blackred = 128,
        Gof3Nivelian201Gold = 129, Gof3Nivelian201Grgath = 130, Gof3Nivelian205 = 131, Gof3Nivelian205Gold = 132,
        Gof3Nivelian206 = 133, Gof3Nivelian206Gold = 134, Gof3Nivelian206Moornta2 = 135, Gof3Nivelian207 = 136,
        Gof3Nivelian207Gold = 137, Gof3Nivelian208 = 138, Gof3Nivelian208Gold = 139, Gof3Nivelian208Mkktbkkt = 140,
        Gof3Nivelian208Sutoeshii = 141, Gof3Nivelian209 = 142, Gof3Nivelian209Gold = 143, Gof3Nivelian210 = 144,
        Gof3Nivelian210Gold = 145, Gof3Nivelian220 = 146, Gof3Nivelian221 = 147, Gof3Nivelian222 = 148,
        Gof3Nivelian222Gold = 149, Gof3Nivelian222KhadorE2017s03 = 150, Gof3Retro000 = 151, Gof3Retro002 = 152,
        Gof3Terran000 = 153, Gof3Terran000Gold = 154, Gof3Terran000Grgath = 155, Gof3Terran000Red = 156,
        Gof3Terran001 = 157, Gof3Terran001Gold = 158, Gof3Terran001Grgath = 159, Gof3Terran003 = 160,
        Gof3Terran003Atlas2 = 161, Gof3Terran003Gold = 162, Gof3Terran004 = 163, Gof3Terran004Acheron2 = 164,
        Gof3Terran004Gold = 165, Gof3Terran005 = 166, Gof3Terran005Gold = 167, Gof3Terran006 = 168,
        Gof3Terran006Gold = 169, Gof3Terran008 = 170, Gof3Terran008Goldgorgon = 171, Gof3Terran009 = 172,
        Gof3Terran009Gold = 173, Gof3Terran020 = 174, Gof3Terran020Dragon = 175, Gof3Terran021 = 176,
        Gof3Terran022 = 177, Gof3Terran022Gold = 178, Gof3Terran031 = 179, Gof3Terran031Gold = 180,
        Gof3Vossk100 = 181, Gof3Vossk100Gold = 182, Gof3Vossk101 = 183, Gof3Vossk101Gold = 184,
        Gof3Vossk102 = 185, Gof3Vossk102Greyshadow = 186, Gof3Vossk103 = 187, Gof3Vossk103Gold = 188,
        Gof3Vossk103Greyshadow = 189, Gof3Vossk107 = 190, Gof3Vossk107Gold = 191, Gof3Vossk108 = 192,
        Gof3Vossk108Gold = 193, Gof3Vossk108Mardk2 = 194, Gof3Vossk109 = 195, Gof3Vossk109Gold = 196,
        Gof3Vossk110 = 197, Gof3Vossk110Gold = 198, Gof3Vossk120 = 199, Gof3Vossk121 = 200,
        Gof3Vossk122 = 201, Gof3Vossk122Gold = 202, Gof3Vossk122Shamash2 = 203,
    // 2026-11-29 submarine: 11 Deep 3D Submarine Odyssey ships APPENDED
    // (never insert - the int values are stored in saves). Values 204..214
    // are claimed by this file; Drive-1 starts at 215+.
        SubIno = 204, SubOkeanos, SubTriops, SubDagon, SubDerketo, SubNymphe,
        SubTitan, SubHyperion, SubPontos, SubLir, SubAquarius = 214,
    // 2026-11-30 missing-vehicles: GoF1's last two ships APPENDED
    // (never insert - the int values are stored in saves). Zephyr = 217,
    // VolNoor = 218; MoonRover = 219, MoonHauler = 220 (2026-11-30 moon
    // rovers); SeaQuest = 221 (2026-12-01 seaQuest DSV submarine,
    // Jesse-provided FBX render set); SC colour variants = 222..244
    // (2026-12-01 spacecommander paint: every distinct (hull, colours)
    // combination from Jesse's screenshots gets its own version —
    // same hull/stats as its base, suffixed display name);
    // tanker1 / Drive-1 start at 246+ if they ever land.
        Zephyr = 217, VolNoor = 218, MoonRover = 219, MoonHauler = 220, SeaQuest = 221,
    // 2026-12-01 spacecommander variants: 23 colour variants of the 19
    // painted SC hulls APPENDED (never insert - the int values are stored
    // in saves). Values 222..244; each shares its base hull's stats,
    // model and ResourcePath (except the five own-OBJ variants, which
    // carry their own Resources dir — see SpaceCommanderVehicleMaterials).
    // Roster order, grouped by base hull: Vulture x4, Triad, Quad x4,
    // Doom Rider x2, Executor x2, Godzilla x2, Rodan x2, Gorilla x2,
    // Rhino x2, Bronto, Mule.
        SCVultureEmber = 222, SCVultureJade = 223, SCVultureShadow = 224,
        SCVultureGhost = 225, SCTriadGold = 226, SCQuadAzure = 227,
        SCQuadCrimson = 228, SCQuadGold = 229, SCQuadJade = 230,
        SCDoomRiderEmber = 231, SCDoomRiderCrimson = 232,
        SCExecutorSlate = 233, SCExecutorEmber = 234,
        SCGodzillaSolar = 235, SCGodzillaVerdant = 236,
        SCRodanSolar = 237, SCRodanCopper = 238,
        SCGorillaCrimson = 239, SCGorillaJade = 240,
        SCRhinoCrimson = 241, SCRhinoJade = 242,
        SCBrontoGold = 243, SCMuleSlate = 244,
        // 2026-12-01 mech: SCMech = 245 — the Space Commander Mech
        // (Mech_12, misc folder), hull-paneled watertight.
        // 2026-12-01 Jesse ships: the 12 website/pCloud mod vehicles
        // + the 3 Discord ships as BUILT-IN ships (never insert -
        // the int values are stored in saves). Values 246..260;
        // tanker1 / Drive-1 start at 301+ if they ever land
        // (296 is the Dark Knight Tumbler, build #51; 297 is the
        // Batpod, build #53; 298 is the second Tumbler, build #54;
        // 299 is the Tank Tracks Tumbler, build #55; 300 is the
        // Tumbler + Canon, build #56).
        SCMech = 245, BatwingFlash = 246, BatwingArkhamAsylum = 247,
        BatwingBatplane1985 = 248, BatwingShadowbot = 249,
        BatwingTAS = 250, BatwingForever = 251, BatwingJLCrisis = 252,
        BatwingTDKR = 253, BatwingArkhamKnight = 254, Batwing1989 = 255,
        InnerspaceXForm = 256, StarFury = 257, ShadowShip = 258,
        VoidNecro = 259, VoidCommandShip = 260,

        // 2026-12-02 crashdrive2: 35 Crash Drive 2 vehicles APPENDED
        // (never insert - the int values are stored in saves).
        // Values 261..295; tanker1 / Drive-1 start at 301+ if they
        // ever land (296 is the Dark Knight Tumbler, build #51;
        // 297 is the Batpod, build #53; 298 is the second Tumbler,
        // build #54; 299 is the Tank Tracks Tumbler, build #55;
        // 300 is the Tumbler + Canon, build #56).
        CD2RustyTruck = 261, CD2Taxi = 262, CD2CargoTruck = 263,
        CD2EnergyCar = 264, CD2MuscleHazard = 265, CD2RallyCar = 266,
        CD2GreenBuggy = 267, CD2EuroTruck = 268, CD2Bus = 269,
        CD2MonsterTruck = 270, CD2VintageCar = 271, CD2BlueIndustrialTruck = 272,
        CD2WhiteLimousine = 273, CD2IcecreamVan = 274, CD2PoliceCar = 275,
        CD2Ambulance = 276, CD2Schoolbus = 277, CD2DiabloTruck = 278,
        CD2RedIndustrialTruck = 279, CD2BlackLimousine = 280, CD2RedBuggy = 281,
        CD2FireTruck = 282, CD2SWATVan = 283, CD2Hotrod = 284,
        CD2Coolbus = 285, CD2Tank = 286, CD2Jeep = 287,
        CD2Pimpmobile = 288, CD2Snowplow = 289, CD2NewsVan = 290,
        CD2TankFastfire = 291, CD2TankHeavy = 292, CD2TankLight = 293,
        CD2TankRegular = 294, CD2TankSmasher = 295,
        // 2026-12-02 build #51: Dark Knight Tumbler Batmobile —
        // Sketchfab "Batmobile-The Dark Knight Tumbler" by Gravity
        // Jack (CC-BY-4.0). Next free id after the CD2 band.
        Tumbler = 296,
        // 2026-12-02 build #53: Batpod — Sketchfab "Batpod -
        // Batman" by unleasharun (CC-BY-4.0). Next free id after
        // the Tumbler.
        Batpod = 297,
        // 2026-12-02 build #54: second Tumbler — Sketchfab "The
        // Tumbler - Textured and Rigged" by Light.k (CC-BY-4.0).
        // Next free id after the Batpod.
        TumblerRigged = 298,
        // 2026-12-03 build #55: third Tumbler — Sketchfab
        // "Tumbler + Tank Tracks" by S.York-Designs (CC
        // Attribution). Takes the id reserved for it (299);
        // the Canon (300) already took the next free id.
        TumblerTracks = 299,
        // 2026-12-03 build #56: fourth Tumbler — Sketchfab
        // "Tumbler + Canon" by S.York-Designs (CC Attribution).
        // 299 is build #55 (Tank Tracks Tumbler); this takes
        // the next free id after that. Next free id after this
        // is 301.
        TumblerCanon = 300,
        // 2026-12-08 build #267: the 33 missing Babylon 5 ships
        // (catalog #1..#35 minus #13 StarFury = 257 and #17
        // ShadowShip = 258, already in the tree). IDs 301..333,
        // in catalog order. Next free id after this is 334.
        BlueStarScout = 301,
        NarnFrazi = 302,
        MinbariNial = 303,
        ShadowVessel = 304,
        MinbariSharlin = 305,
        VorlonTransport = 306,
        VorlonDreadnaught = 307,
        VorlonPlanetKiller = 308,
        NarnBinTak = 309,
        Zephyr109 = 310,
        Liandra = 311,
        VorlonLightning = 312,
        Whitestar = 313,
        CentauriSentri = 314,
        Excalibur = 315,
        SoulHunter = 316,
        AuroraStarfury = 317,
        BadgerStarfury = 318,
        ThunderboltStarfury = 319,
        DraziSunHawk = 320,
        VreeXorr = 321,
        AuroraStarfuryV2 = 322,
        TestStarFury = 323,
        DilgarCruiser = 324,
        StribeCruiser = 325,
        TechnomageShip = 326,
        Lintira = 327,
        MinbariGlider = 328,
        GQuan = 329,
        TLoth = 330,
        Spitfire = 331,
        ShadowScout = 332,
        Tinashi = 333,
        // 2026-12-08: 20 new submarines (10 realistic + 10 sci-fi)
        // APPENDED (never insert - the int values are stored in
        // saves). IDs 334..353, in list order (R1..R10, S1..S10).
        // 300..319 were NOT free: TumblerCanon = 300 and the
        // Babylon 5 ships took 301..333 (build #267), so the next
        // free id after B5 (334) is used. Next free id after this
        // is 354.
        SubBenFranklin = 334, SubLowPoly = 335, SubBallistic = 336,
        SubType214 = 337, SubKSSIII = 338, SubType209 = 339,
        SubPoly1 = 340, SubPoly2 = 341, SubPoly3 = 342,
        SubYellowSubmersible = 343, SubAtlanticExplorer = 344,
        SubTitanSub = 345, SubSciFi = 346, SubConcept = 347,
        SubSword = 348, SubSpiritWalk = 349, SubUlysses = 350,
        SubUlyssesMiller = 351, SubNautilus = 352, SubCyclops = 353,
        RoboCopCar = 354,
        // 2026-12-11 build #364: Iron Man — Jesse's red-arm
        // repaint conversion, added as a vehicle. Next free id
        // after this is 356.
        IronMan = 355,
        // 2026-12-13 build #382 (v374): Atreides Ornithopter —
        // Sketchfab model by narchl (CC-BY-4.0), supplied by
        // Jesse. Next free id after this is 357.
        Ornithopter = 356,
        // 2026-12-13 build #383 (v375): Ghostbusters Ecto-1 —
        // Sketchfab model by -X-ScornGames (CC-BY-4.0),
        // supplied by Jesse. Next free id after this is 358.
        Ecto1 = 357,
        // 2026-12-14 build #384 (v376): Cybertruck —
        // Sketchfab model by sumitsvlv (CC-BY-4.0), supplied
        // by Jesse. Next free id after this is 359.
        Cybertruck = 358,
        // 2026-12-14 build #385 (v377): Mystery Machine — Sketchfab by zairiq-zairiq-123-pixar-cars-bfdi (CC-BY-4.0).
        MysteryMachine = 359,
        // 2026-12-14 build #385 (v377): Jurassic Park Jeep — Sketchfab by Zorg_Sinister (CC-BY-4.0).
        JurassicJeep = 360,
        // 2026-12-14 build #385 (v377): Jurassic Park Explorer — Sketchfab by Zorg_Sinister (CC-BY-4.0).
        JurassicExplorer = 361,
        // 2026-12-14 build #385 (v377): GMC Hummer H2 Limo — Sketchfab by maregajavier (CC-BY-4.0).
        HummerH2Limo = 362,
        // 2026-12-14 build #385 (v377): 2002 Hummer H2 — Sketchfab by zairiq-zairiq-123-pixar-cars-bfdi (CC-BY-4.0).
        HummerH2 = 363,
        // 2026-12-14 build #385 (v377): Cybertruck Variant — Sketchfab by sumitsvlv (CC-BY-4.0).
        CybertruckVariant = 364,
        // 2026-12-14 build #386 (v378): Inspector Gadget Mobile 1 — Sketchfab by Snowy1225 (CC-BY-NC-ND-4.0), split van/car.
        GadgetMobile1 = 365,
        // 2026-12-14 build #386 (v378): Inspector Gadget Mobile 2 — Sketchfab by Snowy1225 (CC-BY-NC-ND-4.0), split van/car.
        GadgetMobile2 = 366,
        // 2026-12-14 build #387 (v379): Independence Day alien fighter — supplied by Jesse (no author in GLB metadata).
        AlienFighterID4 = 367,
        // 2026-12-14 build #388 (v380): Independence Day City Destroyer — supplied by Jesse (no author in GLB metadata), underside texture supplied by Jesse.
        CityDestroyerID4 = 368,
        // 2026-12-14 build #389 (v381): Dune harvester — supplied by Jesse (no author in GLB metadata).
        DuneHarvester = 369,
        // 2026-12-15 build #391 (v383): N8 flying car — Sketchfab by NIXO (CC-BY-4.0).
        N8FlyingCar = 370,
        // 2026-12-15 build #393 (v385): Men in Black flying car — supplied by Jesse (no author in GLB metadata).
        MenInBlackFlyingCar = 371,
        // 2026-12-15 build #394 (v386): Armageddon Shuttle — supplied by Jesse (fixed file, no author in GLB metadata).
        ArmageddonShuttle = 372,
        // 2026-12-17 build #395 (v387): Starship Enterprise NCC-1701 — retextured file supplied by Jesse (no author in GLB metadata).
        EnterpriseNCC1701 = 373,
        // 2026-12-17 build #400 (v392): TMNT Turtle Van — Sketchfab by Tigerar1 (@allanromanreyes), Free Standard.
        TmntTurtleVan = 374,
        // 2026-12-17 build #400 (v392): Optimus Prime G1 Truck and Trailer — model made by Jesse himself (no author in GLB metadata).
        OptimusPrimeG1 = 375,
        // 2026-12-17 build #400 (v392): Optimus Prime Movie Truck and Trailer — supplied by Jesse (no author in GLB metadata), credited Jesse.
        OptimusPrimeMovie = 376,
        // 2026-12-17 build #400 (v392): Classic Bumblebee Camaro (second-generation) — supplied by Jesse (no author in GLB metadata), credited Jesse.
        BumblebeeClassicCamaro = 377,
        // 2026-12-17 build #400 (v392): Modern Bumblebee Camaro (fifth-generation) — supplied by Jesse (no author in GLB metadata), credited Jesse.
        BumblebeeModernCamaro = 378,
        // 2026-12-17 build #401 (v393): Knight Rider KITT — supplied by Jesse (no author in GLB metadata), credited Jesse; retextured to Jesse's reference image.
        KnightRiderKitt = 379,
        // 2026-12-17 build #401 (v393): Green Hornet Car (Black Beauty) — supplied by Jesse (no author in GLB metadata), credited Jesse; retextured to Jesse's reference, headlights glow green.
        GreenHornetCar = 380,
        // 2026-12-17 build #401 (v393): Mad Max Interceptor — supplied by Jesse (no author in GLB metadata), credited Jesse; retextured to Jesse's reference.
        MadMaxInterceptor = 381,
        // 2026-12-17 build #401 (v393): General Lee — supplied by Jesse (no author in GLB metadata), credited Jesse; retextured to Jesse's reference (01 doors, GENERAL LEE roof text + roof flag).
        GeneralLee = 382,
        // 2026-12-17 build #401 (v393): Mutt Cutts Van — supplied by Jesse (no author in GLB metadata), credited Jesse; retextured to Jesse's reference, front wheels straightened.
        MuttCuttsVan = 383,
        // 2026-12-17 build #401 (v393): Lightning McQueen — supplied by Jesse (no author in GLB metadata), credited Jesse; retextured to Jesse's reference (Rust-eze, 95, lightning bolt, eyes, smile).
        LightningMcQueen = 384,
        // 2026-12-18 build #412: Cloud Cutter — Jesse's Spectre flying-car design turned into a 3D model by Jesse (no author in GLB metadata), credited Jesse; starting vehicle for new games.
        CloudCutter = 385,
        // 2026-12-19 build #415: Oscar Mayer Wienermobile — supplied by Jesse (no author in GLB metadata), credited Jesse; windows repainted tinted glass at his request.
        OscarMayerWienermobile = 386,
        // Build #416: Void Dragon Boss Ship — supplied by
        // Jesse, credited Jesse / Made by Jesse.
        VoidDragonBossShip = 387,
        // 2026-12-20 build #445 (v437): Low Poly X-Wing
        // (T-65B) by Blue-Six6 (@Blue-Six6), supplied by
        // Jesse (no author/license in GLB metadata; credit
        // link is Jesse's share.google link, flagged).
        // Star Wars hangar section (VehicleOrigin).
        XWingT65B = 388,
        // 2026-12-20 build #445 (v437): HD TIE Fighter by
        // Scheissgeist (as named by Jesse; no author/license
        // in GLB metadata, flagged in CreditsUI). Star Wars
        // hangar section (VehicleOrigin).
        TieFighter = 389,
        // 2026-12-23 build #497 (v489): James Bond Lotus
        // Esprit submarine car — supplied by Jesse (GLB, no
        // author in metadata), credited Jesse; mesh/texture
        // rebuilt to his reference pictures.
        JamesBondLotusEsprit = 390,
        // 2026-12-23 build #498 (v490): Jesse's original
        // James Bond car mesh and texture, unchanged as
        // supplied, credited to Jesse. Separate variant
        // alongside the rebuilt JamesBondLotusEsprit.
        JamesBondLotusEspritOriginal = 391,
        // Build #518 (Jesse 2026-12-24): GoF2 NPC capital
        // ships — the 4 faction freighters + Terran/Vossk
        // battleships (all the capital hulls in GoF2's data;
        // no pirate/Nivelian/Midorian battleship or pirate
        // freighter exists there). Append only.
        Gof2TerranFreighter = 392, Gof2VosskFreighter = 393,
        Gof2NivelianFreighter = 394, Gof2MidorianFreighter = 395,
        Gof2TerranBattleship = 396, Gof2VosskBattleship = 397,
        // Build #519 (Jesse 2026-12-24): GoF2 Supernova
        // Terran carrier — giant space aircraft carrier
        // (sn_carrier_terran_1/2/3 merged). Append only.
        Gof2TerranCarrier = 398,
        // 2026-12-24 (Jesse): 250 original die-cast cars,
        // hangar category "Hot Wheels". Append only.
        HotWheels001 = 399,
        HotWheels002 = 400,
        HotWheels003 = 401,
        HotWheels004 = 402,
        HotWheels005 = 403,
        HotWheels006 = 404,
        HotWheels007 = 405,
        HotWheels008 = 406,
        HotWheels009 = 407,
        HotWheels010 = 408,
        HotWheels011 = 409,
        HotWheels012 = 410,
        HotWheels013 = 411,
        HotWheels014 = 412,
        HotWheels015 = 413,
        HotWheels016 = 414,
        HotWheels017 = 415,
        HotWheels018 = 416,
        HotWheels019 = 417,
        HotWheels020 = 418,
        HotWheels021 = 419,
        HotWheels022 = 420,
        HotWheels023 = 421,
        HotWheels024 = 422,
        HotWheels025 = 423,
        HotWheels026 = 424,
        HotWheels027 = 425,
        HotWheels028 = 426,
        HotWheels029 = 427,
        HotWheels030 = 428,
        HotWheels031 = 429,
        HotWheels032 = 430,
        HotWheels033 = 431,
        HotWheels034 = 432,
        HotWheels035 = 433,
        HotWheels036 = 434,
        HotWheels037 = 435,
        HotWheels038 = 436,
        HotWheels039 = 437,
        HotWheels040 = 438,
        HotWheels041 = 439,
        HotWheels042 = 440,
        HotWheels043 = 441,
        HotWheels044 = 442,
        HotWheels045 = 443,
        HotWheels046 = 444,
        HotWheels047 = 445,
        HotWheels048 = 446,
        HotWheels049 = 447,
        HotWheels050 = 448,
        HotWheels051 = 449,
        HotWheels052 = 450,
        HotWheels053 = 451,
        HotWheels054 = 452,
        HotWheels055 = 453,
        HotWheels056 = 454,
        HotWheels057 = 455,
        HotWheels058 = 456,
        HotWheels059 = 457,
        HotWheels060 = 458,
        HotWheels061 = 459,
        HotWheels062 = 460,
        HotWheels063 = 461,
        HotWheels064 = 462,
        HotWheels065 = 463,
        HotWheels066 = 464,
        HotWheels067 = 465,
        HotWheels068 = 466,
        HotWheels069 = 467,
        HotWheels070 = 468,
        HotWheels071 = 469,
        HotWheels072 = 470,
        HotWheels073 = 471,
        HotWheels074 = 472,
        HotWheels075 = 473,
        HotWheels076 = 474,
        HotWheels077 = 475,
        HotWheels078 = 476,
        HotWheels079 = 477,
        HotWheels080 = 478,
        HotWheels081 = 479,
        HotWheels082 = 480,
        HotWheels083 = 481,
        HotWheels084 = 482,
        HotWheels085 = 483,
        HotWheels086 = 484,
        HotWheels087 = 485,
        HotWheels088 = 486,
        HotWheels089 = 487,
        HotWheels090 = 488,
        HotWheels091 = 489,
        HotWheels092 = 490,
        HotWheels093 = 491,
        HotWheels094 = 492,
        HotWheels095 = 493,
        HotWheels096 = 494,
        HotWheels097 = 495,
        HotWheels098 = 496,
        HotWheels099 = 497,
        HotWheels100 = 498,
        HotWheels101 = 499,
        HotWheels102 = 500,
        HotWheels103 = 501,
        HotWheels104 = 502,
        HotWheels105 = 503,
        HotWheels106 = 504,
        HotWheels107 = 505,
        HotWheels108 = 506,
        HotWheels109 = 507,
        HotWheels110 = 508,
        HotWheels111 = 509,
        HotWheels112 = 510,
        HotWheels113 = 511,
        HotWheels114 = 512,
        HotWheels115 = 513,
        HotWheels116 = 514,
        HotWheels117 = 515,
        HotWheels118 = 516,
        HotWheels119 = 517,
        HotWheels120 = 518,
        HotWheels121 = 519,
        HotWheels122 = 520,
        HotWheels123 = 521,
        HotWheels124 = 522,
        HotWheels125 = 523,
        HotWheels126 = 524,
        HotWheels127 = 525,
        HotWheels128 = 526,
        HotWheels129 = 527,
        HotWheels130 = 528,
        HotWheels131 = 529,
        HotWheels132 = 530,
        HotWheels133 = 531,
        HotWheels134 = 532,
        HotWheels135 = 533,
        HotWheels136 = 534,
        HotWheels137 = 535,
        HotWheels138 = 536,
        HotWheels139 = 537,
        HotWheels140 = 538,
        HotWheels141 = 539,
        HotWheels142 = 540,
        HotWheels143 = 541,
        HotWheels144 = 542,
        HotWheels145 = 543,
        HotWheels146 = 544,
        HotWheels147 = 545,
        HotWheels148 = 546,
        HotWheels149 = 547,
        HotWheels150 = 548,
        HotWheels151 = 549,
        HotWheels152 = 550,
        HotWheels153 = 551,
        HotWheels154 = 552,
        HotWheels155 = 553,
        HotWheels156 = 554,
        HotWheels157 = 555,
        HotWheels158 = 556,
        HotWheels159 = 557,
        HotWheels160 = 558,
        HotWheels161 = 559,
        HotWheels162 = 560,
        HotWheels163 = 561,
        HotWheels164 = 562,
        HotWheels165 = 563,
        HotWheels166 = 564,
        HotWheels167 = 565,
        HotWheels168 = 566,
        HotWheels169 = 567,
        HotWheels170 = 568,
        HotWheels171 = 569,
        HotWheels172 = 570,
        HotWheels173 = 571,
        HotWheels174 = 572,
        HotWheels175 = 573,
        HotWheels176 = 574,
        HotWheels177 = 575,
        HotWheels178 = 576,
        HotWheels179 = 577,
        HotWheels180 = 578,
        HotWheels181 = 579,
        HotWheels182 = 580,
        HotWheels183 = 581,
        HotWheels184 = 582,
        HotWheels185 = 583,
        HotWheels186 = 584,
        HotWheels187 = 585,
        HotWheels188 = 586,
        HotWheels189 = 587,
        HotWheels190 = 588,
        HotWheels191 = 589,
        HotWheels192 = 590,
        HotWheels193 = 591,
        HotWheels194 = 592,
        HotWheels195 = 593,
        HotWheels196 = 594,
        HotWheels197 = 595,
        HotWheels198 = 596,
        HotWheels199 = 597,
        HotWheels200 = 598,
        HotWheels201 = 599,
        HotWheels202 = 600,
        HotWheels203 = 601,
        HotWheels204 = 602,
        HotWheels205 = 603,
        HotWheels206 = 604,
        HotWheels207 = 605,
        HotWheels208 = 606,
        HotWheels209 = 607,
        HotWheels210 = 608,
        HotWheels211 = 609,
        HotWheels212 = 610,
        HotWheels213 = 611,
        HotWheels214 = 612,
        HotWheels215 = 613,
        HotWheels216 = 614,
        HotWheels217 = 615,
        HotWheels218 = 616,
        HotWheels219 = 617,
        HotWheels220 = 618,
        HotWheels221 = 619,
        HotWheels222 = 620,
        HotWheels223 = 621,
        HotWheels224 = 622,
        HotWheels225 = 623,
        HotWheels226 = 624,
        HotWheels227 = 625,
        HotWheels228 = 626,
        HotWheels229 = 627,
        HotWheels230 = 628,
        HotWheels231 = 629,
        HotWheels232 = 630,
        HotWheels233 = 631,
        HotWheels234 = 632,
        HotWheels235 = 633,
        HotWheels236 = 634,
        HotWheels237 = 635,
        HotWheels238 = 636,
        HotWheels239 = 637,
        HotWheels240 = 638,
        HotWheels241 = 639,
        HotWheels242 = 640,
        HotWheels243 = 641,
        HotWheels244 = 642,
        HotWheels245 = 643,
        HotWheels246 = 644,
        HotWheels247 = 645,
        HotWheels248 = 646,
        HotWheels249 = 647,
        HotWheels250 = 648,
        // 2026-12-24 (Jesse): blue Hot Wheels shark car, his supplied model.
        BlueShark = 649,
        // v581 (Jesse, 2026-12-27): Green / Red Ranger Cars,
        // supplied by Jesse (original GLB mesh + texture as
        // supplied, no author in metadata), credited Jesse.
        GreenRangerCar = 650,
        RedRangerCar = 651,
        // v600 (Jesse, 2026-12-28): Jim Hopper Police Blazer
        // supplied by Jesse (GLB, no author in metadata),
        // credited Jesse; retextured CHIEF / HAWKINS POLICE
        // DEPT. + red/blue light bar. Idea by Sarah.
        JimHopperPoliceBlazer = 652,
        // v601 (Jesse, 2026-12-28): Surfer Boy Pizza Van
        // supplied by Jesse (GLB, no author in metadata),
        // credited Jesse; retextured Surfer Boy Pizza
        // lettering to his reference image. Idea by Sarah.
        // Purchase only on the Stranger Things planet.
        SurferBoyPizzaVan = 653,
        // v602 (Jesse, 2026-12-28): Murray's Truck
        // supplied by Jesse (GLB, no author in metadata),
        // credited Jesse; retextured Bradley's BIG BOY
        // lettering to his reference image. Idea by Sarah.
        // Purchase only on the Stranger Things planet.
        MurraysTruck = 654,
        // v603 (Jesse, 2026-12-28): Billy's Blue Camaro
        // supplied by Jesse (GLB, no author in metadata),
        // credited Jesse; windows fixed + readable plate
        // to his reference image. Idea by Sarah.
        // Purchase only on the Stranger Things planet.
        BillysBlueCamaro = 655,
        // v622 (Jesse, 2026-12-29): Batman Forever Batmobile
        // supplied by Jesse (GLB, no author in metadata),
        // credited Jesse; wheels retextured with clear bat
        // symbol on blue hub, blue light at very top removed.
        BatmanForeverBatmobile = 656,
        // v623 Jesse supplied, credited Jesse; clear bat/generic wheel symbol, top black.
        BatmanAndRobinBatmobile = 657,
        // v625 Jesse supplied, credited Jesse.
        ArkhamKnightBatmobile = 658,
        // v626 Jesse supplied, credited Jesse.
        BatmanAnimatedSeriesBatmobile = 659,
        // v627 Jesse supplied, credited Jesse.
        BatfleckBatmobile = 660,
        // v628 Jesse supplied, credited Jesse.
        TNABBatmobile = 661 }

    public static class WorldData
    {
        public const int TerrainSeed = 1337;

        // Town positions from DESIGN.md §10 (Y = town base height).
        public static readonly Vector3 DusthavenPos = new Vector3(-600f, 12f, -600f);
        public static readonly Vector3 IronFlatsPos = new Vector3(600f, 18f, -500f);
        public static readonly Vector3 RustportPos = new Vector3(0f, 8f, 600f);

        // 2026-11-30 (Jesse: new towns in the five new regions): one
        // town per new region, near the region centre. Base heights
        // are the sampled pre-flatten terrain height at the centre,
        // rounded to whole metres (same pattern as the desert towns'
        // Y values), verified against a standalone C# port of
        // TerrainGenerator's height functions (Python port matched
        // it to ~0.01 m):
        //   Timberfall (-2000, 0) Forest, sampled -6.77 -> -7
        //   Goldfield (2000, 0) Savanna, sampled -1.24 -> -1
        //   Canopy (0, 2000) Jungle, sampled -0.63 -> -1
        //   Frostholm (-2000, 2000) Winter, sampled 11.71 -> 12
        //   Stonepeak (2070, 2270) Mountains, sampled 38.2 -> 38:
        //   the exact region centre (2000, 2000) is a 124.7 m ridge
        //   with 91 m of relief inside 60 m — no town pad fits there
        //   — so the town sits 279 m NE in the valley floor below
        //   it (lowest flat-ish ground within 300 m of the centre;
        //   the flattest spot found, (2280, 1760), is 369 m out).
        public static readonly Vector3 TimberfallPos = new Vector3(-2000f, -7f, 0f);
        public static readonly Vector3 GoldfieldPos = new Vector3(2000f, -1f, 0f);
        public static readonly Vector3 CanopyPos = new Vector3(0f, -1f, 2000f);
        public static readonly Vector3 FrostholmPos = new Vector3(-2000f, 12f, 2000f);
        public static readonly Vector3 StonepeakPos = new Vector3(2070f, 38f, 2270f);

        // 2026-12-08 (build #257, Jesse): the Pirate Home World
        // has SIXTEEN ground towns, not 8 — the Terran template's
        // 8 ground-town positions cover the first 8 pirate towns
        // (Jack Sparrow..Henry Morgan), and these 8 extra positions
        // spread the other 8 (Long John Silver..Edward Low) across
        // the land rect so the 16 towns connect by intersecting
        // roads. Y values follow the region the position sits in
        // (Forest -7, Savanna -1, Jungle -1, Winter 12); the
        // TownBuilder flattens terrain near each town, as for the
        // Terran towns.
        public static readonly Vector3 PirateLongJohnSilverPos = new Vector3(-1500f, -7f, -300f);
        public static readonly Vector3 PirateCaptainFlintPos = new Vector3(1500f, -1f, -300f);
        public static readonly Vector3 PirateHectorBarbossaPos = new Vector3(-1500f, -7f, 1200f);
        public static readonly Vector3 PirateDreadPirateRobertsPos = new Vector3(1500f, -1f, 1200f);
        public static readonly Vector3 PirateCalicoJackPos = new Vector3(-1000f, 12f, 2500f);
        public static readonly Vector3 PirateBartholomewRobertsPos = new Vector3(1000f, 12f, 2500f);
        public static readonly Vector3 PirateMaryReadPos = new Vector3(-2500f, -7f, 1000f);
        public static readonly Vector3 PirateEdwardLowPos = new Vector3(2500f, -1f, 1000f);

        public static readonly Vector3 PlayerSpawn = new Vector3(-580f, 12f, -580f);

        // 2026-11-30: station positions (OceanBuilder layout).
        // Oil rig deck (0, 6, -850); sky station pad (0, 200, 0);
        // underwater station pad (-150, -1000, -950), a floating
        // platform in the trench shaft (2026-11-30, Jesse: station
        // at 1000 m — was -29998 m on the trench floor; the floor
        // stays at -30000 m below it).
        public static readonly Vector3 OilRigPos = new Vector3(0f, 6f, -850f);
        public static readonly Vector3 SkyStationPos = new Vector3(0f, 200f, 0f);
        public static readonly Vector3 WaterStationPos = new Vector3(-150f, -1000f, -950f);

        // 2026-11-30 (Jesse: new ground regions + ocean on all
        // sides): the landmass is six 2000x2000 m regions in a 3x2
        // grid — Desert (existing, centre), Forest (W), Savanna (E),
        // Jungle (N), Winter (NW), Mountains (NE). The land rect is
        // the shoreline on all four sides: south z -700 (unchanged),
        // north z 3000, west x -3000, east x 3000.
        // 2026-12-07 (build #246 — Jesse: "Increase the ocean
        // areas on planets that have them 5 times as large"): the
        // ocean now runs 6200 m out from every shore — x
        // -9200..9200, z -6900..9200. The 5x is by AREA, not by
        // width: land rect 6000x3700, old ocean area (10000x7700
        // - 6000x3700) 54,800,000 m^2; new ocean area
        // (18400x16100 - 6000x3700) 274,040,000 m^2 = 5.0007x.
        // The coastline and the land rect do not move — the ocean
        // grows outward, so no town, road or garage floods.
        // Mars keeps the OLD rect below (MarsOcean*): Mars has no
        // ocean, its old ocean ring is land, and Jesse's brief
        // leaves Mars alone — so Mars land and Mars playable
        // limits stay at the old rect while Terran/Vossk/Void
        // grow. The For-helpers below return the Mars rect for
        // Mars and the new rect for every other world, all in
        // WORLD coords (the X helpers add the world's offset —
        // Mars included, so Mars reads 55000..65000, not
        // -5000..5000: WorldBounds, GalaxyTravel and WorldMapUI
        // all compare world positions against these).
        public const float LandMinX = -3000f;
        public const float LandMaxX = 3000f;
        public const float LandMinZ = -700f;
        public const float LandMaxZ = 3000f;
        public const float OceanMinX = -9200f;
        public const float OceanMaxX = 9200f;
        public const float OceanMinZ = -6900f;
        public const float OceanMaxZ = 9200f;
        public const float MarsOceanMinX = -5000f;
        public const float MarsOceanMaxX = 5000f;
        public const float MarsOceanMinZ = -2700f;
        public const float MarsOceanMaxZ = 5000f;

        // 2026-12-02 (Jesse: galaxy map, build 16 world layer):
        // the Vossk homeworld is the whole Terran world copied
        // +20,000 m on X (plan §2 — clears the Terran star shell
        // by 3,500 m, invisible from Terran past the 6,000 m far
        // plane). Every Vossk position = Terran position + offset.
        // ---- Build #407 / v399 (Jesse: floating-origin relayout) ----
        // The 466 worlds keep their LOGICAL offsets ((int)world *
        // 20000 m, farthest 9,300,000 m — Kappa), but the scene
        // origin floats to the player's world: OriginX is that
        // world's logical offset and every render/physics position
        // is logical - OriginX, so the current world always sits at
        // x ~ 0 where float32 spacing is sub-millimetre (at
        // 9,300,000 m it is ~1 m — the ship/terrain warp Jesse
        // filmed on Kappa in v397/v398). This class is the single
        // conversion point: WorldOffsetFor, the named *OffsetX /
        // *Offset properties above/below, WorldForX and TownPos
        // all speak RENDER space. WorldOrigin.ShiftTo (called from
        // GameManager.CurrentWorld's setter) moves every scene root
        // by the delta on a world change — relative geometry is
        // unchanged, other worlds stay 20,000 m+ away — and raises
        // OnOriginShifted so systems holding cached render
        // positions adjust them by the same delta. Saves store the
        // LOGICAL position (see GameManager.BuildSaveData), so old
        // and new builds read each other's saves.
        public static float OriginX { get; private set; }
        public static WorldId OriginWorld { get; private set; }
        public static event System.Action<float> OnOriginShifted;

        /// <summary>The world's logical (pre-relayout) X offset —
        /// the save-file / identity coordinate, never a render
        /// position. Every world is (int)world * 20000 m: Terran 0,
        /// Vossk 20000, Earth 540000, Arrakis 560000, first GoF2
        /// 1040000, first Neox 3720000, first Extra 4220000, Kappa
        /// (465) 9300000.</summary>
        public static float LogicalOffsetFor(WorldId world)
        {
            return (int)world * 20000f;
        }

        /// <summary>Render-space X of a logical X.</summary>
        public static float ToRenderX(float logicalX) { return logicalX - OriginX; }

        /// <summary>Logical X of a render-space X.</summary>
        public static float ToLogicalX(float renderX) { return renderX + OriginX; }

        /// <summary>Called only by WorldOrigin.ShiftTo, before the
        /// roots move, so position helpers already speak the new
        /// render space while the shift runs.</summary>
        public static void SetOrigin(WorldId world)
        {
            OriginWorld = world;
            OriginX = LogicalOffsetFor(world);
        }

        /// <summary>Called only by WorldOrigin.ShiftTo, after the
        /// roots move: cached render positions adjust by deltaX.</summary>
        public static void RaiseOriginShifted(float deltaX)
        {
            if (OnOriginShifted != null)
            {
                OnOriginShifted.Invoke(deltaX);
            }
        }

        public static float WorldOffsetX { get { return 20000f - OriginX; } }
        public static Vector3 WorldOffset { get { return new Vector3(WorldOffsetX, 0f, 0f); } }
        // First Vossk TownId value (VosskDusthaven = 22); the
        // Terran towns are 0-21, the Vossk mirror 22-43.
        public const int VosskTownOffset = 22;
        // 2026-12-05 (Jesse — Void homeworld, build #144): the
        // Void homeworld is the whole Terran world copied
        // +40,000 m on X — the same +20,000 m step again past
        // Vossk, so the Vossk/Void midpoint (x = 30000) clears
        // the Vossk star shell the same way the Terran/Vossk
        // midpoint (x = 10000) clears Terran's. Every Void
        // position = Terran position + VoidOffsetX.
        public static float VoidOffsetX { get { return 40000f - OriginX; } }
        public static Vector3 VoidOffset { get { return new Vector3(VoidOffsetX, 0f, 0f); } }
        // First Void TownId value (VoidDusthaven = 44); the
        // Vossk mirror is 22-43, the Void mirror 44-65. All
        // 22 are appended (same order as Terran/Vossk) so the
        // mirror arithmetic stays uniform — but only the 8
        // ground towns + SkyStation are ever BUILT in the Void
        // world (no water/deep stations, no oil rig, no mine);
        // the unbuilt towns never get GarageZones, so they can
        // never appear in the DEST/KAHDOR pickers (which read
        // live GarageZones, not the enum).
        public const int VoidTownOffset = 44;
        // 2026-12-06 (Jesse — Martian Prime, build #186): the
        // fourth homeworld is the whole Terran world copied
        // +60,000 m on X — the same +20,000 m step again past
        // Void, so the Void/Mars midpoint (x = 50000) clears the
        // Void star shell the same way the earlier midpoints clear
        // theirs. Every Mars position = Terran position +
        // MarsOffsetX.
        public static float MarsOffsetX { get { return 60000f - OriginX; } }
        public static Vector3 MarsOffset { get { return new Vector3(MarsOffsetX, 0f, 0f); } }
        // First Mars TownId value (MarsDusthaven = 66); the Void
        // mirror is 44-65, the Mars mirror 66-87. All 22 are
        // appended (same order as Terran/Vossk/Void) so the mirror
        // arithmetic stays uniform — but only the 8 ground towns +
        // SkyStation are ever BUILT in the Mars world (no ocean, no
        // water/deep stations, no oil rig, no mine); the unbuilt
        // towns never get GarageZones, so they can never appear in
        // the DEST/KAHDOR pickers (which read live GarageZones,
        // not the enum).
        public const int MarsTownOffset = 66;

        // 2026-12-08 (Jesse — build #257, three new worlds): the
        // Nivelian Home World is the whole Terran world copied
        // +80,000 m on X, Midorian +100,000 m, Pirate +120,000 m —
        // the same +20,000 m step again past Mars. Every new-world
        // position = Terran position + its offset.
        public static float NivelianOffsetX { get { return 80000f - OriginX; } }
        public static Vector3 NivelianOffset { get { return new Vector3(NivelianOffsetX, 0f, 0f); } }
        public static float MidorianOffsetX { get { return 100000f - OriginX; } }
        public static Vector3 MidorianOffset { get { return new Vector3(MidorianOffsetX, 0f, 0f); } }
        public static float PirateOffsetX { get { return 120000f - OriginX; } }
        public static Vector3 PirateOffset { get { return new Vector3(PirateOffsetX, 0f, 0f); } }
        // 2026-12-08 (build #260, Jesse): seven new home
        // worlds - Octopod +140,000 m, Grey +160,000 m,
        // Bobolian +180,000 m, Ceti +200,000 m, Leonid
        // +220,000 m, Occular +240,000 m, Old Ones +260,000 m
        // - the same +20,000 m step again past Pirate. Every
        // new-world position = Terran position + its offset.
        public static float OctopodOffsetX { get { return 140000f - OriginX; } }
        public static Vector3 OctopodOffset { get { return new Vector3(OctopodOffsetX, 0f, 0f); } }
        public static float GreyOffsetX { get { return 160000f - OriginX; } }
        public static Vector3 GreyOffset { get { return new Vector3(GreyOffsetX, 0f, 0f); } }
        public static float BobolianOffsetX { get { return 180000f - OriginX; } }
        public static Vector3 BobolianOffset { get { return new Vector3(BobolianOffsetX, 0f, 0f); } }
        public static float CetiOffsetX { get { return 200000f - OriginX; } }
        public static Vector3 CetiOffset { get { return new Vector3(CetiOffsetX, 0f, 0f); } }
        public static float LeonidOffsetX { get { return 220000f - OriginX; } }
        public static Vector3 LeonidOffset { get { return new Vector3(LeonidOffsetX, 0f, 0f); } }
        public static float OccularOffsetX { get { return 240000f - OriginX; } }
        public static Vector3 OccularOffset { get { return new Vector3(OccularOffsetX, 0f, 0f); } }
        public static float OldOnesOffsetX { get { return 260000f - OriginX; } }
        public static Vector3 OldOnesOffset { get { return new Vector3(OldOnesOffsetX, 0f, 0f); } }
        // 2026-12-08 (build #264, Jesse): the Kaamo World
        // +280,000 m - the same +20,000 m step again past
        // Old Ones. Every new-world position = Terran
        // position + its offset.
        public static float KaamoOffsetX { get { return 280000f - OriginX; } }
        public static Vector3 KaamoOffset { get { return new Vector3(KaamoOffsetX, 0f, 0f); } }
        // 2026-12-08 (build #266, Jesse): the Water World
        // +300,000 m - the same +20,000 m step again past
        // Kaamo. Every new-world position = Terran
        // position + its offset.
        public static float WaterOffsetX { get { return 300000f - OriginX; } }
        public static Vector3 WaterOffset { get { return new Vector3(WaterOffsetX, 0f, 0f); } }
        // First TownId value of each new world: Nivelian 100,
        // Midorian 122, Pirate 144. Nivelian/Midorian take the
        // standard 22-slot block (8 ground towns + OilRig +
        // SkyStation + 9 water/deep + 3 dormant mine slots, same
        // order as Terran). Pirate takes a 30-slot block (16 ground
        // towns 144-159 + OilRig 160 + SkyStation 161 + 9
        // water/deep 162-170 + 3 dormant mine slots 171-173) —
        // the #260 proposal, used here so the 16 pirate towns fit.
        // Total TownIds 174 (0-173) at #257; #260 below takes it to 328 (0-327).
        public const int NivelianTownOffset = 100;
        public const int MidorianTownOffset = 122;
        public const int PirateTownOffset = 144;
        // First TownId value of each new world: Octopod 174,
        // Grey 196, Bobolian 218, Ceti 240, Leonid 262,
        // Occular 284, OldOnes 306. Each takes the standard
        // 22-slot block (8 ground towns + OilRig + SkyStation
        // + 9 water/deep + 3 dormant mine slots, same order as
        // Terran). Total TownIds 328 (0-327).
        // 2026-12-08 (build #264): Kaamo takes the next
        // standard 22-slot block, 328-349. Total TownIds
        // 350 (0-349).
        public const int OctopodTownOffset = 174;
        public const int GreyTownOffset = 196;
        public const int BobolianTownOffset = 218;
        public const int CetiTownOffset = 240;
        public const int LeonidTownOffset = 262;
        public const int OccularTownOffset = 284;
        public const int OldOnesTownOffset = 306;
        public const int KaamoTownOffset = 328;
        // 2026-12-08 (build #266): Water takes the next
        // standard 22-slot block, 350-371. Total TownIds
        // 372 (0-371).
        public const int WaterTownOffset = 350;
        // 2026-12-08 (build #306 — Jesse: same underwater
        // stations + sea animals for every ocean world): the
        // six #253 stations for each of the 11 other ocean
        // worlds take the next 66 slots, 372-437 — Nivelian
        // 372-377, Midorian 378-383, Pirate 384-389, Octopod
        // 390-395, Grey 396-401, Bobolian 402-407, Ceti
        // 408-413, Leonid 414-419, Occular 420-425, OldOnes
        // 426-431, Kaamo 432-437. Total TownIds 438 (0-437).
        // 2026-12-09 (build #307, Jesse): four duplicate home
        // worlds - Vossk2 +320,000 m, Nivelian2 +340,000 m,
        // Midorian2 +360,000 m, Pirate2 +380,000 m - the same
        // +20,000 m step again past Water. Every new-world
        // position = Terran position + its offset.
        public static float Vossk2OffsetX { get { return 320000f - OriginX; } }
        public static Vector3 Vossk2Offset { get { return new Vector3(Vossk2OffsetX, 0f, 0f); } }
        public static float Nivelian2OffsetX { get { return 340000f - OriginX; } }
        public static Vector3 Nivelian2Offset { get { return new Vector3(Nivelian2OffsetX, 0f, 0f); } }
        public static float Midorian2OffsetX { get { return 360000f - OriginX; } }
        public static Vector3 Midorian2Offset { get { return new Vector3(Midorian2OffsetX, 0f, 0f); } }
        public static float Pirate2OffsetX { get { return 380000f - OriginX; } }
        public static Vector3 Pirate2Offset { get { return new Vector3(Pirate2OffsetX, 0f, 0f); } }
        // First TownId value of each copy: Vossk2 438,
        // Nivelian2 466, Midorian2 494, Pirate2 522.
        // Vossk2/Nivelian2/Midorian2 take the standard 22-slot
        // block + the 6 #253 ocean stations (28 each);
        // Pirate2 takes the 30-slot block + the 6 ocean
        // stations (36). Total TownIds 558 (0-557) at #307;
        // the five Water oil-rig TownIds 558-562 take it to
        // 563 (0-562) - see the TownId comment above.
        public const int Vossk2TownOffset = 438;
        public const int Nivelian2TownOffset = 466;
        public const int Midorian2TownOffset = 494;
        public const int Pirate2TownOffset = 522;
        // 2026-12-12 (build #377 — Sol planet worlds): seven
        // Sol planet worlds - Mercury +400,000 m, Venus
        // +420,000 m, Jupiter +440,000 m, Saturn +460,000 m,
        // Uranus +480,000 m, Neptune +500,000 m, Pluto
        // +520,000 m - the same +20,000 m step again past
        // Pirate2. Every new-world position = Terran position
        // + its offset.
        public static float MercuryOffsetX { get { return 400000f - OriginX; } }
        public static Vector3 MercuryOffset { get { return new Vector3(MercuryOffsetX, 0f, 0f); } }
        public static float VenusOffsetX { get { return 420000f - OriginX; } }
        public static Vector3 VenusOffset { get { return new Vector3(VenusOffsetX, 0f, 0f); } }
        public static float JupiterOffsetX { get { return 440000f - OriginX; } }
        public static Vector3 JupiterOffset { get { return new Vector3(JupiterOffsetX, 0f, 0f); } }
        public static float SaturnOffsetX { get { return 460000f - OriginX; } }
        public static Vector3 SaturnOffset { get { return new Vector3(SaturnOffsetX, 0f, 0f); } }
        public static float UranusOffsetX { get { return 480000f - OriginX; } }
        public static Vector3 UranusOffset { get { return new Vector3(UranusOffsetX, 0f, 0f); } }
        public static float NeptuneOffsetX { get { return 500000f - OriginX; } }
        public static Vector3 NeptuneOffset { get { return new Vector3(NeptuneOffsetX, 0f, 0f); } }
        public static float PlutoOffsetX { get { return 520000f - OriginX; } }
        public static Vector3 PlutoOffset { get { return new Vector3(PlutoOffsetX, 0f, 0f); } }
        // 2026-12-13 (build #383 / v375 — Earth separate world):
        // Earth +540,000 m, the same +20,000 m step again past
        // Pluto. Every Earth position = Terran position + offset.
        public static float EarthOffsetX { get { return 540000f - OriginX; } }
        public static Vector3 EarthOffset { get { return new Vector3(EarthOffsetX, 0f, 0f); } }
        // First TownId value of each Sol planet world:
        // Mercury 563, Venus 591, Jupiter 619, Saturn 647,
        // Uranus 675, Neptune 703, Pluto 731. Each takes the
        // standard 22-slot block + the 6 #253 ocean stations
        // (28 each). Total TownIds 759 (0-758).
        public const int MercuryTownOffset = 563;
        public const int VenusTownOffset = 591;
        public const int JupiterTownOffset = 619;
        public const int SaturnTownOffset = 647;
        public const int UranusTownOffset = 675;
        public const int NeptuneTownOffset = 703;
        public const int PlutoTownOffset = 731;
        // Earth first TownId (build #383): 759, 28-slot block.
        public const int EarthTownOffset = 759;
        // 2026-12-15 (build #390 / v382 — Jesse: Dune system):
        // 24 Dune planet worlds APPENDED (never insert):
        // WorldIds 28-51 (Arrakis..Sikun, Known Universe map
        // order), offsets +560,000..+1,020,000 m (same 20,000 m
        // step past Earth), TownIds 787-1458 (28-slot Sol layout
        // each). Total TownIds 1459 (0-1458). All Dune routing
        // below is slot arithmetic, never per-planet switches.
        public const int DuneFirstWorld = 28;
        public const int DuneWorldCount = 24;
        public const int DuneFirstTown = 787;
        public const int DuneTownBlock = 28;
        public static float DuneFirstOffsetX { get { return 560000f - OriginX; } }
        public static bool IsDuneWorld(WorldId world)
        {
            int i = (int)world;
            return i >= DuneFirstWorld && i < DuneFirstWorld + DuneWorldCount;
        }
        public static int DuneIndex(WorldId world) { return (int)world - DuneFirstWorld; }
        public static bool IsDuneTown(TownId town)
        {
            int i = (int)town;
            return i >= DuneFirstTown && i < DuneFirstTown + DuneWorldCount * DuneTownBlock;
        }
        public static int DuneTownSlot(TownId town) { return ((int)town - DuneFirstTown) % DuneTownBlock; }
        public static WorldId DuneWorldOfTown(TownId town)
        {
            return (WorldId)(DuneFirstWorld + ((int)town - DuneFirstTown) / DuneTownBlock);
        }
        public static TownId DuneTown(WorldId world, int slot)
        {
            return (TownId)(DuneFirstTown + DuneIndex(world) * DuneTownBlock + slot);
        }

        // 2026-12-18 (build #402 / v394 — Jesse: Galaxy on
        // Fire 2 systems): 134 GoF2 planet worlds APPENDED
        // after Sikun (WorldIds 52-185, wiki faction order;
        // Shima/Kaamo already existed as WorldId.Kaamo, so no
        // duplicate), offsets +1,040,000..+3,700,000 m (same
        // 20,000 m step), TownIds 1459-5210 (28-slot layout
        // each; total TownIds 5211). They share the Dune
        // generic-planet machinery: generic index Dune 0-23,
        // GoF2 24-157; every builder/travel routing site reads
        // the Generic* helpers below. IsDuneWorld stays
        // Dune-only (Arrakis dressing, Dune music).
        public const int Gof2FirstWorld = 52;
        public const int Gof2WorldCount = 134;
        public const int Gof2FirstTown = 1459;
        public static float Gof2FirstOffsetX { get { return 1040000f - OriginX; } }
        public const int NeoxFirstWorld = 186;
        public const int NeoxWorldCount = 25;
        public const int NeoxFirstTown = 5211;
        public static float NeoxFirstOffsetX { get { return 3720000f - OriginX; } }
        public const int ExtraFirstWorld = 211;
        public const int ExtraWorldCount = 255;
        public const int ExtraFirstTown = 5911;
        public static float ExtraFirstOffsetX { get { return 4220000f - OriginX; } }
        public const int GenericWorldCount = DuneWorldCount + Gof2WorldCount + NeoxWorldCount + ExtraWorldCount + 4; // v599: + gap + Stranger Things; v608: + Tortuga + Eden Prime
        // v612 (Jesse 2026-12-29 — Stranger travel refused by
        // every channel): exclusive upper bound of every TownId
        // in use, named or not. Stranger/Tortuga/Eden Prime towns
        // are unnamed casts 13079-13162, ABOVE the named enum
        // (ends VoidBossStation 13051), so any array/loop sized
        // from Enum.GetValues(TownId).Length or a hardcoded
        // 13052 indexes out of range / skips them. Size from
        // this instead: 787 + 442*28 = 13163.
        public const int TownIdCount = DuneFirstTown + GenericWorldCount * DuneTownBlock;
        public static bool IsGof2World(WorldId world)
        {
            int i = (int)world;
            return i >= Gof2FirstWorld && i < Gof2FirstWorld + Gof2WorldCount;
        }
        public static int Gof2Index(WorldId world) { return (int)world - Gof2FirstWorld; }
        // 2026-12-18 (build #403 / v395 — Jesse: Galaxy
        // on Fire 3 Neox Sector): 25 Neox worlds APPENDED
        // after Bervegor (WorldIds 186-210, map unlock
        // order), offsets +3,720,000..+4,200,000 m (same
        // 20,000 m step), TownIds 5211-5910 (28-slot
        // layout each; total TownIds 5911). Generic index
        // Dune 0-23, GoF2 24-157, Neox 158-182.
        public static bool IsNeoxWorld(WorldId world)
        {
            int i = (int)world;
            return i >= NeoxFirstWorld && i < NeoxFirstWorld + NeoxWorldCount;
        }
        public static int NeoxIndex(WorldId world) { return (int)world - NeoxFirstWorld; }
        public static bool IsExtraWorld(WorldId world) { int i=(int)world; return i>=ExtraFirstWorld && i<ExtraFirstWorld+ExtraWorldCount; }
        public static int ExtraIndex(WorldId world) { return (int)world - ExtraFirstWorld; }
        public static bool IsGenericPlanetWorld(WorldId world)
        {
            return IsDuneWorld(world) || IsGof2World(world) || IsNeoxWorld(world) || IsExtraWorld(world) || world == WorldId.StrangerThings || world == WorldId.Gof1Tortuga || world == WorldId.Gof1EdenPrime;
        }
        public static int GenericIndex(WorldId world)
        {
            if (world == WorldId.StrangerThings) return 439; // v599
            if (world == WorldId.Gof1Tortuga) return 440; // v608
            if (world == WorldId.Gof1EdenPrime) return 441; // v608
            return IsExtraWorld(world)
                ? DuneWorldCount + Gof2WorldCount + NeoxWorldCount + ExtraIndex(world)
                : IsNeoxWorld(world)
                ? DuneWorldCount + Gof2WorldCount + NeoxIndex(world)
                : IsGof2World(world)
                ? DuneWorldCount + Gof2Index(world) : DuneIndex(world);
        }
        public static bool IsGenericTown(TownId town)
        {
            int i = (int)town;
            return (i >= DuneFirstTown
                && i < ExtraFirstTown + ExtraWorldCount * DuneTownBlock)
                || (i >= 13079 && i < 13163); // v599 Stranger Things towns; v608 Tortuga/Eden Prime towns
        }
        public static int GenericTownSlot(TownId town)
        {
            return ((int)town - DuneFirstTown) % DuneTownBlock;
        }
        public static WorldId GenericWorldOfTown(TownId town)
        {
            int block = ((int)town - DuneFirstTown) / DuneTownBlock;
            if (block >= 441) return WorldId.Gof1EdenPrime; // v608
            if (block >= 440) return WorldId.Gof1Tortuga; // v608
            if (block >= 439) return WorldId.StrangerThings; // v599
            return block < DuneWorldCount
                ? (WorldId)(DuneFirstWorld + block)
                : block < DuneWorldCount + Gof2WorldCount
                ? (WorldId)(Gof2FirstWorld + block - DuneWorldCount)
                : block < DuneWorldCount + Gof2WorldCount + NeoxWorldCount
                ? (WorldId)(NeoxFirstWorld + block
                    - DuneWorldCount - Gof2WorldCount)
                : (WorldId)(ExtraFirstWorld + block
                    - DuneWorldCount - Gof2WorldCount - NeoxWorldCount);
        }
        public static TownId GenericTown(WorldId world, int slot)
        {
            return (TownId)(DuneFirstTown
                + GenericIndex(world) * DuneTownBlock + slot);
        }

        // The world a town belongs to: towns 0-21 are Terran,
        // 22-43 are the Vossk mirror, 44-65 the Void mirror,
        // 66-87 the Mars mirror (same order).
        public static WorldId WorldOf(TownId town)
        {
            // 2026-12-07 (build #253): the 12 new underwater
            // stations (TownIds 88-99) are appended ABOVE the
            // Mars band, so the range rule below would read them
            // as Mars. Explicit cases first: 88-93 Terran, 94-99
            // Vossk. (Enum comparisons are safe here — the values
            // are appended in order and never move.)
            if (town >= TownId.WaterStationFarNorth && town <= TownId.DeepStationFarSouth) return WorldId.Terran;
            if (town >= TownId.VosskWaterStationFarNorth && town <= TownId.VosskDeepStationFarSouth) return WorldId.Vossk;
            // 2026-12-08 (build #257): the three new worlds take
            // TownIds 100-173 — Nivelian 100-121, Midorian 122-143,
            // Pirate 144-173 (30-slot block). Explicit cases first,
            // like the #253 stations above, so the range rule below
            // (which would read them as Mars) never fires.
            if (town >= TownId.NivelianNehebru && town <= TownId.NivelianMineEastDrift) return WorldId.Nivelian;
            if (town >= TownId.MidorianVarHastra && town <= TownId.MidorianMineEastDrift) return WorldId.Midorian;
            if (town >= TownId.PirateJackSparrow && town <= TownId.PirateMineEastDrift) return WorldId.Pirate;
            // 2026-12-08 (build #260): the seven new worlds
            // take TownIds 174-327 - Octopod 174-195, Grey
            // 196-217, Bobolian 218-239, Ceti 240-261, Leonid
            // 262-283, Occular 284-305, OldOnes 306-327.
            // Explicit cases first, like the #257 worlds above,
            // so the range rule below (which would read them as
            // Mars) never fires.
            if (town >= TownId.OctopodJinetali && town <= TownId.OctopodMineEastDrift) return WorldId.Octopod;
            if (town >= TownId.GreyTorus && town <= TownId.GreyMineEastDrift) return WorldId.Grey;
            if (town >= TownId.BobolianZoboon && town <= TownId.BobolianMineEastDrift) return WorldId.Bobolian;
            if (town >= TownId.CetiKoiss && town <= TownId.CetiMineEastDrift) return WorldId.Ceti;
            if (town >= TownId.LeonidLion && town <= TownId.LeonidMineEastDrift) return WorldId.Leonid;
            if (town >= TownId.OccularOcula && town <= TownId.OccularMineEastDrift) return WorldId.Occular;
            if (town >= TownId.OldOnesCitadel && town <= TownId.OldOnesMineEastDrift) return WorldId.OldOnes;
            // 2026-12-08 (build #264): Kaamo takes TownIds
            // 328-349. Explicit case first, like the #260
            // worlds above, so the range rule below (which
            // would read it as Mars) never fires.
            if (town >= TownId.KaamoJackpot && town <= TownId.KaamoMineEastDrift) return WorldId.Kaamo;
            // 2026-12-08 (build #266): Water takes TownIds
            // 350-371. Explicit case first, like Kaamo
            // above, so the range rule below (which would
            // read it as Mars) never fires.
            if (town >= TownId.WaterAbyss && town <= TownId.WaterMineEastDrift) return WorldId.Water;
            // 2026-12-08 (build #306): the six #253 stations
            // for each of the 11 other ocean worlds (TownIds
            // 372-437) — explicit cases first, like the #253 /
            // #257 / #260 / #264 / #266 blocks above, so the
            // range rule below (which would read them as Mars)
            // never fires.
            if (town >= TownId.NivelianWaterStationFarNorth && town <= TownId.NivelianDeepStationFarSouth) return WorldId.Nivelian;
            if (town >= TownId.MidorianWaterStationFarNorth && town <= TownId.MidorianDeepStationFarSouth) return WorldId.Midorian;
            if (town >= TownId.PirateWaterStationFarNorth && town <= TownId.PirateDeepStationFarSouth) return WorldId.Pirate;
            if (town >= TownId.OctopodWaterStationFarNorth && town <= TownId.OctopodDeepStationFarSouth) return WorldId.Octopod;
            if (town >= TownId.GreyWaterStationFarNorth && town <= TownId.GreyDeepStationFarSouth) return WorldId.Grey;
            if (town >= TownId.BobolianWaterStationFarNorth && town <= TownId.BobolianDeepStationFarSouth) return WorldId.Bobolian;
            if (town >= TownId.CetiWaterStationFarNorth && town <= TownId.CetiDeepStationFarSouth) return WorldId.Ceti;
            if (town >= TownId.LeonidWaterStationFarNorth && town <= TownId.LeonidDeepStationFarSouth) return WorldId.Leonid;
            if (town >= TownId.OccularWaterStationFarNorth && town <= TownId.OccularDeepStationFarSouth) return WorldId.Occular;
            if (town >= TownId.OldOnesWaterStationFarNorth && town <= TownId.OldOnesDeepStationFarSouth) return WorldId.OldOnes;
            if (town >= TownId.KaamoWaterStationFarNorth && town <= TownId.KaamoDeepStationFarSouth) return WorldId.Kaamo;
            // 2026-12-09 (build #307): the four duplicate
            // worlds take TownIds 438-557 - Vossk2 438-465,
            // Nivelian2 466-493, Midorian2 494-521, Pirate2
            // 522-557 (main block + 6 ocean stations each).
            // Explicit cases first, like the #306 blocks
            // above, so the range rule below (which would
            // read them as Mars) never fires.
            if (town >= TownId.Vossk2Dusthaven && town <= TownId.Vossk2MineEastDrift) return WorldId.Vossk2;
            if (town >= TownId.Vossk2WaterStationFarNorth && town <= TownId.Vossk2DeepStationFarSouth) return WorldId.Vossk2;
            if (town >= TownId.Nivelian2Nehebru && town <= TownId.Nivelian2MineEastDrift) return WorldId.Nivelian2;
            if (town >= TownId.Nivelian2WaterStationFarNorth && town <= TownId.Nivelian2DeepStationFarSouth) return WorldId.Nivelian2;
            if (town >= TownId.Midorian2VarHastra && town <= TownId.Midorian2MineEastDrift) return WorldId.Midorian2;
            if (town >= TownId.Midorian2WaterStationFarNorth && town <= TownId.Midorian2DeepStationFarSouth) return WorldId.Midorian2;
            if (town >= TownId.Pirate2JackSparrow && town <= TownId.Pirate2MineEastDrift) return WorldId.Pirate2;
            if (town >= TownId.Pirate2WaterStationFarNorth && town <= TownId.Pirate2DeepStationFarSouth) return WorldId.Pirate2;
            // 2026-12-12 (build #377 — Sol planet worlds): the
            // seven Sol planet worlds take TownIds 563-758 -
            // Mercury 563-590, Venus 591-618, Jupiter 619-646,
            // Saturn 647-674, Uranus 675-702, Neptune 703-730,
            // Pluto 731-758 (one contiguous 28-slot block each).
            // Explicit cases first, like the #307 blocks above,
            // so the range rule below (which would read them as
            // Mars) never fires.
            if (town >= TownId.MercuryCaloris && town <= TownId.MercuryDeepStationFarSouth) return WorldId.Mercury;
            if (town >= TownId.VenusAphrodite && town <= TownId.VenusDeepStationFarSouth) return WorldId.Venus;
            if (town >= TownId.JupiterIo && town <= TownId.JupiterDeepStationFarSouth) return WorldId.Jupiter;
            if (town >= TownId.SaturnTitan && town <= TownId.SaturnDeepStationFarSouth) return WorldId.Saturn;
            if (town >= TownId.UranusTitania && town <= TownId.UranusDeepStationFarSouth) return WorldId.Uranus;
            if (town >= TownId.NeptuneTriton && town <= TownId.NeptuneDeepStationFarSouth) return WorldId.Neptune;
            if (town >= TownId.PlutoCharon && town <= TownId.PlutoDeepStationFarSouth) return WorldId.Pluto;
            // 2026-12-13 (build #383): Earth 759-786, explicit
            // case like the Sol blocks above.
            if (town >= TownId.EarthDusthaven && town <= TownId.EarthDeepStationFarSouth) return WorldId.Earth;
            if (town == TownId.VoidBossStation) return WorldId.VoidBoss;
            if (IsGenericTown(town)) return GenericWorldOfTown(town);
            // 2026-12-09 (build #307 - Water oil rigs): the five
            // surface rig stations (558-562) belong to Water.
            if (town >= TownId.WaterOilRig && town <= TownId.WaterOilRigFarNorth) return WorldId.Water;
            if ((int)town >= MarsTownOffset) return WorldId.Mars;
            if ((int)town >= VoidTownOffset) return WorldId.Void;
            return (int)town >= VosskTownOffset ? WorldId.Vossk : WorldId.Terran;
        }

        // The eight ground towns of a world, in build order
        // (the towns TownBuilder / RoadBuilder build: the desert
        // three + the five new-region towns). The Vossk list is
        // the Terran list + 22 — same order, same shapes.
        public static TownId[] GroundTownsFor(WorldId world)
        {
            if (IsGenericPlanetWorld(world))
            {
                return new TownId[]
                {
                    GenericTown(world, 0), GenericTown(world, 1), GenericTown(world, 2),
                    GenericTown(world, 14), GenericTown(world, 15), GenericTown(world, 16),
                    GenericTown(world, 17), GenericTown(world, 18),
                };
            }
            if (world == WorldId.VoidBoss || world == WorldId.BlackHole)
            {
                // Build #416/#516: no planet, no ground towns.
                return new TownId[0];
            }
            if (world == WorldId.Water)
            {
                // 2026-12-08 (build #266 — Water World, Jesse:
                // entire planet is water): Water has NO ground
                // towns — no land, no roads, no land hangars.
                // Its towns are ALL underwater stations
                // (TownIds 350-368), so the ground-town list is
                // empty (marker WaterNoLand). Callers that
                // iterate this must not fall through to the
                // Terran list below.
                return new TownId[0];
            }
            if (world == WorldId.Vossk2)
            {
                // 2026-12-09 (build #307): the 8 Vossk2 ground towns.
                return new TownId[]
                {
                    TownId.Vossk2Dusthaven, TownId.Vossk2IronFlats, TownId.Vossk2Rustport,
                    TownId.Vossk2Timberfall, TownId.Vossk2Goldfield, TownId.Vossk2Canopy,
                    TownId.Vossk2Frostholm, TownId.Vossk2Stonepeak,
                };
            }
            if (world == WorldId.Nivelian2)
            {
                // 2026-12-09 (build #307): the 8 Nivelian2 ground towns.
                return new TownId[]
                {
                    TownId.Nivelian2Nehebru, TownId.Nivelian2Katashan, TownId.Nivelian2Velar,
                    TownId.Nivelian2Sylvara, TownId.Nivelian2Azzurra, TownId.Nivelian2Caelum,
                    TownId.Nivelian2Nivara, TownId.Nivelian2Thalassa,
                };
            }
            if (world == WorldId.Midorian2)
            {
                // 2026-12-09 (build #307): the 8 Midorian2 ground towns.
                return new TownId[]
                {
                    TownId.Midorian2VarHastra, TownId.Midorian2SaoNoma, TownId.Midorian2Aurum,
                    TownId.Midorian2Solara, TownId.Midorian2Helios, TownId.Midorian2Citrine,
                    TownId.Midorian2Topaz, TownId.Midorian2Saffron,
                };
            }
            if (world == WorldId.Pirate2)
            {
                // 2026-12-09 (build #307): SIXTEEN Pirate2 towns,
                // like the Pirate source (16 ground towns).
                return new TownId[]
                {
                    TownId.Pirate2JackSparrow, TownId.Pirate2DaveyJones, TownId.Pirate2OneEyedWillie,
                    TownId.Pirate2CaptainHook, TownId.Pirate2Blackbeard, TownId.Pirate2CaptainKidd,
                    TownId.Pirate2AnneBonny, TownId.Pirate2HenryMorgan, TownId.Pirate2LongJohnSilver,
                    TownId.Pirate2CaptainFlint, TownId.Pirate2HectorBarbossa, TownId.Pirate2DreadPirateRoberts,
                    TownId.Pirate2CalicoJack, TownId.Pirate2BartholomewRoberts, TownId.Pirate2MaryRead,
                    TownId.Pirate2EdwardLow,
                };
            }
            if (world == WorldId.Mercury)
            {
                // 2026-12-12 (build #377 — Sol planet worlds):
                // the 8 Mercury ground towns.
                return new TownId[]
                {
                    TownId.MercuryCaloris, TownId.MercuryHermes, TownId.MercuryCinder,
                    TownId.MercuryScorch, TownId.MercuryTwilight, TownId.MercuryUmbra,
                    TownId.MercuryPerihelion, TownId.MercurySwift,
                };
            }
            if (world == WorldId.Venus)
            {
                // 2026-12-12 (build #377 — Sol planet worlds):
                // the 8 Venus ground towns.
                return new TownId[]
                {
                    TownId.VenusAphrodite, TownId.VenusIshtar, TownId.VenusVeil,
                    TownId.VenusAcidia, TownId.VenusHesperus, TownId.VenusPhosphor,
                    TownId.VenusSulphur, TownId.VenusCythera,
                };
            }
            if (world == WorldId.Jupiter)
            {
                // 2026-12-12 (build #377 — Sol planet worlds):
                // the 8 Jupiter ground towns.
                return new TownId[]
                {
                    TownId.JupiterIo, TownId.JupiterEuropa, TownId.JupiterGanymede,
                    TownId.JupiterCallisto, TownId.JupiterAmalthea, TownId.JupiterHimalia,
                    TownId.JupiterElara, TownId.JupiterPasiphae,
                };
            }
            if (world == WorldId.Saturn)
            {
                // 2026-12-12 (build #377 — Sol planet worlds):
                // the 8 Saturn ground towns.
                return new TownId[]
                {
                    TownId.SaturnTitan, TownId.SaturnEnceladus, TownId.SaturnRhea,
                    TownId.SaturnIapetus, TownId.SaturnDione, TownId.SaturnTethys,
                    TownId.SaturnMimas, TownId.SaturnPhoebe,
                };
            }
            if (world == WorldId.Uranus)
            {
                // 2026-12-12 (build #377 — Sol planet worlds):
                // the 8 Uranus ground towns.
                return new TownId[]
                {
                    TownId.UranusTitania, TownId.UranusOberon, TownId.UranusUmbriel,
                    TownId.UranusAriel, TownId.UranusMiranda, TownId.UranusPuck,
                    TownId.UranusPortia, TownId.UranusRosalind,
                };
            }
            if (world == WorldId.Neptune)
            {
                // 2026-12-12 (build #377 — Sol planet worlds):
                // the 8 Neptune ground towns.
                return new TownId[]
                {
                    TownId.NeptuneTriton, TownId.NeptuneProteus, TownId.NeptuneNereid,
                    TownId.NeptuneLarissa, TownId.NeptuneDespina, TownId.NeptuneGalatea,
                    TownId.NeptuneNaiad, TownId.NeptuneSao,
                };
            }
            if (world == WorldId.Pluto)
            {
                // 2026-12-12 (build #377 — Sol planet worlds):
                // the 8 Pluto ground towns.
                return new TownId[]
                {
                    TownId.PlutoCharon, TownId.PlutoStyx, TownId.PlutoNix,
                    TownId.PlutoKerberos, TownId.PlutoHydra, TownId.PlutoTombaugh,
                    TownId.PlutoHeart, TownId.PlutoKuiper,
                };
            }
            if (world == WorldId.Earth)
            {
                // 2026-12-13 (build #383 — Earth separate world):
                // the 8 Earth ground towns (Terran twin names).
                return new TownId[]
                {
                    TownId.EarthDusthaven, TownId.EarthIronFlats, TownId.EarthRustport,
                    TownId.EarthTimberfall, TownId.EarthGoldfield, TownId.EarthCanopy,
                    TownId.EarthFrostholm, TownId.EarthStonepeak,
                };
            }
            if (world == WorldId.Pirate)
            {
                // 2026-12-08 (build #257, Jesse): SIXTEEN pirate
                // towns, each with a hangar, named after real
                // historical pirates AND mythical/fictional pirates.
                return new TownId[]
                {
                    TownId.PirateJackSparrow, TownId.PirateDaveyJones, TownId.PirateOneEyedWillie,
                    TownId.PirateCaptainHook, TownId.PirateBlackbeard, TownId.PirateCaptainKidd,
                    TownId.PirateAnneBonny, TownId.PirateHenryMorgan, TownId.PirateLongJohnSilver,
                    TownId.PirateCaptainFlint, TownId.PirateHectorBarbossa, TownId.PirateDreadPirateRoberts,
                    TownId.PirateCalicoJack, TownId.PirateBartholomewRoberts, TownId.PirateMaryRead,
                    TownId.PirateEdwardLow,
                };
            }
            if (world == WorldId.Octopod)
            {
                // 2026-12-08 (build #260): the 8 Octopod ground towns.
                return new TownId[]
                {
                    TownId.OctopodJinetali, TownId.OctopodOctavia, TownId.OctopodInkara,
                    TownId.OctopodTentara, TownId.OctopodCephala, TownId.OctopodKrakara,
                    TownId.OctopodNautila, TownId.OctopodAbyssa,
                };
            }
            if (world == WorldId.Grey)
            {
                // 2026-12-08 (build #260): the 8 Grey ground towns.
                return new TownId[]
                {
                    TownId.GreyTorus, TownId.GreyKhador, TownId.GreyFeknor,
                    TownId.GreyNetor, TownId.GreyZeta, TownId.GreyRoswell,
                    TownId.GreyGreya, TownId.GreySaucer,
                };
            }
            if (world == WorldId.Bobolian)
            {
                // 2026-12-08 (build #260): the 8 Bobolian ground towns.
                return new TownId[]
                {
                    TownId.BobolianZoboon, TownId.BobolianJakk, TownId.BobolianUmnar,
                    TownId.BobolianBobolia, TownId.BobolianTrada, TownId.BobolianBazaar,
                    TownId.BobolianGrumpa, TownId.BobolianMercha,
                };
            }
            if (world == WorldId.Ceti)
            {
                // 2026-12-08 (build #260): the 8 Ceti ground towns.
                return new TownId[]
                {
                    TownId.CetiKoiss, TownId.CetiHydra, TownId.CetiWhala,
                    TownId.CetiCetia, TownId.CetiCoral, TownId.CetiPearl,
                    TownId.CetiTidea, TownId.CetiMarina,
                };
            }
            if (world == WorldId.Leonid)
            {
                // 2026-12-08 (build #260): the 8 Leonid ground towns.
                return new TownId[]
                {
                    TownId.LeonidLion, TownId.LeonidTiger, TownId.LeonidLeopard,
                    TownId.LeonidJaguar, TownId.LeonidCheetah, TownId.LeonidPanther,
                    TownId.LeonidLynx, TownId.LeonidPuma,
                };
            }
            if (world == WorldId.Occular)
            {
                // 2026-12-08 (build #260): the 8 Occular ground towns.
                return new TownId[]
                {
                    TownId.OccularOcula, TownId.OccularIris, TownId.OccularPupil,
                    TownId.OccularRetina, TownId.OccularOptica, TownId.OccularLens,
                    TownId.OccularVista, TownId.OccularGaze,
                };
            }
            if (world == WorldId.OldOnes)
            {
                // 2026-12-08 (build #260): the 8 OldOnes ground towns.
                return new TownId[]
                {
                    TownId.OldOnesCitadel, TownId.OldOnesRelic, TownId.OldOnesElder,
                    TownId.OldOnesMonolith, TownId.OldOnesCache, TownId.OldOnesPrecursor,
                    TownId.OldOnesRuin, TownId.OldOnesAncient,
                };
            }
            if (world == WorldId.Kaamo)
            {
                // 2026-12-08 (build #264): the 8 Kaamo ground towns.
                return new TownId[]
                {
                    TownId.KaamoJackpot, TownId.KaamoRoulette, TownId.KaamoBlackjack,
                    TownId.KaamoHighRoller, TownId.KaamoMonteCarlo, TownId.KaamoNeonRow,
                    TownId.KaamoDoubleDown, TownId.KaamoSnakeEyes,
                };
            }
            if (world == WorldId.Midorian)
            {
                return new TownId[]
                {
                    TownId.MidorianVarHastra, TownId.MidorianSaoNoma, TownId.MidorianAurum,
                    TownId.MidorianSolara, TownId.MidorianHelios, TownId.MidorianCitrine,
                    TownId.MidorianTopaz, TownId.MidorianSaffron,
                };
            }
            if (world == WorldId.Nivelian)
            {
                return new TownId[]
                {
                    TownId.NivelianNehebru, TownId.NivelianKatashan, TownId.NivelianVelar,
                    TownId.NivelianSylvara, TownId.NivelianAzzurra, TownId.NivelianCaelum,
                    TownId.NivelianNivara, TownId.NivelianThalassa,
                };
            }
            if (world == WorldId.Mars)
            {
                return new TownId[]
                {
                    TownId.MarsDusthaven, TownId.MarsIronFlats, TownId.MarsRustport,
                    TownId.MarsTimberfall, TownId.MarsGoldfield, TownId.MarsCanopy,
                    TownId.MarsFrostholm, TownId.MarsStonepeak,
                };
            }
            if (world == WorldId.Void)
            {
                return new TownId[]
                {
                    TownId.VoidDusthaven, TownId.VoidIronFlats, TownId.VoidRustport,
                    TownId.VoidTimberfall, TownId.VoidGoldfield, TownId.VoidCanopy,
                    TownId.VoidFrostholm, TownId.VoidStonepeak,
                };
            }
            if (world == WorldId.Vossk)
            {
                return new TownId[]
                {
                    TownId.VosskDusthaven, TownId.VosskIronFlats, TownId.VosskRustport,
                    TownId.VosskTimberfall, TownId.VosskGoldfield, TownId.VosskCanopy,
                    TownId.VosskFrostholm, TownId.VosskStonepeak,
                };
            }
            return new TownId[]
            {
                TownId.Dusthaven, TownId.IronFlats, TownId.Rustport,
                TownId.Timberfall, TownId.Goldfield, TownId.Canopy,
                TownId.Frostholm, TownId.Stonepeak,
            };
        }

        // 2026-12-07 (build #202 — Jesse: no mine in Vossk or
        // Void): the three mine towns of a world — MineCentral,
        // MineWestDrift, MineEastDrift — are the last three of
        // each world's 22 TownIds, so (int)town % 22 is 19..21
        // for every world's mine towns (Terran 19-21, Vossk
        // 41-43, Void 63-65, Mars 85-87).
        public static bool IsMineTown(TownId town)
        {
            // 2026-12-08 (build #257): Pirate takes a 30-slot
            // block, so its mine towns (171-173) do NOT sit at
            // %22 == 19..21 (171%22=17, 172%22=18, 173%22=19).
            // Explicit Pirate cases first; the %22 rule still
            // covers the four 22-slot worlds + Nivelian/Midorian.
            if (town >= TownId.PirateMineCentral && town <= TownId.PirateMineEastDrift) return true;
            // 2026-12-08 (build #260): the seven new worlds
            // take 22-slot blocks starting at 174/196/218/240/
            // 262/284/306 - none of those starts is a multiple
            // of 22, so their mine towns (block +19..+21) do NOT
            // sit at %22 == 19..21 (e.g. Octopod 193%22=17).
            // Explicit cases, like Pirate above.
            if (town >= TownId.OctopodMineCentral && town <= TownId.OctopodMineEastDrift) return true;
            if (town >= TownId.GreyMineCentral && town <= TownId.GreyMineEastDrift) return true;
            if (town >= TownId.BobolianMineCentral && town <= TownId.BobolianMineEastDrift) return true;
            if (town >= TownId.CetiMineCentral && town <= TownId.CetiMineEastDrift) return true;
            if (town >= TownId.LeonidMineCentral && town <= TownId.LeonidMineEastDrift) return true;
            if (town >= TownId.OccularMineCentral && town <= TownId.OccularMineEastDrift) return true;
            if (town >= TownId.OldOnesMineCentral && town <= TownId.OldOnesMineEastDrift) return true;
            // 2026-12-08 (build #264): Kaamo takes a 22-slot
            // block starting at 328 - not a multiple of 22,
            // so its mine towns (347-349) do NOT sit at %22 ==
            // 19..21 (347%22=17). Explicit case, like #260.
            if (town >= TownId.KaamoMineCentral && town <= TownId.KaamoMineEastDrift) return true;
            // 2026-12-08 (build #266): Water takes a 22-slot
            // block starting at 350 - not a multiple of 22,
            // so its mine towns (369-371) do NOT sit at %22 ==
            // 19..21 (369%22=17). Explicit case, like Kaamo.
            // The Water mine slots are dormant (no mine built).
            if (town >= TownId.WaterMineCentral && town <= TownId.WaterMineEastDrift) return true;
            // 2026-12-09 (build #307): the four copies take
            // blocks starting at 438/466/494/522 - none a
            // multiple of 22, so their mine towns do NOT sit
            // at %22 == 19..21 (e.g. Vossk2 457%22=17).
            // Explicit cases, like Pirate / #260 above.
            if (town >= TownId.Vossk2MineCentral && town <= TownId.Vossk2MineEastDrift) return true;
            if (town >= TownId.Nivelian2MineCentral && town <= TownId.Nivelian2MineEastDrift) return true;
            if (town >= TownId.Midorian2MineCentral && town <= TownId.Midorian2MineEastDrift) return true;
            if (town >= TownId.Pirate2MineCentral && town <= TownId.Pirate2MineEastDrift) return true;
            // 2026-12-12 (build #377 — Sol planet worlds): the
            // seven Sol planet worlds take 28-slot blocks
            // starting at 563/591/619/647/675/703/731 - none a
            // multiple of 22, so their mine towns (block
            // +19..+21) do NOT sit at %22 == 19..21 (e.g.
            // Mercury 582%22=10). Explicit cases, like #307.
            if (town >= TownId.MercuryMineCentral && town <= TownId.MercuryMineEastDrift) return true;
            if (town >= TownId.VenusMineCentral && town <= TownId.VenusMineEastDrift) return true;
            if (town >= TownId.JupiterMineCentral && town <= TownId.JupiterMineEastDrift) return true;
            if (town >= TownId.SaturnMineCentral && town <= TownId.SaturnMineEastDrift) return true;
            if (town >= TownId.UranusMineCentral && town <= TownId.UranusMineEastDrift) return true;
            if (town >= TownId.NeptuneMineCentral && town <= TownId.NeptuneMineEastDrift) return true;
            if (town >= TownId.PlutoMineCentral && town <= TownId.PlutoMineEastDrift) return true;
            // 2026-12-13 (build #383): Earth mine slots 778-780,
            // explicit case like the Sol blocks above.
            if (town >= TownId.EarthMineCentral && town <= TownId.EarthMineEastDrift) return true;
            if (IsGenericTown(town)) { int ds = GenericTownSlot(town); return ds >= 19 && ds <= 21; }
            int i = (int)town % 22;
            return i >= 19 && i <= 21;
        }

        // 2026-12-02 (galaxy map, build 17 — Vossk copy): the
        // world a world-X coordinate belongs to. The midpoint
        // between the Terran ocean east edge (5000) and the Vossk
        // ocean west edge (15000) is x = 10000; everything west
        // of it is Terran, everything east is Vossk. Pure position
        // queries (TerrainGenerator.SampleHeight, GroundHeight.At,
        // RoadBuilder distances, OceanBuilder deck tests) route
        // through this so a world coordinate always samples the
        // world it stands in — callers must pass WORLD coords and
        // must NOT pre-subtract the offset. The 9000..27000
        // corridor between the worlds routes Vossk (build 3's
        // transit flag owns that gap; nothing samples terrain
        // there before then).
        // 2026-12-06 (build #186 — Martian Prime): four worlds
        // now, three midpoints — Terran/Vossk at x = 10000,
        // Vossk/Void at x = 30000, Void/Mars at x = 50000 (Mars
        // ocean west edge 50800 and Void ocean east edge 49200
        // average to 50000 — the midpoints are unchanged by the
        // #246 ocean growth, only the gaps between the oceans
        // shrink, 10000 m to 1600 m). The Terran/Vossk corridor
        // (9000..27000) still routes Vossk; the Vossk/Void
        // corridor (29000..47000) routes Void; the Void/Mars
        // corridor (49000..67000) routes Mars.
        public static WorldId WorldForX(float x)
        {
            // 2026-12-08 (build #257): seven worlds now, six
            // midpoints — Terran/Vossk 10000, Vossk/Void 30000,
            // Void/Mars 50000, Mars/Nivelian 70000,
            // Nivelian/Midorian 90000, Midorian/Pirate 110000.
            // 2026-12-08 (build #260): fourteen worlds now,
            // thirteen midpoints — the seven new ones are
            // Pirate/Octopod 130000, Octopod/Grey 150000,
            // Grey/Bobolian 170000, Bobolian/Ceti 190000,
            // Ceti/Leonid 210000, Leonid/Occular 230000,
            // Occular/OldOnes 250000 (same ocean-edge-average
            // rule as the earlier midpoints).
            // 2026-12-08 (build #264): fifteen worlds now,
            // fourteen midpoints — the new one is
            // OldOnes/Kaamo 270000 (same ocean-edge-average
            // rule as the earlier midpoints).
            // 2026-12-08 (build #266): sixteen worlds now,
            // fifteen midpoints — the new one is
            // Kaamo/Water 290000 (same ocean-edge-average
            // rule as the earlier midpoints).
            // 2026-12-09 (build #307): twenty worlds now,
            // nineteen midpoints — the new ones are
            // Water/Vossk2 310000, Vossk2/Nivelian2 330000,
            // Nivelian2/Midorian2 350000, Midorian2/Pirate2
            // 370000 (same ocean-edge-average rule as the
            // earlier midpoints).
            // 2026-12-12 (build #377 — Sol planet worlds):
            // twenty-seven worlds now, twenty-six midpoints —
            // the new ones are Pirate2/Mercury 390000,
            // Mercury/Venus 410000, Venus/Jupiter 430000,
            // Jupiter/Saturn 450000, Saturn/Uranus 470000,
            // Uranus/Neptune 490000, Neptune/Pluto 510000
            // (same ocean-edge-average rule as the earlier
            // midpoints).
            // Each midpoint is the average of the adjacent worlds'
            // ocean edges (e.g. Mars/Nivelian: Mars ocean east
            // 69200, Nivelian ocean west 70800 → 70000).
            // 2026-12-13 (build #383): Pluto/Earth midpoint
            // 530000 joins the chain (twenty-eight worlds).
            if (x >= 9390000f - OriginX) return WorldId.Gof1EdenPrime; // v608
            if (x >= 9370000f - OriginX) return WorldId.Gof1Tortuga; // v608
            if (x >= 9350000f - OriginX) return WorldId.StrangerThings; // v599
            if (x >= 9330000f - OriginX) return WorldId.BlackHole;
            if (x >= 9310000f - OriginX) return WorldId.VoidBoss;
            if (x >= 550000f - OriginX)
            {
                // Build #402: the generic-planet band now runs
                // Dune (28-51) then GoF2 (52-185), same step.
                // Build #407: x is render space — the band edge
                // rides the floating origin like every midpoint
                // below (the named offsets are render properties).
                int di = (int)((x - (550000f - OriginX)) / 20000f);
                if (di < 0) di = 0;
                if (di > GenericWorldCount - 1) di = GenericWorldCount - 1;
                return di < DuneWorldCount
                    ? (WorldId)(DuneFirstWorld + di)
                    : di < DuneWorldCount + Gof2WorldCount
                    ? (WorldId)(Gof2FirstWorld + di - DuneWorldCount)
                    : di < DuneWorldCount + Gof2WorldCount + NeoxWorldCount
                    ? (WorldId)(NeoxFirstWorld + di
                        - DuneWorldCount - Gof2WorldCount)
                    : (WorldId)(ExtraFirstWorld + di
                        - DuneWorldCount - Gof2WorldCount - NeoxWorldCount);
            }
            if (x >= (PlutoOffsetX + EarthOffsetX) * 0.5f) return WorldId.Earth;
            if (x >= (NeptuneOffsetX + PlutoOffsetX) * 0.5f) return WorldId.Pluto;
            if (x >= (UranusOffsetX + NeptuneOffsetX) * 0.5f) return WorldId.Neptune;
            if (x >= (SaturnOffsetX + UranusOffsetX) * 0.5f) return WorldId.Uranus;
            if (x >= (JupiterOffsetX + SaturnOffsetX) * 0.5f) return WorldId.Saturn;
            if (x >= (VenusOffsetX + JupiterOffsetX) * 0.5f) return WorldId.Jupiter;
            if (x >= (MercuryOffsetX + VenusOffsetX) * 0.5f) return WorldId.Venus;
            if (x >= (Pirate2OffsetX + MercuryOffsetX) * 0.5f) return WorldId.Mercury;
            if (x >= (Midorian2OffsetX + Pirate2OffsetX) * 0.5f) return WorldId.Pirate2;
            if (x >= (Nivelian2OffsetX + Midorian2OffsetX) * 0.5f) return WorldId.Midorian2;
            if (x >= (Vossk2OffsetX + Nivelian2OffsetX) * 0.5f) return WorldId.Nivelian2;
            if (x >= (WaterOffsetX + Vossk2OffsetX) * 0.5f) return WorldId.Vossk2;
            if (x >= (KaamoOffsetX + WaterOffsetX) * 0.5f) return WorldId.Water;
            if (x >= (OldOnesOffsetX + KaamoOffsetX) * 0.5f) return WorldId.Kaamo;
            if (x >= (OccularOffsetX + OldOnesOffsetX) * 0.5f) return WorldId.OldOnes;
            if (x >= (LeonidOffsetX + OccularOffsetX) * 0.5f) return WorldId.Occular;
            if (x >= (CetiOffsetX + LeonidOffsetX) * 0.5f) return WorldId.Leonid;
            if (x >= (BobolianOffsetX + CetiOffsetX) * 0.5f) return WorldId.Ceti;
            if (x >= (GreyOffsetX + BobolianOffsetX) * 0.5f) return WorldId.Bobolian;
            if (x >= (OctopodOffsetX + GreyOffsetX) * 0.5f) return WorldId.Grey;
            if (x >= (PirateOffsetX + OctopodOffsetX) * 0.5f) return WorldId.Octopod;
            if (x >= (MidorianOffsetX + PirateOffsetX) * 0.5f) return WorldId.Pirate;
            if (x >= (NivelianOffsetX + MidorianOffsetX) * 0.5f) return WorldId.Midorian;
            if (x >= (MarsOffsetX + NivelianOffsetX) * 0.5f) return WorldId.Nivelian;
            if (x >= (VoidOffsetX + MarsOffsetX) * 0.5f) return WorldId.Mars;
            if (x >= (WorldOffsetX + VoidOffsetX) * 0.5f) return WorldId.Void;
            return x >= WorldOffsetX * 0.5f ? WorldId.Vossk : WorldId.Terran;
        }

        // X offset of a world: 0 for Terran, +20000 for Vossk,
        // +40000 for Void, +60000 for Mars, +80000 for Nivelian,
        // +100000 for Midorian, +120000 for Pirate, +140000 for
        // Octopod, +160000 for Grey, +180000 for Bobolian,
        // +200000 for Ceti, +220000 for Leonid, +240000 for
        // Occular, +260000 for OldOnes, +280000 for Kaamo,
        // +300000 for Water, +320000 for Vossk2,
        // +340000 for Nivelian2, +360000 for Midorian2,
        // +380000 for Pirate2. 2026-12-12 (build #377 — Sol
        // planet worlds): +400000 Mercury, +420000 Venus,
        // +440000 Jupiter, +460000 Saturn, +480000 Uranus,
        // +500000 Neptune, +520000 Pluto.
        public static float WorldOffsetFor(WorldId world)
        {
            // Build #407: render-space offset (logical - OriginX).
            // The current world reads 0; every other world reads
            // its logical distance from the current world, exactly
            // the separation it always had.
            return LogicalOffsetFor(world) - OriginX;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): true
        // for the seven Sol planet worlds added by #377
        // (Mercury..Pluto). Mars is a Sol planet too but
        // pre-dates #377 and is NOT included.
        // 2026-12-13 (build #383): Earth (27) is deliberately
        // NOT included either — this test means "the #377
        // mixture/theme worlds", and Earth keeps the Terran
        // theme/NPC model (its pre-#383 behaviour as Terran).
        // No caller outside this file reads it today
        // (NpcSpawner keeps its own 20..26 range test, which
        // likewise excludes Earth); callers wanting every
        // Sol-system world test Earth/Mars separately.
        public static bool IsSolWorld(WorldId world)
        {
            return world == WorldId.Mercury || world == WorldId.Venus
                || world == WorldId.Jupiter || world == WorldId.Saturn
                || world == WorldId.Uranus || world == WorldId.Neptune
                || world == WorldId.Pluto;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the
        // first ground town of a world (GroundTownsFor[0] —
        // for the Sol planets the space-station dock town
        // twin). Water has no ground towns, so its first
        // underwater station (WaterAbyss) stands in.
        public static TownId FirstTownFor(WorldId world)
        {
            if (world == WorldId.Water) return TownId.WaterAbyss;
            if (world == WorldId.VoidBoss) return TownId.VoidBossStation;
            TownId[] ground = GroundTownsFor(world);
            return ground.Length > 0 ? ground[0] : TownId.Dusthaven;
        }

        // World-aware rects: Z is identical in both worlds; X is
        // offset by WorldOffsetX in the Vossk world. (Build 2
        // parameterizes the builders that read the raw constants
        // above; these helpers are what the world-aware readers
        // use in the meantime.)
        // 2026-12-08 (build #266 — Water World, Jesse:
        // entire planet is water): Water has NO land, so its
        // land rect is EMPTY (marker WaterNoLand). The empty
        // rect is min ABOVE max (offset +1 / offset -1), so
        // IsOutsideLandRectFor is true for every point in
        // Water — the player is always in the ocean there —
        // and no land-based centre/clamp can read a real
        // rect. (LandMinZ/LandMaxZ have no per-world
        // accessor, so the X empty rect is the carve-out.)
        public static float LandMinXFor(WorldId world) { if (world == WorldId.Water) return WaterOffsetX + 1f; if (world == WorldId.BlackHole) return WorldOffsetFor(world) + 1f; return LandMinX + WorldOffsetFor(world); }
        public static float LandMaxXFor(WorldId world) { if (world == WorldId.Water) return WaterOffsetX - 1f; if (world == WorldId.BlackHole) return WorldOffsetFor(world) - 1f; return LandMaxX + WorldOffsetFor(world); }
        // 2026-12-08 (build #266): Water's ocean IS the
        // world — the standard ocean rect (x -9200..9200,
        // z -6900..9200, world-relative) covers the whole
        // playable world, same as every non-Mars world.
        public static float OceanMinXFor(WorldId world) { return world == WorldId.Mars ? MarsOceanMinX + WorldOffsetFor(world) : OceanMinX + WorldOffsetFor(world); }
        public static float OceanMaxXFor(WorldId world) { return world == WorldId.Mars ? MarsOceanMaxX + WorldOffsetFor(world) : OceanMaxX + WorldOffsetFor(world); }
        public static float OceanMinZFor(WorldId world) { return world == WorldId.Mars ? MarsOceanMinZ : OceanMinZ; }
        public static float OceanMaxZFor(WorldId world) { return world == WorldId.Mars ? MarsOceanMaxZ : OceanMaxZ; }

        public static bool IsOutsideLandRectFor(float x, float z, WorldId world)
        {
            return x < LandMinXFor(world) || x > LandMaxXFor(world)
                || z < LandMinZ || z > LandMaxZ;
        }

        public static bool IsOutsideLandRectFor(Vector3 pos, WorldId world)
        {
            return IsOutsideLandRectFor(pos.x, pos.z, world);
        }

        // Region cell rects (xMin, xMax, zMin, zMax), half-open.
        // Desert's cell keeps zMin -1000 (its south strip is the
        // beach/shelf, as before); the other cells share the same
        // grid. RegionAt defaults to Desert outside every cell
        // (ocean points — BiomeHeight must be identity there).
        public static RegionId RegionAt(float x, float z)
        {
            if (x >= -3000f && x < -1000f && z >= -1000f && z < 1000f) return RegionId.Forest;
            if (x >= 1000f && x < 3000f && z >= -1000f && z < 1000f) return RegionId.Savanna;
            if (x >= -1000f && x < 1000f && z >= 1000f && z < 3000f) return RegionId.Jungle;
            if (x >= -3000f && x < -1000f && z >= 1000f && z < 3000f) return RegionId.Winter;
            if (x >= 1000f && x < 3000f && z >= 1000f && z < 3000f) return RegionId.Mountains;
            return RegionId.Desert;
        }

        // 2026-11-30 (Jesse: ocean stations on all sides): three
        // floating stations at -1000 m, one per side without one
        // (south already has WaterStation), each ~1000 m out from
        // its shore — same floating-platform pattern as the existing
        // water station. Five underwater stations at varying depths
        // (Jesse, 12:44: "more stations UNDER the water, on all
        // sides, at varying depths"): one per side + an endgame
        // station in the south trench shaft. Gear needed to dive
        // there (crush-depth bands — bare 0..3750 m, Ballistic
        // 11250, Crust 18000, Bunker 24000, Repulsor 30000):
        //   DeepStationNorth    -150 m   bare, no gear
        //   DeepStationEast    -3000 m   bare (near the bare limit)
        //   DeepStationWest    -8000 m   Ballistic armour
        //   DeepStationSouth  -15000 m   Crust armour (in the trench shaft)
        //   DeepStationAbyss  -25000 m   Repulsor (in the trench shaft)
        // The garage itself suppresses crush ticks while open, so
        // docking is safe at any depth once you get there.
        public static readonly Vector3 WaterStationNorthPos = new Vector3(0f, -1000f, 4000f);
        public static readonly Vector3 WaterStationEastPos = new Vector3(4000f, -1000f, 1000f);
        public static readonly Vector3 WaterStationWestPos = new Vector3(-4000f, -1000f, 1000f);
        public static readonly Vector3 DeepStationNorthPos = new Vector3(-1000f, -150f, 4200f);
        public static readonly Vector3 DeepStationEastPos = new Vector3(4200f, -3000f, 0f);
        public static readonly Vector3 DeepStationWestPos = new Vector3(-4200f, -8000f, 2000f);
        public static readonly Vector3 DeepStationSouthPos = new Vector3(-150f, -15000f, -950f);
        public static readonly Vector3 DeepStationAbyssPos = new Vector3(-150f, -25000f, -950f);

        // 2026-12-07 (build #253 — Jesse: more underwater
        // stations, spread out into the expanded ocean): six new
        // stations per water world, 4000+ m out from the land rect
        // on every side. Depths reuse the existing crush-gear
        // ladder exactly (bare 0-3750, Ballistic 11250, Crust
        // 18000, Repulsor 30000):
        //   WaterStationFarNorth   (0, -500, 8500)      bare
        //   DeepStationNorthEast   (7000, -1500, 6500)  bare
        //   DeepStationNorthWest   (-7000, -3000, 6500) bare
        //   DeepStationSouthEast   (7000, -8000, -4500) Ballistic
        //   DeepStationSouthWest   (-7000, -15000, -4500) Crust
        //   DeepStationFarSouth    (0, -25000, -6000)   Repulsor
        // Vossk mirrors are the same positions + WorldOffset (see
        // TownPos); the seabed under all 12 is flat -30000 m, so
        // the pads float above it, below the surface — no
        // carving needed.
        public static readonly Vector3 WaterStationFarNorthPos = new Vector3(0f, -500f, 8500f);
        public static readonly Vector3 DeepStationNorthEastPos = new Vector3(7000f, -1500f, 6500f);
        public static readonly Vector3 DeepStationNorthWestPos = new Vector3(-7000f, -3000f, 6500f);
        public static readonly Vector3 DeepStationSouthEastPos = new Vector3(7000f, -8000f, -4500f);
        public static readonly Vector3 DeepStationSouthWestPos = new Vector3(-7000f, -15000f, -4500f);
        public static readonly Vector3 DeepStationFarSouthPos = new Vector3(0f, -25000f, -6000f);

        // 2026-12-08 (build #266 — Water World, Jesse:
        // entire planet is water, all towns under water):
        // the 19 underwater stations, world-relative
        // (x, depth, z) from design §5.3. The 8 shallow
        // towns (350-357) sit inside the bare band
        // [0, 3750] m; the 9 deep stations (360-368)
        // follow the #253 crush-gear ladder (Ballistic
        // -8000, Crust -15000, Repulsor -25000). The
        // seabed under all 19 is flat -30000 m, so the
        // pads float above it, below the surface — no
        // carving needed. TownPos adds WaterOffset.
        public static readonly Vector3 WaterAbyssPos = new Vector3(0f, -500f, 8000f);
        public static readonly Vector3 WaterCoralPos = new Vector3(6500f, -1000f, 6000f);
        public static readonly Vector3 WaterReefPos = new Vector3(-6500f, -1000f, 6000f);
        public static readonly Vector3 WaterKelpPos = new Vector3(6500f, -2000f, -500f);
        public static readonly Vector3 WaterMarinaPos = new Vector3(-6500f, -2000f, -500f);
        public static readonly Vector3 WaterLagoonPos = new Vector3(0f, -3000f, -5500f);
        public static readonly Vector3 WaterAtollPos = new Vector3(3500f, -1500f, 2500f);
        public static readonly Vector3 WaterNautilusPos = new Vector3(-3500f, -1500f, 2500f);
        public static readonly Vector3 WaterBenthicPos = new Vector3(9000f, -800f, 2500f);
        public static readonly Vector3 WaterShoalPos = new Vector3(-9000f, -800f, 2500f);
        public static readonly Vector3 WaterTrenchPos = new Vector3(0f, -5000f, 4500f);
        public static readonly Vector3 WaterMarianaPos = new Vector3(8500f, -8000f, -2500f);
        public static readonly Vector3 WaterHydroPos = new Vector3(-8500f, -8000f, -2500f);
        public static readonly Vector3 WaterPelagicPos = new Vector3(3000f, -12000f, -4500f);
        public static readonly Vector3 WaterHadalPos = new Vector3(-3000f, -12000f, -4500f);
        public static readonly Vector3 WaterBrinePos = new Vector3(0f, -15000f, 0f);
        public static readonly Vector3 WaterVentPos = new Vector3(8000f, -20000f, 3000f);
        public static readonly Vector3 WaterChasmPos = new Vector3(-8000f, -20000f, 3000f);
        public static readonly Vector3 WaterNadirPos = new Vector3(0f, -25000f, -6500f);

        // 2026-12-09 (build #307 - Jesse: oil rig stations across
        // the Water World's ocean top): five surface rigs at y 6
        // (7 m above the water at -1). The centre rig reuses
        // OilRigPos (0, 6, -850); the other four get their own
        // positions here (TownPos adds WaterOffset).
        public static readonly Vector3 WaterOilRigNorthPos = new Vector3(0f, 6f, 4000f);
        public static readonly Vector3 WaterOilRigEastPos = new Vector3(4000f, 6f, 1000f);
        public static readonly Vector3 WaterOilRigWestPos = new Vector3(-4000f, 6f, 1000f);
        public static readonly Vector3 WaterOilRigFarNorthPos = new Vector3(0f, 6f, 8500f);

        // 2026-11-30 (Jesse: underground mine): three mine stations
        // on the tunnel-grid junctions (project contract, FIXED) —
        // Mine Central on the centre junction, also the arrival
        // point; West / East Drift on the west / east junctions of
        // the same E-W tunnel. Floor y = -500 everywhere (see
        // MineGateway.UndergroundFloorY — never retyped here).
        public static readonly Vector3 MineCentralPos = new Vector3(0f, -500f, 0f);
        public static readonly Vector3 MineWestDriftPos = new Vector3(-750f, -500f, 0f);
        public static readonly Vector3 MineEastDriftPos = new Vector3(750f, -500f, 0f);

        // True for every station under the water (the existing
        // WaterStation plus all eight new ones): submarines stock
        // at these garages, the hangar environment is Underwater.
        // Dune slot template: local position per 28-slot index.
        private static readonly Vector3[] DuneSlotPos = new Vector3[]
        {
            DusthavenPos, IronFlatsPos, RustportPos, OilRigPos, SkyStationPos,
            WaterStationPos, WaterStationNorthPos, WaterStationEastPos, WaterStationWestPos,
            DeepStationNorthPos, DeepStationEastPos, DeepStationWestPos, DeepStationSouthPos, DeepStationAbyssPos,
            TimberfallPos, GoldfieldPos, CanopyPos, FrostholmPos, StonepeakPos,
            MineCentralPos, MineWestDriftPos, MineEastDriftPos,
            WaterStationFarNorthPos, DeepStationNorthEastPos, DeepStationNorthWestPos,
            DeepStationSouthEastPos, DeepStationSouthWestPos, DeepStationFarSouthPos,
        };
        public static bool IsUnderwaterStation(TownId town)
        {
            if (IsGenericTown(town)) { int ds = GenericTownSlot(town); return (ds >= 5 && ds <= 13) || ds >= 22; }
            switch (town)
            {
                case TownId.WaterStation:
                case TownId.WaterStationNorth:
                case TownId.WaterStationEast:
                case TownId.WaterStationWest:
                case TownId.DeepStationNorth:
                case TownId.DeepStationEast:
                case TownId.DeepStationWest:
                case TownId.DeepStationSouth:
                case TownId.DeepStationAbyss:
                // 2026-12-02 (build 16): the Vossk mirror stations
                // are underwater exactly like their Terran twins.
                case TownId.VosskWaterStation:
                case TownId.VosskWaterStationNorth:
                case TownId.VosskWaterStationEast:
                case TownId.VosskWaterStationWest:
                case TownId.VosskDeepStationNorth:
                case TownId.VosskDeepStationEast:
                case TownId.VosskDeepStationWest:
                case TownId.VosskDeepStationSouth:
                case TownId.VosskDeepStationAbyss:
                // 2026-12-05 (build #144 — Void homeworld): the
                // Void water/deep towns are never built (no diving
                // in lava), but they are underwater by kind, like
                // their twins — a caller testing a Void water town
                // gets the same answer as for its twin.
                case TownId.VoidWaterStation:
                case TownId.VoidWaterStationNorth:
                case TownId.VoidWaterStationEast:
                case TownId.VoidWaterStationWest:
                case TownId.VoidDeepStationNorth:
                case TownId.VoidDeepStationEast:
                case TownId.VoidDeepStationWest:
                case TownId.VoidDeepStationSouth:
                case TownId.VoidDeepStationAbyss:
                // 2026-12-07 (build #253): the 12 new underwater
                // stations — Terran 88-93 and their Vossk mirrors
                // 94-99 — are underwater exactly like their
                // shallower twins.
                case TownId.WaterStationFarNorth:
                case TownId.DeepStationNorthEast:
                case TownId.DeepStationNorthWest:
                case TownId.DeepStationSouthEast:
                case TownId.DeepStationSouthWest:
                case TownId.DeepStationFarSouth:
                case TownId.VosskWaterStationFarNorth:
                case TownId.VosskDeepStationNorthEast:
                case TownId.VosskDeepStationNorthWest:
                case TownId.VosskDeepStationSouthEast:
                case TownId.VosskDeepStationSouthWest:
                case TownId.VosskDeepStationFarSouth:
                // 2026-12-08 (build #257): the Nivelian/Midorian/
                // Pirate water/deep towns are underwater exactly
                // like their Terran twins.
                case TownId.NivelianWaterStation:
                case TownId.NivelianWaterStationNorth:
                case TownId.NivelianWaterStationEast:
                case TownId.NivelianWaterStationWest:
                case TownId.NivelianDeepStationNorth:
                case TownId.NivelianDeepStationEast:
                case TownId.NivelianDeepStationWest:
                case TownId.NivelianDeepStationSouth:
                case TownId.NivelianDeepStationAbyss:
                case TownId.MidorianWaterStation:
                case TownId.MidorianWaterStationNorth:
                case TownId.MidorianWaterStationEast:
                case TownId.MidorianWaterStationWest:
                case TownId.MidorianDeepStationNorth:
                case TownId.MidorianDeepStationEast:
                case TownId.MidorianDeepStationWest:
                case TownId.MidorianDeepStationSouth:
                case TownId.MidorianDeepStationAbyss:
                case TownId.PirateWaterStation:
                case TownId.PirateWaterStationNorth:
                case TownId.PirateWaterStationEast:
                case TownId.PirateWaterStationWest:
                case TownId.PirateDeepStationNorth:
                case TownId.PirateDeepStationEast:
                case TownId.PirateDeepStationWest:
                case TownId.PirateDeepStationSouth:
                case TownId.PirateDeepStationAbyss:
                // 2026-12-08 (build #260): the Octopod/Grey/
                // Bobolian/Ceti/Leonid/Occular/OldOnes water/deep
                // towns are underwater exactly like their Terran
                // twins.
                case TownId.OctopodWaterStation:
                case TownId.OctopodWaterStationNorth:
                case TownId.OctopodWaterStationEast:
                case TownId.OctopodWaterStationWest:
                case TownId.OctopodDeepStationNorth:
                case TownId.OctopodDeepStationEast:
                case TownId.OctopodDeepStationWest:
                case TownId.OctopodDeepStationSouth:
                case TownId.OctopodDeepStationAbyss:
                case TownId.GreyWaterStation:
                case TownId.GreyWaterStationNorth:
                case TownId.GreyWaterStationEast:
                case TownId.GreyWaterStationWest:
                case TownId.GreyDeepStationNorth:
                case TownId.GreyDeepStationEast:
                case TownId.GreyDeepStationWest:
                case TownId.GreyDeepStationSouth:
                case TownId.GreyDeepStationAbyss:
                case TownId.BobolianWaterStation:
                case TownId.BobolianWaterStationNorth:
                case TownId.BobolianWaterStationEast:
                case TownId.BobolianWaterStationWest:
                case TownId.BobolianDeepStationNorth:
                case TownId.BobolianDeepStationEast:
                case TownId.BobolianDeepStationWest:
                case TownId.BobolianDeepStationSouth:
                case TownId.BobolianDeepStationAbyss:
                case TownId.CetiWaterStation:
                case TownId.CetiWaterStationNorth:
                case TownId.CetiWaterStationEast:
                case TownId.CetiWaterStationWest:
                case TownId.CetiDeepStationNorth:
                case TownId.CetiDeepStationEast:
                case TownId.CetiDeepStationWest:
                case TownId.CetiDeepStationSouth:
                case TownId.CetiDeepStationAbyss:
                case TownId.LeonidWaterStation:
                case TownId.LeonidWaterStationNorth:
                case TownId.LeonidWaterStationEast:
                case TownId.LeonidWaterStationWest:
                case TownId.LeonidDeepStationNorth:
                case TownId.LeonidDeepStationEast:
                case TownId.LeonidDeepStationWest:
                case TownId.LeonidDeepStationSouth:
                case TownId.LeonidDeepStationAbyss:
                case TownId.OccularWaterStation:
                case TownId.OccularWaterStationNorth:
                case TownId.OccularWaterStationEast:
                case TownId.OccularWaterStationWest:
                case TownId.OccularDeepStationNorth:
                case TownId.OccularDeepStationEast:
                case TownId.OccularDeepStationWest:
                case TownId.OccularDeepStationSouth:
                case TownId.OccularDeepStationAbyss:
                case TownId.OldOnesWaterStation:
                case TownId.OldOnesWaterStationNorth:
                case TownId.OldOnesWaterStationEast:
                case TownId.OldOnesWaterStationWest:
                case TownId.OldOnesDeepStationNorth:
                case TownId.OldOnesDeepStationEast:
                case TownId.OldOnesDeepStationWest:
                case TownId.OldOnesDeepStationSouth:
                case TownId.OldOnesDeepStationAbyss:
                // 2026-12-08 (build #264): the Kaamo water/deep
                // towns are underwater exactly like their Terran
                // twins.
                case TownId.KaamoWaterStation:
                case TownId.KaamoWaterStationNorth:
                case TownId.KaamoWaterStationEast:
                case TownId.KaamoWaterStationWest:
                case TownId.KaamoDeepStationNorth:
                case TownId.KaamoDeepStationEast:
                case TownId.KaamoDeepStationWest:
                case TownId.KaamoDeepStationSouth:
                case TownId.KaamoDeepStationAbyss:
                // 2026-12-08 (build #306 — Jesse: same
                // underwater stations for every ocean world):
                // the six #253 stations for each of the 11
                // other ocean worlds are underwater exactly
                // like their Terran twins.
                case TownId.NivelianWaterStationFarNorth:
                case TownId.NivelianDeepStationNorthEast:
                case TownId.NivelianDeepStationNorthWest:
                case TownId.NivelianDeepStationSouthEast:
                case TownId.NivelianDeepStationSouthWest:
                case TownId.NivelianDeepStationFarSouth:
                case TownId.MidorianWaterStationFarNorth:
                case TownId.MidorianDeepStationNorthEast:
                case TownId.MidorianDeepStationNorthWest:
                case TownId.MidorianDeepStationSouthEast:
                case TownId.MidorianDeepStationSouthWest:
                case TownId.MidorianDeepStationFarSouth:
                case TownId.PirateWaterStationFarNorth:
                case TownId.PirateDeepStationNorthEast:
                case TownId.PirateDeepStationNorthWest:
                case TownId.PirateDeepStationSouthEast:
                case TownId.PirateDeepStationSouthWest:
                case TownId.PirateDeepStationFarSouth:
                case TownId.OctopodWaterStationFarNorth:
                case TownId.OctopodDeepStationNorthEast:
                case TownId.OctopodDeepStationNorthWest:
                case TownId.OctopodDeepStationSouthEast:
                case TownId.OctopodDeepStationSouthWest:
                case TownId.OctopodDeepStationFarSouth:
                case TownId.GreyWaterStationFarNorth:
                case TownId.GreyDeepStationNorthEast:
                case TownId.GreyDeepStationNorthWest:
                case TownId.GreyDeepStationSouthEast:
                case TownId.GreyDeepStationSouthWest:
                case TownId.GreyDeepStationFarSouth:
                case TownId.BobolianWaterStationFarNorth:
                case TownId.BobolianDeepStationNorthEast:
                case TownId.BobolianDeepStationNorthWest:
                case TownId.BobolianDeepStationSouthEast:
                case TownId.BobolianDeepStationSouthWest:
                case TownId.BobolianDeepStationFarSouth:
                case TownId.CetiWaterStationFarNorth:
                case TownId.CetiDeepStationNorthEast:
                case TownId.CetiDeepStationNorthWest:
                case TownId.CetiDeepStationSouthEast:
                case TownId.CetiDeepStationSouthWest:
                case TownId.CetiDeepStationFarSouth:
                case TownId.LeonidWaterStationFarNorth:
                case TownId.LeonidDeepStationNorthEast:
                case TownId.LeonidDeepStationNorthWest:
                case TownId.LeonidDeepStationSouthEast:
                case TownId.LeonidDeepStationSouthWest:
                case TownId.LeonidDeepStationFarSouth:
                case TownId.OccularWaterStationFarNorth:
                case TownId.OccularDeepStationNorthEast:
                case TownId.OccularDeepStationNorthWest:
                case TownId.OccularDeepStationSouthEast:
                case TownId.OccularDeepStationSouthWest:
                case TownId.OccularDeepStationFarSouth:
                case TownId.OldOnesWaterStationFarNorth:
                case TownId.OldOnesDeepStationNorthEast:
                case TownId.OldOnesDeepStationNorthWest:
                case TownId.OldOnesDeepStationSouthEast:
                case TownId.OldOnesDeepStationSouthWest:
                case TownId.OldOnesDeepStationFarSouth:
                case TownId.KaamoWaterStationFarNorth:
                case TownId.KaamoDeepStationNorthEast:
                case TownId.KaamoDeepStationNorthWest:
                case TownId.KaamoDeepStationSouthEast:
                case TownId.KaamoDeepStationSouthWest:
                // 2026-12-09 (build #307): the Vossk2/Nivelian2/
                // Midorian2/Pirate2 water/deep towns are underwater
                // exactly like their Terran twins (9 main-block +
                // 6 ocean stations per copy).
                case TownId.Vossk2WaterStation:
                case TownId.Vossk2WaterStationNorth:
                case TownId.Vossk2WaterStationEast:
                case TownId.Vossk2WaterStationWest:
                case TownId.Vossk2DeepStationNorth:
                case TownId.Vossk2DeepStationEast:
                case TownId.Vossk2DeepStationWest:
                case TownId.Vossk2DeepStationSouth:
                case TownId.Vossk2DeepStationAbyss:
                case TownId.Vossk2WaterStationFarNorth:
                case TownId.Vossk2DeepStationNorthEast:
                case TownId.Vossk2DeepStationNorthWest:
                case TownId.Vossk2DeepStationSouthEast:
                case TownId.Vossk2DeepStationSouthWest:
                case TownId.Vossk2DeepStationFarSouth:
                case TownId.Nivelian2WaterStation:
                case TownId.Nivelian2WaterStationNorth:
                case TownId.Nivelian2WaterStationEast:
                case TownId.Nivelian2WaterStationWest:
                case TownId.Nivelian2DeepStationNorth:
                case TownId.Nivelian2DeepStationEast:
                case TownId.Nivelian2DeepStationWest:
                case TownId.Nivelian2DeepStationSouth:
                case TownId.Nivelian2DeepStationAbyss:
                case TownId.Nivelian2WaterStationFarNorth:
                case TownId.Nivelian2DeepStationNorthEast:
                case TownId.Nivelian2DeepStationNorthWest:
                case TownId.Nivelian2DeepStationSouthEast:
                case TownId.Nivelian2DeepStationSouthWest:
                case TownId.Nivelian2DeepStationFarSouth:
                case TownId.Midorian2WaterStation:
                case TownId.Midorian2WaterStationNorth:
                case TownId.Midorian2WaterStationEast:
                case TownId.Midorian2WaterStationWest:
                case TownId.Midorian2DeepStationNorth:
                case TownId.Midorian2DeepStationEast:
                case TownId.Midorian2DeepStationWest:
                case TownId.Midorian2DeepStationSouth:
                case TownId.Midorian2DeepStationAbyss:
                case TownId.Midorian2WaterStationFarNorth:
                case TownId.Midorian2DeepStationNorthEast:
                case TownId.Midorian2DeepStationNorthWest:
                case TownId.Midorian2DeepStationSouthEast:
                case TownId.Midorian2DeepStationSouthWest:
                case TownId.Midorian2DeepStationFarSouth:
                case TownId.Pirate2WaterStation:
                case TownId.Pirate2WaterStationNorth:
                case TownId.Pirate2WaterStationEast:
                case TownId.Pirate2WaterStationWest:
                case TownId.Pirate2DeepStationNorth:
                case TownId.Pirate2DeepStationEast:
                case TownId.Pirate2DeepStationWest:
                case TownId.Pirate2DeepStationSouth:
                case TownId.Pirate2DeepStationAbyss:
                case TownId.Pirate2WaterStationFarNorth:
                case TownId.Pirate2DeepStationNorthEast:
                case TownId.Pirate2DeepStationNorthWest:
                case TownId.Pirate2DeepStationSouthEast:
                case TownId.Pirate2DeepStationSouthWest:
                case TownId.Pirate2DeepStationFarSouth:
                // 2026-12-12 (build #377 — Sol planet worlds):
                // the Mercury..Pluto water/deep towns are
                // underwater exactly like their Terran twins
                // (9 main-block + 6 ocean stations per planet,
                // 105 in all).
                case TownId.MercuryWaterStation:
                case TownId.MercuryWaterStationNorth:
                case TownId.MercuryWaterStationEast:
                case TownId.MercuryWaterStationWest:
                case TownId.MercuryDeepStationNorth:
                case TownId.MercuryDeepStationEast:
                case TownId.MercuryDeepStationWest:
                case TownId.MercuryDeepStationSouth:
                case TownId.MercuryDeepStationAbyss:
                case TownId.MercuryWaterStationFarNorth:
                case TownId.MercuryDeepStationNorthEast:
                case TownId.MercuryDeepStationNorthWest:
                case TownId.MercuryDeepStationSouthEast:
                case TownId.MercuryDeepStationSouthWest:
                case TownId.MercuryDeepStationFarSouth:
                case TownId.VenusWaterStation:
                case TownId.VenusWaterStationNorth:
                case TownId.VenusWaterStationEast:
                case TownId.VenusWaterStationWest:
                case TownId.VenusDeepStationNorth:
                case TownId.VenusDeepStationEast:
                case TownId.VenusDeepStationWest:
                case TownId.VenusDeepStationSouth:
                case TownId.VenusDeepStationAbyss:
                case TownId.VenusWaterStationFarNorth:
                case TownId.VenusDeepStationNorthEast:
                case TownId.VenusDeepStationNorthWest:
                case TownId.VenusDeepStationSouthEast:
                case TownId.VenusDeepStationSouthWest:
                case TownId.VenusDeepStationFarSouth:
                case TownId.JupiterWaterStation:
                case TownId.JupiterWaterStationNorth:
                case TownId.JupiterWaterStationEast:
                case TownId.JupiterWaterStationWest:
                case TownId.JupiterDeepStationNorth:
                case TownId.JupiterDeepStationEast:
                case TownId.JupiterDeepStationWest:
                case TownId.JupiterDeepStationSouth:
                case TownId.JupiterDeepStationAbyss:
                case TownId.JupiterWaterStationFarNorth:
                case TownId.JupiterDeepStationNorthEast:
                case TownId.JupiterDeepStationNorthWest:
                case TownId.JupiterDeepStationSouthEast:
                case TownId.JupiterDeepStationSouthWest:
                case TownId.JupiterDeepStationFarSouth:
                case TownId.SaturnWaterStation:
                case TownId.SaturnWaterStationNorth:
                case TownId.SaturnWaterStationEast:
                case TownId.SaturnWaterStationWest:
                case TownId.SaturnDeepStationNorth:
                case TownId.SaturnDeepStationEast:
                case TownId.SaturnDeepStationWest:
                case TownId.SaturnDeepStationSouth:
                case TownId.SaturnDeepStationAbyss:
                case TownId.SaturnWaterStationFarNorth:
                case TownId.SaturnDeepStationNorthEast:
                case TownId.SaturnDeepStationNorthWest:
                case TownId.SaturnDeepStationSouthEast:
                case TownId.SaturnDeepStationSouthWest:
                case TownId.SaturnDeepStationFarSouth:
                case TownId.UranusWaterStation:
                case TownId.UranusWaterStationNorth:
                case TownId.UranusWaterStationEast:
                case TownId.UranusWaterStationWest:
                case TownId.UranusDeepStationNorth:
                case TownId.UranusDeepStationEast:
                case TownId.UranusDeepStationWest:
                case TownId.UranusDeepStationSouth:
                case TownId.UranusDeepStationAbyss:
                case TownId.UranusWaterStationFarNorth:
                case TownId.UranusDeepStationNorthEast:
                case TownId.UranusDeepStationNorthWest:
                case TownId.UranusDeepStationSouthEast:
                case TownId.UranusDeepStationSouthWest:
                case TownId.UranusDeepStationFarSouth:
                case TownId.NeptuneWaterStation:
                case TownId.NeptuneWaterStationNorth:
                case TownId.NeptuneWaterStationEast:
                case TownId.NeptuneWaterStationWest:
                case TownId.NeptuneDeepStationNorth:
                case TownId.NeptuneDeepStationEast:
                case TownId.NeptuneDeepStationWest:
                case TownId.NeptuneDeepStationSouth:
                case TownId.NeptuneDeepStationAbyss:
                case TownId.NeptuneWaterStationFarNorth:
                case TownId.NeptuneDeepStationNorthEast:
                case TownId.NeptuneDeepStationNorthWest:
                case TownId.NeptuneDeepStationSouthEast:
                case TownId.NeptuneDeepStationSouthWest:
                case TownId.NeptuneDeepStationFarSouth:
                case TownId.PlutoWaterStation:
                case TownId.PlutoWaterStationNorth:
                case TownId.PlutoWaterStationEast:
                case TownId.PlutoWaterStationWest:
                case TownId.PlutoDeepStationNorth:
                case TownId.PlutoDeepStationEast:
                case TownId.PlutoDeepStationWest:
                case TownId.PlutoDeepStationSouth:
                case TownId.PlutoDeepStationAbyss:
                case TownId.PlutoWaterStationFarNorth:
                case TownId.PlutoDeepStationNorthEast:
                case TownId.PlutoDeepStationNorthWest:
                case TownId.PlutoDeepStationSouthEast:
                case TownId.PlutoDeepStationSouthWest:
                case TownId.PlutoDeepStationFarSouth:
                case TownId.EarthWaterStation:
                case TownId.EarthWaterStationNorth:
                case TownId.EarthWaterStationEast:
                case TownId.EarthWaterStationWest:
                case TownId.EarthDeepStationNorth:
                case TownId.EarthDeepStationEast:
                case TownId.EarthDeepStationWest:
                case TownId.EarthDeepStationSouth:
                case TownId.EarthDeepStationAbyss:
                case TownId.EarthWaterStationFarNorth:
                case TownId.EarthDeepStationNorthEast:
                case TownId.EarthDeepStationNorthWest:
                case TownId.EarthDeepStationSouthEast:
                case TownId.EarthDeepStationSouthWest:
                case TownId.EarthDeepStationFarSouth:
                // 2026-12-08 (build #266): ALL 19 Water World
                // towns (350-368) are underwater stations — the
                // whole planet is water. The 3 dormant mine
                // slots (369-371) are NOT stations.
                case TownId.WaterAbyss:
                case TownId.WaterCoral:
                case TownId.WaterReef:
                case TownId.WaterKelp:
                case TownId.WaterMarina:
                case TownId.WaterLagoon:
                case TownId.WaterAtoll:
                case TownId.WaterNautilus:
                case TownId.WaterBenthic:
                case TownId.WaterShoal:
                case TownId.WaterTrench:
                case TownId.WaterMariana:
                case TownId.WaterHydro:
                case TownId.WaterPelagic:
                case TownId.WaterHadal:
                case TownId.WaterBrine:
                case TownId.WaterVent:
                case TownId.WaterChasm:
                case TownId.WaterNadir:
                    return true;
                default:
                    return false;
            }
        }

        // Invisible world clamp (|x|,|z| <= 980); HUD warning past 950.
        public const float WorldHalfSize = 980f;
        public const float WarningDistance = 950f;

        // Terrain flattening near towns, garage trigger radius.
        public const float TownFlattenRadius = 130f;
        public const float GarageRadius = 25f;

        // Raider spawn points (§1) and mission scan points (§1).
        public static readonly Vector3[] RaiderSpawnPoints = new Vector3[]
        {
            new Vector3(-200f, 0f, -200f),
            new Vector3(300f, 0f, 100f),
            new Vector3(-300f, 0f, 300f),
            new Vector3(150f, 0f, -650f)
        };

        public static readonly Vector3[] ScanPoints = new Vector3[]
        {
            // 2026-11-29: (-100, -700) sat exactly on the shoreline
            // (ShoreZ -700) — moved to (-100, -640) to stay on land.
            new Vector3(-100f, 0f, -640f),
            new Vector3(700f, 0f, 200f),
            new Vector3(-700f, 0f, 100f),
            new Vector3(250f, 0f, 750f),
            new Vector3(0f, 0f, 0f)
        };

        public static Vector3 TownPos(TownId town)
        {
            if (town == TownId.VoidBossStation)
                return StationMaterials.StationDockPositionFor(WorldId.VoidBoss);
            if (IsGenericTown(town))
                return DuneSlotPos[GenericTownSlot(town)] + new Vector3(WorldOffsetFor(GenericWorldOfTown(town)), 0f, 0f);
            switch (town)
            {
                case TownId.Dusthaven: return DusthavenPos;
                case TownId.IronFlats: return IronFlatsPos;
                case TownId.Rustport: return RustportPos;
                case TownId.OilRig: return OilRigPos;
                case TownId.SkyStation: return SkyStationPos;
                case TownId.WaterStation: return WaterStationPos;
                case TownId.WaterStationNorth: return WaterStationNorthPos;
                case TownId.WaterStationEast: return WaterStationEastPos;
                case TownId.WaterStationWest: return WaterStationWestPos;
                case TownId.DeepStationNorth: return DeepStationNorthPos;
                case TownId.DeepStationEast: return DeepStationEastPos;
                case TownId.DeepStationWest: return DeepStationWestPos;
                case TownId.DeepStationSouth: return DeepStationSouthPos;
                case TownId.DeepStationAbyss: return DeepStationAbyssPos;
                // 2026-12-07 (build #253): the six new Terran
                // underwater stations (TownIds 88-93).
                case TownId.WaterStationFarNorth: return WaterStationFarNorthPos;
                case TownId.DeepStationNorthEast: return DeepStationNorthEastPos;
                case TownId.DeepStationNorthWest: return DeepStationNorthWestPos;
                case TownId.DeepStationSouthEast: return DeepStationSouthEastPos;
                case TownId.DeepStationSouthWest: return DeepStationSouthWestPos;
                case TownId.DeepStationFarSouth: return DeepStationFarSouthPos;
                case TownId.Timberfall: return TimberfallPos;
                case TownId.Goldfield: return GoldfieldPos;
                case TownId.Canopy: return CanopyPos;
                case TownId.Frostholm: return FrostholmPos;
                case TownId.Stonepeak: return StonepeakPos;
                case TownId.MineCentral: return MineCentralPos;
                case TownId.MineWestDrift: return MineWestDriftPos;
                case TownId.MineEastDrift: return MineEastDriftPos;
                // 2026-12-02 (build 16): the Vossk mirror towns sit
                // at their Terran twin's position + the world offset.
                case TownId.VosskDusthaven: return DusthavenPos + WorldOffset;
                case TownId.VosskIronFlats: return IronFlatsPos + WorldOffset;
                case TownId.VosskRustport: return RustportPos + WorldOffset;
                case TownId.VosskOilRig: return OilRigPos + WorldOffset;
                case TownId.VosskSkyStation: return SkyStationPos + WorldOffset;
                case TownId.VosskWaterStation: return WaterStationPos + WorldOffset;
                case TownId.VosskWaterStationNorth: return WaterStationNorthPos + WorldOffset;
                case TownId.VosskWaterStationEast: return WaterStationEastPos + WorldOffset;
                case TownId.VosskWaterStationWest: return WaterStationWestPos + WorldOffset;
                case TownId.VosskDeepStationNorth: return DeepStationNorthPos + WorldOffset;
                case TownId.VosskDeepStationEast: return DeepStationEastPos + WorldOffset;
                case TownId.VosskDeepStationWest: return DeepStationWestPos + WorldOffset;
                case TownId.VosskDeepStationSouth: return DeepStationSouthPos + WorldOffset;
                case TownId.VosskDeepStationAbyss: return DeepStationAbyssPos + WorldOffset;
                // 2026-12-07 (build #253): the six new Vossk
                // underwater stations (TownIds 94-99) — same
                // positions as their Terran twins + WorldOffset.
                case TownId.VosskWaterStationFarNorth: return WaterStationFarNorthPos + WorldOffset;
                case TownId.VosskDeepStationNorthEast: return DeepStationNorthEastPos + WorldOffset;
                case TownId.VosskDeepStationNorthWest: return DeepStationNorthWestPos + WorldOffset;
                case TownId.VosskDeepStationSouthEast: return DeepStationSouthEastPos + WorldOffset;
                case TownId.VosskDeepStationSouthWest: return DeepStationSouthWestPos + WorldOffset;
                case TownId.VosskDeepStationFarSouth: return DeepStationFarSouthPos + WorldOffset;
                case TownId.VosskTimberfall: return TimberfallPos + WorldOffset;
                case TownId.VosskGoldfield: return GoldfieldPos + WorldOffset;
                case TownId.VosskCanopy: return CanopyPos + WorldOffset;
                case TownId.VosskFrostholm: return FrostholmPos + WorldOffset;
                case TownId.VosskStonepeak: return StonepeakPos + WorldOffset;
                case TownId.VosskMineCentral: return MineCentralPos + WorldOffset;
                case TownId.VosskMineWestDrift: return MineWestDriftPos + WorldOffset;
                case TownId.VosskMineEastDrift: return MineEastDriftPos + WorldOffset;
                // 2026-12-05 (build #144 — Void homeworld): the
                // Void mirror towns sit at their Terran twin's
                // position + the Void offset. The water/deep/mine
                // Void towns are never built (no diving, no mine)
                // but keep positions so the enum arithmetic stays
                // uniform and no caller can read a default.
                case TownId.VoidDusthaven: return DusthavenPos + VoidOffset;
                case TownId.VoidIronFlats: return IronFlatsPos + VoidOffset;
                case TownId.VoidRustport: return RustportPos + VoidOffset;
                case TownId.VoidOilRig: return OilRigPos + VoidOffset;
                case TownId.VoidSkyStation: return SkyStationPos + VoidOffset;
                case TownId.VoidWaterStation: return WaterStationPos + VoidOffset;
                case TownId.VoidWaterStationNorth: return WaterStationNorthPos + VoidOffset;
                case TownId.VoidWaterStationEast: return WaterStationEastPos + VoidOffset;
                case TownId.VoidWaterStationWest: return WaterStationWestPos + VoidOffset;
                case TownId.VoidDeepStationNorth: return DeepStationNorthPos + VoidOffset;
                case TownId.VoidDeepStationEast: return DeepStationEastPos + VoidOffset;
                case TownId.VoidDeepStationWest: return DeepStationWestPos + VoidOffset;
                case TownId.VoidDeepStationSouth: return DeepStationSouthPos + VoidOffset;
                case TownId.VoidDeepStationAbyss: return DeepStationAbyssPos + VoidOffset;
                case TownId.VoidTimberfall: return TimberfallPos + VoidOffset;
                case TownId.VoidGoldfield: return GoldfieldPos + VoidOffset;
                case TownId.VoidCanopy: return CanopyPos + VoidOffset;
                case TownId.VoidFrostholm: return FrostholmPos + VoidOffset;
                case TownId.VoidStonepeak: return StonepeakPos + VoidOffset;
                case TownId.VoidMineCentral: return MineCentralPos + VoidOffset;
                case TownId.VoidMineWestDrift: return MineWestDriftPos + VoidOffset;
                case TownId.VoidMineEastDrift: return MineEastDriftPos + VoidOffset;
                // 2026-12-06 (build #186 — Martian Prime): the
                // Mars mirror towns sit at their Terran twin's
                // position + the Mars offset. The water/deep/mine
                // Mars towns are never built (no ocean, no diving,
                // no mine) but keep positions so the enum arithmetic
                // stays uniform and no caller can read a default.
                case TownId.MarsDusthaven: return DusthavenPos + MarsOffset;
                case TownId.MarsIronFlats: return IronFlatsPos + MarsOffset;
                case TownId.MarsRustport: return RustportPos + MarsOffset;
                case TownId.MarsOilRig: return OilRigPos + MarsOffset;
                case TownId.MarsSkyStation: return SkyStationPos + MarsOffset;
                case TownId.MarsWaterStation: return WaterStationPos + MarsOffset;
                case TownId.MarsWaterStationNorth: return WaterStationNorthPos + MarsOffset;
                case TownId.MarsWaterStationEast: return WaterStationEastPos + MarsOffset;
                case TownId.MarsWaterStationWest: return WaterStationWestPos + MarsOffset;
                case TownId.MarsDeepStationNorth: return DeepStationNorthPos + MarsOffset;
                case TownId.MarsDeepStationEast: return DeepStationEastPos + MarsOffset;
                case TownId.MarsDeepStationWest: return DeepStationWestPos + MarsOffset;
                case TownId.MarsDeepStationSouth: return DeepStationSouthPos + MarsOffset;
                case TownId.MarsDeepStationAbyss: return DeepStationAbyssPos + MarsOffset;
                case TownId.MarsTimberfall: return TimberfallPos + MarsOffset;
                case TownId.MarsGoldfield: return GoldfieldPos + MarsOffset;
                case TownId.MarsCanopy: return CanopyPos + MarsOffset;
                case TownId.MarsFrostholm: return FrostholmPos + MarsOffset;
                case TownId.MarsStonepeak: return StonepeakPos + MarsOffset;
                case TownId.MarsMineCentral: return MineCentralPos + MarsOffset;
                case TownId.MarsMineWestDrift: return MineWestDriftPos + MarsOffset;
                case TownId.MarsMineEastDrift: return MineEastDriftPos + MarsOffset;
                // 2026-12-08 (build #257): the Nivelian towns sit
                // at their Terran twin's position + the Nivelian
                // offset. The 8 ground towns map to the Terran
                // ground-town positions in order: Nehébru/Katashán/
                // Vélar → Dusthaven/IronFlats/Rustport; Sylvara/
                // Azzurra/Caelum/Nivara/Thalassa → Timberfall/
                // Goldfield/Canopy/Frostholm/Stonepeak. The
                // water/deep/mine towns share their Terran twin's
                // position (mine towns are dormant — no mine built).
                case TownId.NivelianNehebru: return DusthavenPos + NivelianOffset;
                case TownId.NivelianKatashan: return IronFlatsPos + NivelianOffset;
                case TownId.NivelianVelar: return RustportPos + NivelianOffset;
                case TownId.NivelianOilRig: return OilRigPos + NivelianOffset;
                case TownId.NivelianSkyStation: return SkyStationPos + NivelianOffset;
                case TownId.NivelianWaterStation: return WaterStationPos + NivelianOffset;
                case TownId.NivelianWaterStationNorth: return WaterStationNorthPos + NivelianOffset;
                case TownId.NivelianWaterStationEast: return WaterStationEastPos + NivelianOffset;
                case TownId.NivelianWaterStationWest: return WaterStationWestPos + NivelianOffset;
                case TownId.NivelianDeepStationNorth: return DeepStationNorthPos + NivelianOffset;
                case TownId.NivelianDeepStationEast: return DeepStationEastPos + NivelianOffset;
                case TownId.NivelianDeepStationWest: return DeepStationWestPos + NivelianOffset;
                case TownId.NivelianDeepStationSouth: return DeepStationSouthPos + NivelianOffset;
                case TownId.NivelianDeepStationAbyss: return DeepStationAbyssPos + NivelianOffset;
                case TownId.NivelianSylvara: return TimberfallPos + NivelianOffset;
                case TownId.NivelianAzzurra: return GoldfieldPos + NivelianOffset;
                case TownId.NivelianCaelum: return CanopyPos + NivelianOffset;
                case TownId.NivelianNivara: return FrostholmPos + NivelianOffset;
                case TownId.NivelianThalassa: return StonepeakPos + NivelianOffset;
                case TownId.NivelianMineCentral: return MineCentralPos + NivelianOffset;
                case TownId.NivelianMineWestDrift: return MineWestDriftPos + NivelianOffset;
                case TownId.NivelianMineEastDrift: return MineEastDriftPos + NivelianOffset;
                // 2026-12-08 (build #306): the six #253
                // stations — same positions as their Terran
                // twins + NivelianOffset.
                case TownId.NivelianWaterStationFarNorth: return WaterStationFarNorthPos + NivelianOffset;
                case TownId.NivelianDeepStationNorthEast: return DeepStationNorthEastPos + NivelianOffset;
                case TownId.NivelianDeepStationNorthWest: return DeepStationNorthWestPos + NivelianOffset;
                case TownId.NivelianDeepStationSouthEast: return DeepStationSouthEastPos + NivelianOffset;
                case TownId.NivelianDeepStationSouthWest: return DeepStationSouthWestPos + NivelianOffset;
                case TownId.NivelianDeepStationFarSouth: return DeepStationFarSouthPos + NivelianOffset;
                // 2026-12-08 (build #257): the Midorian towns,
                // same pattern — Var Hastra/Sao Noma/Aurum →
                // Dusthaven/IronFlats/Rustport; Solara/Helios/
                // Citrine/Topaz/Saffron → Timberfall/Goldfield/
                // Canopy/Frostholm/Stonepeak.
                case TownId.MidorianVarHastra: return DusthavenPos + MidorianOffset;
                case TownId.MidorianSaoNoma: return IronFlatsPos + MidorianOffset;
                case TownId.MidorianAurum: return RustportPos + MidorianOffset;
                case TownId.MidorianOilRig: return OilRigPos + MidorianOffset;
                case TownId.MidorianSkyStation: return SkyStationPos + MidorianOffset;
                case TownId.MidorianWaterStation: return WaterStationPos + MidorianOffset;
                case TownId.MidorianWaterStationNorth: return WaterStationNorthPos + MidorianOffset;
                case TownId.MidorianWaterStationEast: return WaterStationEastPos + MidorianOffset;
                case TownId.MidorianWaterStationWest: return WaterStationWestPos + MidorianOffset;
                case TownId.MidorianDeepStationNorth: return DeepStationNorthPos + MidorianOffset;
                case TownId.MidorianDeepStationEast: return DeepStationEastPos + MidorianOffset;
                case TownId.MidorianDeepStationWest: return DeepStationWestPos + MidorianOffset;
                case TownId.MidorianDeepStationSouth: return DeepStationSouthPos + MidorianOffset;
                case TownId.MidorianDeepStationAbyss: return DeepStationAbyssPos + MidorianOffset;
                case TownId.MidorianSolara: return TimberfallPos + MidorianOffset;
                case TownId.MidorianHelios: return GoldfieldPos + MidorianOffset;
                case TownId.MidorianCitrine: return CanopyPos + MidorianOffset;
                case TownId.MidorianTopaz: return FrostholmPos + MidorianOffset;
                case TownId.MidorianSaffron: return StonepeakPos + MidorianOffset;
                case TownId.MidorianMineCentral: return MineCentralPos + MidorianOffset;
                case TownId.MidorianMineWestDrift: return MineWestDriftPos + MidorianOffset;
                case TownId.MidorianMineEastDrift: return MineEastDriftPos + MidorianOffset;
                // 2026-12-08 (build #306): the six #253
                // stations — same positions as their Terran
                // twins + MidorianOffset.
                case TownId.MidorianWaterStationFarNorth: return WaterStationFarNorthPos + MidorianOffset;
                case TownId.MidorianDeepStationNorthEast: return DeepStationNorthEastPos + MidorianOffset;
                case TownId.MidorianDeepStationNorthWest: return DeepStationNorthWestPos + MidorianOffset;
                case TownId.MidorianDeepStationSouthEast: return DeepStationSouthEastPos + MidorianOffset;
                case TownId.MidorianDeepStationSouthWest: return DeepStationSouthWestPos + MidorianOffset;
                case TownId.MidorianDeepStationFarSouth: return DeepStationFarSouthPos + MidorianOffset;
                // 2026-12-08 (build #257): the Pirate towns — the
                // first 8 map to the Terran ground-town positions
                // in order (Jack Sparrow..Henry Morgan), the other
                // 8 to the extra Pirate positions above (Long John
                // Silver..Edward Low).
                case TownId.PirateJackSparrow: return DusthavenPos + PirateOffset;
                case TownId.PirateDaveyJones: return IronFlatsPos + PirateOffset;
                case TownId.PirateOneEyedWillie: return RustportPos + PirateOffset;
                case TownId.PirateCaptainHook: return TimberfallPos + PirateOffset;
                case TownId.PirateBlackbeard: return GoldfieldPos + PirateOffset;
                case TownId.PirateCaptainKidd: return CanopyPos + PirateOffset;
                case TownId.PirateAnneBonny: return FrostholmPos + PirateOffset;
                case TownId.PirateHenryMorgan: return StonepeakPos + PirateOffset;
                case TownId.PirateLongJohnSilver: return PirateLongJohnSilverPos + PirateOffset;
                case TownId.PirateCaptainFlint: return PirateCaptainFlintPos + PirateOffset;
                case TownId.PirateHectorBarbossa: return PirateHectorBarbossaPos + PirateOffset;
                case TownId.PirateDreadPirateRoberts: return PirateDreadPirateRobertsPos + PirateOffset;
                case TownId.PirateCalicoJack: return PirateCalicoJackPos + PirateOffset;
                case TownId.PirateBartholomewRoberts: return PirateBartholomewRobertsPos + PirateOffset;
                case TownId.PirateMaryRead: return PirateMaryReadPos + PirateOffset;
                case TownId.PirateEdwardLow: return PirateEdwardLowPos + PirateOffset;
                case TownId.PirateOilRig: return OilRigPos + PirateOffset;
                case TownId.PirateSkyStation: return SkyStationPos + PirateOffset;
                case TownId.PirateWaterStation: return WaterStationPos + PirateOffset;
                case TownId.PirateWaterStationNorth: return WaterStationNorthPos + PirateOffset;
                case TownId.PirateWaterStationEast: return WaterStationEastPos + PirateOffset;
                case TownId.PirateWaterStationWest: return WaterStationWestPos + PirateOffset;
                case TownId.PirateDeepStationNorth: return DeepStationNorthPos + PirateOffset;
                case TownId.PirateDeepStationEast: return DeepStationEastPos + PirateOffset;
                case TownId.PirateDeepStationWest: return DeepStationWestPos + PirateOffset;
                case TownId.PirateDeepStationSouth: return DeepStationSouthPos + PirateOffset;
                case TownId.PirateDeepStationAbyss: return DeepStationAbyssPos + PirateOffset;
                case TownId.PirateMineCentral: return MineCentralPos + PirateOffset;
                case TownId.PirateMineWestDrift: return MineWestDriftPos + PirateOffset;
                case TownId.PirateMineEastDrift: return MineEastDriftPos + PirateOffset;
                // 2026-12-08 (build #306): the six #253
                // stations — same positions as their Terran
                // twins + PirateOffset.
                case TownId.PirateWaterStationFarNorth: return WaterStationFarNorthPos + PirateOffset;
                case TownId.PirateDeepStationNorthEast: return DeepStationNorthEastPos + PirateOffset;
                case TownId.PirateDeepStationNorthWest: return DeepStationNorthWestPos + PirateOffset;
                case TownId.PirateDeepStationSouthEast: return DeepStationSouthEastPos + PirateOffset;
                case TownId.PirateDeepStationSouthWest: return DeepStationSouthWestPos + PirateOffset;
                case TownId.PirateDeepStationFarSouth: return DeepStationFarSouthPos + PirateOffset;
                // 2026-12-08 (build #260): the Octopod towns
                // sit at their Terran twin's position + the
                // Octopod offset. Jinetali/Octavia/Inkara ->
                // Dusthaven/IronFlats/Rustport; Tentara/Cephala/
                // Krakara/Nautila/Abyssa -> Timberfall/Goldfield/
                // Canopy/Frostholm/Stonepeak. The water/deep/
                // mine towns share their Terran twin's position
                // (mine towns are dormant - no mine built).
                case TownId.OctopodJinetali: return DusthavenPos + OctopodOffset;
                case TownId.OctopodOctavia: return IronFlatsPos + OctopodOffset;
                case TownId.OctopodInkara: return RustportPos + OctopodOffset;
                case TownId.OctopodOilRig: return OilRigPos + OctopodOffset;
                case TownId.OctopodSkyStation: return SkyStationPos + OctopodOffset;
                case TownId.OctopodWaterStation: return WaterStationPos + OctopodOffset;
                case TownId.OctopodWaterStationNorth: return WaterStationNorthPos + OctopodOffset;
                case TownId.OctopodWaterStationEast: return WaterStationEastPos + OctopodOffset;
                case TownId.OctopodWaterStationWest: return WaterStationWestPos + OctopodOffset;
                case TownId.OctopodDeepStationNorth: return DeepStationNorthPos + OctopodOffset;
                case TownId.OctopodDeepStationEast: return DeepStationEastPos + OctopodOffset;
                case TownId.OctopodDeepStationWest: return DeepStationWestPos + OctopodOffset;
                case TownId.OctopodDeepStationSouth: return DeepStationSouthPos + OctopodOffset;
                case TownId.OctopodDeepStationAbyss: return DeepStationAbyssPos + OctopodOffset;
                case TownId.OctopodTentara: return TimberfallPos + OctopodOffset;
                case TownId.OctopodCephala: return GoldfieldPos + OctopodOffset;
                case TownId.OctopodKrakara: return CanopyPos + OctopodOffset;
                case TownId.OctopodNautila: return FrostholmPos + OctopodOffset;
                case TownId.OctopodAbyssa: return StonepeakPos + OctopodOffset;
                case TownId.OctopodMineCentral: return MineCentralPos + OctopodOffset;
                case TownId.OctopodMineWestDrift: return MineWestDriftPos + OctopodOffset;
                case TownId.OctopodMineEastDrift: return MineEastDriftPos + OctopodOffset;
                // 2026-12-08 (build #306): the six #253
                // stations — same positions as their Terran
                // twins + OctopodOffset.
                case TownId.OctopodWaterStationFarNorth: return WaterStationFarNorthPos + OctopodOffset;
                case TownId.OctopodDeepStationNorthEast: return DeepStationNorthEastPos + OctopodOffset;
                case TownId.OctopodDeepStationNorthWest: return DeepStationNorthWestPos + OctopodOffset;
                case TownId.OctopodDeepStationSouthEast: return DeepStationSouthEastPos + OctopodOffset;
                case TownId.OctopodDeepStationSouthWest: return DeepStationSouthWestPos + OctopodOffset;
                case TownId.OctopodDeepStationFarSouth: return DeepStationFarSouthPos + OctopodOffset;
                // 2026-12-08 (build #260): the Grey towns,
                // same pattern - Torus/Khador/Feknor ->
                // Dusthaven/IronFlats/Rustport; Netor/Zeta/Roswell/Greya/Saucer ->
                // Timberfall/Goldfield/Canopy/Frostholm/Stonepeak.
                case TownId.GreyTorus: return DusthavenPos + GreyOffset;
                case TownId.GreyKhador: return IronFlatsPos + GreyOffset;
                case TownId.GreyFeknor: return RustportPos + GreyOffset;
                case TownId.GreyOilRig: return OilRigPos + GreyOffset;
                case TownId.GreySkyStation: return SkyStationPos + GreyOffset;
                case TownId.GreyWaterStation: return WaterStationPos + GreyOffset;
                case TownId.GreyWaterStationNorth: return WaterStationNorthPos + GreyOffset;
                case TownId.GreyWaterStationEast: return WaterStationEastPos + GreyOffset;
                case TownId.GreyWaterStationWest: return WaterStationWestPos + GreyOffset;
                case TownId.GreyDeepStationNorth: return DeepStationNorthPos + GreyOffset;
                case TownId.GreyDeepStationEast: return DeepStationEastPos + GreyOffset;
                case TownId.GreyDeepStationWest: return DeepStationWestPos + GreyOffset;
                case TownId.GreyDeepStationSouth: return DeepStationSouthPos + GreyOffset;
                case TownId.GreyDeepStationAbyss: return DeepStationAbyssPos + GreyOffset;
                case TownId.GreyNetor: return TimberfallPos + GreyOffset;
                case TownId.GreyZeta: return GoldfieldPos + GreyOffset;
                case TownId.GreyRoswell: return CanopyPos + GreyOffset;
                case TownId.GreyGreya: return FrostholmPos + GreyOffset;
                case TownId.GreySaucer: return StonepeakPos + GreyOffset;
                case TownId.GreyMineCentral: return MineCentralPos + GreyOffset;
                case TownId.GreyMineWestDrift: return MineWestDriftPos + GreyOffset;
                case TownId.GreyMineEastDrift: return MineEastDriftPos + GreyOffset;
                // 2026-12-08 (build #306): the six #253
                // stations — same positions as their Terran
                // twins + GreyOffset.
                case TownId.GreyWaterStationFarNorth: return WaterStationFarNorthPos + GreyOffset;
                case TownId.GreyDeepStationNorthEast: return DeepStationNorthEastPos + GreyOffset;
                case TownId.GreyDeepStationNorthWest: return DeepStationNorthWestPos + GreyOffset;
                case TownId.GreyDeepStationSouthEast: return DeepStationSouthEastPos + GreyOffset;
                case TownId.GreyDeepStationSouthWest: return DeepStationSouthWestPos + GreyOffset;
                case TownId.GreyDeepStationFarSouth: return DeepStationFarSouthPos + GreyOffset;
                // 2026-12-08 (build #260): the Bobolian towns,
                // same pattern - Zoboon/Jakk/Umnar ->
                // Dusthaven/IronFlats/Rustport; Bobolia/Trada/Bazaar/Grumpa/Mercha ->
                // Timberfall/Goldfield/Canopy/Frostholm/Stonepeak.
                case TownId.BobolianZoboon: return DusthavenPos + BobolianOffset;
                case TownId.BobolianJakk: return IronFlatsPos + BobolianOffset;
                case TownId.BobolianUmnar: return RustportPos + BobolianOffset;
                case TownId.BobolianOilRig: return OilRigPos + BobolianOffset;
                case TownId.BobolianSkyStation: return SkyStationPos + BobolianOffset;
                case TownId.BobolianWaterStation: return WaterStationPos + BobolianOffset;
                case TownId.BobolianWaterStationNorth: return WaterStationNorthPos + BobolianOffset;
                case TownId.BobolianWaterStationEast: return WaterStationEastPos + BobolianOffset;
                case TownId.BobolianWaterStationWest: return WaterStationWestPos + BobolianOffset;
                case TownId.BobolianDeepStationNorth: return DeepStationNorthPos + BobolianOffset;
                case TownId.BobolianDeepStationEast: return DeepStationEastPos + BobolianOffset;
                case TownId.BobolianDeepStationWest: return DeepStationWestPos + BobolianOffset;
                case TownId.BobolianDeepStationSouth: return DeepStationSouthPos + BobolianOffset;
                case TownId.BobolianDeepStationAbyss: return DeepStationAbyssPos + BobolianOffset;
                case TownId.BobolianBobolia: return TimberfallPos + BobolianOffset;
                case TownId.BobolianTrada: return GoldfieldPos + BobolianOffset;
                case TownId.BobolianBazaar: return CanopyPos + BobolianOffset;
                case TownId.BobolianGrumpa: return FrostholmPos + BobolianOffset;
                case TownId.BobolianMercha: return StonepeakPos + BobolianOffset;
                case TownId.BobolianMineCentral: return MineCentralPos + BobolianOffset;
                case TownId.BobolianMineWestDrift: return MineWestDriftPos + BobolianOffset;
                case TownId.BobolianMineEastDrift: return MineEastDriftPos + BobolianOffset;
                // 2026-12-08 (build #306): the six #253
                // stations — same positions as their Terran
                // twins + BobolianOffset.
                case TownId.BobolianWaterStationFarNorth: return WaterStationFarNorthPos + BobolianOffset;
                case TownId.BobolianDeepStationNorthEast: return DeepStationNorthEastPos + BobolianOffset;
                case TownId.BobolianDeepStationNorthWest: return DeepStationNorthWestPos + BobolianOffset;
                case TownId.BobolianDeepStationSouthEast: return DeepStationSouthEastPos + BobolianOffset;
                case TownId.BobolianDeepStationSouthWest: return DeepStationSouthWestPos + BobolianOffset;
                case TownId.BobolianDeepStationFarSouth: return DeepStationFarSouthPos + BobolianOffset;
                // 2026-12-08 (build #260): the Ceti towns,
                // same pattern - Koiss/Hydra/Whala ->
                // Dusthaven/IronFlats/Rustport; Cetia/Coral/Pearl/Tidea/Marina ->
                // Timberfall/Goldfield/Canopy/Frostholm/Stonepeak.
                case TownId.CetiKoiss: return DusthavenPos + CetiOffset;
                case TownId.CetiHydra: return IronFlatsPos + CetiOffset;
                case TownId.CetiWhala: return RustportPos + CetiOffset;
                case TownId.CetiOilRig: return OilRigPos + CetiOffset;
                case TownId.CetiSkyStation: return SkyStationPos + CetiOffset;
                case TownId.CetiWaterStation: return WaterStationPos + CetiOffset;
                case TownId.CetiWaterStationNorth: return WaterStationNorthPos + CetiOffset;
                case TownId.CetiWaterStationEast: return WaterStationEastPos + CetiOffset;
                case TownId.CetiWaterStationWest: return WaterStationWestPos + CetiOffset;
                case TownId.CetiDeepStationNorth: return DeepStationNorthPos + CetiOffset;
                case TownId.CetiDeepStationEast: return DeepStationEastPos + CetiOffset;
                case TownId.CetiDeepStationWest: return DeepStationWestPos + CetiOffset;
                case TownId.CetiDeepStationSouth: return DeepStationSouthPos + CetiOffset;
                case TownId.CetiDeepStationAbyss: return DeepStationAbyssPos + CetiOffset;
                case TownId.CetiCetia: return TimberfallPos + CetiOffset;
                case TownId.CetiCoral: return GoldfieldPos + CetiOffset;
                case TownId.CetiPearl: return CanopyPos + CetiOffset;
                case TownId.CetiTidea: return FrostholmPos + CetiOffset;
                case TownId.CetiMarina: return StonepeakPos + CetiOffset;
                case TownId.CetiMineCentral: return MineCentralPos + CetiOffset;
                case TownId.CetiMineWestDrift: return MineWestDriftPos + CetiOffset;
                case TownId.CetiMineEastDrift: return MineEastDriftPos + CetiOffset;
                // 2026-12-08 (build #306): the six #253
                // stations — same positions as their Terran
                // twins + CetiOffset.
                case TownId.CetiWaterStationFarNorth: return WaterStationFarNorthPos + CetiOffset;
                case TownId.CetiDeepStationNorthEast: return DeepStationNorthEastPos + CetiOffset;
                case TownId.CetiDeepStationNorthWest: return DeepStationNorthWestPos + CetiOffset;
                case TownId.CetiDeepStationSouthEast: return DeepStationSouthEastPos + CetiOffset;
                case TownId.CetiDeepStationSouthWest: return DeepStationSouthWestPos + CetiOffset;
                case TownId.CetiDeepStationFarSouth: return DeepStationFarSouthPos + CetiOffset;
                // 2026-12-08 (build #260): the Leonid towns,
                // same pattern - Lion/Tiger/Leopard ->
                // Dusthaven/IronFlats/Rustport; Jaguar/Cheetah/Panther/Lynx/Puma ->
                // Timberfall/Goldfield/Canopy/Frostholm/Stonepeak.
                case TownId.LeonidLion: return DusthavenPos + LeonidOffset;
                case TownId.LeonidTiger: return IronFlatsPos + LeonidOffset;
                case TownId.LeonidLeopard: return RustportPos + LeonidOffset;
                case TownId.LeonidOilRig: return OilRigPos + LeonidOffset;
                case TownId.LeonidSkyStation: return SkyStationPos + LeonidOffset;
                case TownId.LeonidWaterStation: return WaterStationPos + LeonidOffset;
                case TownId.LeonidWaterStationNorth: return WaterStationNorthPos + LeonidOffset;
                case TownId.LeonidWaterStationEast: return WaterStationEastPos + LeonidOffset;
                case TownId.LeonidWaterStationWest: return WaterStationWestPos + LeonidOffset;
                case TownId.LeonidDeepStationNorth: return DeepStationNorthPos + LeonidOffset;
                case TownId.LeonidDeepStationEast: return DeepStationEastPos + LeonidOffset;
                case TownId.LeonidDeepStationWest: return DeepStationWestPos + LeonidOffset;
                case TownId.LeonidDeepStationSouth: return DeepStationSouthPos + LeonidOffset;
                case TownId.LeonidDeepStationAbyss: return DeepStationAbyssPos + LeonidOffset;
                case TownId.LeonidJaguar: return TimberfallPos + LeonidOffset;
                case TownId.LeonidCheetah: return GoldfieldPos + LeonidOffset;
                case TownId.LeonidPanther: return CanopyPos + LeonidOffset;
                case TownId.LeonidLynx: return FrostholmPos + LeonidOffset;
                case TownId.LeonidPuma: return StonepeakPos + LeonidOffset;
                case TownId.LeonidMineCentral: return MineCentralPos + LeonidOffset;
                case TownId.LeonidMineWestDrift: return MineWestDriftPos + LeonidOffset;
                case TownId.LeonidMineEastDrift: return MineEastDriftPos + LeonidOffset;
                // 2026-12-08 (build #306): the six #253
                // stations — same positions as their Terran
                // twins + LeonidOffset.
                case TownId.LeonidWaterStationFarNorth: return WaterStationFarNorthPos + LeonidOffset;
                case TownId.LeonidDeepStationNorthEast: return DeepStationNorthEastPos + LeonidOffset;
                case TownId.LeonidDeepStationNorthWest: return DeepStationNorthWestPos + LeonidOffset;
                case TownId.LeonidDeepStationSouthEast: return DeepStationSouthEastPos + LeonidOffset;
                case TownId.LeonidDeepStationSouthWest: return DeepStationSouthWestPos + LeonidOffset;
                case TownId.LeonidDeepStationFarSouth: return DeepStationFarSouthPos + LeonidOffset;
                // 2026-12-08 (build #260): the Occular towns,
                // same pattern - Ocula/Iris/Pupil ->
                // Dusthaven/IronFlats/Rustport; Retina/Optica/Lens/Vista/Gaze ->
                // Timberfall/Goldfield/Canopy/Frostholm/Stonepeak.
                case TownId.OccularOcula: return DusthavenPos + OccularOffset;
                case TownId.OccularIris: return IronFlatsPos + OccularOffset;
                case TownId.OccularPupil: return RustportPos + OccularOffset;
                case TownId.OccularOilRig: return OilRigPos + OccularOffset;
                case TownId.OccularSkyStation: return SkyStationPos + OccularOffset;
                case TownId.OccularWaterStation: return WaterStationPos + OccularOffset;
                case TownId.OccularWaterStationNorth: return WaterStationNorthPos + OccularOffset;
                case TownId.OccularWaterStationEast: return WaterStationEastPos + OccularOffset;
                case TownId.OccularWaterStationWest: return WaterStationWestPos + OccularOffset;
                case TownId.OccularDeepStationNorth: return DeepStationNorthPos + OccularOffset;
                case TownId.OccularDeepStationEast: return DeepStationEastPos + OccularOffset;
                case TownId.OccularDeepStationWest: return DeepStationWestPos + OccularOffset;
                case TownId.OccularDeepStationSouth: return DeepStationSouthPos + OccularOffset;
                case TownId.OccularDeepStationAbyss: return DeepStationAbyssPos + OccularOffset;
                case TownId.OccularRetina: return TimberfallPos + OccularOffset;
                case TownId.OccularOptica: return GoldfieldPos + OccularOffset;
                case TownId.OccularLens: return CanopyPos + OccularOffset;
                case TownId.OccularVista: return FrostholmPos + OccularOffset;
                case TownId.OccularGaze: return StonepeakPos + OccularOffset;
                case TownId.OccularMineCentral: return MineCentralPos + OccularOffset;
                case TownId.OccularMineWestDrift: return MineWestDriftPos + OccularOffset;
                case TownId.OccularMineEastDrift: return MineEastDriftPos + OccularOffset;
                // 2026-12-08 (build #306): the six #253
                // stations — same positions as their Terran
                // twins + OccularOffset.
                case TownId.OccularWaterStationFarNorth: return WaterStationFarNorthPos + OccularOffset;
                case TownId.OccularDeepStationNorthEast: return DeepStationNorthEastPos + OccularOffset;
                case TownId.OccularDeepStationNorthWest: return DeepStationNorthWestPos + OccularOffset;
                case TownId.OccularDeepStationSouthEast: return DeepStationSouthEastPos + OccularOffset;
                case TownId.OccularDeepStationSouthWest: return DeepStationSouthWestPos + OccularOffset;
                case TownId.OccularDeepStationFarSouth: return DeepStationFarSouthPos + OccularOffset;
                // 2026-12-08 (build #260): the OldOnes towns,
                // same pattern - Citadel/Relic/Elder ->
                // Dusthaven/IronFlats/Rustport; Monolith/Cache/Precursor/Ruin/Ancient ->
                // Timberfall/Goldfield/Canopy/Frostholm/Stonepeak.
                case TownId.OldOnesCitadel: return DusthavenPos + OldOnesOffset;
                case TownId.OldOnesRelic: return IronFlatsPos + OldOnesOffset;
                case TownId.OldOnesElder: return RustportPos + OldOnesOffset;
                case TownId.OldOnesOilRig: return OilRigPos + OldOnesOffset;
                case TownId.OldOnesSkyStation: return SkyStationPos + OldOnesOffset;
                case TownId.OldOnesWaterStation: return WaterStationPos + OldOnesOffset;
                case TownId.OldOnesWaterStationNorth: return WaterStationNorthPos + OldOnesOffset;
                case TownId.OldOnesWaterStationEast: return WaterStationEastPos + OldOnesOffset;
                case TownId.OldOnesWaterStationWest: return WaterStationWestPos + OldOnesOffset;
                case TownId.OldOnesDeepStationNorth: return DeepStationNorthPos + OldOnesOffset;
                case TownId.OldOnesDeepStationEast: return DeepStationEastPos + OldOnesOffset;
                case TownId.OldOnesDeepStationWest: return DeepStationWestPos + OldOnesOffset;
                case TownId.OldOnesDeepStationSouth: return DeepStationSouthPos + OldOnesOffset;
                case TownId.OldOnesDeepStationAbyss: return DeepStationAbyssPos + OldOnesOffset;
                case TownId.OldOnesMonolith: return TimberfallPos + OldOnesOffset;
                case TownId.OldOnesCache: return GoldfieldPos + OldOnesOffset;
                case TownId.OldOnesPrecursor: return CanopyPos + OldOnesOffset;
                case TownId.OldOnesRuin: return FrostholmPos + OldOnesOffset;
                case TownId.OldOnesAncient: return StonepeakPos + OldOnesOffset;
                case TownId.OldOnesMineCentral: return MineCentralPos + OldOnesOffset;
                case TownId.OldOnesMineWestDrift: return MineWestDriftPos + OldOnesOffset;
                case TownId.OldOnesMineEastDrift: return MineEastDriftPos + OldOnesOffset;
                // 2026-12-08 (build #306): the six #253
                // stations — same positions as their Terran
                // twins + OldOnesOffset.
                case TownId.OldOnesWaterStationFarNorth: return WaterStationFarNorthPos + OldOnesOffset;
                case TownId.OldOnesDeepStationNorthEast: return DeepStationNorthEastPos + OldOnesOffset;
                case TownId.OldOnesDeepStationNorthWest: return DeepStationNorthWestPos + OldOnesOffset;
                case TownId.OldOnesDeepStationSouthEast: return DeepStationSouthEastPos + OldOnesOffset;
                case TownId.OldOnesDeepStationSouthWest: return DeepStationSouthWestPos + OldOnesOffset;
                case TownId.OldOnesDeepStationFarSouth: return DeepStationFarSouthPos + OldOnesOffset;
                // 2026-12-08 (build #264): the Kaamo towns,
                // same pattern - Jackpot/Roulette/Blackjack ->
                // Dusthaven/IronFlats/Rustport; HighRoller/MonteCarlo/NeonRow/DoubleDown/SnakeEyes ->
                // Timberfall/Goldfield/Canopy/Frostholm/Stonepeak.
                case TownId.KaamoJackpot: return DusthavenPos + KaamoOffset;
                case TownId.KaamoRoulette: return IronFlatsPos + KaamoOffset;
                case TownId.KaamoBlackjack: return RustportPos + KaamoOffset;
                case TownId.KaamoOilRig: return OilRigPos + KaamoOffset;
                case TownId.KaamoSkyStation: return SkyStationPos + KaamoOffset;
                case TownId.KaamoWaterStation: return WaterStationPos + KaamoOffset;
                case TownId.KaamoWaterStationNorth: return WaterStationNorthPos + KaamoOffset;
                case TownId.KaamoWaterStationEast: return WaterStationEastPos + KaamoOffset;
                case TownId.KaamoWaterStationWest: return WaterStationWestPos + KaamoOffset;
                case TownId.KaamoDeepStationNorth: return DeepStationNorthPos + KaamoOffset;
                case TownId.KaamoDeepStationEast: return DeepStationEastPos + KaamoOffset;
                case TownId.KaamoDeepStationWest: return DeepStationWestPos + KaamoOffset;
                case TownId.KaamoDeepStationSouth: return DeepStationSouthPos + KaamoOffset;
                case TownId.KaamoDeepStationAbyss: return DeepStationAbyssPos + KaamoOffset;
                case TownId.KaamoHighRoller: return TimberfallPos + KaamoOffset;
                case TownId.KaamoMonteCarlo: return GoldfieldPos + KaamoOffset;
                case TownId.KaamoNeonRow: return CanopyPos + KaamoOffset;
                case TownId.KaamoDoubleDown: return FrostholmPos + KaamoOffset;
                case TownId.KaamoSnakeEyes: return StonepeakPos + KaamoOffset;
                case TownId.KaamoMineCentral: return MineCentralPos + KaamoOffset;
                case TownId.KaamoMineWestDrift: return MineWestDriftPos + KaamoOffset;
                case TownId.KaamoMineEastDrift: return MineEastDriftPos + KaamoOffset;
                // 2026-12-08 (build #306): the six #253
                // stations — same positions as their Terran
                // twins + KaamoOffset.
                case TownId.KaamoWaterStationFarNorth: return WaterStationFarNorthPos + KaamoOffset;
                case TownId.KaamoDeepStationNorthEast: return DeepStationNorthEastPos + KaamoOffset;
                case TownId.KaamoDeepStationNorthWest: return DeepStationNorthWestPos + KaamoOffset;
                case TownId.KaamoDeepStationSouthEast: return DeepStationSouthEastPos + KaamoOffset;
                case TownId.KaamoDeepStationSouthWest: return DeepStationSouthWestPos + KaamoOffset;
                case TownId.KaamoDeepStationFarSouth: return DeepStationFarSouthPos + KaamoOffset;
                // 2026-12-08 (build #266): the Water towns —
                // all 19 are underwater stations at their §5.3
                // positions + the Water offset. The 3 mine
                // slots are dormant (no mine built) but keep
                // positions so the enum arithmetic stays
                // uniform and no caller can read a default.
                case TownId.WaterAbyss: return WaterAbyssPos + WaterOffset;
                case TownId.WaterCoral: return WaterCoralPos + WaterOffset;
                case TownId.WaterReef: return WaterReefPos + WaterOffset;
                case TownId.WaterKelp: return WaterKelpPos + WaterOffset;
                case TownId.WaterMarina: return WaterMarinaPos + WaterOffset;
                case TownId.WaterLagoon: return WaterLagoonPos + WaterOffset;
                case TownId.WaterAtoll: return WaterAtollPos + WaterOffset;
                case TownId.WaterNautilus: return WaterNautilusPos + WaterOffset;
                case TownId.WaterBenthic: return WaterBenthicPos + WaterOffset;
                case TownId.WaterShoal: return WaterShoalPos + WaterOffset;
                case TownId.WaterTrench: return WaterTrenchPos + WaterOffset;
                case TownId.WaterMariana: return WaterMarianaPos + WaterOffset;
                case TownId.WaterHydro: return WaterHydroPos + WaterOffset;
                case TownId.WaterPelagic: return WaterPelagicPos + WaterOffset;
                case TownId.WaterHadal: return WaterHadalPos + WaterOffset;
                case TownId.WaterBrine: return WaterBrinePos + WaterOffset;
                case TownId.WaterVent: return WaterVentPos + WaterOffset;
                case TownId.WaterChasm: return WaterChasmPos + WaterOffset;
                case TownId.WaterNadir: return WaterNadirPos + WaterOffset;
                case TownId.WaterMineCentral: return MineCentralPos + WaterOffset;
                case TownId.WaterMineWestDrift: return MineWestDriftPos + WaterOffset;
                case TownId.WaterMineEastDrift: return MineEastDriftPos + WaterOffset;
                // 2026-12-09 (build #307): the Vossk2 towns sit at their Terran twin's position + the Vossk2 offset. Dusthaven/IronFlats/Rustport first, Timberfall/Goldfield/Canopy/Frostholm/Stonepeak last (same ground-town mapping as Vossk).
                case TownId.Vossk2Dusthaven: return DusthavenPos + Vossk2Offset;
                case TownId.Vossk2IronFlats: return IronFlatsPos + Vossk2Offset;
                case TownId.Vossk2Rustport: return RustportPos + Vossk2Offset;
                case TownId.Vossk2OilRig: return OilRigPos + Vossk2Offset;
                case TownId.Vossk2SkyStation: return SkyStationPos + Vossk2Offset;
                case TownId.Vossk2WaterStation: return WaterStationPos + Vossk2Offset;
                case TownId.Vossk2WaterStationNorth: return WaterStationNorthPos + Vossk2Offset;
                case TownId.Vossk2WaterStationEast: return WaterStationEastPos + Vossk2Offset;
                case TownId.Vossk2WaterStationWest: return WaterStationWestPos + Vossk2Offset;
                case TownId.Vossk2DeepStationNorth: return DeepStationNorthPos + Vossk2Offset;
                case TownId.Vossk2DeepStationEast: return DeepStationEastPos + Vossk2Offset;
                case TownId.Vossk2DeepStationWest: return DeepStationWestPos + Vossk2Offset;
                case TownId.Vossk2DeepStationSouth: return DeepStationSouthPos + Vossk2Offset;
                case TownId.Vossk2DeepStationAbyss: return DeepStationAbyssPos + Vossk2Offset;
                case TownId.Vossk2Timberfall: return TimberfallPos + Vossk2Offset;
                case TownId.Vossk2Goldfield: return GoldfieldPos + Vossk2Offset;
                case TownId.Vossk2Canopy: return CanopyPos + Vossk2Offset;
                case TownId.Vossk2Frostholm: return FrostholmPos + Vossk2Offset;
                case TownId.Vossk2Stonepeak: return StonepeakPos + Vossk2Offset;
                case TownId.Vossk2MineCentral: return MineCentralPos + Vossk2Offset;
                case TownId.Vossk2MineWestDrift: return MineWestDriftPos + Vossk2Offset;
                case TownId.Vossk2MineEastDrift: return MineEastDriftPos + Vossk2Offset;
                // 2026-12-09 (build #307): the six #253 stations - same positions as their Terran twins + Vossk2Offset.
                case TownId.Vossk2WaterStationFarNorth: return WaterStationFarNorthPos + Vossk2Offset;
                case TownId.Vossk2DeepStationNorthEast: return DeepStationNorthEastPos + Vossk2Offset;
                case TownId.Vossk2DeepStationNorthWest: return DeepStationNorthWestPos + Vossk2Offset;
                case TownId.Vossk2DeepStationSouthEast: return DeepStationSouthEastPos + Vossk2Offset;
                case TownId.Vossk2DeepStationSouthWest: return DeepStationSouthWestPos + Vossk2Offset;
                case TownId.Vossk2DeepStationFarSouth: return DeepStationFarSouthPos + Vossk2Offset;
                // 2026-12-09 (build #307): the Nivelian2 towns, same pattern - Nehebru/Katashan/Velar -> Dusthaven/IronFlats/Rustport; Sylvara/Azzurra/Caelum/Nivara/Thalassa -> Timberfall/Goldfield/Canopy/Frostholm/Stonepeak.
                case TownId.Nivelian2Nehebru: return DusthavenPos + Nivelian2Offset;
                case TownId.Nivelian2Katashan: return IronFlatsPos + Nivelian2Offset;
                case TownId.Nivelian2Velar: return RustportPos + Nivelian2Offset;
                case TownId.Nivelian2OilRig: return OilRigPos + Nivelian2Offset;
                case TownId.Nivelian2SkyStation: return SkyStationPos + Nivelian2Offset;
                case TownId.Nivelian2WaterStation: return WaterStationPos + Nivelian2Offset;
                case TownId.Nivelian2WaterStationNorth: return WaterStationNorthPos + Nivelian2Offset;
                case TownId.Nivelian2WaterStationEast: return WaterStationEastPos + Nivelian2Offset;
                case TownId.Nivelian2WaterStationWest: return WaterStationWestPos + Nivelian2Offset;
                case TownId.Nivelian2DeepStationNorth: return DeepStationNorthPos + Nivelian2Offset;
                case TownId.Nivelian2DeepStationEast: return DeepStationEastPos + Nivelian2Offset;
                case TownId.Nivelian2DeepStationWest: return DeepStationWestPos + Nivelian2Offset;
                case TownId.Nivelian2DeepStationSouth: return DeepStationSouthPos + Nivelian2Offset;
                case TownId.Nivelian2DeepStationAbyss: return DeepStationAbyssPos + Nivelian2Offset;
                case TownId.Nivelian2Sylvara: return TimberfallPos + Nivelian2Offset;
                case TownId.Nivelian2Azzurra: return GoldfieldPos + Nivelian2Offset;
                case TownId.Nivelian2Caelum: return CanopyPos + Nivelian2Offset;
                case TownId.Nivelian2Nivara: return FrostholmPos + Nivelian2Offset;
                case TownId.Nivelian2Thalassa: return StonepeakPos + Nivelian2Offset;
                case TownId.Nivelian2MineCentral: return MineCentralPos + Nivelian2Offset;
                case TownId.Nivelian2MineWestDrift: return MineWestDriftPos + Nivelian2Offset;
                case TownId.Nivelian2MineEastDrift: return MineEastDriftPos + Nivelian2Offset;
                // 2026-12-09 (build #307): the six #253 stations - same positions as their Terran twins + Nivelian2Offset.
                case TownId.Nivelian2WaterStationFarNorth: return WaterStationFarNorthPos + Nivelian2Offset;
                case TownId.Nivelian2DeepStationNorthEast: return DeepStationNorthEastPos + Nivelian2Offset;
                case TownId.Nivelian2DeepStationNorthWest: return DeepStationNorthWestPos + Nivelian2Offset;
                case TownId.Nivelian2DeepStationSouthEast: return DeepStationSouthEastPos + Nivelian2Offset;
                case TownId.Nivelian2DeepStationSouthWest: return DeepStationSouthWestPos + Nivelian2Offset;
                case TownId.Nivelian2DeepStationFarSouth: return DeepStationFarSouthPos + Nivelian2Offset;
                // 2026-12-09 (build #307): the Midorian2 towns, same pattern - Var Hastra/Sao Noma/Aurum -> Dusthaven/IronFlats/Rustport; Solara/Helios/Citrine/Topaz/Saffron -> Timberfall/Goldfield/Canopy/Frostholm/Stonepeak.
                case TownId.Midorian2VarHastra: return DusthavenPos + Midorian2Offset;
                case TownId.Midorian2SaoNoma: return IronFlatsPos + Midorian2Offset;
                case TownId.Midorian2Aurum: return RustportPos + Midorian2Offset;
                case TownId.Midorian2OilRig: return OilRigPos + Midorian2Offset;
                case TownId.Midorian2SkyStation: return SkyStationPos + Midorian2Offset;
                case TownId.Midorian2WaterStation: return WaterStationPos + Midorian2Offset;
                case TownId.Midorian2WaterStationNorth: return WaterStationNorthPos + Midorian2Offset;
                case TownId.Midorian2WaterStationEast: return WaterStationEastPos + Midorian2Offset;
                case TownId.Midorian2WaterStationWest: return WaterStationWestPos + Midorian2Offset;
                case TownId.Midorian2DeepStationNorth: return DeepStationNorthPos + Midorian2Offset;
                case TownId.Midorian2DeepStationEast: return DeepStationEastPos + Midorian2Offset;
                case TownId.Midorian2DeepStationWest: return DeepStationWestPos + Midorian2Offset;
                case TownId.Midorian2DeepStationSouth: return DeepStationSouthPos + Midorian2Offset;
                case TownId.Midorian2DeepStationAbyss: return DeepStationAbyssPos + Midorian2Offset;
                case TownId.Midorian2Solara: return TimberfallPos + Midorian2Offset;
                case TownId.Midorian2Helios: return GoldfieldPos + Midorian2Offset;
                case TownId.Midorian2Citrine: return CanopyPos + Midorian2Offset;
                case TownId.Midorian2Topaz: return FrostholmPos + Midorian2Offset;
                case TownId.Midorian2Saffron: return StonepeakPos + Midorian2Offset;
                case TownId.Midorian2MineCentral: return MineCentralPos + Midorian2Offset;
                case TownId.Midorian2MineWestDrift: return MineWestDriftPos + Midorian2Offset;
                case TownId.Midorian2MineEastDrift: return MineEastDriftPos + Midorian2Offset;
                // 2026-12-09 (build #307): the six #253 stations - same positions as their Terran twins + Midorian2Offset.
                case TownId.Midorian2WaterStationFarNorth: return WaterStationFarNorthPos + Midorian2Offset;
                case TownId.Midorian2DeepStationNorthEast: return DeepStationNorthEastPos + Midorian2Offset;
                case TownId.Midorian2DeepStationNorthWest: return DeepStationNorthWestPos + Midorian2Offset;
                case TownId.Midorian2DeepStationSouthEast: return DeepStationSouthEastPos + Midorian2Offset;
                case TownId.Midorian2DeepStationSouthWest: return DeepStationSouthWestPos + Midorian2Offset;
                case TownId.Midorian2DeepStationFarSouth: return DeepStationFarSouthPos + Midorian2Offset;
                // 2026-12-09 (build #307): the Pirate2 towns - the first 8 map to the Terran ground-town positions in order (Jack Sparrow..Henry Morgan), the other 8 to the extra Pirate positions (Long John Silver..Edward Low), like the Pirate source.
                case TownId.Pirate2JackSparrow: return DusthavenPos + Pirate2Offset;
                case TownId.Pirate2DaveyJones: return IronFlatsPos + Pirate2Offset;
                case TownId.Pirate2OneEyedWillie: return RustportPos + Pirate2Offset;
                case TownId.Pirate2CaptainHook: return TimberfallPos + Pirate2Offset;
                case TownId.Pirate2Blackbeard: return GoldfieldPos + Pirate2Offset;
                case TownId.Pirate2CaptainKidd: return CanopyPos + Pirate2Offset;
                case TownId.Pirate2AnneBonny: return FrostholmPos + Pirate2Offset;
                case TownId.Pirate2HenryMorgan: return StonepeakPos + Pirate2Offset;
                case TownId.Pirate2LongJohnSilver: return PirateLongJohnSilverPos + Pirate2Offset;
                case TownId.Pirate2CaptainFlint: return PirateCaptainFlintPos + Pirate2Offset;
                case TownId.Pirate2HectorBarbossa: return PirateHectorBarbossaPos + Pirate2Offset;
                case TownId.Pirate2DreadPirateRoberts: return PirateDreadPirateRobertsPos + Pirate2Offset;
                case TownId.Pirate2CalicoJack: return PirateCalicoJackPos + Pirate2Offset;
                case TownId.Pirate2BartholomewRoberts: return PirateBartholomewRobertsPos + Pirate2Offset;
                case TownId.Pirate2MaryRead: return PirateMaryReadPos + Pirate2Offset;
                case TownId.Pirate2EdwardLow: return PirateEdwardLowPos + Pirate2Offset;
                case TownId.Pirate2OilRig: return OilRigPos + Pirate2Offset;
                case TownId.Pirate2SkyStation: return SkyStationPos + Pirate2Offset;
                case TownId.Pirate2WaterStation: return WaterStationPos + Pirate2Offset;
                case TownId.Pirate2WaterStationNorth: return WaterStationNorthPos + Pirate2Offset;
                case TownId.Pirate2WaterStationEast: return WaterStationEastPos + Pirate2Offset;
                case TownId.Pirate2WaterStationWest: return WaterStationWestPos + Pirate2Offset;
                case TownId.Pirate2DeepStationNorth: return DeepStationNorthPos + Pirate2Offset;
                case TownId.Pirate2DeepStationEast: return DeepStationEastPos + Pirate2Offset;
                case TownId.Pirate2DeepStationWest: return DeepStationWestPos + Pirate2Offset;
                case TownId.Pirate2DeepStationSouth: return DeepStationSouthPos + Pirate2Offset;
                case TownId.Pirate2DeepStationAbyss: return DeepStationAbyssPos + Pirate2Offset;
                case TownId.Pirate2MineCentral: return MineCentralPos + Pirate2Offset;
                case TownId.Pirate2MineWestDrift: return MineWestDriftPos + Pirate2Offset;
                case TownId.Pirate2MineEastDrift: return MineEastDriftPos + Pirate2Offset;
                // 2026-12-09 (build #307): the six #253 stations - same positions as their Terran twins + Pirate2Offset.
                case TownId.Pirate2WaterStationFarNorth: return WaterStationFarNorthPos + Pirate2Offset;
                case TownId.Pirate2DeepStationNorthEast: return DeepStationNorthEastPos + Pirate2Offset;
                case TownId.Pirate2DeepStationNorthWest: return DeepStationNorthWestPos + Pirate2Offset;
                case TownId.Pirate2DeepStationSouthEast: return DeepStationSouthEastPos + Pirate2Offset;
                case TownId.Pirate2DeepStationSouthWest: return DeepStationSouthWestPos + Pirate2Offset;
                case TownId.Pirate2DeepStationFarSouth: return DeepStationFarSouthPos + Pirate2Offset;
                // 2026-12-09 (build #307 - Water oil rigs): the
                // five surface rigs - deck y 6, 7 m above the
                // water at -1, at their positions + WaterOffset.
                case TownId.WaterOilRig: return OilRigPos + WaterOffset;
                case TownId.WaterOilRigNorth: return WaterOilRigNorthPos + WaterOffset;
                case TownId.WaterOilRigEast: return WaterOilRigEastPos + WaterOffset;
                case TownId.WaterOilRigWest: return WaterOilRigWestPos + WaterOffset;
                case TownId.WaterOilRigFarNorth: return WaterOilRigFarNorthPos + WaterOffset;
                // 2026-12-12 (build #377 — Sol planet worlds): the Mercury towns sit at their Terran twin's position + the Mercury offset (ground towns map to Dusthaven/IronFlats/Rustport + Timberfall/Goldfield/Canopy/Frostholm/Stonepeak, in order).
                case TownId.MercuryCaloris: return DusthavenPos + MercuryOffset;
                case TownId.MercuryHermes: return IronFlatsPos + MercuryOffset;
                case TownId.MercuryCinder: return RustportPos + MercuryOffset;
                case TownId.MercuryOilRig: return OilRigPos + MercuryOffset;
                case TownId.MercurySkyStation: return SkyStationPos + MercuryOffset;
                case TownId.MercuryWaterStation: return WaterStationPos + MercuryOffset;
                case TownId.MercuryWaterStationNorth: return WaterStationNorthPos + MercuryOffset;
                case TownId.MercuryWaterStationEast: return WaterStationEastPos + MercuryOffset;
                case TownId.MercuryWaterStationWest: return WaterStationWestPos + MercuryOffset;
                case TownId.MercuryDeepStationNorth: return DeepStationNorthPos + MercuryOffset;
                case TownId.MercuryDeepStationEast: return DeepStationEastPos + MercuryOffset;
                case TownId.MercuryDeepStationWest: return DeepStationWestPos + MercuryOffset;
                case TownId.MercuryDeepStationSouth: return DeepStationSouthPos + MercuryOffset;
                case TownId.MercuryDeepStationAbyss: return DeepStationAbyssPos + MercuryOffset;
                case TownId.MercuryScorch: return TimberfallPos + MercuryOffset;
                case TownId.MercuryTwilight: return GoldfieldPos + MercuryOffset;
                case TownId.MercuryUmbra: return CanopyPos + MercuryOffset;
                case TownId.MercuryPerihelion: return FrostholmPos + MercuryOffset;
                case TownId.MercurySwift: return StonepeakPos + MercuryOffset;
                case TownId.MercuryMineCentral: return MineCentralPos + MercuryOffset;
                case TownId.MercuryMineWestDrift: return MineWestDriftPos + MercuryOffset;
                case TownId.MercuryMineEastDrift: return MineEastDriftPos + MercuryOffset;
                case TownId.MercuryWaterStationFarNorth: return WaterStationFarNorthPos + MercuryOffset;
                case TownId.MercuryDeepStationNorthEast: return DeepStationNorthEastPos + MercuryOffset;
                case TownId.MercuryDeepStationNorthWest: return DeepStationNorthWestPos + MercuryOffset;
                case TownId.MercuryDeepStationSouthEast: return DeepStationSouthEastPos + MercuryOffset;
                case TownId.MercuryDeepStationSouthWest: return DeepStationSouthWestPos + MercuryOffset;
                case TownId.MercuryDeepStationFarSouth: return DeepStationFarSouthPos + MercuryOffset;
                // 2026-12-12 (build #377 — Sol planet worlds): the Venus towns sit at their Terran twin's position + the Venus offset (ground towns map to Dusthaven/IronFlats/Rustport + Timberfall/Goldfield/Canopy/Frostholm/Stonepeak, in order).
                case TownId.VenusAphrodite: return DusthavenPos + VenusOffset;
                case TownId.VenusIshtar: return IronFlatsPos + VenusOffset;
                case TownId.VenusVeil: return RustportPos + VenusOffset;
                case TownId.VenusOilRig: return OilRigPos + VenusOffset;
                case TownId.VenusSkyStation: return SkyStationPos + VenusOffset;
                case TownId.VenusWaterStation: return WaterStationPos + VenusOffset;
                case TownId.VenusWaterStationNorth: return WaterStationNorthPos + VenusOffset;
                case TownId.VenusWaterStationEast: return WaterStationEastPos + VenusOffset;
                case TownId.VenusWaterStationWest: return WaterStationWestPos + VenusOffset;
                case TownId.VenusDeepStationNorth: return DeepStationNorthPos + VenusOffset;
                case TownId.VenusDeepStationEast: return DeepStationEastPos + VenusOffset;
                case TownId.VenusDeepStationWest: return DeepStationWestPos + VenusOffset;
                case TownId.VenusDeepStationSouth: return DeepStationSouthPos + VenusOffset;
                case TownId.VenusDeepStationAbyss: return DeepStationAbyssPos + VenusOffset;
                case TownId.VenusAcidia: return TimberfallPos + VenusOffset;
                case TownId.VenusHesperus: return GoldfieldPos + VenusOffset;
                case TownId.VenusPhosphor: return CanopyPos + VenusOffset;
                case TownId.VenusSulphur: return FrostholmPos + VenusOffset;
                case TownId.VenusCythera: return StonepeakPos + VenusOffset;
                case TownId.VenusMineCentral: return MineCentralPos + VenusOffset;
                case TownId.VenusMineWestDrift: return MineWestDriftPos + VenusOffset;
                case TownId.VenusMineEastDrift: return MineEastDriftPos + VenusOffset;
                case TownId.VenusWaterStationFarNorth: return WaterStationFarNorthPos + VenusOffset;
                case TownId.VenusDeepStationNorthEast: return DeepStationNorthEastPos + VenusOffset;
                case TownId.VenusDeepStationNorthWest: return DeepStationNorthWestPos + VenusOffset;
                case TownId.VenusDeepStationSouthEast: return DeepStationSouthEastPos + VenusOffset;
                case TownId.VenusDeepStationSouthWest: return DeepStationSouthWestPos + VenusOffset;
                case TownId.VenusDeepStationFarSouth: return DeepStationFarSouthPos + VenusOffset;
                // 2026-12-12 (build #377 — Sol planet worlds): the Jupiter towns sit at their Terran twin's position + the Jupiter offset (ground towns map to Dusthaven/IronFlats/Rustport + Timberfall/Goldfield/Canopy/Frostholm/Stonepeak, in order).
                case TownId.JupiterIo: return DusthavenPos + JupiterOffset;
                case TownId.JupiterEuropa: return IronFlatsPos + JupiterOffset;
                case TownId.JupiterGanymede: return RustportPos + JupiterOffset;
                case TownId.JupiterOilRig: return OilRigPos + JupiterOffset;
                case TownId.JupiterSkyStation: return SkyStationPos + JupiterOffset;
                case TownId.JupiterWaterStation: return WaterStationPos + JupiterOffset;
                case TownId.JupiterWaterStationNorth: return WaterStationNorthPos + JupiterOffset;
                case TownId.JupiterWaterStationEast: return WaterStationEastPos + JupiterOffset;
                case TownId.JupiterWaterStationWest: return WaterStationWestPos + JupiterOffset;
                case TownId.JupiterDeepStationNorth: return DeepStationNorthPos + JupiterOffset;
                case TownId.JupiterDeepStationEast: return DeepStationEastPos + JupiterOffset;
                case TownId.JupiterDeepStationWest: return DeepStationWestPos + JupiterOffset;
                case TownId.JupiterDeepStationSouth: return DeepStationSouthPos + JupiterOffset;
                case TownId.JupiterDeepStationAbyss: return DeepStationAbyssPos + JupiterOffset;
                case TownId.JupiterCallisto: return TimberfallPos + JupiterOffset;
                case TownId.JupiterAmalthea: return GoldfieldPos + JupiterOffset;
                case TownId.JupiterHimalia: return CanopyPos + JupiterOffset;
                case TownId.JupiterElara: return FrostholmPos + JupiterOffset;
                case TownId.JupiterPasiphae: return StonepeakPos + JupiterOffset;
                case TownId.JupiterMineCentral: return MineCentralPos + JupiterOffset;
                case TownId.JupiterMineWestDrift: return MineWestDriftPos + JupiterOffset;
                case TownId.JupiterMineEastDrift: return MineEastDriftPos + JupiterOffset;
                case TownId.JupiterWaterStationFarNorth: return WaterStationFarNorthPos + JupiterOffset;
                case TownId.JupiterDeepStationNorthEast: return DeepStationNorthEastPos + JupiterOffset;
                case TownId.JupiterDeepStationNorthWest: return DeepStationNorthWestPos + JupiterOffset;
                case TownId.JupiterDeepStationSouthEast: return DeepStationSouthEastPos + JupiterOffset;
                case TownId.JupiterDeepStationSouthWest: return DeepStationSouthWestPos + JupiterOffset;
                case TownId.JupiterDeepStationFarSouth: return DeepStationFarSouthPos + JupiterOffset;
                // 2026-12-12 (build #377 — Sol planet worlds): the Saturn towns sit at their Terran twin's position + the Saturn offset (ground towns map to Dusthaven/IronFlats/Rustport + Timberfall/Goldfield/Canopy/Frostholm/Stonepeak, in order).
                case TownId.SaturnTitan: return DusthavenPos + SaturnOffset;
                case TownId.SaturnEnceladus: return IronFlatsPos + SaturnOffset;
                case TownId.SaturnRhea: return RustportPos + SaturnOffset;
                case TownId.SaturnOilRig: return OilRigPos + SaturnOffset;
                case TownId.SaturnSkyStation: return SkyStationPos + SaturnOffset;
                case TownId.SaturnWaterStation: return WaterStationPos + SaturnOffset;
                case TownId.SaturnWaterStationNorth: return WaterStationNorthPos + SaturnOffset;
                case TownId.SaturnWaterStationEast: return WaterStationEastPos + SaturnOffset;
                case TownId.SaturnWaterStationWest: return WaterStationWestPos + SaturnOffset;
                case TownId.SaturnDeepStationNorth: return DeepStationNorthPos + SaturnOffset;
                case TownId.SaturnDeepStationEast: return DeepStationEastPos + SaturnOffset;
                case TownId.SaturnDeepStationWest: return DeepStationWestPos + SaturnOffset;
                case TownId.SaturnDeepStationSouth: return DeepStationSouthPos + SaturnOffset;
                case TownId.SaturnDeepStationAbyss: return DeepStationAbyssPos + SaturnOffset;
                case TownId.SaturnIapetus: return TimberfallPos + SaturnOffset;
                case TownId.SaturnDione: return GoldfieldPos + SaturnOffset;
                case TownId.SaturnTethys: return CanopyPos + SaturnOffset;
                case TownId.SaturnMimas: return FrostholmPos + SaturnOffset;
                case TownId.SaturnPhoebe: return StonepeakPos + SaturnOffset;
                case TownId.SaturnMineCentral: return MineCentralPos + SaturnOffset;
                case TownId.SaturnMineWestDrift: return MineWestDriftPos + SaturnOffset;
                case TownId.SaturnMineEastDrift: return MineEastDriftPos + SaturnOffset;
                case TownId.SaturnWaterStationFarNorth: return WaterStationFarNorthPos + SaturnOffset;
                case TownId.SaturnDeepStationNorthEast: return DeepStationNorthEastPos + SaturnOffset;
                case TownId.SaturnDeepStationNorthWest: return DeepStationNorthWestPos + SaturnOffset;
                case TownId.SaturnDeepStationSouthEast: return DeepStationSouthEastPos + SaturnOffset;
                case TownId.SaturnDeepStationSouthWest: return DeepStationSouthWestPos + SaturnOffset;
                case TownId.SaturnDeepStationFarSouth: return DeepStationFarSouthPos + SaturnOffset;
                // 2026-12-12 (build #377 — Sol planet worlds): the Uranus towns sit at their Terran twin's position + the Uranus offset (ground towns map to Dusthaven/IronFlats/Rustport + Timberfall/Goldfield/Canopy/Frostholm/Stonepeak, in order).
                case TownId.UranusTitania: return DusthavenPos + UranusOffset;
                case TownId.UranusOberon: return IronFlatsPos + UranusOffset;
                case TownId.UranusUmbriel: return RustportPos + UranusOffset;
                case TownId.UranusOilRig: return OilRigPos + UranusOffset;
                case TownId.UranusSkyStation: return SkyStationPos + UranusOffset;
                case TownId.UranusWaterStation: return WaterStationPos + UranusOffset;
                case TownId.UranusWaterStationNorth: return WaterStationNorthPos + UranusOffset;
                case TownId.UranusWaterStationEast: return WaterStationEastPos + UranusOffset;
                case TownId.UranusWaterStationWest: return WaterStationWestPos + UranusOffset;
                case TownId.UranusDeepStationNorth: return DeepStationNorthPos + UranusOffset;
                case TownId.UranusDeepStationEast: return DeepStationEastPos + UranusOffset;
                case TownId.UranusDeepStationWest: return DeepStationWestPos + UranusOffset;
                case TownId.UranusDeepStationSouth: return DeepStationSouthPos + UranusOffset;
                case TownId.UranusDeepStationAbyss: return DeepStationAbyssPos + UranusOffset;
                case TownId.UranusAriel: return TimberfallPos + UranusOffset;
                case TownId.UranusMiranda: return GoldfieldPos + UranusOffset;
                case TownId.UranusPuck: return CanopyPos + UranusOffset;
                case TownId.UranusPortia: return FrostholmPos + UranusOffset;
                case TownId.UranusRosalind: return StonepeakPos + UranusOffset;
                case TownId.UranusMineCentral: return MineCentralPos + UranusOffset;
                case TownId.UranusMineWestDrift: return MineWestDriftPos + UranusOffset;
                case TownId.UranusMineEastDrift: return MineEastDriftPos + UranusOffset;
                case TownId.UranusWaterStationFarNorth: return WaterStationFarNorthPos + UranusOffset;
                case TownId.UranusDeepStationNorthEast: return DeepStationNorthEastPos + UranusOffset;
                case TownId.UranusDeepStationNorthWest: return DeepStationNorthWestPos + UranusOffset;
                case TownId.UranusDeepStationSouthEast: return DeepStationSouthEastPos + UranusOffset;
                case TownId.UranusDeepStationSouthWest: return DeepStationSouthWestPos + UranusOffset;
                case TownId.UranusDeepStationFarSouth: return DeepStationFarSouthPos + UranusOffset;
                // 2026-12-12 (build #377 — Sol planet worlds): the Neptune towns sit at their Terran twin's position + the Neptune offset (ground towns map to Dusthaven/IronFlats/Rustport + Timberfall/Goldfield/Canopy/Frostholm/Stonepeak, in order).
                case TownId.NeptuneTriton: return DusthavenPos + NeptuneOffset;
                case TownId.NeptuneProteus: return IronFlatsPos + NeptuneOffset;
                case TownId.NeptuneNereid: return RustportPos + NeptuneOffset;
                case TownId.NeptuneOilRig: return OilRigPos + NeptuneOffset;
                case TownId.NeptuneSkyStation: return SkyStationPos + NeptuneOffset;
                case TownId.NeptuneWaterStation: return WaterStationPos + NeptuneOffset;
                case TownId.NeptuneWaterStationNorth: return WaterStationNorthPos + NeptuneOffset;
                case TownId.NeptuneWaterStationEast: return WaterStationEastPos + NeptuneOffset;
                case TownId.NeptuneWaterStationWest: return WaterStationWestPos + NeptuneOffset;
                case TownId.NeptuneDeepStationNorth: return DeepStationNorthPos + NeptuneOffset;
                case TownId.NeptuneDeepStationEast: return DeepStationEastPos + NeptuneOffset;
                case TownId.NeptuneDeepStationWest: return DeepStationWestPos + NeptuneOffset;
                case TownId.NeptuneDeepStationSouth: return DeepStationSouthPos + NeptuneOffset;
                case TownId.NeptuneDeepStationAbyss: return DeepStationAbyssPos + NeptuneOffset;
                case TownId.NeptuneLarissa: return TimberfallPos + NeptuneOffset;
                case TownId.NeptuneDespina: return GoldfieldPos + NeptuneOffset;
                case TownId.NeptuneGalatea: return CanopyPos + NeptuneOffset;
                case TownId.NeptuneNaiad: return FrostholmPos + NeptuneOffset;
                case TownId.NeptuneSao: return StonepeakPos + NeptuneOffset;
                case TownId.NeptuneMineCentral: return MineCentralPos + NeptuneOffset;
                case TownId.NeptuneMineWestDrift: return MineWestDriftPos + NeptuneOffset;
                case TownId.NeptuneMineEastDrift: return MineEastDriftPos + NeptuneOffset;
                case TownId.NeptuneWaterStationFarNorth: return WaterStationFarNorthPos + NeptuneOffset;
                case TownId.NeptuneDeepStationNorthEast: return DeepStationNorthEastPos + NeptuneOffset;
                case TownId.NeptuneDeepStationNorthWest: return DeepStationNorthWestPos + NeptuneOffset;
                case TownId.NeptuneDeepStationSouthEast: return DeepStationSouthEastPos + NeptuneOffset;
                case TownId.NeptuneDeepStationSouthWest: return DeepStationSouthWestPos + NeptuneOffset;
                case TownId.NeptuneDeepStationFarSouth: return DeepStationFarSouthPos + NeptuneOffset;
                // 2026-12-12 (build #377 — Sol planet worlds): the Pluto towns sit at their Terran twin's position + the Pluto offset (ground towns map to Dusthaven/IronFlats/Rustport + Timberfall/Goldfield/Canopy/Frostholm/Stonepeak, in order).
                case TownId.PlutoCharon: return DusthavenPos + PlutoOffset;
                case TownId.PlutoStyx: return IronFlatsPos + PlutoOffset;
                case TownId.PlutoNix: return RustportPos + PlutoOffset;
                case TownId.PlutoOilRig: return OilRigPos + PlutoOffset;
                case TownId.PlutoSkyStation: return SkyStationPos + PlutoOffset;
                case TownId.PlutoWaterStation: return WaterStationPos + PlutoOffset;
                case TownId.PlutoWaterStationNorth: return WaterStationNorthPos + PlutoOffset;
                case TownId.PlutoWaterStationEast: return WaterStationEastPos + PlutoOffset;
                case TownId.PlutoWaterStationWest: return WaterStationWestPos + PlutoOffset;
                case TownId.PlutoDeepStationNorth: return DeepStationNorthPos + PlutoOffset;
                case TownId.PlutoDeepStationEast: return DeepStationEastPos + PlutoOffset;
                case TownId.PlutoDeepStationWest: return DeepStationWestPos + PlutoOffset;
                case TownId.PlutoDeepStationSouth: return DeepStationSouthPos + PlutoOffset;
                case TownId.PlutoDeepStationAbyss: return DeepStationAbyssPos + PlutoOffset;
                case TownId.PlutoKerberos: return TimberfallPos + PlutoOffset;
                case TownId.PlutoHydra: return GoldfieldPos + PlutoOffset;
                case TownId.PlutoTombaugh: return CanopyPos + PlutoOffset;
                case TownId.PlutoHeart: return FrostholmPos + PlutoOffset;
                case TownId.PlutoKuiper: return StonepeakPos + PlutoOffset;
                case TownId.PlutoMineCentral: return MineCentralPos + PlutoOffset;
                case TownId.PlutoMineWestDrift: return MineWestDriftPos + PlutoOffset;
                case TownId.PlutoMineEastDrift: return MineEastDriftPos + PlutoOffset;
                case TownId.PlutoWaterStationFarNorth: return WaterStationFarNorthPos + PlutoOffset;
                case TownId.PlutoDeepStationNorthEast: return DeepStationNorthEastPos + PlutoOffset;
                case TownId.PlutoDeepStationNorthWest: return DeepStationNorthWestPos + PlutoOffset;
                case TownId.PlutoDeepStationSouthEast: return DeepStationSouthEastPos + PlutoOffset;
                case TownId.PlutoDeepStationSouthWest: return DeepStationSouthWestPos + PlutoOffset;
                case TownId.PlutoDeepStationFarSouth: return DeepStationFarSouthPos + PlutoOffset;
                // 2026-12-12 (build #383 — Earth separate world): the Earth towns sit at their Terran twin's position + the Earth offset (ground towns map to Dusthaven/IronFlats/Rustport + Timberfall/Goldfield/Canopy/Frostholm/Stonepeak, in order).
                case TownId.EarthDusthaven: return DusthavenPos + EarthOffset;
                case TownId.EarthIronFlats: return IronFlatsPos + EarthOffset;
                case TownId.EarthRustport: return RustportPos + EarthOffset;
                case TownId.EarthOilRig: return OilRigPos + EarthOffset;
                case TownId.EarthSkyStation: return SkyStationPos + EarthOffset;
                case TownId.EarthWaterStation: return WaterStationPos + EarthOffset;
                case TownId.EarthWaterStationNorth: return WaterStationNorthPos + EarthOffset;
                case TownId.EarthWaterStationEast: return WaterStationEastPos + EarthOffset;
                case TownId.EarthWaterStationWest: return WaterStationWestPos + EarthOffset;
                case TownId.EarthDeepStationNorth: return DeepStationNorthPos + EarthOffset;
                case TownId.EarthDeepStationEast: return DeepStationEastPos + EarthOffset;
                case TownId.EarthDeepStationWest: return DeepStationWestPos + EarthOffset;
                case TownId.EarthDeepStationSouth: return DeepStationSouthPos + EarthOffset;
                case TownId.EarthDeepStationAbyss: return DeepStationAbyssPos + EarthOffset;
                case TownId.EarthTimberfall: return TimberfallPos + EarthOffset;
                case TownId.EarthGoldfield: return GoldfieldPos + EarthOffset;
                case TownId.EarthCanopy: return CanopyPos + EarthOffset;
                case TownId.EarthFrostholm: return FrostholmPos + EarthOffset;
                case TownId.EarthStonepeak: return StonepeakPos + EarthOffset;
                case TownId.EarthMineCentral: return MineCentralPos + EarthOffset;
                case TownId.EarthMineWestDrift: return MineWestDriftPos + EarthOffset;
                case TownId.EarthMineEastDrift: return MineEastDriftPos + EarthOffset;
                case TownId.EarthWaterStationFarNorth: return WaterStationFarNorthPos + EarthOffset;
                case TownId.EarthDeepStationNorthEast: return DeepStationNorthEastPos + EarthOffset;
                case TownId.EarthDeepStationNorthWest: return DeepStationNorthWestPos + EarthOffset;
                case TownId.EarthDeepStationSouthEast: return DeepStationSouthEastPos + EarthOffset;
                case TownId.EarthDeepStationSouthWest: return DeepStationSouthWestPos + EarthOffset;
                case TownId.EarthDeepStationFarSouth: return DeepStationFarSouthPos + EarthOffset;
                default: return DusthavenPos;
            }
        }

        public static float TownBaseHeight(TownId town)
        {
            if (IsDuneTown(town)) return DuneSlotPos[DuneTownSlot(town)].y;
            switch (town)
            {
                case TownId.Dusthaven: return 12f;
                case TownId.IronFlats: return 18f;
                case TownId.Rustport: return 8f;
                case TownId.OilRig: return 6f;
                case TownId.SkyStation: return 200f;
                case TownId.WaterStation: return -1000f;
                case TownId.WaterStationNorth: return -1000f;
                case TownId.WaterStationEast: return -1000f;
                case TownId.WaterStationWest: return -1000f;
                case TownId.DeepStationNorth: return -150f;
                case TownId.DeepStationEast: return -3000f;
                case TownId.DeepStationWest: return -8000f;
                case TownId.DeepStationSouth: return -15000f;
                case TownId.DeepStationAbyss: return -25000f;
                case TownId.Timberfall: return -7f;
                case TownId.Goldfield: return -1f;
                case TownId.Canopy: return -1f;
                case TownId.Frostholm: return 12f;
                case TownId.Stonepeak: return 38f;
                case TownId.MineCentral: return -500f;
                case TownId.MineWestDrift: return -500f;
                case TownId.MineEastDrift: return -500f;
                // 2026-12-02 (build 16): the Vossk world is a copy
                // of the terrain, so each mirror town shares its
                // Terran twin's base height.
                case TownId.VosskDusthaven: return 12f;
                case TownId.VosskIronFlats: return 18f;
                case TownId.VosskRustport: return 8f;
                case TownId.VosskOilRig: return 6f;
                case TownId.VosskSkyStation: return 200f;
                case TownId.VosskWaterStation: return -1000f;
                case TownId.VosskWaterStationNorth: return -1000f;
                case TownId.VosskWaterStationEast: return -1000f;
                case TownId.VosskWaterStationWest: return -1000f;
                case TownId.VosskDeepStationNorth: return -150f;
                case TownId.VosskDeepStationEast: return -3000f;
                case TownId.VosskDeepStationWest: return -8000f;
                case TownId.VosskDeepStationSouth: return -15000f;
                case TownId.VosskDeepStationAbyss: return -25000f;
                case TownId.VosskTimberfall: return -7f;
                case TownId.VosskGoldfield: return -1f;
                case TownId.VosskCanopy: return -1f;
                case TownId.VosskFrostholm: return 12f;
                case TownId.VosskStonepeak: return 38f;
                case TownId.VosskMineCentral: return -500f;
                case TownId.VosskMineWestDrift: return -500f;
                case TownId.VosskMineEastDrift: return -500f;
                // 2026-12-05 (build #144 — Void homeworld): the
                // Void mirror shares its Terran twin's base height,
                // like the Vossk mirror.
                case TownId.VoidDusthaven: return 12f;
                case TownId.VoidIronFlats: return 18f;
                case TownId.VoidRustport: return 8f;
                case TownId.VoidOilRig: return 6f;
                case TownId.VoidSkyStation: return 200f;
                case TownId.VoidWaterStation: return -1000f;
                case TownId.VoidWaterStationNorth: return -1000f;
                case TownId.VoidWaterStationEast: return -1000f;
                case TownId.VoidWaterStationWest: return -1000f;
                case TownId.VoidDeepStationNorth: return -150f;
                case TownId.VoidDeepStationEast: return -3000f;
                case TownId.VoidDeepStationWest: return -8000f;
                case TownId.VoidDeepStationSouth: return -15000f;
                case TownId.VoidDeepStationAbyss: return -25000f;
                case TownId.VoidTimberfall: return -7f;
                case TownId.VoidGoldfield: return -1f;
                case TownId.VoidCanopy: return -1f;
                case TownId.VoidFrostholm: return 12f;
                case TownId.VoidStonepeak: return 38f;
                case TownId.VoidMineCentral: return -500f;
                case TownId.VoidMineWestDrift: return -500f;
                case TownId.VoidMineEastDrift: return -500f;
                // 2026-12-06 (build #186 — Martian Prime): the
                // Mars mirror shares its Terran twin's base height,
                // like the Vossk/Void mirrors.
                case TownId.MarsDusthaven: return 12f;
                case TownId.MarsIronFlats: return 18f;
                case TownId.MarsRustport: return 8f;
                case TownId.MarsOilRig: return 6f;
                case TownId.MarsSkyStation: return 200f;
                case TownId.MarsWaterStation: return -1000f;
                case TownId.MarsWaterStationNorth: return -1000f;
                case TownId.MarsWaterStationEast: return -1000f;
                case TownId.MarsWaterStationWest: return -1000f;
                case TownId.MarsDeepStationNorth: return -150f;
                case TownId.MarsDeepStationEast: return -3000f;
                case TownId.MarsDeepStationWest: return -8000f;
                case TownId.MarsDeepStationSouth: return -15000f;
                case TownId.MarsDeepStationAbyss: return -25000f;
                case TownId.MarsTimberfall: return -7f;
                case TownId.MarsGoldfield: return -1f;
                case TownId.MarsCanopy: return -1f;
                case TownId.MarsFrostholm: return 12f;
                case TownId.MarsStonepeak: return 38f;
                case TownId.MarsMineCentral: return -500f;
                case TownId.MarsMineWestDrift: return -500f;
                case TownId.MarsMineEastDrift: return -500f;
                // 2026-12-08 (build #257): the Nivelian towns share
                // their Terran twin's base height, like the
                // Vossk/Void/Mars mirrors.
                case TownId.NivelianNehebru: return 12f;
                case TownId.NivelianKatashan: return 18f;
                case TownId.NivelianVelar: return 8f;
                case TownId.NivelianOilRig: return 6f;
                case TownId.NivelianSkyStation: return 200f;
                case TownId.NivelianWaterStation: return -1000f;
                case TownId.NivelianWaterStationNorth: return -1000f;
                case TownId.NivelianWaterStationEast: return -1000f;
                case TownId.NivelianWaterStationWest: return -1000f;
                case TownId.NivelianDeepStationNorth: return -150f;
                case TownId.NivelianDeepStationEast: return -3000f;
                case TownId.NivelianDeepStationWest: return -8000f;
                case TownId.NivelianDeepStationSouth: return -15000f;
                case TownId.NivelianDeepStationAbyss: return -25000f;
                case TownId.NivelianSylvara: return -7f;
                case TownId.NivelianAzzurra: return -1f;
                case TownId.NivelianCaelum: return -1f;
                case TownId.NivelianNivara: return 12f;
                case TownId.NivelianThalassa: return 38f;
                case TownId.NivelianMineCentral: return -500f;
                case TownId.NivelianMineWestDrift: return -500f;
                case TownId.NivelianMineEastDrift: return -500f;
                // 2026-12-08 (build #306): the six #253
                // stations — the Terran depths.
                case TownId.NivelianWaterStationFarNorth: return -500f;
                case TownId.NivelianDeepStationNorthEast: return -1500f;
                case TownId.NivelianDeepStationNorthWest: return -3000f;
                case TownId.NivelianDeepStationSouthEast: return -8000f;
                case TownId.NivelianDeepStationSouthWest: return -15000f;
                case TownId.NivelianDeepStationFarSouth: return -25000f;
                // 2026-12-08 (build #257): the Midorian towns,
                // same pattern.
                case TownId.MidorianVarHastra: return 12f;
                case TownId.MidorianSaoNoma: return 18f;
                case TownId.MidorianAurum: return 8f;
                case TownId.MidorianOilRig: return 6f;
                case TownId.MidorianSkyStation: return 200f;
                case TownId.MidorianWaterStation: return -1000f;
                case TownId.MidorianWaterStationNorth: return -1000f;
                case TownId.MidorianWaterStationEast: return -1000f;
                case TownId.MidorianWaterStationWest: return -1000f;
                case TownId.MidorianDeepStationNorth: return -150f;
                case TownId.MidorianDeepStationEast: return -3000f;
                case TownId.MidorianDeepStationWest: return -8000f;
                case TownId.MidorianDeepStationSouth: return -15000f;
                case TownId.MidorianDeepStationAbyss: return -25000f;
                case TownId.MidorianSolara: return -7f;
                case TownId.MidorianHelios: return -1f;
                case TownId.MidorianCitrine: return -1f;
                case TownId.MidorianTopaz: return 12f;
                case TownId.MidorianSaffron: return 38f;
                case TownId.MidorianMineCentral: return -500f;
                case TownId.MidorianMineWestDrift: return -500f;
                case TownId.MidorianMineEastDrift: return -500f;
                // 2026-12-08 (build #306): the six #253
                // stations — the Terran depths.
                case TownId.MidorianWaterStationFarNorth: return -500f;
                case TownId.MidorianDeepStationNorthEast: return -1500f;
                case TownId.MidorianDeepStationNorthWest: return -3000f;
                case TownId.MidorianDeepStationSouthEast: return -8000f;
                case TownId.MidorianDeepStationSouthWest: return -15000f;
                case TownId.MidorianDeepStationFarSouth: return -25000f;
                // 2026-12-08 (build #257): the Pirate towns — the
                // first 8 share their Terran twin's base height;
                // the other 8 use their extra position's Y.
                case TownId.PirateJackSparrow: return 12f;
                case TownId.PirateDaveyJones: return 18f;
                case TownId.PirateOneEyedWillie: return 8f;
                case TownId.PirateCaptainHook: return -7f;
                case TownId.PirateBlackbeard: return -1f;
                case TownId.PirateCaptainKidd: return -1f;
                case TownId.PirateAnneBonny: return 12f;
                case TownId.PirateHenryMorgan: return 38f;
                case TownId.PirateLongJohnSilver: return -7f;
                case TownId.PirateCaptainFlint: return -1f;
                case TownId.PirateHectorBarbossa: return -7f;
                case TownId.PirateDreadPirateRoberts: return -1f;
                case TownId.PirateCalicoJack: return 12f;
                case TownId.PirateBartholomewRoberts: return 12f;
                case TownId.PirateMaryRead: return -7f;
                case TownId.PirateEdwardLow: return -1f;
                case TownId.PirateOilRig: return 6f;
                case TownId.PirateSkyStation: return 200f;
                case TownId.PirateWaterStation: return -1000f;
                case TownId.PirateWaterStationNorth: return -1000f;
                case TownId.PirateWaterStationEast: return -1000f;
                case TownId.PirateWaterStationWest: return -1000f;
                case TownId.PirateDeepStationNorth: return -150f;
                case TownId.PirateDeepStationEast: return -3000f;
                case TownId.PirateDeepStationWest: return -8000f;
                case TownId.PirateDeepStationSouth: return -15000f;
                case TownId.PirateDeepStationAbyss: return -25000f;
                case TownId.PirateMineCentral: return -500f;
                case TownId.PirateMineWestDrift: return -500f;
                case TownId.PirateMineEastDrift: return -500f;
                // 2026-12-08 (build #306): the six #253
                // stations — the Terran depths.
                case TownId.PirateWaterStationFarNorth: return -500f;
                case TownId.PirateDeepStationNorthEast: return -1500f;
                case TownId.PirateDeepStationNorthWest: return -3000f;
                case TownId.PirateDeepStationSouthEast: return -8000f;
                case TownId.PirateDeepStationSouthWest: return -15000f;
                case TownId.PirateDeepStationFarSouth: return -25000f;
                // 2026-12-08 (build #260): the Octopod towns
                // share their Terran twin's base height, like the
                // Vossk/Void/Mars mirrors.
                case TownId.OctopodJinetali: return 12f;
                case TownId.OctopodOctavia: return 18f;
                case TownId.OctopodInkara: return 8f;
                case TownId.OctopodOilRig: return 6f;
                case TownId.OctopodSkyStation: return 200f;
                case TownId.OctopodWaterStation: return -1000f;
                case TownId.OctopodWaterStationNorth: return -1000f;
                case TownId.OctopodWaterStationEast: return -1000f;
                case TownId.OctopodWaterStationWest: return -1000f;
                case TownId.OctopodDeepStationNorth: return -150f;
                case TownId.OctopodDeepStationEast: return -3000f;
                case TownId.OctopodDeepStationWest: return -8000f;
                case TownId.OctopodDeepStationSouth: return -15000f;
                case TownId.OctopodDeepStationAbyss: return -25000f;
                case TownId.OctopodTentara: return -7f;
                case TownId.OctopodCephala: return -1f;
                case TownId.OctopodKrakara: return -1f;
                case TownId.OctopodNautila: return 12f;
                case TownId.OctopodAbyssa: return 38f;
                case TownId.OctopodMineCentral: return -500f;
                case TownId.OctopodMineWestDrift: return -500f;
                case TownId.OctopodMineEastDrift: return -500f;
                // 2026-12-08 (build #306): the six #253
                // stations — the Terran depths.
                case TownId.OctopodWaterStationFarNorth: return -500f;
                case TownId.OctopodDeepStationNorthEast: return -1500f;
                case TownId.OctopodDeepStationNorthWest: return -3000f;
                case TownId.OctopodDeepStationSouthEast: return -8000f;
                case TownId.OctopodDeepStationSouthWest: return -15000f;
                case TownId.OctopodDeepStationFarSouth: return -25000f;
                // 2026-12-08 (build #260): the Grey towns,
                // same pattern.
                case TownId.GreyTorus: return 12f;
                case TownId.GreyKhador: return 18f;
                case TownId.GreyFeknor: return 8f;
                case TownId.GreyOilRig: return 6f;
                case TownId.GreySkyStation: return 200f;
                case TownId.GreyWaterStation: return -1000f;
                case TownId.GreyWaterStationNorth: return -1000f;
                case TownId.GreyWaterStationEast: return -1000f;
                case TownId.GreyWaterStationWest: return -1000f;
                case TownId.GreyDeepStationNorth: return -150f;
                case TownId.GreyDeepStationEast: return -3000f;
                case TownId.GreyDeepStationWest: return -8000f;
                case TownId.GreyDeepStationSouth: return -15000f;
                case TownId.GreyDeepStationAbyss: return -25000f;
                case TownId.GreyNetor: return -7f;
                case TownId.GreyZeta: return -1f;
                case TownId.GreyRoswell: return -1f;
                case TownId.GreyGreya: return 12f;
                case TownId.GreySaucer: return 38f;
                case TownId.GreyMineCentral: return -500f;
                case TownId.GreyMineWestDrift: return -500f;
                case TownId.GreyMineEastDrift: return -500f;
                // 2026-12-08 (build #306): the six #253
                // stations — the Terran depths.
                case TownId.GreyWaterStationFarNorth: return -500f;
                case TownId.GreyDeepStationNorthEast: return -1500f;
                case TownId.GreyDeepStationNorthWest: return -3000f;
                case TownId.GreyDeepStationSouthEast: return -8000f;
                case TownId.GreyDeepStationSouthWest: return -15000f;
                case TownId.GreyDeepStationFarSouth: return -25000f;
                // 2026-12-08 (build #260): the Bobolian towns,
                // same pattern.
                case TownId.BobolianZoboon: return 12f;
                case TownId.BobolianJakk: return 18f;
                case TownId.BobolianUmnar: return 8f;
                case TownId.BobolianOilRig: return 6f;
                case TownId.BobolianSkyStation: return 200f;
                case TownId.BobolianWaterStation: return -1000f;
                case TownId.BobolianWaterStationNorth: return -1000f;
                case TownId.BobolianWaterStationEast: return -1000f;
                case TownId.BobolianWaterStationWest: return -1000f;
                case TownId.BobolianDeepStationNorth: return -150f;
                case TownId.BobolianDeepStationEast: return -3000f;
                case TownId.BobolianDeepStationWest: return -8000f;
                case TownId.BobolianDeepStationSouth: return -15000f;
                case TownId.BobolianDeepStationAbyss: return -25000f;
                case TownId.BobolianBobolia: return -7f;
                case TownId.BobolianTrada: return -1f;
                case TownId.BobolianBazaar: return -1f;
                case TownId.BobolianGrumpa: return 12f;
                case TownId.BobolianMercha: return 38f;
                case TownId.BobolianMineCentral: return -500f;
                case TownId.BobolianMineWestDrift: return -500f;
                case TownId.BobolianMineEastDrift: return -500f;
                // 2026-12-08 (build #306): the six #253
                // stations — the Terran depths.
                case TownId.BobolianWaterStationFarNorth: return -500f;
                case TownId.BobolianDeepStationNorthEast: return -1500f;
                case TownId.BobolianDeepStationNorthWest: return -3000f;
                case TownId.BobolianDeepStationSouthEast: return -8000f;
                case TownId.BobolianDeepStationSouthWest: return -15000f;
                case TownId.BobolianDeepStationFarSouth: return -25000f;
                // 2026-12-08 (build #260): the Ceti towns,
                // same pattern.
                case TownId.CetiKoiss: return 12f;
                case TownId.CetiHydra: return 18f;
                case TownId.CetiWhala: return 8f;
                case TownId.CetiOilRig: return 6f;
                case TownId.CetiSkyStation: return 200f;
                case TownId.CetiWaterStation: return -1000f;
                case TownId.CetiWaterStationNorth: return -1000f;
                case TownId.CetiWaterStationEast: return -1000f;
                case TownId.CetiWaterStationWest: return -1000f;
                case TownId.CetiDeepStationNorth: return -150f;
                case TownId.CetiDeepStationEast: return -3000f;
                case TownId.CetiDeepStationWest: return -8000f;
                case TownId.CetiDeepStationSouth: return -15000f;
                case TownId.CetiDeepStationAbyss: return -25000f;
                case TownId.CetiCetia: return -7f;
                case TownId.CetiCoral: return -1f;
                case TownId.CetiPearl: return -1f;
                case TownId.CetiTidea: return 12f;
                case TownId.CetiMarina: return 38f;
                case TownId.CetiMineCentral: return -500f;
                case TownId.CetiMineWestDrift: return -500f;
                case TownId.CetiMineEastDrift: return -500f;
                // 2026-12-08 (build #306): the six #253
                // stations — the Terran depths.
                case TownId.CetiWaterStationFarNorth: return -500f;
                case TownId.CetiDeepStationNorthEast: return -1500f;
                case TownId.CetiDeepStationNorthWest: return -3000f;
                case TownId.CetiDeepStationSouthEast: return -8000f;
                case TownId.CetiDeepStationSouthWest: return -15000f;
                case TownId.CetiDeepStationFarSouth: return -25000f;
                // 2026-12-08 (build #260): the Leonid towns,
                // same pattern.
                case TownId.LeonidLion: return 12f;
                case TownId.LeonidTiger: return 18f;
                case TownId.LeonidLeopard: return 8f;
                case TownId.LeonidOilRig: return 6f;
                case TownId.LeonidSkyStation: return 200f;
                case TownId.LeonidWaterStation: return -1000f;
                case TownId.LeonidWaterStationNorth: return -1000f;
                case TownId.LeonidWaterStationEast: return -1000f;
                case TownId.LeonidWaterStationWest: return -1000f;
                case TownId.LeonidDeepStationNorth: return -150f;
                case TownId.LeonidDeepStationEast: return -3000f;
                case TownId.LeonidDeepStationWest: return -8000f;
                case TownId.LeonidDeepStationSouth: return -15000f;
                case TownId.LeonidDeepStationAbyss: return -25000f;
                case TownId.LeonidJaguar: return -7f;
                case TownId.LeonidCheetah: return -1f;
                case TownId.LeonidPanther: return -1f;
                case TownId.LeonidLynx: return 12f;
                case TownId.LeonidPuma: return 38f;
                case TownId.LeonidMineCentral: return -500f;
                case TownId.LeonidMineWestDrift: return -500f;
                case TownId.LeonidMineEastDrift: return -500f;
                // 2026-12-08 (build #306): the six #253
                // stations — the Terran depths.
                case TownId.LeonidWaterStationFarNorth: return -500f;
                case TownId.LeonidDeepStationNorthEast: return -1500f;
                case TownId.LeonidDeepStationNorthWest: return -3000f;
                case TownId.LeonidDeepStationSouthEast: return -8000f;
                case TownId.LeonidDeepStationSouthWest: return -15000f;
                case TownId.LeonidDeepStationFarSouth: return -25000f;
                // 2026-12-08 (build #260): the Occular towns,
                // same pattern.
                case TownId.OccularOcula: return 12f;
                case TownId.OccularIris: return 18f;
                case TownId.OccularPupil: return 8f;
                case TownId.OccularOilRig: return 6f;
                case TownId.OccularSkyStation: return 200f;
                case TownId.OccularWaterStation: return -1000f;
                case TownId.OccularWaterStationNorth: return -1000f;
                case TownId.OccularWaterStationEast: return -1000f;
                case TownId.OccularWaterStationWest: return -1000f;
                case TownId.OccularDeepStationNorth: return -150f;
                case TownId.OccularDeepStationEast: return -3000f;
                case TownId.OccularDeepStationWest: return -8000f;
                case TownId.OccularDeepStationSouth: return -15000f;
                case TownId.OccularDeepStationAbyss: return -25000f;
                case TownId.OccularRetina: return -7f;
                case TownId.OccularOptica: return -1f;
                case TownId.OccularLens: return -1f;
                case TownId.OccularVista: return 12f;
                case TownId.OccularGaze: return 38f;
                case TownId.OccularMineCentral: return -500f;
                case TownId.OccularMineWestDrift: return -500f;
                case TownId.OccularMineEastDrift: return -500f;
                // 2026-12-08 (build #306): the six #253
                // stations — the Terran depths.
                case TownId.OccularWaterStationFarNorth: return -500f;
                case TownId.OccularDeepStationNorthEast: return -1500f;
                case TownId.OccularDeepStationNorthWest: return -3000f;
                case TownId.OccularDeepStationSouthEast: return -8000f;
                case TownId.OccularDeepStationSouthWest: return -15000f;
                case TownId.OccularDeepStationFarSouth: return -25000f;
                // 2026-12-08 (build #260): the OldOnes towns,
                // same pattern.
                case TownId.OldOnesCitadel: return 12f;
                case TownId.OldOnesRelic: return 18f;
                case TownId.OldOnesElder: return 8f;
                case TownId.OldOnesOilRig: return 6f;
                case TownId.OldOnesSkyStation: return 200f;
                case TownId.OldOnesWaterStation: return -1000f;
                case TownId.OldOnesWaterStationNorth: return -1000f;
                case TownId.OldOnesWaterStationEast: return -1000f;
                case TownId.OldOnesWaterStationWest: return -1000f;
                case TownId.OldOnesDeepStationNorth: return -150f;
                case TownId.OldOnesDeepStationEast: return -3000f;
                case TownId.OldOnesDeepStationWest: return -8000f;
                case TownId.OldOnesDeepStationSouth: return -15000f;
                case TownId.OldOnesDeepStationAbyss: return -25000f;
                case TownId.OldOnesMonolith: return -7f;
                case TownId.OldOnesCache: return -1f;
                case TownId.OldOnesPrecursor: return -1f;
                case TownId.OldOnesRuin: return 12f;
                case TownId.OldOnesAncient: return 38f;
                case TownId.OldOnesMineCentral: return -500f;
                case TownId.OldOnesMineWestDrift: return -500f;
                case TownId.OldOnesMineEastDrift: return -500f;
                // 2026-12-08 (build #306): the six #253
                // stations — the Terran depths.
                case TownId.OldOnesWaterStationFarNorth: return -500f;
                case TownId.OldOnesDeepStationNorthEast: return -1500f;
                case TownId.OldOnesDeepStationNorthWest: return -3000f;
                case TownId.OldOnesDeepStationSouthEast: return -8000f;
                case TownId.OldOnesDeepStationSouthWest: return -15000f;
                case TownId.OldOnesDeepStationFarSouth: return -25000f;
                // 2026-12-08 (build #264): the Kaamo towns,
                // same pattern.
                case TownId.KaamoJackpot: return 12f;
                case TownId.KaamoRoulette: return 18f;
                case TownId.KaamoBlackjack: return 8f;
                case TownId.KaamoOilRig: return 6f;
                case TownId.KaamoSkyStation: return 200f;
                case TownId.KaamoWaterStation: return -1000f;
                case TownId.KaamoWaterStationNorth: return -1000f;
                case TownId.KaamoWaterStationEast: return -1000f;
                case TownId.KaamoWaterStationWest: return -1000f;
                case TownId.KaamoDeepStationNorth: return -150f;
                case TownId.KaamoDeepStationEast: return -3000f;
                case TownId.KaamoDeepStationWest: return -8000f;
                case TownId.KaamoDeepStationSouth: return -15000f;
                case TownId.KaamoDeepStationAbyss: return -25000f;
                case TownId.KaamoHighRoller: return -7f;
                case TownId.KaamoMonteCarlo: return -1f;
                case TownId.KaamoNeonRow: return -1f;
                case TownId.KaamoDoubleDown: return 12f;
                case TownId.KaamoSnakeEyes: return 38f;
                case TownId.KaamoMineCentral: return -500f;
                case TownId.KaamoMineWestDrift: return -500f;
                case TownId.KaamoMineEastDrift: return -500f;
                // 2026-12-08 (build #306): the six #253
                // stations — the Terran depths.
                case TownId.KaamoWaterStationFarNorth: return -500f;
                case TownId.KaamoDeepStationNorthEast: return -1500f;
                case TownId.KaamoDeepStationNorthWest: return -3000f;
                case TownId.KaamoDeepStationSouthEast: return -8000f;
                case TownId.KaamoDeepStationSouthWest: return -15000f;
                case TownId.KaamoDeepStationFarSouth: return -25000f;
                // 2026-12-08 (build #266): the Water towns —
                // station depths from design §5.3 (the Y of
                // each station's §5.3 position). The shallow
                // towns (350-357) are inside the bare band
                // [0, 3750] m; the deep stations follow the
                // #253 crush-gear ladder.
                case TownId.WaterAbyss: return -500f;
                case TownId.WaterCoral: return -1000f;
                case TownId.WaterReef: return -1000f;
                case TownId.WaterKelp: return -2000f;
                case TownId.WaterMarina: return -2000f;
                case TownId.WaterLagoon: return -3000f;
                case TownId.WaterAtoll: return -1500f;
                case TownId.WaterNautilus: return -1500f;
                case TownId.WaterBenthic: return -800f;
                case TownId.WaterShoal: return -800f;
                case TownId.WaterTrench: return -5000f;
                case TownId.WaterMariana: return -8000f;
                case TownId.WaterHydro: return -8000f;
                case TownId.WaterPelagic: return -12000f;
                case TownId.WaterHadal: return -12000f;
                case TownId.WaterBrine: return -15000f;
                case TownId.WaterVent: return -20000f;
                case TownId.WaterChasm: return -20000f;
                case TownId.WaterNadir: return -25000f;
                case TownId.WaterMineCentral: return -500f;
                case TownId.WaterMineWestDrift: return -500f;
                case TownId.WaterMineEastDrift: return -500f;
                // 2026-12-09 (build #307): the Vossk2 towns share their Terran twin's base height, like the Vossk mirror.
                case TownId.Vossk2Dusthaven: return 12f;
                case TownId.Vossk2IronFlats: return 18f;
                case TownId.Vossk2Rustport: return 8f;
                case TownId.Vossk2OilRig: return 6f;
                case TownId.Vossk2SkyStation: return 200f;
                case TownId.Vossk2WaterStation: return -1000f;
                case TownId.Vossk2WaterStationNorth: return -1000f;
                case TownId.Vossk2WaterStationEast: return -1000f;
                case TownId.Vossk2WaterStationWest: return -1000f;
                case TownId.Vossk2DeepStationNorth: return -150f;
                case TownId.Vossk2DeepStationEast: return -3000f;
                case TownId.Vossk2DeepStationWest: return -8000f;
                case TownId.Vossk2DeepStationSouth: return -15000f;
                case TownId.Vossk2DeepStationAbyss: return -25000f;
                case TownId.Vossk2Timberfall: return -7f;
                case TownId.Vossk2Goldfield: return -1f;
                case TownId.Vossk2Canopy: return -1f;
                case TownId.Vossk2Frostholm: return 12f;
                case TownId.Vossk2Stonepeak: return 38f;
                case TownId.Vossk2MineCentral: return -500f;
                case TownId.Vossk2MineWestDrift: return -500f;
                case TownId.Vossk2MineEastDrift: return -500f;
                // 2026-12-09 (build #307): the six #253 stations - the Terran depths.
                case TownId.Vossk2WaterStationFarNorth: return -500f;
                case TownId.Vossk2DeepStationNorthEast: return -1500f;
                case TownId.Vossk2DeepStationNorthWest: return -3000f;
                case TownId.Vossk2DeepStationSouthEast: return -8000f;
                case TownId.Vossk2DeepStationSouthWest: return -15000f;
                case TownId.Vossk2DeepStationFarSouth: return -25000f;
                // 2026-12-09 (build #307): the Nivelian2 towns, same pattern.
                case TownId.Nivelian2Nehebru: return 12f;
                case TownId.Nivelian2Katashan: return 18f;
                case TownId.Nivelian2Velar: return 8f;
                case TownId.Nivelian2OilRig: return 6f;
                case TownId.Nivelian2SkyStation: return 200f;
                case TownId.Nivelian2WaterStation: return -1000f;
                case TownId.Nivelian2WaterStationNorth: return -1000f;
                case TownId.Nivelian2WaterStationEast: return -1000f;
                case TownId.Nivelian2WaterStationWest: return -1000f;
                case TownId.Nivelian2DeepStationNorth: return -150f;
                case TownId.Nivelian2DeepStationEast: return -3000f;
                case TownId.Nivelian2DeepStationWest: return -8000f;
                case TownId.Nivelian2DeepStationSouth: return -15000f;
                case TownId.Nivelian2DeepStationAbyss: return -25000f;
                case TownId.Nivelian2Sylvara: return -7f;
                case TownId.Nivelian2Azzurra: return -1f;
                case TownId.Nivelian2Caelum: return -1f;
                case TownId.Nivelian2Nivara: return 12f;
                case TownId.Nivelian2Thalassa: return 38f;
                case TownId.Nivelian2MineCentral: return -500f;
                case TownId.Nivelian2MineWestDrift: return -500f;
                case TownId.Nivelian2MineEastDrift: return -500f;
                // 2026-12-09 (build #307): the six #253 stations - the Terran depths.
                case TownId.Nivelian2WaterStationFarNorth: return -500f;
                case TownId.Nivelian2DeepStationNorthEast: return -1500f;
                case TownId.Nivelian2DeepStationNorthWest: return -3000f;
                case TownId.Nivelian2DeepStationSouthEast: return -8000f;
                case TownId.Nivelian2DeepStationSouthWest: return -15000f;
                case TownId.Nivelian2DeepStationFarSouth: return -25000f;
                // 2026-12-09 (build #307): the Midorian2 towns, same pattern.
                case TownId.Midorian2VarHastra: return 12f;
                case TownId.Midorian2SaoNoma: return 18f;
                case TownId.Midorian2Aurum: return 8f;
                case TownId.Midorian2OilRig: return 6f;
                case TownId.Midorian2SkyStation: return 200f;
                case TownId.Midorian2WaterStation: return -1000f;
                case TownId.Midorian2WaterStationNorth: return -1000f;
                case TownId.Midorian2WaterStationEast: return -1000f;
                case TownId.Midorian2WaterStationWest: return -1000f;
                case TownId.Midorian2DeepStationNorth: return -150f;
                case TownId.Midorian2DeepStationEast: return -3000f;
                case TownId.Midorian2DeepStationWest: return -8000f;
                case TownId.Midorian2DeepStationSouth: return -15000f;
                case TownId.Midorian2DeepStationAbyss: return -25000f;
                case TownId.Midorian2Solara: return -7f;
                case TownId.Midorian2Helios: return -1f;
                case TownId.Midorian2Citrine: return -1f;
                case TownId.Midorian2Topaz: return 12f;
                case TownId.Midorian2Saffron: return 38f;
                case TownId.Midorian2MineCentral: return -500f;
                case TownId.Midorian2MineWestDrift: return -500f;
                case TownId.Midorian2MineEastDrift: return -500f;
                // 2026-12-09 (build #307): the six #253 stations - the Terran depths.
                case TownId.Midorian2WaterStationFarNorth: return -500f;
                case TownId.Midorian2DeepStationNorthEast: return -1500f;
                case TownId.Midorian2DeepStationNorthWest: return -3000f;
                case TownId.Midorian2DeepStationSouthEast: return -8000f;
                case TownId.Midorian2DeepStationSouthWest: return -15000f;
                case TownId.Midorian2DeepStationFarSouth: return -25000f;
                // 2026-12-09 (build #307): the Pirate2 towns - the first 8 share their Terran twin's base height; the other 8 use their extra position's Y, like the Pirate source.
                case TownId.Pirate2JackSparrow: return 12f;
                case TownId.Pirate2DaveyJones: return 18f;
                case TownId.Pirate2OneEyedWillie: return 8f;
                case TownId.Pirate2CaptainHook: return -7f;
                case TownId.Pirate2Blackbeard: return -1f;
                case TownId.Pirate2CaptainKidd: return -1f;
                case TownId.Pirate2AnneBonny: return 12f;
                case TownId.Pirate2HenryMorgan: return 38f;
                case TownId.Pirate2LongJohnSilver: return -7f;
                case TownId.Pirate2CaptainFlint: return -1f;
                case TownId.Pirate2HectorBarbossa: return -7f;
                case TownId.Pirate2DreadPirateRoberts: return -1f;
                case TownId.Pirate2CalicoJack: return 12f;
                case TownId.Pirate2BartholomewRoberts: return 12f;
                case TownId.Pirate2MaryRead: return -7f;
                case TownId.Pirate2EdwardLow: return -1f;
                case TownId.Pirate2OilRig: return 6f;
                case TownId.Pirate2SkyStation: return 200f;
                case TownId.Pirate2WaterStation: return -1000f;
                case TownId.Pirate2WaterStationNorth: return -1000f;
                case TownId.Pirate2WaterStationEast: return -1000f;
                case TownId.Pirate2WaterStationWest: return -1000f;
                case TownId.Pirate2DeepStationNorth: return -150f;
                case TownId.Pirate2DeepStationEast: return -3000f;
                case TownId.Pirate2DeepStationWest: return -8000f;
                case TownId.Pirate2DeepStationSouth: return -15000f;
                case TownId.Pirate2DeepStationAbyss: return -25000f;
                case TownId.Pirate2MineCentral: return -500f;
                case TownId.Pirate2MineWestDrift: return -500f;
                case TownId.Pirate2MineEastDrift: return -500f;
                // 2026-12-09 (build #307): the six #253 stations - the Terran depths.
                case TownId.Pirate2WaterStationFarNorth: return -500f;
                case TownId.Pirate2DeepStationNorthEast: return -1500f;
                case TownId.Pirate2DeepStationNorthWest: return -3000f;
                case TownId.Pirate2DeepStationSouthEast: return -8000f;
                case TownId.Pirate2DeepStationSouthWest: return -15000f;
                case TownId.Pirate2DeepStationFarSouth: return -25000f;
                // 2026-12-09 (build #307 - Water oil rigs): deck
                // +6, like the other worlds' rigs.
                case TownId.WaterOilRig: return 6f;
                case TownId.WaterOilRigNorth: return 6f;
                case TownId.WaterOilRigEast: return 6f;
                case TownId.WaterOilRigWest: return 6f;
                case TownId.WaterOilRigFarNorth: return 6f;
                // 2026-12-12 (build #377 — Sol planet worlds): the Mercury towns share their Terran twin's base height, like the Vossk mirror.
                case TownId.MercuryCaloris: return 12f;
                case TownId.MercuryHermes: return 18f;
                case TownId.MercuryCinder: return 8f;
                case TownId.MercuryOilRig: return 6f;
                case TownId.MercurySkyStation: return 200f;
                case TownId.MercuryWaterStation: return -1000f;
                case TownId.MercuryWaterStationNorth: return -1000f;
                case TownId.MercuryWaterStationEast: return -1000f;
                case TownId.MercuryWaterStationWest: return -1000f;
                case TownId.MercuryDeepStationNorth: return -150f;
                case TownId.MercuryDeepStationEast: return -3000f;
                case TownId.MercuryDeepStationWest: return -8000f;
                case TownId.MercuryDeepStationSouth: return -15000f;
                case TownId.MercuryDeepStationAbyss: return -25000f;
                case TownId.MercuryScorch: return -7f;
                case TownId.MercuryTwilight: return -1f;
                case TownId.MercuryUmbra: return -1f;
                case TownId.MercuryPerihelion: return 12f;
                case TownId.MercurySwift: return 38f;
                case TownId.MercuryMineCentral: return -500f;
                case TownId.MercuryMineWestDrift: return -500f;
                case TownId.MercuryMineEastDrift: return -500f;
                case TownId.MercuryWaterStationFarNorth: return -500f;
                case TownId.MercuryDeepStationNorthEast: return -1500f;
                case TownId.MercuryDeepStationNorthWest: return -3000f;
                case TownId.MercuryDeepStationSouthEast: return -8000f;
                case TownId.MercuryDeepStationSouthWest: return -15000f;
                case TownId.MercuryDeepStationFarSouth: return -25000f;
                // 2026-12-12 (build #377 — Sol planet worlds): the Venus towns share their Terran twin's base height, like the Vossk mirror.
                case TownId.VenusAphrodite: return 12f;
                case TownId.VenusIshtar: return 18f;
                case TownId.VenusVeil: return 8f;
                case TownId.VenusOilRig: return 6f;
                case TownId.VenusSkyStation: return 200f;
                case TownId.VenusWaterStation: return -1000f;
                case TownId.VenusWaterStationNorth: return -1000f;
                case TownId.VenusWaterStationEast: return -1000f;
                case TownId.VenusWaterStationWest: return -1000f;
                case TownId.VenusDeepStationNorth: return -150f;
                case TownId.VenusDeepStationEast: return -3000f;
                case TownId.VenusDeepStationWest: return -8000f;
                case TownId.VenusDeepStationSouth: return -15000f;
                case TownId.VenusDeepStationAbyss: return -25000f;
                case TownId.VenusAcidia: return -7f;
                case TownId.VenusHesperus: return -1f;
                case TownId.VenusPhosphor: return -1f;
                case TownId.VenusSulphur: return 12f;
                case TownId.VenusCythera: return 38f;
                case TownId.VenusMineCentral: return -500f;
                case TownId.VenusMineWestDrift: return -500f;
                case TownId.VenusMineEastDrift: return -500f;
                case TownId.VenusWaterStationFarNorth: return -500f;
                case TownId.VenusDeepStationNorthEast: return -1500f;
                case TownId.VenusDeepStationNorthWest: return -3000f;
                case TownId.VenusDeepStationSouthEast: return -8000f;
                case TownId.VenusDeepStationSouthWest: return -15000f;
                case TownId.VenusDeepStationFarSouth: return -25000f;
                // 2026-12-12 (build #377 — Sol planet worlds): the Jupiter towns share their Terran twin's base height, like the Vossk mirror.
                case TownId.JupiterIo: return 12f;
                case TownId.JupiterEuropa: return 18f;
                case TownId.JupiterGanymede: return 8f;
                case TownId.JupiterOilRig: return 6f;
                case TownId.JupiterSkyStation: return 200f;
                case TownId.JupiterWaterStation: return -1000f;
                case TownId.JupiterWaterStationNorth: return -1000f;
                case TownId.JupiterWaterStationEast: return -1000f;
                case TownId.JupiterWaterStationWest: return -1000f;
                case TownId.JupiterDeepStationNorth: return -150f;
                case TownId.JupiterDeepStationEast: return -3000f;
                case TownId.JupiterDeepStationWest: return -8000f;
                case TownId.JupiterDeepStationSouth: return -15000f;
                case TownId.JupiterDeepStationAbyss: return -25000f;
                case TownId.JupiterCallisto: return -7f;
                case TownId.JupiterAmalthea: return -1f;
                case TownId.JupiterHimalia: return -1f;
                case TownId.JupiterElara: return 12f;
                case TownId.JupiterPasiphae: return 38f;
                case TownId.JupiterMineCentral: return -500f;
                case TownId.JupiterMineWestDrift: return -500f;
                case TownId.JupiterMineEastDrift: return -500f;
                case TownId.JupiterWaterStationFarNorth: return -500f;
                case TownId.JupiterDeepStationNorthEast: return -1500f;
                case TownId.JupiterDeepStationNorthWest: return -3000f;
                case TownId.JupiterDeepStationSouthEast: return -8000f;
                case TownId.JupiterDeepStationSouthWest: return -15000f;
                case TownId.JupiterDeepStationFarSouth: return -25000f;
                // 2026-12-12 (build #377 — Sol planet worlds): the Saturn towns share their Terran twin's base height, like the Vossk mirror.
                case TownId.SaturnTitan: return 12f;
                case TownId.SaturnEnceladus: return 18f;
                case TownId.SaturnRhea: return 8f;
                case TownId.SaturnOilRig: return 6f;
                case TownId.SaturnSkyStation: return 200f;
                case TownId.SaturnWaterStation: return -1000f;
                case TownId.SaturnWaterStationNorth: return -1000f;
                case TownId.SaturnWaterStationEast: return -1000f;
                case TownId.SaturnWaterStationWest: return -1000f;
                case TownId.SaturnDeepStationNorth: return -150f;
                case TownId.SaturnDeepStationEast: return -3000f;
                case TownId.SaturnDeepStationWest: return -8000f;
                case TownId.SaturnDeepStationSouth: return -15000f;
                case TownId.SaturnDeepStationAbyss: return -25000f;
                case TownId.SaturnIapetus: return -7f;
                case TownId.SaturnDione: return -1f;
                case TownId.SaturnTethys: return -1f;
                case TownId.SaturnMimas: return 12f;
                case TownId.SaturnPhoebe: return 38f;
                case TownId.SaturnMineCentral: return -500f;
                case TownId.SaturnMineWestDrift: return -500f;
                case TownId.SaturnMineEastDrift: return -500f;
                case TownId.SaturnWaterStationFarNorth: return -500f;
                case TownId.SaturnDeepStationNorthEast: return -1500f;
                case TownId.SaturnDeepStationNorthWest: return -3000f;
                case TownId.SaturnDeepStationSouthEast: return -8000f;
                case TownId.SaturnDeepStationSouthWest: return -15000f;
                case TownId.SaturnDeepStationFarSouth: return -25000f;
                // 2026-12-12 (build #377 — Sol planet worlds): the Uranus towns share their Terran twin's base height, like the Vossk mirror.
                case TownId.UranusTitania: return 12f;
                case TownId.UranusOberon: return 18f;
                case TownId.UranusUmbriel: return 8f;
                case TownId.UranusOilRig: return 6f;
                case TownId.UranusSkyStation: return 200f;
                case TownId.UranusWaterStation: return -1000f;
                case TownId.UranusWaterStationNorth: return -1000f;
                case TownId.UranusWaterStationEast: return -1000f;
                case TownId.UranusWaterStationWest: return -1000f;
                case TownId.UranusDeepStationNorth: return -150f;
                case TownId.UranusDeepStationEast: return -3000f;
                case TownId.UranusDeepStationWest: return -8000f;
                case TownId.UranusDeepStationSouth: return -15000f;
                case TownId.UranusDeepStationAbyss: return -25000f;
                case TownId.UranusAriel: return -7f;
                case TownId.UranusMiranda: return -1f;
                case TownId.UranusPuck: return -1f;
                case TownId.UranusPortia: return 12f;
                case TownId.UranusRosalind: return 38f;
                case TownId.UranusMineCentral: return -500f;
                case TownId.UranusMineWestDrift: return -500f;
                case TownId.UranusMineEastDrift: return -500f;
                case TownId.UranusWaterStationFarNorth: return -500f;
                case TownId.UranusDeepStationNorthEast: return -1500f;
                case TownId.UranusDeepStationNorthWest: return -3000f;
                case TownId.UranusDeepStationSouthEast: return -8000f;
                case TownId.UranusDeepStationSouthWest: return -15000f;
                case TownId.UranusDeepStationFarSouth: return -25000f;
                // 2026-12-12 (build #377 — Sol planet worlds): the Neptune towns share their Terran twin's base height, like the Vossk mirror.
                case TownId.NeptuneTriton: return 12f;
                case TownId.NeptuneProteus: return 18f;
                case TownId.NeptuneNereid: return 8f;
                case TownId.NeptuneOilRig: return 6f;
                case TownId.NeptuneSkyStation: return 200f;
                case TownId.NeptuneWaterStation: return -1000f;
                case TownId.NeptuneWaterStationNorth: return -1000f;
                case TownId.NeptuneWaterStationEast: return -1000f;
                case TownId.NeptuneWaterStationWest: return -1000f;
                case TownId.NeptuneDeepStationNorth: return -150f;
                case TownId.NeptuneDeepStationEast: return -3000f;
                case TownId.NeptuneDeepStationWest: return -8000f;
                case TownId.NeptuneDeepStationSouth: return -15000f;
                case TownId.NeptuneDeepStationAbyss: return -25000f;
                case TownId.NeptuneLarissa: return -7f;
                case TownId.NeptuneDespina: return -1f;
                case TownId.NeptuneGalatea: return -1f;
                case TownId.NeptuneNaiad: return 12f;
                case TownId.NeptuneSao: return 38f;
                case TownId.NeptuneMineCentral: return -500f;
                case TownId.NeptuneMineWestDrift: return -500f;
                case TownId.NeptuneMineEastDrift: return -500f;
                case TownId.NeptuneWaterStationFarNorth: return -500f;
                case TownId.NeptuneDeepStationNorthEast: return -1500f;
                case TownId.NeptuneDeepStationNorthWest: return -3000f;
                case TownId.NeptuneDeepStationSouthEast: return -8000f;
                case TownId.NeptuneDeepStationSouthWest: return -15000f;
                case TownId.NeptuneDeepStationFarSouth: return -25000f;
                // 2026-12-12 (build #377 — Sol planet worlds): the Pluto towns share their Terran twin's base height, like the Vossk mirror.
                case TownId.PlutoCharon: return 12f;
                case TownId.PlutoStyx: return 18f;
                case TownId.PlutoNix: return 8f;
                case TownId.PlutoOilRig: return 6f;
                case TownId.PlutoSkyStation: return 200f;
                case TownId.PlutoWaterStation: return -1000f;
                case TownId.PlutoWaterStationNorth: return -1000f;
                case TownId.PlutoWaterStationEast: return -1000f;
                case TownId.PlutoWaterStationWest: return -1000f;
                case TownId.PlutoDeepStationNorth: return -150f;
                case TownId.PlutoDeepStationEast: return -3000f;
                case TownId.PlutoDeepStationWest: return -8000f;
                case TownId.PlutoDeepStationSouth: return -15000f;
                case TownId.PlutoDeepStationAbyss: return -25000f;
                case TownId.PlutoKerberos: return -7f;
                case TownId.PlutoHydra: return -1f;
                case TownId.PlutoTombaugh: return -1f;
                case TownId.PlutoHeart: return 12f;
                case TownId.PlutoKuiper: return 38f;
                case TownId.PlutoMineCentral: return -500f;
                case TownId.PlutoMineWestDrift: return -500f;
                case TownId.PlutoMineEastDrift: return -500f;
                case TownId.PlutoWaterStationFarNorth: return -500f;
                case TownId.PlutoDeepStationNorthEast: return -1500f;
                case TownId.PlutoDeepStationNorthWest: return -3000f;
                case TownId.PlutoDeepStationSouthEast: return -8000f;
                case TownId.PlutoDeepStationSouthWest: return -15000f;
                case TownId.PlutoDeepStationFarSouth: return -25000f;
                // 2026-12-12 (build #383 — Earth separate world): the Earth towns share their Terran twin's base height, like the Vossk mirror.
                case TownId.EarthDusthaven: return 12f;
                case TownId.EarthIronFlats: return 18f;
                case TownId.EarthRustport: return 8f;
                case TownId.EarthOilRig: return 6f;
                case TownId.EarthSkyStation: return 200f;
                case TownId.EarthWaterStation: return -1000f;
                case TownId.EarthWaterStationNorth: return -1000f;
                case TownId.EarthWaterStationEast: return -1000f;
                case TownId.EarthWaterStationWest: return -1000f;
                case TownId.EarthDeepStationNorth: return -150f;
                case TownId.EarthDeepStationEast: return -3000f;
                case TownId.EarthDeepStationWest: return -8000f;
                case TownId.EarthDeepStationSouth: return -15000f;
                case TownId.EarthDeepStationAbyss: return -25000f;
                case TownId.EarthTimberfall: return -7f;
                case TownId.EarthGoldfield: return -1f;
                case TownId.EarthCanopy: return -1f;
                case TownId.EarthFrostholm: return 12f;
                case TownId.EarthStonepeak: return 38f;
                case TownId.EarthMineCentral: return -500f;
                case TownId.EarthMineWestDrift: return -500f;
                case TownId.EarthMineEastDrift: return -500f;
                case TownId.EarthWaterStationFarNorth: return -500f;
                case TownId.EarthDeepStationNorthEast: return -1500f;
                case TownId.EarthDeepStationNorthWest: return -3000f;
                case TownId.EarthDeepStationSouthEast: return -8000f;
                case TownId.EarthDeepStationSouthWest: return -15000f;
                case TownId.EarthDeepStationFarSouth: return -25000f;
                default: return 12f;
            }
        }

        // 2026-11-29: deliberately towns only — the rig / sky /
        // water stations are NOT nearest-town candidates. Respawn
        // and CurrentTown stay town-based: dying at a station
        // respawns at the nearest town, as before.
        // 2026-11-30: extended to all 8 towns so respawn uses the
        // nearest town anywhere, including the five new regions.
        // 2026-12-02 (build 16 world layer): the 8 Vossk mirror
        // towns join the list — a position in the Vossk world finds
        // its own nearest town. Terran positions are unchanged
        // (the Vossk towns are 20 km away, far outside the 200 m
        // CurrentTown radius and any respawn distance).
        public static TownId NearestTown(Vector3 pos)
        {
            WorldId posWorld = WorldForX(pos.x);
            if (IsDuneWorld(posWorld))
            {
                TownId[] gt = GroundTownsFor(posWorld);
                TownId dbest = gt[0];
                float dbestDist = SqrDistance2D(pos, TownPos(gt[0]));
                for (int i = 1; i < gt.Length; i++)
                {
                    float dd = SqrDistance2D(pos, TownPos(gt[i]));
                    if (dd < dbestDist) { dbestDist = dd; dbest = gt[i]; }
                }
                return dbest;
            }
            TownId best = TownId.Dusthaven;
            float bestDist = SqrDistance2D(pos, DusthavenPos);
            TownId[] towns = new TownId[]
            {
                TownId.IronFlats, TownId.Rustport,
                TownId.Timberfall, TownId.Goldfield, TownId.Canopy,
                TownId.Frostholm, TownId.Stonepeak,
                TownId.VosskDusthaven, TownId.VosskIronFlats, TownId.VosskRustport,
                TownId.VosskTimberfall, TownId.VosskGoldfield, TownId.VosskCanopy,
                TownId.VosskFrostholm, TownId.VosskStonepeak,
                TownId.VoidDusthaven, TownId.VoidIronFlats, TownId.VoidRustport,
                TownId.VoidTimberfall, TownId.VoidGoldfield, TownId.VoidCanopy,
                TownId.VoidFrostholm, TownId.VoidStonepeak,
                TownId.MarsDusthaven, TownId.MarsIronFlats, TownId.MarsRustport,
                TownId.MarsTimberfall, TownId.MarsGoldfield, TownId.MarsCanopy,
                TownId.MarsFrostholm, TownId.MarsStonepeak,
                // 2026-12-08 (build #257): the Nivelian/Midorian
                // ground towns (8 each) and the Pirate ground towns
                // (16) join the list — a position in a new world
                // finds its own nearest town.
                TownId.NivelianNehebru, TownId.NivelianKatashan, TownId.NivelianVelar,
                TownId.NivelianSylvara, TownId.NivelianAzzurra, TownId.NivelianCaelum,
                TownId.NivelianNivara, TownId.NivelianThalassa,
                TownId.MidorianVarHastra, TownId.MidorianSaoNoma, TownId.MidorianAurum,
                TownId.MidorianSolara, TownId.MidorianHelios, TownId.MidorianCitrine,
                TownId.MidorianTopaz, TownId.MidorianSaffron,
                TownId.PirateJackSparrow, TownId.PirateDaveyJones, TownId.PirateOneEyedWillie,
                TownId.PirateCaptainHook, TownId.PirateBlackbeard, TownId.PirateCaptainKidd,
                TownId.PirateAnneBonny, TownId.PirateHenryMorgan, TownId.PirateLongJohnSilver,
                TownId.PirateCaptainFlint, TownId.PirateHectorBarbossa, TownId.PirateDreadPirateRoberts,
                TownId.PirateCalicoJack, TownId.PirateBartholomewRoberts, TownId.PirateMaryRead,
                TownId.PirateEdwardLow,
                // 2026-12-08 (build #260): the seven new worlds'
                // ground towns (8 each) join the list - a position
                // in a new world finds its own nearest town.
                TownId.OctopodJinetali, TownId.OctopodOctavia, TownId.OctopodInkara,
                TownId.OctopodTentara, TownId.OctopodCephala, TownId.OctopodKrakara,
                TownId.OctopodNautila, TownId.OctopodAbyssa,
                TownId.GreyTorus, TownId.GreyKhador, TownId.GreyFeknor,
                TownId.GreyNetor, TownId.GreyZeta, TownId.GreyRoswell,
                TownId.GreyGreya, TownId.GreySaucer,
                TownId.BobolianZoboon, TownId.BobolianJakk, TownId.BobolianUmnar,
                TownId.BobolianBobolia, TownId.BobolianTrada, TownId.BobolianBazaar,
                TownId.BobolianGrumpa, TownId.BobolianMercha,
                TownId.CetiKoiss, TownId.CetiHydra, TownId.CetiWhala,
                TownId.CetiCetia, TownId.CetiCoral, TownId.CetiPearl,
                TownId.CetiTidea, TownId.CetiMarina,
                TownId.LeonidLion, TownId.LeonidTiger, TownId.LeonidLeopard,
                TownId.LeonidJaguar, TownId.LeonidCheetah, TownId.LeonidPanther,
                TownId.LeonidLynx, TownId.LeonidPuma,
                TownId.OccularOcula, TownId.OccularIris, TownId.OccularPupil,
                TownId.OccularRetina, TownId.OccularOptica, TownId.OccularLens,
                TownId.OccularVista, TownId.OccularGaze,
                TownId.OldOnesCitadel, TownId.OldOnesRelic, TownId.OldOnesElder,
                TownId.OldOnesMonolith, TownId.OldOnesCache, TownId.OldOnesPrecursor,
                TownId.OldOnesRuin, TownId.OldOnesAncient,
                // 2026-12-08 (build #264): the Kaamo ground towns
                // (8) join the list - a position in the Kaamo
                // world finds its own nearest town.
                TownId.KaamoJackpot, TownId.KaamoRoulette, TownId.KaamoBlackjack,
                TownId.KaamoHighRoller, TownId.KaamoMonteCarlo, TownId.KaamoNeonRow,
                TownId.KaamoDoubleDown, TownId.KaamoSnakeEyes,
                // 2026-12-08 (build #266): Water has NO ground
                // towns, so its 19 underwater stations join the
                // list instead - a position in the Water World
                // finds its own nearest station (respawn at the
                // nearest station; the stations ARE the towns
                // there). The 3 dormant mine slots do not join.
                TownId.WaterAbyss, TownId.WaterCoral, TownId.WaterReef,
                TownId.WaterKelp, TownId.WaterMarina, TownId.WaterLagoon,
                TownId.WaterAtoll, TownId.WaterNautilus, TownId.WaterBenthic,
                TownId.WaterShoal, TownId.WaterTrench, TownId.WaterMariana,
                TownId.WaterHydro, TownId.WaterPelagic, TownId.WaterHadal,
                TownId.WaterBrine, TownId.WaterVent, TownId.WaterChasm,
                TownId.WaterNadir,
                // 2026-12-09 (build #307): the Vossk2 ground towns (8) join the list - a position in the Vossk2 world finds its own nearest town.
                TownId.Vossk2Dusthaven, TownId.Vossk2IronFlats, TownId.Vossk2Rustport,
                TownId.Vossk2Timberfall, TownId.Vossk2Goldfield, TownId.Vossk2Canopy,
                TownId.Vossk2Frostholm, TownId.Vossk2Stonepeak,
                // 2026-12-09 (build #307): the Nivelian2 ground towns (8) join the list.
                TownId.Nivelian2Nehebru, TownId.Nivelian2Katashan, TownId.Nivelian2Velar,
                TownId.Nivelian2Sylvara, TownId.Nivelian2Azzurra, TownId.Nivelian2Caelum,
                TownId.Nivelian2Nivara, TownId.Nivelian2Thalassa,
                // 2026-12-09 (build #307): the Midorian2 ground towns (8) join the list.
                TownId.Midorian2VarHastra, TownId.Midorian2SaoNoma, TownId.Midorian2Aurum,
                TownId.Midorian2Solara, TownId.Midorian2Helios, TownId.Midorian2Citrine,
                TownId.Midorian2Topaz, TownId.Midorian2Saffron,
                // 2026-12-09 (build #307): the Pirate2 ground towns (16) join the list.
                TownId.Pirate2JackSparrow, TownId.Pirate2DaveyJones, TownId.Pirate2OneEyedWillie,
                TownId.Pirate2CaptainHook, TownId.Pirate2Blackbeard, TownId.Pirate2CaptainKidd,
                TownId.Pirate2AnneBonny, TownId.Pirate2HenryMorgan, TownId.Pirate2LongJohnSilver,
                TownId.Pirate2CaptainFlint, TownId.Pirate2HectorBarbossa, TownId.Pirate2DreadPirateRoberts,
                TownId.Pirate2CalicoJack, TownId.Pirate2BartholomewRoberts, TownId.Pirate2MaryRead,
                TownId.Pirate2EdwardLow,
                // 2026-12-12 (build #377 — Sol planet worlds):
                // the seven Sol planet worlds' ground towns
                // (8 each) join the list - a position in a Sol
                // planet world finds its own nearest town.
                TownId.MercuryCaloris, TownId.MercuryHermes, TownId.MercuryCinder,
                TownId.MercuryScorch, TownId.MercuryTwilight, TownId.MercuryUmbra,
                TownId.MercuryPerihelion, TownId.MercurySwift,
                TownId.VenusAphrodite, TownId.VenusIshtar, TownId.VenusVeil,
                TownId.VenusAcidia, TownId.VenusHesperus, TownId.VenusPhosphor,
                TownId.VenusSulphur, TownId.VenusCythera,
                TownId.JupiterIo, TownId.JupiterEuropa, TownId.JupiterGanymede,
                TownId.JupiterCallisto, TownId.JupiterAmalthea, TownId.JupiterHimalia,
                TownId.JupiterElara, TownId.JupiterPasiphae,
                TownId.SaturnTitan, TownId.SaturnEnceladus, TownId.SaturnRhea,
                TownId.SaturnIapetus, TownId.SaturnDione, TownId.SaturnTethys,
                TownId.SaturnMimas, TownId.SaturnPhoebe,
                TownId.UranusTitania, TownId.UranusOberon, TownId.UranusUmbriel,
                TownId.UranusAriel, TownId.UranusMiranda, TownId.UranusPuck,
                TownId.UranusPortia, TownId.UranusRosalind,
                TownId.NeptuneTriton, TownId.NeptuneProteus, TownId.NeptuneNereid,
                TownId.NeptuneLarissa, TownId.NeptuneDespina, TownId.NeptuneGalatea,
                TownId.NeptuneNaiad, TownId.NeptuneSao,
                TownId.PlutoCharon, TownId.PlutoStyx, TownId.PlutoNix,
                TownId.PlutoKerberos, TownId.PlutoHydra, TownId.PlutoTombaugh,
                TownId.PlutoHeart, TownId.PlutoKuiper,
                // 2026-12-13 (build #383): the Earth ground towns
                // (8) join the list - a position in the Earth
                // world finds its own nearest town.
                TownId.EarthDusthaven, TownId.EarthIronFlats, TownId.EarthRustport,
                TownId.EarthTimberfall, TownId.EarthGoldfield, TownId.EarthCanopy,
                TownId.EarthFrostholm, TownId.EarthStonepeak,
            };
            for (int i = 0; i < towns.Length; i++)
            {
                float d = SqrDistance2D(pos, TownPos(towns[i]));
                if (d < bestDist)
                {
                    bestDist = d;
                    best = towns[i];
                }
            }
            return best;
        }

        private static float SqrDistance2D(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }
    }
}
