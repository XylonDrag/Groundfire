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
    public enum WorldId { Terran, Vossk, Void, Mars, Nivelian, Midorian, Pirate, Octopod, Grey, Bobolian, Ceti, Leonid, Occular, OldOnes, Kaamo, Water, Vossk2, Nivelian2, Midorian2, Pirate2, Mercury, Venus, Jupiter, Saturn, Uranus, Neptune, Pluto, Earth, Arrakis, Caladan, GiediPrime, Ix, Kaitain, Poritrin, SalusaSecundus, Tleilax, Richese, Chusuk, Hagal, OldEarth, Grumman, Gamont, BelaTegeuse, Ishia, Rossak, AlDhanab, Logi, Ecaz, Ishkal, Corrin, Harmonthep, Sikun }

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
    public enum TownId { Dusthaven, IronFlats, Rustport, OilRig, SkyStation, WaterStation, WaterStationNorth, WaterStationEast, WaterStationWest, DeepStationNorth, DeepStationEast, DeepStationWest, DeepStationSouth, DeepStationAbyss, Timberfall, Goldfield, Canopy, Frostholm, Stonepeak, MineCentral, MineWestDrift, MineEastDrift, VosskDusthaven, VosskIronFlats, VosskRustport, VosskOilRig, VosskSkyStation, VosskWaterStation, VosskWaterStationNorth, VosskWaterStationEast, VosskWaterStationWest, VosskDeepStationNorth, VosskDeepStationEast, VosskDeepStationWest, VosskDeepStationSouth, VosskDeepStationAbyss, VosskTimberfall, VosskGoldfield, VosskCanopy, VosskFrostholm, VosskStonepeak, VosskMineCentral, VosskMineWestDrift, VosskMineEastDrift, VoidDusthaven, VoidIronFlats, VoidRustport, VoidOilRig, VoidSkyStation, VoidWaterStation, VoidWaterStationNorth, VoidWaterStationEast, VoidWaterStationWest, VoidDeepStationNorth, VoidDeepStationEast, VoidDeepStationWest, VoidDeepStationSouth, VoidDeepStationAbyss, VoidTimberfall, VoidGoldfield, VoidCanopy, VoidFrostholm, VoidStonepeak, VoidMineCentral, VoidMineWestDrift, VoidMineEastDrift, MarsDusthaven, MarsIronFlats, MarsRustport, MarsOilRig, MarsSkyStation, MarsWaterStation, MarsWaterStationNorth, MarsWaterStationEast, MarsWaterStationWest, MarsDeepStationNorth, MarsDeepStationEast, MarsDeepStationWest, MarsDeepStationSouth, MarsDeepStationAbyss, MarsTimberfall, MarsGoldfield, MarsCanopy, MarsFrostholm, MarsStonepeak, MarsMineCentral, MarsMineWestDrift, MarsMineEastDrift, WaterStationFarNorth, DeepStationNorthEast, DeepStationNorthWest, DeepStationSouthEast, DeepStationSouthWest, DeepStationFarSouth, VosskWaterStationFarNorth, VosskDeepStationNorthEast, VosskDeepStationNorthWest, VosskDeepStationSouthEast, VosskDeepStationSouthWest, VosskDeepStationFarSouth, NivelianNehebru, NivelianKatashan, NivelianVelar, NivelianOilRig, NivelianSkyStation, NivelianWaterStation, NivelianWaterStationNorth, NivelianWaterStationEast, NivelianWaterStationWest, NivelianDeepStationNorth, NivelianDeepStationEast, NivelianDeepStationWest, NivelianDeepStationSouth, NivelianDeepStationAbyss, NivelianSylvara, NivelianAzzurra, NivelianCaelum, NivelianNivara, NivelianThalassa, NivelianMineCentral, NivelianMineWestDrift, NivelianMineEastDrift, MidorianVarHastra, MidorianSaoNoma, MidorianAurum, MidorianOilRig, MidorianSkyStation, MidorianWaterStation, MidorianWaterStationNorth, MidorianWaterStationEast, MidorianWaterStationWest, MidorianDeepStationNorth, MidorianDeepStationEast, MidorianDeepStationWest, MidorianDeepStationSouth, MidorianDeepStationAbyss, MidorianSolara, MidorianHelios, MidorianCitrine, MidorianTopaz, MidorianSaffron, MidorianMineCentral, MidorianMineWestDrift, MidorianMineEastDrift, PirateJackSparrow, PirateDaveyJones, PirateOneEyedWillie, PirateCaptainHook, PirateBlackbeard, PirateCaptainKidd, PirateAnneBonny, PirateHenryMorgan, PirateLongJohnSilver, PirateCaptainFlint, PirateHectorBarbossa, PirateDreadPirateRoberts, PirateCalicoJack, PirateBartholomewRoberts, PirateMaryRead, PirateEdwardLow, PirateOilRig, PirateSkyStation, PirateWaterStation, PirateWaterStationNorth, PirateWaterStationEast, PirateWaterStationWest, PirateDeepStationNorth, PirateDeepStationEast, PirateDeepStationWest, PirateDeepStationSouth, PirateDeepStationAbyss, PirateMineCentral, PirateMineWestDrift, PirateMineEastDrift, OctopodJinetali, OctopodOctavia, OctopodInkara, OctopodOilRig, OctopodSkyStation, OctopodWaterStation, OctopodWaterStationNorth, OctopodWaterStationEast, OctopodWaterStationWest, OctopodDeepStationNorth, OctopodDeepStationEast, OctopodDeepStationWest, OctopodDeepStationSouth, OctopodDeepStationAbyss, OctopodTentara, OctopodCephala, OctopodKrakara, OctopodNautila, OctopodAbyssa, OctopodMineCentral, OctopodMineWestDrift, OctopodMineEastDrift, GreyTorus, GreyKhador, GreyFeknor, GreyOilRig, GreySkyStation, GreyWaterStation, GreyWaterStationNorth, GreyWaterStationEast, GreyWaterStationWest, GreyDeepStationNorth, GreyDeepStationEast, GreyDeepStationWest, GreyDeepStationSouth, GreyDeepStationAbyss, GreyNetor, GreyZeta, GreyRoswell, GreyGreya, GreySaucer, GreyMineCentral, GreyMineWestDrift, GreyMineEastDrift, BobolianZoboon, BobolianJakk, BobolianUmnar, BobolianOilRig, BobolianSkyStation, BobolianWaterStation, BobolianWaterStationNorth, BobolianWaterStationEast, BobolianWaterStationWest, BobolianDeepStationNorth, BobolianDeepStationEast, BobolianDeepStationWest, BobolianDeepStationSouth, BobolianDeepStationAbyss, BobolianBobolia, BobolianTrada, BobolianBazaar, BobolianGrumpa, BobolianMercha, BobolianMineCentral, BobolianMineWestDrift, BobolianMineEastDrift, CetiKoiss, CetiHydra, CetiWhala, CetiOilRig, CetiSkyStation, CetiWaterStation, CetiWaterStationNorth, CetiWaterStationEast, CetiWaterStationWest, CetiDeepStationNorth, CetiDeepStationEast, CetiDeepStationWest, CetiDeepStationSouth, CetiDeepStationAbyss, CetiCetia, CetiCoral, CetiPearl, CetiTidea, CetiMarina, CetiMineCentral, CetiMineWestDrift, CetiMineEastDrift, LeonidLion, LeonidTiger, LeonidLeopard, LeonidOilRig, LeonidSkyStation, LeonidWaterStation, LeonidWaterStationNorth, LeonidWaterStationEast, LeonidWaterStationWest, LeonidDeepStationNorth, LeonidDeepStationEast, LeonidDeepStationWest, LeonidDeepStationSouth, LeonidDeepStationAbyss, LeonidJaguar, LeonidCheetah, LeonidPanther, LeonidLynx, LeonidPuma, LeonidMineCentral, LeonidMineWestDrift, LeonidMineEastDrift, OccularOcula, OccularIris, OccularPupil, OccularOilRig, OccularSkyStation, OccularWaterStation, OccularWaterStationNorth, OccularWaterStationEast, OccularWaterStationWest, OccularDeepStationNorth, OccularDeepStationEast, OccularDeepStationWest, OccularDeepStationSouth, OccularDeepStationAbyss, OccularRetina, OccularOptica, OccularLens, OccularVista, OccularGaze, OccularMineCentral, OccularMineWestDrift, OccularMineEastDrift, OldOnesCitadel, OldOnesRelic, OldOnesElder, OldOnesOilRig, OldOnesSkyStation, OldOnesWaterStation, OldOnesWaterStationNorth, OldOnesWaterStationEast, OldOnesWaterStationWest, OldOnesDeepStationNorth, OldOnesDeepStationEast, OldOnesDeepStationWest, OldOnesDeepStationSouth, OldOnesDeepStationAbyss, OldOnesMonolith, OldOnesCache, OldOnesPrecursor, OldOnesRuin, OldOnesAncient, OldOnesMineCentral, OldOnesMineWestDrift, OldOnesMineEastDrift, KaamoJackpot, KaamoRoulette, KaamoBlackjack, KaamoOilRig, KaamoSkyStation, KaamoWaterStation, KaamoWaterStationNorth, KaamoWaterStationEast, KaamoWaterStationWest, KaamoDeepStationNorth, KaamoDeepStationEast, KaamoDeepStationWest, KaamoDeepStationSouth, KaamoDeepStationAbyss, KaamoHighRoller, KaamoMonteCarlo, KaamoNeonRow, KaamoDoubleDown, KaamoSnakeEyes, KaamoMineCentral, KaamoMineWestDrift, KaamoMineEastDrift, WaterAbyss, WaterCoral, WaterReef, WaterKelp, WaterMarina, WaterLagoon, WaterAtoll, WaterNautilus, WaterBenthic, WaterShoal, WaterTrench, WaterMariana, WaterHydro, WaterPelagic, WaterHadal, WaterBrine, WaterVent, WaterChasm, WaterNadir, WaterMineCentral, WaterMineWestDrift, WaterMineEastDrift, NivelianWaterStationFarNorth, NivelianDeepStationNorthEast, NivelianDeepStationNorthWest, NivelianDeepStationSouthEast, NivelianDeepStationSouthWest, NivelianDeepStationFarSouth, MidorianWaterStationFarNorth, MidorianDeepStationNorthEast, MidorianDeepStationNorthWest, MidorianDeepStationSouthEast, MidorianDeepStationSouthWest, MidorianDeepStationFarSouth, PirateWaterStationFarNorth, PirateDeepStationNorthEast, PirateDeepStationNorthWest, PirateDeepStationSouthEast, PirateDeepStationSouthWest, PirateDeepStationFarSouth, OctopodWaterStationFarNorth, OctopodDeepStationNorthEast, OctopodDeepStationNorthWest, OctopodDeepStationSouthEast, OctopodDeepStationSouthWest, OctopodDeepStationFarSouth, GreyWaterStationFarNorth, GreyDeepStationNorthEast, GreyDeepStationNorthWest, GreyDeepStationSouthEast, GreyDeepStationSouthWest, GreyDeepStationFarSouth, BobolianWaterStationFarNorth, BobolianDeepStationNorthEast, BobolianDeepStationNorthWest, BobolianDeepStationSouthEast, BobolianDeepStationSouthWest, BobolianDeepStationFarSouth, CetiWaterStationFarNorth, CetiDeepStationNorthEast, CetiDeepStationNorthWest, CetiDeepStationSouthEast, CetiDeepStationSouthWest, CetiDeepStationFarSouth, LeonidWaterStationFarNorth, LeonidDeepStationNorthEast, LeonidDeepStationNorthWest, LeonidDeepStationSouthEast, LeonidDeepStationSouthWest, LeonidDeepStationFarSouth, OccularWaterStationFarNorth, OccularDeepStationNorthEast, OccularDeepStationNorthWest, OccularDeepStationSouthEast, OccularDeepStationSouthWest, OccularDeepStationFarSouth, OldOnesWaterStationFarNorth, OldOnesDeepStationNorthEast, OldOnesDeepStationNorthWest, OldOnesDeepStationSouthEast, OldOnesDeepStationSouthWest, OldOnesDeepStationFarSouth, KaamoWaterStationFarNorth, KaamoDeepStationNorthEast, KaamoDeepStationNorthWest, KaamoDeepStationSouthEast, KaamoDeepStationSouthWest, KaamoDeepStationFarSouth, Vossk2Dusthaven, Vossk2IronFlats, Vossk2Rustport, Vossk2OilRig, Vossk2SkyStation, Vossk2WaterStation, Vossk2WaterStationNorth, Vossk2WaterStationEast, Vossk2WaterStationWest, Vossk2DeepStationNorth, Vossk2DeepStationEast, Vossk2DeepStationWest, Vossk2DeepStationSouth, Vossk2DeepStationAbyss, Vossk2Timberfall, Vossk2Goldfield, Vossk2Canopy, Vossk2Frostholm, Vossk2Stonepeak, Vossk2MineCentral, Vossk2MineWestDrift, Vossk2MineEastDrift, Vossk2WaterStationFarNorth, Vossk2DeepStationNorthEast, Vossk2DeepStationNorthWest, Vossk2DeepStationSouthEast, Vossk2DeepStationSouthWest, Vossk2DeepStationFarSouth, Nivelian2Nehebru, Nivelian2Katashan, Nivelian2Velar, Nivelian2OilRig, Nivelian2SkyStation, Nivelian2WaterStation, Nivelian2WaterStationNorth, Nivelian2WaterStationEast, Nivelian2WaterStationWest, Nivelian2DeepStationNorth, Nivelian2DeepStationEast, Nivelian2DeepStationWest, Nivelian2DeepStationSouth, Nivelian2DeepStationAbyss, Nivelian2Sylvara, Nivelian2Azzurra, Nivelian2Caelum, Nivelian2Nivara, Nivelian2Thalassa, Nivelian2MineCentral, Nivelian2MineWestDrift, Nivelian2MineEastDrift, Nivelian2WaterStationFarNorth, Nivelian2DeepStationNorthEast, Nivelian2DeepStationNorthWest, Nivelian2DeepStationSouthEast, Nivelian2DeepStationSouthWest, Nivelian2DeepStationFarSouth, Midorian2VarHastra, Midorian2SaoNoma, Midorian2Aurum, Midorian2OilRig, Midorian2SkyStation, Midorian2WaterStation, Midorian2WaterStationNorth, Midorian2WaterStationEast, Midorian2WaterStationWest, Midorian2DeepStationNorth, Midorian2DeepStationEast, Midorian2DeepStationWest, Midorian2DeepStationSouth, Midorian2DeepStationAbyss, Midorian2Solara, Midorian2Helios, Midorian2Citrine, Midorian2Topaz, Midorian2Saffron, Midorian2MineCentral, Midorian2MineWestDrift, Midorian2MineEastDrift, Midorian2WaterStationFarNorth, Midorian2DeepStationNorthEast, Midorian2DeepStationNorthWest, Midorian2DeepStationSouthEast, Midorian2DeepStationSouthWest, Midorian2DeepStationFarSouth, Pirate2JackSparrow, Pirate2DaveyJones, Pirate2OneEyedWillie, Pirate2CaptainHook, Pirate2Blackbeard, Pirate2CaptainKidd, Pirate2AnneBonny, Pirate2HenryMorgan, Pirate2LongJohnSilver, Pirate2CaptainFlint, Pirate2HectorBarbossa, Pirate2DreadPirateRoberts, Pirate2CalicoJack, Pirate2BartholomewRoberts, Pirate2MaryRead, Pirate2EdwardLow, Pirate2OilRig, Pirate2SkyStation, Pirate2WaterStation, Pirate2WaterStationNorth, Pirate2WaterStationEast, Pirate2WaterStationWest, Pirate2DeepStationNorth, Pirate2DeepStationEast, Pirate2DeepStationWest, Pirate2DeepStationSouth, Pirate2DeepStationAbyss, Pirate2MineCentral, Pirate2MineWestDrift, Pirate2MineEastDrift, Pirate2WaterStationFarNorth, Pirate2DeepStationNorthEast, Pirate2DeepStationNorthWest, Pirate2DeepStationSouthEast, Pirate2DeepStationSouthWest, Pirate2DeepStationFarSouth, WaterOilRig, WaterOilRigNorth, WaterOilRigEast, WaterOilRigWest, WaterOilRigFarNorth, MercuryCaloris, MercuryHermes, MercuryCinder, MercuryOilRig, MercurySkyStation, MercuryWaterStation, MercuryWaterStationNorth, MercuryWaterStationEast, MercuryWaterStationWest, MercuryDeepStationNorth, MercuryDeepStationEast, MercuryDeepStationWest, MercuryDeepStationSouth, MercuryDeepStationAbyss, MercuryScorch, MercuryTwilight, MercuryUmbra, MercuryPerihelion, MercurySwift, MercuryMineCentral, MercuryMineWestDrift, MercuryMineEastDrift, MercuryWaterStationFarNorth, MercuryDeepStationNorthEast, MercuryDeepStationNorthWest, MercuryDeepStationSouthEast, MercuryDeepStationSouthWest, MercuryDeepStationFarSouth, VenusAphrodite, VenusIshtar, VenusVeil, VenusOilRig, VenusSkyStation, VenusWaterStation, VenusWaterStationNorth, VenusWaterStationEast, VenusWaterStationWest, VenusDeepStationNorth, VenusDeepStationEast, VenusDeepStationWest, VenusDeepStationSouth, VenusDeepStationAbyss, VenusAcidia, VenusHesperus, VenusPhosphor, VenusSulphur, VenusCythera, VenusMineCentral, VenusMineWestDrift, VenusMineEastDrift, VenusWaterStationFarNorth, VenusDeepStationNorthEast, VenusDeepStationNorthWest, VenusDeepStationSouthEast, VenusDeepStationSouthWest, VenusDeepStationFarSouth, JupiterIo, JupiterEuropa, JupiterGanymede, JupiterOilRig, JupiterSkyStation, JupiterWaterStation, JupiterWaterStationNorth, JupiterWaterStationEast, JupiterWaterStationWest, JupiterDeepStationNorth, JupiterDeepStationEast, JupiterDeepStationWest, JupiterDeepStationSouth, JupiterDeepStationAbyss, JupiterCallisto, JupiterAmalthea, JupiterHimalia, JupiterElara, JupiterPasiphae, JupiterMineCentral, JupiterMineWestDrift, JupiterMineEastDrift, JupiterWaterStationFarNorth, JupiterDeepStationNorthEast, JupiterDeepStationNorthWest, JupiterDeepStationSouthEast, JupiterDeepStationSouthWest, JupiterDeepStationFarSouth, SaturnTitan, SaturnEnceladus, SaturnRhea, SaturnOilRig, SaturnSkyStation, SaturnWaterStation, SaturnWaterStationNorth, SaturnWaterStationEast, SaturnWaterStationWest, SaturnDeepStationNorth, SaturnDeepStationEast, SaturnDeepStationWest, SaturnDeepStationSouth, SaturnDeepStationAbyss, SaturnIapetus, SaturnDione, SaturnTethys, SaturnMimas, SaturnPhoebe, SaturnMineCentral, SaturnMineWestDrift, SaturnMineEastDrift, SaturnWaterStationFarNorth, SaturnDeepStationNorthEast, SaturnDeepStationNorthWest, SaturnDeepStationSouthEast, SaturnDeepStationSouthWest, SaturnDeepStationFarSouth, UranusTitania, UranusOberon, UranusUmbriel, UranusOilRig, UranusSkyStation, UranusWaterStation, UranusWaterStationNorth, UranusWaterStationEast, UranusWaterStationWest, UranusDeepStationNorth, UranusDeepStationEast, UranusDeepStationWest, UranusDeepStationSouth, UranusDeepStationAbyss, UranusAriel, UranusMiranda, UranusPuck, UranusPortia, UranusRosalind, UranusMineCentral, UranusMineWestDrift, UranusMineEastDrift, UranusWaterStationFarNorth, UranusDeepStationNorthEast, UranusDeepStationNorthWest, UranusDeepStationSouthEast, UranusDeepStationSouthWest, UranusDeepStationFarSouth, NeptuneTriton, NeptuneProteus, NeptuneNereid, NeptuneOilRig, NeptuneSkyStation, NeptuneWaterStation, NeptuneWaterStationNorth, NeptuneWaterStationEast, NeptuneWaterStationWest, NeptuneDeepStationNorth, NeptuneDeepStationEast, NeptuneDeepStationWest, NeptuneDeepStationSouth, NeptuneDeepStationAbyss, NeptuneLarissa, NeptuneDespina, NeptuneGalatea, NeptuneNaiad, NeptuneSao, NeptuneMineCentral, NeptuneMineWestDrift, NeptuneMineEastDrift, NeptuneWaterStationFarNorth, NeptuneDeepStationNorthEast, NeptuneDeepStationNorthWest, NeptuneDeepStationSouthEast, NeptuneDeepStationSouthWest, NeptuneDeepStationFarSouth, PlutoCharon, PlutoStyx, PlutoNix, PlutoOilRig, PlutoSkyStation, PlutoWaterStation, PlutoWaterStationNorth, PlutoWaterStationEast, PlutoWaterStationWest, PlutoDeepStationNorth, PlutoDeepStationEast, PlutoDeepStationWest, PlutoDeepStationSouth, PlutoDeepStationAbyss, PlutoKerberos, PlutoHydra, PlutoTombaugh, PlutoHeart, PlutoKuiper, PlutoMineCentral, PlutoMineWestDrift, PlutoMineEastDrift, PlutoWaterStationFarNorth, PlutoDeepStationNorthEast, PlutoDeepStationNorthWest, PlutoDeepStationSouthEast, PlutoDeepStationSouthWest, PlutoDeepStationFarSouth, EarthDusthaven, EarthIronFlats, EarthRustport, EarthOilRig, EarthSkyStation, EarthWaterStation, EarthWaterStationNorth, EarthWaterStationEast, EarthWaterStationWest, EarthDeepStationNorth, EarthDeepStationEast, EarthDeepStationWest, EarthDeepStationSouth, EarthDeepStationAbyss, EarthTimberfall, EarthGoldfield, EarthCanopy, EarthFrostholm, EarthStonepeak, EarthMineCentral, EarthMineWestDrift, EarthMineEastDrift, EarthWaterStationFarNorth, EarthDeepStationNorthEast, EarthDeepStationNorthWest, EarthDeepStationSouthEast, EarthDeepStationSouthWest, EarthDeepStationFarSouth, ArrakisArrakeen, ArrakisCarthag, ArrakisSietchTabr, ArrakisOilRig, ArrakisSkyStation, ArrakisWaterStation, ArrakisWaterStationNorth, ArrakisWaterStationEast, ArrakisWaterStationWest, ArrakisDeepStationNorth, ArrakisDeepStationEast, ArrakisDeepStationWest, ArrakisDeepStationSouth, ArrakisDeepStationAbyss, ArrakisTsimpo, ArrakisAtsum, ArrakisHoleintheRock, ArrakisGaraKulon, ArrakisTucksSietch, ArrakisMineCentral, ArrakisMineWestDrift, ArrakisMineEastDrift, ArrakisWaterStationFarNorth, ArrakisDeepStationNorthEast, ArrakisDeepStationNorthWest, ArrakisDeepStationSouthEast, ArrakisDeepStationSouthWest, ArrakisDeepStationFarSouth, CaladanCastleCaladan, CaladanCalaCity, CaladanDan, CaladanOilRig, CaladanSkyStation, CaladanWaterStation, CaladanWaterStationNorth, CaladanWaterStationEast, CaladanWaterStationWest, CaladanDeepStationNorth, CaladanDeepStationEast, CaladanDeepStationWest, CaladanDeepStationSouth, CaladanDeepStationAbyss, CaladanCaladanPort, CaladanAtreidesLanding, CaladanSeacliff, CaladanRainharbor, CaladanVerdantReach, CaladanMineCentral, CaladanMineWestDrift, CaladanMineEastDrift, CaladanWaterStationFarNorth, CaladanDeepStationNorthEast, CaladanDeepStationNorthWest, CaladanDeepStationSouthEast, CaladanDeepStationSouthWest, CaladanDeepStationFarSouth, GiediPrimeHarkoVillage, GiediPrimeBarony, GiediPrimeGiediWorks, GiediPrimeOilRig, GiediPrimeSkyStation, GiediPrimeWaterStation, GiediPrimeWaterStationNorth, GiediPrimeWaterStationEast, GiediPrimeWaterStationWest, GiediPrimeDeepStationNorth, GiediPrimeDeepStationEast, GiediPrimeDeepStationWest, GiediPrimeDeepStationSouth, GiediPrimeDeepStationAbyss, GiediPrimeBlackSunPort, GiediPrimeFoundryRow, GiediPrimeSmogHarbor, GiediPrimeHarkonnenLanding, GiediPrimeIronDistrict, GiediPrimeMineCentral, GiediPrimeMineWestDrift, GiediPrimeMineEastDrift, GiediPrimeWaterStationFarNorth, GiediPrimeDeepStationNorthEast, GiediPrimeDeepStationNorthWest, GiediPrimeDeepStationSouthEast, GiediPrimeDeepStationSouthWest, GiediPrimeDeepStationFarSouth, IxIxianWorks, IxVerniusLanding, IxMachinePort, IxOilRig, IxSkyStation, IxWaterStation, IxWaterStationNorth, IxWaterStationEast, IxWaterStationWest, IxDeepStationNorth, IxDeepStationEast, IxDeepStationWest, IxDeepStationSouth, IxDeepStationAbyss, IxSuboidDistrict, IxGearhaven, IxCircuitRow, IxIxPrime, IxForgeDeep, IxMineCentral, IxMineWestDrift, IxMineEastDrift, IxWaterStationFarNorth, IxDeepStationNorthEast, IxDeepStationNorthWest, IxDeepStationSouthEast, IxDeepStationSouthWest, IxDeepStationFarSouth, KaitainCorrinthCity, KaitainImperialPalace, KaitainKaitainPort, KaitainOilRig, KaitainSkyStation, KaitainWaterStation, KaitainWaterStationNorth, KaitainWaterStationEast, KaitainWaterStationWest, KaitainDeepStationNorth, KaitainDeepStationEast, KaitainDeepStationWest, KaitainDeepStationSouth, KaitainDeepStationAbyss, KaitainGoldenLionCourt, KaitainSardaukarLanding, KaitainCrownDistrict, KaitainThroneReach, KaitainImperialGardens, KaitainMineCentral, KaitainMineWestDrift, KaitainMineEastDrift, KaitainWaterStationFarNorth, KaitainDeepStationNorthEast, KaitainDeepStationNorthWest, KaitainDeepStationSouthEast, KaitainDeepStationSouthWest, KaitainDeepStationFarSouth, PoritrinPoritrinPort, PoritrinZensunniLanding, PoritrinDustmarket, PoritrinOilRig, PoritrinSkyStation, PoritrinWaterStation, PoritrinWaterStationNorth, PoritrinWaterStationEast, PoritrinWaterStationWest, PoritrinDeepStationNorth, PoritrinDeepStationEast, PoritrinDeepStationWest, PoritrinDeepStationSouth, PoritrinDeepStationAbyss, PoritrinChainbreak, PoritrinFreehold, PoritrinSlaveCoast, PoritrinNewDawn, PoritrinPoritrinPrime, PoritrinMineCentral, PoritrinMineWestDrift, PoritrinMineEastDrift, PoritrinWaterStationFarNorth, PoritrinDeepStationNorthEast, PoritrinDeepStationNorthWest, PoritrinDeepStationSouthEast, PoritrinDeepStationSouthWest, PoritrinDeepStationFarSouth, SalusaSecundusSalusaPort, SalusaSecundusImperialPrison, SalusaSecundusSardaukarBarracks, SalusaSecundusOilRig, SalusaSecundusSkyStation, SalusaSecundusWaterStation, SalusaSecundusWaterStationNorth, SalusaSecundusWaterStationEast, SalusaSecundusWaterStationWest, SalusaSecundusDeepStationNorth, SalusaSecundusDeepStationEast, SalusaSecundusDeepStationWest, SalusaSecundusDeepStationSouth, SalusaSecundusDeepStationAbyss, SalusaSecundusAshfall, SalusaSecundusExileLanding, SalusaSecundusHardGround, SalusaSecundusCellBlockPrime, SalusaSecundusWardensReach, SalusaSecundusMineCentral, SalusaSecundusMineWestDrift, SalusaSecundusMineEastDrift, SalusaSecundusWaterStationFarNorth, SalusaSecundusDeepStationNorthEast, SalusaSecundusDeepStationNorthWest, SalusaSecundusDeepStationSouthEast, SalusaSecundusDeepStationSouthWest, SalusaSecundusDeepStationFarSouth, TleilaxBandar, TleilaxTleilaxuPort, TleilaxAxolotlDistrict, TleilaxOilRig, TleilaxSkyStation, TleilaxWaterStation, TleilaxWaterStationNorth, TleilaxWaterStationEast, TleilaxWaterStationWest, TleilaxDeepStationNorth, TleilaxDeepStationEast, TleilaxDeepStationWest, TleilaxDeepStationSouth, TleilaxDeepStationAbyss, TleilaxFaceDancerRow, TleilaxMastersLanding, TleilaxVatGardens, TleilaxThalideiReach, TleilaxTleilaxPrime, TleilaxMineCentral, TleilaxMineWestDrift, TleilaxMineEastDrift, TleilaxWaterStationFarNorth, TleilaxDeepStationNorthEast, TleilaxDeepStationNorthWest, TleilaxDeepStationSouthEast, TleilaxDeepStationSouthWest, TleilaxDeepStationFarSouth, RicheseRicheseWorks, RicheseCountsLanding, RicheseGearPort, RicheseOilRig, RicheseSkyStation, RicheseWaterStation, RicheseWaterStationNorth, RicheseWaterStationEast, RicheseWaterStationWest, RicheseDeepStationNorth, RicheseDeepStationEast, RicheseDeepStationWest, RicheseDeepStationSouth, RicheseDeepStationAbyss, RicheseMiniatureDistrict, RicheseVioletForge, RicheseRichesePrime, RicheseAutomatonRow, RicheseClockworkHarbor, RicheseMineCentral, RicheseMineWestDrift, RicheseMineEastDrift, RicheseWaterStationFarNorth, RicheseDeepStationNorthEast, RicheseDeepStationNorthWest, RicheseDeepStationSouthEast, RicheseDeepStationSouthWest, RicheseDeepStationFarSouth, ChusukChusukPort, ChusukBalisetDistrict, ChusukSonghaven, ChusukOilRig, ChusukSkyStation, ChusukWaterStation, ChusukWaterStationNorth, ChusukWaterStationEast, ChusukWaterStationWest, ChusukDeepStationNorth, ChusukDeepStationEast, ChusukDeepStationWest, ChusukDeepStationSouth, ChusukDeepStationAbyss, ChusukStringMarket, ChusukMelodyLanding, ChusukChusukPrime, ChusukHarmonyReach, ChusukLuteHarbor, ChusukMineCentral, ChusukMineWestDrift, ChusukMineEastDrift, ChusukWaterStationFarNorth, ChusukDeepStationNorthEast, ChusukDeepStationNorthWest, ChusukDeepStationSouthEast, ChusukDeepStationSouthWest, ChusukDeepStationFarSouth, HagalHagalPort, HagalGemMarket, HagalCrystalLanding, HagalOilRig, HagalSkyStation, HagalWaterStation, HagalWaterStationNorth, HagalWaterStationEast, HagalWaterStationWest, HagalDeepStationNorth, HagalDeepStationEast, HagalDeepStationWest, HagalDeepStationSouth, HagalDeepStationAbyss, HagalJewelDistrict, HagalFacetReach, HagalHagalPrime, HagalOpalHarbor, HagalDiamondRow, HagalMineCentral, HagalMineWestDrift, HagalMineEastDrift, HagalWaterStationFarNorth, HagalDeepStationNorthEast, HagalDeepStationNorthWest, HagalDeepStationSouthEast, HagalDeepStationSouthWest, HagalDeepStationFarSouth, OldEarthOldEarthPort, OldEarthTerraLanding, OldEarthAncientCapital, OldEarthOilRig, OldEarthSkyStation, OldEarthWaterStation, OldEarthWaterStationNorth, OldEarthWaterStationEast, OldEarthWaterStationWest, OldEarthDeepStationNorth, OldEarthDeepStationEast, OldEarthDeepStationWest, OldEarthDeepStationSouth, OldEarthDeepStationAbyss, OldEarthBlueMarble, OldEarthFirstShore, OldEarthOldWorldDistrict, OldEarthHeritageReach, OldEarthEarthPrime, OldEarthMineCentral, OldEarthMineWestDrift, OldEarthMineEastDrift, OldEarthWaterStationFarNorth, OldEarthDeepStationNorthEast, OldEarthDeepStationNorthWest, OldEarthDeepStationSouthEast, OldEarthDeepStationSouthWest, OldEarthDeepStationFarSouth, GrummanGrummanPort, GrummanMoritaniLanding, GrummanFrontierMarket, GrummanOilRig, GrummanSkyStation, GrummanWaterStation, GrummanWaterStationNorth, GrummanWaterStationEast, GrummanWaterStationWest, GrummanDeepStationNorth, GrummanDeepStationEast, GrummanDeepStationWest, GrummanDeepStationSouth, GrummanDeepStationAbyss, GrummanSageReach, GrummanGrummanPrime, GrummanBorderDistrict, GrummanGreenHarbor, GrummanOutpostRow, GrummanMineCentral, GrummanMineWestDrift, GrummanMineEastDrift, GrummanWaterStationFarNorth, GrummanDeepStationNorthEast, GrummanDeepStationNorthWest, GrummanDeepStationSouthEast, GrummanDeepStationSouthWest, GrummanDeepStationFarSouth, GamontGamontPort, GamontPleasureDistrict, GamontRoseHarbor, GamontOilRig, GamontSkyStation, GamontWaterStation, GamontWaterStationNorth, GamontWaterStationEast, GamontWaterStationWest, GamontDeepStationNorth, GamontDeepStationEast, GamontDeepStationWest, GamontDeepStationSouth, GamontDeepStationAbyss, GamontGamontPrime, GamontDelightLanding, GamontVelvetRow, GamontGardenReach, GamontFestivalCoast, GamontMineCentral, GamontMineWestDrift, GamontMineEastDrift, GamontWaterStationFarNorth, GamontDeepStationNorthEast, GamontDeepStationNorthWest, GamontDeepStationSouthEast, GamontDeepStationSouthWest, GamontDeepStationFarSouth, BelaTegeuseBelaTegeusePort, BelaTegeuseQuietLanding, BelaTegeuseSoftGreenReach, BelaTegeuseOilRig, BelaTegeuseSkyStation, BelaTegeuseWaterStation, BelaTegeuseWaterStationNorth, BelaTegeuseWaterStationEast, BelaTegeuseWaterStationWest, BelaTegeuseDeepStationNorth, BelaTegeuseDeepStationEast, BelaTegeuseDeepStationWest, BelaTegeuseDeepStationSouth, BelaTegeuseDeepStationAbyss, BelaTegeuseBelaPrime, BelaTegeuseMeadowDistrict, BelaTegeuseStillHarbor, BelaTegeuseGentleCoast, BelaTegeuseTegeuseMarket, BelaTegeuseMineCentral, BelaTegeuseMineWestDrift, BelaTegeuseMineEastDrift, BelaTegeuseWaterStationFarNorth, BelaTegeuseDeepStationNorthEast, BelaTegeuseDeepStationNorthWest, BelaTegeuseDeepStationSouthEast, BelaTegeuseDeepStationSouthWest, BelaTegeuseDeepStationFarSouth, IshiaIshiaPort, IshiaTealHarbor, IshiaIshiaPrime, IshiaOilRig, IshiaSkyStation, IshiaWaterStation, IshiaWaterStationNorth, IshiaWaterStationEast, IshiaWaterStationWest, IshiaDeepStationNorth, IshiaDeepStationEast, IshiaDeepStationWest, IshiaDeepStationSouth, IshiaDeepStationAbyss, IshiaCoastalDistrict, IshiaLagoonLanding, IshiaPearlReach, IshiaTideMarket, IshiaIshiaLanding, IshiaMineCentral, IshiaMineWestDrift, IshiaMineEastDrift, IshiaWaterStationFarNorth, IshiaDeepStationNorthEast, IshiaDeepStationNorthWest, IshiaDeepStationSouthEast, IshiaDeepStationSouthWest, IshiaDeepStationFarSouth, RossakRossakPort, RossakJungleLanding, RossakSorceressDistrict, RossakOilRig, RossakSkyStation, RossakWaterStation, RossakWaterStationNorth, RossakWaterStationEast, RossakWaterStationWest, RossakDeepStationNorth, RossakDeepStationEast, RossakDeepStationWest, RossakDeepStationSouth, RossakDeepStationAbyss, RossakEmeraldReach, RossakRossakPrime, RossakCanopyMarket, RossakVineHarbor, RossakDeepGreen, RossakMineCentral, RossakMineWestDrift, RossakMineEastDrift, RossakWaterStationFarNorth, RossakDeepStationNorthEast, RossakDeepStationNorthWest, RossakDeepStationSouthEast, RossakDeepStationSouthWest, RossakDeepStationFarSouth, AlDhanabAlDhanabPort, AlDhanabSandMarket, AlDhanabDuneLanding, AlDhanabOilRig, AlDhanabSkyStation, AlDhanabWaterStation, AlDhanabWaterStationNorth, AlDhanabWaterStationEast, AlDhanabWaterStationWest, AlDhanabDeepStationNorth, AlDhanabDeepStationEast, AlDhanabDeepStationWest, AlDhanabDeepStationSouth, AlDhanabDeepStationAbyss, AlDhanabAlDhanabPrime, AlDhanabOasisDistrict, AlDhanabCaravanReach, AlDhanabAmberHarbor, AlDhanabDesertGate, AlDhanabMineCentral, AlDhanabMineWestDrift, AlDhanabMineEastDrift, AlDhanabWaterStationFarNorth, AlDhanabDeepStationNorthEast, AlDhanabDeepStationNorthWest, AlDhanabDeepStationSouthEast, AlDhanabDeepStationSouthWest, AlDhanabDeepStationFarSouth, LogiLogiPort, LogiLavenderReach, LogiLogiPrime, LogiOilRig, LogiSkyStation, LogiWaterStation, LogiWaterStationNorth, LogiWaterStationEast, LogiWaterStationWest, LogiDeepStationNorth, LogiDeepStationEast, LogiDeepStationWest, LogiDeepStationSouth, LogiDeepStationAbyss, LogiFrontierDistrict, LogiStarMarket, LogiLogiLanding, LogiVioletHarbor, LogiOutpostPrime, LogiMineCentral, LogiMineWestDrift, LogiMineEastDrift, LogiWaterStationFarNorth, LogiDeepStationNorthEast, LogiDeepStationNorthWest, LogiDeepStationSouthEast, LogiDeepStationSouthWest, LogiDeepStationFarSouth, EcazEcazPort, EcazFogwoodLanding, EcazMistDistrict, EcazOilRig, EcazSkyStation, EcazWaterStation, EcazWaterStationNorth, EcazWaterStationEast, EcazWaterStationWest, EcazDeepStationNorth, EcazDeepStationEast, EcazDeepStationWest, EcazDeepStationSouth, EcazDeepStationAbyss, EcazEcazPrime, EcazSemutaMarket, EcazGreenHarbor, EcazFogReach, EcazWoodlandCoast, EcazMineCentral, EcazMineWestDrift, EcazMineEastDrift, EcazWaterStationFarNorth, EcazDeepStationNorthEast, EcazDeepStationNorthWest, EcazDeepStationSouthEast, EcazDeepStationSouthWest, EcazDeepStationFarSouth, IshkalIshkalPort, IshkalCopperLanding, IshkalRockDistrict, IshkalOilRig, IshkalSkyStation, IshkalWaterStation, IshkalWaterStationNorth, IshkalWaterStationEast, IshkalWaterStationWest, IshkalDeepStationNorth, IshkalDeepStationEast, IshkalDeepStationWest, IshkalDeepStationSouth, IshkalDeepStationAbyss, IshkalIshkalPrime, IshkalCanyonMarket, IshkalStoneReach, IshkalCliffHarbor, IshkalOreRow, IshkalMineCentral, IshkalMineWestDrift, IshkalMineEastDrift, IshkalWaterStationFarNorth, IshkalDeepStationNorthEast, IshkalDeepStationNorthWest, IshkalDeepStationSouthEast, IshkalDeepStationSouthWest, IshkalDeepStationFarSouth, CorrinCorrinPort, CorrinBattleLanding, CorrinEmberDistrict, CorrinOilRig, CorrinSkyStation, CorrinWaterStation, CorrinWaterStationNorth, CorrinWaterStationEast, CorrinWaterStationWest, CorrinDeepStationNorth, CorrinDeepStationEast, CorrinDeepStationWest, CorrinDeepStationSouth, CorrinDeepStationAbyss, CorrinCorrinPrime, CorrinButlerianMemorial, CorrinWarMarket, CorrinAshReach, CorrinVictoryHarbor, CorrinMineCentral, CorrinMineWestDrift, CorrinMineEastDrift, CorrinWaterStationFarNorth, CorrinDeepStationNorthEast, CorrinDeepStationNorthWest, CorrinDeepStationSouthEast, CorrinDeepStationSouthWest, CorrinDeepStationFarSouth, HarmonthepHarmonthepPort, HarmonthepSlateLanding, HarmonthepFrontierDistrict, HarmonthepOilRig, HarmonthepSkyStation, HarmonthepWaterStation, HarmonthepWaterStationNorth, HarmonthepWaterStationEast, HarmonthepWaterStationWest, HarmonthepDeepStationNorth, HarmonthepDeepStationEast, HarmonthepDeepStationWest, HarmonthepDeepStationSouth, HarmonthepDeepStationAbyss, HarmonthepHarmonthepPrime, HarmonthepGreyHarbor, HarmonthepBorderMarket, HarmonthepStoneReach, HarmonthepOutpostRow, HarmonthepMineCentral, HarmonthepMineWestDrift, HarmonthepMineEastDrift, HarmonthepWaterStationFarNorth, HarmonthepDeepStationNorthEast, HarmonthepDeepStationNorthWest, HarmonthepDeepStationSouthEast, HarmonthepDeepStationSouthWest, HarmonthepDeepStationFarSouth, SikunSikunPort, SikunIndigoLanding, SikunSikunPrime, SikunOilRig, SikunSkyStation, SikunWaterStation, SikunWaterStationNorth, SikunWaterStationEast, SikunWaterStationWest, SikunDeepStationNorth, SikunDeepStationEast, SikunDeepStationWest, SikunDeepStationSouth, SikunDeepStationAbyss, SikunFrontierDistrict, SikunStarHarbor, SikunSikunMarket, SikunDeepBlueReach, SikunOutpostPrime, SikunMineCentral, SikunMineWestDrift, SikunMineEastDrift, SikunWaterStationFarNorth, SikunDeepStationNorthEast, SikunDeepStationNorthWest, SikunDeepStationSouthEast, SikunDeepStationSouthWest, SikunDeepStationFarSouth }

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
            if (IsDuneTown(town)) return DuneWorldOfTown(town);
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
            if (IsDuneWorld(world))
            {
                return new TownId[]
                {
                    DuneTown(world, 0), DuneTown(world, 1), DuneTown(world, 2),
                    DuneTown(world, 14), DuneTown(world, 15), DuneTown(world, 16),
                    DuneTown(world, 17), DuneTown(world, 18),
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
            if (IsDuneTown(town)) { int ds = DuneTownSlot(town); return ds >= 19 && ds <= 21; }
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
                int di = (int)((x - 550000f) / 20000f);
                if (di < 0) di = 0;
                if (di > DuneWorldCount - 1) di = DuneWorldCount - 1;
                return (WorldId)(DuneFirstWorld + di);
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
            if (IsDuneTown(town)) { int ds = DuneTownSlot(town); return (ds >= 5 && ds <= 13) || ds >= 22; }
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
            if (IsDuneTown(town))
                return DuneSlotPos[DuneTownSlot(town)] + new Vector3(WorldOffsetFor(DuneWorldOfTown(town)), 0f, 0f);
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
