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
        Anchorage, Lazuline, NajadenParadise, Icicles, Paragon, NeoVegas, Geminus, PorrosPort, PhoenixStation, Thorn, Rhea, SurveyMain, SSpill, Nova, Transit12, QhufusThirst, Colossus, Cornucopia, Sapphire, MkktBkktClub, IncidentAsh, OrnothOrigin, Orpheus, Shharrt, Rupture }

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
        AnchoragePort, AnchorageLanding, AnchorageDistrict, AnchorageReach, AnchorageHarbor, AnchoragePrime, AnchorageMarket, AnchorageHeights, AnchorageStation01, AnchorageStation02, AnchorageStation03, AnchorageStation04, AnchorageStation05, AnchorageStation06, AnchorageStation07, AnchorageStation08, AnchorageStation09, AnchorageStation10, AnchorageStation11, AnchorageStation12, AnchorageStation13, AnchorageStation14, AnchorageStation15, AnchorageStation16, AnchorageStation17, AnchorageStation18, AnchorageStation19, AnchorageStation20, LazulinePort, LazulineLanding, LazulineDistrict, LazulineReach, LazulineHarbor, LazulinePrime, LazulineMarket, LazulineHeights, LazulineStation01, LazulineStation02, LazulineStation03, LazulineStation04, LazulineStation05, LazulineStation06, LazulineStation07, LazulineStation08, LazulineStation09, LazulineStation10, LazulineStation11, LazulineStation12, LazulineStation13, LazulineStation14, LazulineStation15, LazulineStation16, LazulineStation17, LazulineStation18, LazulineStation19, LazulineStation20, NajadenParadisePort, NajadenParadiseLanding, NajadenParadiseDistrict, NajadenParadiseReach, NajadenParadiseHarbor, NajadenParadisePrime, NajadenParadiseMarket, NajadenParadiseHeights, NajadenParadiseStation01, NajadenParadiseStation02, NajadenParadiseStation03, NajadenParadiseStation04, NajadenParadiseStation05, NajadenParadiseStation06, NajadenParadiseStation07, NajadenParadiseStation08, NajadenParadiseStation09, NajadenParadiseStation10, NajadenParadiseStation11, NajadenParadiseStation12, NajadenParadiseStation13, NajadenParadiseStation14, NajadenParadiseStation15, NajadenParadiseStation16, NajadenParadiseStation17, NajadenParadiseStation18, NajadenParadiseStation19, NajadenParadiseStation20, IciclesPort, IciclesLanding, IciclesDistrict, IciclesReach, IciclesHarbor, IciclesPrime, IciclesMarket, IciclesHeights, IciclesStation01, IciclesStation02, IciclesStation03, IciclesStation04, IciclesStation05, IciclesStation06, IciclesStation07, IciclesStation08, IciclesStation09, IciclesStation10, IciclesStation11, IciclesStation12, IciclesStation13, IciclesStation14, IciclesStation15, IciclesStation16, IciclesStation17, IciclesStation18, IciclesStation19, IciclesStation20, ParagonPort, ParagonLanding, ParagonDistrict, ParagonReach, ParagonHarbor, ParagonPrime, ParagonMarket, ParagonHeights, ParagonStation01, ParagonStation02, ParagonStation03, ParagonStation04, ParagonStation05, ParagonStation06, ParagonStation07, ParagonStation08, ParagonStation09, ParagonStation10, ParagonStation11, ParagonStation12, ParagonStation13, ParagonStation14, ParagonStation15, ParagonStation16, ParagonStation17, ParagonStation18, ParagonStation19, ParagonStation20, NeoVegasPort, NeoVegasLanding, NeoVegasDistrict, NeoVegasReach, NeoVegasHarbor, NeoVegasPrime, NeoVegasMarket, NeoVegasHeights, NeoVegasStation01, NeoVegasStation02, NeoVegasStation03, NeoVegasStation04, NeoVegasStation05, NeoVegasStation06, NeoVegasStation07, NeoVegasStation08, NeoVegasStation09, NeoVegasStation10, NeoVegasStation11, NeoVegasStation12, NeoVegasStation13, NeoVegasStation14, NeoVegasStation15, NeoVegasStation16, NeoVegasStation17, NeoVegasStation18, NeoVegasStation19, NeoVegasStation20, GeminusPort, GeminusLanding, GeminusDistrict, GeminusReach, GeminusHarbor, GeminusPrime, GeminusMarket, GeminusHeights, GeminusStation01, GeminusStation02, GeminusStation03, GeminusStation04, GeminusStation05, GeminusStation06, GeminusStation07, GeminusStation08, GeminusStation09, GeminusStation10, GeminusStation11, GeminusStation12, GeminusStation13, GeminusStation14, GeminusStation15, GeminusStation16, GeminusStation17, GeminusStation18, GeminusStation19, GeminusStation20, PorrosPortPort, PorrosPortLanding, PorrosPortDistrict, PorrosPortReach, PorrosPortHarbor, PorrosPortPrime, PorrosPortMarket, PorrosPortHeights, PorrosPortStation01, PorrosPortStation02, PorrosPortStation03, PorrosPortStation04, PorrosPortStation05, PorrosPortStation06, PorrosPortStation07, PorrosPortStation08, PorrosPortStation09, PorrosPortStation10, PorrosPortStation11, PorrosPortStation12, PorrosPortStation13, PorrosPortStation14, PorrosPortStation15, PorrosPortStation16, PorrosPortStation17, PorrosPortStation18, PorrosPortStation19, PorrosPortStation20, PhoenixStationPort, PhoenixStationLanding, PhoenixStationDistrict, PhoenixStationReach, PhoenixStationHarbor, PhoenixStationPrime, PhoenixStationMarket, PhoenixStationHeights, PhoenixStationStation01, PhoenixStationStation02, PhoenixStationStation03, PhoenixStationStation04, PhoenixStationStation05, PhoenixStationStation06, PhoenixStationStation07, PhoenixStationStation08, PhoenixStationStation09, PhoenixStationStation10, PhoenixStationStation11, PhoenixStationStation12, PhoenixStationStation13, PhoenixStationStation14, PhoenixStationStation15, PhoenixStationStation16, PhoenixStationStation17, PhoenixStationStation18, PhoenixStationStation19, PhoenixStationStation20, ThornPort, ThornLanding, ThornDistrict, ThornReach, ThornHarbor, ThornPrime, ThornMarket, ThornHeights, ThornStation01, ThornStation02, ThornStation03, ThornStation04, ThornStation05, ThornStation06, ThornStation07, ThornStation08, ThornStation09, ThornStation10, ThornStation11, ThornStation12, ThornStation13, ThornStation14, ThornStation15, ThornStation16, ThornStation17, ThornStation18, ThornStation19, ThornStation20, RheaPort, RheaLanding, RheaDistrict, RheaReach, RheaHarbor, RheaPrime, RheaMarket, RheaHeights, RheaStation01, RheaStation02, RheaStation03, RheaStation04, RheaStation05, RheaStation06, RheaStation07, RheaStation08, RheaStation09, RheaStation10, RheaStation11, RheaStation12, RheaStation13, RheaStation14, RheaStation15, RheaStation16, RheaStation17, RheaStation18, RheaStation19, RheaStation20, SurveyMainPort, SurveyMainLanding, SurveyMainDistrict, SurveyMainReach, SurveyMainHarbor, SurveyMainPrime, SurveyMainMarket, SurveyMainHeights, SurveyMainStation01, SurveyMainStation02, SurveyMainStation03, SurveyMainStation04, SurveyMainStation05, SurveyMainStation06, SurveyMainStation07, SurveyMainStation08, SurveyMainStation09, SurveyMainStation10, SurveyMainStation11, SurveyMainStation12, SurveyMainStation13, SurveyMainStation14, SurveyMainStation15, SurveyMainStation16, SurveyMainStation17, SurveyMainStation18, SurveyMainStation19, SurveyMainStation20, SSpillPort, SSpillLanding, SSpillDistrict, SSpillReach, SSpillHarbor, SSpillPrime, SSpillMarket, SSpillHeights, SSpillStation01, SSpillStation02, SSpillStation03, SSpillStation04, SSpillStation05, SSpillStation06, SSpillStation07, SSpillStation08, SSpillStation09, SSpillStation10, SSpillStation11, SSpillStation12, SSpillStation13, SSpillStation14, SSpillStation15, SSpillStation16, SSpillStation17, SSpillStation18, SSpillStation19, SSpillStation20, NovaPort, NovaLanding, NovaDistrict, NovaReach, NovaHarbor, NovaPrime, NovaMarket, NovaHeights, NovaStation01, NovaStation02, NovaStation03, NovaStation04, NovaStation05, NovaStation06, NovaStation07, NovaStation08, NovaStation09, NovaStation10, NovaStation11, NovaStation12, NovaStation13, NovaStation14, NovaStation15, NovaStation16, NovaStation17, NovaStation18, NovaStation19, NovaStation20, Transit12Port, Transit12Landing, Transit12District, Transit12Reach, Transit12Harbor, Transit12Prime, Transit12Market, Transit12Heights, Transit12Station01, Transit12Station02, Transit12Station03, Transit12Station04, Transit12Station05, Transit12Station06, Transit12Station07, Transit12Station08, Transit12Station09, Transit12Station10, Transit12Station11, Transit12Station12, Transit12Station13, Transit12Station14, Transit12Station15, Transit12Station16, Transit12Station17, Transit12Station18, Transit12Station19, Transit12Station20, QhufusThirstPort, QhufusThirstLanding, QhufusThirstDistrict, QhufusThirstReach, QhufusThirstHarbor, QhufusThirstPrime, QhufusThirstMarket, QhufusThirstHeights, QhufusThirstStation01, QhufusThirstStation02, QhufusThirstStation03, QhufusThirstStation04, QhufusThirstStation05, QhufusThirstStation06, QhufusThirstStation07, QhufusThirstStation08, QhufusThirstStation09, QhufusThirstStation10, QhufusThirstStation11, QhufusThirstStation12, QhufusThirstStation13, QhufusThirstStation14, QhufusThirstStation15, QhufusThirstStation16, QhufusThirstStation17, QhufusThirstStation18, QhufusThirstStation19, QhufusThirstStation20, ColossusPort, ColossusLanding, ColossusDistrict, ColossusReach, ColossusHarbor, ColossusPrime, ColossusMarket, ColossusHeights, ColossusStation01, ColossusStation02, ColossusStation03, ColossusStation04, ColossusStation05, ColossusStation06, ColossusStation07, ColossusStation08, ColossusStation09, ColossusStation10, ColossusStation11, ColossusStation12, ColossusStation13, ColossusStation14, ColossusStation15, ColossusStation16, ColossusStation17, ColossusStation18, ColossusStation19, ColossusStation20, CornucopiaPort, CornucopiaLanding, CornucopiaDistrict, CornucopiaReach, CornucopiaHarbor, CornucopiaPrime, CornucopiaMarket, CornucopiaHeights, CornucopiaStation01, CornucopiaStation02, CornucopiaStation03, CornucopiaStation04, CornucopiaStation05, CornucopiaStation06, CornucopiaStation07, CornucopiaStation08, CornucopiaStation09, CornucopiaStation10, CornucopiaStation11, CornucopiaStation12, CornucopiaStation13, CornucopiaStation14, CornucopiaStation15, CornucopiaStation16, CornucopiaStation17, CornucopiaStation18, CornucopiaStation19, CornucopiaStation20, SapphirePort, SapphireLanding, SapphireDistrict, SapphireReach, SapphireHarbor, SapphirePrime, SapphireMarket, SapphireHeights, SapphireStation01, SapphireStation02, SapphireStation03, SapphireStation04, SapphireStation05, SapphireStation06, SapphireStation07, SapphireStation08, SapphireStation09, SapphireStation10, SapphireStation11, SapphireStation12, SapphireStation13, SapphireStation14, SapphireStation15, SapphireStation16, SapphireStation17, SapphireStation18, SapphireStation19, SapphireStation20, MkktBkktClubPort, MkktBkktClubLanding, MkktBkktClubDistrict, MkktBkktClubReach, MkktBkktClubHarbor, MkktBkktClubPrime, MkktBkktClubMarket, MkktBkktClubHeights, MkktBkktClubStation01, MkktBkktClubStation02, MkktBkktClubStation03, MkktBkktClubStation04, MkktBkktClubStation05, MkktBkktClubStation06, MkktBkktClubStation07, MkktBkktClubStation08, MkktBkktClubStation09, MkktBkktClubStation10, MkktBkktClubStation11, MkktBkktClubStation12, MkktBkktClubStation13, MkktBkktClubStation14, MkktBkktClubStation15, MkktBkktClubStation16, MkktBkktClubStation17, MkktBkktClubStation18, MkktBkktClubStation19, MkktBkktClubStation20, IncidentAshPort, IncidentAshLanding, IncidentAshDistrict, IncidentAshReach, IncidentAshHarbor, IncidentAshPrime, IncidentAshMarket, IncidentAshHeights, IncidentAshStation01, IncidentAshStation02, IncidentAshStation03, IncidentAshStation04, IncidentAshStation05, IncidentAshStation06, IncidentAshStation07, IncidentAshStation08, IncidentAshStation09, IncidentAshStation10, IncidentAshStation11, IncidentAshStation12, IncidentAshStation13, IncidentAshStation14, IncidentAshStation15, IncidentAshStation16, IncidentAshStation17, IncidentAshStation18, IncidentAshStation19, IncidentAshStation20, OrnothOriginPort, OrnothOriginLanding, OrnothOriginDistrict, OrnothOriginReach, OrnothOriginHarbor, OrnothOriginPrime, OrnothOriginMarket, OrnothOriginHeights, OrnothOriginStation01, OrnothOriginStation02, OrnothOriginStation03, OrnothOriginStation04, OrnothOriginStation05, OrnothOriginStation06, OrnothOriginStation07, OrnothOriginStation08, OrnothOriginStation09, OrnothOriginStation10, OrnothOriginStation11, OrnothOriginStation12, OrnothOriginStation13, OrnothOriginStation14, OrnothOriginStation15, OrnothOriginStation16, OrnothOriginStation17, OrnothOriginStation18, OrnothOriginStation19, OrnothOriginStation20, OrpheusPort, OrpheusLanding, OrpheusDistrict, OrpheusReach, OrpheusHarbor, OrpheusPrime, OrpheusMarket, OrpheusHeights, OrpheusStation01, OrpheusStation02, OrpheusStation03, OrpheusStation04, OrpheusStation05, OrpheusStation06, OrpheusStation07, OrpheusStation08, OrpheusStation09, OrpheusStation10, OrpheusStation11, OrpheusStation12, OrpheusStation13, OrpheusStation14, OrpheusStation15, OrpheusStation16, OrpheusStation17, OrpheusStation18, OrpheusStation19, OrpheusStation20, ShharrtPort, ShharrtLanding, ShharrtDistrict, ShharrtReach, ShharrtHarbor, ShharrtPrime, ShharrtMarket, ShharrtHeights, ShharrtStation01, ShharrtStation02, ShharrtStation03, ShharrtStation04, ShharrtStation05, ShharrtStation06, ShharrtStation07, ShharrtStation08, ShharrtStation09, ShharrtStation10, ShharrtStation11, ShharrtStation12, ShharrtStation13, ShharrtStation14, ShharrtStation15, ShharrtStation16, ShharrtStation17, ShharrtStation18, ShharrtStation19, ShharrtStation20, RupturePort, RuptureLanding, RuptureDistrict, RuptureReach, RuptureHarbor, RupturePrime, RuptureMarket, RuptureHeights, RuptureStation01, RuptureStation02, RuptureStation03, RuptureStation04, RuptureStation05, RuptureStation06, RuptureStation07, RuptureStation08, RuptureStation09, RuptureStation10, RuptureStation11, RuptureStation12, RuptureStation13, RuptureStation14, RuptureStation15, RuptureStation16, RuptureStation17, RuptureStation18, RuptureStation19, RuptureStation20 }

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
    public enum CommodityId { Scrap, FuelCells, Rations, MedKits, MachineParts, Water, Electronics, Luxuries, DrinkingWater, MedicalSupplies, SpaceWaste, Artefacts, RareAnimals, RarePlants, Drugs, Luxury, PremiumFood, BasicFood, Organs, VosskOrgans, Buskat, CollectibleFigure, DigitalWatch, Towels, Implants, Explosives, Documents, SecureContainer, SecureCabin, Chemicals, Plastics, Nanotech, EnergyCells, Biowaste, RadioactiveGoods, MechanicalSupplies, NobleGas, Microchips, ComDevices, Optics, Hydraulics, AlienRemains, SuteoLiqueur, PanWhiskey, BehenWine, VikkaMoonshine, EanyaTonic, SkloptorrRum, WolfReiserBrandy, AquilaCocktail, BunttaAperitif, WeymirePunch, YmirrSchnaps, UnionDraught, OombakGin, VulpesSoup, MagnetarJuice, MidoDistillate, ProsperoFlip, NeslaBrandy, PescalInartuBrew, AugmentaFizz, KontrrDishwater, NimrrodMuck, Gold, Titanium, Iron, Orichalzine, Pyresium, Sodil, Doxtrite, Cesogen, Perrius, Hypanium, VoidCrystals, GoldenCore, TitaniumCore, IronCore, OrichalzinCore, PyresiumCore, SodilCore, DoxtritCore, CesogenCore, PerriusCore, HypaniumCore, VoidEssence, GreenPlasma, BluePlasma, PurplePlasma, RedPlasma, KmirkkToadMutagen, ChromoPlasma, Novanium, NovaniumCore, Medicine, Gemstones, Nautilus, GulperEel, Jellyfish, Manta, FishSwarm, Anglerfish, Devilfish, Marlin, BoneShark, GoliathShrimp, Colorsquid, LoricateTurtle, ToothWhale, GoldenAlgae, BlueAlgae, BrownAlgae, RedAlgae, GreenAlgae, DeadFish, Hydrogen, Leather, Sushi, Paint, Steak, Phosphor, Collagen, FishTerrine, BioMatter, Clothes, Cosmetics, DaylightLamp, Salt, Solvent, PcrIncubator, Intoxicant, Eclipse, FoldingShovel, NanoMedibots, Oxygen, MetalOres, Minerals, Uranium, Nutrients, MetalParts, NuclearFuel, SpaceSuits, Hardware, Weapons, ShipParts }

    public enum MissionType { Delivery, Bounty, Scan }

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
        LightningMcQueen = 384 }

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
        public const float WorldOffsetX = 20000f;
        public static readonly Vector3 WorldOffset = new Vector3(WorldOffsetX, 0f, 0f);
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
        public const float VoidOffsetX = 40000f;
        public static readonly Vector3 VoidOffset = new Vector3(VoidOffsetX, 0f, 0f);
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
        public const float MarsOffsetX = 60000f;
        public static readonly Vector3 MarsOffset = new Vector3(MarsOffsetX, 0f, 0f);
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
        public const float NivelianOffsetX = 80000f;
        public static readonly Vector3 NivelianOffset = new Vector3(NivelianOffsetX, 0f, 0f);
        public const float MidorianOffsetX = 100000f;
        public static readonly Vector3 MidorianOffset = new Vector3(MidorianOffsetX, 0f, 0f);
        public const float PirateOffsetX = 120000f;
        public static readonly Vector3 PirateOffset = new Vector3(PirateOffsetX, 0f, 0f);
        // 2026-12-08 (build #260, Jesse): seven new home
        // worlds - Octopod +140,000 m, Grey +160,000 m,
        // Bobolian +180,000 m, Ceti +200,000 m, Leonid
        // +220,000 m, Occular +240,000 m, Old Ones +260,000 m
        // - the same +20,000 m step again past Pirate. Every
        // new-world position = Terran position + its offset.
        public const float OctopodOffsetX = 140000f;
        public static readonly Vector3 OctopodOffset = new Vector3(OctopodOffsetX, 0f, 0f);
        public const float GreyOffsetX = 160000f;
        public static readonly Vector3 GreyOffset = new Vector3(GreyOffsetX, 0f, 0f);
        public const float BobolianOffsetX = 180000f;
        public static readonly Vector3 BobolianOffset = new Vector3(BobolianOffsetX, 0f, 0f);
        public const float CetiOffsetX = 200000f;
        public static readonly Vector3 CetiOffset = new Vector3(CetiOffsetX, 0f, 0f);
        public const float LeonidOffsetX = 220000f;
        public static readonly Vector3 LeonidOffset = new Vector3(LeonidOffsetX, 0f, 0f);
        public const float OccularOffsetX = 240000f;
        public static readonly Vector3 OccularOffset = new Vector3(OccularOffsetX, 0f, 0f);
        public const float OldOnesOffsetX = 260000f;
        public static readonly Vector3 OldOnesOffset = new Vector3(OldOnesOffsetX, 0f, 0f);
        // 2026-12-08 (build #264, Jesse): the Kaamo World
        // +280,000 m - the same +20,000 m step again past
        // Old Ones. Every new-world position = Terran
        // position + its offset.
        public const float KaamoOffsetX = 280000f;
        public static readonly Vector3 KaamoOffset = new Vector3(KaamoOffsetX, 0f, 0f);
        // 2026-12-08 (build #266, Jesse): the Water World
        // +300,000 m - the same +20,000 m step again past
        // Kaamo. Every new-world position = Terran
        // position + its offset.
        public const float WaterOffsetX = 300000f;
        public static readonly Vector3 WaterOffset = new Vector3(WaterOffsetX, 0f, 0f);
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
        public const float Vossk2OffsetX = 320000f;
        public static readonly Vector3 Vossk2Offset = new Vector3(Vossk2OffsetX, 0f, 0f);
        public const float Nivelian2OffsetX = 340000f;
        public static readonly Vector3 Nivelian2Offset = new Vector3(Nivelian2OffsetX, 0f, 0f);
        public const float Midorian2OffsetX = 360000f;
        public static readonly Vector3 Midorian2Offset = new Vector3(Midorian2OffsetX, 0f, 0f);
        public const float Pirate2OffsetX = 380000f;
        public static readonly Vector3 Pirate2Offset = new Vector3(Pirate2OffsetX, 0f, 0f);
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
        public const float MercuryOffsetX = 400000f;
        public static readonly Vector3 MercuryOffset = new Vector3(MercuryOffsetX, 0f, 0f);
        public const float VenusOffsetX = 420000f;
        public static readonly Vector3 VenusOffset = new Vector3(VenusOffsetX, 0f, 0f);
        public const float JupiterOffsetX = 440000f;
        public static readonly Vector3 JupiterOffset = new Vector3(JupiterOffsetX, 0f, 0f);
        public const float SaturnOffsetX = 460000f;
        public static readonly Vector3 SaturnOffset = new Vector3(SaturnOffsetX, 0f, 0f);
        public const float UranusOffsetX = 480000f;
        public static readonly Vector3 UranusOffset = new Vector3(UranusOffsetX, 0f, 0f);
        public const float NeptuneOffsetX = 500000f;
        public static readonly Vector3 NeptuneOffset = new Vector3(NeptuneOffsetX, 0f, 0f);
        public const float PlutoOffsetX = 520000f;
        public static readonly Vector3 PlutoOffset = new Vector3(PlutoOffsetX, 0f, 0f);
        // 2026-12-13 (build #383 / v375 — Earth separate world):
        // Earth +540,000 m, the same +20,000 m step again past
        // Pluto. Every Earth position = Terran position + offset.
        public const float EarthOffsetX = 540000f;
        public static readonly Vector3 EarthOffset = new Vector3(EarthOffsetX, 0f, 0f);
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
        public const float DuneFirstOffsetX = 560000f;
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
        public const float Gof2FirstOffsetX = 1040000f;
        public const int NeoxFirstWorld = 186;
        public const int NeoxWorldCount = 25;
        public const int NeoxFirstTown = 5211;
        public const float NeoxFirstOffsetX = 3720000f;
        public const int GenericWorldCount = DuneWorldCount + Gof2WorldCount + NeoxWorldCount;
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
        public static bool IsGenericPlanetWorld(WorldId world)
        {
            return IsDuneWorld(world) || IsGof2World(world) || IsNeoxWorld(world);
        }
        public static int GenericIndex(WorldId world)
        {
            return IsNeoxWorld(world)
                ? DuneWorldCount + Gof2WorldCount + NeoxIndex(world)
                : IsGof2World(world)
                ? DuneWorldCount + Gof2Index(world) : DuneIndex(world);
        }
        public static bool IsGenericTown(TownId town)
        {
            int i = (int)town;
            return i >= DuneFirstTown
                && i < NeoxFirstTown + NeoxWorldCount * DuneTownBlock;
        }
        public static int GenericTownSlot(TownId town)
        {
            return ((int)town - DuneFirstTown) % DuneTownBlock;
        }
        public static WorldId GenericWorldOfTown(TownId town)
        {
            int block = ((int)town - DuneFirstTown) / DuneTownBlock;
            return block < DuneWorldCount
                ? (WorldId)(DuneFirstWorld + block)
                : block < DuneWorldCount + Gof2WorldCount
                ? (WorldId)(Gof2FirstWorld + block - DuneWorldCount)
                : (WorldId)(NeoxFirstWorld + block
                    - DuneWorldCount - Gof2WorldCount);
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
            if (x >= 550000f)
            {
                // Build #402: the generic-planet band now runs
                // Dune (28-51) then GoF2 (52-185), same step.
                int di = (int)((x - 550000f) / 20000f);
                if (di < 0) di = 0;
                if (di > GenericWorldCount - 1) di = GenericWorldCount - 1;
                return di < DuneWorldCount
                    ? (WorldId)(DuneFirstWorld + di)
                    : di < DuneWorldCount + Gof2WorldCount
                    ? (WorldId)(Gof2FirstWorld + di - DuneWorldCount)
                    : (WorldId)(NeoxFirstWorld + di
                        - DuneWorldCount - Gof2WorldCount);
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
            if (IsDuneWorld(world)) return DuneFirstOffsetX + DuneIndex(world) * 20000f;
            if (IsGof2World(world)) return Gof2FirstOffsetX + Gof2Index(world) * 20000f;
            if (IsNeoxWorld(world)) return NeoxFirstOffsetX + NeoxIndex(world) * 20000f;
            if (world == WorldId.Earth) return EarthOffsetX;
            if (world == WorldId.Pluto) return PlutoOffsetX;
            if (world == WorldId.Neptune) return NeptuneOffsetX;
            if (world == WorldId.Uranus) return UranusOffsetX;
            if (world == WorldId.Saturn) return SaturnOffsetX;
            if (world == WorldId.Jupiter) return JupiterOffsetX;
            if (world == WorldId.Venus) return VenusOffsetX;
            if (world == WorldId.Mercury) return MercuryOffsetX;
            if (world == WorldId.Pirate2) return Pirate2OffsetX;
            if (world == WorldId.Midorian2) return Midorian2OffsetX;
            if (world == WorldId.Nivelian2) return Nivelian2OffsetX;
            if (world == WorldId.Vossk2) return Vossk2OffsetX;
            if (world == WorldId.Water) return WaterOffsetX;
            if (world == WorldId.Kaamo) return KaamoOffsetX;
            if (world == WorldId.OldOnes) return OldOnesOffsetX;
            if (world == WorldId.Occular) return OccularOffsetX;
            if (world == WorldId.Leonid) return LeonidOffsetX;
            if (world == WorldId.Ceti) return CetiOffsetX;
            if (world == WorldId.Bobolian) return BobolianOffsetX;
            if (world == WorldId.Grey) return GreyOffsetX;
            if (world == WorldId.Octopod) return OctopodOffsetX;
            if (world == WorldId.Pirate) return PirateOffsetX;
            if (world == WorldId.Midorian) return MidorianOffsetX;
            if (world == WorldId.Nivelian) return NivelianOffsetX;
            if (world == WorldId.Mars) return MarsOffsetX;
            if (world == WorldId.Void) return VoidOffsetX;
            return world == WorldId.Vossk ? WorldOffsetX : 0f;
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
        public static float LandMinXFor(WorldId world) { if (world == WorldId.Water) return WaterOffsetX + 1f; return LandMinX + WorldOffsetFor(world); }
        public static float LandMaxXFor(WorldId world) { if (world == WorldId.Water) return WaterOffsetX - 1f; return LandMaxX + WorldOffsetFor(world); }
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
