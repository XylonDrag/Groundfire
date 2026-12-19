// DeepOceanMissions.cs — Groundfire (2026-12-02, build #12, Deep part 3:
// Deep Odyssey job boards in the ocean).
//
// What is ported (from ~/workspace/deep_ref/DEEP_OCEAN_DESIGN.md, all
// figures read from Deep's own files):
//   * The 15 freelance types (main_lang.txt:164-178) with their
//     description templates (main_lang.txt:179-208, quoted in the
//     per-type builders below).
//   * Board rules (design doc §2.2, proven from cls/cp.txt + cls/cn.txt):
//     1-8 missions per station visit, regenerated every visit; the board
//     shows acceptance fee, salary and difficulty; one mission at a time
//     in Deep — NOT ported: Groundfire's log holds 3 active missions and
//     the story flow depends on it, so ocean missions share the 3-slot
//     log (see MissionManager.AcceptMission).
//   * Structure only, not plot (design doc §6): the "Merc for a day"
//     gate (story step 3 — complete 3 job-board missions to prove
//     abilities) and the Nautilus hunt (story step 2). Deep's 48-stage
//     plot is NOT ported; Groundfire keeps its own story/factions.
//   * The Nautilus job-board gate is NOT proven (design doc §2.3) and
//     is NOT built: the board is open from the first ocean visit.
//
// Mapping rule: every Deep type reuses an existing MissionType
// (Delivery / Bounty / Scan) — Enums.cs is owned by another agent
// this build, so no new MissionType values were added. Where no
// Groundfire system exists for the Deep objective, the mapping says
// so in the builder comment and in the report:
//   * No fishing/catch system exists yet (no harpoon loop, no
//     catch-count hook in the tree), and ambient creatures have no
//     health/colliders, so they cannot be killed or caught. Fishing,
//     Attack fishes and the Nautilus hunt are therefore Scan
//     "grounds sweep" missions (go to the grounds, hold position
//     while the work runs) until a catch system lands — the hunt
//     then becomes a catch-count mission.
//   * No mines, junk, convoys, capsules or Aquarians exist, so
//     Minefield / Junk removal are Scan sweeps at a field point and
//     Escort / Intercept / Defence / Stop supplies are Bounty
//     missions (destroy the raiders standing in for the attackers).
//   * No production system exists, so Production is a Delivery of
//     Machine Parts (the finished run) to the client station.
//   * Passenger is a Scan at the destination station pad: arrive
//     and hold 3 s while the passenger transfers (no save-shape
//     change — a completes-on-arrival flag would need a
//     MissionSaveData field).
//   * Bounty progress counts raider kills anywhere (existing
//     OnRaiderKilled). Raiders spawn on land (RaiderSpawner desert
//     points), so an ocean Bounty is hunted on the surface/land —
//     the objective marker points into the ocean, the kills count
//     wherever they happen. An ocean raider spawn is a follow-up
//     for the NPC agent, not built here.
//   * Deep's destination rule (freelance destinations re-rolled if
//     outside the ship's depth band) is NOT enforced: Groundfire
//     has no depth band yet (the crush-depth agent owns it). Ocean
//     destinations are the nine ocean stations; a delivery to a
//     deep station may need depth gear once the band lands.
//
// Rewards use the existing formulas (150 + 20 x qty delivery,
// 200 + 150 x count bounty, 250 scan) scaled x2 for ocean work,
// then the reputation multiplier — all credits, no new items
// (a mission reward needing a Deep item/commodity would need the
// catalogue agent; none does).
// The Nautilus hunt pays Deep's own figure: 1,000 cr (§2.1 step 2).
// There is NO Nautilus boss: the design doc is explicit — "the
// Nautilus is a creature type, and the mission is to clear them
// from the routes." Groundfire has no nautilus ambient; the closest
// large creature is the Whale, so the hunt point sits over the
// whale grounds in the deep trench (AmbientCreatures.cs).
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public static class DeepOceanMissions
    {
        // Deep's 15 freelance types, main_lang.txt:164-178 order.
        public enum DeepType
        {
            Fishing, Recovery, Pirates, Salvage, Wanted,
            JunkRemoval, Minefield, Production, Escort, Intercept,
            Passenger, DefendFishes, AttackFishes, Defence, StopSupplies
        }

        // The fifteen ocean stations: the south WaterStation
        // plus the fourteen OceanStations pads (eight original
        // + six #253). Ocean boards are offered ONLY here —
        // never at ground garages (design doc §6 contradiction 4).
        // 2026-12-08 (build #306): the six #253 stations join
        // the pool (9 -> 15), so every ocean world has an
        // identical 15-town pool.
        public static readonly TownId[] OceanTowns = new TownId[]
        {
            TownId.WaterStation,
            TownId.WaterStationNorth, TownId.WaterStationEast, TownId.WaterStationWest,
            TownId.DeepStationNorth, TownId.DeepStationEast, TownId.DeepStationWest,
            TownId.DeepStationSouth, TownId.DeepStationAbyss,
            TownId.WaterStationFarNorth, TownId.DeepStationNorthEast,
            TownId.DeepStationNorthWest, TownId.DeepStationSouthEast,
            TownId.DeepStationSouthWest, TownId.DeepStationFarSouth
        };

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
        // fifteen Vossk mirror ocean stations.
        // Ocean boards are offered at Vossk ocean stations too —
        // same missions, Vossk dest pools and grounds (see below).
        public static readonly TownId[] VosskOceanTowns = new TownId[]
        {
            TownId.VosskWaterStation,
            TownId.VosskWaterStationNorth, TownId.VosskWaterStationEast, TownId.VosskWaterStationWest,
            TownId.VosskDeepStationNorth, TownId.VosskDeepStationEast, TownId.VosskDeepStationWest,
            TownId.VosskDeepStationSouth, TownId.VosskDeepStationAbyss,
            TownId.VosskWaterStationFarNorth, TownId.VosskDeepStationNorthEast,
            TownId.VosskDeepStationNorthWest, TownId.VosskDeepStationSouthEast,
            TownId.VosskDeepStationSouthWest, TownId.VosskDeepStationFarSouth
        };

        // 2026-12-08 (build #306 — Jesse: same underwater
        // stations for every ocean world): the three #257
        // worlds now build all 15 ocean stations (main +
        // 14 side/deep, OceanStations.Ensure<World> wired
        // in the *World.cs step lists), so each gets the
        // same 15-town pool as Terran/Vossk. The OilRig
        // workaround retires — with 15 members the
        // `while (dest == town)` pick in MakeOceanMission /
        // MakeMercForADay always terminates, and the OilRig
        // is a dest never: it keeps its land board, like
        // the Terran OilRig.
        public static readonly TownId[] NivelianOceanTowns = new TownId[]
        {
            TownId.NivelianWaterStation,
            TownId.NivelianWaterStationNorth, TownId.NivelianWaterStationEast, TownId.NivelianWaterStationWest,
            TownId.NivelianDeepStationNorth, TownId.NivelianDeepStationEast, TownId.NivelianDeepStationWest,
            TownId.NivelianDeepStationSouth, TownId.NivelianDeepStationAbyss,
            TownId.NivelianWaterStationFarNorth, TownId.NivelianDeepStationNorthEast,
            TownId.NivelianDeepStationNorthWest, TownId.NivelianDeepStationSouthEast,
            TownId.NivelianDeepStationSouthWest, TownId.NivelianDeepStationFarSouth
        };
        public static readonly TownId[] MidorianOceanTowns = new TownId[]
        {
            TownId.MidorianWaterStation,
            TownId.MidorianWaterStationNorth, TownId.MidorianWaterStationEast, TownId.MidorianWaterStationWest,
            TownId.MidorianDeepStationNorth, TownId.MidorianDeepStationEast, TownId.MidorianDeepStationWest,
            TownId.MidorianDeepStationSouth, TownId.MidorianDeepStationAbyss,
            TownId.MidorianWaterStationFarNorth, TownId.MidorianDeepStationNorthEast,
            TownId.MidorianDeepStationNorthWest, TownId.MidorianDeepStationSouthEast,
            TownId.MidorianDeepStationSouthWest, TownId.MidorianDeepStationFarSouth
        };
        public static readonly TownId[] PirateOceanTowns = new TownId[]
        {
            TownId.PirateWaterStation,
            TownId.PirateWaterStationNorth, TownId.PirateWaterStationEast, TownId.PirateWaterStationWest,
            TownId.PirateDeepStationNorth, TownId.PirateDeepStationEast, TownId.PirateDeepStationWest,
            TownId.PirateDeepStationSouth, TownId.PirateDeepStationAbyss,
            TownId.PirateWaterStationFarNorth, TownId.PirateDeepStationNorthEast,
            TownId.PirateDeepStationNorthWest, TownId.PirateDeepStationSouthEast,
            TownId.PirateDeepStationSouthWest, TownId.PirateDeepStationFarSouth
        };

        // 2026-12-09 (build #307): the four copy worlds build
        // all 15 ocean stations like their sources (main + 14
        // side/deep, OceanStations.Ensure<Copy> wired in the
        // *World.cs step lists), so each gets the same 15-town
        // pool as its source. Public, like the source pools
        // above; same order (main WaterStation, N/E/W, Deep
        // N/E/W/S/Abyss, FarNorth, NE/NW/SE/SW, FarSouth).
        public static readonly TownId[] Vossk2OceanTowns = new TownId[]
        {
            TownId.Vossk2WaterStation,
            TownId.Vossk2WaterStationNorth, TownId.Vossk2WaterStationEast, TownId.Vossk2WaterStationWest,
            TownId.Vossk2DeepStationNorth, TownId.Vossk2DeepStationEast, TownId.Vossk2DeepStationWest,
            TownId.Vossk2DeepStationSouth, TownId.Vossk2DeepStationAbyss,
            TownId.Vossk2WaterStationFarNorth, TownId.Vossk2DeepStationNorthEast,
            TownId.Vossk2DeepStationNorthWest, TownId.Vossk2DeepStationSouthEast,
            TownId.Vossk2DeepStationSouthWest, TownId.Vossk2DeepStationFarSouth
        };
        public static readonly TownId[] Nivelian2OceanTowns = new TownId[]
        {
            TownId.Nivelian2WaterStation,
            TownId.Nivelian2WaterStationNorth, TownId.Nivelian2WaterStationEast, TownId.Nivelian2WaterStationWest,
            TownId.Nivelian2DeepStationNorth, TownId.Nivelian2DeepStationEast, TownId.Nivelian2DeepStationWest,
            TownId.Nivelian2DeepStationSouth, TownId.Nivelian2DeepStationAbyss,
            TownId.Nivelian2WaterStationFarNorth, TownId.Nivelian2DeepStationNorthEast,
            TownId.Nivelian2DeepStationNorthWest, TownId.Nivelian2DeepStationSouthEast,
            TownId.Nivelian2DeepStationSouthWest, TownId.Nivelian2DeepStationFarSouth
        };
        public static readonly TownId[] Midorian2OceanTowns = new TownId[]
        {
            TownId.Midorian2WaterStation,
            TownId.Midorian2WaterStationNorth, TownId.Midorian2WaterStationEast, TownId.Midorian2WaterStationWest,
            TownId.Midorian2DeepStationNorth, TownId.Midorian2DeepStationEast, TownId.Midorian2DeepStationWest,
            TownId.Midorian2DeepStationSouth, TownId.Midorian2DeepStationAbyss,
            TownId.Midorian2WaterStationFarNorth, TownId.Midorian2DeepStationNorthEast,
            TownId.Midorian2DeepStationNorthWest, TownId.Midorian2DeepStationSouthEast,
            TownId.Midorian2DeepStationSouthWest, TownId.Midorian2DeepStationFarSouth
        };
        public static readonly TownId[] Pirate2OceanTowns = new TownId[]
        {
            TownId.Pirate2WaterStation,
            TownId.Pirate2WaterStationNorth, TownId.Pirate2WaterStationEast, TownId.Pirate2WaterStationWest,
            TownId.Pirate2DeepStationNorth, TownId.Pirate2DeepStationEast, TownId.Pirate2DeepStationWest,
            TownId.Pirate2DeepStationSouth, TownId.Pirate2DeepStationAbyss,
            TownId.Pirate2WaterStationFarNorth, TownId.Pirate2DeepStationNorthEast,
            TownId.Pirate2DeepStationNorthWest, TownId.Pirate2DeepStationSouthEast,
            TownId.Pirate2DeepStationSouthWest, TownId.Pirate2DeepStationFarSouth
        };

        // 2026-12-08 (build #306 — Jesse: same underwater
        // stations for every ocean world): the seven #260
        // worlds and Kaamo now build all 15 ocean stations
        // (main + 14 side/deep), so each gets the same
        // 15-town pool as Terran/Vossk — station-to-station
        // deliveries, the Water pattern. Their two-member
        // dest pools (WaterStation + OilRig) retire with
        // the one-town arrays (see OceanTownsFor).
        private static readonly TownId[] OctopodOceanTowns = new TownId[]
        {
            TownId.OctopodWaterStation,
            TownId.OctopodWaterStationNorth, TownId.OctopodWaterStationEast, TownId.OctopodWaterStationWest,
            TownId.OctopodDeepStationNorth, TownId.OctopodDeepStationEast, TownId.OctopodDeepStationWest,
            TownId.OctopodDeepStationSouth, TownId.OctopodDeepStationAbyss,
            TownId.OctopodWaterStationFarNorth, TownId.OctopodDeepStationNorthEast,
            TownId.OctopodDeepStationNorthWest, TownId.OctopodDeepStationSouthEast,
            TownId.OctopodDeepStationSouthWest, TownId.OctopodDeepStationFarSouth
        };
        private static readonly TownId[] GreyOceanTowns = new TownId[]
        {
            TownId.GreyWaterStation,
            TownId.GreyWaterStationNorth, TownId.GreyWaterStationEast, TownId.GreyWaterStationWest,
            TownId.GreyDeepStationNorth, TownId.GreyDeepStationEast, TownId.GreyDeepStationWest,
            TownId.GreyDeepStationSouth, TownId.GreyDeepStationAbyss,
            TownId.GreyWaterStationFarNorth, TownId.GreyDeepStationNorthEast,
            TownId.GreyDeepStationNorthWest, TownId.GreyDeepStationSouthEast,
            TownId.GreyDeepStationSouthWest, TownId.GreyDeepStationFarSouth
        };
        private static readonly TownId[] BobolianOceanTowns = new TownId[]
        {
            TownId.BobolianWaterStation,
            TownId.BobolianWaterStationNorth, TownId.BobolianWaterStationEast, TownId.BobolianWaterStationWest,
            TownId.BobolianDeepStationNorth, TownId.BobolianDeepStationEast, TownId.BobolianDeepStationWest,
            TownId.BobolianDeepStationSouth, TownId.BobolianDeepStationAbyss,
            TownId.BobolianWaterStationFarNorth, TownId.BobolianDeepStationNorthEast,
            TownId.BobolianDeepStationNorthWest, TownId.BobolianDeepStationSouthEast,
            TownId.BobolianDeepStationSouthWest, TownId.BobolianDeepStationFarSouth
        };
        private static readonly TownId[] CetiOceanTowns = new TownId[]
        {
            TownId.CetiWaterStation,
            TownId.CetiWaterStationNorth, TownId.CetiWaterStationEast, TownId.CetiWaterStationWest,
            TownId.CetiDeepStationNorth, TownId.CetiDeepStationEast, TownId.CetiDeepStationWest,
            TownId.CetiDeepStationSouth, TownId.CetiDeepStationAbyss,
            TownId.CetiWaterStationFarNorth, TownId.CetiDeepStationNorthEast,
            TownId.CetiDeepStationNorthWest, TownId.CetiDeepStationSouthEast,
            TownId.CetiDeepStationSouthWest, TownId.CetiDeepStationFarSouth
        };
        private static readonly TownId[] LeonidOceanTowns = new TownId[]
        {
            TownId.LeonidWaterStation,
            TownId.LeonidWaterStationNorth, TownId.LeonidWaterStationEast, TownId.LeonidWaterStationWest,
            TownId.LeonidDeepStationNorth, TownId.LeonidDeepStationEast, TownId.LeonidDeepStationWest,
            TownId.LeonidDeepStationSouth, TownId.LeonidDeepStationAbyss,
            TownId.LeonidWaterStationFarNorth, TownId.LeonidDeepStationNorthEast,
            TownId.LeonidDeepStationNorthWest, TownId.LeonidDeepStationSouthEast,
            TownId.LeonidDeepStationSouthWest, TownId.LeonidDeepStationFarSouth
        };
        private static readonly TownId[] OccularOceanTowns = new TownId[]
        {
            TownId.OccularWaterStation,
            TownId.OccularWaterStationNorth, TownId.OccularWaterStationEast, TownId.OccularWaterStationWest,
            TownId.OccularDeepStationNorth, TownId.OccularDeepStationEast, TownId.OccularDeepStationWest,
            TownId.OccularDeepStationSouth, TownId.OccularDeepStationAbyss,
            TownId.OccularWaterStationFarNorth, TownId.OccularDeepStationNorthEast,
            TownId.OccularDeepStationNorthWest, TownId.OccularDeepStationSouthEast,
            TownId.OccularDeepStationSouthWest, TownId.OccularDeepStationFarSouth
        };
        private static readonly TownId[] OldOnesOceanTowns = new TownId[]
        {
            TownId.OldOnesWaterStation,
            TownId.OldOnesWaterStationNorth, TownId.OldOnesWaterStationEast, TownId.OldOnesWaterStationWest,
            TownId.OldOnesDeepStationNorth, TownId.OldOnesDeepStationEast, TownId.OldOnesDeepStationWest,
            TownId.OldOnesDeepStationSouth, TownId.OldOnesDeepStationAbyss,
            TownId.OldOnesWaterStationFarNorth, TownId.OldOnesDeepStationNorthEast,
            TownId.OldOnesDeepStationNorthWest, TownId.OldOnesDeepStationSouthEast,
            TownId.OldOnesDeepStationSouthWest, TownId.OldOnesDeepStationFarSouth
        };
        private static readonly TownId[] KaamoOceanTowns = new TownId[]
        {
            TownId.KaamoWaterStation,
            TownId.KaamoWaterStationNorth, TownId.KaamoWaterStationEast, TownId.KaamoWaterStationWest,
            TownId.KaamoDeepStationNorth, TownId.KaamoDeepStationEast, TownId.KaamoDeepStationWest,
            TownId.KaamoDeepStationSouth, TownId.KaamoDeepStationAbyss,
            TownId.KaamoWaterStationFarNorth, TownId.KaamoDeepStationNorthEast,
            TownId.KaamoDeepStationNorthWest, TownId.KaamoDeepStationSouthEast,
            TownId.KaamoDeepStationSouthWest, TownId.KaamoDeepStationFarSouth
        };

        // 2026-12-12 (build #377 — Sol planet worlds): the
        // seven Sol worlds build all 15 ocean stations like
        // Kaamo (main + 14 side/deep), so each gets the same
        // 15-town pool — station-to-station deliveries, the
        // Kaamo pattern. Private, like the Kaamo pool above;
        // same order (main WaterStation, N/E/W, Deep
        // N/E/W/S/Abyss, FarNorth, NE/NW/SE/SW, FarSouth).
        private static readonly TownId[] MercuryOceanTowns = new TownId[]
        {
            TownId.MercuryWaterStation,
            TownId.MercuryWaterStationNorth, TownId.MercuryWaterStationEast, TownId.MercuryWaterStationWest,
            TownId.MercuryDeepStationNorth, TownId.MercuryDeepStationEast, TownId.MercuryDeepStationWest,
            TownId.MercuryDeepStationSouth, TownId.MercuryDeepStationAbyss,
            TownId.MercuryWaterStationFarNorth, TownId.MercuryDeepStationNorthEast,
            TownId.MercuryDeepStationNorthWest, TownId.MercuryDeepStationSouthEast,
            TownId.MercuryDeepStationSouthWest, TownId.MercuryDeepStationFarSouth
        };
        private static readonly TownId[] VenusOceanTowns = new TownId[]
        {
            TownId.VenusWaterStation,
            TownId.VenusWaterStationNorth, TownId.VenusWaterStationEast, TownId.VenusWaterStationWest,
            TownId.VenusDeepStationNorth, TownId.VenusDeepStationEast, TownId.VenusDeepStationWest,
            TownId.VenusDeepStationSouth, TownId.VenusDeepStationAbyss,
            TownId.VenusWaterStationFarNorth, TownId.VenusDeepStationNorthEast,
            TownId.VenusDeepStationNorthWest, TownId.VenusDeepStationSouthEast,
            TownId.VenusDeepStationSouthWest, TownId.VenusDeepStationFarSouth
        };
        private static readonly TownId[] JupiterOceanTowns = new TownId[]
        {
            TownId.JupiterWaterStation,
            TownId.JupiterWaterStationNorth, TownId.JupiterWaterStationEast, TownId.JupiterWaterStationWest,
            TownId.JupiterDeepStationNorth, TownId.JupiterDeepStationEast, TownId.JupiterDeepStationWest,
            TownId.JupiterDeepStationSouth, TownId.JupiterDeepStationAbyss,
            TownId.JupiterWaterStationFarNorth, TownId.JupiterDeepStationNorthEast,
            TownId.JupiterDeepStationNorthWest, TownId.JupiterDeepStationSouthEast,
            TownId.JupiterDeepStationSouthWest, TownId.JupiterDeepStationFarSouth
        };
        private static readonly TownId[] SaturnOceanTowns = new TownId[]
        {
            TownId.SaturnWaterStation,
            TownId.SaturnWaterStationNorth, TownId.SaturnWaterStationEast, TownId.SaturnWaterStationWest,
            TownId.SaturnDeepStationNorth, TownId.SaturnDeepStationEast, TownId.SaturnDeepStationWest,
            TownId.SaturnDeepStationSouth, TownId.SaturnDeepStationAbyss,
            TownId.SaturnWaterStationFarNorth, TownId.SaturnDeepStationNorthEast,
            TownId.SaturnDeepStationNorthWest, TownId.SaturnDeepStationSouthEast,
            TownId.SaturnDeepStationSouthWest, TownId.SaturnDeepStationFarSouth
        };
        private static readonly TownId[] UranusOceanTowns = new TownId[]
        {
            TownId.UranusWaterStation,
            TownId.UranusWaterStationNorth, TownId.UranusWaterStationEast, TownId.UranusWaterStationWest,
            TownId.UranusDeepStationNorth, TownId.UranusDeepStationEast, TownId.UranusDeepStationWest,
            TownId.UranusDeepStationSouth, TownId.UranusDeepStationAbyss,
            TownId.UranusWaterStationFarNorth, TownId.UranusDeepStationNorthEast,
            TownId.UranusDeepStationNorthWest, TownId.UranusDeepStationSouthEast,
            TownId.UranusDeepStationSouthWest, TownId.UranusDeepStationFarSouth
        };
        private static readonly TownId[] NeptuneOceanTowns = new TownId[]
        {
            TownId.NeptuneWaterStation,
            TownId.NeptuneWaterStationNorth, TownId.NeptuneWaterStationEast, TownId.NeptuneWaterStationWest,
            TownId.NeptuneDeepStationNorth, TownId.NeptuneDeepStationEast, TownId.NeptuneDeepStationWest,
            TownId.NeptuneDeepStationSouth, TownId.NeptuneDeepStationAbyss,
            TownId.NeptuneWaterStationFarNorth, TownId.NeptuneDeepStationNorthEast,
            TownId.NeptuneDeepStationNorthWest, TownId.NeptuneDeepStationSouthEast,
            TownId.NeptuneDeepStationSouthWest, TownId.NeptuneDeepStationFarSouth
        };
        private static readonly TownId[] PlutoOceanTowns = new TownId[]
        {
            TownId.PlutoWaterStation,
            TownId.PlutoWaterStationNorth, TownId.PlutoWaterStationEast, TownId.PlutoWaterStationWest,
            TownId.PlutoDeepStationNorth, TownId.PlutoDeepStationEast, TownId.PlutoDeepStationWest,
            TownId.PlutoDeepStationSouth, TownId.PlutoDeepStationAbyss,
            TownId.PlutoWaterStationFarNorth, TownId.PlutoDeepStationNorthEast,
            TownId.PlutoDeepStationNorthWest, TownId.PlutoDeepStationSouthEast,
            TownId.PlutoDeepStationSouthWest, TownId.PlutoDeepStationFarSouth
        };

        // 2026-12-08 (build #296): Water is entirely water —
        // all 19 underwater stations are ocean towns, and the
        // dest pool is the stations themselves (deliveries run
        // station to station). The 3 dormant mine slots are NOT
        // in the pool — they have no hangar. Before this fix
        // Water boards were ground boards (Delivery to a Terran
        // town, an uncompletable bounty, a scan over dry land
        // that does not exist there).
        private static readonly TownId[] WaterOceanTowns = new TownId[]
        {
            TownId.WaterAbyss, TownId.WaterCoral, TownId.WaterReef,
            TownId.WaterKelp, TownId.WaterMarina, TownId.WaterLagoon,
            TownId.WaterAtoll, TownId.WaterNautilus, TownId.WaterBenthic,
            TownId.WaterShoal, TownId.WaterTrench, TownId.WaterMariana,
            TownId.WaterHydro, TownId.WaterPelagic, TownId.WaterHadal,
            TownId.WaterBrine, TownId.WaterVent, TownId.WaterChasm,
            TownId.WaterNadir
        };

        // 2026-12-15 (build #390 / v382 — Dune system): the
        // 28-slot ocean pool by slot arithmetic (5-13 + 22-27,
        // the Pluto pool's shape) — one helper serves all 24
        // Dune planets and Earth, which fell through to the
        // Terran pool before. Neither may route to Terran.
        private static readonly int[] OceanSlots28 = new int[]
        {
            5, 6, 7, 8, 9, 10, 11, 12, 13, 22, 23, 24, 25, 26, 27
        };

        private static TownId[] OceanPool28(int baseTown)
        {
            TownId[] pool = new TownId[OceanSlots28.Length];
            for (int i = 0; i < OceanSlots28.Length; i++)
            {
                pool[i] = (TownId)(baseTown + OceanSlots28[i]);
            }
            return pool;
        }

        private static bool IsOceanSlot28(int slot)
        {
            for (int i = 0; i < OceanSlots28.Length; i++)
            {
                if (OceanSlots28[i] == slot)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The ocean towns of one world — the dest pool for ocean boards (a Vossk board never sends the player to a Terran station).</summary>
        private static TownId[] OceanTownsFor(WorldId world)
        {
            if (WorldData.IsGenericPlanetWorld(world))
            {
                return OceanPool28((int)WorldData.GenericTown(world, 0));
            }
            if (world == WorldId.Earth) return OceanPool28(WorldData.EarthTownOffset);
            if (world == WorldId.Vossk) return VosskOceanTowns;
            if (world == WorldId.Nivelian) return NivelianOceanTowns;
            if (world == WorldId.Midorian) return MidorianOceanTowns;
            if (world == WorldId.Pirate) return PirateOceanTowns;
            if (world == WorldId.Vossk2) return Vossk2OceanTowns;
            if (world == WorldId.Nivelian2) return Nivelian2OceanTowns;
            if (world == WorldId.Midorian2) return Midorian2OceanTowns;
            if (world == WorldId.Pirate2) return Pirate2OceanTowns;
            if (world == WorldId.Octopod) return OctopodOceanTowns;
            if (world == WorldId.Grey) return GreyOceanTowns;
            if (world == WorldId.Bobolian) return BobolianOceanTowns;
            if (world == WorldId.Ceti) return CetiOceanTowns;
            if (world == WorldId.Leonid) return LeonidOceanTowns;
            if (world == WorldId.Occular) return OccularOceanTowns;
            if (world == WorldId.OldOnes) return OldOnesOceanTowns;
            if (world == WorldId.Kaamo) return KaamoOceanTowns;
            // 2026-12-12 (build #377 — Sol planet worlds).
            if (world == WorldId.Mercury) return MercuryOceanTowns;
            if (world == WorldId.Venus) return VenusOceanTowns;
            if (world == WorldId.Jupiter) return JupiterOceanTowns;
            if (world == WorldId.Saturn) return SaturnOceanTowns;
            if (world == WorldId.Uranus) return UranusOceanTowns;
            if (world == WorldId.Neptune) return NeptuneOceanTowns;
            if (world == WorldId.Pluto) return PlutoOceanTowns;
            if (world == WorldId.Water) return WaterOceanTowns;
            return OceanTowns;
        }

        public static bool IsOceanTown(TownId town)
        {
            // build #390: Dune/Earth ocean towns by slot.
            if (WorldData.IsGenericTown(town))
            {
                return IsOceanSlot28(WorldData.GenericTownSlot(town));
            }
            int ti = (int)town;
            if (ti >= WorldData.EarthTownOffset && ti < WorldData.EarthTownOffset + 28)
            {
                return IsOceanSlot28(ti - WorldData.EarthTownOffset);
            }
            for (int i = 0; i < OceanTowns.Length; i++)
            {
                if (OceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < VosskOceanTowns.Length; i++)
            {
                if (VosskOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < NivelianOceanTowns.Length; i++)
            {
                if (NivelianOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < MidorianOceanTowns.Length; i++)
            {
                if (MidorianOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < PirateOceanTowns.Length; i++)
            {
                if (PirateOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < Vossk2OceanTowns.Length; i++)
            {
                if (Vossk2OceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < Nivelian2OceanTowns.Length; i++)
            {
                if (Nivelian2OceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < Midorian2OceanTowns.Length; i++)
            {
                if (Midorian2OceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < Pirate2OceanTowns.Length; i++)
            {
                if (Pirate2OceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < OctopodOceanTowns.Length; i++)
            {
                if (OctopodOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < GreyOceanTowns.Length; i++)
            {
                if (GreyOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < BobolianOceanTowns.Length; i++)
            {
                if (BobolianOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < CetiOceanTowns.Length; i++)
            {
                if (CetiOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < LeonidOceanTowns.Length; i++)
            {
                if (LeonidOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < OccularOceanTowns.Length; i++)
            {
                if (OccularOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < OldOnesOceanTowns.Length; i++)
            {
                if (OldOnesOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < KaamoOceanTowns.Length; i++)
            {
                if (KaamoOceanTowns[i] == town)
                {
                    return true;
                }
            }
            // 2026-12-12 (build #377 — Sol planet worlds).
            for (int i = 0; i < MercuryOceanTowns.Length; i++)
            {
                if (MercuryOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < VenusOceanTowns.Length; i++)
            {
                if (VenusOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < JupiterOceanTowns.Length; i++)
            {
                if (JupiterOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < SaturnOceanTowns.Length; i++)
            {
                if (SaturnOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < UranusOceanTowns.Length; i++)
            {
                if (UranusOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < NeptuneOceanTowns.Length; i++)
            {
                if (NeptuneOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < PlutoOceanTowns.Length; i++)
            {
                if (PlutoOceanTowns[i] == town)
                {
                    return true;
                }
            }
            for (int i = 0; i < WaterOceanTowns.Length; i++)
            {
                if (WaterOceanTowns[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // Fish schools + whale grounds, copied from
        // AmbientCreatures.SpawnAll (never retyped positions):
        // schools by the bridge / over the trench / open ocean east,
        // whales deep over the trench / south-east.
        public static readonly Vector3[] FishGrounds = new Vector3[]
        {
            new Vector3(0f, -6f, -760f),
            new Vector3(-150f, -40f, -800f),
            new Vector3(300f, -8f, -900f)
        };

        public static readonly Vector3[] WhaleGrounds = new Vector3[]
        {
            new Vector3(-150f, -80f, -850f),
            new Vector3(200f, -100f, -900f)
        };

        // Specials (structure, not plot — design doc §6).
        public const string MercMissionId = "ocean_merc_for_a_day";
        public const string NautilusMissionId = "ocean_nautilus_hunt";
        public const int MercRequiredCompletions = 3;
        public const int NautilusReward = 1000;

        // The Nautilus hunt is offered at the four floating water
        // stations (the -1000 m hubs), not the deep stations — it
        // is a hub contract, like Jack Dawn handing it out at
        // Darhoven in Deep.
        // 2026-12-02 (galaxy map, build 18 — Vossk copy): the four
        // Vossk water stations offer it too (their hunt point sits
        // over the Vossk whale grounds, see MakeNautilusHunt).
        // 2026-12-08 (build #260): the three #257 worlds offer it
        // at their main WaterStation each (the only floating water
        // station they build).
        // 2026-12-08 (build #296 — per-world missions): the seven
        // #260 worlds and Kaamo offer it at their main
        // WaterStation each, and Water offers it at all 19 of its
        // underwater stations.
        // 2026-12-12 (build #377 — Sol planet worlds): the
        // seven Sol worlds offer it at their main WaterStation
        // each (the Kaamo precedent).
        // The hunt is a Scan over the
        // board world's own whale grounds (RandomGround), so it
        // is completable locally everywhere it is offered.
        public static bool IsNautilusOffered(TownId town)
        {
            // build #390: Dune/Earth main water stations (slot
            // 5) offer it too, the Sol/Kaamo precedent.
            if (WorldData.IsGenericTown(town) && WorldData.GenericTownSlot(town) == 5)
            {
                return true;
            }
            if ((int)town == WorldData.EarthTownOffset + 5)
            {
                return true;
            }
            return town == TownId.WaterStation
                || town == TownId.WaterStationNorth
                || town == TownId.WaterStationEast
                || town == TownId.WaterStationWest
                || town == TownId.VosskWaterStation
                || town == TownId.VosskWaterStationNorth
                || town == TownId.VosskWaterStationEast
                || town == TownId.VosskWaterStationWest
                || town == TownId.NivelianWaterStation
                || town == TownId.MidorianWaterStation
                || town == TownId.PirateWaterStation
                || town == TownId.OctopodWaterStation
                || town == TownId.GreyWaterStation
                || town == TownId.BobolianWaterStation
                || town == TownId.CetiWaterStation
                || town == TownId.LeonidWaterStation
                || town == TownId.OccularWaterStation
                || town == TownId.OldOnesWaterStation
                || town == TownId.KaamoWaterStation
                || town == TownId.MercuryWaterStation
                || town == TownId.VenusWaterStation
                || town == TownId.JupiterWaterStation
                || town == TownId.SaturnWaterStation
                || town == TownId.UranusWaterStation
                || town == TownId.NeptuneWaterStation
                || town == TownId.PlutoWaterStation
                || town == TownId.WaterAbyss
                || town == TownId.WaterCoral
                || town == TownId.WaterReef
                || town == TownId.WaterKelp
                || town == TownId.WaterMarina
                || town == TownId.WaterLagoon
                || town == TownId.WaterAtoll
                || town == TownId.WaterNautilus
                || town == TownId.WaterBenthic
                || town == TownId.WaterShoal
                || town == TownId.WaterTrench
                || town == TownId.WaterMariana
                || town == TownId.WaterHydro
                || town == TownId.WaterPelagic
                || town == TownId.WaterHadal
                || town == TownId.WaterBrine
                || town == TownId.WaterVent
                || town == TownId.WaterChasm
                || town == TownId.WaterNadir;
        }

        public static string DeepName(DeepType type)
        {
            switch (type)
            {
                case DeepType.Fishing: return "Fishing";
                case DeepType.Recovery: return "Recovery";
                case DeepType.Pirates: return "Pirates";
                case DeepType.Salvage: return "Salvage";
                case DeepType.Wanted: return "Wanted";
                case DeepType.JunkRemoval: return "Junk removal";
                case DeepType.Minefield: return "Minefield";
                case DeepType.Production: return "Production";
                case DeepType.Escort: return "Escort";
                case DeepType.Intercept: return "Intercept";
                case DeepType.Passenger: return "Passenger";
                case DeepType.DefendFishes: return "Defend fishes";
                case DeepType.AttackFishes: return "Attack fishes";
                case DeepType.Defence: return "Defence";
                case DeepType.StopSupplies: return "Stop supplies";
                default: return type.ToString();
            }
        }

        /// <summary>
        /// Deep §2.2: 1-8 freelance missions per station visit,
        /// regenerated every visit (MissionManager calls this from
        /// GenerateBoard, which bumps the visit count first, so the
        /// seeded RNG differs per visit). Types are sampled without
        /// replacement from the 15. The two specials are APPENDED
        /// after the roll, not counted in the 1-8.
        /// </summary>
        public static List<MissionTemplate> GenerateOceanBoard(TownId town, int visits,
            System.Random rng, MissionManager manager)
        {
            List<MissionTemplate> board = new List<MissionTemplate>();
            int count = 1 + rng.Next(8);

            List<DeepType> types = new List<DeepType>();
            for (int i = 0; i < 15; i++)
            {
                types.Add((DeepType)i);
            }
            // 2026-12-08 (build #296 — per-world missions):
            // the 8 bounty Deep types (Pirates, Salvage, Wanted,
            // Escort, Intercept, DefendFishes, Defence, Stop
            // Supplies) all complete through OnRaiderKilled,
            // which now counts only kills in the board's own
            // world — and only Terran has local raiders. In any
            // other world's ocean board those 8 would be
            // uncompletable (a Vossk Pirates mission could only
            // complete on a Terran raider kill), so they are not
            // offered there. The board then draws from the 7
            // non-bounty types, so the count is clamped to what
            // is available (1-8 freelance asked, at most 7 here).
            // Terran boards are unchanged (all 15 types).
            if (!MissionManager.WorldHasBountyTargets(WorldData.WorldOf(town)))
            {
                types.RemoveAll(IsBountyType);
                if (count > types.Count)
                {
                    count = types.Count;
                }
            }
            for (int i = types.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                DeepType tmp = types[i];
                types[i] = types[j];
                types[j] = tmp;
            }
            for (int i = 0; i < count; i++)
            {
                board.Add(MakeOceanMission(types[i], town, visits, i, rng));
            }

            // Nautilus hunt: hub special, once until completed.
            if (IsNautilusOffered(town) && manager != null
                && !manager.IsMissionCompleted(NautilusMissionId)
                && !manager.IsMissionActive(NautilusMissionId))
            {
                board.Add(MakeNautilusHunt(town, visits, rng));
            }

            // "Merc for a day": Deep story step 3 — the gate is 3
            // completed ocean job-board missions, tracked by the
            // manager from completed ids (no save-shape change).
            // 2026-12-08 (build #296): the contract itself is a
            // bounty (destroy 3 raiders), so it is offered only
            // where raiders exist to kill — Terran. Anywhere else
            // it would be an uncompletable special.
            if (manager != null
                && MissionManager.WorldHasBountyTargets(WorldData.WorldOf(town))
                && manager.OceanMissionsCompleted >= MercRequiredCompletions
                && !manager.IsMissionCompleted(MercMissionId)
                && !manager.IsMissionActive(MercMissionId))
            {
                board.Add(MakeMercForADay(town, visits, rng));
            }

            return board;
        }

        /// <summary>Whether a Deep freelance type completes
        /// through OnRaiderKilled (a Bounty) — see
        /// GenerateOceanBoard. The other 7 types are Scan or
        /// Delivery and complete locally in every world.</summary>
        private static bool IsBountyType(DeepType type)
        {
            return type == DeepType.Pirates
                || type == DeepType.Salvage
                || type == DeepType.Wanted
                || type == DeepType.Escort
                || type == DeepType.Intercept
                || type == DeepType.DefendFishes
                || type == DeepType.Defence
                || type == DeepType.StopSupplies;
        }

        /// <summary>Board meta line: type + fee + salary + difficulty.</summary>
        public static string BoardMeta(MissionTemplate template)
        {
            string fee = template.deposit > 0
                ? "Fee " + template.deposit + " cr"
                : "No fee";
            string difficulty = template.difficulty > 0
                ? "Difficulty " + template.difficulty + "/5"
                : "Difficulty -";
            return MissionText.TypeName(template.type) + "  •  " + fee
                + "  •  Salary " + template.reward + " cr  •  " + difficulty;
        }

        // ---------- per-type builders ----------

        private static MissionTemplate MakeOceanMission(DeepType type, TownId town,
            int visits, int slot, System.Random rng)
        {
            string id = "ocean_" + (int)town + "_" + visits + "_" + slot + "_"
                + DeepName(type).Replace(" ", "").ToLower();
            TownId dest = town;
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
            // dest pool is the BOARD town's world's ocean towns.
            TownId[] destPool = OceanTownsFor(WorldData.WorldOf(town));
            while (dest == town)
            {
                dest = destPool[rng.Next(destPool.Length)];
            }

            MissionTemplate template;
            switch (type)
            {
                case DeepType.Fishing:
                    // main_lang:179 "You must provide me with a
                    // specified amount of sea creatures." No catch
                    // system exists yet, so this is a grounds sweep
                    // (Scan): hold in the school while the lines
                    // are out. Target = a fish school.
                    template = MakeScan(id, town, dest, RandomGround(FishGrounds, town, rng),
                        400, "Fishing: work the grounds",
                        "You must provide me with a specified amount of sea creatures. "
                        + "Work the fishing grounds — hold position in the school while the lines are out.");
                    break;

                case DeepType.Recovery:
                    // main_lang:180 "Hunt down and destroy a
                    // particular ship. I want you to salvage its
                    // cargo and deliver it to me." Delivery of the
                    // salvaged cargo (Scrap) to the client station.
                    template = MakeDelivery(id, town, dest, CommodityId.Scrap,
                        rng.Next(3, 7), "Recovery: salvage the wreck",
                        "Hunt down the wreck and salvage its cargo — deliver it to the hangar in "
                        + MissionText.TownName(dest) + ".");
                    break;

                case DeepType.Pirates:
                    // main_lang:181 "Search and destroy all pirates
                    // near #." Bounty at a point near the station;
                    // kills count anywhere (raiders spawn on land).
                    template = MakeBounty(id, town, dest, rng.Next(2, 6), 400, 200, rng,
                        "Pirates: clear the raiders near " + MissionText.TownName(dest),
                        "Search and destroy all pirates near " + MissionText.TownName(dest) + ".");
                    break;

                case DeepType.Salvage:
                    // main_lang:182 "A hostage needs to be rescued.
                    // Track down and destroy the kidnapper's ship
                    // and save the person in its cargo bay."
                    // Single-target bounty: the kidnapper's ship.
                    template = MakeBounty(id, town, dest, 1, 900, 0, rng,
                        "Salvage: rescue the hostage",
                        "A hostage needs to be rescued. Track down and destroy the kidnapper's ship "
                        + "and save the person in its cargo bay.");
                    break;

                case DeepType.Wanted:
                    // main_lang:183 "Destroy the ship of a wanted
                    // criminal to receive a bounty from me."
                    template = MakeBounty(id, town, dest, 1, 1000, 0, rng,
                        "Wanted: destroy the criminal's ship",
                        "Destroy the ship of a wanted criminal to receive a bounty. One ship, no survivors' tales.");
                    break;

                case DeepType.JunkRemoval:
                    // main_lang:184 "Get rid of all junk near #."
                    // No junk entities exist: a Scan sweep of the
                    // field (hold while the scoops clear it).
                    template = MakeScan(id, town, dest, OceanPointNear(dest, rng),
                        400, "Junk removal: clear the field near " + MissionText.TownName(dest),
                        "Get rid of all junk near " + MissionText.TownName(dest)
                        + " — hold in the field while the scoops clear it.");
                    break;

                case DeepType.Minefield:
                    // main_lang:185 "I want you to disarm a
                    // minefield. Travel to # and be sure not to
                    // leave back one single mine." + main_lang:200
                    // "mines are only vulnerable when you get close
                    // to them" — the Scan radius IS the close
                    // approach. No mines exist yet: a sweep at the
                    // field point.
                    template = MakeScan(id, town, dest, OceanPointNear(dest, rng),
                        600, "Minefield: disarm the field near " + MissionText.TownName(dest),
                        "I want you to disarm a minefield near " + MissionText.TownName(dest)
                        + " — get close and hold position while the disarm runs. Leave back not one single mine.");
                    break;

                case DeepType.Production:
                    // main_lang:186 "I am in need of a certain
                    // product. You have to produce it and deliver
                    // it to me." No production system exists, so
                    // this is a Delivery of the finished run
                    // (Machine Parts) to the client station.
                    template = MakeDelivery(id, town, dest, CommodityId.MachineParts,
                        rng.Next(3, 7), "Production: deliver the finished run",
                        "I am in need of a certain product. Deliver the finished run to the hangar in "
                        + MissionText.TownName(dest) + ".");
                    break;

                case DeepType.Escort:
                    // main_lang:187 "I need you to escort a convoy.
                    // Keep away any attackers and defend our ships!"
                    // No convoy entities exist: Bounty on the route.
                    template = MakeBounty(id, town, dest, rng.Next(2, 5), 400, 200, rng,
                        "Escort: guard the convoy to " + MissionText.TownName(dest),
                        "Escort a convoy to " + MissionText.TownName(dest)
                        + ". Keep away any attackers and defend our ships!");
                    break;

                case DeepType.Intercept:
                    // main_lang:188 "I want you to launch an assault
                    // on a hostile convoy. Destroy all major enemy
                    // ships in it."
                    template = MakeBounty(id, town, dest, rng.Next(2, 5), 500, 200, rng,
                        "Intercept: hit the hostile convoy near " + MissionText.TownName(dest),
                        "Launch an assault on a hostile convoy near " + MissionText.TownName(dest)
                        + ". Destroy all major enemy ships in it.");
                    break;

                case DeepType.Passenger:
                    // main_lang:189 "Convey a passenger from here to
                    // #. Make absolutely sure you meet all my
                    // requirements." Scan at the destination pad:
                    // arrive and hold 3 s while the passenger
                    // transfers (no arrival flag in the save shape).
                    int passengers = rng.Next(1, 7);
                    template = MakeScan(id, town, dest, WorldData.TownPos(dest),
                        500, "Passenger: ferry " + passengers
                            + (passengers == 1 ? " passenger" : " passengers")
                            + " to " + MissionText.TownName(dest),
                        "Convey " + passengers
                        + (passengers == 1 ? " passenger" : " passengers")
                        + " from here to " + MissionText.TownName(dest)
                        + ". Requires cabin capacity for " + passengers
                        + ". Dock at the station pad and hold position while the passengers transfer.");
                    template.passengers = passengers;
                    break;

                case DeepType.DefendFishes:
                    // main_lang:190 "You must defend a certain
                    // species of sea creatures for me. You must
                    // ensure that # % of them survive." Fish cannot
                    // die (no health), so the threat is the raiders:
                    // Bounty at the school.
                    template = MakeBountyAt(id, town, dest, RandomGround(FishGrounds, town, rng),
                        rng.Next(2, 5), 400, 200,
                        "Defend fishes: guard the schools",
                        "You must defend the sea creatures in the fishing grounds — destroy the raiders "
                        + "threatening the schools and make sure they survive.");
                    break;

                case DeepType.AttackFishes:
                    // main_lang:191 "Kill all sea creatures of a
                    // certain kind near #." Creatures cannot be
                    // killed (no health/colliders), so this is a
                    // cull sweep (Scan) at the school until a catch
                    // system lands.
                    template = MakeScan(id, town, dest, RandomGround(FishGrounds, town, rng),
                        400, "Attack fishes: cull the grounds",
                        "Kill all sea creatures of a certain kind in the fishing grounds — sweep the grounds "
                        + "and hold position while the cull runs.");
                    break;

                case DeepType.Defence:
                    // main_lang:192 "Defend the supply capsules
                    // against attacks from the Aquarians. A certain
                    // number of capsules need to remain intact."
                    // No capsules/Aquarians exist: Bounty defending
                    // the station itself.
                    template = MakeBountyAt(id, town, dest, WorldData.TownPos(town),
                        rng.Next(3, 6), 400, 200,
                        "Defence: hold " + MissionText.TownName(town),
                        "Defend the station against attack — destroy the raiders before they break through. "
                        + "The station must remain intact.");
                    break;

                default: // StopSupplies
                    // main_lang:193 "You must attack colonist supply
                    // capsules for me. A certain number of them have
                    // to be destroyed." No capsules exist: Bounty on
                    // the raiders running the supplies.
                    template = MakeBounty(id, town, dest, rng.Next(2, 5), 500, 200, rng,
                        "Stop supplies: cut the run to " + MissionText.TownName(dest),
                        "Attack the supply run to " + MissionText.TownName(dest)
                        + " — destroy the raiders running the supplies.");
                    break;
            }
            return template;
        }

        // ---------- specials ----------

        private static MissionTemplate MakeNautilusHunt(TownId town, int visits, System.Random rng)
        {
            // Deep story step 2 (§2.1): "Nautilus hunt (Jack Dawn):
            // nautiluses blocking convoy routes near Darhoven; kill
            // OR catch them; 1,000 $ reward. This is a mission, not
            // a single boss fight." NO boss entity is built.
            // Groundfire has no nautilus ambient — the closest large
            // creature is the Whale, so the hunt point sits over the
            // whale grounds in the deep trench. No catch system
            // exists yet, so the hunt is a grounds sweep (Scan);
            // when catching lands it becomes a catch-count mission.
            Vector3 grounds = RandomGround(WhaleGrounds, town, rng);
            MissionTemplate template = new MissionTemplate(NautilusMissionId, MissionType.Scan,
                town, town, CommodityId.Scrap, 1,
                MissionManager.ApplyReputationMultiplier(NautilusReward),
                grounds, false, 0);
            template.title = "Nautilus Hunt — Clear the Convoy Route";
            template.description = "Nautiluses are blocking the convoy routes through the deep trench. "
                + "Sweep the grounds where the big ones swim and clear the route. Reward 1,000 cr.";
            template.deposit = 0;
            template.difficulty = 4;
            template.isSpecial = true;
            return template;
        }

        private static MissionTemplate MakeMercForADay(TownId town, int visits, System.Random rng)
        {
            // Deep story step 3 (§2.1): '"Merc for a day": complete
            // 3 job-board missions to prove abilities.' The gate
            // (3 completions) is the mission's precondition; the
            // contract itself is a merc-rate bounty.
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
            // dest pool is the board town's world's ocean towns
            // (see MakeOceanMission). The 3-completion gate stays
            // shared across worlds (OceanMissionsCompleted counts
            // ocean_ ids, which are town-scoped already).
            TownId[] destPool = OceanTownsFor(WorldData.WorldOf(town));
            TownId dest = town;
            while (dest == town)
            {
                dest = destPool[rng.Next(destPool.Length)];
            }
            MissionTemplate template = MakeBounty(MercMissionId, town, dest, 3, 900, 200, rng,
                "Merc for a Day",
                "Three ocean contracts done — you've proved yourself. One merc job at merc rates: "
                + "destroy 3 raiders threatening the convoy route to " + MissionText.TownName(dest) + ".");
            template.isSpecial = true;
            return template;
        }

        // ---------- builders (ocean reward scale x2 over land) ----------

        private static MissionTemplate MakeDelivery(string id, TownId from, TownId to,
            CommodityId commodity, int qty, string title, string description)
        {
            int reward = MissionManager.ApplyReputationMultiplier(300 + 40 * qty);
            MissionTemplate template = new MissionTemplate(id, MissionType.Delivery,
                from, to, commodity, qty, reward, WorldData.TownPos(to), false, 0);
            template.title = title;
            template.description = description;
            Finish(template);
            return template;
        }

        private static MissionTemplate MakeBounty(string id, TownId from, TownId to,
            int count, int baseReward, int perKill, System.Random rng,
            string title, string description)
        {
            return MakeBountyAt(id, from, to, OceanPointNear(to, rng),
                count, baseReward, perKill, title, description);
        }

        private static MissionTemplate MakeBountyAt(string id, TownId from, TownId to,
            Vector3 huntPoint, int count, int baseReward, int perKill,
            string title, string description)
        {
            int reward = MissionManager.ApplyReputationMultiplier(baseReward + perKill * count);
            MissionTemplate template = new MissionTemplate(id, MissionType.Bounty,
                from, to, CommodityId.Scrap, count, reward, huntPoint, false, 0);
            template.qty = count;
            template.title = title;
            template.description = description;
            Finish(template);
            return template;
        }

        private static MissionTemplate MakeScan(string id, TownId from, TownId to,
            Vector3 point, int baseReward, string title, string description)
        {
            int reward = MissionManager.ApplyReputationMultiplier(baseReward);
            MissionTemplate template = new MissionTemplate(id, MissionType.Scan,
                from, to, CommodityId.Scrap, 1, reward, point, false, 0);
            template.title = title;
            template.description = description;
            Finish(template);
            return template;
        }

        // Fee = ~20% of the salary, rounded down to 10 cr, min 50 cr
        // (0 for the specials that carry no fee). Difficulty from
        // the salary band — display only.
        private static void Finish(MissionTemplate template)
        {
            template.deposit = Mathf.Max(50, (template.reward / 5 / 10) * 10);
            template.difficulty = DifficultyForReward(template.reward);
            template.isSpecial = false;
        }

        private static int DifficultyForReward(int reward)
        {
            if (reward < 450) return 1;
            if (reward < 700) return 2;
            if (reward < 1100) return 3;
            if (reward < 1800) return 4;
            return 5;
        }

        private static Vector3 OceanPointNear(TownId station, System.Random rng)
        {
            Vector3 p = WorldData.TownPos(station);
            return new Vector3(
                p.x + (float)(rng.NextDouble() * 200.0 - 100.0),
                p.y,
                p.z + (float)(rng.NextDouble() * 200.0 - 100.0));
        }

        /// <summary>
        /// 2026-12-02 (galaxy map, build 18 — Vossk copy): a random
        /// fish/whale ground for the BOARD town's world — the
        /// grounds arrays are Terran coords; a Vossk board's hunt
        /// sits over the Vossk schools (+20,000 m X), not the
        /// Terran ones 20 km away.
        /// 2026-12-08 (build #260): the offset is the board world's
        /// own (WorldOffsetFor covers all seven worlds) — before
        /// this fix only Vossk was offset, so a Nivelian/Midorian/
        /// Pirate board's grounds sat in the Terran ocean 80–120 km
        /// away.
        /// </summary>
        private static Vector3 RandomGround(Vector3[] grounds, TownId boardTown, System.Random rng)
        {
            Vector3 p = grounds[rng.Next(grounds.Length)];
            p.x += WorldData.WorldOffsetFor(WorldData.WorldOf(boardTown));
            return p;
        }
    }
}
