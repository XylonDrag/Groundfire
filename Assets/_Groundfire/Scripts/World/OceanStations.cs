// Groundfire — ocean stations on all sides (2026-11-30, Jesse:
// new ground regions + ocean on all sides + a station on each
// side, plus more stations UNDER the water at varying depths).
//
// Fourteen stations (positions from WorldData — never retyped here):
//   Floating at -1000 m (same build as OceanBuilder.BuildWaterStation:
//   40x40 m pad slab, habitat dome OFF the pad, walkway, dock tower
//   + beacon, perimeter neon, GarageZone radius 15):
//     WaterStationNorth (0, -1000, 4000)
//     WaterStationEast  (4000, -1000, 1000)
//     WaterStationWest  (-4000, -1000, 1000)
//   Underwater at varying depths (same floating-platform build,
//   pads at their depths; bowls/trench already carved by
//   TerrainGenerator.OceanCarve — nothing is carved here):
//     DeepStationNorth  (-1000, -150, 4200)   bare, no gear
//     DeepStationEast   (4200, -3000, 0)      bare
//     DeepStationWest   (-4200, -8000, 2000)  Ballistic armour
//     DeepStationSouth  (-150, -15000, -950)  Crust armour (trench shaft)
//     DeepStationAbyss  (-150, -25000, -950)  Repulsor (trench shaft)
//
//   2026-12-07 (build #253 — Jesse: more stations under the
//   water, spread out into the ocean): six more per water
//   world, 4000+ m out from the land rect on every side:
//     WaterStationFarNorth (0, -500, 8500)       bare
//     DeepStationNorthEast (7000, -1500, 6500)   bare
//     DeepStationNorthWest (-7000, -3000, 6500)  bare
//     DeepStationSouthEast (7000, -8000, -4500)  Ballistic armour
//     DeepStationSouthWest (-7000, -15000, -4500) Crust armour
//     DeepStationFarSouth  (0, -25000, -6000)   Repulsor
//
// Wiring (all in the station agent's own files):
//   * TryDeckHeight below: one entry per pad (40x40 m, pad Y).
//     OceanBuilder.TryDeckHeight already calls it — that is what
//     makes DiveFloorY deck-aware and lets vehicles land on the pads.
//   * Ensure()/Awake: builds all fourteen stations, each with a
//     GarageZone trigger (radius 15) on its pad. OceanBuilder.Awake
//     does NOT call OceanStations.Ensure() yet (checked 2026-11-30),
//     so this file self-bootstraps via RuntimeInitializeOnLoadMethod
//     (DiveLights pattern) as a fallback — the instance check in
//     Ensure() makes a later Awake call a no-op, so the stations
//     are never built twice.
//   * Hangar environment: polls like OceanBuilder.UpdateEnvironment
//     and sets HangarEnvironment.Underwater near these pads,
//     resetting only what it sets (see UpdateEnvironment below).
//     [DefaultExecutionOrder(100)] runs this poller AFTER
//     OceanBuilder's (order 0): OceanBuilder resets Underwater ->
//     Ground when the player leaves the SOUTH pad, which would
//     otherwise clobber this poller's value while the player is
//     at one of THESE pads; running last, this poller re-asserts
//     Underwater in the same frame. The pads are kilometres apart,
//     so the two pollers never fight over the same pad.
//   * Autopilot: TargetLockSystem.BuildStationList enumerates live
//     GarageZone components, so the stations appear automatically;
//     its name switch + Water route are generalised there.
//   * Economy: EconomyManager arrays grow 6 -> 14, CommodityData
//     maps the new towns onto the WaterStation price column.
//   * Names: GarageUI town-name switch + MissionData.TownName.
//   * Submarines: VehicleData.IsStockedAt stocks the subs at every
//     garage (2026-12-01 Jesse: Deep subs at all hangars), including
//     all fifteen underwater garages (build #253: nine + six new).
//   * GarageZone is town-agnostic (OpenGarage + autosave +
//     PlayWelcomeHome flow through for any TownId), and
//     SaveData.currentTown stores TownId as int, so appending
//     TownIds is save-safe.
//
//   * WATCH — trench kilometre markers (NOT this file's to fix):
//     OceanBuilder.BuildGuideBeacons puts a glowing sphere every
//     1000 m down the shaft at x -138, z -950. The -15000 m (km 15)
//     and -25000 m (km 25) markers fall INSIDE the DeepStationSouth
//     / DeepStationAbyss pads (x -170..-130, z -970..-930) —
//     inside the pad slab itself. Shift those two markers clear
//     of the pads (e.g. x -138 -> -195, 25 m west of the pad edge,
//     same z/y) before the pads are play-tested.
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    [DefaultExecutionOrder(100)]
    public class OceanStations : MonoBehaviour
    {
        private static OceanStations instance;
        private bool built;

        // The fourteen stations: town + pad centre (WorldData — the
        // single source of truth for positions, never retyped).
        private struct StationDef
        {
            public TownId Town;
            public Vector3 Pos;
            public StationDef(TownId town, Vector3 pos)
            {
                Town = town;
                Pos = pos;
            }
        }

        private static readonly StationDef[] Stations = new StationDef[]
        {
            new StationDef(TownId.WaterStationNorth, WorldData.WaterStationNorthPos),
            new StationDef(TownId.WaterStationEast, WorldData.WaterStationEastPos),
            new StationDef(TownId.WaterStationWest, WorldData.WaterStationWestPos),
            new StationDef(TownId.DeepStationNorth, WorldData.DeepStationNorthPos),
            new StationDef(TownId.DeepStationEast, WorldData.DeepStationEastPos),
            new StationDef(TownId.DeepStationWest, WorldData.DeepStationWestPos),
            new StationDef(TownId.DeepStationSouth, WorldData.DeepStationSouthPos),
            new StationDef(TownId.DeepStationAbyss, WorldData.DeepStationAbyssPos),
            // 2026-12-07 (build #253): six more stations, spread
            // out into the expanded ocean (positions from WorldData).
            new StationDef(TownId.WaterStationFarNorth, WorldData.WaterStationFarNorthPos),
            new StationDef(TownId.DeepStationNorthEast, WorldData.DeepStationNorthEastPos),
            new StationDef(TownId.DeepStationNorthWest, WorldData.DeepStationNorthWestPos),
            new StationDef(TownId.DeepStationSouthEast, WorldData.DeepStationSouthEastPos),
            new StationDef(TownId.DeepStationSouthWest, WorldData.DeepStationSouthWestPos),
            new StationDef(TownId.DeepStationFarSouth, WorldData.DeepStationFarSouthPos),
        };

        // 2026-12-02 (galaxy map, build 17 — Vossk copy): the same
        // fourteen stations at +20,000 m X (positions are the Terran
        // positions + WorldOffset — the same rule TownPos uses for
        // the Vossk towns). Same build, same palette (build 5
        // greens them); built lazily by EnsureVossk.
        private static readonly StationDef[] VosskStations = new StationDef[]
        {
            new StationDef(TownId.VosskWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.WorldOffset),
            new StationDef(TownId.VosskWaterStationEast, WorldData.WaterStationEastPos + WorldData.WorldOffset),
            new StationDef(TownId.VosskWaterStationWest, WorldData.WaterStationWestPos + WorldData.WorldOffset),
            new StationDef(TownId.VosskDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.WorldOffset),
            new StationDef(TownId.VosskDeepStationEast, WorldData.DeepStationEastPos + WorldData.WorldOffset),
            new StationDef(TownId.VosskDeepStationWest, WorldData.DeepStationWestPos + WorldData.WorldOffset),
            new StationDef(TownId.VosskDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.WorldOffset),
            new StationDef(TownId.VosskDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.WorldOffset),
            // 2026-12-07 (build #253): the six new Vossk stations
            // (TownIds 94-99) — same positions as their Terran
            // twins + WorldOffset.
            new StationDef(TownId.VosskWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.WorldOffset),
            new StationDef(TownId.VosskDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.WorldOffset),
            new StationDef(TownId.VosskDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.WorldOffset),
            new StationDef(TownId.VosskDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.WorldOffset),
            new StationDef(TownId.VosskDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.WorldOffset),
            new StationDef(TownId.VosskDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.WorldOffset),
        };

        // 2026-12-08 (build #260): the same eight side/deep
        // stations at
        // +140,000 m X (positions are the Terran positions
        // + OctopodOffset — the same rule TownPos uses for the
        // Octopod towns). Same build, same palette (ThemeColor's
        // Octopod branch greens/blues them per world). NOTE: #257
        // added NO per-world Ensure to this file (Nivelian /
        // Midorian / Pirate have none — DeepOceanMissions and
        // WorldMapUI both note the gap), so the seven #260
        // Ensure<World> methods below are the FIRST per-new-world
        // entries here; they follow the EnsureVossk pattern
        // exactly. Wiring (which coordinator calls them) is the
        // landing agent's call — the #260 coordinators follow the
        // #257 8-step list, which has no OceanStations step.
        private static readonly StationDef[] OctopodStations = new StationDef[]
        {
            new StationDef(TownId.OctopodWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.OctopodOffset),
            new StationDef(TownId.OctopodWaterStationEast, WorldData.WaterStationEastPos + WorldData.OctopodOffset),
            new StationDef(TownId.OctopodWaterStationWest, WorldData.WaterStationWestPos + WorldData.OctopodOffset),
            new StationDef(TownId.OctopodDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.OctopodOffset),
            new StationDef(TownId.OctopodDeepStationEast, WorldData.DeepStationEastPos + WorldData.OctopodOffset),
            new StationDef(TownId.OctopodDeepStationWest, WorldData.DeepStationWestPos + WorldData.OctopodOffset),
            new StationDef(TownId.OctopodDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.OctopodOffset),
            new StationDef(TownId.OctopodDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.OctopodOffset),
            // 2026-12-08 (build #306): the six #253 stations
            // — same positions as their Terran twins + OctopodOffset.
            new StationDef(TownId.OctopodWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.OctopodOffset),
            new StationDef(TownId.OctopodDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.OctopodOffset),
            new StationDef(TownId.OctopodDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.OctopodOffset),
            new StationDef(TownId.OctopodDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.OctopodOffset),
            new StationDef(TownId.OctopodDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.OctopodOffset),
            new StationDef(TownId.OctopodDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.OctopodOffset),
        };

        // 2026-12-08 (build #260): the same eight side/deep
        // stations at
        // +160,000 m X (positions are the Terran positions
        // + GreyOffset — the same rule TownPos uses for the
        // Grey towns). Same build, same palette (ThemeColor's
        // Grey branch greens/blues them per world). NOTE: #257
        // added NO per-world Ensure to this file (Nivelian /
        // Midorian / Pirate have none — DeepOceanMissions and
        // WorldMapUI both note the gap), so the seven #260
        // Ensure<World> methods below are the FIRST per-new-world
        // entries here; they follow the EnsureVossk pattern
        // exactly. Wiring (which coordinator calls them) is the
        // landing agent's call — the #260 coordinators follow the
        // #257 8-step list, which has no OceanStations step.
        private static readonly StationDef[] GreyStations = new StationDef[]
        {
            new StationDef(TownId.GreyWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.GreyOffset),
            new StationDef(TownId.GreyWaterStationEast, WorldData.WaterStationEastPos + WorldData.GreyOffset),
            new StationDef(TownId.GreyWaterStationWest, WorldData.WaterStationWestPos + WorldData.GreyOffset),
            new StationDef(TownId.GreyDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.GreyOffset),
            new StationDef(TownId.GreyDeepStationEast, WorldData.DeepStationEastPos + WorldData.GreyOffset),
            new StationDef(TownId.GreyDeepStationWest, WorldData.DeepStationWestPos + WorldData.GreyOffset),
            new StationDef(TownId.GreyDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.GreyOffset),
            new StationDef(TownId.GreyDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.GreyOffset),
            // 2026-12-08 (build #306): the six #253 stations
            // — same positions as their Terran twins + GreyOffset.
            new StationDef(TownId.GreyWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.GreyOffset),
            new StationDef(TownId.GreyDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.GreyOffset),
            new StationDef(TownId.GreyDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.GreyOffset),
            new StationDef(TownId.GreyDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.GreyOffset),
            new StationDef(TownId.GreyDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.GreyOffset),
            new StationDef(TownId.GreyDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.GreyOffset),
        };

        // 2026-12-08 (build #260): the same eight side/deep
        // stations at
        // +180,000 m X (positions are the Terran positions
        // + BobolianOffset — the same rule TownPos uses for the
        // Bobolian towns). Same build, same palette (ThemeColor's
        // Bobolian branch greens/blues them per world). NOTE: #257
        // added NO per-world Ensure to this file (Nivelian /
        // Midorian / Pirate have none — DeepOceanMissions and
        // WorldMapUI both note the gap), so the seven #260
        // Ensure<World> methods below are the FIRST per-new-world
        // entries here; they follow the EnsureVossk pattern
        // exactly. Wiring (which coordinator calls them) is the
        // landing agent's call — the #260 coordinators follow the
        // #257 8-step list, which has no OceanStations step.
        private static readonly StationDef[] BobolianStations = new StationDef[]
        {
            new StationDef(TownId.BobolianWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.BobolianOffset),
            new StationDef(TownId.BobolianWaterStationEast, WorldData.WaterStationEastPos + WorldData.BobolianOffset),
            new StationDef(TownId.BobolianWaterStationWest, WorldData.WaterStationWestPos + WorldData.BobolianOffset),
            new StationDef(TownId.BobolianDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.BobolianOffset),
            new StationDef(TownId.BobolianDeepStationEast, WorldData.DeepStationEastPos + WorldData.BobolianOffset),
            new StationDef(TownId.BobolianDeepStationWest, WorldData.DeepStationWestPos + WorldData.BobolianOffset),
            new StationDef(TownId.BobolianDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.BobolianOffset),
            new StationDef(TownId.BobolianDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.BobolianOffset),
            // 2026-12-08 (build #306): the six #253 stations
            // — same positions as their Terran twins + BobolianOffset.
            new StationDef(TownId.BobolianWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.BobolianOffset),
            new StationDef(TownId.BobolianDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.BobolianOffset),
            new StationDef(TownId.BobolianDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.BobolianOffset),
            new StationDef(TownId.BobolianDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.BobolianOffset),
            new StationDef(TownId.BobolianDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.BobolianOffset),
            new StationDef(TownId.BobolianDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.BobolianOffset),
        };

        // 2026-12-08 (build #260): the same eight side/deep
        // stations at
        // +200,000 m X (positions are the Terran positions
        // + CetiOffset — the same rule TownPos uses for the
        // Ceti towns). Same build, same palette (ThemeColor's
        // Ceti branch greens/blues them per world). NOTE: #257
        // added NO per-world Ensure to this file (Nivelian /
        // Midorian / Pirate have none — DeepOceanMissions and
        // WorldMapUI both note the gap), so the seven #260
        // Ensure<World> methods below are the FIRST per-new-world
        // entries here; they follow the EnsureVossk pattern
        // exactly. Wiring (which coordinator calls them) is the
        // landing agent's call — the #260 coordinators follow the
        // #257 8-step list, which has no OceanStations step.
        private static readonly StationDef[] CetiStations = new StationDef[]
        {
            new StationDef(TownId.CetiWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.CetiOffset),
            new StationDef(TownId.CetiWaterStationEast, WorldData.WaterStationEastPos + WorldData.CetiOffset),
            new StationDef(TownId.CetiWaterStationWest, WorldData.WaterStationWestPos + WorldData.CetiOffset),
            new StationDef(TownId.CetiDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.CetiOffset),
            new StationDef(TownId.CetiDeepStationEast, WorldData.DeepStationEastPos + WorldData.CetiOffset),
            new StationDef(TownId.CetiDeepStationWest, WorldData.DeepStationWestPos + WorldData.CetiOffset),
            new StationDef(TownId.CetiDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.CetiOffset),
            new StationDef(TownId.CetiDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.CetiOffset),
            // 2026-12-08 (build #306): the six #253 stations
            // — same positions as their Terran twins + CetiOffset.
            new StationDef(TownId.CetiWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.CetiOffset),
            new StationDef(TownId.CetiDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.CetiOffset),
            new StationDef(TownId.CetiDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.CetiOffset),
            new StationDef(TownId.CetiDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.CetiOffset),
            new StationDef(TownId.CetiDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.CetiOffset),
            new StationDef(TownId.CetiDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.CetiOffset),
        };

        // 2026-12-08 (build #260): the same eight side/deep
        // stations at
        // +220,000 m X (positions are the Terran positions
        // + LeonidOffset — the same rule TownPos uses for the
        // Leonid towns). Same build, same palette (ThemeColor's
        // Leonid branch greens/blues them per world). NOTE: #257
        // added NO per-world Ensure to this file (Nivelian /
        // Midorian / Pirate have none — DeepOceanMissions and
        // WorldMapUI both note the gap), so the seven #260
        // Ensure<World> methods below are the FIRST per-new-world
        // entries here; they follow the EnsureVossk pattern
        // exactly. Wiring (which coordinator calls them) is the
        // landing agent's call — the #260 coordinators follow the
        // #257 8-step list, which has no OceanStations step.
        private static readonly StationDef[] LeonidStations = new StationDef[]
        {
            new StationDef(TownId.LeonidWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.LeonidOffset),
            new StationDef(TownId.LeonidWaterStationEast, WorldData.WaterStationEastPos + WorldData.LeonidOffset),
            new StationDef(TownId.LeonidWaterStationWest, WorldData.WaterStationWestPos + WorldData.LeonidOffset),
            new StationDef(TownId.LeonidDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.LeonidOffset),
            new StationDef(TownId.LeonidDeepStationEast, WorldData.DeepStationEastPos + WorldData.LeonidOffset),
            new StationDef(TownId.LeonidDeepStationWest, WorldData.DeepStationWestPos + WorldData.LeonidOffset),
            new StationDef(TownId.LeonidDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.LeonidOffset),
            new StationDef(TownId.LeonidDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.LeonidOffset),
            // 2026-12-08 (build #306): the six #253 stations
            // — same positions as their Terran twins + LeonidOffset.
            new StationDef(TownId.LeonidWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.LeonidOffset),
            new StationDef(TownId.LeonidDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.LeonidOffset),
            new StationDef(TownId.LeonidDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.LeonidOffset),
            new StationDef(TownId.LeonidDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.LeonidOffset),
            new StationDef(TownId.LeonidDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.LeonidOffset),
            new StationDef(TownId.LeonidDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.LeonidOffset),
        };

        // 2026-12-08 (build #260): the same eight side/deep
        // stations at
        // +240,000 m X (positions are the Terran positions
        // + OccularOffset — the same rule TownPos uses for the
        // Occular towns). Same build, same palette (ThemeColor's
        // Occular branch greens/blues them per world). NOTE: #257
        // added NO per-world Ensure to this file (Nivelian /
        // Midorian / Pirate have none — DeepOceanMissions and
        // WorldMapUI both note the gap), so the seven #260
        // Ensure<World> methods below are the FIRST per-new-world
        // entries here; they follow the EnsureVossk pattern
        // exactly. Wiring (which coordinator calls them) is the
        // landing agent's call — the #260 coordinators follow the
        // #257 8-step list, which has no OceanStations step.
        private static readonly StationDef[] OccularStations = new StationDef[]
        {
            new StationDef(TownId.OccularWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.OccularOffset),
            new StationDef(TownId.OccularWaterStationEast, WorldData.WaterStationEastPos + WorldData.OccularOffset),
            new StationDef(TownId.OccularWaterStationWest, WorldData.WaterStationWestPos + WorldData.OccularOffset),
            new StationDef(TownId.OccularDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.OccularOffset),
            new StationDef(TownId.OccularDeepStationEast, WorldData.DeepStationEastPos + WorldData.OccularOffset),
            new StationDef(TownId.OccularDeepStationWest, WorldData.DeepStationWestPos + WorldData.OccularOffset),
            new StationDef(TownId.OccularDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.OccularOffset),
            new StationDef(TownId.OccularDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.OccularOffset),
            // 2026-12-08 (build #306): the six #253 stations
            // — same positions as their Terran twins + OccularOffset.
            new StationDef(TownId.OccularWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.OccularOffset),
            new StationDef(TownId.OccularDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.OccularOffset),
            new StationDef(TownId.OccularDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.OccularOffset),
            new StationDef(TownId.OccularDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.OccularOffset),
            new StationDef(TownId.OccularDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.OccularOffset),
            new StationDef(TownId.OccularDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.OccularOffset),
        };

        // 2026-12-08 (build #260): the same eight side/deep
        // stations at
        // +260,000 m X (positions are the Terran positions
        // + OldOnesOffset — the same rule TownPos uses for the
        // OldOnes towns). Same build, same palette (ThemeColor's
        // OldOnes branch greens/blues them per world). NOTE: #257
        // added NO per-world Ensure to this file (Nivelian /
        // Midorian / Pirate have none — DeepOceanMissions and
        // WorldMapUI both note the gap), so the seven #260
        // Ensure<World> methods below are the FIRST per-new-world
        // entries here; they follow the EnsureVossk pattern
        // exactly. Wiring (which coordinator calls them) is the
        // landing agent's call — the #260 coordinators follow the
        // #257 8-step list, which has no OceanStations step.
        private static readonly StationDef[] OldOnesStations = new StationDef[]
        {
            new StationDef(TownId.OldOnesWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.OldOnesOffset),
            new StationDef(TownId.OldOnesWaterStationEast, WorldData.WaterStationEastPos + WorldData.OldOnesOffset),
            new StationDef(TownId.OldOnesWaterStationWest, WorldData.WaterStationWestPos + WorldData.OldOnesOffset),
            new StationDef(TownId.OldOnesDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.OldOnesOffset),
            new StationDef(TownId.OldOnesDeepStationEast, WorldData.DeepStationEastPos + WorldData.OldOnesOffset),
            new StationDef(TownId.OldOnesDeepStationWest, WorldData.DeepStationWestPos + WorldData.OldOnesOffset),
            new StationDef(TownId.OldOnesDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.OldOnesOffset),
            new StationDef(TownId.OldOnesDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.OldOnesOffset),
            // 2026-12-08 (build #306): the six #253 stations
            // — same positions as their Terran twins + OldOnesOffset.
            new StationDef(TownId.OldOnesWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.OldOnesOffset),
            new StationDef(TownId.OldOnesDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.OldOnesOffset),
            new StationDef(TownId.OldOnesDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.OldOnesOffset),
            new StationDef(TownId.OldOnesDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.OldOnesOffset),
            new StationDef(TownId.OldOnesDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.OldOnesOffset),
            new StationDef(TownId.OldOnesDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.OldOnesOffset),
        };

        // 2026-12-08 (build #264): the Kaamo side/deep pads
        // (the 9th, WaterStation, is OceanBuilder's).
        private static readonly StationDef[] KaamoStations = new StationDef[]
        {
            new StationDef(TownId.KaamoWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.KaamoOffset),
            new StationDef(TownId.KaamoWaterStationEast, WorldData.WaterStationEastPos + WorldData.KaamoOffset),
            new StationDef(TownId.KaamoWaterStationWest, WorldData.WaterStationWestPos + WorldData.KaamoOffset),
            new StationDef(TownId.KaamoDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.KaamoOffset),
            new StationDef(TownId.KaamoDeepStationEast, WorldData.DeepStationEastPos + WorldData.KaamoOffset),
            new StationDef(TownId.KaamoDeepStationWest, WorldData.DeepStationWestPos + WorldData.KaamoOffset),
            new StationDef(TownId.KaamoDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.KaamoOffset),
            new StationDef(TownId.KaamoDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.KaamoOffset),
            // 2026-12-08 (build #306): the six #253 stations
            // — same positions as their Terran twins + KaamoOffset.
            new StationDef(TownId.KaamoWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.KaamoOffset),
            new StationDef(TownId.KaamoDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.KaamoOffset),
            new StationDef(TownId.KaamoDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.KaamoOffset),
            new StationDef(TownId.KaamoDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.KaamoOffset),
            new StationDef(TownId.KaamoDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.KaamoOffset),
            new StationDef(TownId.KaamoDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.KaamoOffset),
        };

        // 2026-12-08 (build #306 — Jesse: same underwater
        // stations for every ocean world): the fourteen
        // Nivelian stations (positions are the Terran positions
        // + NivelianOffset — the same rule TownPos uses for the Nivelian
        // towns). Same build, same palette. Built lazily
        // by EnsureNivelian.
        private static readonly StationDef[] NivelianStations = new StationDef[]
        {
            new StationDef(TownId.NivelianWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.NivelianOffset),
            new StationDef(TownId.NivelianWaterStationEast, WorldData.WaterStationEastPos + WorldData.NivelianOffset),
            new StationDef(TownId.NivelianWaterStationWest, WorldData.WaterStationWestPos + WorldData.NivelianOffset),
            new StationDef(TownId.NivelianDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.NivelianOffset),
            new StationDef(TownId.NivelianDeepStationEast, WorldData.DeepStationEastPos + WorldData.NivelianOffset),
            new StationDef(TownId.NivelianDeepStationWest, WorldData.DeepStationWestPos + WorldData.NivelianOffset),
            new StationDef(TownId.NivelianDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.NivelianOffset),
            new StationDef(TownId.NivelianDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.NivelianOffset),
            new StationDef(TownId.NivelianWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.NivelianOffset),
            new StationDef(TownId.NivelianDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.NivelianOffset),
            new StationDef(TownId.NivelianDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.NivelianOffset),
            new StationDef(TownId.NivelianDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.NivelianOffset),
            new StationDef(TownId.NivelianDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.NivelianOffset),
            new StationDef(TownId.NivelianDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.NivelianOffset),
        };

        // 2026-12-08 (build #306 — Jesse: same underwater
        // stations for every ocean world): the fourteen
        // Midorian stations (positions are the Terran positions
        // + MidorianOffset — the same rule TownPos uses for the Midorian
        // towns). Same build, same palette. Built lazily
        // by EnsureMidorian.
        private static readonly StationDef[] MidorianStations = new StationDef[]
        {
            new StationDef(TownId.MidorianWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.MidorianOffset),
            new StationDef(TownId.MidorianWaterStationEast, WorldData.WaterStationEastPos + WorldData.MidorianOffset),
            new StationDef(TownId.MidorianWaterStationWest, WorldData.WaterStationWestPos + WorldData.MidorianOffset),
            new StationDef(TownId.MidorianDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.MidorianOffset),
            new StationDef(TownId.MidorianDeepStationEast, WorldData.DeepStationEastPos + WorldData.MidorianOffset),
            new StationDef(TownId.MidorianDeepStationWest, WorldData.DeepStationWestPos + WorldData.MidorianOffset),
            new StationDef(TownId.MidorianDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.MidorianOffset),
            new StationDef(TownId.MidorianDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.MidorianOffset),
            new StationDef(TownId.MidorianWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.MidorianOffset),
            new StationDef(TownId.MidorianDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.MidorianOffset),
            new StationDef(TownId.MidorianDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.MidorianOffset),
            new StationDef(TownId.MidorianDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.MidorianOffset),
            new StationDef(TownId.MidorianDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.MidorianOffset),
            new StationDef(TownId.MidorianDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.MidorianOffset),
        };

        // 2026-12-08 (build #306 — Jesse: same underwater
        // stations for every ocean world): the fourteen
        // Pirate stations (positions are the Terran positions
        // + PirateOffset — the same rule TownPos uses for the Pirate
        // towns). Same build, same palette. Built lazily
        // by EnsurePirate.
        private static readonly StationDef[] PirateStations = new StationDef[]
        {
            new StationDef(TownId.PirateWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.PirateOffset),
            new StationDef(TownId.PirateWaterStationEast, WorldData.WaterStationEastPos + WorldData.PirateOffset),
            new StationDef(TownId.PirateWaterStationWest, WorldData.WaterStationWestPos + WorldData.PirateOffset),
            new StationDef(TownId.PirateDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.PirateOffset),
            new StationDef(TownId.PirateDeepStationEast, WorldData.DeepStationEastPos + WorldData.PirateOffset),
            new StationDef(TownId.PirateDeepStationWest, WorldData.DeepStationWestPos + WorldData.PirateOffset),
            new StationDef(TownId.PirateDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.PirateOffset),
            new StationDef(TownId.PirateDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.PirateOffset),
            new StationDef(TownId.PirateWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.PirateOffset),
            new StationDef(TownId.PirateDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.PirateOffset),
            new StationDef(TownId.PirateDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.PirateOffset),
            new StationDef(TownId.PirateDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.PirateOffset),
            new StationDef(TownId.PirateDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.PirateOffset),
            new StationDef(TownId.PirateDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.PirateOffset),
        };

        // 2026-12-09 (build #307 — Vossk System): the fourteen
        // Vossk2 stations (positions are the Terran positions
        // + Vossk2Offset — the same rule TownPos uses for the Vossk2
        // towns). Same build, same palette. Built lazily
        // by EnsureVossk2.
        private static readonly StationDef[] Vossk2Stations = new StationDef[]
        {
            new StationDef(TownId.Vossk2WaterStationNorth, WorldData.WaterStationNorthPos + WorldData.Vossk2Offset),
            new StationDef(TownId.Vossk2WaterStationEast, WorldData.WaterStationEastPos + WorldData.Vossk2Offset),
            new StationDef(TownId.Vossk2WaterStationWest, WorldData.WaterStationWestPos + WorldData.Vossk2Offset),
            new StationDef(TownId.Vossk2DeepStationNorth, WorldData.DeepStationNorthPos + WorldData.Vossk2Offset),
            new StationDef(TownId.Vossk2DeepStationEast, WorldData.DeepStationEastPos + WorldData.Vossk2Offset),
            new StationDef(TownId.Vossk2DeepStationWest, WorldData.DeepStationWestPos + WorldData.Vossk2Offset),
            new StationDef(TownId.Vossk2DeepStationSouth, WorldData.DeepStationSouthPos + WorldData.Vossk2Offset),
            new StationDef(TownId.Vossk2DeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.Vossk2Offset),
            new StationDef(TownId.Vossk2WaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.Vossk2Offset),
            new StationDef(TownId.Vossk2DeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.Vossk2Offset),
            new StationDef(TownId.Vossk2DeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.Vossk2Offset),
            new StationDef(TownId.Vossk2DeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.Vossk2Offset),
            new StationDef(TownId.Vossk2DeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.Vossk2Offset),
            new StationDef(TownId.Vossk2DeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.Vossk2Offset),
        };

        // 2026-12-09 (build #307 — Nivelian System): the fourteen
        // Nivelian2 stations (positions are the Terran positions
        // + Nivelian2Offset). Same build, same palette. Built
        // lazily by EnsureNivelian2.
        private static readonly StationDef[] Nivelian2Stations = new StationDef[]
        {
            new StationDef(TownId.Nivelian2WaterStationNorth, WorldData.WaterStationNorthPos + WorldData.Nivelian2Offset),
            new StationDef(TownId.Nivelian2WaterStationEast, WorldData.WaterStationEastPos + WorldData.Nivelian2Offset),
            new StationDef(TownId.Nivelian2WaterStationWest, WorldData.WaterStationWestPos + WorldData.Nivelian2Offset),
            new StationDef(TownId.Nivelian2DeepStationNorth, WorldData.DeepStationNorthPos + WorldData.Nivelian2Offset),
            new StationDef(TownId.Nivelian2DeepStationEast, WorldData.DeepStationEastPos + WorldData.Nivelian2Offset),
            new StationDef(TownId.Nivelian2DeepStationWest, WorldData.DeepStationWestPos + WorldData.Nivelian2Offset),
            new StationDef(TownId.Nivelian2DeepStationSouth, WorldData.DeepStationSouthPos + WorldData.Nivelian2Offset),
            new StationDef(TownId.Nivelian2DeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.Nivelian2Offset),
            new StationDef(TownId.Nivelian2WaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.Nivelian2Offset),
            new StationDef(TownId.Nivelian2DeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.Nivelian2Offset),
            new StationDef(TownId.Nivelian2DeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.Nivelian2Offset),
            new StationDef(TownId.Nivelian2DeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.Nivelian2Offset),
            new StationDef(TownId.Nivelian2DeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.Nivelian2Offset),
            new StationDef(TownId.Nivelian2DeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.Nivelian2Offset),
        };

        // 2026-12-09 (build #307 — Midorian System): the fourteen
        // Midorian2 stations (positions are the Terran positions
        // + Midorian2Offset). Same build, same palette. Built
        // lazily by EnsureMidorian2.
        private static readonly StationDef[] Midorian2Stations = new StationDef[]
        {
            new StationDef(TownId.Midorian2WaterStationNorth, WorldData.WaterStationNorthPos + WorldData.Midorian2Offset),
            new StationDef(TownId.Midorian2WaterStationEast, WorldData.WaterStationEastPos + WorldData.Midorian2Offset),
            new StationDef(TownId.Midorian2WaterStationWest, WorldData.WaterStationWestPos + WorldData.Midorian2Offset),
            new StationDef(TownId.Midorian2DeepStationNorth, WorldData.DeepStationNorthPos + WorldData.Midorian2Offset),
            new StationDef(TownId.Midorian2DeepStationEast, WorldData.DeepStationEastPos + WorldData.Midorian2Offset),
            new StationDef(TownId.Midorian2DeepStationWest, WorldData.DeepStationWestPos + WorldData.Midorian2Offset),
            new StationDef(TownId.Midorian2DeepStationSouth, WorldData.DeepStationSouthPos + WorldData.Midorian2Offset),
            new StationDef(TownId.Midorian2DeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.Midorian2Offset),
            new StationDef(TownId.Midorian2WaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.Midorian2Offset),
            new StationDef(TownId.Midorian2DeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.Midorian2Offset),
            new StationDef(TownId.Midorian2DeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.Midorian2Offset),
            new StationDef(TownId.Midorian2DeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.Midorian2Offset),
            new StationDef(TownId.Midorian2DeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.Midorian2Offset),
            new StationDef(TownId.Midorian2DeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.Midorian2Offset),
        };

        // 2026-12-09 (build #307 — Shima System): the fourteen
        // Pirate2 stations (positions are the Terran positions
        // + Pirate2Offset). Same build, same palette. Built
        // lazily by EnsurePirate2.
        private static readonly StationDef[] Pirate2Stations = new StationDef[]
        {
            new StationDef(TownId.Pirate2WaterStationNorth, WorldData.WaterStationNorthPos + WorldData.Pirate2Offset),
            new StationDef(TownId.Pirate2WaterStationEast, WorldData.WaterStationEastPos + WorldData.Pirate2Offset),
            new StationDef(TownId.Pirate2WaterStationWest, WorldData.WaterStationWestPos + WorldData.Pirate2Offset),
            new StationDef(TownId.Pirate2DeepStationNorth, WorldData.DeepStationNorthPos + WorldData.Pirate2Offset),
            new StationDef(TownId.Pirate2DeepStationEast, WorldData.DeepStationEastPos + WorldData.Pirate2Offset),
            new StationDef(TownId.Pirate2DeepStationWest, WorldData.DeepStationWestPos + WorldData.Pirate2Offset),
            new StationDef(TownId.Pirate2DeepStationSouth, WorldData.DeepStationSouthPos + WorldData.Pirate2Offset),
            new StationDef(TownId.Pirate2DeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.Pirate2Offset),
            new StationDef(TownId.Pirate2WaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.Pirate2Offset),
            new StationDef(TownId.Pirate2DeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.Pirate2Offset),
            new StationDef(TownId.Pirate2DeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.Pirate2Offset),
            new StationDef(TownId.Pirate2DeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.Pirate2Offset),
            new StationDef(TownId.Pirate2DeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.Pirate2Offset),
            new StationDef(TownId.Pirate2DeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.Pirate2Offset),
        };

        // 2026-12-12 (build #377 — Sol planet worlds): the fourteen
        // Mercury side/deep pads (8 + the six #253 stations; the main
        // WaterStation is OceanBuilder's) — Terran positions + MercuryOffset.
        private static readonly StationDef[] MercuryStations = new StationDef[]
        {
            new StationDef(TownId.MercuryWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.MercuryOffset),
            new StationDef(TownId.MercuryWaterStationEast, WorldData.WaterStationEastPos + WorldData.MercuryOffset),
            new StationDef(TownId.MercuryWaterStationWest, WorldData.WaterStationWestPos + WorldData.MercuryOffset),
            new StationDef(TownId.MercuryDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.MercuryOffset),
            new StationDef(TownId.MercuryDeepStationEast, WorldData.DeepStationEastPos + WorldData.MercuryOffset),
            new StationDef(TownId.MercuryDeepStationWest, WorldData.DeepStationWestPos + WorldData.MercuryOffset),
            new StationDef(TownId.MercuryDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.MercuryOffset),
            new StationDef(TownId.MercuryDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.MercuryOffset),
            new StationDef(TownId.MercuryWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.MercuryOffset),
            new StationDef(TownId.MercuryDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.MercuryOffset),
            new StationDef(TownId.MercuryDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.MercuryOffset),
            new StationDef(TownId.MercuryDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.MercuryOffset),
            new StationDef(TownId.MercuryDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.MercuryOffset),
            new StationDef(TownId.MercuryDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.MercuryOffset),
        };

        // 2026-12-12 (build #377 — Sol planet worlds): the fourteen
        // Venus side/deep pads (8 + the six #253 stations; the main
        // WaterStation is OceanBuilder's) — Terran positions + VenusOffset.
        private static readonly StationDef[] VenusStations = new StationDef[]
        {
            new StationDef(TownId.VenusWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.VenusOffset),
            new StationDef(TownId.VenusWaterStationEast, WorldData.WaterStationEastPos + WorldData.VenusOffset),
            new StationDef(TownId.VenusWaterStationWest, WorldData.WaterStationWestPos + WorldData.VenusOffset),
            new StationDef(TownId.VenusDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.VenusOffset),
            new StationDef(TownId.VenusDeepStationEast, WorldData.DeepStationEastPos + WorldData.VenusOffset),
            new StationDef(TownId.VenusDeepStationWest, WorldData.DeepStationWestPos + WorldData.VenusOffset),
            new StationDef(TownId.VenusDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.VenusOffset),
            new StationDef(TownId.VenusDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.VenusOffset),
            new StationDef(TownId.VenusWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.VenusOffset),
            new StationDef(TownId.VenusDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.VenusOffset),
            new StationDef(TownId.VenusDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.VenusOffset),
            new StationDef(TownId.VenusDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.VenusOffset),
            new StationDef(TownId.VenusDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.VenusOffset),
            new StationDef(TownId.VenusDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.VenusOffset),
        };

        // 2026-12-12 (build #377 — Sol planet worlds): the fourteen
        // Jupiter side/deep pads (8 + the six #253 stations; the main
        // WaterStation is OceanBuilder's) — Terran positions + JupiterOffset.
        private static readonly StationDef[] JupiterStations = new StationDef[]
        {
            new StationDef(TownId.JupiterWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.JupiterOffset),
            new StationDef(TownId.JupiterWaterStationEast, WorldData.WaterStationEastPos + WorldData.JupiterOffset),
            new StationDef(TownId.JupiterWaterStationWest, WorldData.WaterStationWestPos + WorldData.JupiterOffset),
            new StationDef(TownId.JupiterDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.JupiterOffset),
            new StationDef(TownId.JupiterDeepStationEast, WorldData.DeepStationEastPos + WorldData.JupiterOffset),
            new StationDef(TownId.JupiterDeepStationWest, WorldData.DeepStationWestPos + WorldData.JupiterOffset),
            new StationDef(TownId.JupiterDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.JupiterOffset),
            new StationDef(TownId.JupiterDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.JupiterOffset),
            new StationDef(TownId.JupiterWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.JupiterOffset),
            new StationDef(TownId.JupiterDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.JupiterOffset),
            new StationDef(TownId.JupiterDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.JupiterOffset),
            new StationDef(TownId.JupiterDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.JupiterOffset),
            new StationDef(TownId.JupiterDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.JupiterOffset),
            new StationDef(TownId.JupiterDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.JupiterOffset),
        };

        // 2026-12-12 (build #377 — Sol planet worlds): the fourteen
        // Saturn side/deep pads (8 + the six #253 stations; the main
        // WaterStation is OceanBuilder's) — Terran positions + SaturnOffset.
        private static readonly StationDef[] SaturnStations = new StationDef[]
        {
            new StationDef(TownId.SaturnWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.SaturnOffset),
            new StationDef(TownId.SaturnWaterStationEast, WorldData.WaterStationEastPos + WorldData.SaturnOffset),
            new StationDef(TownId.SaturnWaterStationWest, WorldData.WaterStationWestPos + WorldData.SaturnOffset),
            new StationDef(TownId.SaturnDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.SaturnOffset),
            new StationDef(TownId.SaturnDeepStationEast, WorldData.DeepStationEastPos + WorldData.SaturnOffset),
            new StationDef(TownId.SaturnDeepStationWest, WorldData.DeepStationWestPos + WorldData.SaturnOffset),
            new StationDef(TownId.SaturnDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.SaturnOffset),
            new StationDef(TownId.SaturnDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.SaturnOffset),
            new StationDef(TownId.SaturnWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.SaturnOffset),
            new StationDef(TownId.SaturnDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.SaturnOffset),
            new StationDef(TownId.SaturnDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.SaturnOffset),
            new StationDef(TownId.SaturnDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.SaturnOffset),
            new StationDef(TownId.SaturnDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.SaturnOffset),
            new StationDef(TownId.SaturnDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.SaturnOffset),
        };

        // 2026-12-12 (build #377 — Sol planet worlds): the fourteen
        // Uranus side/deep pads (8 + the six #253 stations; the main
        // WaterStation is OceanBuilder's) — Terran positions + UranusOffset.
        private static readonly StationDef[] UranusStations = new StationDef[]
        {
            new StationDef(TownId.UranusWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.UranusOffset),
            new StationDef(TownId.UranusWaterStationEast, WorldData.WaterStationEastPos + WorldData.UranusOffset),
            new StationDef(TownId.UranusWaterStationWest, WorldData.WaterStationWestPos + WorldData.UranusOffset),
            new StationDef(TownId.UranusDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.UranusOffset),
            new StationDef(TownId.UranusDeepStationEast, WorldData.DeepStationEastPos + WorldData.UranusOffset),
            new StationDef(TownId.UranusDeepStationWest, WorldData.DeepStationWestPos + WorldData.UranusOffset),
            new StationDef(TownId.UranusDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.UranusOffset),
            new StationDef(TownId.UranusDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.UranusOffset),
            new StationDef(TownId.UranusWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.UranusOffset),
            new StationDef(TownId.UranusDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.UranusOffset),
            new StationDef(TownId.UranusDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.UranusOffset),
            new StationDef(TownId.UranusDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.UranusOffset),
            new StationDef(TownId.UranusDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.UranusOffset),
            new StationDef(TownId.UranusDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.UranusOffset),
        };

        // 2026-12-12 (build #377 — Sol planet worlds): the fourteen
        // Neptune side/deep pads (8 + the six #253 stations; the main
        // WaterStation is OceanBuilder's) — Terran positions + NeptuneOffset.
        private static readonly StationDef[] NeptuneStations = new StationDef[]
        {
            new StationDef(TownId.NeptuneWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.NeptuneOffset),
            new StationDef(TownId.NeptuneWaterStationEast, WorldData.WaterStationEastPos + WorldData.NeptuneOffset),
            new StationDef(TownId.NeptuneWaterStationWest, WorldData.WaterStationWestPos + WorldData.NeptuneOffset),
            new StationDef(TownId.NeptuneDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.NeptuneOffset),
            new StationDef(TownId.NeptuneDeepStationEast, WorldData.DeepStationEastPos + WorldData.NeptuneOffset),
            new StationDef(TownId.NeptuneDeepStationWest, WorldData.DeepStationWestPos + WorldData.NeptuneOffset),
            new StationDef(TownId.NeptuneDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.NeptuneOffset),
            new StationDef(TownId.NeptuneDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.NeptuneOffset),
            new StationDef(TownId.NeptuneWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.NeptuneOffset),
            new StationDef(TownId.NeptuneDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.NeptuneOffset),
            new StationDef(TownId.NeptuneDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.NeptuneOffset),
            new StationDef(TownId.NeptuneDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.NeptuneOffset),
            new StationDef(TownId.NeptuneDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.NeptuneOffset),
            new StationDef(TownId.NeptuneDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.NeptuneOffset),
        };

        // 2026-12-12 (build #377 — Sol planet worlds): the fourteen
        // Pluto side/deep pads (8 + the six #253 stations; the main
        // WaterStation is OceanBuilder's) — Terran positions + PlutoOffset.
        private static readonly StationDef[] PlutoStations = new StationDef[]
        {
            new StationDef(TownId.PlutoWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.PlutoOffset),
            new StationDef(TownId.PlutoWaterStationEast, WorldData.WaterStationEastPos + WorldData.PlutoOffset),
            new StationDef(TownId.PlutoWaterStationWest, WorldData.WaterStationWestPos + WorldData.PlutoOffset),
            new StationDef(TownId.PlutoDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.PlutoOffset),
            new StationDef(TownId.PlutoDeepStationEast, WorldData.DeepStationEastPos + WorldData.PlutoOffset),
            new StationDef(TownId.PlutoDeepStationWest, WorldData.DeepStationWestPos + WorldData.PlutoOffset),
            new StationDef(TownId.PlutoDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.PlutoOffset),
            new StationDef(TownId.PlutoDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.PlutoOffset),
            new StationDef(TownId.PlutoWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.PlutoOffset),
            new StationDef(TownId.PlutoDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.PlutoOffset),
            new StationDef(TownId.PlutoDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.PlutoOffset),
            new StationDef(TownId.PlutoDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.PlutoOffset),
            new StationDef(TownId.PlutoDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.PlutoOffset),
            new StationDef(TownId.PlutoDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.PlutoOffset),
        };

        // Earth side/deep pads (8 + the six #253 stations; the main
        // WaterStation is OceanBuilder's) — Terran positions + EarthOffset.
        private static readonly StationDef[] EarthStations = new StationDef[]
        {
            new StationDef(TownId.EarthWaterStationNorth, WorldData.WaterStationNorthPos + WorldData.EarthOffset),
            new StationDef(TownId.EarthWaterStationEast, WorldData.WaterStationEastPos + WorldData.EarthOffset),
            new StationDef(TownId.EarthWaterStationWest, WorldData.WaterStationWestPos + WorldData.EarthOffset),
            new StationDef(TownId.EarthDeepStationNorth, WorldData.DeepStationNorthPos + WorldData.EarthOffset),
            new StationDef(TownId.EarthDeepStationEast, WorldData.DeepStationEastPos + WorldData.EarthOffset),
            new StationDef(TownId.EarthDeepStationWest, WorldData.DeepStationWestPos + WorldData.EarthOffset),
            new StationDef(TownId.EarthDeepStationSouth, WorldData.DeepStationSouthPos + WorldData.EarthOffset),
            new StationDef(TownId.EarthDeepStationAbyss, WorldData.DeepStationAbyssPos + WorldData.EarthOffset),
            new StationDef(TownId.EarthWaterStationFarNorth, WorldData.WaterStationFarNorthPos + WorldData.EarthOffset),
            new StationDef(TownId.EarthDeepStationNorthEast, WorldData.DeepStationNorthEastPos + WorldData.EarthOffset),
            new StationDef(TownId.EarthDeepStationNorthWest, WorldData.DeepStationNorthWestPos + WorldData.EarthOffset),
            new StationDef(TownId.EarthDeepStationSouthEast, WorldData.DeepStationSouthEastPos + WorldData.EarthOffset),
            new StationDef(TownId.EarthDeepStationSouthWest, WorldData.DeepStationSouthWestPos + WorldData.EarthOffset),
            new StationDef(TownId.EarthDeepStationFarSouth, WorldData.DeepStationFarSouthPos + WorldData.EarthOffset),
        };

        // 2026-12-08 (build #266 — Water World): the 19
        // underwater stations (TownIds 350-368, design §5.3) —
        // the world's ONLY towns. Positions/depths are WorldData's
        // (the single source of truth, never retyped): the 8
        // shallow towns (350-357, -500..-3000 m, inside the bare
        // crush band [0, 3750] m) + the 9 deep stations (360-368,
        // Ballistic -5000/-8000, Crust -12000/-15000, Repulsor
        // -20000/-25000, the #253 gear ladder unchanged). The 3
        // dormant mine slots (369-371) are NOT stations — no mine
        // in Water World. Submarines are stocked at the shallow
        // town stations (350-357): they ARE water stations
        // (WorldData.IsUnderwaterStation covers all 19).
        // SPACING NOTE (verified 2026-12-08, build #266): the
        // design table's Kelp-Benthic and Marina-Shoal pairs sit
        // at 3,800 m 3D separation — under the 4,000 m rule
        // (horizontal 3,606 m, depth split only 1,200 m). Every
        // other pair passes (horizontal >= 4,000 m, or 3D
        // separation by depth). The fix is a Worker A change to
        // the WorldData positions (Benthic/Shoal x +/-8500 ->
        // +/-9000, which clears all pairs) — NOT made here,
        // because the positions live in Enums.cs, outside this
        // build's files. This array follows WorldData as staged.
        private static readonly StationDef[] WaterStations = new StationDef[]
        {
            new StationDef(TownId.WaterAbyss, WorldData.WaterAbyssPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterCoral, WorldData.WaterCoralPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterReef, WorldData.WaterReefPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterKelp, WorldData.WaterKelpPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterMarina, WorldData.WaterMarinaPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterLagoon, WorldData.WaterLagoonPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterAtoll, WorldData.WaterAtollPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterNautilus, WorldData.WaterNautilusPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterBenthic, WorldData.WaterBenthicPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterShoal, WorldData.WaterShoalPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterTrench, WorldData.WaterTrenchPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterMariana, WorldData.WaterMarianaPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterHydro, WorldData.WaterHydroPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterPelagic, WorldData.WaterPelagicPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterHadal, WorldData.WaterHadalPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterBrine, WorldData.WaterBrinePos + WorldData.WaterOffset),
            new StationDef(TownId.WaterVent, WorldData.WaterVentPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterChasm, WorldData.WaterChasmPos + WorldData.WaterOffset),
            new StationDef(TownId.WaterNadir, WorldData.WaterNadirPos + WorldData.WaterOffset),
        };

        // 2026-12-15 (build #390 / v382 — Dune system): the
        // fourteen side/deep station slots of a Dune planet
        // (6-13 + the six #253 stations 22-27; slot 5, the main
        // Water Station, is OceanBuilder's). Definitions are
        // cached lazily per planet from TownPos — the single
        // source of truth for positions.
        private static readonly int[] DuneStationSlots = new int[]
        {
            6, 7, 8, 9, 10, 11, 12, 13, 22, 23, 24, 25, 26, 27,
        };
        private static readonly StationDef[][] s_duneStations =
            new StationDef[WorldData.GenericWorldCount][];
        private static StationDef[] DuneStationsFor(WorldId world)
        {
            int i = WorldData.GenericIndex(world);
            if (s_duneStations[i] == null)
            {
                StationDef[] defs = new StationDef[DuneStationSlots.Length];
                for (int k = 0; k < DuneStationSlots.Length; k++)
                {
                    TownId town = WorldData.GenericTown(world, DuneStationSlots[k]);
                    defs[k] = new StationDef(town, WorldData.TownPos(town));
                }
                s_duneStations[i] = defs;
            }
            return s_duneStations[i];
        }

        private const float PadHalfSize = 20f;
        private const float GarageZoneRadius = 15f;

        /// <summary>
        /// Creates the builder GameObject when the scene has none
        /// (same pattern as OceanBuilder.Ensure). Called from
        /// OceanBuilder.Awake once the ocean agent adds that one
        /// line — until then the Bootstrap below covers it.
        /// Idempotent.
        /// </summary>
        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("OceanStations");
            go.AddComponent<OceanStations>();
        }

        /// <summary>
        /// Zero-edit hookup (DiveLights pattern): creates the one
        /// OceanStations object after the first scene loads, only
        /// when OceanBuilder.Awake has not already done so.
        /// Idempotent — a second call (domain reload, scene
        /// re-entry, or a later OceanBuilder.Awake Ensure() call)
        /// finds the existing component and does nothing, so the
        /// stations are never built twice.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null || FindFirstObjectByType<OceanStations>() != null)
            {
                return;
            }
            Ensure();
        }

        /// <summary>
        /// True when (x, z) is over one of the fourteen station
        /// pads, with its top height in deckY. One entry per pad
        /// (40x40 m, pad Y from WorldData). Called by
        /// OceanBuilder.TryDeckHeight. 2026-12-02 (build 17):
        /// checks both worlds' pads.
        /// </summary>
        public static bool TryDeckHeight(float x, float z, out float deckY)
        {
            // 2026-12-15 (build #390 — Dune system): a query
            // standing in a Dune world scans only that planet's
            // fourteen pads (every pad sits well inside its own
            // world's territory, so routing by WorldForX is
            // exact and the legacy multi-world scan below never
            // pays for 24 more worlds).
            WorldId duneWorld = WorldData.WorldForX(x);
            if (WorldData.IsGenericPlanetWorld(duneWorld))
            {
                return TryDeckHeightIn(x, z, DuneStationsFor(duneWorld), out deckY);
            }
            for (int i = 0; i < Stations.Length; i++)
            {
                Vector3 p = Stations[i].Pos;
                if (Mathf.Abs(x - p.x) <= PadHalfSize
                    && Mathf.Abs(z - p.z) <= PadHalfSize)
                {
                    deckY = p.y;
                    return true;
                }
            }
            for (int i = 0; i < VosskStations.Length; i++)
            {
                Vector3 p = VosskStations[i].Pos;
                if (Mathf.Abs(x - p.x) <= PadHalfSize
                    && Mathf.Abs(z - p.z) <= PadHalfSize)
                {
                    deckY = p.y;
                    return true;
                }
            }
            // 2026-12-08 (build #260): the seven new worlds' pads.
            if (TryDeckHeightIn(x, z, OctopodStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, GreyStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, BobolianStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, CetiStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, LeonidStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, OccularStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, OldOnesStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, KaamoStations, out deckY)) return true;
            // 2026-12-08 (build #306): the three #257 worlds' pads.
            if (TryDeckHeightIn(x, z, NivelianStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, MidorianStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, PirateStations, out deckY)) return true;
            // 2026-12-09 (build #307): the four copy worlds' pads.
            if (TryDeckHeightIn(x, z, Vossk2Stations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, Nivelian2Stations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, Midorian2Stations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, Pirate2Stations, out deckY)) return true;
            // 2026-12-12 (build #377 — Sol planet worlds)
            if (TryDeckHeightIn(x, z, MercuryStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, VenusStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, JupiterStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, SaturnStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, UranusStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, NeptuneStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, PlutoStations, out deckY)) return true;
            if (TryDeckHeightIn(x, z, EarthStations, out deckY)) return true;
            // 2026-12-08 (build #266): the 19 Water stations.
            if (TryDeckHeightIn(x, z, WaterStations, out deckY)) return true;
            deckY = 0f;
            return false;
        }

        // 2026-12-08 (build #260): one pad-list scan shared by
        // the seven new worlds (the Terran/Vossk loops above stay
        // as they were — this helper only serves the new arrays).
        private static bool TryDeckHeightIn(float x, float z, StationDef[] defs, out float deckY)
        {
            for (int i = 0; i < defs.Length; i++)
            {
                Vector3 p = defs[i].Pos;
                if (Mathf.Abs(x - p.x) <= PadHalfSize
                    && Mathf.Abs(z - p.z) <= PadHalfSize)
                {
                    deckY = p.y;
                    return true;
                }
            }
            deckY = 0f;
            return false;
        }

        // 2026-12-02 (galaxy map, build 17 — Vossk copy): builds
        // the fourteen Vossk stations. Idempotent; called by
        // VosskWorld.EnsureBuilt on first travel, never at startup.
        private static bool s_vosskBuilt;
        public static void EnsureVossk()
        {
            if (s_vosskBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureVossk before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < VosskStations.Length; i++)
            {
                instance.BuildStation(VosskStations[i].Town, VosskStations[i].Pos);
            }
            s_vosskBuilt = true;
        }

        // 2026-12-08 (build #306): builds the fourteen Nivelian
        // stations. Idempotent; same pattern as EnsureVossk.
        private static bool s_nivelianBuilt;
        public static void EnsureNivelian()
        {
            if (s_nivelianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureNivelian before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < NivelianStations.Length; i++)
            {
                instance.BuildStation(NivelianStations[i].Town, NivelianStations[i].Pos);
            }
            s_nivelianBuilt = true;
        }

        // 2026-12-08 (build #306): builds the fourteen Midorian
        // stations. Idempotent; same pattern as EnsureVossk.
        private static bool s_midorianBuilt;
        public static void EnsureMidorian()
        {
            if (s_midorianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureMidorian before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < MidorianStations.Length; i++)
            {
                instance.BuildStation(MidorianStations[i].Town, MidorianStations[i].Pos);
            }
            s_midorianBuilt = true;
        }

        // 2026-12-08 (build #306): builds the fourteen Pirate
        // stations. Idempotent; same pattern as EnsureVossk.
        private static bool s_pirateBuilt;
        public static void EnsurePirate()
        {
            if (s_pirateBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsurePirate before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < PirateStations.Length; i++)
            {
                instance.BuildStation(PirateStations[i].Town, PirateStations[i].Pos);
            }
            s_pirateBuilt = true;
        }

        // 2026-12-09 (build #307): builds the fourteen Vossk2
        // stations. Idempotent; same pattern as EnsurePirate.
        // Called by the Vossk2World OceanStations step.
        private static bool s_vossk2Built;
        public static void EnsureVossk2()
        {
            if (s_vossk2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureVossk2 before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < Vossk2Stations.Length; i++)
            {
                instance.BuildStation(Vossk2Stations[i].Town, Vossk2Stations[i].Pos);
            }
            s_vossk2Built = true;
        }

        // 2026-12-09 (build #307): builds the fourteen Nivelian2
        // stations. Idempotent; same pattern as EnsurePirate.
        // Called by the Nivelian2World OceanStations step.
        private static bool s_nivelian2Built;
        public static void EnsureNivelian2()
        {
            if (s_nivelian2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureNivelian2 before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < Nivelian2Stations.Length; i++)
            {
                instance.BuildStation(Nivelian2Stations[i].Town, Nivelian2Stations[i].Pos);
            }
            s_nivelian2Built = true;
        }

        // 2026-12-09 (build #307): builds the fourteen Midorian2
        // stations. Idempotent; same pattern as EnsurePirate.
        // Called by the Midorian2World OceanStations step.
        private static bool s_midorian2Built;
        public static void EnsureMidorian2()
        {
            if (s_midorian2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureMidorian2 before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < Midorian2Stations.Length; i++)
            {
                instance.BuildStation(Midorian2Stations[i].Town, Midorian2Stations[i].Pos);
            }
            s_midorian2Built = true;
        }

        // 2026-12-09 (build #307): builds the fourteen Pirate2
        // stations. Idempotent; same pattern as EnsurePirate.
        // Called by the Pirate2World OceanStations step.
        private static bool s_pirate2Built;
        public static void EnsurePirate2()
        {
            if (s_pirate2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsurePirate2 before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < Pirate2Stations.Length; i++)
            {
                instance.BuildStation(Pirate2Stations[i].Town, Pirate2Stations[i].Pos);
            }
            s_pirate2Built = true;
        }


        // 2026-12-08 (build #260): builds the eight side/deep Octopod
        // stations. Idempotent; same pattern as EnsureVossk.
        private static bool s_octopodBuilt;
        public static void EnsureOctopod()
        {
            if (s_octopodBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureOctopod before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < OctopodStations.Length; i++)
            {
                instance.BuildStation(OctopodStations[i].Town, OctopodStations[i].Pos);
            }
            s_octopodBuilt = true;
        }

        // 2026-12-08 (build #260): builds the eight side/deep Grey
        // stations. Idempotent; same pattern as EnsureVossk.
        private static bool s_greyBuilt;
        public static void EnsureGrey()
        {
            if (s_greyBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureGrey before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < GreyStations.Length; i++)
            {
                instance.BuildStation(GreyStations[i].Town, GreyStations[i].Pos);
            }
            s_greyBuilt = true;
        }

        // 2026-12-08 (build #260): builds the eight side/deep Bobolian
        // stations. Idempotent; same pattern as EnsureVossk.
        private static bool s_bobolianBuilt;
        public static void EnsureBobolian()
        {
            if (s_bobolianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureBobolian before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < BobolianStations.Length; i++)
            {
                instance.BuildStation(BobolianStations[i].Town, BobolianStations[i].Pos);
            }
            s_bobolianBuilt = true;
        }

        // 2026-12-08 (build #260): builds the eight side/deep Ceti
        // stations. Idempotent; same pattern as EnsureVossk.
        private static bool s_cetiBuilt;
        public static void EnsureCeti()
        {
            if (s_cetiBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureCeti before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < CetiStations.Length; i++)
            {
                instance.BuildStation(CetiStations[i].Town, CetiStations[i].Pos);
            }
            s_cetiBuilt = true;
        }

        // 2026-12-08 (build #260): builds the eight side/deep Leonid
        // stations. Idempotent; same pattern as EnsureVossk.
        private static bool s_leonidBuilt;
        public static void EnsureLeonid()
        {
            if (s_leonidBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureLeonid before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < LeonidStations.Length; i++)
            {
                instance.BuildStation(LeonidStations[i].Town, LeonidStations[i].Pos);
            }
            s_leonidBuilt = true;
        }

        // 2026-12-08 (build #260): builds the eight side/deep Occular
        // stations. Idempotent; same pattern as EnsureVossk.
        private static bool s_occularBuilt;
        public static void EnsureOccular()
        {
            if (s_occularBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureOccular before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < OccularStations.Length; i++)
            {
                instance.BuildStation(OccularStations[i].Town, OccularStations[i].Pos);
            }
            s_occularBuilt = true;
        }

        // 2026-12-08 (build #260): builds the eight side/deep OldOnes
        // stations. Idempotent; same pattern as EnsureVossk.
        private static bool s_oldOnesBuilt;
        public static void EnsureOldOnes()
        {
            if (s_oldOnesBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureOldOnes before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < OldOnesStations.Length; i++)
            {
                instance.BuildStation(OldOnesStations[i].Town, OldOnesStations[i].Pos);
            }
            s_oldOnesBuilt = true;
        }

        // 2026-12-08 (build #264 — Kaamo World): the Kaamo
        // side/deep pads at +280,000 m X — same pattern as
        // EnsureOldOnes. NOT a KaamoWorld step (same gap as
        // #257/#260 — the coordinators follow the 8-step list);
        // wiring is the landing agent's call.
        private static bool s_kaamoBuilt;
        public static void EnsureKaamo()
        {
            if (s_kaamoBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureKaamo before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < KaamoStations.Length; i++)
            {
                instance.BuildStation(KaamoStations[i].Town, KaamoStations[i].Pos);
            }
            s_kaamoBuilt = true;
        }

        // 2026-12-08 (build #266 — Water World): builds the 19
        // Water underwater stations at +300,000 m X — same
        // pattern as EnsureKaamo. Unlike Kaamo, this IS a
        // WaterWorld step (the stations step): the stations ARE
        // the world's towns, so the coordinator calls it.
        // Idempotent; called by WaterWorld.EnsureBuilt on first
        // travel, never at startup.
        private static bool s_waterBuilt;
        public static void EnsureWater()
        {
            if (s_waterBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureWater before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < WaterStations.Length; i++)
            {
                instance.BuildStation(WaterStations[i].Town, WaterStations[i].Pos);
            }
            s_waterBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the fourteen
        // Mercury stations. Idempotent; same pattern as EnsureKaamo.
        // Called by the MercuryWorld OceanStations step.
        private static bool s_mercuryBuilt;
        public static void EnsureMercury()
        {
            if (s_mercuryBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureMercury before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < MercuryStations.Length; i++)
            {
                instance.BuildStation(MercuryStations[i].Town, MercuryStations[i].Pos);
            }
            s_mercuryBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the fourteen
        // Venus stations. Idempotent; same pattern as EnsureKaamo.
        // Called by the VenusWorld OceanStations step.
        private static bool s_venusBuilt;
        public static void EnsureVenus()
        {
            if (s_venusBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureVenus before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < VenusStations.Length; i++)
            {
                instance.BuildStation(VenusStations[i].Town, VenusStations[i].Pos);
            }
            s_venusBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the fourteen
        // Jupiter stations. Idempotent; same pattern as EnsureKaamo.
        // Called by the JupiterWorld OceanStations step.
        private static bool s_jupiterBuilt;
        public static void EnsureJupiter()
        {
            if (s_jupiterBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureJupiter before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < JupiterStations.Length; i++)
            {
                instance.BuildStation(JupiterStations[i].Town, JupiterStations[i].Pos);
            }
            s_jupiterBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the fourteen
        // Saturn stations. Idempotent; same pattern as EnsureKaamo.
        // Called by the SaturnWorld OceanStations step.
        private static bool s_saturnBuilt;
        public static void EnsureSaturn()
        {
            if (s_saturnBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureSaturn before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < SaturnStations.Length; i++)
            {
                instance.BuildStation(SaturnStations[i].Town, SaturnStations[i].Pos);
            }
            s_saturnBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the fourteen
        // Uranus stations. Idempotent; same pattern as EnsureKaamo.
        // Called by the UranusWorld OceanStations step.
        private static bool s_uranusBuilt;
        public static void EnsureUranus()
        {
            if (s_uranusBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureUranus before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < UranusStations.Length; i++)
            {
                instance.BuildStation(UranusStations[i].Town, UranusStations[i].Pos);
            }
            s_uranusBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the fourteen
        // Neptune stations. Idempotent; same pattern as EnsureKaamo.
        // Called by the NeptuneWorld OceanStations step.
        private static bool s_neptuneBuilt;
        public static void EnsureNeptune()
        {
            if (s_neptuneBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureNeptune before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < NeptuneStations.Length; i++)
            {
                instance.BuildStation(NeptuneStations[i].Town, NeptuneStations[i].Pos);
            }
            s_neptuneBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the fourteen
        // Pluto stations. Idempotent; same pattern as EnsureKaamo.
        // Called by the PlutoWorld OceanStations step.
        private static bool s_plutoBuilt;
        public static void EnsurePluto()
        {
            if (s_plutoBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsurePluto before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < PlutoStations.Length; i++)
            {
                instance.BuildStation(PlutoStations[i].Town, PlutoStations[i].Pos);
            }
            s_plutoBuilt = true;
        }

        // 2026-12-13 (build #383 — Earth separate world): builds the fourteen
        // Earth stations. Idempotent; same pattern as EnsureKaamo.
        // Called by the EarthWorld OceanStations step.
        private static bool s_earthBuilt;
        public static void EnsureEarth()
        {
            if (s_earthBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureEarth before the Terran stations exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            for (int i = 0; i < EarthStations.Length; i++)
            {
                instance.BuildStation(EarthStations[i].Town, EarthStations[i].Pos);
            }
            s_earthBuilt = true;
        }

        // 2026-12-15 (build #390 / v382 — Dune system): builds
        // one Dune planet's fourteen side/deep stations
        // (slots 6-13, 22-27), generic for all 24. Idempotent
        // per planet; same pattern as EnsureEarth. Called by
        // the DuneWorlds OceanStations step.
        private static readonly bool[] s_duneBuilt = new bool[WorldData.GenericWorldCount];
        public static void EnsureDune(WorldId world)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || s_duneBuilt[WorldData.GenericIndex(world)])
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureDune before the Terran stations exist.");
                return;
            }
            if (world == WorldId.Arrakis)
            {
                // Build #392 / v384 (Jesse): Arrakis has no
                // ocean, so its water/deep stations are never
                // built (Mars precedent). The 8 ground towns +
                // sky station are its garages.
                s_duneBuilt[WorldData.GenericIndex(world)] = true;
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            StationDef[] defs = DuneStationsFor(world);
            for (int i = 0; i < defs.Length; i++)
            {
                instance.BuildStation(defs[i].Town, defs[i].Pos);
            }
            s_duneBuilt[WorldData.GenericIndex(world)] = true;
        }
        // v666: async twin of EnsureDune — one station per
        // frame, labelled, so the loading bar keeps moving
        // (Valkyrie first-build hang report). Same guards,
        // same flag-after-build rule.
        public static System.Collections.IEnumerator EnsureDuneAsync(
            WorldId world, System.Action<string> progress)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || s_duneBuilt[WorldData.GenericIndex(world)])
            {
                yield break;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanStations] EnsureDuneAsync before the Terran stations exist.");
                yield break;
            }
            if (world == WorldId.Arrakis)
            {
                s_duneBuilt[WorldData.GenericIndex(world)] = true;
                yield break;
            }
            StationDef[] defs = DuneStationsFor(world);
            for (int i = 0; i < defs.Length; i++)
            {
                if (progress != null)
                {
                    progress("OceanStations " + (i + 1) + "/" + defs.Length);
                }
                yield return null;
                instance.BuildStation(defs[i].Town, defs[i].Pos);
                yield return null;
            }
            s_duneBuilt[WorldData.GenericIndex(world)] = true;
        }

        private void Awake()
        {
            instance = this;
            if (built)
            {
                return;
            }
            built = true;
            for (int i = 0; i < Stations.Length; i++)
            {
                BuildStation(Stations[i].Town, Stations[i].Pos);
            }
        }

        private void Update()
        {
            UpdateEnvironment();
        }

        // Hangar environment (same polling pattern as
        // OceanBuilder.UpdateEnvironment): near one of these pads
        // the hangar environment is Underwater; leaving all
        // underwater pads resets it to Ground. Only Underwater is
        // owned here — Sky is OceanBuilder's, Space is the space
        // agent's, Ground is the towns' + rig's default — and this
        // resets only the value it sets: the reset branch requires
        // the player to be clear of EVERY underwater pad (these
        // fourteen plus the south WaterStation), so it can never
        // clobber OceanBuilder's Underwater while the player is
        // at the south pad. Runs after OceanBuilder (see the
        // [DefaultExecutionOrder(100)] above), so while the player
        // is at one of THESE pads, OceanBuilder's Ground reset is
        // re-asserted to Underwater in the same frame.
        private void UpdateEnvironment()
        {
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return;
            }
            Vector3 p = GameManager.Instance.PlayerVehicle.transform.position;
            // 2026-12-15 (build #390 — Dune system): routed by
            // the player's world — near one of this planet's
            // fourteen pads the hangar environment is Underwater;
            // leaving them (and clear of the planet's south Water
            // Station pad, OceanBuilder's) resets to Ground. The
            // legacy multi-world poll below never pays for 24
            // more worlds, and Dune never falls into it.
            WorldId playerWorld = WorldData.WorldForX(p.x);
            if (WorldData.IsGenericPlanetWorld(playerWorld))
            {
                if (IsNearPad(p, DuneStationsFor(playerWorld)))
                {
                    HangarView.SetEnvironment(HangarView.HangarEnvironment.Underwater);
                }
                else if (HangarView.CurrentEnvironment == HangarView.HangarEnvironment.Underwater
                    && Vector3.Distance(p, WorldData.WaterStationPos
                        + new Vector3(WorldData.WorldOffsetFor(playerWorld), 0f, 0f)) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer())
                {
                    HangarView.SetEnvironment(HangarView.HangarEnvironment.Ground);
                }
                return;
            }
            // 2026-12-02 (build 17): both worlds' pads; the reset
            // also requires clearing the Vossk south pad, so it can
            // never clobber Underwater while the player is there.
            // 2026-12-08 (build #260): all nine water worlds'
            // pads; the reset also requires clearing every new
            // world's south pad, so it can never clobber Underwater
            // while the player is there.
            // 2026-12-08 (build #306): all fourteen ocean worlds'
            // pads (the three #257 worlds join here).
            // 2026-12-09 (build #307): the four copy worlds' pads.
            if (IsNearPad(p, Stations) || IsNearPad(p, VosskStations)
                || IsNearPad(p, OctopodStations) || IsNearPad(p, GreyStations)
                || IsNearPad(p, BobolianStations) || IsNearPad(p, CetiStations)
                || IsNearPad(p, LeonidStations) || IsNearPad(p, OccularStations)
                || IsNearPad(p, OldOnesStations) || IsNearPad(p, KaamoStations)
                || IsNearPad(p, NivelianStations) || IsNearPad(p, MidorianStations)
                || IsNearPad(p, PirateStations)
                || IsNearPad(p, Vossk2Stations) || IsNearPad(p, Nivelian2Stations)
                || IsNearPad(p, Midorian2Stations) || IsNearPad(p, Pirate2Stations)
                // 2026-12-12 (build #377 — Sol planet worlds)
                || IsNearPad(p, MercuryStations) || IsNearPad(p, VenusStations) || IsNearPad(p, JupiterStations) || IsNearPad(p, SaturnStations) || IsNearPad(p, UranusStations) || IsNearPad(p, NeptuneStations) || IsNearPad(p, PlutoStations) || IsNearPad(p, EarthStations)
                || IsNearPad(p, WaterStations))
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Underwater);
            }
            else if (HangarView.CurrentEnvironment == HangarView.HangarEnvironment.Underwater
                && Vector3.Distance(p, WorldData.WaterStationPos) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.WorldOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.OctopodOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.GreyOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.BobolianOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.CetiOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.LeonidOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.OccularOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.OldOnesOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.KaamoOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.NivelianOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.MidorianOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.PirateOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.Vossk2Offset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.Nivelian2Offset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.Midorian2Offset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.Pirate2Offset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.WaterOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                // 2026-12-12 (build #377 — Sol planet worlds): clear of every Sol south pad too.
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.MercuryOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.VenusOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.JupiterOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.SaturnOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.UranusOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.NeptuneOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.PlutoOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer()
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.EarthOffset) > WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer())
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Ground);
            }
        }

        private static bool IsNearPad(Vector3 p, StationDef[] defs)
        {
            for (int i = 0; i < defs.Length; i++)
            {
                if (Vector3.Distance(p, defs[i].Pos) <= WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer())
                {
                    return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Station build — build #496: the procedural
        // pressure-hull dock (WaterStationMesh, shared with
        // OceanBuilder.BuildWaterStation): 40x40 m deck over a
        // tapered hull + keel, habitat dome OFF the pad (west)
        // joined by a pressure-tube walkway, dock tower + beacon
        // on the pad's west edge, GarageZone trigger (radius 15)
        // on the pad. No supports to the seabed — the station
        // floats at its pad depth, like the sky station disc and
        // the south water station.
        // ------------------------------------------------------------------
        private void BuildStation(TownId town, Vector3 padCentre)
        {
            // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
            // the Vossk stations wear green neon / beacons.
            WorldId world = WorldData.WorldOf(town);
            GameObject root = new GameObject(town.ToString());
            root.transform.SetParent(transform, false);
            float padY = padCentre.y;
            float px = padCentre.x;
            float pz = padCentre.z;

            // Build #496 (Jesse: better water-station mesh, not
            // flat): procedural pressure-hull dock (Jewel, no
            // download), shared with OceanBuilder's main water
            // station so every station in every world matches.
            // Same 40 x 40 m deck square, top at the pad depth;
            // TryDeckHeight / GarageZone unchanged.
            WaterStationMesh.BuildExterior(root.transform,
                town.ToString(), padCentre, world);

            // Habitat dome WEST of the pad (kept off the pad so the
            // hangar view never clips it), floating with the station
            // + a walkway bridging the gap. Real model (3DAssets.dev,
            // Moon Base Colony pack, CC0) — inflatable dome habitat,
            // scaled to 18 m wide; its airlocks face +/-X, so one
            // always faces the pad/walkway. The procedural dome
            // windows are gone — the real dome carries its own
            // airlock detail.
            Vector3 domeCentre = new Vector3(px - 35f, padY, pz);
            StructureModels.Place(root.transform, "DomeHabitat", town + "Dome",
                new Vector3(domeCentre.x, domeCentre.y + 1f, domeCentre.z), 0f, world);
            // (Walkway is the pressure tube in WaterStationMesh.)

            // Dock tower on the pad's west edge + cyan beacon. Real
            // model (same pack, CC0) — communications relay mast,
            // 10 m tall, base on the pad top; the beacon moves from
            // padY + 12.6 to padY + 10.6 (the mast top).
            StructureModels.Place(root.transform, "RelayMast", town + "Tower",
                new Vector3(px - 16f, padY + 4.99f, pz), 0f, world);
            List<Matrix4x4> towerBeacon = new List<Matrix4x4>();
            towerBeacon.Add(Matrix4x4.TRS(new Vector3(px - 16f, padY + 10.6f, pz),
                Quaternion.identity, new Vector3(1.4f, 1.4f, 1.4f)));
            PropMeshUtil.CreateCombined(town + "TowerBeacon", root.transform, PropMeshUtil.Sphere,
                towerBeacon, WorldMaterials.GetEmissive(WorldTheme.ThemeColor(new Color(0.20f, 0.85f, 1f), world)), false);

            // (Perimeter neon is part of WaterStationMesh now.)

            // Garage trigger on the pad (dock: dive onto the pad and
            // INTERACT — same garage, same roster).
            CreateGarageZone(root.transform, town,
                new Vector3(px, padY, pz), GarageZoneRadius);
        }

        // Same GarageZone trigger the towns / OceanBuilder use.
        private static void CreateGarageZone(Transform parent, TownId town, Vector3 position, float radius)
        {
            GameObject zoneObject = new GameObject("GarageZone_" + town);
            zoneObject.transform.SetParent(parent, false);
            zoneObject.transform.position = position;
            GarageZone zone = zoneObject.AddComponent<GarageZone>();
            zone.Town = town;
            zone.Radius = radius;
        }
    }
}
