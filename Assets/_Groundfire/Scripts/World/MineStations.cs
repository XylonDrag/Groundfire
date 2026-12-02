// Groundfire — underground mine stations (2026-11-30, Jesse:
// underground mine area, 2000x2000 m, floor -500 m).
//
// Three stations on the tunnel-grid junctions (project contract,
// FIXED positions — never retyped here, they live in WorldData):
//   Mine Central .... (0, -500, 0)     centre junction, also the
//                                       arrival point from the
//                                       surface gateway
//   West Drift ...... (-750, -500, 0)  west junction
//   East Drift ...... (750, -500, 0)   east junction
//
// Wiring (this file's job, following the OceanStations pattern):
//   * Each station is a real dockable garage: a GarageZone trigger
//     on its pad, so docking opens the garage, autosaves, and plays
//     the welcome-home line via the ONE shared dock hook in
//     GarageZone.Update — no per-station hook exists or is needed.
//   * Centre-zone radius is 10 m, not the stations' usual 15 m:
//     the return portal stands 14 m east of the arrival point with
//     a 3.5 m trigger (centre (14, -496.8)); a 15 m zone sphere
//     would overlap it (14.36 m between centres < 15 + 3.5), so a
//     player docking from the east could be bounced home instead.
//     A 10 m zone clears it (14.36 > 10 + 3.5), and the arrival
//     point (0, -500, 0) sits at the zone centre, so arriving
//     still lands the player inside the dock prompt at once. The
//     west / east stations keep the usual 15 m. The pad slab is
//     40x40 m at every station; the portal frame stands ON the
//     centre pad (its posts are at x 14, z +/-3.8 — inside the pad)
//     and the pad has no collider, so the portal keeps working
//     exactly as the gateway worker built it.
//   * Dressing is code-built, mine-appropriate, no new models:
//     a steel pad slab, four corner lamp posts with amber lamps
//     (the gateway's amber), and two timber pit-prop frames
//     (posts + lintel) across the pad's north / south edges,
//     echoing the return portal's timber. No colliders anywhere —
//     the dressing can never block a drive-through.
//   * Pad top sits 5 cm proud of the -500 m floor (-499.95 m):
//     the tunnel floor (world worker's) is at -500 m, so a slab
//     top exactly at -500 m would z-fight with it; 5 cm is
//     invisible under the wheels and the vehicle still drives on
//     UndergroundHeightAt (-500 m), not on a deck — there is no
//     deck concept underground, so no TryDeckHeight hookup.
//   * Hangar environment: polls like OceanStations.UpdateEnvironment
//     and sets HangarEnvironment.Underground near these pads,
//     resetting only what it sets. No order dependency on the
//     other pollers: OceanBuilder resets only Sky / Underwater,
//     SpaceEnvironment / MoonStation only Space, so nobody fights
//     over Underground.
//   * Economy: TownIds 19-21 (Enums.cs), arrays grown 19 -> 22
//     (EconomyManager), WaterStation price column shared
//     (CommodityData) — no new price data invented.
//   * Autopilot + markers: TargetLockSystem.BuildStationList
//     enumerates the live GarageZone components, so the stations
//     appear automatically; the Mine kind + tunnel routing live
//     there, and HUD substitutes the surface entrance for the
//     marker while the player is on the surface.
//   * Subs stock here too: VehicleData.IsStockedAt stocks subs at
//     every garage (2026-12-01 Jesse), including the mine stations.
//     Land vehicles stock as usual.
//   * Missions never target these towns (MissionManager picks
//     destinations from TownIds 0-5 only), and NearestTown stays
//     town-only — dying underground respawns at the nearest town,
//     like dying at any other station. No new save fields:
//     SaveData.currentTown stores TownId as int, and appending
//     TownIds is save-safe.
//
// Bootstrapping: GameManager.Start calls MineStations.Ensure()
// right after MineGateway.Ensure() (the gateway's own hookup).
// Idempotent — a second call finds the existing component and
// does nothing, so the stations are never built twice.
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public class MineStations : MonoBehaviour
    {
        private static MineStations instance;
        private bool built;

        // The three stations: town + pad centre (WorldData — the
        // single source of truth for positions, never retyped) +
        // garage-zone radius. Centre is 10 m (see the class doc:
        // a 15 m zone would overlap the return portal's trigger);
        // west / east are the stations' usual 15 m.
        private struct StationDef
        {
            public TownId Town;
            public Vector3 Pos;
            public float ZoneRadius;
            public StationDef(TownId town, Vector3 pos, float zoneRadius)
            {
                Town = town;
                Pos = pos;
                ZoneRadius = zoneRadius;
            }
        }

        private static readonly StationDef[] Stations = new StationDef[]
        {
            new StationDef(TownId.MineCentral, WorldData.MineCentralPos, 10f),
            new StationDef(TownId.MineWestDrift, WorldData.MineWestDriftPos, 15f),
            new StationDef(TownId.MineEastDrift, WorldData.MineEastDriftPos, 15f),
        };

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
        // Vossk mine stations, from WorldData.TownPos (the same
        // positions +20,000 m X). Same radii — the Vossk centre
        // pad has the same 14 m return-portal clearance problem.
        private static readonly StationDef[] VosskStations = new StationDef[]
        {
            new StationDef(TownId.VosskMineCentral, WorldData.TownPos(TownId.VosskMineCentral), 10f),
            new StationDef(TownId.VosskMineWestDrift, WorldData.TownPos(TownId.VosskMineWestDrift), 15f),
            new StationDef(TownId.VosskMineEastDrift, WorldData.TownPos(TownId.VosskMineEastDrift), 15f),
        };

        private StationDef[] MyStations
        {
            get { return World == WorldId.Vossk ? VosskStations : Stations; }
        }

        private const float PadHalfSize = 20f;

        // Pad top 5 cm proud of the -500 m tunnel floor (see the
        // class doc — avoids z-fighting with the world worker's
        // floor mesh; the vehicle still drives at -500 m).
        private const float PadTopOffset = 0.05f;

        /// <summary>
        /// Creates the builder GameObject when the scene has none
        /// (same pattern as MineGateway.Ensure). Called from
        /// GameManager.Start once the mine gateway is ensured.
        /// Idempotent.
        /// </summary>
        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("MineStations");
            go.AddComponent<MineStations>();
        }

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): the Vossk
        // mine stations, built lazily by VosskWorld.EnsureBuilt.
        // Same s_createWorld staging as the other second instances
        // (Awake runs inside AddComponent).
        private static WorldId s_createWorld = WorldId.Terran;
        private static bool s_vosskBuilt;

        /// <summary>Which world's mine these stations are in.</summary>
        public WorldId World { get; private set; }

        public static void EnsureVossk()
        {
            if (s_vosskBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Vossk;
            GameObject go = new GameObject("MineStationsVossk");
            go.AddComponent<MineStations>();
            s_vosskBuilt = true;
        }

        private void Awake()
        {
            World = s_createWorld;
            s_createWorld = WorldId.Terran;
            if (World == WorldId.Terran)
            {
                instance = this;
            }
            if (built)
            {
                return;
            }
            built = true;
            StationDef[] defs = MyStations;
            for (int i = 0; i < defs.Length; i++)
            {
                BuildStation(defs[i].Town, defs[i].Pos, defs[i].ZoneRadius);
            }
        }

        private void Update()
        {
            UpdateEnvironment();
        }

        // Hangar environment (same polling pattern as
        // OceanStations.UpdateEnvironment): near one of these pads
        // the hangar environment is Underground; leaving all mine
        // pads resets it to Ground. Only Underground is owned here
        // — Sky / Underwater / Space belong to the other pollers.
        // FLAG-GUARDED (2026-12-02, build 18): an instance only
        // ever resets what IT set. The old
        // `else if (CurrentEnvironment == Underground)` reset would
        // have made the Terran instance clobber the Vossk one —
        // the player at a Vossk pad is clear of every Terran pad,
        // so the Terran poller would reset Underground to Ground
        // every frame while the player docked in the Vossk mine.
        private bool setUnderground;

        private void UpdateEnvironment()
        {
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return;
            }
            Vector3 p = GameManager.Instance.PlayerVehicle.transform.position;
            if (IsNearPad(p))
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Underground);
                setUnderground = true;
            }
            else if (setUnderground)
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Ground);
                setUnderground = false;
            }
        }

        private bool IsNearPad(Vector3 p)
        {
            StationDef[] defs = MyStations;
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
        // Station build — the ocean stations' shape, mine-dressed:
        // 40x40 m pad slab, four amber lamp posts on the pad corners,
        // two timber pit-prop frames across the north / south edges,
        // GarageZone trigger on the pad. No colliders anywhere — the
        // dressing is visual only and the junction stays a
        // through-route in every direction (the centre pad's east
        // side is the way home through the return portal).
        // ------------------------------------------------------------------
        private void BuildStation(TownId town, Vector3 padCentre, float zoneRadius)
        {
            GameObject root = new GameObject(town.ToString());
            root.transform.SetParent(transform, false);
            float padY = padCentre.y;
            float px = padCentre.x;
            float pz = padCentre.z;

            // Pad slab 40 x 40 m, top 5 cm proud of the tunnel floor.
            List<Matrix4x4> pad = new List<Matrix4x4>();
            pad.Add(Matrix4x4.TRS(new Vector3(px, padY + PadTopOffset - 1f, pz),
                Quaternion.identity, new Vector3(40f, 2f, 40f)));
            PropMeshUtil.CreateCombined(town + "Pad", root.transform, PropMeshUtil.Cube,
                pad, WorldMaterials.Get(new Color(0.22f, 0.24f, 0.28f), 0.4f, 0.6f), false);

            // Corner lamp posts: steel post + amber lamp cube on top,
            // the gateway's amber so the stations read as one mine.
            // Posts stand on the pad edge (x/z +/-18), clear of the
            // driving line through the junction.
            Material steelMat = WorldMaterials.Get(new Color(0.55f, 0.58f, 0.62f), 0.35f, 0.65f);
            Material lampMat = WorldMaterials.GetEmissive(new Color(1.0f, 0.55f, 0.15f), false);
            List<Matrix4x4> posts = new List<Matrix4x4>();
            List<Matrix4x4> lamps = new List<Matrix4x4>();
            float[] corner = new float[] { -18f, 18f };
            for (int ix = 0; ix < 2; ix++)
            {
                for (int iz = 0; iz < 2; iz++)
                {
                    float lx = px + corner[ix];
                    float lz = pz + corner[iz];
                    posts.Add(Matrix4x4.TRS(new Vector3(lx, padY + 1.5f, lz),
                        Quaternion.identity, new Vector3(0.4f, 3f, 0.4f)));
                    lamps.Add(Matrix4x4.TRS(new Vector3(lx, padY + 3.2f, lz),
                        Quaternion.identity, new Vector3(0.8f, 0.8f, 0.8f)));
                }
            }
            PropMeshUtil.CreateCombined(town + "LampPosts", root.transform, PropMeshUtil.Cube,
                posts, steelMat, false);
            PropMeshUtil.CreateCombined(town + "Lamps", root.transform, PropMeshUtil.Cube,
                lamps, lampMat, false);

            // Timber pit-prop frames across the pad's north / south
            // edges (z +/-18): two posts + a lintel, opening 7 m
            // wide x 6 m tall over the N-S tunnel, echoing the
            // return portal's timber. The lintel clears every
            // vehicle (6 m) and has no collider, so driving under
            // it is never blocked.
            Material timberMat = WorldMaterials.Get(new Color(0.45f, 0.32f, 0.18f), 0f, 0.6f);
            List<Matrix4x4> frames = new List<Matrix4x4>();
            for (int s = -1; s <= 1; s += 2)
            {
                float fz = pz + s * 18f;
                frames.Add(Matrix4x4.TRS(new Vector3(px - 3.8f, padY + 3f, fz),
                    Quaternion.identity, new Vector3(0.8f, 6f, 0.8f)));
                frames.Add(Matrix4x4.TRS(new Vector3(px + 3.8f, padY + 3f, fz),
                    Quaternion.identity, new Vector3(0.8f, 6f, 0.8f)));
                frames.Add(Matrix4x4.TRS(new Vector3(px, padY + 6.2f, fz),
                    Quaternion.identity, new Vector3(8.4f, 0.8f, 0.8f)));
            }
            PropMeshUtil.CreateCombined(town + "PitProps", root.transform, PropMeshUtil.Cube,
                frames, timberMat, false);

            // Garage trigger on the pad (dock: drive onto the pad
            // and INTERACT — same garage, same roster, same shared
            // dock hook as every other station).
            CreateGarageZone(root.transform, town,
                new Vector3(px, padY, pz), zoneRadius);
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
