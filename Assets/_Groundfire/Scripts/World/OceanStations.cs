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
            // 2026-12-02 (build 17): both worlds' pads; the reset
            // also requires clearing the Vossk south pad, so it can
            // never clobber Underwater while the player is there.
            if (IsNearPad(p, Stations) || IsNearPad(p, VosskStations))
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Underwater);
            }
            else if (HangarView.CurrentEnvironment == HangarView.HangarEnvironment.Underwater
                && Vector3.Distance(p, WorldData.WaterStationPos) > WorldData.GarageRadius
                && Vector3.Distance(p, WorldData.WaterStationPos + WorldData.WorldOffset) > WorldData.GarageRadius)
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Ground);
            }
        }

        private static bool IsNearPad(Vector3 p, StationDef[] defs)
        {
            for (int i = 0; i < defs.Length; i++)
            {
                if (Vector3.Distance(p, defs[i].Pos) <= WorldData.GarageRadius)
                {
                    return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Station build — the same floating-platform shape as
        // OceanBuilder.BuildWaterStation (copied, not refactored):
        // 40x40 m pad slab, habitat dome OFF the pad (west), walkway,
        // dock tower + beacon on the pad's west edge, perimeter neon,
        // GarageZone trigger (radius 15) on the pad. No supports to
        // the seabed — the platform floats at its pad depth, like
        // the sky station disc and the south water station.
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

            // Pad slab 40 x 40 m, top at the pad depth.
            List<Matrix4x4> pad = new List<Matrix4x4>();
            pad.Add(Matrix4x4.TRS(new Vector3(px, padY - 1f, pz),
                Quaternion.identity, new Vector3(40f, 2f, 40f)));
            PropMeshUtil.CreateCombined(town + "Pad", root.transform, PropMeshUtil.Cube,
                pad, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.22f, 0.24f, 0.28f), world), 0.4f, 0.6f), false);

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
            List<Matrix4x4> walkway = new List<Matrix4x4>();
            walkway.Add(Matrix4x4.TRS(new Vector3(px - 26f, padY - 0.5f, pz),
                Quaternion.identity, new Vector3(12f, 1f, 4f)));
            PropMeshUtil.CreateCombined(town + "Walkway", root.transform, PropMeshUtil.Cube,
                walkway, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.30f, 0.32f, 0.36f), world), 0.4f, 0.5f), false);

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

            // Perimeter neon on the pad edge.
            List<Matrix4x4> neon = new List<Matrix4x4>();
            neon.Add(Matrix4x4.TRS(new Vector3(px, padY + 0.2f, pz - 19.8f),
                Quaternion.identity, new Vector3(40f, 0.35f, 0.3f)));
            neon.Add(Matrix4x4.TRS(new Vector3(px, padY + 0.2f, pz + 19.8f),
                Quaternion.identity, new Vector3(40f, 0.35f, 0.3f)));
            PropMeshUtil.CreateCombined(town + "PadNeon", root.transform, PropMeshUtil.Cube,
                neon, WorldMaterials.NeonBlueFor(world), false);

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
