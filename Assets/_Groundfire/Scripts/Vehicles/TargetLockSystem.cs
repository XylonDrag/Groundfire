using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Target lock + autopilot (2026-11-30, Jesse): the player's
    /// GoF2-style targeting. Attached by VehicleBuilder only to the
    /// PLAYER vehicle (AttachCommonComponents, isPlayer = true).
    ///
    /// NPC LOCK (LOCK button / T in the editor): taps cycle the live
    /// NPCs nearest-first out to NpcLockRange (3000 m, the GoF2
    /// lock-on range — the range at which GoF2 enemies lock on and
    /// open fire, and the wiki's combat-opening range); cycling
    /// past the last one clears the lock. 2026-11-30 (Jesse): the
    /// jump gate is one more candidate in the same cycle — the
    /// zone's gate (the return gate in space, the ground gate on
    /// the ground / in the sky), sorted by distance with the NPCs.
    /// The lock holds by RANGE,
    /// not by camera cone — once locked, the player can turn toward
    /// the target without losing it. It breaks when the target is
    /// destroyed, despawns, or goes past NpcLockBreakRange (3300 m).
    /// One player-held lock, shared by the gun and the missiles:
    /// the missile system fires at it (its cone acquire is only
    /// the fallback when there is no lock), and the gun bends its
    /// shot onto it when it is within the gun's GoF2 range and
    /// roughly ahead (see VehicleWeapon.FireShot). The turrets
    /// ignore the lock (nearest hostile only, per Jesse 2026-11-30).
    ///
    /// SIGHT LOCK-ON (build #240 auto target, reworked build
    /// #403 / v395, Jesse 2026-12-18, GoF2 video: "once an NPC
    /// is in the crosshair it eventually locks on by sight"):
    /// keeping an NPC in the crosshair builds lock progress
    /// over SightLockDwellTime (1.2 s) — HUD closing brackets +
    /// LOCKING % — then it becomes the same player-held NPC
    /// lock the LOCK button makes (missile ready, TARGET
    /// readout, primaries' aim assist). Moving the crosshair
    /// off decays progress at twice the build rate; switching
    /// NPC restarts it. A manual LOCK lock keeps precedence
    /// while the dwell builds and is only replaced when a
    /// sight lock on a different NPC completes; gate and
    /// neighbour-planet locks are never stolen. "In the
    /// crosshair" is the gun's own definition — within
    /// VehicleWeapon.AimAssistMaxAngle (15°) of the active
    /// crosshair ray, inside CurrentLockRange, and in the
    /// vehicle's forward hemisphere — sky, space, driving and
    /// flying alike (the ray is the camera's). The sight lock
    /// clears exactly like a manual one. No auto-fire change:
    /// the guns still only shoot when the player pulls FIRE.
    ///
    /// STATION LOCK / AUTOPILOT (AUTO button / Y in the editor):
    /// taps cycle the stations nearest-first — the three towns, the
    /// oil rig, the sky station, the water stations, the deep
    /// stations, the space station, the moon station and the three
    /// mine stations — and engage the autopilot in VehicleController
    /// at once. The vehicle takes off if needed and flies the route:
    /// ground towns and the rig via a 150 m cruise point (clears
    /// the 120 m hero towers), the sky station up to its 200 m pad,
    /// the water station down through the trench mouth into a dive,
    /// the space station via the jump gate at (0, 300, 0) — and
    /// back through the return gate when the player is already in
    /// space and picks a ground station. A mine station flies to
    /// the surface mine mouth at (40, 0), drops down the shaft
    /// through the gateway, then drives the tunnel grid to the pad
    /// (never across the return-portal edge); already underground
    /// it just drives the tunnels, and a surface station picked
    /// underground refuses with a toast (drive through the return
    /// portal first) — while the mine exit itself, the return
    /// portal at (14, -500, 0), is listed underground as "Mine
    /// Exit — Surface" and the autopilot drives through the ring
    /// to the surface. Arrival lands the vehicle
    /// (ground / rig / sky pad) or just disengages (water pad,
    /// space dock — there is no landing there); the garage prompt
    /// is already showing because the zone trigger fired on entry.
    /// ANY player input — stick, BRAKE, FLY — disengages the
    /// autopilot at once; the player is always in charge.
    ///
    /// DISTANCE GAUGE: the HUD line ("TARGET — Dusthaven 1,240 m")
    /// reads the metres to the locked target — the autopilot
    /// station while autopilot is active, else the locked NPC.
    /// </summary>
    public class TargetLockSystem : MonoBehaviour
    {
        /// <summary>NPC lock range — the GoF2 lock-on range
        /// (~3 km, the range at which GoF2 enemies lock on and open
        /// fire). Note the spawner only keeps NPCs alive within
        /// 300 m (neutrals) / 450 m (police), so in practice locks
        /// only ever acquire NPCs inside that bubble — the range
        /// itself never binds.</summary>
        public const float NpcLockRange = 3000f;

        /// <summary>Lock breaks past this (hysteresis over the
        /// acquire range, so it does not flicker at the edge).</summary>
        public const float NpcLockBreakRange = 3300f;

        /// <summary>Build 372 (Jesse, v371 video): LOCK pressed
        /// while the crosshair is within this angle of the zone
        /// gate locks the gate directly, however many NPCs are
        /// nearer — the gate was buried distance-sorted among
        /// dozens of ships, so LOCK cycled Phantom XT etc. and
        /// never reached it. Same 15° arc as NPC auto-acquire.</summary>
        public const float GateLockPriorityAngle = 15f;

        /// <summary>Build 372: with nothing locked, aiming this
        /// close to the gate centre auto-locks the gate ahead of
        /// any NPC in the wider 15° auto-acquire arc. Tighter
        /// than the LOCK-press arc so merely flying gateward
        /// does not grab the lock.</summary>
        public const float GateAutoAcquireAngle = 10f;

        /// <summary>Build 372: in the plain LOCK cycle the gate
        /// never sits deeper than this index (0-based), so it is
        /// reachable within a few presses even when not looking
        /// at it; nearer NPCs still come first.</summary>
        public const int GateCycleMaxIndex = 3;

        /// <summary>
        /// Live lock-acquire range for the player (2026-11-30, garage
        /// equipment): the GoF2 base 3000 m plus the fitted scanner's
        /// bonus (Telta Quickscan +300 m up to Hiroto Ultrascan +1800 m).
        /// </summary>
        public static float CurrentLockRange
        {
            get { return NpcLockRange + EquipmentEffects.LockRangeBonusM(); }
        }

        /// <summary>Live lock-break range: the acquire range plus the
        /// same 300 m hysteresis as the base values (3300 - 3000).</summary>
        public static float CurrentLockBreakRange
        {
            get { return CurrentLockRange + (NpcLockBreakRange - NpcLockRange); }
        }

        private static TargetLockSystem instance;
        public static TargetLockSystem Instance { get { return instance; } }

        /// <summary>
        /// 2026-12-01 DEST fix: this copy's own controller, cached
        /// in Awake — the only reliable way to tell the player
        /// vehicle's copy from an NPC copy (see
        /// ResolvePlayerSystem). IsPlayerVehicle cannot be the
        /// test: it is the same !isRaider lie (true on NPC
        /// controllers too).
        /// </summary>
        private VehicleController ownController;

        /// <summary>
        /// 2026-12-01 DEST fix: true only while this copy rides on
        /// the vehicle GameManager currently owns as the player
        /// vehicle. Resolved every frame in Update (see
        /// ResolvePlayerSystem) — never in Awake, where
        /// GameManager.PlayerVehicle still points at the previous
        /// vehicle (or null on the first build).
        /// </summary>
        private bool isPlayerSystem;

        /// <summary>The locked NPC, or null. Read by the missile
        /// system and the gun's aim assist (the turrets ignore it —
        /// nearest hostile only).</summary>
        public NpcAI LockedNpc { get; private set; }

        public bool HasNpcLock { get { return LockedNpc != null; } }

        /// <summary>2026-11-30 (Jesse): the jump gate as a LOCK
        /// target — the zone's gate (the return gate while in space,
        /// the ground gate on the ground / in the sky), locked like
        /// an NPC in the same nearest-first cycle. LockedNpc stays
        /// null under a gate lock, so the gun and the missiles
        /// (which read LockedNpc only) never fire at it.</summary>
        public bool HasGateLock { get; private set; }

        /// <summary>Position of the locked gate (its centre).</summary>
        public Vector3 LockedGatePosition { get; private set; }

        /// <summary>Which gate is locked: true = the return gate
        /// (space side), false = the ground gate.</summary>
        public bool LockedGateIsReturn { get; private set; }

        /// <summary>Red crosshair / lock state: an NPC lock or a
        /// gate lock alike (HUD + MobileControls tint on this).</summary>
        public bool HasAnyLock { get { return HasNpcLock || HasGateLock; } }

        /// <summary>Build #403 sight lock-on: seconds an NPC must
        /// stay in the crosshair arc before the sight lock
        /// completes (GoF2-style dwell, Jesse's video).</summary>
        public const float SightLockDwellTime = 1.2f;

        /// <summary>Progress decay multiplier when the crosshair
        /// leaves the candidate: progress drains twice as fast
        /// as it built, so a brief slip costs but does not
        /// instantly wipe a nearly-complete lock.</summary>
        public const float SightLockDecayRate = 2f;

        /// <summary>The NPC the crosshair is currently dwelling
        /// on (null when no sight lock is building/decaying).</summary>
        public NpcAI SightLockCandidate { get; private set; }

        /// <summary>Sight-lock progress 0..1 (HUD brackets/%).</summary>
        public float SightLockProgress01 { get; private set; }

        public bool IsSightLocking
        {
            get { return SightLockCandidate != null && SightLockProgress01 > 0f; }
        }

        /// <summary>Station lock: display name of the autopilot
        /// destination ("Dusthaven", "Sky Station", …).</summary>
        public string StationTargetName { get; private set; }

        /// <summary>Station lock: final waypoint (the garage / pad /
        /// dock itself) — the distance gauge measures to this.</summary>
        public Vector3 StationTargetPosition { get; private set; }

        public bool HasStationLock { get; private set; }

        // 2026-12-01 (Jesse): public so the HUD can filter station
        // markers by zone (space vs ground) — the kind is the
        // game's own classification from BuildStationList.
        public enum StationKind { Ground, Sky, Water, Space, Mine }

        private sealed class StationDestination
        {
            public string Name;
            public StationKind Kind;
            // The garage zone centre itself (the trigger the player
            // drives/flys into) — the autopilot's final waypoint.
            public Vector3 Position;
            public float ArriveRadius;
            // 2026-12-02 (galaxy map, build 19): the garage
            // zone's TownId — the trip's Leg 2 finds the
            // destination world's Dusthaven by town, not by
            // position (the space dock and moon station carry
            // the same Dusthaven placeholder town, so the Kind
            // filter in the Leg 2 lookup is load-bearing).
            public TownId Town;
            // 2026-12-02 (galaxy map, build 22 — Kahdor
            // cross-world): which homeworld this station lives
            // in. BuildStationListForWorld tags every row it
            // returns, so Kahdor can list both worlds.
            public WorldId World;
            // 2026-12-01 (Jesse): true for the synthetic mine-exit
            // destination (not a garage zone) — EngageStation
            // appends the drive-through waypoint past the ring for
            // it (see AppendMineExitDriveThrough).
            public bool IsMineExit;
            // 2026-12-02 (build #46, Jesse — target practice
            // range): true for the synthetic range destination (not
            // a garage zone) — EngageStation passes dock=false for
            // it, so the autopilot arrives and disengages and no
            // garage is ever opened there.
            public bool IsTargetRange;
        }

        /// <summary>2026-11-30: one LOCK-cycle entry — a live NPC,
        /// or the zone's jump gate (Npc null, IsGate true).</summary>
        private struct LockCandidate
        {
            public NpcAI Npc;
            public bool IsGate;
            public Vector3 GatePosition;
            public bool GateIsReturn;
            public float Distance;
        }

        /// <summary>
        /// The autopilot destinations, discovered from the
        /// live GarageZone components — the same triggers that open
        /// the garage, so the autopilot always aims at the real
        /// pad, never a stale constant. Rebuilt on every AUTO tap
        /// (the zones are all built by then). The space dock's zone
        /// carries Town = Dusthaven (placeholder), so it is classified
        /// by PROXIMITY (within 500 m of the station), not by
        /// TownId — the check lives inside the Dusthaven case, so
        /// the east ocean stations (local x 4000-4200, all
        /// underwater) are never mistaken for the space dock
        /// (local -1550, y 250): they sit ~5600 m from it.
        /// The moon station's zone carries the same placeholder at
        /// (-800, 350, 1200), so the Dusthaven case checks proximity
        /// to the moon pad first and names it "Moon Station" —
        /// otherwise AUTO would list two "Space Station" entries
        /// and CycleStationLock's name match could never advance
        /// past the first one. Names are unique across the list.
        /// 2026-12-07 (build #251): the dock and the moon moved
        /// by Δ = (−9550, +550) — the old test was x > 4000,
        /// which no longer separates the dock from the ground
        /// (the dock now sits inside the ground x-range).
        /// 2026-12-01 (Jesse): while the player is underground a
        /// twenty-fifth entry is appended below — the mine exit
        /// ("Mine Exit — Surface"), a synthetic destination, not
        /// a garage zone.
        /// 2026-12-02 (galaxy map, build 18 — Vossk copy): the
        /// list is WORLD-FILTERED — only zones in the queried
        /// world (by position x; the worlds are 20 km apart, so
        /// the split is clean). DEST stays current-world-only
        /// (cross-world DEST is build 6). The 22 Vossk towns get their own cases with
        /// " — Vossk" names; the VosskDusthaven case mirrors the
        /// Terran placeholder classification (moon pad (19250,
        /// 350, 1200), space dock (18450, 250, 550), real town
        /// (19400, ground)) — the old Terran x &gt; 4000 test would
        /// misclassify the Vossk town itself.
        /// 2026-12-07 (build #251): the moon pad and the dock
        /// moved by Δ = (−9550, +550) with the space layer.
        /// </summary>
        private static GarageZone[] s_zoneCache;
        private static float s_zoneCacheAt = -100f;

        private static List<StationDestination> BuildStationList()
        {
            return BuildStationListForWorld(GameManager.CurrentWorld);
        }

        /// <summary>
        /// 2026-12-02 (galaxy map, build 22 — Kahdor cross-world):
        /// the world-parameterized list. DEST / AUTO / DOCK read
        /// the current world through BuildStationList(); Kahdor
        /// reads both worlds through GetKahdorDestinations().
        /// </summary>
        private static List<StationDestination> BuildStationListForWorld(WorldId world)
        {
            return BuildStationListForWorld(world, null);
        }

        // Build #404: zones pre-scanned once by the caller.
        // GetKahdorDestinations used to call this per built
        // world, and each call ran a full FindObjectsByType
        // over every GarageZone in the scene — with hundreds
        // of worlds built that froze the picker open.
        private static List<StationDestination> BuildStationListForWorld(
            WorldId world, GarageZone[] preScannedZones)
        {
            List<StationDestination> list = new List<StationDestination>();
            // v653 (Jesse video 2026-12-31, 4 fps stretches):
            // HUD station markers rebuild this list every 1 s
            // and every rebuild ran FindObjectsByType over the
            // WHOLE scene (every built world resident) -- a
            // periodic full-scene scan hitch that grows with
            // every system visited. Cache the zone array for
            // 5 s; zones only appear when a world builds, and
            // a destroyed zone in the cache is skipped by the
            // null check below until the next refresh.
            GarageZone[] zones = preScannedZones;
            if (zones == null)
            {
                if (s_zoneCache == null
                    || Time.unscaledTime - s_zoneCacheAt > 5f)
                {
                    s_zoneCache = FindObjectsByType<GarageZone>(
                        FindObjectsSortMode.None);
                    s_zoneCacheAt = Time.unscaledTime;
                }
                zones = s_zoneCache;
            }
            for (int i = 0; i < zones.Length; i++)
            {
                GarageZone zone = zones[i];
                if (zone == null)
                {
                    continue;
                }
                Vector3 pos = zone.transform.position;
                // 2026-12-02 (galaxy map, build 18): world filter
                // — a station in the other world is never a
                // destination here.
                if (WorldData.WorldForX(pos.x) != world)
                {
                    continue;
                }
                StationDestination dest = new StationDestination
                {
                    Town = zone.Town,
                    World = world,
                    Position = pos,
                    // Build #398 (Jesse: Enterprise docking):
                    // autopilot capture / DOCK in-place reach
                    // follows hull size -- a 150 m hull captures
                    // 90 m from the pad centre instead of having
                    // to fly its centre into the station mesh.
                    // 2026-12-26 (Jesse): capture is the pad /
                    // hull centre itself (CaptureRadiusFor), not
                    // the 45 m dock reach -- the route brings
                    // the vehicle inside the hangar / garage
                    // before arrival docks it, instead of
                    // stopping just outside.
                    ArriveRadius = zone.CaptureRadiusFor(
                        GameManager.Instance != null
                            ? GameManager.Instance.PlayerVehicle : null)
                };
                // 2026-12-15 (build #390 / v382 — Dune system):
                // Dune stations classify by slot, generic over
                // all 24 planets — slot 0 is the ground town /
                // space-dock placeholder twin (500 m proximity,
                // the Earth pattern), slot 4 the sky station,
                // slots 19-21 mine slots (dormant — no Dune
                // mine interior — but classified Mine if a zone
                // ever exists), underwater slots Water, the
                // rest Ground. Names from DuneData.
                if (zone.SpaceOnlyDock
                    && !string.IsNullOrEmpty(zone.DockLabel))
                {
                    // 2026-12-25 (Jesse): dockable capital ship —
                    // a space destination under its own name, not
                    // the station twin town it shares stock with.
                    dest.Name = zone.DockLabel;
                    dest.Kind = StationKind.Space;
                    list.Add(dest);
                    continue;
                }
                if (WorldData.IsGenericTown(zone.Town))
                {
                    int slot = WorldData.GenericTownSlot(zone.Town);
                    if (slot == 0
                        && Vector3.Distance(pos, StationMaterials.StationDockPositionFor(world)) <= 500f)
                    {
                        dest.Name = DuneData.NameFor(world) + " Station";
                        dest.Kind = StationKind.Space;
                    }
                    else
                    {
                        dest.Name = DuneData.TownName(zone.Town);
                        dest.Kind = slot == 4 ? StationKind.Sky
                            : slot >= 19 && slot <= 21 ? StationKind.Mine
                            : WorldData.IsUnderwaterStation(zone.Town)
                            ? StationKind.Water
                            : StationKind.Ground;
                    }
                    list.Add(dest);
                    continue;
                }
                switch (zone.Town)
                {
                    case TownId.Dusthaven:
                        // The space dock's zone carries Town =
                        // Dusthaven (placeholder): proximity to the
                        // station is the space dock (station
                        // (-1550, 250, 550)); the real town is at
                        // x -600. The check must live here, not
                        // before the switch — DeepStationEast sits
                        // at x 4200 underwater and must never
                        // classify as the space dock.
                        // 2026-11-30 moon station: its zone carries
                        // the same placeholder at (-800, 350, 1200),
                        // so check proximity to the moon pad first —
                        // 500 m cleanly separates the two pads
                        // (~1000 m apart). Kind stays Space: the
                        // route (ground gate, then a straight flight
                        // from the space arrival point) is the same
                        // as the space station's.
                        // 2026-12-07 (build #251): the old test was
                        // pos.x > 4000 — after the move the station
                        // sits at x -1550, inside the ground
                        // x-range, so the test is proximity to the
                        // station (500 m), the same pattern as the
                        // moon-pad test above.
                        if (Vector3.Distance(pos, MoonStation.PadPosition) <= 500f)
                        {
                            dest.Name = "Moon Station";
                            dest.Kind = StationKind.Space;
                        }
                        else if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Terran)) <= 500f)
                        {
                            dest.Name = "Space Station";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Dusthaven";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.IronFlats:
                        dest.Name = "Iron Flats";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.Rustport:
                        dest.Name = "Rustport";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.OilRig:
                        dest.Name = "Oil Rig";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.SkyStation:
                        dest.Name = "Sky Station";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.WaterStation:
                        dest.Name = "Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterStationNorth:
                        dest.Name = "North Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterStationEast:
                        dest.Name = "East Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterStationWest:
                        dest.Name = "West Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.DeepStationNorth:
                        dest.Name = "North Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.DeepStationEast:
                        dest.Name = "East Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.DeepStationWest:
                        dest.Name = "West Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.DeepStationSouth:
                        dest.Name = "South Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.DeepStationAbyss:
                        dest.Name = "Abyss Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    // 2026-12-07 (build #253 — Jesse: more stations
                    // under the water): the six new Terran underwater
                    // stations (TownIds 88-93) — Kind Water, so the
                    // water route (dive to the pad) applies.
                    case TownId.WaterStationFarNorth:
                        dest.Name = "Far North Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.DeepStationNorthEast:
                        dest.Name = "North-East Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.DeepStationNorthWest:
                        dest.Name = "North-West Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.DeepStationSouthEast:
                        dest.Name = "South-East Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.DeepStationSouthWest:
                        dest.Name = "South-West Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.DeepStationFarSouth:
                        dest.Name = "Far South Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    // 2026-11-30 (Jesse: new ground regions): one
                    // garage town per new region — ground garages
                    // like the desert towns, so the ground route
                    // (cruise 150 m over the pad, 14 m, then the
                    // zone centre; arrive radius = the zone radius)
                    // applies unchanged. Names are the town names,
                    // as the garage header spells them.
                    case TownId.Timberfall:
                        dest.Name = "Timberfall";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.Goldfield:
                        dest.Name = "Goldfield";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.Canopy:
                        dest.Name = "Canopy";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.Frostholm:
                        dest.Name = "Frostholm";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.Stonepeak:
                        dest.Name = "Stonepeak";
                        dest.Kind = StationKind.Ground;
                        break;
                    // 2026-11-30 (Jesse: underground mine): the
                    // three mine stations — Kind.Mine, routed by
                    // EngageStation (fly to the surface mouth, then
                    // the tunnel grid once underground), never by
                    // the Ground / Water routes, which would fly
                    // straight down through 500 m of rock.
                    case TownId.MineCentral:
                        dest.Name = "Mine Central";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.MineWestDrift:
                        dest.Name = "West Drift";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.MineEastDrift:
                        dest.Name = "East Drift";
                        dest.Kind = StationKind.Mine;
                        break;
                    // 2026-12-06 (build #174 — Vossk station
                    // names): the 22 Vossk mirror towns — same
                    // kinds as their Terran twins, real GoF2 Vossk
                    // station names (the garage header spells them
                    // the same way). VosskDusthaven mirrors the
                    // Terran placeholder classification: its zone
                    // also stands in for the Vossk space dock
                    // (18450, 250, 550) and the Vossk moon station
                    // (19200, 350, 1200) — the moon-pad proximity
                    // check first (500 m cleanly separates the two
                    // pads, ~1000 m apart), then proximity to the
                    // station for the space dock (the real Vossk
                    // town sits at x 19400).
                    // 2026-12-07 (build #251): the old test was
                    // pos.x > 24000 — after the move the station
                    // sits at x 18450, inside the ground x-range,
                    // so the test is proximity (500 m), the same
                    // pattern as the moon-pad test.
                    case TownId.VosskDusthaven:
                        if (Vector3.Distance(pos, MoonStation.PadPositionFor(WorldId.Vossk)) <= 500f)
                        {
                            dest.Name = "Moon Station — Vossk";
                            dest.Kind = StationKind.Space;
                        }
                        else if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Vossk)) <= 500f)
                        {
                            dest.Name = "N'arrki";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "B'akrram";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.VosskIronFlats:
                        dest.Name = "E'kkide";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VosskRustport:
                        dest.Name = "Makke S'ik";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VosskOilRig:
                        dest.Name = "A'rk Oomk";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VosskSkyStation:
                        dest.Name = "Bak W'ok";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.VosskWaterStation:
                        dest.Name = "Vu's";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VosskWaterStationNorth:
                        dest.Name = "Bor M'okk";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VosskWaterStationEast:
                        dest.Name = "Bak S'ondorr";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VosskWaterStationWest:
                        dest.Name = "Kan'Tarr";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VosskDeepStationNorth:
                        dest.Name = "S'porrk";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VosskDeepStationEast:
                        dest.Name = "Ukka N'ima";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VosskDeepStationWest:
                        dest.Name = "Ekrr U'rra";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VosskDeepStationSouth:
                        dest.Name = "K'ane";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VosskDeepStationAbyss:
                        dest.Name = "Narsaxa";
                        dest.Kind = StationKind.Water;
                        break;
                    // 2026-12-07 (build #253): the six new Vossk
                    // underwater stations (TownIds 94-99) — real
                    // GoF2 Vossk station names, continuing the #174
                    // list in wiki system/table order (same names
                    // as the garage header), Kind Water.
                    case TownId.VosskWaterStationFarNorth:
                        dest.Name = "Me'tokka";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VosskDeepStationNorthEast:
                        dest.Name = "P'errka";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VosskDeepStationNorthWest:
                        dest.Name = "Ma'rrkka";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VosskDeepStationSouthEast:
                        dest.Name = "M'Ankk";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VosskDeepStationSouthWest:
                        dest.Name = "Va'lerrm";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VosskDeepStationFarSouth:
                        dest.Name = "O'muarkk";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VosskTimberfall:
                        dest.Name = "Kkit S'ukk";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VosskGoldfield:
                        dest.Name = "L'ikirr";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VosskCanopy:
                        dest.Name = "S'inokk";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VosskFrostholm:
                        dest.Name = "F'err";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VosskStonepeak:
                        dest.Name = "B'akka";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VosskMineCentral:
                        dest.Name = "B'errokk";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.VosskMineWestDrift:
                        dest.Name = "Ga'kkrr";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.VosskMineEastDrift:
                        dest.Name = "T'rry T'rry";
                        dest.Kind = StationKind.Mine;
                        break;
                    // 2026-12-06 (build #174 — invented Void
                    // names): the 22 Void mirror towns — same
                    // kinds as their Terran twins, all-new invented
                    // alien names (the garage header spells them
                    // the same way; MissionText.TownName matches).
                    // Only the 8 ground towns + SkyStation are
                    // ever BUILT (build #144) — the water/deep/
                    // mine/oil-rig cases below are dormant until
                    // a builder creates those zones, so they can
                    // never leak into the pickers today (the list
                    // reads live GarageZones, not the enum).
                    // VoidDusthaven has NO moon-pad check: there
                    // is no moon in the Void world, so no moon
                    // station zone can ever carry this town. The
                    // space dock (38450, 250, 550) is tested by
                    // proximity (500 m) — the real town sits at
                    // 39400, 950 m from the station, so the two
                    // never collide.
                    // 2026-12-07 (build #251): the old test was
                    // pos.x > 44000 — after the move the station
                    // sits at x 38450, inside the ground x-range.
                    case TownId.VoidDusthaven:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Void)) <= 500f)
                        {
                            dest.Name = "Zhar'vox";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Xy'thar";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.VoidIronFlats:
                        dest.Name = "Nulvok";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VoidRustport:
                        dest.Name = "Kressh'val";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VoidOilRig:
                        dest.Name = "Thoom'ra";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VoidSkyStation:
                        dest.Name = "Zeph'nyx";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.VoidWaterStation:
                        dest.Name = "V'lorr";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VoidWaterStationNorth:
                        dest.Name = "Qil'thar";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VoidWaterStationEast:
                        dest.Name = "Morr'ak";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VoidWaterStationWest:
                        dest.Name = "Syv'nox";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VoidDeepStationNorth:
                        dest.Name = "Drek'vul";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VoidDeepStationEast:
                        dest.Name = "Ull'zar";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VoidDeepStationWest:
                        dest.Name = "Nyx'tor";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VoidDeepStationSouth:
                        dest.Name = "Vel'karr";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VoidDeepStationAbyss:
                        dest.Name = "Vex'null";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.VoidTimberfall:
                        dest.Name = "Pyl'vok";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VoidGoldfield:
                        dest.Name = "Grax'tul";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VoidCanopy:
                        dest.Name = "Esh'niir";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VoidFrostholm:
                        dest.Name = "Krov'ash";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VoidStonepeak:
                        dest.Name = "Tal'vorn";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.VoidMineCentral:
                        dest.Name = "Oxx'vane";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.VoidMineWestDrift:
                        dest.Name = "Dusk'ral";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.VoidMineEastDrift:
                        dest.Name = "Mirr'shak";
                        dest.Kind = StationKind.Mine;
                        break;
                    // 2026-12-07 (build #210 — Jesse: all-new Martian
                    // names): the 22 Mars mirror towns — same kinds as
                    // their Terran twins, invented Martian names
                    // (real Mars features / mythology), matching the
                    // garage header and the mission board. The Mars
                    // space dock reads "Lowell" (Percival Lowell —
                    // the Mars space station is the Binon mesh, but
                    // Binon is the Terran station's name).
                    // Only the 8 ground towns + SkyStation are
                    // ever BUILT — the water/deep/mine/oil-rig
                    // cases below are dormant until a builder
                    // creates those zones, so they can never leak
                    // into the pickers today (the list reads live
                    // GarageZones, not the enum). MarsDusthaven
                    // has NO moon-pad check: there is no moon in
                    // the Mars world, so no moon station zone can
                    // ever carry this town. The space dock (58450,
                    // 250, 550) is tested by proximity (500 m) —
                    // the real town sits at 59400, 950 m from the
                    // station, so the two never collide.
                    // 2026-12-07 (build #251): the old test was
                    // pos.x > 64000 — after the move the station
                    // sits at x 58450, inside the ground x-range.
                    case TownId.MarsDusthaven:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Mars)) <= 500f)
                        {
                            dest.Name = "Lowell";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Ares";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.MarsIronFlats:
                        dest.Name = "Tharsis";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MarsRustport:
                        dest.Name = "Syrtis";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MarsOilRig:
                        dest.Name = "Utopia";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MarsSkyStation:
                        dest.Name = "Phobos";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.MarsWaterStation:
                        dest.Name = "Acidalia";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MarsWaterStationNorth:
                        dest.Name = "Chryse";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MarsWaterStationEast:
                        dest.Name = "Xanthe";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MarsWaterStationWest:
                        dest.Name = "Arabia";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MarsDeepStationNorth:
                        dest.Name = "Erebus";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MarsDeepStationEast:
                        dest.Name = "Jezero";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MarsDeepStationWest:
                        dest.Name = "Gale";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MarsDeepStationSouth:
                        dest.Name = "Gusev";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MarsDeepStationAbyss:
                        dest.Name = "Valles";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MarsTimberfall:
                        dest.Name = "Elysium";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MarsGoldfield:
                        dest.Name = "Hellas";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MarsCanopy:
                        dest.Name = "Argyre";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MarsFrostholm:
                        dest.Name = "Meridiani";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MarsStonepeak:
                        dest.Name = "Olympus";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MarsMineCentral:
                        dest.Name = "Schiaparelli";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.MarsMineWestDrift:
                        dest.Name = "Noctis";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.MarsMineEastDrift:
                        dest.Name = "Tartarus";
                        dest.Kind = StationKind.Mine;
                        break;
                    // 2026-12-08 (build #257 — three new worlds):
                    // the 22 Nivelian towns — same kinds as their
                    // Terran twins, proposed creative names
                    // (Nehébru, Katashán, Vélar…), matching the
                    // garage header and the mission board. The
                    // Nivelian / Midorian town names and the sky-
                    // station names ("Azzura" / "Aurea") are
                    // PROPOSALS (Jesse to approve / adjust). The
                    // water / deep / mine / oil-rig cases are
                    // dormant until a builder creates those zones,
                    // like the Void / Mars blocks above — the list
                    // reads live GarageZones, not the enum, so they
                    // can never leak into the pickers today.
                    // NivelianNehebru mirrors the Void / Mars
                    // placeholder classification: its zone also
                    // stands in for the Nivelian space dock
                    // (78450, 250, 550), tested by proximity
                    // (500 m) — the real town sits at 79400, 950 m
                    // from the station, so the two never collide.
                    // No moon-pad check: there is no moon in the
                    // Nivelian world. The space station's display
                    // name "Nivelian Station" is a proposal — the
                    // station pick is Jesse's call (design §12.1).
                    case TownId.NivelianNehebru:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Nivelian)) <= 500f)
                        {
                            dest.Name = "Nivelian Station";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Nehébru";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.NivelianKatashan:
                        dest.Name = "Katashán";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.NivelianVelar:
                        dest.Name = "Vélar";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.NivelianOilRig:
                        dest.Name = "Nivelian Oil Rig";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.NivelianSkyStation:
                        dest.Name = "Azzura";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.NivelianWaterStation:
                        dest.Name = "Nivelian Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.NivelianWaterStationNorth:
                        dest.Name = "Nivelian North Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.NivelianWaterStationEast:
                        dest.Name = "Nivelian East Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.NivelianWaterStationWest:
                        dest.Name = "Nivelian West Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.NivelianDeepStationNorth:
                        dest.Name = "Nivelian North Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.NivelianDeepStationEast:
                        dest.Name = "Nivelian East Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.NivelianDeepStationWest:
                        dest.Name = "Nivelian West Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.NivelianDeepStationSouth:
                        dest.Name = "Nivelian South Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.NivelianDeepStationAbyss:
                        dest.Name = "Nivelian Abyss Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.NivelianSylvara:
                        dest.Name = "Sylvara";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.NivelianAzzurra:
                        dest.Name = "Azzurra";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.NivelianCaelum:
                        dest.Name = "Caelum";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.NivelianNivara:
                        dest.Name = "Nivara";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.NivelianThalassa:
                        dest.Name = "Thalassa";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.NivelianMineCentral:
                        dest.Name = "Nivelian Mine Central";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.NivelianMineWestDrift:
                        dest.Name = "Nivelian West Drift";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.NivelianMineEastDrift:
                        dest.Name = "Nivelian East Drift";
                        dest.Kind = StationKind.Mine;
                        break;
                    // 2026-12-08 (build #257): the 22 Midorian
                    // towns — same shape as Nivelian (proposed
                    // creative names Var Hastra, Sao Noma,
                    // Aurum…; sky station "Aurea"; space station
                    // "Midorian Station" is a proposal).
                    case TownId.MidorianVarHastra:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Midorian)) <= 500f)
                        {
                            dest.Name = "Midorian Station";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Var Hastra";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.MidorianSaoNoma:
                        dest.Name = "Sao Noma";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MidorianAurum:
                        dest.Name = "Aurum";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MidorianOilRig:
                        dest.Name = "Midorian Oil Rig";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MidorianSkyStation:
                        dest.Name = "Aurea";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.MidorianWaterStation:
                        dest.Name = "Midorian Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MidorianWaterStationNorth:
                        dest.Name = "Midorian North Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MidorianWaterStationEast:
                        dest.Name = "Midorian East Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MidorianWaterStationWest:
                        dest.Name = "Midorian West Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MidorianDeepStationNorth:
                        dest.Name = "Midorian North Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MidorianDeepStationEast:
                        dest.Name = "Midorian East Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MidorianDeepStationWest:
                        dest.Name = "Midorian West Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MidorianDeepStationSouth:
                        dest.Name = "Midorian South Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MidorianDeepStationAbyss:
                        dest.Name = "Midorian Abyss Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.MidorianSolara:
                        dest.Name = "Solara";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MidorianHelios:
                        dest.Name = "Helios";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MidorianCitrine:
                        dest.Name = "Citrine";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MidorianTopaz:
                        dest.Name = "Topaz";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MidorianSaffron:
                        dest.Name = "Saffron";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.MidorianMineCentral:
                        dest.Name = "Midorian Mine Central";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.MidorianMineWestDrift:
                        dest.Name = "Midorian West Drift";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.MidorianMineEastDrift:
                        dest.Name = "Midorian East Drift";
                        dest.Kind = StationKind.Mine;
                        break;
                    // 2026-12-08 (build #257 — Jesse, settled
                    // 2026-12-08 00:58 / 01:00 / 01:02 EST): the
                    // 30 Pirate towns — SIXTEEN ground towns named
                    // after real historical pirates AND mythical /
                    // fictional pirates (all Jesse's words), plus
                    // the oil rig, sky station and water / deep /
                    // mine towns. The sky station "The Crow's
                    // Nest" is a proposal; the space station reads
                    // "Pirate Outpost" (Jesse: "Use the Pirate
                    // outpost mesh from gof2").
                    case TownId.PirateJackSparrow:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Pirate)) <= 500f)
                        {
                            dest.Name = "Pirate Outpost";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Jack Sparrow";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.PirateDaveyJones:
                        dest.Name = "Davey Jones";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateOneEyedWillie:
                        dest.Name = "One Eyed Willie";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateCaptainHook:
                        dest.Name = "Captain Hook";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateBlackbeard:
                        dest.Name = "Blackbeard";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateCaptainKidd:
                        dest.Name = "Captain Kidd";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateAnneBonny:
                        dest.Name = "Anne Bonny";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateHenryMorgan:
                        dest.Name = "Henry Morgan";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateLongJohnSilver:
                        dest.Name = "Long John Silver";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateCaptainFlint:
                        dest.Name = "Captain Flint";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateHectorBarbossa:
                        dest.Name = "Hector Barbossa";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateDreadPirateRoberts:
                        dest.Name = "Dread Pirate Roberts";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateCalicoJack:
                        dest.Name = "Calico Jack";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateBartholomewRoberts:
                        dest.Name = "Bartholomew Roberts";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateMaryRead:
                        dest.Name = "Mary Read";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateEdwardLow:
                        dest.Name = "Edward Low";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateOilRig:
                        dest.Name = "Pirate Oil Rig";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.PirateSkyStation:
                        dest.Name = "The Crow's Nest";
                        dest.Kind = StationKind.Sky;
                        break;
                    // 2026-12-08 (build #260): the seven new
                    // worlds' sky stations (TownIds 178 / 200 /
                    // 222 / 244 / 266 / 288 / 310). Names are
                    // PROPOSED (design §5.2): Apocce is the
                    // grounded Octopod station name and Edzoe
                    // VIII the grounded Leonid station; Torus /
                    // Koiss are the grounded Grey / Ceti planet
                    // names; Zoboon Orbital / Ocula Orbital /
                    // Old Ones Station are
                    // invented — Jesse can rename any of them.
                    // Only the sky station is classified here —
                    // the other new-world towns are classified by
                    // the world builders' station lists (same
                    // shape as Nivelian / Midorian / Pirate).
                    case TownId.OctopodSkyStation:
                        dest.Name = "Apocce";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.GreySkyStation:
                        dest.Name = "Torus Orbital";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.BobolianSkyStation:
                        dest.Name = "Zoboon Orbital";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.CetiSkyStation:
                        dest.Name = "Koiss Orbital";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.LeonidSkyStation:
                        dest.Name = "Edzoe VIII";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.OccularSkyStation:
                        dest.Name = "Ocula Orbital";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.OldOnesSkyStation:
                        dest.Name = "Old Ones Station";
                        dest.Kind = StationKind.Sky;
                        break;
                    // 2026-12-08 (build #264 — Kaamo World): the
                    // 22 Kaamo towns (TownIds 328–349) — same
                    // shape as Nivelian (design §5.3 — casino
                    // names are PROPOSED, Jesse to approve /
                    // adjust; sky station "The House" is the
                    // §5.2 proposal). KaamoJackpot mirrors the
                    // Nivelian / Midorian placeholder
                    // classification: its zone also stands in for
                    // the Kaamo space dock (278450, 250, 550),
                    // tested by proximity (500 m) — the real town
                    // sits at 279400, 950 m from the station, so
                    // the two never collide. No moon-pad check:
                    // there is no moon in the Kaamo world. The
                    // space station's display name "Kaamo Club"
                    // is SETTLED (Jesse, 01:44 EST — the actual
                    // GoF2 Kaamo Club station mesh, design §5.1).
                    case TownId.KaamoJackpot:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Kaamo)) <= 500f)
                        {
                            dest.Name = "Kaamo Club";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Jackpot";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.KaamoRoulette:
                        dest.Name = "Roulette";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.KaamoBlackjack:
                        dest.Name = "Blackjack";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.KaamoOilRig:
                        dest.Name = "Kaamo Oil Rig";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.KaamoSkyStation:
                        dest.Name = "The House";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.KaamoWaterStation:
                        dest.Name = "Kaamo Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.KaamoWaterStationNorth:
                        dest.Name = "Kaamo North Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.KaamoWaterStationEast:
                        dest.Name = "Kaamo East Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.KaamoWaterStationWest:
                        dest.Name = "Kaamo West Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.KaamoDeepStationNorth:
                        dest.Name = "Kaamo North Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.KaamoDeepStationEast:
                        dest.Name = "Kaamo East Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.KaamoDeepStationWest:
                        dest.Name = "Kaamo West Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.KaamoDeepStationSouth:
                        dest.Name = "Kaamo South Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.KaamoDeepStationAbyss:
                        dest.Name = "Kaamo Abyss Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.KaamoHighRoller:
                        dest.Name = "High Roller";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.KaamoMonteCarlo:
                        dest.Name = "Monte Carlo";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.KaamoNeonRow:
                        dest.Name = "Neon Row";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.KaamoDoubleDown:
                        dest.Name = "Double Down";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.KaamoSnakeEyes:
                        dest.Name = "Snake Eyes";
                        dest.Kind = StationKind.Ground;
                        break;
                    case TownId.KaamoMineCentral:
                        dest.Name = "Kaamo Mine Central";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.KaamoMineWestDrift:
                        dest.Name = "Kaamo West Drift";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.KaamoMineEastDrift:
                        dest.Name = "Kaamo East Drift";
                        dest.Kind = StationKind.Mine;
                        break;
                    // 2026-12-08 (build #266 — Water World): the
                    // 19 Water underwater stations (TownIds
                    // 350–368) + 3 dormant mine slots (369–371,
                    // no mine in Water World — design §11). Names
                    // are the §5.3 water-themed proposals (Jesse
                    // to approve / adjust). WaterAbyss mirrors
                    // the KaamoJackpot placeholder
                    // classification: its zone also stands in for
                    // the Water space dock (298450, 250, 550),
                    // tested by proximity (500 m) — the real town
                    // sits at (300000, −500, 8000), ~7.6 km from
                    // the station, so the two never collide. No
                    // moon-pad check: there is no moon in the
                    // Water world. The space station's display
                    // name "Aqua" is the §5.1 proposal (Jesse's
                    // call). All 19 stations are Kind.Water —
                    // there is no land in Water World.
                    case TownId.WaterAbyss:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Water)) <= 500f)
                        {
                            dest.Name = "Aqua";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Abyss";
                            dest.Kind = StationKind.Water;
                        }
                        break;
                    case TownId.WaterCoral:
                        dest.Name = "Coral";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterReef:
                        dest.Name = "Reef";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterKelp:
                        dest.Name = "Kelp";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterMarina:
                        dest.Name = "Marina";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterLagoon:
                        dest.Name = "Lagoon";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterAtoll:
                        dest.Name = "Atoll";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterNautilus:
                        dest.Name = "Nautilus";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterBenthic:
                        dest.Name = "Benthic";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterShoal:
                        dest.Name = "Shoal";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterTrench:
                        dest.Name = "Trench";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterMariana:
                        dest.Name = "Mariana";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterHydro:
                        dest.Name = "Hydro";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterPelagic:
                        dest.Name = "Pelagic";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterHadal:
                        dest.Name = "Hadal";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterBrine:
                        dest.Name = "Brine";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterVent:
                        dest.Name = "Vent";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterChasm:
                        dest.Name = "Chasm";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterNadir:
                        dest.Name = "Nadir";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.WaterMineCentral:
                        dest.Name = "Water Mine Central";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.WaterMineWestDrift:
                        dest.Name = "Water West Drift";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.WaterMineEastDrift:
                        dest.Name = "Water East Drift";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.PirateWaterStation:
                        dest.Name = "Pirate Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.PirateWaterStationNorth:
                        dest.Name = "Pirate North Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.PirateWaterStationEast:
                        dest.Name = "Pirate East Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.PirateWaterStationWest:
                        dest.Name = "Pirate West Water Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.PirateDeepStationNorth:
                        dest.Name = "Pirate North Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.PirateDeepStationEast:
                        dest.Name = "Pirate East Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.PirateDeepStationWest:
                        dest.Name = "Pirate West Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.PirateDeepStationSouth:
                        dest.Name = "Pirate South Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.PirateDeepStationAbyss:
                        dest.Name = "Pirate Abyss Deep Station";
                        dest.Kind = StationKind.Water;
                        break;
                    case TownId.PirateMineCentral:
                        dest.Name = "Pirate Mine Central";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.PirateMineWestDrift:
                        dest.Name = "Pirate West Drift";
                        dest.Kind = StationKind.Mine;
                        break;
                    case TownId.PirateMineEastDrift:
                        dest.Name = "Pirate East Drift";
                        dest.Kind = StationKind.Mine;
                        break;
                    // 2026-12-09 (build #307): the four copy
                    // worlds — only the first-town space-dock
                    // placeholder and the sky station are
                    // classified here, like the #260 worlds
                    // above: every other copy town falls through
                    // to the default below (StationDisplayName +
                    // IsUnderwaterStation). The first towns mirror
                    // their sources' placeholder classification
                    // (space dock within 500 m of the station, else
                    // the real town); the space-station display
                    // names reuse the sources' (N'arrki / Nivelian
                    // Station / Midorian Station / Pirate Outpost).
                    // No moon-pad check on Vossk2Dusthaven: the
                    // copy has no moon (build #307 §5), unlike
                    // Vossk — the station proximity alone
                    // classifies it, like Nivelian / Midorian /
                    // Pirate.
                    case TownId.Vossk2Dusthaven:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Vossk2)) <= 500f)
                        {
                            dest.Name = "N'arrki";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "B'akrram";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.Vossk2SkyStation:
                        dest.Name = "Bak W'ok";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.Nivelian2Nehebru:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Nivelian2)) <= 500f)
                        {
                            dest.Name = "Nivelian Station";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Nehébru";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.Nivelian2SkyStation:
                        dest.Name = "Azzura";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.Midorian2VarHastra:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Midorian2)) <= 500f)
                        {
                            dest.Name = "Midorian Station";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Var Hastra";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.Midorian2SkyStation:
                        dest.Name = "Aurea";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.Pirate2JackSparrow:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Pirate2)) <= 500f)
                        {
                            dest.Name = "Pirate Outpost";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Jack Sparrow";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.Pirate2SkyStation:
                        dest.Name = "The Crow's Nest";
                        dest.Kind = StationKind.Sky;
                        break;
                    // 2026-12-12 (build #377 — Sol planet
                    // worlds): the seven planets — only the
                    // first-town space-dock placeholder and the
                    // sky station are classified here, like the
                    // #307 copies above: every other planet town
                    // falls through to the default below
                    // (StationDisplayName + IsUnderwaterStation).
                    // No moon-pad check: the planets have no
                    // moon station.
                    case TownId.MercuryCaloris:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Mercury)) <= 500f)
                        {
                            dest.Name = "Mercury Station";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Caloris";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.MercurySkyStation:
                        dest.Name = "Hermes Ring";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.VenusAphrodite:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Venus)) <= 500f)
                        {
                            dest.Name = "Venus Station";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Aphrodite";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.VenusSkyStation:
                        dest.Name = "Hesperus Ring";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.JupiterIo:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Jupiter)) <= 500f)
                        {
                            dest.Name = "Jupiter Station";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Io";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.JupiterSkyStation:
                        dest.Name = "Red Spot Station";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.SaturnTitan:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Saturn)) <= 500f)
                        {
                            dest.Name = "Saturn Station";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Titan";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.SaturnSkyStation:
                        dest.Name = "Ring Station";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.UranusTitania:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Uranus)) <= 500f)
                        {
                            dest.Name = "Uranus Station";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Titania";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.UranusSkyStation:
                        dest.Name = "Miranda Ring";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.NeptuneTriton:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Neptune)) <= 500f)
                        {
                            dest.Name = "Neptune Station";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Triton";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.NeptuneSkyStation:
                        dest.Name = "Triton Ring";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.PlutoCharon:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Pluto)) <= 500f)
                        {
                            dest.Name = "Pluto Station";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Charon";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.PlutoSkyStation:
                        dest.Name = "Charon Ring";
                        dest.Kind = StationKind.Sky;
                        break;
                    // 2026-12-13 (build #383): Earth separate
                    // from Eden Prime — Terran-twin names.
                    case TownId.EarthDusthaven:
                        if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Earth)) <= 500f)
                        {
                            dest.Name = "Earth Station";
                            dest.Kind = StationKind.Space;
                        }
                        else
                        {
                            dest.Name = "Dusthaven";
                            dest.Kind = StationKind.Ground;
                        }
                        break;
                    case TownId.EarthSkyStation:
                        dest.Name = "Earth Sky Station";
                        dest.Kind = StationKind.Sky;
                        break;
                    case TownId.VoidBossStation:
                        // Build #417 (Jesse): the Void Boss
                        // station is a SPACE station. It had no
                        // case, so it fell into the default
                        // below as Kind=Ground — in space AUTO/
                        // DEST routed it as a planet destination
                        // (descent, no planet) and space DOCK
                        // skipped it, so after the boss defeat
                        // unlocked docking the station still
                        // could not be locked or docked to.
                        dest.Name = "Void Boss Station";
                        dest.Kind = StationKind.Space;
                        break;
                    default:
                        // Unknown town (a station added later): name
                        // it from the TownId — names MUST stay unique
                        // or CycleStationLock's name-match advance and
                        // the destination picker break — and route it
                        // by whether it is underwater.
                        dest.Name = StationDisplayName(zone.Town);
                        dest.Kind = WorldData.IsUnderwaterStation(zone.Town)
                            ? StationKind.Water
                            : StationKind.Ground;
                        break;
                }
                list.Add(dest);
            }
            // 2026-12-01 (Jesse): the mine exit — a synthetic
            // destination, not a garage zone, so it is appended
            // here rather than discovered above. Underground
            // only: on the surface the mine stations already
            // route through the mouth, and there is no exit to
            // list. Kind.Mine routes it through BuildMineRoute
            // (the tunnel grid); IsMineExit makes EngageStation
            // append the drive-through waypoint past the ring,
            // so the autopilot carries the player through the
            // portal instead of stopping short of it. Because it
            // lives in this list, AUTO cycles it, the DEST picker
            // lists it and the HUD marks it — one entry, three
            // surfaces. The name must stay unique (see the
            // CycleStationLock name match).
            // 2026-12-07 (build #241 — Jesse: "Mars should not
            // have a mine"): Terran-only. Only Terran has a mine
            // (Void and Vossk had theirs removed in #202; Mars was
            // built with none), so a Mine Exit row for any other
            // world points at a return portal that does not exist
            // — and IsUnderground is a world-blind latch that can
            // stay true on a mineless world, which is how the row
            // reached the Mars DEST picker while the player stood
            // on the surface in the Ares hangar.
            if (world == WorldId.Terran && MineGateway.IsUnderground)
            {
                list.Add(new StationDestination
                {
                    Name = MineExitDestinationName,
                    Kind = StationKind.Mine,
                    // 2026-12-02 (galaxy map, build 18): the exit
                    // is this world's return portal — the Terran
                    // ring (14, -500, 0) or the Vossk ring (20014,
                    // -500, 0). Build 22 queries the list per
                    // world, so Kahdor gets one row per world
                    // while underground (the other world's row is
                    // its surface return point).
                    Position = MineGateway.ReturnGatewayPositionFor(world),
                    ArriveRadius = 5f,
                    World = world,
                    IsMineExit = true
                });
            }
            // 2026-12-02 (build #46, Jesse — target practice
            // range): a synthetic destination like the mine exit,
            // not a garage zone. Kind.Ground routes it like any
            // ground station (drive when grounded on the land rect,
            // else the 150 m / 14 m fly-in); the autopilot arrives
            // and disengages — IsTargetRange makes EngageStation
            // pass dock=false, so no garage is ever opened there.
            // The list is world-filtered, so each world gets its
            // own row and the HUD marks it like any other
            // destination. The name must stay unique (see the
            // CycleStationLock name match).
            // 2026-12-05 (build #145 — Void homeworld): NO Void
            // row yet — there is no Void range (no TargetRange
            // EnsureVoid; the range builders land in #146-#149)
            // and the row would route the player to an empty
            // field at (41800, -300). Terran/Vossk keep their
            // rows, named per world so the three-world Kahdor
            // list never holds two "Target Range" rows.
            // 2026-12-08 (build #257 — Jesse: no Target Range in
            // the new worlds): NO row for Nivelian / Midorian /
            // Pirate — there is no range there. The condition is
            // now an explicit allow-list (Terran / Vossk / Mars
            // keep exactly the rows they had), so a future world
            // gets no row by default instead of by exclusion.
            if (world == WorldId.Terran || world == WorldId.Vossk || world == WorldId.Mars)
            {
                list.Add(new StationDestination
                {
                    Name = world == WorldId.Vossk ? "Target Range — Vossk" : "Target Range",
                    Kind = StationKind.Ground,
                    Position = TargetRange.RangeCentreFor(world),
                    ArriveRadius = 20f,
                    World = world,
                    IsTargetRange = true
                });
            }
            return list;
        }

        /// <summary>
        /// Display name for a TownId with no explicit entry above:
        /// the enum name with a space before each capital that
        /// follows a lowercase letter ("WaterStationNorth" →
        /// "Water Station North", "DeepStationAbyss" → "Deep
        /// Station Abyss"). New TownIds get a unique, sane name
        /// without a code change; the explicit switch keeps the
        /// known stations spelled the way the game spells them
        /// everywhere else ("North Water Station", …).
        /// 2026-12-06 (build #174): the explicit switch covers
        /// all 22 towns in each world with their real names, so
        /// this fallback is only a safety net for a town added
        /// later — such a town has no GoF2/invented name yet, so
        /// it keeps the old Terran-twin + " — Vossk"/" — Void"
        /// spelling until it gets one.
        /// </summary>
        private static string StationDisplayName(TownId town)
        {
            // build #390 (Dune system): Dune names from DuneData.
            if (WorldData.IsGenericTown(town))
            {
                return DuneData.TownName(town);
            }
            string raw = town.ToString();
            // 2026-12-06 (build #174): a future town that ever
            // reaches this fallback is spelled Terran-twin style
            // with its world suffix — "Iron Flats — Vossk", not
            // "Vossk Iron Flats" — until it gets a real name in
            // the explicit switch. Terran towns carry no prefix
            // and no suffix.
            WorldId townWorld = WorldData.WorldOf(town);
            string prefix = townWorld == WorldId.Terran ? null : townWorld.ToString();
            if (prefix != null && raw.StartsWith(prefix, System.StringComparison.Ordinal))
            {
                raw = raw.Substring(prefix.Length);
            }
            System.Text.StringBuilder sb = new System.Text.StringBuilder(raw.Length + 4);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (i > 0 && char.IsUpper(c) && char.IsLower(raw[i - 1]))
                {
                    sb.Append(' ');
                }
                sb.Append(c);
            }
            if (prefix != null)
            {
                sb.Append(" — " + prefix);
            }
            return sb.ToString();
        }

        private VehicleController controller;
        private int stationCycleIndex = -1;
        // 2026-11-30 mine: pending mine trip (see EngageStation).
        // Set when AUTO engages the surface leg to a mine station;
        // the resume poll in Update consumes it once the gateway
        // teleport has put the player underground. Cleared in
        // ClearStationLock whenever a lock clears on the surface
        // (cycle-off, manual takeover, arrival short of the mouth,
        // death) — never while underground, where the trip is only
        // halfway.
        private StationDestination pendingMineStation;
        private bool mineResumeArmed;
        private GameObject stationMarker;
        private Material stationMarkerMaterial;
        // 2026-11-30: the locked-NPC marker. The missile system
        // hides its own marker while the unified lock holds (its
        // marker is the cone-acquire visual), so this one is the
        // lock's marker — red, riding above the target's roofline.
        private GameObject npcMarker;
        private Material npcMarkerMaterial;
        private float markerPulseTime;

        private void Awake()
        {
            ownController = GetComponent<VehicleController>();
            WorldData.OnOriginShifted += OnOriginShifted407;
            // 2026-12-01 DEST fix: do NOT claim Instance here.
            // Every NPC vehicle carries a copy of this system
            // (VehicleBuilder passes isPlayer = !isRaider, so
            // NpcSpawner builds get it), and claiming here let
            // each NPC spawn overwrite Instance and each NPC
            // despawn null it — DEST row taps read Instance and
            // silently did nothing while it was null. The claim
            // now happens in Update, only for the player
            // vehicle's copy (see ResolvePlayerSystem).
            BuildStationMarker();
            BuildNpcMarker();
        }

        // Build #407 / v399 (Jesse: floating-origin relayout):
        // cached render positions ride the origin shift.
        private void OnOriginShifted407(float deltaX)
        {
            Vector3 p = StationTargetPosition;
            p.x += deltaX;
            StationTargetPosition = p;
            Vector3 g = LockedGatePosition;
            g.x += deltaX;
            LockedGatePosition = g;
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
            if (instance == this)
            {
                instance = null;
            }
            // The markers are scene-level GameObjects, not children
            // of the vehicle — destroy them here or they leak when
            // the player vehicle is rebuilt on respawn.
            if (stationMarker != null)
            {
                Destroy(stationMarker);
            }
            if (npcMarker != null)
            {
                Destroy(npcMarker);
            }
            // 2026-12-01 DEST fix: only the player vehicle's copy
            // clears the lock HUD — an NPC copy despawning must
            // not wipe the player's TARGET / LOCKING line.
            if (isPlayerSystem)
            {
                ClearLockHud();
            }
        }

        private void BuildStationMarker()
        {
            stationMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            stationMarker.name = "StationTargetMarker";
            Collider markerCollider = stationMarker.GetComponent<Collider>();
            if (markerCollider != null)
            {
                Destroy(markerCollider);
            }
            stationMarker.transform.localScale = Vector3.one * 0.8f;
            Renderer renderer = stationMarker.GetComponent<Renderer>();
            Shader shader = RaiderAI.FindEffectShader();
            if (shader != null && renderer != null)
            {
                stationMarkerMaterial = new Material(shader);
                RaiderAI.SetFlatColor(stationMarkerMaterial, new Color(0.2f, 1f, 0.4f));
                renderer.material = stationMarkerMaterial;
            }
            stationMarker.SetActive(false);
        }

        private void BuildNpcMarker()
        {
            npcMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            npcMarker.name = "NpcTargetMarker";
            Collider markerCollider = npcMarker.GetComponent<Collider>();
            if (markerCollider != null)
            {
                Destroy(markerCollider);
            }
            npcMarker.transform.localScale = Vector3.one * 0.6f;
            Renderer renderer = npcMarker.GetComponent<Renderer>();
            Shader shader = RaiderAI.FindEffectShader();
            if (shader != null && renderer != null)
            {
                npcMarkerMaterial = new Material(shader);
                RaiderAI.SetFlatColor(npcMarkerMaterial, new Color(1f, 0.15f, 0.1f));
                renderer.material = npcMarkerMaterial;
            }
            npcMarker.SetActive(false);
        }

        /// <summary>
        /// 2026-12-01 DEST fix — ROOT CAUSE (Jesse's video, build
        /// #7): every NPC vehicle carries a TargetLockSystem.
        /// VehicleBuilder.AttachCommonComponents receives
        /// isPlayer = !isRaider, so NpcSpawner / MoonNpcSpawner
        /// builds (isRaider = false) get the player-only lock,
        /// missile and turret systems. Each copy's Awake overwrote
        /// the static Instance and each copy's OnDestroy nulled it
        /// when that NPC despawned — so Instance flickered between
        /// the player's system, the newest NPC's system and null
        /// as 40 NPCs spawned / despawned. AUTO and LOCK kept
        /// working (they run through the player's own component
        /// Update, never through Instance), but DEST row taps read
        /// TargetLockSystem.Instance (MobileControls
        /// .OnDestRowTapped): while Instance was null the tap
        /// closed the picker and silently skipped the engage — no
        /// toast, no autopilot — exactly the video (Goldfield
        /// ~7.2 s and Rustport ~11.0 s fail; Water Station ~13.1 s
        /// works, when Instance happened to be live). The fix:
        /// only the copy riding on GameManager's player vehicle
        /// owns Instance and runs; NPC copies stand down on their
        /// first Update and can never null it. Resolved here, in
        /// Update, because in Awake PlayerVehicle still points at
        /// the previous vehicle (or null on the first build).
        /// Returns false while PlayerVehicle is unassigned, so the
        /// caller skips the frame and retries next frame.
        /// (The NPC missile / turret copies share the same
        /// !isRaider root cause but are left alone: NPC turrets
        /// currently fire with the player's fitted turret and
        /// removing them would change combat — a separate call.)
        /// </summary>
        private bool ResolvePlayerSystem()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                return false;
            }
            isPlayerSystem = ownController != null
                && ownController == gameManager.PlayerVehicle;
            return true;
        }

        private void Update()
        {
            markerPulseTime += Time.deltaTime;
            // 2026-12-01 DEST fix (root cause): only the player
            // vehicle's copy owns the lock. NPC copies stand down
            // here and never claim Instance, so a DEST row tap
            // always reaches the live player system.
            if (!ResolvePlayerSystem())
            {
                return;
            }
            if (!isPlayerSystem)
            {
                if (instance == this)
                {
                    instance = null;
                }
                if (stationMarker != null)
                {
                    Destroy(stationMarker);
                    stationMarker = null;
                }
                if (npcMarker != null)
                {
                    Destroy(npcMarker);
                    npcMarker = null;
                }
                enabled = false;
                return;
            }
            if (instance != this)
            {
                instance = this;
            }
            if (controller == null)
            {
                controller = GameManager.Instance != null
                    ? GameManager.Instance.PlayerVehicle
                    : null;
            }
            if (controller == null)
            {
                ClearNpcLock(false);
                ClearGateLock(false);
                ClearStationLock(false);
                ClearLockHud();
                UpdateNpcMarker();
                UpdateStationMarker();
                return;
            }
            // Destroyed vehicle: drop both locks (respawn starts clean).
            if (controller.Health <= 0f)
            {
                ClearNpcLock(false);
                ClearGateLock(false);
                ClearStationLock(false);
                ClearLockHud();
                UpdateNpcMarker();
                UpdateStationMarker();
                return;
            }

            ValidateNpcLock();
            ValidateGateLock();
            SyncStationLock();
            ResumeMineAutopilot();
            ResumeGalaxyTrip();
            // 2026-12-01 (Jesse): DEST / AUTO sometimes fired
            // late — LockPressed / AutoPressed are single-consume,
            // and when a dialogue was open (or the garage) this
            // guard skipped reading them, so the tap stayed armed
            // and cycled the lock the moment the dialogue closed.
            // Read (consume) them every frame and only ACT on them
            // when input is allowed, so a tap during a dialogue is
            // dropped instead of going stale.
            bool lockPressed = InputProvider.LockPressed;
            bool autoPressed = InputProvider.AutoPressed;
            if (!DialogueUI.IsDialogueOpen
                && (GarageUI.Instance == null || !GarageUI.Instance.IsOpen))
            {
                if (lockPressed)
                {
                    CycleNpcLock();
                }
                if (autoPressed)
                {
                    // 2026-12-02 (build 32): AUTO goes to the
                    // tracked mission first (from rest); otherwise
                    // the station cycle, exactly as before.
                    if (!TryEngageTrackedMission())
                    {
                        CycleStationLock();
                    }
                }
                // Build #403 (Jesse, GoF2 video): sight lock-on
                // dwell. Skipped (progress decays) on the frame
                // the LOCK button was pressed, so a manual tap
                // always wins that frame, and while a neighbour
                // planet is locked (planet precedence, build
                // 372 — an NPC in the crosshair must not flip
                // TARGET away from the planet).
                // Build #404: planet lock no longer blocks NPC
                // sight dwell (it made NPC lock look dead in
                // space); completion replaces the planet lock.
                if (!lockPressed)
                {
                    UpdateSightLock(Time.deltaTime);
                }
                else
                {
                    DecaySightLock(Time.deltaTime);
                }
            }
            else
            {
                // Dialogue / garage open: no dwelling through UI.
                DecaySightLock(Time.deltaTime);
            }
            UpdateLockHud();
            UpdateNpcMarker();
            UpdateStationMarker();
        }

        // ---------- NPC lock ----------

        /// <summary>
        /// LOCK tap: lock the nearest live NPC in range; each tap
        /// moves to the next-nearest; past the last one the lock
        /// clears. No NPC in range = a toast, no lock.
        /// 2026-11-30 (Jesse): the jump gate is one more candidate
        /// in the same distance-sorted cycle — the zone's gate (the
        /// return gate in space, the ground gate on the ground / in
        /// the sky), in range when it is within CurrentLockRange.
        /// One lock at a time: locking the gate clears an NPC lock
        /// and vice versa; LockedNpc stays null under a gate lock,
        /// so the gun and the missiles never fire at it.
        /// </summary>
        /// <summary>Build #403 (Jesse): an NPC is in sight when
        /// its aim point projects inside the camera viewport and
        /// in front of the camera. Manual LOCK cycling and
        /// sight dwell are the only NPC lock sources; nothing
        /// auto-locks an off-screen/behind NPC. An existing lock
        /// that leaves sight is KEPT (ValidateNpcLock breaks on
        /// death/despawn/break-range only, GoF2-style).</summary>
        private static bool IsNpcInSight(NpcAI npc)
        {
            Camera cam = Camera.main;
            if (cam == null || npc == null)
            {
                return false;
            }
            Vector3 viewport = cam.WorldToViewportPoint(
                npc.transform.position + Vector3.up * 1.2f);
            // Build #404: margin so a ship whose body is on
            // screen at the edge still counts as in sight.
            return viewport.z > 0f
                && viewport.x >= -0.15f && viewport.x <= 1.15f
                && viewport.y >= -0.15f && viewport.y <= 1.15f;
        }

        private void CycleNpcLock()
        {
            // Build 372 (Jesse): while a neighbor planet is
            // LOCK-button held, LOCK advances the planet cycle
            // (past the last planet it clears). Planets join
            // the cycle after NPCs/gate below, and directly
            // when no NPC/gate is in range.
            // Build #404: an NPC in the crosshair wins the LOCK
            // press over a planet-button lock and gate priority
            // (both made NPC lock look dead). Planet cycling
            // still happens when no NPC is in the arc.
            Ray lockRay;
            if (TryCrosshairRay(out lockRay))
            {
                NpcAI crosshairNpc = AutoTargetSettings.NearestNpcInArc(
                    NpcSpawner.GetAllLiveNpcs(), lockRay.origin,
                    lockRay.direction, lockRay.direction,
                    CurrentLockRange, VehicleWeapon.AimAssistMaxAngle,
                    float.MaxValue);
                if (crosshairNpc != null && crosshairNpc != LockedNpc)
                {
                    SpaceEnvironment.ClearNeighborButtonLock();
                    ClearGateLock(false);
                    LockedNpc = crosshairNpc;
                    ResetSightLock();
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage(
                            "TARGET — " + NpcLabel(LockedNpc), 1.5f);
                    }
                    return;
                }
            }
            if (SpaceEnvironment.NeighborButtonLockActive)
            {
                SpaceEnvironment.CycleNeighborLockFromButton();
                return;
            }
            // Build 372 (Jesse, v371 video): looking at the gate
            // and pressing LOCK locks the GATE, not the next
            // NPC in distance order. Skipped while a planet is
            // crosshair-locked (planet precedence) and when the
            // gate is already locked (LOCK then advances past
            // it in the cycle below, as before).
            if (!HasGateLock
                && !SpaceEnvironment.LockedNeighborPlanet.HasValue
                && TryCrosshairGate(GateLockPriorityAngle,
                    out Vector3 priorityGatePos,
                    out bool priorityGateIsReturn))
            {
                LockGate(priorityGatePos, priorityGateIsReturn);
                return;
            }
            Vector3 myPos = transform.position;
            List<LockCandidate> cycle = new List<LockCandidate>();
            // 2026-12-02 (galaxy map, build 18): both worlds' live
            // NPCs — TARGET cycles Vossk NPCs in Vossk. The range
            // check below filters by distance anyway.
            List<NpcAI> npcs = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                NpcAI npc = npcs[i];
                if (npc == null)
                {
                    continue;
                }
                float d = Vector3.Distance(npc.transform.position, myPos);
                if (d > CurrentLockRange)
                {
                    continue;
                }
                // Build #403 (Jesse): no longer randomly lock an
                // NPC that is not in sight — manual LOCK cycles
                // only NPCs currently on screen.
                if (!IsNpcInSight(npc))
                {
                    continue;
                }
                cycle.Add(new LockCandidate { Npc = npc, Distance = d });
            }
            // The zone's gate, as one more candidate (see TryZoneGate).
            Vector3 gatePos;
            bool gateIsReturn;
            if (TryZoneGate(out gatePos, out gateIsReturn))
            {
                float gateDist = Vector3.Distance(gatePos, myPos);
                if (gateDist <= CurrentLockRange)
                {
                    cycle.Add(new LockCandidate
                    {
                        IsGate = true,
                        GatePosition = gatePos,
                        GateIsReturn = gateIsReturn,
                        Distance = gateDist
                    });
                }
            }
            if (cycle.Count == 0)
            {
                if (SpaceEnvironment.CycleNeighborLockFromButton())
                {
                    return;
                }
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("NO TARGETS IN SIGHT", 1.5f);
                }
                return;
            }
            cycle.Sort(delegate (LockCandidate a, LockCandidate b)
            {
                return a.Distance.CompareTo(b.Distance);
            });
            // Build 372: cap how deep the gate sits in the
            // cycle — with 40 space NPCs inside lock range the
            // distance sort could bury it dozens of presses
            // deep (v371 video). Nearer NPCs still lead.
            for (int i = GateCycleMaxIndex + 1; i < cycle.Count; i++)
            {
                if (cycle[i].IsGate)
                {
                    LockCandidate gateCandidate = cycle[i];
                    cycle.RemoveAt(i);
                    cycle.Insert(GateCycleMaxIndex, gateCandidate);
                    break;
                }
            }
            // Advance past the current lock in the sorted order;
            // past the last one the lock clears. A lock whose target
            // left the list (despawned NPC, jumped zone) restarts
            // at the nearest candidate.
            int current = -1;
            if (HasGateLock)
            {
                for (int i = 0; i < cycle.Count; i++)
                {
                    if (cycle[i].IsGate)
                    {
                        current = i;
                        break;
                    }
                }
            }
            else if (LockedNpc != null)
            {
                for (int i = 0; i < cycle.Count; i++)
                {
                    if (!cycle[i].IsGate && cycle[i].Npc == LockedNpc)
                    {
                        current = i;
                        break;
                    }
                }
            }
            int next = current < 0 ? 0 : current + 1;
            if (next >= cycle.Count)
            {
                // Build 372: NPC/gate cycle exhausted — neighbor
                // planets are next in the LOCK cycle (space
                // only; false elsewhere, clear as before).
                bool hadLock = LockedNpc != null || HasGateLock;
                ClearNpcLock(false);
                ClearGateLock(false);
                if (SpaceEnvironment.CycleNeighborLockFromButton())
                {
                    return;
                }
                if (hadLock && HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("LOCK LOST", 1.5f);
                }
                return;
            }
            LockCandidate pick = cycle[next];
            if (pick.IsGate)
            {
                LockGate(pick.GatePosition, pick.GateIsReturn);
            }
            else
            {
                ClearGateLock(false);
                LockedNpc = pick.Npc;
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("TARGET — " + NpcLabel(LockedNpc), 1.5f);
                }
            }
        }

        /// <summary>Build 372: lock the zone gate (clears any
        /// NPC lock — one lock at a time). Shared by the LOCK
        /// cycle, the crosshair-priority press, and gate
        /// auto-acquire. Sticky: ValidateGateLock only drops
        /// it on zone change / underground / past break range,
        /// and NPC auto-acquire never steals it.</summary>
        private void LockGate(Vector3 gatePos, bool gateIsReturn)
        {
            ClearNpcLock(false);
            HasGateLock = true;
            LockedGatePosition = gatePos;
            LockedGateIsReturn = gateIsReturn;
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("TARGET — "
                    + (gateIsReturn ? "Return Jumpgate"
                        : SpaceGateDestinationName), 1.5f);
            }
        }

        /// <summary>The active crosshair ray — screen centre, or
        /// the dragged crosshair while manual aim is on (same
        /// definition the guns and NPC auto-acquire use).</summary>
        private static bool TryCrosshairRay(out Ray ray)
        {
            ray = default(Ray);
            Camera cam = Camera.main;
            if (cam == null)
            {
                return false;
            }
            if (MobileControls.ManualAimOn)
            {
                Vector2 aimViewport = MobileControls.ManualAimViewport;
                ray = cam.ViewportPointToRay(
                    new Vector3(aimViewport.x, aimViewport.y, 0f));
            }
            else
            {
                ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            }
            return true;
        }

        /// <summary>Build 372: true when the zone gate is inside
        /// lock range and within maxAngleDeg of the crosshair
        /// ray — Jesse aiming at the gate he wants to lock.</summary>
        private bool TryCrosshairGate(float maxAngleDeg,
            out Vector3 gatePos, out bool gateIsReturn)
        {
            gatePos = Vector3.zero;
            gateIsReturn = false;
            if (!TryZoneGate(out gatePos, out gateIsReturn))
            {
                return false;
            }
            if (Vector3.Distance(gatePos, transform.position)
                > CurrentLockRange)
            {
                return false;
            }
            Ray ray;
            if (!TryCrosshairRay(out ray))
            {
                return false;
            }
            Vector3 toGate = gatePos - ray.origin;
            if (toGate.sqrMagnitude < 0.01f)
            {
                return false;
            }
            return Vector3.Angle(ray.direction, toGate) <= maxAngleDeg;
        }

        /// <summary>The zone's jump gate for LOCK: the return gate
        /// while in space, the ground gate on the ground / in the
        /// sky. False underground — the mine has no jump gate.</summary>
        private static bool TryZoneGate(out Vector3 gatePos, out bool isReturn)
        {
            if (MineGateway.IsUnderground)
            {
                gatePos = Vector3.zero;
                isReturn = false;
                return false;
            }
            isReturn = JumpGateSystem.IsInSpace;
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
            // zone's gate is this world's — the Terran return gate
            // is 20 km from Vossk space, so the Terran static
            // would point the LOCK at empty sky.
            WorldId world = GameManager.CurrentWorld;
            gatePos = isReturn
                ? JumpGateSystem.ReturnGatePositionFor(world)
                : JumpGateSystem.GroundGatePositionFor(world);
            return true;
        }

        /// <summary>Every frame: the lock dies with its target or
        /// past the break range (toast once on the break).</summary>
        private void ValidateNpcLock()
        {
            if (LockedNpc == null)
            {
                return;
            }
            bool valid = LockedNpc.CurrentState != NpcState.Dead;
            if (valid)
            {
                VehicleHealth health = LockedNpc.GetComponent<VehicleHealth>();
                valid = health == null || !health.Destroyed;
            }
            if (valid)
            {
                // Still in a spawner's live list — a despawned
                // NPC (removed from the list, object not yet
                // destroyed) must not hold the lock. 2026-12-02
                // (galaxy map, build 18): either world's list.
                valid = NpcSpawner.GetAllLiveNpcs().Contains(LockedNpc);
            }
            if (valid)
            {
                valid = Vector3.Distance(
                    LockedNpc.transform.position, transform.position)
                    <= CurrentLockBreakRange;
            }
            if (!valid)
            {
                ClearNpcLock(true);
            }
        }

        /// <summary>Build 372 (Jesse, v371 video): a neighbor
        /// planet lock takes precedence — drop NPC + gate locks
        /// (no toast) so TARGET/LOCKED stop flipping between
        /// the planet and a ship. Called by SpaceEnvironment
        /// when a planet locks (crosshair or LOCK button).</summary>
        /// <summary>Build #527 (v519, Jesse): auto-lock a
        /// named NPC the moment it appears — Vex. Replaces any
        /// current NPC/gate lock; no auto-fire change, and the
        /// normal break-range / death validation still applies,
        /// so the player can cycle off him as usual.</summary>
        public void LockNpc(NpcAI npc)
        {
            if (npc == null)
            {
                return;
            }
            ClearGateLock(false);
            LockedNpc = npc;
            SightLockCandidate = null;
            SightLockProgress01 = 0f;
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(
                    "TARGET — " + NpcLabel(npc), 1.5f);
            }
        }

        public void ClearNpcLockForPlanet()
        {
            ClearNpcLock(false);
            ClearGateLock(false);
        }

        private void ClearNpcLock(bool toast)
        {
            if (LockedNpc == null)
            {
                return;
            }
            LockedNpc = null;
            if (toast && HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("LOCK LOST", 1.5f);
            }
        }

        /// <summary>
        /// Build #403 (Jesse, 2026-12-18, GoF2 video): sight
        /// lock-on. Keeping a lockable NPC (hostile, pirate,
        /// police, neutral — the same set the LOCK cycle takes;
        /// stations/planets keep their existing locks) inside
        /// the crosshair arc builds progress over
        /// SightLockDwellTime; completing it makes the unified
        /// NPC lock (missile ready / TARGET / aim assist).
        /// Crosshair off the candidate: progress decays at
        /// SightLockDecayRate. A different NPC in the arc
        /// restarts progress on that NPC. A manual lock keeps
        /// precedence while dwelling and is replaced only on
        /// completion; dwelling on the already-locked NPC does
        /// nothing. Gate lock is never stolen. No auto-fire.
        /// </summary>
        private void UpdateSightLock(float dt)
        {
            Ray ray;
            if (!TryCrosshairRay(out ray))
            {
                DecaySightLock(dt);
                return;
            }
            // Build #404 sticky candidate: keep dwelling on the
            // current candidate while it stays in the arc
            // (hysteresis), instead of re-picking the nearest
            // NPC every frame — nearest-churn in dense skies
            // reset progress forever and the dwell never
            // completed (Jesse: "NPC lock is not working").
            NpcAI pick = null;
            if (SightLockCandidate != null
                && SightLockCandidate != LockedNpc
                && IsNpcInCrosshairArc(SightLockCandidate, ray,
                    VehicleWeapon.AimAssistMaxAngle + 3f))
            {
                pick = SightLockCandidate;
            }
            else
            {
                // Ray direction as the hemisphere gate too: an
                // NPC in the crosshair locks even when looking
                // around / hull forward points elsewhere.
                pick = AutoTargetSettings.NearestNpcInArc(
                    NpcSpawner.GetAllLiveNpcs(), ray.origin,
                    ray.direction, ray.direction, CurrentLockRange,
                    VehicleWeapon.AimAssistMaxAngle, float.MaxValue);
            }
            if (pick == null || pick == LockedNpc)
            {
                // No NPC in arc: gate auto-acquire as before
                // (build 372), only with nothing locked.
                if (LockedNpc == null && !HasGateLock
                    && !SpaceEnvironment.LockedNeighborPlanet.HasValue
                    && TryCrosshairGate(GateAutoAcquireAngle,
                        out Vector3 autoGatePos,
                        out bool autoGateIsReturn))
                {
                    ResetSightLock();
                    LockGate(autoGatePos, autoGateIsReturn);
                    return;
                }
                DecaySightLock(dt);
                return;
            }
            if (pick != SightLockCandidate)
            {
                // Switching NPC restarts the dwell.
                SightLockCandidate = pick;
                SightLockProgress01 = 0f;
            }
            SightLockProgress01 += dt / SightLockDwellTime;
            if (SightLockProgress01 >= 1f)
            {
                // Completion replaces gate / planet-button locks
                // (build #404: they no longer block NPC lock).
                SpaceEnvironment.ClearNeighborButtonLock();
                ClearGateLock(false);
                LockedNpc = SightLockCandidate;
                ResetSightLock();
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(
                        "TARGET — " + NpcLabel(LockedNpc), 1.5f);
                }
            }
        }

        /// <summary>Build #404: candidate still alive, in lock
        /// range and within maxAngleDeg of the crosshair ray.</summary>
        private bool IsNpcInCrosshairArc(NpcAI npc, Ray ray,
            float maxAngleDeg)
        {
            if (npc == null || npc.CurrentState == NpcState.Dead)
            {
                return false;
            }
            VehicleHealth health = npc.GetComponent<VehicleHealth>();
            if (health != null && health.Destroyed)
            {
                return false;
            }
            Vector3 toTarget = npc.transform.position
                + Vector3.up * 1.2f - ray.origin;
            float dist = toTarget.magnitude;
            return dist >= 0.001f && dist <= CurrentLockRange
                && Vector3.Angle(ray.direction, toTarget / dist)
                    <= maxAngleDeg;
        }

        private void DecaySightLock(float dt)
        {
            if (SightLockCandidate == null)
            {
                SightLockProgress01 = 0f;
                return;
            }
            SightLockProgress01 -=
                dt * SightLockDecayRate / SightLockDwellTime;
            if (SightLockProgress01 <= 0f)
            {
                ResetSightLock();
            }
        }

        private void ResetSightLock()
        {
            SightLockCandidate = null;
            SightLockProgress01 = 0f;
        }

        /// <summary>Every frame: the gate lock dies on a zone change
        /// (a jump flips IsInSpace, so the locked gate is no longer
        /// the zone's gate), underground (the mine has no jump gate),
        /// or past the break range (toast once on the break — same
        /// pattern as ValidateNpcLock).</summary>
        private void ValidateGateLock()
        {
            if (!HasGateLock)
            {
                return;
            }
            bool valid = !MineGateway.IsUnderground
                && LockedGateIsReturn == JumpGateSystem.IsInSpace
                && Vector3.Distance(LockedGatePosition, transform.position)
                    <= CurrentLockBreakRange;
            if (!valid)
            {
                ClearGateLock(true);
            }
        }

        private void ClearGateLock(bool toast)
        {
            if (!HasGateLock)
            {
                return;
            }
            HasGateLock = false;
            LockedGatePosition = Vector3.zero;
            LockedGateIsReturn = false;
            if (toast && HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("LOCK LOST", 1.5f);
            }
        }

        private static string NpcLabel(NpcAI npc)
        {
            VehicleData data = VehicleData.Get(npc.Vehicle);
            string name = data != null ? data.DisplayName : npc.Vehicle.ToString();
            if (npc.IsPolice)
            {
                return name + " — POLICE";
            }
            if (npc.IsHostile)
            {
                return name + " — HOSTILE";
            }
            return name;
        }

        // ---------- station lock / autopilot ----------

        /// <summary>
        /// AUTO tap: cycle the stations nearest-first and engage
        /// the autopilot to the picked one at once; past the last
        /// station the autopilot disengages. Outside space the
        /// Space / Moon Station are not in the cycle either (see
        /// the filter below — same rule as the DEST picker list).
        /// </summary>
        private void CycleStationLock()
        {
            if (controller == null)
            {
                return;
            }
            List<StationDestination> stations = BuildStationList();
            // 2026-12-02 (Jesse): AUTO cycles the same set the
            // DEST picker shows, so the Space Station and Moon
            // Station drop out of the cycle outside space too —
            // same rule as GetAutopilotDestinations, same flag.
            // In space the full list cycles as before.
            if (!JumpGateSystem.IsInSpace)
            {
                // Build #417 (Jesse): the planet's own space
                // station stays in the cycle from the planet;
                // moon/other space stations stay space-only.
                Vector3 dockPos = StationMaterials.StationDockPositionFor(
                    GameManager.CurrentWorld);
                stations.RemoveAll(delegate (StationDestination s)
                {
                    return s.Kind == StationKind.Space
                        && Vector3.Distance(s.Position, dockPos) > 500f;
                });
            }
            // 2026-12-02 (Jesse): underground, AUTO cycles only
            // mine destinations too — same rule as the picker list.
            // Without this the cycle would walk every surface
            // station and toast a refusal for each one before
            // reaching a mine station.
            // 2026-12-07 (build #241): Terran-only, like the
            // DEST picker — a stuck underground flag on a
            // mineless world must not empty the AUTO cycle.
            if (MineGateway.IsUnderground && GameManager.CurrentWorld == WorldId.Terran)
            {
                stations.RemoveAll(delegate (StationDestination s)
                {
                    return s.Kind != StationKind.Mine;
                });
            }
            if (stations.Count == 0)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("NO STATIONS FOUND", 1.5f);
                }
                return;
            }
            Vector3 myPos = transform.position;
            stations.Sort(delegate (StationDestination a, StationDestination b)
            {
                float da = Vector3.Distance(a.Position, myPos);
                float db = Vector3.Distance(b.Position, myPos);
                return da.CompareTo(db);
            });
            if (!HasStationLock)
            {
                stationCycleIndex = 0;
            }
            else
            {
                // Advance past the current station in the sorted
                // order; wrap past the end = autopilot off.
                StationDestination current = null;
                for (int i = 0; i < stations.Count; i++)
                {
                    if (stations[i].Name == StationTargetName)
                    {
                        current = stations[i];
                        break;
                    }
                }
                int index = current != null ? stations.IndexOf(current) : -1;
                if (index < 0 || index + 1 >= stations.Count)
                {
                    ClearStationLock(true);
                    return;
                }
                stationCycleIndex = index + 1;
            }
            // Engage, skipping stations with no route from here
            // (see EngageStation — underground, surface stations
            // refuse, and from space the mine stations refuse).
            // A refusal toasts its reason; keep walking the sorted
            // list until one engages or the list ends (= autopilot
            // off, same as cycling past the last station).
            for (int attempt = stationCycleIndex; attempt < stations.Count; attempt++)
            {
                if (EngageStation(stations[attempt]))
                {
                    stationCycleIndex = attempt;
                    return;
                }
            }
            ClearStationLock(true);
        }

        /// <summary>
        /// AUTO engage to a station. Returns false (with a toast)
        /// when no route exists — underground to a surface / space
        /// station, or space to a mine station — so CycleStationLock
        /// can skip past the refused station instead of getting
        /// stuck on it, and the DEST picker just doesn't engage.
        /// </summary>
        /// <summary>
        /// Build #391 / v383 (Jesse): DEST routes from space to a
        /// ground/sky/water destination fly STRAIGHT DOWN to the
        /// planet beneath first (sky loads), then resume the
        /// normal route — the return-gate leg is no longer how
        /// DEST gets down. Returns true when the descent owns
        /// the ship (started, or already running — the caller
        /// must not engage anything else); false only when not
        /// in space, so the caller runs its normal route.
        /// </summary>
        private bool TryDescentFirst(System.Action resume,
            string destinationName, Vector3 lockPosition)
        {
            if (!JumpGateSystem.IsInSpace || controller == null
                || !controller.IsFlying)
            {
                return false;
            }
            if (SpaceEnvironment.BeginHomeDescent(resume, destinationName))
            {
                SetStationLock(destinationName, lockPosition);
            }
            else if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(
                    "Descent already in progress", 2f);
            }
            return true;
        }

        private bool EngageStation(StationDestination station)
        {
            if (controller == null)
            {
                return false;
            }
            // 2026-12-01: the garage has the player — engaging
            // here would fight the hangar view. The buttons are
            // hidden while it is open, so this is defensive only.
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Close the hangar first", 1.5f);
                }
                return false;
            }
            bool startInSpace = JumpGateSystem.IsInSpace;
            bool startUnderground = MineGateway.IsUnderground;
            bool startGrounded = !controller.IsFlying && !controller.IsDiving;
            // 2026-11-30 mine: there is no route through rock.
            // Underground the only reachable stations are the mine
            // stations (drive the tunnels); a surface or space
            // station needs the return portal first. From space a
            // mine station needs the return jump gate first. The
            // toast says which way out to take.
            if (startUnderground && station.Kind != StationKind.Mine)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Drive through the return portal first", 2.5f);
                }
                return false;
            }
            if (startInSpace && station.Kind == StationKind.Mine)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Fly down to the planet first", 2.5f);
                }
                return false;
            }
            // Build #391 / v383: space -> planet destination
            // descends straight down first, then this same
            // engage resumes in the sky (AUTO/DOCK/DEST/mission
            // town routes all funnel through here).
            if (startInSpace && station.Kind != StationKind.Space
                && TryDescentFirst(
                    delegate { EngageStation(station); },
                    station.Name, station.Position))
            {
                return true;
            }
            Vector3[] waypoints;
            int gateIndex = -1;
            bool gateExpectSpace = true;
            if (station.Kind == StationKind.Mine && startUnderground)
            {
                // Already underground: drive the tunnel grid (see
                // BuildMineRoute — Manhattan via junctions, never
                // across the return-portal edge).
                waypoints = BuildMineRoute(controller.transform.position, station.Position);
                if (station.IsMineExit)
                {
                    // The exit's final waypoint must sit PAST the
                    // ring: EngageAutopilot clamps the arrive
                    // radius to 5 m, but the return trigger only
                    // fires within ~3 m of the portal centre, so a
                    // route ending AT the ring would stop short
                    // and never jump. The appended waypoint
                    // continues 6 m past the ring in the direction
                    // of travel, so the vehicle drives through it
                    // and the teleport fires mid-route.
                    waypoints = AppendMineExitDriveThrough(
                        waypoints, controller.transform.position);
                }
                // 2026-12-03 (build #68 — Jesse: fly in the mines):
                // engaged while flying, the same grid route is flown
                // at the mid-band cruise altitude instead of driven
                // on the floor — the grid, the portal edge rule and
                // the drive-through point are unchanged, only the
                // altitude moves (the ring trigger is a 3.5 m sphere
                // around -496.8, so a fly-through at -494 still
                // fires it, 2.8 m off centre). Engaged while grounded
                // the route stays on the floor and drives, as before.
                if (controller.IsFlying)
                {
                    waypoints = LiftMineRouteToFlyAltitude(waypoints);
                }
            }
            else if (station.Kind == StationKind.Mine)
            {
                // On the surface: drive to the mine mouth when
                // grounded (the mouth is on land — no flight
                // needed), fly to it when airborne, like any ground
                // station. Driving into the mouth trips the gateway
                // and the resume poll continues underground;
                // arriving just short of it disengages with a toast
                // instead (see ClearStationLock). Either way AUTO
                // never flies into rock.
                waypoints = BuildMineEntranceRoute(startGrounded);
                pendingMineStation = station;
                mineResumeArmed = true;
            }
            else
            {
                waypoints = BuildWaypoints(station, startInSpace, controller.IsDiving,
                    startGrounded, controller.transform.position);
                if (station.Kind == StationKind.Space && !startInSpace)
                {
                    gateIndex = 0;
                    gateExpectSpace = true;
                }
                else if (station.Kind != StationKind.Space && startInSpace)
                {
                    gateIndex = 0;
                    gateExpectSpace = false;
                }
            }
            // 2026-12-01 (Jesse): auto-dock at 2x — every station
            // route is a docking run except the mine exit portal,
            // which ends at the return portal, not a hangar.
            controller.EngageAutopilot(waypoints, station.ArriveRadius, gateIndex, gateExpectSpace, !station.IsMineExit && !station.IsTargetRange);
            if (!controller.IsAutopilotActive)
            {
                pendingMineStation = null;
                mineResumeArmed = false;
                // 2026-12-01: never fail silently — the only way
                // EngageAutopilot refuses is an empty waypoint list,
                // and the player should hear why nothing happened.
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("AUTOPILOT UNAVAILABLE", 1.5f);
                }
                return false;
            }
            SetStationLock(station.Name, waypoints[waypoints.Length - 1]);
            return true;
        }

        /// <summary>Shared tail of EngageStation / EngageJumpgate:
        /// records the lock the HUD distance gauge and the green
        /// marker read, and toasts the destination.</summary>
        private void SetStationLock(string name, Vector3 finalPosition)
        {
            HasStationLock = true;
            StationTargetName = name;
            StationTargetPosition = finalPosition;
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("AUTOPILOT — " + name, 2f);
            }
        }

        // ---------- GoF2-style destination picker ----------

        /// <summary>GoF2's autopilot popup lists "Jumpgate" as a
        /// destination alongside the stations — one entry, for the
        /// gate that leaves the player's current zone (the ground
        /// gate on the ground side, the return gate in space).</summary>
        public const string JumpgateDestinationName = "Jumpgate";
        // Build #416 (Jesse): planet gate to space renamed Space Gate.
        public const string SpaceGateDestinationName = "Space Gate";

        /// <summary>2026-12-04 (build #90, Jesse): the Stunt
        /// Area gate as a destination — the purple ring in the
        /// desert NE of Dusthaven, in DEST and KAHDOR alike.
        /// 2026-12-04 (build #92, Jesse): named "Stunt Area" —
        /// the gate's name in the world, on the maps and in the
        /// pickers alike.</summary>
        public const string StuntGateDestinationName = "Stunt Area";

        /// <summary>2026-12-02 (galaxy map, build 20 — inter-world
        /// gate): the DEST row for this world's end of the
        /// inter-world link, named for where it goes — "Vossk
        /// Gate" in Terran space, "Terran Outpost Gate" in Vossk space
        /// (one row, like the existing "Jumpgate" row, which is
        /// named for the gate that leaves the current zone).
        /// 2026-12-05 (build #145 — Void homeworld): the
        /// single-world form is the pair-A name (Terran ->
        /// "Vossk Gate", Vossk -> "Terran Outpost Gate", Void -> "Vossk
        /// Gate", Mars -> "Terran Outpost Gate") — the world-map edge
        /// marker and the radar use it, and Vossk's pair-A ring
        /// is the one the map marks.
        /// 2026-12-07 (build #230 — Jesse): Mars's pair-A ring
        /// goes to Eden Prime, so Mars -> "Terran Outpost Gate" (was
        /// "Vossk Gate" — the else branch's Terran answer
        /// leaked into Mars).
        /// 2026-12-08 (build #259 — Jesse): the Terran world is
        /// renamed Eden Prime, so the gate to it is "Terran Outpost Gate".
        /// The per-pair form below names any pair.</summary>
        public static string InterWorldGateDestinationName(WorldId world)
        {
            // 2026-12-15 (build #390 / v382 — Dune system):
            // pair-A is the nearest-lower neighbour — Arrakis
            // pairs back to Earth, each later planet to the
            // previous Dune planet (JumpGateSystem's table).
            if (WorldData.IsGenericPlanetWorld(world))
            {
                return world == WorldId.Arrakis
                    ? "Earth Gate"
                    : DuneData.NameFor((WorldId)((int)world - 1)) + " Gate";
            }
            // 2026-12-08 (build #257): the new worlds' pair-A
            // gates (design §3, proposed — nearest-lower
            // neighbour): Nivelian→Mars, Midorian→Nivelian,
            // Pirate→Midorian. The name is the DESTINATION
            // world's gate, like the existing rows.
            // 2026-12-08 (build #288 — Jesse: gates still
            // renamed wrong, many show Eden Prime): the #260
            // seven use their nearest-lower neighbour too
            // (Octopod→Pirate, Grey→Octopod, Bobolian→Grey,
            // Ceti→Bobolian, Leonid→Ceti, Occular→Leonid,
            // Old Ones→Occular), Kaamo→Old Ones (#264) and
            // Water→Kaamo (#266) — same PairADestinations
            // table the rings themselves use. Before this the
            // nine fell through to the "Vossk Gate" default.
            // 2026-12-09 (build #307): the four copy worlds
            // use their nearest-lower neighbour too
            // (Vossk2→Water, Nivelian2→Vossk2,
            // Midorian2→Nivelian2, Pirate2→Midorian2) — same
            // PairADestinations table.
            // 2026-12-11 (build #345 — Jesse: Kahdor copy
            // locations still need renaming): a pair-A gate
            // whose destination is a copy world names that
            // copy's display name ("Vossk Home World Gate"),
            // not its source's gate — the duplicated
            // "Vossk Gate" / "Nivelian Gate" / "Midorian Gate"
            // labels were ambiguous next to the originals'.
            return world == WorldId.Void ? "Vossk Gate"
                : world == WorldId.Vossk ? "Terran Outpost Gate"
                : world == WorldId.Mars ? "Terran Outpost Gate"
                : world == WorldId.Nivelian ? "Mars Gate"
                : world == WorldId.Midorian ? "Nivelian Gate"
                : world == WorldId.Pirate ? "Midorian Gate"
                : world == WorldId.Octopod ? "Pirate Gate"
                : world == WorldId.Grey ? "Octopod Gate"
                : world == WorldId.Bobolian ? "Grey Gate"
                : world == WorldId.Ceti ? "Bobolian Gate"
                : world == WorldId.Leonid ? "Ceti Gate"
                : world == WorldId.Occular ? "Leonid Gate"
                : world == WorldId.OldOnes ? "Occular Gate"
                : world == WorldId.Kaamo ? "Old Ones Gate"
                : world == WorldId.Water ? "Kaamo Gate"
                : world == WorldId.Vossk2 ? "Water Gate"
                : world == WorldId.Nivelian2 ? "Vossk Home World Gate"
                : world == WorldId.Midorian2 ? "Nivelian Home World Gate"
                : world == WorldId.Pirate2 ? "Midorian Home World Gate"
                : world == WorldId.Mercury ? "Pirate Outpost Gate"
                : world == WorldId.Venus ? "Mercury Gate"
                : world == WorldId.Jupiter ? "Venus Gate"
                : world == WorldId.Saturn ? "Jupiter Gate"
                : world == WorldId.Uranus ? "Saturn Gate"
                : world == WorldId.Neptune ? "Uranus Gate"
                : world == WorldId.Pluto ? "Neptune Gate"
                : world == WorldId.Earth ? "Pluto Gate" : "Vossk Gate"; // build #383: Earth pair-A is Pluto
        }

        /// <summary>2026-12-05 (build #145 — Void homeworld):
        /// the inter-world gate row's name for one pair, named
        /// for the DESTINATION world — "Terran Outpost Gate",
        /// "Vossk Gate" or "Void Gate".
        /// 2026-12-08 (build #257): "Nivelian Gate",
        /// "Midorian Gate" and "Pirate Gate" for the new worlds.
        /// 2026-12-08 (build #288 — Jesse: gates still renamed
        /// wrong, many show Eden Prime): the nine missing
        /// destinations — Octopod, Grey, Bobolian, Ceti, Leonid,
        /// Occular, Old Ones, Kaamo, Water — each names its own
        /// world now. Before this they all fell through to the
        /// "Terran Outpost Gate" default, which is why Terran space
        /// showed so many of them. Terran keeps the default:
        /// its display name IS Eden Prime. Water is "Water Gate"
        /// — the world is "Water World"; "Aqua" is only the
        /// station / system name, not the world.
        /// 2026-12-09 (build #307): the four copy worlds name
        /// their source world's gate (Vossk2 → "Vossk Gate",
        /// Nivelian2 → "Nivelian Gate", Midorian2 → "Midorian
        /// Gate", Pirate2 → "Pirate Gate").
        /// 2026-12-11 (build #345 — Jesse: Kahdor copy
        /// locations still need renaming): copy destinations
        /// now name the copy's display name + " Gate"
        /// ("Vossk Home World Gate", "Nivelian Home World
        /// Gate", "Midorian Home World Gate", "Pirate
        /// Outpost Gate") so a copy's gate row no longer
        /// duplicates its source world's gate row.</summary>
        public static string InterWorldGateDestinationNameForPair(WorldId from, WorldId to)
        {
            // build #390 (Dune system): a Dune destination
            // names its own planet's gate.
            if (WorldData.IsGenericPlanetWorld(to))
            {
                return DuneData.NameFor(to) + " Gate";
            }
            return to == WorldId.Void ? "Void Gate"
                : to == WorldId.Vossk ? "Vossk Gate"
                : to == WorldId.Mars ? "Mars Gate"
                : to == WorldId.Nivelian ? "Nivelian Gate"
                : to == WorldId.Midorian ? "Midorian Gate"
                : to == WorldId.Pirate ? "Pirate Gate"
                : to == WorldId.Octopod ? "Octopod Gate"
                : to == WorldId.Grey ? "Grey Gate"
                : to == WorldId.Bobolian ? "Bobolian Gate"
                : to == WorldId.Ceti ? "Ceti Gate"
                : to == WorldId.Leonid ? "Leonid Gate"
                : to == WorldId.Occular ? "Occular Gate"
                : to == WorldId.OldOnes ? "Old Ones Gate"
                : to == WorldId.Kaamo ? "Kaamo Gate"
                : to == WorldId.Water ? "Water Gate"
                : to == WorldId.Vossk2 ? "Vossk Home World Gate"
                : to == WorldId.Nivelian2 ? "Nivelian Home World Gate"
                : to == WorldId.Midorian2 ? "Midorian Home World Gate"
                : to == WorldId.Pirate2 ? "Pirate Outpost Gate"
                : to == WorldId.Mercury ? "Mercury Gate"
                : to == WorldId.Venus ? "Venus Gate"
                : to == WorldId.Jupiter ? "Jupiter Gate"
                : to == WorldId.Saturn ? "Saturn Gate"
                : to == WorldId.Uranus ? "Uranus Gate"
                : to == WorldId.Neptune ? "Neptune Gate"
                : to == WorldId.Pluto ? "Pluto Gate"
                : to == WorldId.Earth ? "Earth Gate" : "Terran Outpost Gate"; // build #383
        }

        /// <summary>2026-12-01 (Jesse): the mine exit as an
        /// autopilot destination — the return portal at
        /// (14, -500, 0), listed while the player is underground
        /// so DEST / AUTO can drive the player out of the mine.
        /// Named for what it is (the way back to land), not for
        /// the ring.</summary>
        public const string MineExitDestinationName = "Mine Exit — Surface";

        /// <summary>One picker row: a station from the live list,
        /// or the jump gate. Position is the autopilot's final
        /// waypoint (the garage-zone centre / the gate centre), so
        /// the picker can show the distance to it.</summary>
        public struct AutopilotDestination
        {
            public string Name;
            public Vector3 Position;
            public bool IsJumpgate;
            // 2026-12-11 (build #347 — Jesse: the local jump
            // gate must be listed while he is IN that world, so
            // the ship can head for the gate above the Sky
            // Station): true only for the CURRENT world's gate
            // row outside space — it points at the ground gate
            // (local (0, 300, 0) + world offset, 100 m above
            // the Sky Station). DEST dispatches it through
            // EngageJumpgate like any IsJumpgate row; Kahdor
            // uses the flag to arrive 40 m short of the GROUND
            // gate, facing it, instead of the return-gate
            // space arrival every other IsJumpgate row takes.
            // Default false everywhere else.
            public bool IsGroundJumpgate;
            // 2026-12-02 (galaxy map, build 20 — inter-world
            // gate): this world's end of the inter-world link.
            // NOT IsJumpgate — the autopilot flies TO the ring
            // (EngageInterWorldGate) instead of taking the
            // return/ground gate leg. DEST's row is this world's
            // ring; Kahdor's own gate row (build 22) is the
            // OTHER world's ring, arrived at 40 m short.
            public bool IsInterWorldGate;
            // 2026-12-05 (build #145 — Void homeworld): the far
            // end of this inter-world row's link — which world
            // the ring goes to. Vossk has two rings (Eden Prime Gate
            // / Void Gate), so the row must carry its pair; the
            // autopilot flies to the ring for (World,
            // InterWorldDestination). Meaningless for non-gate
            // rows (default Terran); Kahdor's gate rows reuse
            // World (their destination) instead.
            public WorldId InterWorldDestination;
            // 2026-12-04 (build #90, Jesse): the Stunt Area
            // gate — the purple ring in the desert NE of
            // Dusthaven. NOT a station: EngageDestination
            // dispatches it to EngageStuntGate (autopilot to the
            // ring with a drive-through point past it, so the
            // trigger fires mid-route), and KahdorJump arrives
            // 40 m short of it, facing it. The row is Terran
            // only (the stunt area is Terran-only — no Vossk
            // copy yet).
            public bool IsStuntGate;
            // 2026-12-02 (galaxy map, build 22 — Kahdor
            // cross-world): which homeworld this row lives in.
            // DEST rows are always the current world; Kahdor
            // rows span both. The arrival sets CurrentWorld to
            // this first, then teleports per kind.
            public WorldId World;
            // 2026-12-02 (galaxy map, build 22): true for the
            // synthetic mine-exit row ("Mine Exit — Surface") —
            // Kahdor matches it by this flag, not by name, so
            // the other world's row can carry its " — Vossk"
            // suffix without breaking the arrival.
            public bool IsMineExit;
            // The station's kind from BuildStationList — the HUD
            // filters markers by it. The jump gate's Kind is
            // zone-side: Space = the return gate, Ground = the
            // ground gate (see GetAutopilotDestinations).
            public StationKind Kind;
            // 2026-12-02 (build 32, Jesse — mission travel): a
            // mission-target row in the DEST picker. MissionId is
            // the MissionManager id — EngageDestination looks the
            // live mission up by it, because the row may be stale
            // if the mission completed since the picker opened.
            // The station match-by-position below must never claim
            // a mission point, so EngageDestination checks this
            // flag first.
            public bool IsMission;
            public string MissionId;
            // Build #391 / v383 (Jesse): the planet-beneath row,
            // listed in space in DEST (and, through the shared
            // list, Khador). Engaging it flies straight down and
            // loads the sky — no return gate, no portal.
            public bool IsHomePlanet;
            // Build #428 (Jesse): a neighboring planet row,
            // listed in space in DEST only (never Khador —
            // the drive already reaches every world, and its
            // jump would mis-handle a planet-approach row).
            // Engaging it flies straight at that planet's disc
            // and loads its space, same as lock + USE.
            // NeighborWorld is the planet; World stays the
            // current world (the row lives in this sky).
            public bool IsNeighborPlanet;
            public WorldId NeighborWorld;
        }

        /// <summary>
        /// 2026-12-01 mine exit: one waypoint 6 m past the return
        /// portal, in the direction the route arrives from — the
        /// previous waypoint, or the player's position when the
        /// route is a single direct drive (the east-of-portal
        /// fallback in BuildMineRoute). The portal is the route's
        /// last waypoint; the drive-through point turns it into an
        /// intermediate one, so the autopilot steers through the
        /// ring instead of arriving short of it (see EngageStation).
        /// </summary>
        private static Vector3[] AppendMineExitDriveThrough(Vector3[] route, Vector3 from)
        {
            if (route == null || route.Length == 0)
            {
                return route;
            }
            Vector3 portal = route[route.Length - 1];
            Vector3 previous = route.Length > 1 ? route[route.Length - 2] : from;
            Vector3 dir = portal - previous;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f)
            {
                // Standing on the portal: exit east, the normal
                // direction out of the centre junction.
                dir = Vector3.right;
            }
            dir.Normalize();
            Vector3[] extended = new Vector3[route.Length + 1];
            for (int i = 0; i < route.Length; i++)
            {
                extended[i] = route[i];
            }
            extended[route.Length] = portal + dir * 6f;
            return extended;
        }

        /// <summary>
        /// 2026-12-03 (build #68 — Jesse: fly in the mines): the
        /// tunnel-grid route flown, not driven. Lifts every waypoint
        /// (junctions, pad, drive-through point) to the mid-band
        /// cruise altitude (-494) and nothing else — the grid path,
        /// the portal edge rule and the waypoint order are exactly
        /// BuildMineRoute's. The arrival sphere (10/15 m at the pads)
        /// is centred on the lifted final waypoint, so the autopilot
        /// arrives in the air and ArriveAutopilot lands it on the
        /// pad; the exit's drive-through point stays 6 m past the
        /// ring, so the return trigger fires mid-route as before.
        /// </summary>
        private static Vector3[] LiftMineRouteToFlyAltitude(Vector3[] route)
        {
            if (route == null)
            {
                return null;
            }
            Vector3[] lifted = new Vector3[route.Length];
            for (int i = 0; i < route.Length; i++)
            {
                Vector3 wp = route[i];
                wp.y = UndergroundMine.FlyCruiseY;
                lifted[i] = wp;
            }
            return lifted;
        }

        /// <summary>
        /// The picker's list, built from the same live source AUTO
        /// cycles (BuildStationList): every dockable station the
        /// game has right now — the eight towns, rig, sky station, south
        /// water station, the three floating stations, the five deep
        /// stations, the space dock, the moon station and the three
        /// mine stations — nearest first, plus the jump gate last
        /// (GoF2's popup order) — but only while in space
        /// (2026-12-01, Jesse: "Jump gate should not be visible
        /// from land or ocean"). The Space Station and Moon Station
        /// rows are left out the same way outside space (2026-12-02,
        /// Jesse: "the space station and moon station should not be
        /// in the destination list from the land or sea") — they come
        /// back once the player is in space, and the moon counts as
        /// space, so Moon Station still shows there. AUTO's cycle
        /// (CycleStationLock) applies the same rule to its own copy
        /// of the list. Underground only the mine destinations show
        /// — Mine Central, West Drift, East Drift and Mine Exit —
        /// Surface (2026-12-02, Jesse: "In the mine only the mine
        /// stations and the mine center and the mine exit should be
        /// visible in the mine") — and the HUD markers read this
        /// same list, so they follow without a second filter.
        /// Underground the mine exit
        /// ("Mine Exit — Surface") is in the station list instead,
        /// and the jump gate row is left out: it would point at the
        /// ground gate 800 m above the mine, which has no route
        /// from down here (EngageJumpgate refuses underground).
        /// Nothing is hardcoded, so a station added later shows up
        /// here without a code change.
        /// </summary>
        public static List<AutopilotDestination> GetAutopilotDestinations()
        {
            List<AutopilotDestination> list = new List<AutopilotDestination>();
            List<StationDestination> stations = BuildStationList();
            Vector3 myPos = Vector3.zero;
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null && gameManager.PlayerVehicle != null)
            {
                myPos = gameManager.PlayerVehicle.transform.position;
            }
            stations.Sort(delegate (StationDestination a, StationDestination b)
            {
                float da = Vector3.Distance(a.Position, myPos);
                float db = Vector3.Distance(b.Position, myPos);
                return da.CompareTo(db);
            });
            // 2026-12-02 (Jesse): three zone branches, one flag
            // each — underground only mine destinations, in space
            // everything (Space included), on land or sea everything
            // except the space stations. The branches never leak
            // into each other: the mine exit is appended by
            // BuildStationList only while underground, and the
            // jump gate row below only while in space.
            bool inSpace = JumpGateSystem.IsInSpace;
            // 2026-12-07 (build #241): the underground branch is
            // Terran-only — only Terran has a mine. IsUnderground
            // is a world-blind latch that can stay true on a
            // mineless world (Mars/Void/Vossk); applying the
            // Kind.Mine filter there would hide every real
            // destination and leave the picker empty (before this
            // build it left only the Mine Exit row).
            bool underground = MineGateway.IsUnderground && GameManager.CurrentWorld == WorldId.Terran;
            for (int i = 0; i < stations.Count; i++)
            {
                // 2026-12-02 (Jesse): "In the mine only the mine
                // stations and the mine center and the mine exit
                // should be visible in the mine." All four mine
                // entries carry Kind.Mine (Mine Central, West
                // Drift, East Drift, Mine Exit — Surface), so one
                // kind test keeps exactly them. The HUD markers
                // read this same list, so this hides them there
                // too — no separate marker filter needed.
                if (underground && stations[i].Kind != StationKind.Mine)
                {
                    continue;
                }
                // 2026-12-02 (Jesse): the Space Station and Moon
                // Station are not destinations from land or sea —
                // same rule as the jump gate below. They return
                // once the player is in space; the moon counts as
                // space, so Moon Station still shows there.
                // Build #417 (Jesse): on a planet, DEST (and
                // Khador, which shares this list) offers travel
                // to that planet's space station — main station
                // only (within 500 m of the dock position);
                // moon/other space stations stay space-only.
                if (!inSpace && stations[i].Kind == StationKind.Space
                    && Vector3.Distance(stations[i].Position,
                        StationMaterials.StationDockPositionFor(
                            GameManager.CurrentWorld)) > 500f)
                {
                    continue;
                }
                list.Add(new AutopilotDestination
                {
                    Name = stations[i].Name,
                    Position = stations[i].Position,
                    IsJumpgate = false,
                    Kind = stations[i].Kind,
                    World = GameManager.CurrentWorld,
                    IsMineExit = stations[i].IsMineExit
                });
            }
            // 2026-12-24 (build #514, Jesse): no Stunt Area row -
            // the stunt area and its jump gate are removed, so DEST
            // and KAHDOR (which shares this list) never offer it.
            // Underground the exit is already in the station list
            // above (sorted by distance); the ground gate has no
            // route from the mine, so no Jumpgate row at all.
            // 2026-12-01 (Jesse): no Jumpgate row outside space
            // either — the gate is not visible from land or ocean,
            // so the row is added only while in space, pointing at
            // the return gate. The HUD markers and the DEST picker
            // both read this one list, so one condition hides the
            // gate in both places. An autopilot already en route
            // to the gate is unaffected: EngageJumpgate captured
            // the gate position as its own waypoint at engagement,
            // and the list is only consulted when picking a new
            // destination.
            // 2026-12-07 (build #229 — Jesse: "The Mars jump gate
            // should be available with the destination button"):
            // Mars is the exception to the land rule — on Mars the
            // gate rows show on land too (not underground), so the
            // player can pick a gate from the DEST list where he
            // stands. Terran / Void keep the space-only rule.
            // The Jumpgate row points at the ground gate
            // on land (the ring the autopilot flies through to
            // reach space) and at the return gate in space, as
            // before; the inter-world rows point at the rings
            // either way, pair-A first.
            // 2026-12-08 (build #254 — Jesse: "The vossk jumpgate
            // should be in the Dest list"): Vossk joins Mars as
            // the second exception. On Vossk the gate rows show
            // on land too (not underground), same shape as #229.
            // 2026-12-07 (build #241 — Jesse): the gate rows use the
            // same Terran-only `underground` local as the filter
            // above — the raw flag is world-blind and sticky, so a
            // stuck flag on Mars/Void/Vossk would hide the #229
            // Mars gate rows (and the space gate rows) even though
            // there is no mine there.
            // 2026-12-08 (build #257 — three new worlds): Nivelian
            // / Midorian / Pirate join Mars and Vossk — on the new
            // worlds the gate rows show on land too (not
            // underground), same shape as #229 / #254, so DEST
            // lists every new town, station and gate from where
            // the player stands and autopilot flies to each.
            // 2026-12-08 (build #266 — Water World): Water joins
            // Mars / Vossk / Nivelian / Midorian / Pirate — there
            // is no land in Water World, so the gate rows show in
            // space AND at the surface / underwater (the ground
            // gate floats at the surface at local (0, 300, 0) —
            // see JumpGateSystem.EnsureWater, marker
            // WaterSurfaceGate), same shape as #229 / #254. The
            // Jumpgate row points at the ground gate when not in
            // space (the ring the autopilot flies through to
            // reach space) and at the return gate in space, as
            // before; the inter-world rows point at the rings
            // either way, pair-A first.
            // The inter-world rows below iterate OtherWorlds()
            // and keep only adjacent pairs
            // (AreInterWorldPairAdjacent) — the pair table is the
            // gate agent's (JumpGateSystem.cs); once it covers the
            // new pairs, each new world lists gates to all 6 other
            // worlds, pair-A first.
            // 2026-12-09 (build #307): the four copy worlds join
            // too — same shape as their sources (gate rows show
            // on land, not just in space).
            // 2026-12-11 (build #347 — Jesse: "I still need the
            // jump gate when I'm at Eden Prime. So that I can
            // have the ship head towards the jump gate that's
            // above the sky station"): the CURRENT world's own
            // jump gate is now listed in EVERY world, land/sea
            // included — the whitelist below no longer gates
            // the local row, only the inter-world ring rows
            // (their land visibility is unchanged: Jesse asked
            // for the gate above the Sky Station, not for the
            // space rings on land). Outside space the row
            // points at the ground gate (local (0, 300, 0) +
            // world offset — 100 m above the Sky Station at
            // (0, 200, 0)); in space at the return gate, as
            // before. Label carries the display name
            // ("Jumpgate — Eden Prime") so it reads the same
            // in-world as the return-gate row reads from other
            // worlds. Inserted by distance among the
            // current-world rows (stations nearest-first, then
            // the Stunt Area row) — it sorts naturally beside
            // the Sky Station instead of trailing every town.
            // Kind stays Space, so the HUD marker filter keeps
            // it off the land markers and sonar skips it
            // (y 300 >= WaterY); only the picker gains the row.
            // Underground (Terran mine) still gets no row: no
            // route, EngageJumpgate refuses there.
            // Build #391 / v383 (Jesse): the planet beneath as
            // its own DEST row in space — fly straight down,
            // sky loads. Khador shares the non-gate rows, so
            // it lists there too (KahdorJump descends instead
            // of portalling for this row). Position is the
            // disc's top point, so the row distance reads as
            // the drop to the planet.
            if (inSpace && !underground
                && GameManager.CurrentWorld != WorldId.BlackHole)
            {
                InsertDestinationByDistance(list, new AutopilotDestination
                {
                    Name = GalaxyTravel.DisplayName(GameManager.CurrentWorld)
                        + " — planet below (fly down)",
                    Position = SpaceEnvironment.PlanetCenterFor(
                            GameManager.CurrentWorld)
                        + Vector3.up * SpaceEnvironment.PlanetRadius,
                    IsJumpgate = false,
                    IsHomePlanet = true,
                    Kind = StationKind.Ground,
                    World = GameManager.CurrentWorld
                }, myPos);
            }
            // Build #428 (Jesse): neighboring planets in DEST
            // while in space — every other member of this
            // world's system(s), the same set whose discs hang
            // in this sky (GalaxyTravel.NeighborPlanetsFor).
            // Inserted by distance to the disc centre, so they
            // sort among the stations/gates by how far the
            // planet actually reads. Space only: on land/sea
            // there is no disc to fly at. Void Boss has no
            // neighbors (NeighborPlanetsFor is empty there and
            // TryNeighborCenter refuses), so no rows there.
            if (inSpace && !underground)
            {
                GalaxyTravel.NeighborPlanetInfo[] neighbors =
                    GalaxyTravel.NeighborPlanetsFor(
                        GameManager.CurrentWorld);
                for (int i = 0; i < neighbors.Length; i++)
                {
                    Vector3 neighborCenter;
                    if (!SpaceEnvironment.TryNeighborCenter(
                            GameManager.CurrentWorld,
                            neighbors[i].World, out neighborCenter))
                    {
                        continue;
                    }
                    InsertDestinationByDistance(list,
                        new AutopilotDestination
                    {
                        Name = neighbors[i].Name
                            + " — neighboring planet (fly there)",
                        Position = neighborCenter,
                        IsJumpgate = false,
                        IsNeighborPlanet = true,
                        NeighborWorld = neighbors[i].World,
                        Kind = StationKind.Space,
                        World = GameManager.CurrentWorld
                    }, myPos);
                }
            }
            if (!underground
                && GameManager.CurrentWorld != WorldId.BlackHole)
            {
                InsertDestinationByDistance(list, new AutopilotDestination
                {
                    // Build #417 (Jesse): land side is the
                    // Space Gate (was "Jumpgate — <world>").
                    Name = (JumpGateSystem.IsInSpace
                            ? "Return Jumpgate — "
                            : SpaceGateDestinationName + " — ")
                        + GalaxyTravel.DisplayName(GameManager.CurrentWorld),
                    // 2026-12-02 (galaxy map, build 18): the return
                    // gate of THIS world's space — Terran (-1300,
                    // 250, 370) or Vossk (18700, 250, 370).
                    // 2026-12-07 (build #251): both moved by
                    // Δ = (−9550, +550) with the space layer.
                    // 2026-12-07 (build #229): on Mars land the
                    // row points at the ground gate instead
                    // (60000, 300, 0) — the ring the autopilot
                    // flies through to reach space.
                    // 2026-12-08 (build #254): same on Vossk land.
                    // The row points at the Vossk ground gate
                    // (20000, 300, 0).
                    // 2026-12-08 (build #257): same on Nivelian /
                    // Midorian / Pirate land — the row points at
                    // that world's ground gate (80000 / 100000 /
                    // 120000, 300, 0); GroundGatePositionFor is
                    // arithmetic on the world offset, so no
                    // per-world case is needed here.
                    Position = JumpGateSystem.IsInSpace
                        ? JumpGateSystem.ReturnGatePositionFor(GameManager.CurrentWorld)
                        : JumpGateSystem.GroundGatePositionFor(GameManager.CurrentWorld),
                    IsJumpgate = true,
                    IsGroundJumpgate = !JumpGateSystem.IsInSpace,
                    Kind = StationKind.Space,
                    World = GameManager.CurrentWorld
                }, myPos);
            }
            if (!underground
                && (JumpGateSystem.IsInSpace || GameManager.CurrentWorld == WorldId.Mars
                    || GameManager.CurrentWorld == WorldId.Vossk
                    || GameManager.CurrentWorld == WorldId.Nivelian
                    || GameManager.CurrentWorld == WorldId.Midorian
                    || GameManager.CurrentWorld == WorldId.Pirate
                    || GameManager.CurrentWorld == WorldId.Water
                    || GameManager.CurrentWorld == WorldId.Vossk2
                    || GameManager.CurrentWorld == WorldId.Nivelian2
                    || GameManager.CurrentWorld == WorldId.Midorian2
                    || GameManager.CurrentWorld == WorldId.Pirate2
                    || GameManager.CurrentWorld == WorldId.Mercury
                    || GameManager.CurrentWorld == WorldId.Venus
                    || GameManager.CurrentWorld == WorldId.Jupiter
                    || GameManager.CurrentWorld == WorldId.Saturn
                    || GameManager.CurrentWorld == WorldId.Uranus
                    || GameManager.CurrentWorld == WorldId.Neptune
                    || GameManager.CurrentWorld == WorldId.Pluto
                    || GameManager.CurrentWorld == WorldId.Earth
                    || GameManager.CurrentWorld == WorldId.BlackHole
                    || WorldData.IsGenericPlanetWorld(GameManager.CurrentWorld))) // build #383/#390; #516 Black Hole
            {
                // 2026-12-02 (galaxy map, build 20 — inter-world
                // gate): this world's end of the inter-world link
                // ("Vossk Gate" in Terran space, "Terran Outpost Gate" in
                // Vossk space). Space only, like the Jumpgate row
                // above — the ring is only reachable in space, and
                // the HUD marker follows from this same list.
                // LOCK stays on the return gate (TryZoneGate) and
                // AUTO cycles stations only (CycleStationLock) —
                // neither reads this row. Kahdor skips it in its
                // picker (its cross-world gate row is build 6).
                // 2026-12-05 (build #145 — Void homeworld): one
                // row PER PAIR the current world participates in
                // — Terran gets two ("Vossk Gate" then "Void
                // Gate"), Void gets two ("Vossk Gate" then
                // "Terran Outpost Gate"), Vossk gets two ("Terran Outpost Gate"
                // then "Void Gate"). The pair-A row is FIRST in
                // every world (see the reorder below) — the
                // world-map tap matches the FIRST IsInterWorldGate
                // row, so it must land on the ring the map marks
                // (the pair-A ring). Each row carries its pair
                // destination (InterWorldDestination) so
                // EngageInterWorldGate flies to the right ring.
                // 2026-12-06 (build #172 — Terran<->Void pair):
                // Homeworlds order alone does NOT put pair-A
                // first in Void (Terran sorts before Vossk there),
                // so the pair-A destination is pulled to the
                // front — Terran and Vossk are unchanged by it.
                // Build #403/#404: gate planet gets ONE system
                // jumpgate DEST row (prev/next); other planets
                // none — return gate row above is every planet.
                // v566 (Jesse): the system gate is space only —
                // no DEST row (or HUD marker from it) on a planet.
                // Galaxy Map gate travel / AUTO TRAVEL still route
                // planet -> Space Gate -> space -> system gate.
                if (JumpGateSystem.IsInSpace
                    && JumpGateSystem.IsSystemGateWorld(
                        GameManager.CurrentWorld))
                {
                    list.Add(new AutopilotDestination
                    {
                        Name = "System Jumpgate — " + GalaxyTravel.SystemFor(
                            GameManager.CurrentWorld) + " (prev/next/planet)",
                        Position = JumpGateSystem.SystemGatePositionFor(
                            GameManager.CurrentWorld),
                        IsJumpgate = false,
                        IsInterWorldGate = true,
                        InterWorldDestination =
                            GameManager.CurrentWorld,
                        Kind = StationKind.Space,
                        World = GameManager.CurrentWorld
                    });
                }
                if (GameManager.CurrentWorld == WorldId.BlackHole)
                {
                    // Build #516: DEST centre row; leaving is
                    // the system jumpgate row above (prev/next).
                    list.Add(new AutopilotDestination
                    {
                        Name = "The Black Hole — Space",
                        Position = BlackHoleArea.ArrivalPosition,
                        IsJumpgate = false,
                        IsInterWorldGate = false,
                        Kind = StationKind.Space,
                        World = WorldId.BlackHole
                    });
                }
                List<WorldId> others = OtherWorlds();
                WorldId pairA = JumpGateSystem.InterWorldGatePairADestinationFor(GameManager.CurrentWorld);
                others.Remove(pairA);
                others.Insert(0, pairA);
                foreach (WorldId otherWorld in others)
                {
                    WorldId other = otherWorld;
                    if (GameManager.CurrentWorld == WorldId.BlackHole)
                    {
                        continue; // #516: system gate only, no pair ring
                    }
                    if (!JumpGateSystem.AreInterWorldPairAdjacent(GameManager.CurrentWorld, other))
                    {
                        continue;
                    }
                    list.Add(new AutopilotDestination
                    {
                        Name = InterWorldGateDestinationNameForPair(GameManager.CurrentWorld, other),
                        Position = JumpGateSystem.InterWorldGatePositionForPair(GameManager.CurrentWorld, other),
                        IsJumpgate = false,
                        IsInterWorldGate = true,
                        InterWorldDestination = other,
                        Kind = StationKind.Space,
                        World = GameManager.CurrentWorld
                    });
                }
            }
            return list;
        }

        /// <summary>
        /// 2026-12-02 (galaxy map, build 22 — Kahdor cross-world):
        /// the KAHDOR picker's list. Unlike DEST (current world
        /// only), Kahdor sees ALL FOUR homeworlds — the drive
        /// reaches anywhere in any of them, and back.
        /// 2026-12-05 (build #145 — Void homeworld): the other
        /// worlds are a loop over the two non-current worlds
        /// (see OtherWorlds), each contributing its stations,
        /// its return-gate row and its inter-world gate row once
        /// built — the gate row is that world's ring on the pair
        /// from the current world. The homeworld rows cover all
        /// three worlds. Everything else below (the shared
        /// current-world list, the zone rules, the mission
        /// exclusion) is unchanged.
        /// 2026-12-04 (build #90, Jesse: the two pickers must
        /// share the same destinations, Kahdor additionally
        /// reaching Vossk): the current-world portion IS DEST's
        /// list — GetAutopilotDestinations() itself, filtered
        /// to the non-gate rows (stations plus the Crash Drive
        /// gate row) — so DEST and KAHDOR can never drift apart
        /// again. The gate rows are NOT reused: DEST's
        /// inter-world row is THIS world's ring while Kahdor's
        /// is the OTHER world's ring (same name, different
        /// ring, by design since builds 20/22) — reusing both
        /// would put two identically-named "Vossk Gate" rows
        /// in Kahdor. The gate rows below are the same as
        /// before (current world's Jumpgate row in space only,
        /// the other world's always, the inter-world row the
        /// other world's end). Missions stay DEST-only (they
        /// are mission targets, not destinations; KahdorJump
        /// has no mission dispatch) — the one deliberate
        /// exception to the shared list. Zone rules apply per
        /// world: rows in the player's current world keep
        /// DEST's rules (underground ⇒ mine rows only; on
        /// land/sea ⇒ no space rows; in space ⇒ everything),
        /// but rows in the OTHER world are never
        /// zone-filtered — the cross-world teleport leaves the
        /// zone by definition, and BeginJump's refusals only
        /// apply same-world (a Vossk town from the Terran
        /// mine, a Vossk mine from Terran space, both work).
        /// The return-gate ("Jumpgate") row exists per world;
        /// the other world's carries a " — Vossk" / " — Terran"
        /// suffix, like the mine-exit row. Vossk station rows
        /// only appear once the Vossk world is built (first
        /// travel / gate jump builds it); before that the
        /// other-world stations are Terran-only. The
        /// homeworld rows below are the exception: they are
        /// always listed, because BeginJump builds Vossk on
        /// demand (the Vossk homeworld row IS a way into an
        /// unbuilt Vossk). Order: current-world rows first
        /// (nearest-first stations, then the Crash Drive gate),
        /// then the other world's stations nearest-first
        /// among themselves, then the gate rows, then the
        /// homeworld rows — the SET is identical to before
        /// (plus the gate and homeworld rows); only the
        /// cross-world interleaving by distance is gone.
        /// </summary>
        public static List<AutopilotDestination> GetKahdorDestinations()
        {
            List<AutopilotDestination> list = new List<AutopilotDestination>();
            // Current-world portion: DEST's own list, gate rows
            // excluded (see the summary — the gate rows are
            // rebuilt below, Kahdor-style). This keeps every
            // station plus the Crash Drive gate row identical
            // between the two pickers, including DEST's zone
            // filtering (underground ⇒ mine rows only; on
            // land/sea ⇒ no space rows).
            List<AutopilotDestination> dest = GetAutopilotDestinations();
            for (int i = 0; i < dest.Count; i++)
            {
                if (dest[i].IsJumpgate || dest[i].IsInterWorldGate
                    || dest[i].IsNeighborPlanet)
                {
                    // Build #428: neighbor-planet rows are
                    // DEST-only (see IsNeighborPlanet).
                    continue;
                }
                list.Add(dest[i]);
            }
            // Jump-gate row for the current world (build #347
            // — Jesse: listed while he is IN that world, same
            // as DEST): outside space it is the ground gate
            // above the Sky Station (IsGroundJumpgate — Kahdor
            // arrives 40 m short of it, facing it); in space
            // the return gate, as before. Label carries the
            // display name in both zones ("Jumpgate — Eden
            // Prime"), matching the other worlds' rows.
            // Inserted by distance among the current-world
            // rows above, before the other worlds' rows are
            // appended. Underground (Terran mine) gets no row
            // — BeginJump refuses same-world non-mine jumps
            // from the mine, so the row would be dead. The
            // other worlds' rows are added inside the loop
            // below — always offered, once their world is
            // built, unchanged from v337.
            bool inSpace = JumpGateSystem.IsInSpace;
            bool undergroundHere = MineGateway.IsUnderground
                && GameManager.CurrentWorld == WorldId.Terran;
            if (!undergroundHere && GameManager.CurrentWorld != WorldId.VoidBoss
                && GameManager.CurrentWorld != WorldId.BlackHole)
            {
                GameManager kahdorGameManager = GameManager.Instance;
                Vector3 kahdorMyPos = kahdorGameManager != null
                    && kahdorGameManager.PlayerVehicle != null
                    ? kahdorGameManager.PlayerVehicle.transform.position
                    : Vector3.zero;
                InsertDestinationByDistance(list, new AutopilotDestination
                {
                    Name = (inSpace ? "Return Jumpgate" : SpaceGateDestinationName) + " — "
                        + GalaxyTravel.DisplayName(GameManager.CurrentWorld),
                    Position = inSpace
                        ? JumpGateSystem.ReturnGatePositionFor(GameManager.CurrentWorld)
                        : JumpGateSystem.GroundGatePositionFor(GameManager.CurrentWorld),
                    IsJumpgate = true,
                    IsGroundJumpgate = !inSpace,
                    IsInterWorldGate = false,
                    Kind = StationKind.Space,
                    World = GameManager.CurrentWorld,
                    IsMineExit = false
                }, kahdorMyPos);
            }
            // 2026-12-05 (build #145 — Void homeworld): THREE
            // homeworlds now — the other worlds are a loop, not a
            // single `otherWorld`. Each other world contributes
            // its stations (if built), its return-gate row (if
            // built) and its inter-world gate row (if built) —
            // the gate row is that world's ring on the pair from
            // the current world (Vossk's east ring for a Void
            // jump, its west ring for a Terran jump). Order:
            // Homeworlds order (Terran, Vossk, Void), so the
            // current world's neighbours read in map order.
            // 2026-12-06 (build #186 — Martian Prime): FOUR
            // homeworlds now — Mars joins the same loop
            // (Homeworlds order Terran, Vossk, Void, Mars), so
            // its stations, return-gate row and inter-world gate
            // row are listed the same way, once built.
            // Build #404: ONE GarageZone scan shared by every
            // built world's station list (see above).
            GarageZone[] kahdorZones =
                FindObjectsByType<GarageZone>(FindObjectsSortMode.None);
            foreach (WorldId otherWorld in OtherWorlds())
            {
                bool otherBuilt = IsWorldBuilt(otherWorld);
                List<StationDestination> otherStations = new List<StationDestination>();
                if (otherBuilt)
                {
                    otherStations.AddRange(
                        BuildStationListForWorld(otherWorld, kahdorZones));
                }
                Vector3 myPos = Vector3.zero;
                GameManager gameManager = GameManager.Instance;
                if (gameManager != null && gameManager.PlayerVehicle != null)
                {
                    myPos = gameManager.PlayerVehicle.transform.position;
                }
                otherStations.Sort(delegate (StationDestination a, StationDestination b)
                {
                    float da = (a.Position - myPos).sqrMagnitude;
                    float db = (b.Position - myPos).sqrMagnitude;
                    return da.CompareTo(db);
                });
                for (int i = 0; i < otherStations.Count; i++)
                {
                    StationDestination station = otherStations[i];
                    string name = station.Name;
                    if (station.IsMineExit && station.World != GameManager.CurrentWorld)
                    {
                        // Two "Mine Exit — Surface" rows would be
                        // identical in the picker — the other world's
                        // carries its world suffix (the arrival
                        // matches by IsMineExit, not by name).
                        name = MineExitDestinationName + " — " + station.World.ToString();
                    }
                    list.Add(new AutopilotDestination
                    {
                        Name = name,
                        Position = station.Position,
                        IsJumpgate = false,
                        IsInterWorldGate = false,
                        Kind = station.Kind,
                        World = station.World,
                        IsMineExit = station.IsMineExit
                    });
                }
                // Return-gate row for this other world: always
                // offered (the cross-world teleport leaves the
                // zone by definition) — whether or not the world
                // is built yet. The gate positions are pure
                // arithmetic (ReturnGatePositionFor /
                // InterWorldGatePositionForPair need no built
                // world), and BeginJump builds the destination
                // world on demand — so the drive reaches every
                // space gate from the start, not just after the
                // first visit (2026-12-07, build #204, Jesse:
                // the Khador Drive must reach every space gate).
                // The STATION rows above stay behind the built
                // check — they read live GarageZones.
                if (otherWorld == WorldId.VoidBoss)
                {
                    // Build #416: Khador-only system — station
                    // row always offered (8 cells, build #508), no gate row.
                    list.Add(new AutopilotDestination
                    {
                        Name = "Void Boss Station — 8 Energy Cells",
                        Position = StationMaterials.StationDockPositionFor(WorldId.VoidBoss),
                        IsJumpgate = false,
                        IsInterWorldGate = false,
                        Kind = StationKind.Space,
                        World = WorldId.VoidBoss,
                        IsMineExit = false
                    });
                }
                else if (otherWorld == WorldId.BlackHole)
                {
                    // Build #516: no station/planet/return gate
                    // — Khador row is the space area itself.
                    list.Add(new AutopilotDestination
                    {
                        Name = "The Black Hole — Space",
                        Position = BlackHoleArea.ArrivalPosition,
                        IsJumpgate = false,
                        IsInterWorldGate = false,
                        Kind = StationKind.Space,
                        World = WorldId.BlackHole,
                        IsMineExit = false
                    });
                }
                else
                {
                    AddKahdorJumpgateRow(list, otherWorld, true);
                }
                // The inter-world gate itself, other world's
                // end: arrive 40 m short of it, facing it
                // (see KahdorJump.TeleportToDestination) — the
                // ring on the pair from the current world.
                if (!WorldData.IsGof2World(otherWorld))
                // Build #403: Khador reaches the ONE system
                // jumpgate of a gate planet; no pair-ring rows.
                if (JumpGateSystem.IsSystemGateWorld(otherWorld))
                list.Add(new AutopilotDestination
                {
                    Name = GalaxyTravel.SystemFor(otherWorld) + " Jumpgate",
                    Position = JumpGateSystem.SystemGatePositionFor(otherWorld),
                    IsJumpgate = false,
                    IsInterWorldGate = true,
                    InterWorldDestination = otherWorld,
                    Kind = StationKind.Space,
                    World = otherWorld,
                    IsMineExit = false
                });
            }
            // 2026-12-04 (build #90, Jesse: Kahdor must reach
            // the Terran homeworld AND the Vossk homeworld, both
            // ways): both homeworlds as destinations — the
            // galaxy map's trip endpoints, reached here by
            // Kahdor instead (the spawn pad: Dusthaven's pad in
            // Terran, the same pad mirrored in Vossk). Kahdor
            // only — DEST never lists them (DEST stays
            // current-world per the shared-list rule). Both rows
            // always show, from either world: BeginJump builds
            // Vossk on demand, so the Vossk row works before
            // the first trip. The same-world row keeps DEST's
            // zone rule (hidden underground, like a ground
            // station — BeginJump would refuse it there); the
            // cross-world row is never filtered (the teleport
            // leaves the zone).
            // 2026-12-07 (build #241 — Jesse): same Terran-only
            // meaning as the DEST filter — the flag is world-blind
            // and sticky, so a stuck flag on Mars/Void/Vossk would
            // hide this world's own homeworld row (AddHomeworldRow
            // skips the current world when underground). There is
            // no mine outside Terran, so the flag only counts there.
            bool underground = MineGateway.IsUnderground && GameManager.CurrentWorld == WorldId.Terran;
            AddHomeworldRow(list, WorldId.Terran, underground);
            AddHomeworldRow(list, WorldId.Vossk, underground);
            // 2026-12-05 (build #145 — Void homeworld): the Void
            // homeworld row, always shown like the Vossk row —
            // BeginJump builds Void on demand (BuildVoidThenJump),
            // so the row works before the first trip.
            AddHomeworldRow(list, WorldId.Void, underground);
            // 2026-12-06 (build #186 — Martian Prime): the Mars
            // homeworld row, always shown like the Void row —
            // BeginJump builds Mars on demand (BuildMarsThenJump),
            // so the row works before the first trip.
            AddHomeworldRow(list, WorldId.Mars, underground);
            // 2026-12-08 (build #257 — three new worlds): the
            // Nivelian / Midorian / Pirate homeworld rows, always
            // shown like the Mars row — BeginJump builds each on
            // demand (BuildNivelianThenJump / BuildMidorianThenJump
            // / BuildPirateThenJump), so the rows work before the
            // first trip. Khador is NOT re-grouped by system — it
            // keeps listing worlds / gates / stations directly.
            AddHomeworldRow(list, WorldId.Nivelian, underground);
            AddHomeworldRow(list, WorldId.Midorian, underground);
            AddHomeworldRow(list, WorldId.Pirate, underground);
            // 2026-12-08 (build #260 — seven new worlds): the
            // Octopod / Grey / Bobolian / Ceti / Leonid /
            // Occular / Old Ones homeworld rows, always shown
            // like the Pirate row — BeginJump builds each on
            // demand (BuildOctopodThenJump / BuildGreyThenJump /
            // BuildBobolianThenJump / BuildCetiThenJump /
            // BuildLeonidThenJump / BuildOccularThenJump /
            // BuildOldOnesThenJump), so the rows work before the
            // first trip. Khador is NOT re-grouped by system —
            // it keeps listing worlds / gates / stations directly.
            AddHomeworldRow(list, WorldId.Octopod, underground);
            AddHomeworldRow(list, WorldId.Grey, underground);
            AddHomeworldRow(list, WorldId.Bobolian, underground);
            AddHomeworldRow(list, WorldId.Ceti, underground);
            AddHomeworldRow(list, WorldId.Leonid, underground);
            AddHomeworldRow(list, WorldId.Occular, underground);
            AddHomeworldRow(list, WorldId.OldOnes, underground);
            // 2026-12-08 (build #264 — Kaamo World): the Kaamo
            // homeworld row, always shown like the Old Ones row
            // — BeginJump builds it on demand
            // (BuildKaamoThenJump), so the row works before the
            // first trip. Khador is NOT re-grouped by system —
            // it keeps listing worlds / gates / stations directly.
            AddHomeworldRow(list, WorldId.Kaamo, underground);
            // 2026-12-08 (build #266 — Water World): the Water
            // homeworld row, always shown like the Kaamo row —
            // BeginJump builds it on demand
            // (BuildWaterThenJump), so the row works before the
            // first trip. Khador is NOT re-grouped by system —
            // it keeps listing worlds / gates / stations directly.
            AddHomeworldRow(list, WorldId.Water, underground);
            // 2026-12-09 (build #307 — four copy worlds): the
            // Vossk2 / Nivelian2 / Midorian2 / Pirate2
            // homeworld rows, always shown like the Water row —
            // BeginJump builds each on demand
            // (BuildVossk2ThenJump / BuildNivelian2ThenJump /
            // BuildMidorian2ThenJump / BuildPirate2ThenJump), so
            // the rows work before the first trip. Khador is NOT
            // re-grouped by system — it keeps listing worlds /
            // gates / stations directly.
            AddHomeworldRow(list, WorldId.Vossk2, underground);
            AddHomeworldRow(list, WorldId.Nivelian2, underground);
            AddHomeworldRow(list, WorldId.Midorian2, underground);
            AddHomeworldRow(list, WorldId.Pirate2, underground);
            // 2026-12-12 (build #377 — Sol planet worlds): the
            // seven planets' homeworld rows, always shown like
            // the Pirate2 row — BeginJump builds each on demand
            // (BuildMercuryThenJump / BuildVenusThenJump /
            // BuildJupiterThenJump / BuildSaturnThenJump /
            // BuildUranusThenJump / BuildNeptuneThenJump /
            // BuildPlutoThenJump), so the rows work before the
            // first trip. The #375 Sol-planet rows are gone:
            // the planets are homeworlds now, reached by these
            // rows (and their station / gate rows above).
            AddHomeworldRow(list, WorldId.Mercury, underground);
            AddHomeworldRow(list, WorldId.Venus, underground);
            AddHomeworldRow(list, WorldId.Jupiter, underground);
            AddHomeworldRow(list, WorldId.Saturn, underground);
            AddHomeworldRow(list, WorldId.Uranus, underground);
            AddHomeworldRow(list, WorldId.Neptune, underground);
            AddHomeworldRow(list, WorldId.Pluto, underground);
            // 2026-12-13 (build #383): Earth row (separate
            // from Eden Prime/Terran) — BeginJump builds it
            // on demand (BuildEarthThenJump).
            AddHomeworldRow(list, WorldId.Earth, underground);
            // 2026-12-15 (build #390 / v382 — Dune system): the
            // 24 Dune planets' homeworld rows, always shown
            // like Earth — BeginJump builds each on demand
            // (BuildDuneThenJump), so the rows work before the
            // first trip.
            for (int i = 0; i < DuneData.Planets.Length; i++)
            {
                AddHomeworldRow(list, DuneData.Planets[i].World, underground);
            }
            // 2026-12-18 (build #402 — GoF2 systems): the 134
            // GoF2 planets' homeworld rows, same on-demand
            // build (BuildDuneThenJump via the generic guard).
            for (int i = 0; i < Gof2Data.Planets.Length; i++)
            {
                AddHomeworldRow(list, Gof2Data.Planets[i].World, underground);
            }
            // 2026-12-18 (build #403 — Neox Sector): the 25
            // Neox worlds' homeworld rows, same on-demand
            // build (BuildDuneThenJump via the generic guard).
            for (int i = 0; i < NeoxData.Planets.Length; i++)
            {
                AddHomeworldRow(list, NeoxData.Planets[i].World, underground);
            }
            for (int i = 0; i < ExtraData.Planets.Length; i++)
            {
                AddHomeworldRow(list, ExtraData.Planets[i].World, underground);
            }
            // v616 (Jesse 2026-12-29 — travel audit): Stranger
            // Things / Tortuga / Eden Prime homeworld rows were
            // missing, so Khador could not reach their spawn
            // pads before the worlds were built (only gate
            // rows, arriving in unbuilt space). Void Boss /
            // Black Hole keep their special rows above.
            AddHomeworldRow(list, WorldId.StrangerThings, underground);
            AddHomeworldRow(list, WorldId.Gof1Tortuga, underground);
            AddHomeworldRow(list, WorldId.Gof1EdenPrime, underground);
            return list;
        }

        /// <summary>
        /// 2026-12-05 (build #145 — Void homeworld): the worlds
        /// other than the current one, in galaxy-map
        /// (Homeworlds) order. Kahdor iterates these for its
        /// cross-world rows.
        /// </summary>
        private static List<WorldId> OtherWorlds()
        {
            List<WorldId> others = new List<WorldId>();
            for (int i = 0; i < GalaxyTravel.Homeworlds.Length; i++)
            {
                WorldId world = GalaxyTravel.Homeworlds[i].Id;
                if (world != GameManager.CurrentWorld)
                {
                    others.Add(world);
                }
            }
            return others;
        }

        /// <summary>
        /// 2026-12-05 (build #145 — Void homeworld): has this
        /// world been built? Terran always exists; Vossk/Void
        /// report their coordinators (the Void shell reports
        /// built with nothing built until #146-#149 land — see
        /// VoidWorld.cs — so the flag alone never proves the
        /// zones exist; the station rows still read live
        /// GarageZones, which is what keeps unbuilt worlds
        /// out of the pickers).
        /// </summary>
        private static bool IsWorldBuilt(WorldId world)
        {
            if (world == WorldId.Terran || world == WorldId.VoidBoss
                || world == WorldId.BlackHole)
            {
                return true;
            }
            if (world == WorldId.Vossk)
            {
                return VosskWorld.IsBuilt;
            }
            if (world == WorldId.Mars)
            {
                return MarsWorld.IsBuilt;
            }
            // 2026-12-08 (build #257 — three new worlds): the
            // Nivelian / Midorian / Pirate coordinators report
            // their own built flags, like Vossk / Mars above.
            // (The fall-through below used to answer Void for
            // every other world — the new worlds must NOT fall
            // through to it, or Kahdor would list an unbuilt
            // world's stations as built.)
            if (world == WorldId.Nivelian)
            {
                return NivelianWorld.IsBuilt;
            }
            if (world == WorldId.Midorian)
            {
                return MidorianWorld.IsBuilt;
            }
            if (world == WorldId.Pirate)
            {
                return PirateWorld.IsBuilt;
            }
            // 2026-12-08 (build #260 — seven new worlds): the
            // new worlds' coordinators report their own built
            // flags, like Nivelian / Midorian / Pirate above.
            if (world == WorldId.Octopod)
            {
                return OctopodWorld.IsBuilt;
            }
            if (world == WorldId.Grey)
            {
                return GreyWorld.IsBuilt;
            }
            if (world == WorldId.Bobolian)
            {
                return BobolianWorld.IsBuilt;
            }
            if (world == WorldId.Ceti)
            {
                return CetiWorld.IsBuilt;
            }
            if (world == WorldId.Leonid)
            {
                return LeonidWorld.IsBuilt;
            }
            if (world == WorldId.Occular)
            {
                return OccularWorld.IsBuilt;
            }
            if (world == WorldId.OldOnes)
            {
                return OldOnesWorld.IsBuilt;
            }
            // 2026-12-08 (build #264 — Kaamo World): the Kaamo
            // coordinator reports its own built flag, like Old
            // Ones above.
            if (world == WorldId.Kaamo)
            {
                return KaamoWorld.IsBuilt;
            }
            // 2026-12-08 (build #266 — Water World): the Water
            // coordinator reports its own built flag, like
            // Kaamo above.
            if (world == WorldId.Water)
            {
                return WaterWorld.IsBuilt;
            }
            // 2026-12-09 (build #307 — four copy worlds): the
            // copy coordinators report their own built flags,
            // like Water above.
            if (world == WorldId.Vossk2)
            {
                return Vossk2World.IsBuilt;
            }
            if (world == WorldId.Nivelian2)
            {
                return Nivelian2World.IsBuilt;
            }
            if (world == WorldId.Midorian2)
            {
                return Midorian2World.IsBuilt;
            }
            if (world == WorldId.Pirate2)
            {
                return Pirate2World.IsBuilt;
            }
            // 2026-12-12 (build #377 — Sol planet worlds): the
            // planet coordinators report their own built flags,
            // like the copies above.
            if (world == WorldId.Mercury)
            {
                return MercuryWorld.IsBuilt;
            }
            if (world == WorldId.Venus)
            {
                return VenusWorld.IsBuilt;
            }
            if (world == WorldId.Jupiter)
            {
                return JupiterWorld.IsBuilt;
            }
            if (world == WorldId.Saturn)
            {
                return SaturnWorld.IsBuilt;
            }
            if (world == WorldId.Uranus)
            {
                return UranusWorld.IsBuilt;
            }
            if (world == WorldId.Neptune)
            {
                return NeptuneWorld.IsBuilt;
            }
            if (world == WorldId.Pluto)
            {
                return PlutoWorld.IsBuilt;
            }
            if (world == WorldId.Earth)
            {
                return EarthWorld.IsBuilt; // build #383
            }
            // build #390 (Dune system): Dune planets report
            // their own built flag, never Void's.
            if (WorldData.IsGenericPlanetWorld(world))
            {
                return DuneWorlds.IsBuilt(world);
            }
            return VoidWorld.IsBuilt;
        }

        private static void AddHomeworldRow(List<AutopilotDestination> list, WorldId world, bool underground)
        {
            if (world == GameManager.CurrentWorld && underground)
            {
                return;
            }
            list.Add(new AutopilotDestination
            {
                // 2026-12-12 (build #375 — Jesse): the Sol
                // names in KAHDOR — Earth [Terran Home World]
                // and Mars [Martian Home]; other worlds keep
                // their display names.
                // Build #383: Terran is Eden Prime only;
                // Earth is its own world (DisplayName
                // "Earth" from Homeworlds).
                Name = world == WorldId.Mars
                    ? "Mars [Martian Home]"
                    : GalaxyTravel.DisplayName(world),
                Position = GalaxyTravel.SpawnPadFor(world),
                IsJumpgate = false,
                IsInterWorldGate = false,
                Kind = StationKind.Ground,
                World = world,
                IsMineExit = false
            });
        }

        /// <summary>
        /// 2026-12-11 (build #347): insert one row into a
        /// nearest-first list at its distance position —
        /// before the first row farther from the player, else
        /// appended. Used for the current world's jump-gate
        /// row in both pickers so the local gate sorts among
        /// the nearby towns (beside the Sky Station it sits
        /// above) instead of trailing the whole list. No
        /// other row moves.
        /// </summary>
        private static void InsertDestinationByDistance(
            List<AutopilotDestination> list, AutopilotDestination row, Vector3 myPos)
        {
            float rowDistance = Vector3.Distance(row.Position, myPos);
            for (int i = 0; i < list.Count; i++)
            {
                if (Vector3.Distance(list[i].Position, myPos) > rowDistance)
                {
                    list.Insert(i, row);
                    return;
                }
            }
            list.Add(row);
        }

        private static void AddKahdorJumpgateRow(List<AutopilotDestination> list, WorldId world, bool include)
        {
            if (!include)
            {
                return;
            }
            list.Add(new AutopilotDestination
            {
                // 2026-12-11 (build #345 — Jesse: Kahdor copy
                // locations still need renaming): the other
                // world's return-gate row carries its display
                // name ("Jumpgate — Vossk Home World"), not
                // the internal WorldId ("Jumpgate — Vossk2").
                // DisplayName is the same name the homeworld
                // row above already uses.
                // Build #347: this helper now serves only the
                // OTHER worlds' return-gate rows (the current
                // world's row is built in GetKahdorDestinations
                // above, ground gate included), so the display
                // name suffix is unconditional — identical
                // output to v337 for every row it still makes.
                Name = JumpgateDestinationName + " — " + GalaxyTravel.DisplayName(world),
                Position = JumpGateSystem.ReturnGatePositionFor(world),
                IsJumpgate = true,
                IsInterWorldGate = false,
                Kind = StationKind.Space,
                World = world,
                IsMineExit = false
            });
        }

        /// <summary>
        /// Picker selection: engages the autopilot to the picked
        /// destination through the SAME code path AUTO uses
        /// (EngageStation / the gate leg) — there is no second
        /// autopilot. The destination is matched by POSITION, not
        /// by name, so two zones that ever shared a display name
        /// could never send the player to the wrong pad. No live
        /// player vehicle (dead / not spawned) = no-op.
        /// </summary>
        public void EngageDestination(AutopilotDestination destination)
        {
            if (controller == null || controller.Health <= 0f)
            {
                // 2026-12-01: never fail silently — a DEST tap with
                // no live vehicle says so instead of doing nothing.
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("NO VEHICLE", 1.5f);
                }
                return;
            }
            // Build #391 / v383: planet-beneath row — straight
            // down, sky loads, no gate/portal.
            if (destination.IsHomePlanet)
            {
                if (!SpaceEnvironment.BeginHomeDescent(null, null)
                    && HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(
                        "Descent unavailable — fly in space first", 2f);
                }
                return;
            }
            // Build #428 (Jesse): neighboring planet row —
            // straight at its disc, its space loads, no
            // gate/portal/cells (lock + USE flight).
            if (destination.IsNeighborPlanet)
            {
                if (!SpaceEnvironment.BeginNeighborTravel(
                        destination.NeighborWorld)
                    && HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(
                        "Planet travel unavailable — fly in space first", 2f);
                }
                return;
            }
            if (destination.IsJumpgate)
            {
                EngageJumpgate();
                return;
            }
            if (destination.IsInterWorldGate)
            {
                EngageInterWorldGate(destination);
                return;
            }
            // 2026-12-04 (build #90, Jesse): the Crash Drive
            // gate row — not a station (no garage, no pad), so
            // the position match below would never find it; it
            // engages by flag, before that match.
            if (destination.IsStuntGate)
            {
                EngageStuntGate();
                return;
            }
            // 2026-12-02 (build 32): a mission row engages the
            // mission by id — never by position, so a mission
            // point that happens to sit on a station pad still
            // goes to the mission, not the station.
            if (destination.IsMission)
            {
                EngageMissionById(destination.MissionId);
                return;
            }
            List<StationDestination> stations = BuildStationList();
            for (int i = 0; i < stations.Count; i++)
            {
                if (stations[i].Position == destination.Position)
                {
                    EngageStation(stations[i]);
                    return;
                }
            }
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("DESTINATION NOT FOUND", 1.5f);
            }
        }

        /// <summary>
        /// 2026-12-02 (build 30, Jesse): mission-board tap-to-travel —
        /// engage the autopilot to a town's garage through the SAME
        /// EngageStation path DEST / AUTO use (mode-aware routing, so
        /// land → Oil Rig flies the water crossing and land → Sky
        /// Station climbs). Matches by Town, not position, against
        /// the live station list, current world only. The Dusthaven
        /// placeholder (space dock / moon station carry Town =
        /// Dusthaven) is disambiguated by distance to TownPos: the
        /// real town garage sits at TownPos, the placeholders are
        /// ~8 km away. No station in this world (cross-world
        /// mission) = a toast telling the player to use the jump
        /// gate or Kahdor, not a silent no-op. Garage open = the
        /// same "Close the hangar first" guard EngageStation has —
        /// callers close the hangar before calling this.
        /// </summary>
        public bool EngageTown(TownId town)
        {
            if (controller == null || controller.Health <= 0f)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("NO VEHICLE", 1.5f);
                }
                return false;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Close the hangar first", 1.5f);
                }
                return false;
            }
            List<StationDestination> stations = BuildStationList();
            StationDestination best = null;
            float bestDist = float.MaxValue;
            Vector3 townPos = WorldData.TownPos(town);
            for (int i = 0; i < stations.Count; i++)
            {
                if (stations[i].Town != town)
                {
                    continue;
                }
                float d = Vector3.Distance(stations[i].Position, townPos);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = stations[i];
                }
            }
            if (best == null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(MissionText.TownName(town)
                        + " is in the other homeworld — use the jump gate or Kahdor.", 3f);
                }
                return false;
            }
            return EngageStation(best);
        }

        // 2026-12-02 (build 32): autopilot arrive radius for a
        // mission point — 10 m, inside the 15 m scan circle, so
        // arriving at a scan point starts the scan at once.
        private const float MissionArriveRadius = 10f;

        /// <summary>
        /// 2026-12-02 (build 32, Jesse): the DEST picker's
        /// mission rows — every active mission in THIS world,
        /// nearest first, after the station rows. Cross-world
        /// missions are not listed (DEST is current-world only,
        /// like the stations); underground none are listed (no
        /// mission target is reachable from the mine — the
        /// return portal comes first). In space the rows are
        /// listed — EngagePoint routes through the return gate.
        /// </summary>
        /// <summary>Build #528 (v520, Jesse): live Vex
        /// position for the DEST battle row — he flies constant
        /// fly-by passes, so the static mission point is stale
        /// the moment he appears. False before he spawns / after
        /// he dies; callers fall back to the mission point.</summary>
        private static bool TryGetLiveVexPosition(out Vector3 position)
        {
            List<NpcAI> live = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < live.Count; i++)
            {
                if (live[i] != null && live[i].IsVex)
                {
                    position = live[i].transform.position;
                    return true;
                }
            }
            position = Vector3.zero;
            return false;
        }

        public static List<AutopilotDestination> GetMissionDestinations()
        {
            List<AutopilotDestination> list = new List<AutopilotDestination>();
            MissionManager manager = MissionManager.Instance;
            // 2026-12-07 (build #241 — Jesse): mission rows are
            // hidden in the mine — but only the Terran mine. The
            // flag is world-blind and sticky, so a stuck flag on
            // Mars/Void/Vossk would empty the mission picker even
            // though there is no mine there.
            if (manager == null
                || (MineGateway.IsUnderground && GameManager.CurrentWorld == WorldId.Terran))
            {
                return list;
            }
            Vector3 myPos = Vector3.zero;
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null && gameManager.PlayerVehicle != null)
            {
                myPos = gameManager.PlayerVehicle.transform.position;
            }
            for (int i = 0; i < manager.ActiveMissions.Count; i++)
            {
                MissionInstance mission = manager.ActiveMissions[i];
                if (mission == null)
                {
                    continue;
                }
                Vector3 target = mission.TargetPosition();
                // Build #528 (v520, Jesse): in the Battle of
                // Vex the DEST button always offers travel to
                // Vex himself — live position, named VEX, and
                // listed even from another world (EngageMission
                // opens the Explore Galaxy travel prompt there,
                // the normal channels). Other missions keep the
                // current-world-only rule.
                bool isVexBattle = mission.isStory
                    && mission.storyStep == 7;
                if (isVexBattle)
                {
                    Vector3 vexPos;
                    if (TryGetLiveVexPosition(out vexPos))
                    {
                        target = vexPos;
                    }
                }
                else if (WorldData.WorldForX(target.x) != GameManager.CurrentWorld)
                {
                    continue;
                }
                list.Add(new AutopilotDestination
                {
                    Name = isVexBattle
                        ? "VEX — travel to Vex (Battle of Vex)"
                        : mission.title,
                    Position = target,
                    IsJumpgate = false,
                    IsInterWorldGate = false,
                    Kind = StationKind.Ground,
                    World = WorldData.WorldForX(target.x),
                    IsMineExit = false,
                    IsMission = true,
                    MissionId = mission.id
                });
            }
            list.Sort(delegate (AutopilotDestination a, AutopilotDestination b)
            {
                // Build #528: the VEX battle row sorts first
                // among mission rows, whatever the distance.
                bool aVex = a.MissionId == "story_7";
                bool bVex = b.MissionId == "story_7";
                if (aVex != bVex)
                {
                    return aVex ? -1 : 1;
                }
                float da = Vector3.Distance(a.Position, myPos);
                float db = Vector3.Distance(b.Position, myPos);
                return da.CompareTo(db);
            });
            return list;
        }

        /// <summary>
        /// 2026-12-02 (build 32): engage the autopilot to a
        /// mission's target. Delivery goes to its town through
        /// EngageTown (the build-30 path, cross-world toast
        /// included); Scan / Bounty — and a Delivery whose
        /// second phase is live — go to the point through
        /// EngagePoint. False (with a toast) when the mission is
        /// not active any more or the point refuses — the board
        /// / tracker / DEST callers never have to pre-check.
        /// </summary>
        public bool EngageMission(MissionInstance mission)
        {
            if (mission == null)
            {
                return false;
            }
            MissionManager manager = MissionManager.Instance;
            if (manager == null || manager.FindActiveMission(mission.id) == null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Mission no longer active", 2f);
                }
                return false;
            }
            // Build #528 (v520, Jesse): DEST travel to Vex
            // during the Battle of Vex. Same world: autopilot
            // to his LIVE position at tap time (he is mid
            // fly-by, not at the static spawn point), labelled
            // VEX. Another world: open Explore Galaxy at his
            // world with the normal travel prompt (normal
            // space / jump gates / Khador Drive), same
            // channels as the mission-board MAP button.
            if (mission.isStory && mission.storyStep == 7)
            {
                Vector3 vexTarget = mission.TargetPosition();
                Vector3 livePos;
                if (TryGetLiveVexPosition(out livePos))
                {
                    vexTarget = livePos;
                }
                if (WorldData.WorldForX(vexTarget.x)
                    != GameManager.CurrentWorld)
                {
                    if (MobileControls.Instance != null
                        && MobileControls.Instance.OpenGalaxyMapAtMission(
                            WorldData.WorldForX(vexTarget.x)))
                    {
                        return true;
                    }
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage(
                            "Vex is in the other homeworld — use the jump gate or Kahdor.", 3f);
                    }
                    return false;
                }
                return EngagePoint(vexTarget, "VEX");
            }
            if (StoryCampaign.IsCampaignMission(mission))
            {
                WorldId missionWorld = mission.progress < 2
                    ? StoryCampaign.LegWorld(mission.storyStep,
                        mission.progress)
                    : StoryCampaign.DestinationWorld(mission.storyStep);
                if (missionWorld != GameManager.CurrentWorld)
                {
                    if (MobileControls.Instance != null
                        && MobileControls.Instance.OpenGalaxyMapAtMission(
                            missionWorld))
                    {
                        return true;
                    }
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage(mission.title
                            + " - travel to "
                            + GalaxyTravel.DisplayName(missionWorld)
                            + " first: Galaxy Map or Khador Drive, then "
                            + "DEST.", 5f);
                    }
                    return false;
                }
                return EngagePoint(mission.TargetPosition(),
                    mission.title);
            }
            bool secondPhase = mission.hasSecondPhase && mission.secondPhaseActive;
            if (mission.type == MissionType.Delivery && !secondPhase)
            {
                return EngageTown(mission.to);
            }
            string label = secondPhase ? mission.secondPhaseLabel : mission.title;
            return EngagePoint(mission.TargetPosition(), label);
        }

        private void EngageMissionById(string missionId)
        {
            MissionManager manager = MissionManager.Instance;
            MissionInstance mission = manager != null
                ? manager.FindActiveMission(missionId) : null;
            if (mission == null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Mission no longer active", 2f);
                }
                return;
            }
            EngageMission(mission);
        }

        /// <summary>
        /// 2026-12-02 (build 32, Jesse — mission travel): engage
        /// the autopilot to an arbitrary point (a mission target)
        /// through the SAME waypoint path DEST / AUTO use — a
        /// synthetic StationDestination feeds BuildWaypoints, so
        /// the route is mode-aware like a station route: a ground
        /// point drives when the trip starts on land, otherwise
        /// flies 150 m / 14 m over it; an underwater point dives
        /// from a surface point + column, like a water station;
        /// from space the return-gate leg comes first. Arrive
        /// radius 10 m — inside the 15 m scan circle, so arriving
        /// at a scan point starts the scan at once. Not a docking
        /// run (no 2x, no auto-dock). Cross-world, underground
        /// and garage-open refusals toast instead of failing
        /// silently, like EngageStation / EngageTown.
        /// </summary>
        public bool EngagePoint(Vector3 targetPos, string label)
        {
            if (controller == null || controller.Health <= 0f)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("NO VEHICLE", 1.5f);
                }
                return false;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Close the hangar first", 1.5f);
                }
                return false;
            }
            if (WorldData.WorldForX(targetPos.x) != GameManager.CurrentWorld)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(label
                        + " is in the other homeworld — use the jump gate or Kahdor.", 3f);
                }
                return false;
            }
            bool startInSpace = JumpGateSystem.IsInSpace;
            bool startUnderground = MineGateway.IsUnderground;
            if (startUnderground)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Drive through the return portal first", 2.5f);
                }
                return false;
            }
            // Build #391 / v383: a ground/water mission point
            // from space descends straight down first (same
            // rule as EngageStation), then resumes here.
            if (startInSpace
                && TryDescentFirst(
                    delegate { EngagePoint(targetPos, label); },
                    label, targetPos))
            {
                return true;
            }
            // Underwater point (below the surface, off the land
            // rect — the fish grounds, the whale grounds, a deep
            // station pad) routes like a water station; anything
            // else routes like a ground station. Town is a
            // placeholder (the space dock / moon station precedent
            // — BuildWaypoints only reads Position + Kind).
            StationKind kind = targetPos.y < OceanBuilder.WaterY
                && OceanBuilder.IsOutsideLandRect(targetPos)
                ? StationKind.Water : StationKind.Ground;
            StationDestination station = new StationDestination
            {
                Name = label,
                Kind = kind,
                Position = targetPos,
                ArriveRadius = MissionArriveRadius,
                Town = TownId.Dusthaven,
                World = GameManager.CurrentWorld,
                IsMineExit = false
            };
            bool startGrounded = !controller.IsFlying && !controller.IsDiving;
            Vector3[] waypoints = BuildWaypoints(station, startInSpace, controller.IsDiving,
                startGrounded, controller.transform.position);
            int gateIndex = -1;
            bool gateExpectSpace = true;
            if (kind != StationKind.Space && startInSpace)
            {
                gateIndex = 0;
                gateExpectSpace = false;
            }
            controller.EngageAutopilot(waypoints, station.ArriveRadius,
                gateIndex, gateExpectSpace, false);
            if (!controller.IsAutopilotActive)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("AUTOPILOT UNAVAILABLE", 1.5f);
                }
                return false;
            }
            SetStationLock(label, targetPos);
            return true;
        }

        /// <summary>
        /// 2026-12-02 (build 32, Jesse): AUTO goes to the tracked
        /// mission first — one rule, in the code and the report:
        /// an AUTO tap with NO autopilot running and a tracked
        /// mission engages that mission's target. Any other AUTO
        /// tap runs the station cycle exactly as before — so a
        /// second tap while en route to the mission finds no
        /// station by that name and switches the autopilot off
        /// (the cycle-past-the-end behaviour), and a tap
        /// mid-station-trip cycles stations. Station AUTO is
        /// never silently replaced; the mission only wins the
        /// first tap from rest.
        /// </summary>
        private bool TryEngageTrackedMission()
        {
            if (controller == null)
            {
                return false;
            }
            MissionManager manager = MissionManager.Instance;
            if (manager == null || manager.TrackedMission == null)
            {
                return false;
            }
            if (controller.IsAutopilotActive)
            {
                return false;
            }
            return EngageMission(manager.TrackedMission);
        }

        /// <summary>2026-12-02 (build 35, Jesse — DRIVE button):
        /// the AUTO tap's engage step as a callable — tracked
        /// mission first from rest, else the station cycle,
        /// exactly as an AUTO tap would do it. DRIVE calls this
        /// once the vehicle is grounded, so the trip engages from
        /// the ground and drives (build #24 mode rule) instead
        /// of flying.</summary>
        public void AutoTap()
        {
            if (!TryEngageTrackedMission())
            {
                CycleStationLock();
            }
        }

        /// <summary>2026-12-02 (build 35, Jesse — DRIVE button):
        /// the off switch — disengage the autopilot and clear the
        /// lock, the same as cycling AUTO past the last station
        /// (ClearStationLock(true) toasts AUTOPILOT OFF).</summary>
        public void CancelAutopilot()
        {
            ClearStationLock(true);
        }

        /// <summary>
        /// 2026-12-01 (Jesse): DOCK button — dock at a hangar.
        /// Down on the pad inside a garage zone, dock right there
        /// (the zone's own dock: garage opens, welcome-home line,
        /// autosave). Otherwise engage the autopilot to the NEAREST
        /// reachable garage and let the arrival stamp +
        /// IsReadyToDock open it — the same EngageStation path
        /// AUTO / DEST use, so mode-correct routing, the
        /// sky-station arrival gate, the mine-exit route and
        /// underwater behaviour all apply unchanged. DOCK is an
        /// explicit request, so it docks like an autopilot arrival
        /// regardless of the AUTODOCK toggle. Nearest = nearest by
        /// 3D distance (the DEST picker's sort), skipping stations
        /// with no route from here — underground to a surface /
        /// space station, or space to a mine station (EngageStation's
        /// own rules, pre-filtered here so a refused station never
        /// flashes its toast on the way to a reachable one). The
        /// synthetic mine exit is not a garage and is never a DOCK
        /// target. No live player vehicle = a toast, no action.
        /// Build #408 (Jesse, 2026-12-18): in space DOCK takes
        /// the nearest SPACE station in this space area, never
        /// down to the planet — only StationKind.Space rows of
        /// the current world qualify there. Ground / sky dock
        /// is unchanged.
        /// </summary>
        public void DockNearestGarage()
        {
            if (controller == null || controller.Health <= 0f)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("NO VEHICLE", 1.5f);
                }
                return;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Close the hangar first", 1.5f);
                }
                return;
            }
            Vector3 myPos = controller.transform.position;
            bool dockInSpace = JumpGateSystem.IsInSpace;
            // Garages only, nearest-first — the mine exit is a
            // portal, not a hangar. Build #408 (Jesse): in
            // space only this area's space stations qualify —
            // a nearer ground town below must never win and
            // send DOCK down to the planet. BuildStationList
            // is current-world-only, so these are the stations
            // in this space area.
            List<StationDestination> stations = BuildStationList();
            List<StationDestination> garages = new List<StationDestination>();
            for (int i = 0; i < stations.Count; i++)
            {
                if (stations[i].IsMineExit)
                {
                    continue;
                }
                if (dockInSpace
                    && stations[i].Kind != StationKind.Space)
                {
                    continue;
                }
                garages.Add(stations[i]);
            }
            garages.Sort(delegate (StationDestination a, StationDestination b)
            {
                float da = Vector3.Distance(a.Position, myPos);
                float db = Vector3.Distance(b.Position, myPos);
                return da.CompareTo(db);
            });
            if (garages.Count == 0)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(dockInSpace
                        ? "NO SPACE STATION IN THIS AREA"
                        : "NO HANGAR IN REACH", 2f);
                }
                return;
            }
            // In place: the nearest garage's dock radius already
            // contains the vehicle, and it is down on the pad
            // (IsReadyToDock — the same gate ShouldAutoDock uses,
            // so DOCK never opens the garage mid-air under the sky
            // disc). The zone is matched by position, the same way
            // EngageDestination matches a picker row.
            StationDestination nearest = garages[0];
            if (Vector3.Distance(nearest.Position, myPos) <= nearest.ArriveRadius
                && controller.IsReadyToDock)
            {
                GarageZone[] zones = FindObjectsByType<GarageZone>(FindObjectsSortMode.None);
                for (int i = 0; i < zones.Length; i++)
                {
                    if (zones[i] != null && zones[i].transform.position == nearest.Position)
                    {
                        // Build #363: DockNow can refuse (first-time
                        // Kaamo dock lock shows its own message) —
                        // only toast DOCKED when it actually docked.
                        if (zones[i].DockNow() && HUD.IsCreated)
                        {
                            HUD.Instance.ShowMessage("DOCKED — " + nearest.Name, 2f);
                        }
                        return;
                    }
                }
                // No zone at that position (should not happen —
                // the list is built from the zones): fall through
                // to the travel path below, which re-engages the
                // same pad.
            }
            // Otherwise: nearest reachable garage. Reachability is
            // EngageStation's own refusal rules, checked here first
            // (see the doc comment above).
            bool startUnderground = MineGateway.IsUnderground;
            bool startInSpace = dockInSpace;
            for (int i = 0; i < garages.Count; i++)
            {
                StationDestination station = garages[i];
                if (startUnderground && station.Kind != StationKind.Mine)
                {
                    continue;
                }
                if (startInSpace && station.Kind == StationKind.Mine)
                {
                    continue;
                }
                if (EngageStation(station))
                {
                    // 2026-12-26 (Jesse): docking voices the
                    // minute DOCK is pressed, while the
                    // route flies/drives in -- not when
                    // the hangar opens on arrival. The
                    // destination zone is matched by
                    // position, as in the in-place branch
                    // above; Dock() skips its replay.
                    GarageZone[] dockZones =
                        FindObjectsByType<GarageZone>(
                            FindObjectsSortMode.None);
                    for (int z = 0; z < dockZones.Length; z++)
                    {
                        if (dockZones[z] != null
                            && dockZones[z].transform.position
                                == station.Position)
                        {
                            dockZones[z]
                                .PlayDockingVoicesAtDockButton();
                            break;
                        }
                    }
                    return;
                }
            }
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("NO HANGAR IN REACH", 2f);
            }
        }

        /// <summary>
        /// The jump gate as an autopilot destination: fly to the
        /// gate that leaves the current zone and through it. The
        /// gate leg (gateIndex 0) advances only when the jump flips
        /// the space flag, exactly like the space-station route's
        /// gate leg — flying through the ring fires the jump, and
        /// arrival disengages on the other side. The lock HUD reads
        /// "TARGET — Jumpgate N m" while it flies.
        /// </summary>
        private void EngageJumpgate()
        {
            if (controller == null)
            {
                return;
            }
            // 2026-12-01: the garage has the player — see
            // EngageStation. Defensive only (the buttons are hidden
            // while it is open).
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Close the hangar first", 1.5f);
                }
                return;
            }
            // 2026-11-30 mine: no route through rock — the jump
            // gate is 800 m above the mine. Drive through the
            // return portal first (same rule as EngageStation's
            // underground guard: without it the autopilot would
            // drive along the tunnel floor toward a waypoint it
            // can never reach).
            if (MineGateway.IsUnderground)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Drive through the return portal first", 2.5f);
                }
                return;
            }
            bool startInSpace = JumpGateSystem.IsInSpace;
            // Build #406 (Jesse video: return gate not
            // working): the Return Jumpgate row flies to the
            // return RING and through it. The #391 diversion
            // into the straight-down descent made the row do
            // something else entirely (and nothing at all
            // when a descent was already wedged); the planet-
            // below row is the descent choice, this row is
            // the gate. Deliberate entry clears arrival grace.
            JumpGateSystem.ClearGateArrivalGraceForDeliberateEntry();
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
            // gate of THIS world's space — Terran return (-1300,
            // 250, 370) / ground (0, 300, 0), Vossk return (19250,
            // 250, 370) / ground (20000, 300, 0).
            // 2026-12-07 (build #251): the return gates moved by
            // Δ = (−9550, +550) with the space layer.
            WorldId world = GameManager.CurrentWorld;
            Vector3 gatePos = startInSpace
                ? JumpGateSystem.ReturnGatePositionFor(world)
                : JumpGateSystem.GroundGatePositionFor(world);
            controller.EngageAutopilot(
                new Vector3[] { gatePos }, 5f, 0, !startInSpace);
            if (!controller.IsAutopilotActive)
            {
                // 2026-12-01: never fail silently — see
                // EngageStation.
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("AUTOPILOT UNAVAILABLE", 1.5f);
                }
                return;
            }
            // Build #347: the lock reads the row's label
            // ("Jumpgate — Eden Prime"), not the bare word.
            SetStationLock((startInSpace
                    ? "Return Jumpgate — " : SpaceGateDestinationName + " — ")
                + GalaxyTravel.DisplayName(world), gatePos);
        }

        /// <summary>
        /// 2026-12-02 (galaxy map, build 20 — inter-world gate):
        /// the DEST row's autopilot to this world's end of the
        /// inter-world link. Same shape as EngageJumpgate (garage
        /// + underground guards, one waypoint at the ring, lock
        /// on the row name) but NO gate leg — the ring itself is
        /// the destination, and flying through it fires the jump
        /// directly (the trigger calls RequestInterWorldJump).
        /// In space the only route is the in-space one (the
        /// guards are defensive there); on Mars / Vossk /
        /// Nivelian / Midorian / Pirate land (builds #229 / #254
        /// / #257) the route runs the ground-gate leg first, like
        /// a Space station from land — see the land branch
        /// below. The lock HUD reads "TARGET — Vossk Gate N m"
        /// while it flies.
        /// 2026-12-05 (build #145 — Void homeworld): the row
        /// carries its pair (InterWorldDestination), so this
        /// flies to the right ring — the Vossk west ring for a
        /// Eden Prime Gate row, the east ring for a Void Gate row.
        /// </summary>
        private void EngageInterWorldGate(AutopilotDestination destination)
        {
            if (controller == null)
            {
                return;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Close the hangar first", 1.5f);
                }
                return;
            }
            if (MineGateway.IsUnderground)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Drive through the return portal first", 2.5f);
                }
                return;
            }
            // 2026-12-07 (build #229 — Jesse: "The Mars jump gate
            // should be available with the destination button"):
            // on Mars the gate rows exist on land too, so the
            // refusal below cannot stand there. From land the
            // route is EngageStuntGate's proven shape: a synthetic
            // Space destination at the ring, BuildWaypoints (which
            // prefixes the ground gate from a land start), 6 m
            // past the ring so the 14 m trigger fires mid-route,
            // gateIndex 0 / gateExpectSpace true (the ground-gate
            // leg advances when the space flag flips — same as a
            // Space station from land). Arrive radius 5 m. No
            // teleport — the autopilot flies the whole route.
            // 2026-12-08 (build #254 — Jesse: "The vossk
            // jumpgate should be in the Dest list"): Vossk
            // joins Mars — the same land branch runs there.
            // 2026-12-08 (build #257 — three new worlds):
            // Nivelian / Midorian / Pirate join Mars and Vossk —
            // their gate rows exist on land too (see
            // GetAutopilotDestinations), so the same land branch
            // runs there. The two per-world branches (Mars,
            // Vossk) are merged into one: the bodies were
            // identical except for the placeholder town, and
            // BuildWaypoints only reads Position + Kind (the town
            // is the world's first ground town — the Dusthaven
            // placeholder). 2026-12-08 (build #295): Terran and
            // Void no longer keep the refusal below — the Galaxy
            // Map gate trip engages the ring from land there too
            // (see the #295 note on the branch condition); a
            // land tap there is a real trip now, not a stale row.
            // 2026-12-08 (build #266 — Water World): Water joins
            // Mars / Vossk / Nivelian / Midorian / Pirate — its
            // gate rows exist at the surface / underwater too
            // (see GetAutopilotDestinations), so the same land
            // branch runs there: waypoints via the surface ground
            // gate (local (0, 300, 0)), like the Mars / Vossk-land
            // branches. The placeholder town is Water's first
            // underwater town (WaterAbyss) — BuildWaypoints only
            // reads Position + Kind, so the town is a placeholder
            // like Dusthaven above; a diving start routes from
            // the dive, a surface / flying start from the air.
            // 2026-12-08 (build #295 — Jesse: Galaxy Map travel
            // modes): the land branch now runs in ALL 16 worlds.
            // The gate trip (StartGateTrip) builds its ring row
            // directly instead of reading the DEST list — and the
            // list only has land gate rows for the six worlds
            // above — so without this the trip would refuse with
            // "Reach space first" from land in Terran, Void and
            // the seven #260 worlds, Kaamo and Water's neighbours
            // (the ten worlds below). The route is the same
            // proven shape (ground-gate leg + ring, drive-through
            // past it); only the placeholder town varies, and
            // BuildWaypoints only reads Position + Kind, so the
            // town is cosmetic. DEST is unchanged: its list
            // still has no land gate rows in those ten worlds,
            // so no DEST tap can reach this branch from land
            // there — the only new caller is the gate trip.
            // The "Reach space first" refusal below stays as a
            // defensive net (unreachable today — every world is
            // in the branch now — but a 17th world added without
            // a placeholder would refuse instead of routing on
            // a wrong town).
            JumpGateSystem.ClearGateArrivalGraceForDeliberateEntry();
            if (!JumpGateSystem.IsInSpace)
            {
                WorldId landWorld = GameManager.CurrentWorld;
                // Build #406: the system-gate row carries
                // InterWorldDestination == current world; the
                // pair helpers turned that into the pair-A ring
                // named e.g. "Earth Gate" — wrong name, and the
                // lock distance read across world offsets.
                bool landSystemGate = destination.InterWorldDestination
                    == landWorld
                    && JumpGateSystem.IsSystemGateWorld(landWorld);
                Vector3 landGatePos = landSystemGate
                    ? JumpGateSystem.SystemGatePositionFor(landWorld)
                    : JumpGateSystem.InterWorldGatePositionForPair(
                        landWorld, destination.InterWorldDestination);
                string landName = landSystemGate
                    ? "System Jumpgate — "
                        + GalaxyTravel.SystemFor(landWorld)
                    : InterWorldGateDestinationNameForPair(
                        landWorld, destination.InterWorldDestination);
                TownId landPlaceholder = WorldData.IsGenericPlanetWorld(landWorld)
                    ? WorldData.FirstTownFor(landWorld)
                    : landWorld == WorldId.Vossk
                    ? TownId.VosskDusthaven
                    : landWorld == WorldId.Mars
                    ? TownId.MarsDusthaven
                    : landWorld == WorldId.Nivelian
                    ? TownId.NivelianNehebru
                    : landWorld == WorldId.Midorian
                    ? TownId.MidorianVarHastra
                    : landWorld == WorldId.Water
                    ? TownId.WaterAbyss
                    : landWorld == WorldId.Terran
                    ? TownId.Dusthaven
                    : landWorld == WorldId.Void
                    ? TownId.VoidDusthaven
                    : landWorld == WorldId.Octopod
                    ? TownId.OctopodJinetali
                    : landWorld == WorldId.Grey
                    ? TownId.GreyTorus
                    : landWorld == WorldId.Bobolian
                    ? TownId.BobolianZoboon
                    : landWorld == WorldId.Ceti
                    ? TownId.CetiKoiss
                    : landWorld == WorldId.Leonid
                    ? TownId.LeonidLion
                    : landWorld == WorldId.Occular
                    ? TownId.OccularOcula
                    : landWorld == WorldId.OldOnes
                    ? TownId.OldOnesCitadel
                    : landWorld == WorldId.Kaamo
                    ? TownId.KaamoJackpot
                    : landWorld == WorldId.Mercury
                    ? TownId.MercuryCaloris
                    : landWorld == WorldId.Venus
                    ? TownId.VenusAphrodite
                    : landWorld == WorldId.Jupiter
                    ? TownId.JupiterIo
                    : landWorld == WorldId.Saturn
                    ? TownId.SaturnTitan
                    : landWorld == WorldId.Uranus
                    ? TownId.UranusTitania
                    : landWorld == WorldId.Neptune
                    ? TownId.NeptuneTriton
                    : landWorld == WorldId.Pluto
                    ? TownId.PlutoCharon
                    : landWorld == WorldId.Earth
                    ? TownId.EarthDusthaven
                    : TownId.PirateJackSparrow;
                StationDestination gate = new StationDestination
                {
                    Name = landName,
                    Position = landGatePos,
                    Kind = StationKind.Space,
                    Town = landPlaceholder,
                    ArriveRadius = 5f
                };
                bool startGrounded = !controller.IsFlying && !controller.IsDiving;
                Vector3[] waypoints = BuildWaypoints(gate, false, controller.IsDiving,
                    startGrounded, controller.transform.position);
                waypoints = AppendMineExitDriveThrough(waypoints, controller.transform.position);
                controller.EngageAutopilot(waypoints, 5f, 0, true);
                if (!controller.IsAutopilotActive)
                {
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage("AUTOPILOT UNAVAILABLE", 1.5f);
                    }
                    return;
                }
                SetStationLock(landName, waypoints[waypoints.Length - 1]);
                return;
            }
            if (!JumpGateSystem.IsInSpace)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Reach space first", 1.5f);
                }
                return;
            }
            WorldId world = GameManager.CurrentWorld;
            bool systemGate = destination.InterWorldDestination == world
                && JumpGateSystem.IsSystemGateWorld(world);
            Vector3 gatePos = systemGate
                ? JumpGateSystem.SystemGatePositionFor(world)
                : JumpGateSystem.InterWorldGatePositionForPair(world, destination.InterWorldDestination);
            string name = systemGate
                ? "System Jumpgate — " + GalaxyTravel.SystemFor(world)
                : InterWorldGateDestinationNameForPair(world, destination.InterWorldDestination);
            controller.EngageAutopilot(
                new Vector3[] { gatePos }, 5f, -1, false);
            if (!controller.IsAutopilotActive)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("AUTOPILOT UNAVAILABLE", 1.5f);
                }
                return;
            }
            SetStationLock(name, gatePos);
        }

        /// <summary>
        /// 2026-12-04 (build #90, Jesse): the Crash Drive gate
        /// as an autopilot destination — the DEST / KAHDOR row
        /// "Stunt Area". Same shape as EngagePoint (a
        /// synthetic Ground station at the gate feeds
        /// BuildWaypoints, so the route is mode-aware like a
        /// station route: a grounded start on land drives
        /// straight to the ring; a flying start flies 150 m /
        /// 14 m over it and descends through the ring; from
        /// space the return-gate leg comes first — gateIndex 0
        /// / gateExpectSpace false, exactly like a ground
        /// station from space). Not a docking run (no 2x, no
        /// auto-dock — the gate is a ring, not a hangar). The
        /// route ends 6 m PAST the ring (AppendMineExitDrive-
        /// Through — the mine exit's proven pattern): the
        /// autopilot steers through the ring instead of
        /// arriving short of it, and the trigger fires
        /// mid-route. Arrive radius 5 m — the smallest the
        /// controller allows — so the autopilot can only
        /// disengage 1 m past the ring, after the trigger has
        /// fired: at 10 m it would disengage 4 m short of the
        /// ring, one metre inside the foot trigger's edge — a
        /// race between the trigger and the disengage. Note the
        /// flying start descends diagonally to the drive-
        /// through point (the gate waypoint is skipped at 40 m)
        /// — the air trigger (11 m sphere at the ring centre)
        /// is what catches that descent, not the foot sphere.
        /// Guards: garage open, underground ("Drive through
        /// the return portal first" — no route from the mine),
        /// and Terran-only (a stale row in Vossk — the stunt
        /// area is Terran-only). The lock HUD reads "TARGET —
        /// Stunt Area N m".
        /// </summary>
        private void EngageStuntGate()
        {
            if (controller == null)
            {
                return;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Close the hangar first", 1.5f);
                }
                return;
            }
            if (MineGateway.IsUnderground)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Drive through the return portal first", 2.5f);
                }
                return;
            }
            if (GameManager.CurrentWorld != WorldId.Terran)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Stunt Area is in the Terran homeworld", 2f);
                }
                return;
            }
            // Build #391 / v383: from space, descend straight
            // down first, then fly the stunt route in the sky.
            if (JumpGateSystem.IsInSpace
                && TryDescentFirst(
                    delegate { EngageStuntGate(); },
                    StuntGateDestinationName,
                    StuntGate.TerranGateGroundPosition))
            {
                return;
            }
            Vector3 gatePos = StuntGate.TerranGateGroundPosition;
            StationDestination gate = new StationDestination
            {
                Name = StuntGateDestinationName,
                Position = gatePos,
                Kind = StationKind.Ground,
                Town = TownId.Dusthaven,
                ArriveRadius = 5f
            };
            bool startInSpace = JumpGateSystem.IsInSpace;
            bool startGrounded = !controller.IsFlying && !controller.IsDiving;
            Vector3[] waypoints = BuildWaypoints(gate, startInSpace, controller.IsDiving,
                startGrounded, controller.transform.position);
            // The route's last waypoint is the ring — extend it
            // 6 m past, so the autopilot passes through the ring
            // instead of arriving short of it (the mine exit's
            // pattern). For a flying start the previous waypoint
            // sits directly above the gate, so the direction
            // falls back to east — the trigger fires at the ring
            // itself either way, so the exit direction does not
            // matter here.
            waypoints = AppendMineExitDriveThrough(waypoints, controller.transform.position);
            int gateIndex = -1;
            bool gateExpectSpace = false;
            if (startInSpace)
            {
                // A ground destination from space: BuildWaypoints
                // prefixed the return-gate leg, which advances
                // when the space flag flips (same as EngageStation).
                gateIndex = 0;
                gateExpectSpace = false;
            }
            controller.EngageAutopilot(waypoints, 5f, gateIndex, gateExpectSpace);
            if (!controller.IsAutopilotActive)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("AUTOPILOT UNAVAILABLE", 1.5f);
                }
                return;
            }
            SetStationLock(StuntGateDestinationName, waypoints[waypoints.Length - 1]);
        }

        /// <summary>
        /// The route for a station. Flying starts fly the old
        /// shapes: ground towns + the rig via a cruise point 150 m
        /// above the pad (clears the 120 m hero towers) then 14 m
        /// over it to descend; the sky station climbs to 15 m over
        /// its 200 m pad then onto it; the water station flies to
        /// the surface at the trench mouth (-150, 5, -710), swims
        /// south at shallow depth to a column waypoint over the pad
        /// (-150, -20, -950), then drops down the shaft to the
        /// -1000 m pad (the dive engages when the vehicle enters
        /// the water over the trench; the vertical drop is the DIVE
        /// button's autopilot form — see VehicleController
        /// UpdateAutopilot). The eight new water stations use the
        /// same shape pad-relative: surface point over their own
        /// pad at y 5, column over their own pad at -20 m — the
        /// south station's trench-mouth route is unchanged.
        /// Already diving, the route goes to a column waypoint over
        /// the pad at the player's current depth (clamped to
        /// -29990..-20 m) and then straight down. The space station
        /// goes via the ground gate, or straight to the dock when
        /// already in space. A ground station picked while in space
        /// is prefixed with the return gate. The final waypoint is
        /// always the station's own garage-zone centre.
        /// 2026-12-01 (Jesse): no default to fly mode — a
        /// GROUNDED start on land drives instead, wherever the
        /// straight line can be driven: a ground town gets just
        /// its pad (the controller drives it on the ground); the
        /// sky station gets the ground point below its disc, then
        /// the pad (the controller takes off for the climb); a
        /// water station gets the beach point nearest its pad, then
        /// the -20 m column (the controller drives in, the water
        /// turns it into a dive, and the column drops it down the
        /// shaft). A water crossing the car cannot drive — start or
        /// destination off the land rect, e.g. the oil rig — keeps
        /// the flying route. Mine stations NEVER reach this method
        /// — EngageStation routes them (BuildMineEntranceRoute on
        /// the surface, BuildMineRoute underground), because
        /// neither the Ground nor the Water shape can reach 500 m
        /// down through rock.
        /// </summary>
        // 2026-12-02 (build #38 — Jesse: autopilot cannot dock at
        // the Oil Rig from underneath): how far out from under a
        // low deck the escape leg flies before the normal approach.
        // 80 m — past the 60 m rig approach disc. The sim
        // (build38/rig_underdeck_sim.py) docks 84/84 across 4 ships
        // x 21 starts with 80 m (60 m left 2 slow-ship corner
        // timeouts; 100/120 m docked too but take longer).
        private const float RigDeckEscapeDistance = 80f;

        /// <summary>
        /// 2026-12-02 (build #38 — Jesse: autopilot cannot dock at
        /// the Oil Rig from underneath): the escape leg out from
        /// under a low deck. The route used to climb straight from
        /// under the rig deck to the 150 m cruise point — and the
        /// climb zigzag left slow ships (turn radius top / turn /
        /// 1.5 = 34-37 m, wider than the 40 m deck) orbiting the
        /// final leg at brake-creep speed, where the 25 m arrive
        /// sphere caught them off-deck and ToggleFly landed them
        /// on the -30,000 m seabed (37 plunges of 84 sim runs), or
        /// orbiting the 8 m floor forever (4 timeouts). The escape
        /// flies level out from under the deck first — 80 m from
        /// the pad centre, away from the start (east if the start
        /// is at the centre, where the direction is undefined) —
        /// then the normal approach runs from open air, like a
        /// high approach. Never a climb through the deck, never a
        /// teleport, never a sideways snap. The trigger is the
        /// destination pad being a low deck (the rig deck at 6 m;
        /// the 200 m sky disc is a Sky station, never a Ground
        /// one) with the start 2D over that deck and below it —
        /// ground towns, the bridge (never a destination pad) and
        /// starts already on or above the deck never see it. The
        /// escape height is the start height, or just above the
        /// water for a diver (the escape leg sits above the water
        /// and the next leg stays in the air, so AutopilotWantsAir
        /// surfaces it). Position-routed through TryDeckHeight, so
        /// the Terran and Vossk rigs share the rule.
        /// </summary>
        private static bool TryRigDeckEscape(StationDestination station, Vector3 startPos, out Vector3 escape)
        {
            escape = Vector3.zero;
            if (!OceanBuilder.TryDeckHeight(station.Position.x, station.Position.z, out float padDeckY)
                || Mathf.Abs(padDeckY - station.Position.y) > 0.5f
                || padDeckY > 10f)
            {
                return false;
            }
            if (!OceanBuilder.TryDeckHeight(startPos.x, startPos.z, out float startDeckY)
                || Mathf.Abs(startDeckY - padDeckY) > 0.5f
                || startPos.y >= padDeckY)
            {
                return false;
            }
            Vector2 away = new Vector2(
                startPos.x - station.Position.x, startPos.z - station.Position.z);
            if (away.sqrMagnitude < 1f)
            {
                away = Vector2.right;
            }
            away.Normalize();
            escape = new Vector3(
                station.Position.x + away.x * RigDeckEscapeDistance,
                Mathf.Max(startPos.y, OceanBuilder.WaterY + 2f),
                station.Position.z + away.y * RigDeckEscapeDistance);
            return true;
        }

        /// <summary>
        /// 2026-12-05 (build #151 — Void homeworld): does the
        /// straight ground line from <paramref name="start"/> to
        /// <paramref name="dest"/> cross the Void lava? The ground
        /// route drives the straight line between two land points
        /// (the land rect is convex for water, so no water crossing
        /// is possible in Terran/Vossk) — but the Void lava sea
        /// bites into the land rect, so a town-to-town line can
        /// cross lava and the autopilot would drive the player
        /// into it and burn for ~30 s (the #146 flag). Sampled
        /// every 100 m at the lava surface through
        /// LavaDamage.IsInLava (the #146 definition — outside the
        /// land rect, inside the lava rect, seabed below the
        /// surface); the world gate inside IsInLava makes this
        /// false everywhere but Void, so Terran/Vossk routes are
        /// byte-identical. One call per engagement, at most ~140
        /// samples on the longest land diagonal.
        /// </summary>
        private static bool GroundRouteCrossesLava(Vector3 start, Vector3 dest)
        {
            float dx = dest.x - start.x;
            float dz = dest.z - start.z;
            float length = Mathf.Sqrt(dx * dx + dz * dz);
            int steps = Mathf.CeilToInt(length / 100f);
            if (steps < 1)
            {
                steps = 1;
            }
            for (int i = 1; i < steps; i++)
            {
                float t = (float)i / steps;
                Vector3 sample = new Vector3(
                    start.x + dx * t, OceanBuilder.WaterY, start.z + dz * t);
                if (LavaDamage.IsInLava(sample))
                {
                    return true;
                }
            }
            return false;
        }

        private static Vector3[] BuildWaypoints(StationDestination station, bool startInSpace, bool startDiving, bool startGrounded, Vector3 startPos)
        {
            List<Vector3> points = new List<Vector3>();
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
            // gate legs use THIS station's world's gates — the
            // Terran return gate (-1300, 250, 370) or the Vossk one
            // (18700, 250, 370), the Terran ground gate (0, 300, 0)
            // or the Vossk one (20000, 300, 0). The list is
            // world-filtered, so the station's world is the
            // player's world; read it from the station's position
            // (the list, not CurrentWorld, is the source of truth
            // here — EngageStation routes a listed station).
            WorldId stationWorld = WorldData.WorldForX(station.Position.x);
            if (station.Kind != StationKind.Space && startInSpace)
            {
                points.Add(JumpGateSystem.ReturnGatePositionFor(stationWorld));
            }
            // 2026-12-01: a grounded start drives when the trip
            // starts on the land rect. For a ground destination
            // the destination must sit on it too — the straight
            // line between two land points never leaves it (the
            // rect is convex), so no water crossing is possible.
            // A water destination is in the ocean by definition:
            // the drive leg ends at the nearest beach, and the
            // dive takes over from there.
            bool startOnLand = !OceanBuilder.IsOutsideLandRect(startPos);
            bool driveRoute = startGrounded && startOnLand;
            switch (station.Kind)
            {
                case StationKind.Ground:
                    // 2026-12-05 (build #151 — Void homeworld): a
                    // Void ground line can cross the lava sea (see
                    // GroundRouteCrossesLava) — then the route flies
                    // like the oil rig's instead of driving the
                    // player into the lava.
                    if (driveRoute && !OceanBuilder.IsOutsideLandRect(station.Position)
                        && !GroundRouteCrossesLava(startPos, station.Position))
                    {
                        // Just the pad — the controller drives it
                        // on the ground (added as the final
                        // waypoint below). The oil rig fails the
                        // land test (z -850, off the rect) and
                        // keeps the flying route: its straight line
                        // crosses water the car cannot drive.
                    }
                    else
                    {
                        // 2026-12-02 (build #38 — Jesse: autopilot
                        // cannot dock at the Oil Rig from
                        // underneath): out from under a low deck
                        // first, then the normal approach (see
                        // TryRigDeckEscape).
                        if (TryRigDeckEscape(station, startPos, out Vector3 escape))
                        {
                            points.Add(escape);
                        }
                        points.Add(station.Position + new Vector3(0f, 150f, 0f));
                        points.Add(station.Position + new Vector3(0f, 14f, 0f));
                    }
                    break;
                case StationKind.Sky:
                    // 2026-12-05 (build #151 — Void homeworld):
                    // the drive leg to the ground point below the
                    // disc can cross the lava too (same rule as the
                    // Ground case above) — then the route flies to
                    // the pad instead.
                    float skyGroundY = TerrainGenerator.SampleHeight(
                        station.Position.x, station.Position.z);
                    Vector3 skyGroundPoint = new Vector3(station.Position.x, skyGroundY, station.Position.z);
                    if (driveRoute && !GroundRouteCrossesLava(startPos, skyGroundPoint))
                    {
                        // The ground point below the disc — drive
                        // there, then the pad itself (final
                        // waypoint) makes the controller take off
                        // for the climb.
                        points.Add(skyGroundPoint);
                    }
                    else
                    {
                        points.Add(station.Position + new Vector3(0f, 15f, 0f));
                    }
                    break;
                case StationKind.Water:
                    // 2026-11-30 (Jesse): DIVE button, autopilot
                    // form — the route puts a column waypoint over
                    // the pad first, then the pad itself: from the
                    // column the autopilot drops straight down the
                    // shaft (see VehicleController UpdateAutopilot)
                    // instead of yo-yoing at the 30° pitch cap. From
                    // the surface the column is at -20 m; already
                    // diving, it is at the player's current depth
                    // (clamped to -29990..-20 m).
                    //
                    // 2026-11-30 (Jesse: ocean stations on all
                    // sides): the route is pad-relative — the
                    // surface point sits over the pad at y 5 and the
                    // column over the pad at -20 m (or the diver's
                    // current depth when already diving). The
                    // ORIGINAL WaterStation keeps its trench-mouth
                    // route byte-identical: surface at (-150, 5,
                    // -710), column at (-150, -20, -950).
                    bool isSouthWaterStation =
                        station.Position.x == WorldData.WaterStationPos.x
                        && station.Position.z == WorldData.WaterStationPos.z;
                    if (!startDiving)
                    {
                        if (driveRoute)
                        {
                            // 2026-12-01: the beach point nearest
                            // the pad (the pad clamped to the land
                            // rect) — drive there, then into the
                            // water, where the dive takes over to
                            // the column below. The south station's
                            // beach point is (-150, -700), at the
                            // trench mouth.
                            // 2026-12-02 (galaxy map, build 18):
                            // the clamp is the STATION's world's
                            // land rect — the Terran clamp would put
                            // a Vossk beach point at x 3000, 17 km
                            // from the Vossk pad (the z range is
                            // shared between the worlds).
                            float shoreX = Mathf.Clamp(station.Position.x,
                                WorldData.LandMinXFor(stationWorld), WorldData.LandMaxXFor(stationWorld));
                            float shoreZ = Mathf.Clamp(station.Position.z,
                                WorldData.LandMinZ, WorldData.LandMaxZ);
                            float shoreY = TerrainGenerator.SampleHeight(shoreX, shoreZ);
                            points.Add(new Vector3(shoreX, shoreY, shoreZ));
                            if (isSouthWaterStation)
                            {
                                points.Add(new Vector3(-150f, -20f, -950f));
                            }
                            else
                            {
                                points.Add(new Vector3(station.Position.x, -20f, station.Position.z));
                            }
                        }
                        else if (isSouthWaterStation)
                        {
                            points.Add(new Vector3(-150f, 5f, -710f));
                            points.Add(new Vector3(-150f, -20f, -950f));
                        }
                        else
                        {
                            points.Add(new Vector3(station.Position.x, 5f, station.Position.z));
                            points.Add(new Vector3(station.Position.x, -20f, station.Position.z));
                        }
                    }
                    else
                    {
                        float columnY = Mathf.Clamp(startPos.y, -29990f, -20f);
                        points.Add(new Vector3(station.Position.x, columnY, station.Position.z));
                    }
                    break;
                default: // Space
                    if (!startInSpace)
                    {
                        points.Add(JumpGateSystem.GroundGatePositionFor(stationWorld));
                    }
                    break;
            }
            points.Add(station.Position);
            return points.ToArray();
        }

        /// <summary>
        /// 2026-11-30 mine: the surface leg of a mine trip — the
        /// ground route's shape over the shaft mouth (40, 0): a
        /// cruise point 150 m over it (clears the 120 m hero
        /// towers, same as the towns), 14 m over it, then the mouth
        /// itself at ground level. The final waypoint IS the mouth:
        /// flying into it trips the gateway and the resume poll
        /// continues underground; arriving just short of it
        /// disengages with a toast (see ClearStationLock).
        /// 2026-12-01 (Jesse): no default to fly mode — a grounded
        /// start drives straight to the mouth (it is on land), and
        /// driving into the shaft trips the gateway the same way.
        /// </summary>
        private static Vector3[] BuildMineEntranceRoute(bool startGrounded)
        {
            Vector3 mouth = MineEntrancePosition();
            if (startGrounded)
            {
                return new Vector3[] { mouth };
            }
            return new Vector3[]
            {
                mouth + new Vector3(0f, 150f, 0f),
                mouth + new Vector3(0f, 14f, 0f),
                mouth,
            };
        }

        // Tunnel-grid lines (project contract — the same five
        // lines the world worker builds; keep in sync with the
        // tunnel grid, not with any one station).
        // Build #475 (Jesse): full-map mine grid — 15 N-S
        // lines x 9 E-W lines (keep in sync with
        // UndergroundMine.LinesX/LinesZ).
        private static readonly float[] MineTunnelLinesX = new float[]
        {
            -2625f, -2250f, -1875f, -1500f, -1125f, -750f,
            -375f, 0f, 375f, 750f, 1125f, 1500f, 1875f,
            2250f, 2625f,
        };
        private static readonly float[] MineTunnelLinesZ = new float[]
        {
            -375f, 0f, 375f, 750f, 1125f, 1500f, 1875f,
            2250f, 2625f,
        };
        private static readonly float[] MineTunnelLines = MineTunnelLinesX;

        /// <summary>
        /// 2026-11-30 mine: the underground leg — a Manhattan route
        /// along the tunnel grid from the player's position to a
        /// mine station, as waypoints at floor level (-500 m). The
        /// route runs junction to junction (BFS over the 5x5 grid),
        /// so the vehicle never cuts across rock, and the E-W edge
        /// between (0, 0) and (375, 0) is removed from the graph:
        /// the return portal stands on it at (14, -500, 0), and
        /// driving that edge would bounce the player back to the
        /// surface mid-route. The first leg drives along the
        /// player's current tunnel to the nearest junction — with
        /// the same portal rule: on the z = 0 tunnel east of the
        /// portal, the junction to the west is (375, 0), not
        /// (0, 0), because driving west to (0, 0) would cross the
        /// portal frame. Returns just the station itself when
        /// already standing on it.
        /// </summary>
        private static Vector3[] BuildMineRoute(Vector3 from, Vector3 to)
        {
            float floorY = MineGateway.UndergroundFloorY;
            List<Vector3> points = new List<Vector3>();
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
            // tunnel grid is world-LOCAL — the same five lines in
            // each mine, offset +20,000 m X in Vossk. Work in local
            // coords (subtract this world's offset from from/to),
            // run the grid unchanged, then add the offset back to
            // every waypoint. Without this, a Vossk from.x ≈ 20000
            // would snap to the Terran line 750 and the route would
            // drive across the Terran mine 20 km away. The portal
            // rule below then reads local x against the Terran
            // portal x (14) in both worlds, which is correct in
            // local coords.
            float offsetX = WorldData.WorldOffsetFor(WorldData.WorldForX(from.x));
            Vector3 localFrom = from - new Vector3(offsetX, 0f, 0f);
            Vector3 localTo = to - new Vector3(offsetX, 0f, 0f);
            from = localFrom;
            to = localTo;
            // Nearest junction, reached along the player's current
            // tunnel: the nearer line wins (N-S tunnel when |dx| is
            // smaller, E-W tunnel otherwise).
            int lineX = NearestMineLineIndex(from.x, MineTunnelLinesX);
            int lineZ = NearestMineLineIndex(from.z, MineTunnelLinesZ);
            bool onNorthSouth = Mathf.Abs(from.x - MineTunnelLinesX[lineX])
                <= Mathf.Abs(from.z - MineTunnelLinesZ[lineZ]);
            int startI;
            int startJ;
            if (onNorthSouth)
            {
                startI = lineX;
                startJ = NearestMineLineIndex(from.z, MineTunnelLinesZ);
            }
            else
            {
                startI = NearestMineLineIndex(from.x, MineTunnelLinesX);
                startJ = lineZ;
            }
            // Portal rule (see the method doc): on the z = 0
            // tunnel, east of the portal, the nearest junction
            // (0, 0) is not reachable without crossing the portal
            // frame — drive east to (375, 0) instead.
            if (!onNorthSouth && startJ == 1 && startI == 7
                && from.x > MineGateway.ReturnGatewayPosition.x)
            {
                startI = 8;
            }
            int targetI = NearestMineLineIndex(to.x, MineTunnelLinesX);
            int targetJ = NearestMineLineIndex(to.z, MineTunnelLinesZ);
            // BFS over the junction grid, minus the portal edge.
            int cols = MineTunnelLinesX.Length;
            int rows = MineTunnelLinesZ.Length;
            int start = startJ * cols + startI;
            int goal = targetJ * cols + targetI;
            int[] prev = new int[cols * rows];
            for (int i = 0; i < prev.Length; i++)
            {
                prev[i] = -1;
            }
            Queue<int> queue = new Queue<int>();
            prev[start] = start;
            queue.Enqueue(start);
            int[] di = new int[] { 1, -1, 0, 0 };
            int[] dj = new int[] { 0, 0, 1, -1 };
            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                if (cur == goal)
                {
                    break;
                }
                int ci = cur % cols;
                int cj = cur / cols;
                for (int d = 0; d < 4; d++)
                {
                    int ni = ci + di[d];
                    int nj = cj + dj[d];
                    if (ni < 0 || ni >= cols || nj < 0 || nj >= rows)
                    {
                        continue;
                    }
                    int next = nj * cols + ni;
                    if (prev[next] >= 0)
                    {
                        continue;
                    }
                    // Portal edge: the E-W edge between (0, 0)
                    // [i=2, j=2] and (375, 0) [i=3, j=2] is the
                    // way home, not a through-route.
                    if (cj == 1 && nj == 1
                        && ((ci == 7 && ni == 8) || (ci == 8 && ni == 7)))
                    {
                        continue;
                    }
                    prev[next] = cur;
                    queue.Enqueue(next);
                }
            }
            if (prev[goal] < 0)
            {
                // No grid path (cannot happen — the grid minus one
                // edge is still connected): fall back to the
                // station itself rather than stranding the player.
                points.Add(new Vector3(to.x, floorY, to.z));
                return OffsetMineRoute(points, offsetX);
            }
            List<int> path = new List<int>();
            int node = goal;
            while (node != start)
            {
                path.Add(node);
                node = prev[node];
            }
            path.Add(start);
            path.Reverse();
            for (int k = 0; k < path.Count; k++)
            {
                int pi = path[k] % cols;
                int pj = path[k] / cols;
                Vector3 wp = new Vector3(MineTunnelLinesX[pi], floorY, MineTunnelLinesZ[pj]);
                // The start junction is skipped when the vehicle is
                // already standing on it; duplicates never repeat.
                if (k == 0 && Vector3.Distance(from, wp) < 5f)
                {
                    continue;
                }
                if (points.Count > 0 && points[points.Count - 1] == wp)
                {
                    continue;
                }
                points.Add(wp);
            }
            // Final waypoint: the station pad itself (a junction
            // station, so this usually duplicates the last junction
            // — keep it: it is the garage-zone centre the arrival
            // radius is measured from, and the duplicate check above
            // drops it when identical).
            Vector3 target = new Vector3(to.x, floorY, to.z);
            if (points.Count == 0 || points[points.Count - 1] != target)
            {
                points.Add(target);
            }
            return OffsetMineRoute(points, offsetX);
        }

        /// <summary>
        /// 2026-12-02 (galaxy map, build 18): BuildMineRoute works
        /// in world-local coords — this adds the world's X offset
        /// back to every waypoint, so a Vossk route drives the
        /// Vossk tunnels. Terran offset is 0 (no-op there).
        /// </summary>
        private static Vector3[] OffsetMineRoute(List<Vector3> points, float offsetX)
        {
            if (offsetX == 0f)
            {
                return points.ToArray();
            }
            Vector3[] world = new Vector3[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                world[i] = points[i] + new Vector3(offsetX, 0f, 0f);
            }
            return world;
        }

        private static int NearestMineLineIndex(float v, float[] lines)
        {
            int best = 0;
            float bestDist = Mathf.Abs(v - lines[0]);
            for (int i = 1; i < lines.Length; i++)
            {
                float d = Mathf.Abs(v - lines[i]);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>
        /// The controller owns the autopilot state; if it dropped
        /// (player input, arrival, FLY tap) the station lock goes
        /// with it, so the HUD and marker never show a dead lock.
        /// </summary>
        private void SyncStationLock()
        {
            if (HasStationLock
                && (controller == null || !controller.IsAutopilotActive))
            {
                ClearStationLock(false);
            }
        }

        /// <summary>
        /// 2026-12-02 (Jesse): Kahdor jump — drop the station
        /// lock (HUD distance gauge + green marker + autopilot)
        /// without a toast, so a teleport does not leave the HUD
        /// pointing at the abandoned destination. The Kahdor jump
        /// toasts its own arrival. One public wrapper over the
        /// private clear; the mine-resume handling inside stays
        /// untouched.
        /// </summary>
        public void ClearLock()
        {
            ClearStationLock(false);
        }

        private void ClearStationLock(bool toast)
        {
            if (controller != null && controller.IsAutopilotActive)
            {
                controller.DisengageAutopilot();
            }
            bool hadLock = HasStationLock;
            HasStationLock = false;
            StationTargetName = null;
            stationCycleIndex = -1;
            // 2026-11-30 mine: a cleared lock ends a pending mine
            // trip — EXCEPT the gateway teleport, which drops the
            // autopilot (and so the lock, via SyncStationLock) the
            // moment the player arrives underground: there the trip
            // is not over, it is halfway, and the resume poll picks
            // it up. The teleport clears the lock while
            // IsUnderground is already true; every other clear
            // (cycle-off, manual takeover, arrival short of the
            // mouth, death) happens on the surface, where the trip
            // is genuinely over. If the vehicle is sitting at the
            // mouth when the trip ends there, say which way to go.
            if (mineResumeArmed && !MineGateway.IsUnderground)
            {
                bool nearMouth = controller != null
                    && Vector3.Distance(controller.transform.position,
                        MineEntrancePosition()) <= 40f;
                pendingMineStation = null;
                mineResumeArmed = false;
                if (nearMouth && HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Drive through the gateway — the mine is below", 3f);
                }
            }
            if (toast && hadLock && HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("AUTOPILOT OFF", 1.5f);
            }
        }

        /// <summary>
        /// The surface mine mouth as a 3D point (ground level at
        /// the shaft entrance), for the near-mouth check above and
        /// the HUD marker substitution. TerrainGenerator, not a
        /// constant: the mouth sits on sampled desert terrain.
        /// 2026-12-02 (galaxy map, build 18 — Vossk copy): the
        /// mouth is the CURRENT world's — (40, ground) in Terran,
        /// (20040, ground) in Vossk. The list is world-filtered,
        /// so a mine trip is always to this world's mouth.
        /// </summary>
        private static Vector3 MineEntrancePosition()
        {
            Vector2 mouthXZ = MineGateway.SurfaceEntranceXZFor(GameManager.CurrentWorld);
            float groundY = TerrainGenerator.SampleHeight(mouthXZ.x, mouthXZ.y);
            return new Vector3(mouthXZ.x, groundY, mouthXZ.y);
        }

        /// <summary>
        /// 2026-11-30 mine: the second half of the surface -> mine
        /// route. The flight to the mouth trips the gateway, whose
        /// teleport disengages the autopilot (and clears the lock
        /// via SyncStationLock, which deliberately leaves this flag
        /// alone while underground). The next frame this poll sees
        /// the player underground with a pending mine station and
        /// re-engages the tunnel leg — so AUTO to a mine station is
        /// one trip: fly to the mouth, down the shaft, drive the
        /// tunnels to the pad. Runs at most once per arming (the
        /// flag is consumed here); a manual disengage on the
        /// surface clears the flag in ClearStationLock instead, so
        /// abandoning AUTO never resumes it later.
        /// </summary>
        private void ResumeMineAutopilot()
        {
            if (!mineResumeArmed || pendingMineStation == null || controller == null)
            {
                return;
            }
            if (!MineGateway.IsUnderground || controller.IsAutopilotActive)
            {
                return;
            }
            StationDestination station = pendingMineStation;
            pendingMineStation = null;
            mineResumeArmed = false;
            EngageStation(station);
        }

        // ---------- Galaxy map travel (build 19) ----------

        /// <summary>Cross-world trip phases. Leg1 flies to the
        /// destination world's space (ground gate + corridor, or
        /// the corridor from space); Leg2 flies from that space to
        /// the destination world's Dusthaven pad (the existing
        /// return-gate + ground route). None = no trip.</summary>
        private enum GalaxyPhase { None, Leg1, Leg2 }

        // 2026-12-08 (build #295 — Jesse: Galaxy Map travel
        // modes): the armed galaxy trip's mode. NormalSpace is
        // the corridor flight (StartGalaxyTrip); Gates is the
        // gate-network trip (StartGateTrip) — same armed flag,
        // target and phase as the corridor trip, so the two modes
        // share one trip slot and ResumeGalaxyTrip chains both;
        // the mode only decides how Leg 1 engages and which
        // arrival the log records. None = no trip.
        private enum GalaxyTripMode { None, NormalSpace, Gates }

        // 2026-12-19 (Jesse, build #417): Galaxy Map sub
        // destination for every planet — where the trip ends:
        // on the planet ground (old arrival), flying in its
        // sky, in its space area, or docked at its space
        // station. Set by the Galaxy Map prompt overloads;
        // plain Begin calls keep PlanetGround.
        public enum GalaxySubDestination
        {
            PlanetGround, PlanetSky, SpaceArea, SpaceStation
        }

        private GalaxySubDestination galaxySubDestination =
            GalaxySubDestination.PlanetGround;

        private bool galaxyTripArmed;
        private WorldId galaxyTripTarget;
        private GalaxyPhase galaxyTripPhase = GalaxyPhase.None;
        private GalaxyTripMode galaxyTripMode = GalaxyTripMode.None;

        // Build #430 (Jesse 2026-12-19): Galaxy Map jumpgate
        // route — fly directly to the nearest jump gate, then
        // the gate prompt shows which choice to take next,
        // hop by hop, until the destination system. The step
        // records what the current leg is expected to achieve;
        // ResumeGalaxyTrip only advances when the observed
        // world/zone matches that expectation, so taking over
        // mid-leg or cancelling the prompt cancels the route
        // instead of fighting the player.
        private enum GateRouteStep
        {
            None, ToSpace, ToGatePlanet, ToGate,
            AwaitingChoice, Corridor
        }

        private GateRouteStep gateRouteStep = GateRouteStep.None;
        private WorldId gateRouteExpectedWorld;
        private int gateRouteFromSystem = -1;

        /// <summary>
        /// 2026-12-08 (build #257): the world an armed galaxy
        /// trip is flying to, if one is armed — the Galaxy Map
        /// reads this to draw the yellow route line to the
        /// destination's system (GoF2-style). Null when no trip
        /// is armed (or no player system exists yet).
        /// </summary>
        public static WorldId? ActiveGalaxyTripTarget
        {
            get
            {
                TargetLockSystem system = Instance;
                if (system == null || !system.galaxyTripArmed)
                {
                    return null;
                }
                return system.galaxyTripTarget;
            }
        }

        /// <summary>Build #496 (piece 4): true while the armed
        /// Galaxy Map jumpgate route is flying its planet-
        /// approach leg to this system's gate planet.
        /// SpaceEnvironment.UpdatePlanetApproach cancels an
        /// approach when a galaxy trip is armed (a superseding
        /// trip owns the ship) — but the gate route arms its
        /// own trip before starting that leg, so without this
        /// exemption the approach cancelled itself on its
        /// first frame, leaving the autopilot flying at the
        /// neighbour disc forever: every gate trip starting
        /// on a non-gate planet wedged before its first hop.
        /// Only the route's own expected gate planet is
        /// exempt; any other approach still cancels.</summary>
        public static bool IsGateRouteApproachTo(WorldId world)
        {
            TargetLockSystem system = Instance;
            return system != null
                && system.galaxyTripArmed
                && system.galaxyTripMode == GalaxyTripMode.Gates
                && system.galaxyTripPhase == GalaxyPhase.Leg1
                && system.gateRouteStep == GateRouteStep.ToGatePlanet
                && system.gateRouteExpectedWorld == world;
        }

        /// <summary>
        /// 2026-12-02 (Jesse): galaxy map travel — fly to
        /// another homeworld, through space, not a teleport. From
        /// the ground: ground gate → space → corridor → destination
        /// space → return gate → ground → Dusthaven pad. From
        /// space: the corridor leg only. The trip is two autopilot
        /// engagements chained by the ResumeGalaxyTrip poll (the
        /// autopilot supports one gate leg per engagement, so the
        /// outbound gate and the destination return gate are
        /// separate legs). The map row tap closes the map first
        /// (MobileControls), then calls this. The Vossk world
        /// builds lazily on first travel, behind the loading
        /// screen — the trip starts once it exists.
        /// </summary>
        /// <summary>
        /// 2026-12-08 (build #295 — Jesse: Galaxy Map travel
        /// modes): the guards shared by all three travel modes
        /// (normal space, gates, Khador) — the BeginGalaxyTravel
        /// guards, factored out so the three modes can never
        /// drift apart. No vehicle / dead, garage open,
        /// underground, same world, already travelling to that
        /// world (either trip mode — one shared trip slot, so a
        /// gate trip to the same world refuses like a second
        /// corridor trip would). Shows the same toasts
        /// BeginGalaxyTravel always did. True = clear to travel.
        /// The lazy world build is NOT here — each Begin method
        /// builds its own way (the corridor trip's per-world
        /// coroutines, the shared BuildWorldThenTrip below).
        /// </summary>
        private bool GalaxyTripGuardsPass(WorldId target)
        {
            if (controller == null || controller.Health <= 0f)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("NO VEHICLE", 1.5f);
                }
                return false;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Close the hangar first", 1.5f);
                }
                return false;
            }
            // 2026-11-30 mine: no route through rock — same
            // guard as EngageStation's underground rule.
            if (MineGateway.IsUnderground)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Drive through the return portal first", 2.5f);
                }
                return false;
            }
            // Build #417: same world passes — sub destination
            // is a local trip (ground/sky/space/station).
            if (galaxyTripArmed && galaxyTripTarget == target
                && target != GameManager.CurrentWorld)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Already travelling to the "
                        + GalaxyTravel.DisplayName(target), 2f);
                }
                return false;
            }
            return true;
        }

        // v550 (Jesse, 2026-12-25): route preview for the
        // Galaxy Map travel confirmation — whenever the user
        // travels planet-to-planet / system-to-system WITHOUT
        // the Khador Drive, the route is shown first (systems
        // passed through, jump gates used) and the user
        // confirms before travelling (MobileControls
        // ShowRouteConfirm). Plain-language numbered legs
        // mirroring the trip that will actually fly:
        // normal space = Space Gate up (when not already in
        // space), the StartCorridorLeg corridor straight
        // east/west past every system whose space centre lies
        // between origin and destination, then the arrival;
        // jump gates = the AdvanceGateRoute simulation (entry
        // corridor when this system has no gate, fly to this
        // system's gate planet, PREVIOUS/NEXT SYSTEM hops the
        // shorter way round the chain, NEARBY PLANET or a
        // final normal-space leg when the destination system
        // has no gate). Read-only: no trip state is touched.
        public static string BuildTravelRoutePreview(
            WorldId target, bool useGates,
            GalaxySubDestination sub)
        {
            // Build #516: Black Hole is space-area only.
            if (target == WorldId.BlackHole)
            {
                sub = GalaxySubDestination.SpaceArea;
            }
            WorldId current = GameManager.CurrentWorld;
            bool inSpace = JumpGateSystem.IsInSpace;
            string currentName = GalaxyTravel.DisplayName(current);
            string targetName = GalaxyTravel.DisplayName(target);
            string currentSystem = GalaxyTravel.SystemFor(current);
            string targetSystem = GalaxyTravel.SystemFor(target);
            List<string> legs = new List<string>();
            string summary;
            if (!useGates)
            {
                if (!inSpace)
                {
                    legs.Add("Space Gate from " + currentName
                        + " up to " + currentSystem + " space.");
                }
                float fromX = JumpGateSystem.SpaceCenterXFor(current);
                float toX = JumpGateSystem.SpaceCenterXFor(target);
                float distanceKm = Mathf.Abs(toX - fromX) / 1000f;
                legs.Add("Fly through normal space from "
                    + currentSystem + " to " + targetSystem
                    + " (about "
                    + Mathf.RoundToInt(distanceKm).ToString("N0")
                    + " km). No jump gates will be used.");
                // Systems passed through: every homeworld whose
                // space centre lies strictly between origin and
                // destination on the corridor line, in travel
                // order, system names deduped (the origin and
                // destination systems are the endpoints, named
                // above, so they are not listed again).
                List<float> passedX = new List<float>();
                List<string> passedNames = new List<string>();
                for (int i = 0; i < GalaxyTravel.Homeworlds.Length; i++)
                {
                    WorldId world = GalaxyTravel.Homeworlds[i].Id;
                    float x = JumpGateSystem.SpaceCenterXFor(world);
                    bool between = fromX < toX
                        ? (x > fromX && x < toX)
                        : (x < fromX && x > toX);
                    if (!between)
                    {
                        continue;
                    }
                    string system = GalaxyTravel.SystemFor(world);
                    if (system == currentSystem
                        || system == targetSystem)
                    {
                        continue;
                    }
                    passedX.Add(x);
                    passedNames.Add(system);
                }
                // Sort by X in the direction of travel
                // (insertion sort — the list is short).
                for (int i = 1; i < passedX.Count; i++)
                {
                    float x = passedX[i];
                    string name = passedNames[i];
                    int j = i - 1;
                    while (j >= 0 && (fromX < toX
                        ? passedX[j] > x : passedX[j] < x))
                    {
                        passedX[j + 1] = passedX[j];
                        passedNames[j + 1] = passedNames[j];
                        j--;
                    }
                    passedX[j + 1] = x;
                    passedNames[j + 1] = name;
                }
                List<string> passed = new List<string>();
                for (int i = 0; i < passedNames.Count; i++)
                {
                    if (!passed.Contains(passedNames[i]))
                    {
                        passed.Add(passedNames[i]);
                    }
                }
                summary = passed.Count == 0
                    ? "Systems passed through: none — direct "
                        + "flight, no systems in between."
                    : "Systems passed through: "
                        + string.Join(" -> ", passed.ToArray());
            }
            else
            {
                int currentSystemIndex =
                    GalaxyTravel.SystemIndexFor(current);
                int targetSystemIndex =
                    GalaxyTravel.SystemIndexFor(target);
                int routeSystem = JumpGateSystem
                    .GateRouteSystemIndex(targetSystemIndex);
                List<string> routeSystems = new List<string>();
                routeSystems.Add(currentSystem);
                int gatesUsed = 0;
                if (currentSystemIndex < 0 || targetSystemIndex < 0
                    || routeSystem < 0)
                {
                    legs.Add("Fly to the nearest jumpgate and "
                        + "follow the gate prompts toward "
                        + targetName + ".");
                }
                else
                {
                    WorldId currentGateWorld = JumpGateSystem
                        .GateWorldForGalaxySystem(currentSystemIndex);
                    int cursor = currentSystemIndex;
                    bool finalCorridor = false;
                    if (currentGateWorld == (WorldId)(-1))
                    {
                        // No jumpgate in this system: corridor
                        // to the nearest gated system's gate
                        // planet — the prev/next gated system
                        // needing fewer hops onward, ties to
                        // next (AdvanceGateRoute's exact pick).
                        int prevEntry = JumpGateSystem
                            .AdjacentGatedSystemIndex(
                                currentSystemIndex, -1);
                        int nextEntry = JumpGateSystem
                            .AdjacentGatedSystemIndex(
                                currentSystemIndex, 1);
                        int prevHops = System.Math.Min(
                            JumpGateSystem.GateChainSteps(
                                prevEntry, routeSystem, 1),
                            JumpGateSystem.GateChainSteps(
                                prevEntry, routeSystem, -1));
                        int nextHops = System.Math.Min(
                            JumpGateSystem.GateChainSteps(
                                nextEntry, routeSystem, 1),
                            JumpGateSystem.GateChainSteps(
                                nextEntry, routeSystem, -1));
                        int entry = nextHops <= prevHops
                            ? nextEntry : prevEntry;
                        WorldId entryWorld = JumpGateSystem
                            .GateWorldForGalaxySystem(entry);
                        legs.Add("No jumpgate in " + currentSystem
                            + " — "
                            + (inSpace ? "" : "Space Gate from "
                                + currentName + " up to space, then ")
                            + "fly through normal space to the "
                            + "nearest jumpgate at "
                            + GalaxyTravel.DisplayName(entryWorld)
                            + " ("
                            + GalaxyTravel.Systems[entry].Name
                            + ").");
                        cursor = entry;
                        if (routeSystems[routeSystems.Count - 1]
                            != GalaxyTravel.Systems[entry].Name)
                        {
                            routeSystems.Add(
                                GalaxyTravel.Systems[entry].Name);
                        }
                    }
                    else if (currentSystemIndex == routeSystem
                        && targetSystemIndex != currentSystemIndex)
                    {
                        // Destination system has no jumpgate and
                        // this is the nearest gated system:
                        // AdvanceGateRoute corridors straight
                        // from here, no gate planet detour.
                        legs.Add("No jumpgate in " + targetSystem
                            + " — the nearest gate is here in "
                            + currentSystem + ", so "
                            + (inSpace ? "" : "take the Space Gate "
                                + "from " + currentName
                                + " up to space, then ")
                            + "fly the final leg through normal "
                            + "space from " + currentName + " to "
                            + targetName + ".");
                        finalCorridor = true;
                    }
                    else if (current != currentGateWorld)
                    {
                        legs.Add((inSpace ? "Fly" : "Space Gate from "
                                + currentName + " up to "
                                + currentSystem + " space, then fly")
                            + " to the " + currentSystem
                            + " jumpgate at "
                            + GalaxyTravel.DisplayName(
                                currentGateWorld) + ".");
                    }
                    else
                    {
                        legs.Add((inSpace ? "Fly" : "Space Gate from "
                                + currentName + " up to "
                                + currentSystem + " space, then fly")
                            + " to the " + currentSystem
                            + " jumpgate ring at " + currentName
                            + ".");
                    }
                    // Gate hops, shorter way round the chain,
                    // ties to NEXT SYSTEM (GateGuidanceDirection).
                    int guard = 0;
                    while (!finalCorridor && cursor != routeSystem
                        && guard++ <= GalaxyTravel.Systems.Length + 2)
                    {
                        int nextSteps = JumpGateSystem
                            .GateChainSteps(cursor, routeSystem, 1);
                        int prevSteps = JumpGateSystem
                            .GateChainSteps(cursor, routeSystem, -1);
                        int direction = nextSteps <= prevSteps ? 1 : -1;
                        int next = JumpGateSystem
                            .AdjacentGatedSystemIndex(cursor, direction);
                        WorldId cursorGateWorld = JumpGateSystem
                            .GateWorldForGalaxySystem(cursor);
                        WorldId nextGateWorld = JumpGateSystem
                            .GateWorldForGalaxySystem(next);
                        legs.Add("Jump gate: at the "
                            + GalaxyTravel.Systems[cursor].Name
                            + " gate ("
                            + GalaxyTravel.DisplayName(cursorGateWorld)
                            + ") choose "
                            + (direction > 0
                                ? "NEXT SYSTEM" : "PREVIOUS SYSTEM")
                            + " — jump to "
                            + GalaxyTravel.Systems[next].Name
                            + " (gate at "
                            + GalaxyTravel.DisplayName(nextGateWorld)
                            + ").");
                        gatesUsed++;
                        cursor = next;
                        routeSystems.Add(
                            GalaxyTravel.Systems[next].Name);
                    }
                    if (!finalCorridor
                        && routeSystem != targetSystemIndex)
                    {
                        WorldId routeGateWorld = JumpGateSystem
                            .GateWorldForGalaxySystem(routeSystem);
                        legs.Add("No jumpgate in " + targetSystem
                            + " — fly the final leg through normal "
                            + "space from "
                            + GalaxyTravel.DisplayName(routeGateWorld)
                            + " ("
                            + GalaxyTravel.Systems[routeSystem].Name
                            + ") to " + targetName + ".");
                        routeSystems.Add(targetSystem);
                    }
                    else if (!finalCorridor
                        && target != JumpGateSystem
                            .GateWorldForGalaxySystem(
                                targetSystemIndex))
                    {
                        // Same-system trips land here too: via
                        // the gate planet, then NEARBY PLANET.
                        legs.Add("At the " + targetSystem
                            + " jumpgate choose NEARBY PLANET "
                            + targetName + " and fly within "
                            + targetSystem + " to " + targetName
                            + ".");
                        gatesUsed++;
                    }
                    if (finalCorridor)
                    {
                        routeSystems.Add(targetSystem);
                    }
                }
                summary = "Systems on this route: "
                    + string.Join(" -> ", routeSystems.ToArray())
                    + "\nJump gates used: " + gatesUsed;
            }
            legs.Add(RouteArrivalLeg(targetName, sub));
            System.Text.StringBuilder text =
                new System.Text.StringBuilder();
            text.Append("From ").Append(currentName)
                .Append(" (").Append(currentSystem)
                .Append(") to ").Append(targetName)
                .Append(" (").Append(targetSystem).Append(").\n");
            text.Append(useGates
                ? "Route: use jump gates.\n\n"
                : "Route: fly through normal space.\n\n");
            for (int i = 0; i < legs.Count; i++)
            {
                text.Append(i + 1).Append(". ")
                    .Append(legs[i]).Append("\n");
            }
            text.Append("\n").Append(summary);
            text.Append("\n\nTravel this route?");
            return text.ToString();
        }

        // v550: the route preview's closing leg — where the
        // trip ends, in the sub-destination's own words.
        private static string RouteArrivalLeg(string targetName,
            GalaxySubDestination sub)
        {
            switch (sub)
            {
                case GalaxySubDestination.PlanetSky:
                    return "Arrive in the sky over " + targetName + ".";
                case GalaxySubDestination.SpaceArea:
                    return "Arrive in the space area at "
                        + targetName + ".";
                case GalaxySubDestination.SpaceStation:
                    return "Arrive at the space station at "
                        + targetName + " and dock.";
                default:
                    return "Fly down to " + targetName
                        + " and land on the planet ground.";
            }
        }

        public void BeginGalaxyTravel(WorldId target,
            GalaxySubDestination sub)
        {
            // Build #516: Black Hole is space-area only.
            galaxySubDestination = target == WorldId.BlackHole
                ? GalaxySubDestination.SpaceArea : sub;
            BeginGalaxyTravel(target);
        }

        public void BeginGalaxyTravel(WorldId target)
        {
            if (target == WorldId.VoidBoss
                || GameManager.CurrentWorld == WorldId.VoidBoss)
            {
                if (HUD.IsCreated)
                    HUD.Instance.ShowMessage("Void Boss System is Khador Drive only — 8 Energy Cells each way", 3.5f);
                return;
            }
            if (!GalaxyTripGuardsPass(target))
            {
                return;
            }
            if (target == GameManager.CurrentWorld)
            {
                StartLocalSubTrip(target);
                return;
            }
            if (target == WorldId.Vossk && !VosskWorld.IsBuilt)
            {
                StartCoroutine(BuildVosskThenTravel(target));
                return;
            }
            // 2026-12-05 (build #145 — Void homeworld): same
            // lazy build for Void (the builders land in #146-#149;
            // until then VoidWorld is a shell — see VoidWorld.cs).
            if (target == WorldId.Void && !VoidWorld.IsBuilt)
            {
                StartCoroutine(BuildVoidThenTravel(target));
                return;
            }
            // 2026-12-06 (build #186 — Martian Prime): same lazy
            // build for Mars.
            if (target == WorldId.Mars && !MarsWorld.IsBuilt)
            {
                StartCoroutine(BuildMarsThenTravel(target));
                return;
            }
            // 2026-12-08 (build #257 — three new worlds): same
            // lazy build for Nivelian / Midorian / Pirate.
            if (target == WorldId.Nivelian && !NivelianWorld.IsBuilt)
            {
                StartCoroutine(BuildNivelianThenTravel(target));
                return;
            }
            if (target == WorldId.Midorian && !MidorianWorld.IsBuilt)
            {
                StartCoroutine(BuildMidorianThenTravel(target));
                return;
            }
            if (target == WorldId.Pirate && !PirateWorld.IsBuilt)
            {
                StartCoroutine(BuildPirateThenTravel(target));
                return;
            }
            // 2026-12-08 (build #260 — seven new worlds): same
            // lazy build for Octopod / Grey / Bobolian / Ceti /
            // Leonid / Occular / Old Ones.
            if (target == WorldId.Octopod && !OctopodWorld.IsBuilt)
            {
                StartCoroutine(BuildOctopodThenTravel(target));
                return;
            }
            if (target == WorldId.Grey && !GreyWorld.IsBuilt)
            {
                StartCoroutine(BuildGreyThenTravel(target));
                return;
            }
            if (target == WorldId.Bobolian && !BobolianWorld.IsBuilt)
            {
                StartCoroutine(BuildBobolianThenTravel(target));
                return;
            }
            if (target == WorldId.Ceti && !CetiWorld.IsBuilt)
            {
                StartCoroutine(BuildCetiThenTravel(target));
                return;
            }
            if (target == WorldId.Leonid && !LeonidWorld.IsBuilt)
            {
                StartCoroutine(BuildLeonidThenTravel(target));
                return;
            }
            if (target == WorldId.Occular && !OccularWorld.IsBuilt)
            {
                StartCoroutine(BuildOccularThenTravel(target));
                return;
            }
            if (target == WorldId.OldOnes && !OldOnesWorld.IsBuilt)
            {
                StartCoroutine(BuildOldOnesThenTravel(target));
                return;
            }
            // 2026-12-08 (build #264 — Kaamo World): same lazy
            // build for Kaamo.
            if (target == WorldId.Kaamo && !KaamoWorld.IsBuilt)
            {
                StartCoroutine(BuildKaamoThenTravel(target));
                return;
            }
            // 2026-12-08 (build #266 — Water World): same lazy
            // build for Water.
            if (target == WorldId.Water && !WaterWorld.IsBuilt)
            {
                StartCoroutine(BuildWaterThenTravel(target));
                return;
            }
            // 2026-12-09 (build #307 — four copy worlds): same
            // lazy build for Vossk2 / Nivelian2 / Midorian2 /
            // Pirate2.
            if (target == WorldId.Vossk2 && !Vossk2World.IsBuilt)
            {
                StartCoroutine(BuildVossk2ThenTravel(target));
                return;
            }
            if (target == WorldId.Nivelian2 && !Nivelian2World.IsBuilt)
            {
                StartCoroutine(BuildNivelian2ThenTravel(target));
                return;
            }
            if (target == WorldId.Midorian2 && !Midorian2World.IsBuilt)
            {
                StartCoroutine(BuildMidorian2ThenTravel(target));
                return;
            }
            if (target == WorldId.Pirate2 && !Pirate2World.IsBuilt)
            {
                StartCoroutine(BuildPirate2ThenTravel(target));
                return;
            }
            // 2026-12-12 (build #377 — Sol planet worlds): same
            // lazy build for the seven planets.
            if (target == WorldId.Mercury && !MercuryWorld.IsBuilt)
            {
                StartCoroutine(BuildMercuryThenTravel(target));
                return;
            }
            if (target == WorldId.Venus && !VenusWorld.IsBuilt)
            {
                StartCoroutine(BuildVenusThenTravel(target));
                return;
            }
            if (target == WorldId.Jupiter && !JupiterWorld.IsBuilt)
            {
                StartCoroutine(BuildJupiterThenTravel(target));
                return;
            }
            if (target == WorldId.Saturn && !SaturnWorld.IsBuilt)
            {
                StartCoroutine(BuildSaturnThenTravel(target));
                return;
            }
            if (target == WorldId.Uranus && !UranusWorld.IsBuilt)
            {
                StartCoroutine(BuildUranusThenTravel(target));
                return;
            }
            if (target == WorldId.Neptune && !NeptuneWorld.IsBuilt)
            {
                StartCoroutine(BuildNeptuneThenTravel(target));
                return;
            }
            if (target == WorldId.Pluto && !PlutoWorld.IsBuilt)
            {
                StartCoroutine(BuildPlutoThenTravel(target));
                return;
            }
            // 2026-12-13 (build #383): Earth lazy build.
            if (target == WorldId.Earth && !EarthWorld.IsBuilt)
            {
                StartCoroutine(BuildEarthThenTravel(target));
                return;
            }
            // 2026-12-15 (build #390 / v382 — Dune system):
            // same lazy build, generic over the 24 planets.
            if (WorldData.IsGenericPlanetWorld(target) && !DuneWorlds.IsBuilt(target))
            {
                StartCoroutine(BuildDuneThenTravel(target));
                return;
            }
            StartGalaxyTrip(target);
        }

        /// <summary>
        /// 2026-12-08 (build #295 — Jesse: Galaxy Map travel
        /// modes): "Use jump gates" — travel to another
        /// homeworld through the gate network instead of the
        /// corridor. Same guards as BeginGalaxyTravel (the
        /// shared GalaxyTripGuardsPass) and the same lazy world
        /// build (the shared BuildWorldThenTrip — the ring
        /// trigger would build the world on demand too, but the
        /// trip refuses before engaging if the build fails, so
        /// the player never flies to a dead ring). StartGateTrip
        /// engages the inter-world ring for the target; flying
        /// through it teleports to the target space, and the
        /// shared ResumeGalaxyTrip poll then flies Leg 2 (the
        /// return-gate route to the pad), exactly like the
        /// corridor trip's second half.
        /// </summary>
        public void BeginGateTrip(WorldId target,
            GalaxySubDestination sub)
        {
            BeginGateTrip(target, sub, false);
        }

        // 2026-12-25 (Jesse): AUTO TRAVEL from the Galaxy
        // Map route confirmation — the same gate route, but
        // every gate on it takes the starred choice by
        // itself (JumpGateSystem.GateAutoTravel) instead of
        // waiting for a tap at each ring. The plain overload
        // above is manual: a choice at every gate, as
        // before. The flag rides the lazy world build
        // (BuildWorldThenTrip re-enters BeginGateTrip(target)
        // below, which does not clear it) and is cleared on
        // refusal, arrival and cancel.
        public void BeginGateTrip(WorldId target,
            GalaxySubDestination sub, bool autoTravel)
        {
            // Build #516: Black Hole is space-area only.
            galaxySubDestination = target == WorldId.BlackHole
                ? GalaxySubDestination.SpaceArea : sub;
            JumpGateSystem.SetGateAutoTravel(autoTravel);
            BeginGateTrip(target);
        }

        public void BeginGateTrip(WorldId target)
        {
            // 2026-12-25 (Jesse): a refused gate trip disarms
            // AUTO TRAVEL with it, so it can never leak into
            // a later manual trip. The lazy-build re-entry
            // passes these guards and keeps the flag.
            if (target == WorldId.VoidBoss
                || GameManager.CurrentWorld == WorldId.VoidBoss)
            {
                JumpGateSystem.SetGateAutoTravel(false);
                if (HUD.IsCreated)
                    HUD.Instance.ShowMessage("Void Boss System is Khador Drive only — 8 Energy Cells each way", 3.5f);
                return;
            }
            if (!GalaxyTripGuardsPass(target))
            {
                JumpGateSystem.SetGateAutoTravel(false);
                return;
            }
            if (target == GameManager.CurrentWorld)
            {
                // Gates to your own planet = local sub trip.
                JumpGateSystem.SetGateAutoTravel(false);
                StartLocalSubTrip(target);
                return;
            }
            if (!IsWorldBuilt(target))
            {
                StartCoroutine(BuildWorldThenTrip(target, GalaxyTripBuildMode.Gates));
                return;
            }
            StartGateTrip(target);
        }

        /// <summary>
        /// 2026-12-08 (build #295 — Jesse: Galaxy Map travel
        /// modes): "Use the Khador Drive" — instant jump to
        /// another homeworld's spawn pad through the Khador
        /// portal. Same guards as BeginGalaxyTravel (the shared
        /// GalaxyTripGuardsPass — including the underground
        /// refusal, which the KAHDOR picker itself does not
        /// apply cross-world; this map entry point refuses
        /// there like the other two modes) and the same lazy
        /// world build (the shared BuildWorldThenTrip —
        /// BeginJump would build on demand too, but the jump
        /// refuses before opening the portal if the build
        /// fails). StartKhadorTrip opens the portal to the
        /// homeworld row — the galaxy map's trip endpoint, the
        /// same destination the picker offers for that world.
        /// </summary>
        public void BeginKhadorTrip(WorldId target,
            GalaxySubDestination sub)
        {
            // Build #516: Black Hole is space-area only.
            galaxySubDestination = target == WorldId.BlackHole
                ? GalaxySubDestination.SpaceArea : sub;
            BeginKhadorTrip(target);
        }

        public void BeginKhadorTrip(WorldId target)
        {
            if (!GalaxyTripGuardsPass(target))
            {
                return;
            }
            if (!IsWorldBuilt(target))
            {
                StartCoroutine(BuildWorldThenTrip(target, GalaxyTripBuildMode.Khador));
                return;
            }
            StartKhadorTrip(target);
        }

        // 2026-12-02 (build 24 — the Vossk build hang): the build
        // runs one builder per frame through RunAsync, so the bar
        // moves and the game never sits frozen on one frame; a
        // failed builder stops the build with its name in
        // LastBuildError, and the trip is refused instead of
        // flying into a half-built world.
        private System.Collections.IEnumerator BuildVosskThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                VosskWorld.EnsureBuiltAsync(), "Building the Vossk homeworld…"));
            // 2026-12-04 (build 89): name the failing builder +
            // exception (was an unnamed 2.5 s toast) and cover a
            // RunAsync-level failure too — the v88 bounce died
            // silently because the old RunAsync rethrew out of
            // the yield and this check never ran.
            string buildError = VosskWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                VosskTravelLog.RecordBuildFailure("GalaxyMap", buildError);
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Vossk homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-05 (build #145 — Void homeworld): the Void
        // mirror of BuildVosskThenTravel. A Void build failure
        // is logged + toasted like a Vossk one, but NOT written
        // to the Vossk travel log (vossk_travel.log is the Vossk
        // diagnostic; a VoidTravelLog is a follow-up if Jesse
        // wants device diagnostics for Void travel).
        private System.Collections.IEnumerator BuildVoidThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                VoidWorld.EnsureBuiltAsync(), "Building the Void homeworld…"));
            string buildError = VoidWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Void homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-06 (build #186 — Martian Prime): the Mars
        // mirror of BuildVoidThenTravel. A Mars build failure is
        // logged + toasted like a Void one, but NOT written to the
        // Vossk travel log (vossk_travel.log is the Vossk
        // diagnostic; a MarsTravelLog is a follow-up if Jesse
        // wants device diagnostics for Mars travel).
        private System.Collections.IEnumerator BuildMarsThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                MarsWorld.EnsureBuiltAsync(), "Building the Martian Prime homeworld…"));
            string buildError = MarsWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Martian Prime homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-08 (build #257 — three new worlds): the
        // Nivelian mirror of BuildMarsThenTravel. A Nivelian
        // build failure is logged + toasted like a Mars one, but
        // NOT written to the Vossk travel log.
        private System.Collections.IEnumerator BuildNivelianThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                NivelianWorld.EnsureBuiltAsync(), "Building the Nivelian homeworld…"));
            string buildError = NivelianWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Nivelian homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-08 (build #257): the Midorian mirror of
        // BuildNivelianThenTravel.
        private System.Collections.IEnumerator BuildMidorianThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                MidorianWorld.EnsureBuiltAsync(), "Building the Midorian homeworld…"));
            string buildError = MidorianWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Midorian homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-08 (build #257): the Pirate mirror of
        // BuildNivelianThenTravel.
        private System.Collections.IEnumerator BuildPirateThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                PirateWorld.EnsureBuiltAsync(), "Building the Pirate homeworld…"));
            string buildError = PirateWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Pirate homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-08 (build #260): the Octopod mirror of
        // BuildPirateThenTravel.
        private System.Collections.IEnumerator BuildOctopodThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                OctopodWorld.EnsureBuiltAsync(), "Building the Octopod homeworld…"));
            string buildError = OctopodWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Octopod homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-08 (build #260): the Grey mirror of
        // BuildPirateThenTravel.
        private System.Collections.IEnumerator BuildGreyThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                GreyWorld.EnsureBuiltAsync(), "Building the Grey homeworld…"));
            string buildError = GreyWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Grey homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-08 (build #260): the Bobolian mirror of
        // BuildPirateThenTravel.
        private System.Collections.IEnumerator BuildBobolianThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                BobolianWorld.EnsureBuiltAsync(), "Building the Bobolian homeworld…"));
            string buildError = BobolianWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Bobolian homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-08 (build #260): the Ceti mirror of
        // BuildPirateThenTravel.
        private System.Collections.IEnumerator BuildCetiThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                CetiWorld.EnsureBuiltAsync(), "Building the Ceti homeworld…"));
            string buildError = CetiWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Ceti homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-08 (build #260): the Leonid mirror of
        // BuildPirateThenTravel.
        private System.Collections.IEnumerator BuildLeonidThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                LeonidWorld.EnsureBuiltAsync(), "Building the Leonid homeworld…"));
            string buildError = LeonidWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Leonid homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-08 (build #260): the Occular mirror of
        // BuildPirateThenTravel.
        private System.Collections.IEnumerator BuildOccularThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                OccularWorld.EnsureBuiltAsync(), "Building the Occular homeworld…"));
            string buildError = OccularWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Occular homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-08 (build #260): the Old Ones mirror of
        // BuildPirateThenTravel.
        private System.Collections.IEnumerator BuildOldOnesThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                OldOnesWorld.EnsureBuiltAsync(), "Building the Old Ones homeworld…"));
            string buildError = OldOnesWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Old Ones homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-08 (build #264): the Kaamo mirror of
        // BuildPirateThenTravel.
        private System.Collections.IEnumerator BuildKaamoThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                KaamoWorld.EnsureBuiltAsync(), "Building the Kaamo homeworld…"));
            string buildError = KaamoWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Kaamo homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-08 (build #266): the Water mirror of
        // BuildKaamoThenTravel.
        private System.Collections.IEnumerator BuildWaterThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                WaterWorld.EnsureBuiltAsync(), "Building the Water homeworld…"));
            string buildError = WaterWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Water homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-09 (build #307 — four copy worlds): the
        // Vossk2 mirror of BuildWaterThenTravel. The loading
        // text reuses the source display word ("Vossk"), like
        // the other copies below — the copy IS a second Vossk
        // homeworld. A build failure is logged + toasted like
        // a Water one, but NOT written to the Vossk travel log.
        private System.Collections.IEnumerator BuildVossk2ThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                Vossk2World.EnsureBuiltAsync(), "Building the Vossk homeworld…"));
            string buildError = Vossk2World.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Vossk homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-09 (build #307): the Nivelian2 mirror of
        // BuildVossk2ThenTravel.
        private System.Collections.IEnumerator BuildNivelian2ThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                Nivelian2World.EnsureBuiltAsync(), "Building the Nivelian homeworld…"));
            string buildError = Nivelian2World.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Nivelian homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-09 (build #307): the Midorian2 mirror of
        // BuildVossk2ThenTravel.
        private System.Collections.IEnumerator BuildMidorian2ThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                Midorian2World.EnsureBuiltAsync(), "Building the Midorian homeworld…"));
            string buildError = Midorian2World.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Midorian homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-09 (build #307): the Pirate2 mirror of
        // BuildVossk2ThenTravel.
        private System.Collections.IEnumerator BuildPirate2ThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                Pirate2World.EnsureBuiltAsync(), "Building the Pirate homeworld…"));
            string buildError = Pirate2World.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Pirate homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Mercury
        // mirror of BuildPirate2ThenTravel.
        private System.Collections.IEnumerator BuildMercuryThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                MercuryWorld.EnsureBuiltAsync(), "Building the Mercury homeworld…"));
            string buildError = MercuryWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Mercury homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Venus
        // mirror of BuildPirate2ThenTravel.
        private System.Collections.IEnumerator BuildVenusThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                VenusWorld.EnsureBuiltAsync(), "Building the Venus homeworld…"));
            string buildError = VenusWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Venus homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Jupiter
        // mirror of BuildPirate2ThenTravel.
        private System.Collections.IEnumerator BuildJupiterThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                JupiterWorld.EnsureBuiltAsync(), "Building the Jupiter homeworld…"));
            string buildError = JupiterWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Jupiter homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Saturn
        // mirror of BuildPirate2ThenTravel.
        private System.Collections.IEnumerator BuildSaturnThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                SaturnWorld.EnsureBuiltAsync(), "Building the Saturn homeworld…"));
            string buildError = SaturnWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Saturn homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Uranus
        // mirror of BuildPirate2ThenTravel.
        private System.Collections.IEnumerator BuildUranusThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                UranusWorld.EnsureBuiltAsync(), "Building the Uranus homeworld…"));
            string buildError = UranusWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Uranus homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Neptune
        // mirror of BuildPirate2ThenTravel.
        private System.Collections.IEnumerator BuildNeptuneThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                NeptuneWorld.EnsureBuiltAsync(), "Building the Neptune homeworld…"));
            string buildError = NeptuneWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Neptune homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Pluto
        // mirror of BuildPirate2ThenTravel.
        private System.Collections.IEnumerator BuildPlutoThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                PlutoWorld.EnsureBuiltAsync(), "Building the Pluto homeworld…"));
            string buildError = PlutoWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Pluto homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Earth
        // mirror of BuildPirate2ThenTravel.
        private System.Collections.IEnumerator BuildEarthThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                EarthWorld.EnsureBuiltAsync(), "Building the Earth homeworld…"));
            string buildError = EarthWorld.LastBuildError ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the Earth homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        // 2026-12-15 (build #390 / v382 — Dune system): the
        // Earth mirror, generic over the 24 Dune planets.
        private System.Collections.IEnumerator BuildDuneThenTravel(WorldId target)
        {
            yield return StartCoroutine(LoadingScreen.RunAsync(
                DuneWorlds.EnsureBuiltAsync(target),
                "Building the " + DuneData.NameFor(target) + " homeworld…"));
            string buildError = DuneWorlds.LastBuildError(target) ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the "
                        + DuneData.NameFor(target) + " homeworld ("
                        + buildError + ")", 8f);
                }
                yield break;
            }
            BeginGalaxyTravel(target);
        }

        private void StartGalaxyTrip(WorldId target)
        {
            // Build #430: a plain corridor trip owns no gate
            // guidance.
            JumpGateSystem.SetGateGuidanceTarget(null);
            JumpGateSystem.SetGateAutoTravel(false);
            gateRouteStep = GateRouteStep.None;
            StartCorridorLeg(target, true);
        }

        // Build #430: the corridor flight itself. finalLeg =
        // the destination world's space (normal-space trip, or
        // the gate route's last leg into a no-gate system);
        // otherwise an intermediate leg to a gate planet's
        // space, with galaxyTripTarget still the final
        // destination and the gate route resuming on arrival.
        private void StartCorridorLeg(WorldId target, bool finalLeg)
        {
            WorldId origin = GameManager.CurrentWorld;
            bool startInSpace = JumpGateSystem.IsInSpace;
            List<Vector3> points = new List<Vector3>();
            int gateIndex = -1;
            if (!startInSpace)
            {
                // Leg 1 starts at the origin world's ground gate
                // — the autopilot's gate leg (index 0, expect
                // space) waits out the jump, exactly like the
                // space-station route's gate leg.
                points.Add(JumpGateSystem.GroundGatePositionFor(origin));
                gateIndex = 0;
            }
            // Corridor waypoints: straight east/west at y 250,
            // z SpaceCenterZ + 280, every ~4000 m, then the destination space
            // arrival. The autopilot steers directly at each in
            // turn; the spacing keeps the path on the corridor
            // line instead of cutting a diagonal across deep
            // space from an arbitrary space start (e.g. the moon).
            // 2026-12-07 (build #251): z was hardcoded 280 (the
            // old arrival's z) — after the move the arrival is at
            // SpaceCenterZ + 280 = 830, so the waypoints fly at
            // the same z or the autopilot doglegs 550 m north at
            // the end of every trip.
            float fromX = startInSpace
                ? controller.transform.position.x
                : JumpGateSystem.SpaceCenterXFor(origin);
            float toX = JumpGateSystem.SpaceCenterXFor(target);
            float dir = Mathf.Sign(toX - fromX);
            float step = 4000f;
            for (float x = fromX + dir * step;
                dir > 0f ? x < toX : x > toX;
                x += dir * step)
            {
                points.Add(new Vector3(x, 250f, JumpGateSystem.SpaceCenterZ + 280f));
            }
            Vector3 destArrival = target == WorldId.BlackHole
                ? BlackHoleArea.ArrivalPosition
                : JumpGateSystem.SpaceArrivalPositionFor(target);
            points.Add(destArrival);
            galaxyTripArmed = true;
            if (finalLeg)
            {
                galaxyTripTarget = target;
            }
            galaxyTripPhase = GalaxyPhase.Leg1;
            galaxyTripMode = finalLeg
                ? GalaxyTripMode.NormalSpace : GalaxyTripMode.Gates;
            GalaxyTravel.InTransit = true;
            // 2026-12-05 (build #145 — Void homeworld): the
            // trip's pair, for the pair-aware transit clamp — a
            // Terran<->Void trip spans the whole gap (the
            // corridor waypoints above already fly straight
            // through Vossk space; the clamp must span it too).
            GalaxyTravel.TransitFrom = origin;
            GalaxyTravel.TransitTo = target;
            controller.EngageAutopilot(points.ToArray(), 15f, gateIndex, true);
            if (!controller.IsAutopilotActive)
            {
                CancelGalaxyTrip();
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("AUTOPILOT UNAVAILABLE", 1.5f);
                }
                return;
            }
            SetStationLock(GalaxyTravel.DisplayName(target), destArrival);
        }

        /// <summary>
        /// 2026-12-08 (build #295 — Jesse: Galaxy Map travel
        /// modes): the gate trip's Leg 1 — engage the
        /// inter-world ring for the target world. The row is
        /// built directly from the pair (not read out of
        /// GetAutopilotDestinations — on Terran / Void / the
        /// seven #260 worlds' land the gate rows only exist in
        /// space, so the list has no row to read there).
        /// EngageDestination routes it to EngageInterWorldGate,
        /// which flies the ground-gate leg from land (all 16
        /// worlds now) or straight to the ring from space;
        /// flying through the ring teleports to the target
        /// space, and the shared ResumeGalaxyTrip poll then
        /// flies Leg 2 (EngageGalaxyLeg2). No corridor flight,
        /// so no InTransit / transit pair — the trip never
        /// leaves the origin box until the ring teleports it.
        /// The station lock is set by EngageInterWorldGate.
        /// </summary>
        private void StartGateTrip(WorldId target)
        {
            // Build #430 (Jesse): go directly to the nearest
            // jump gate, then the game shows which gate choice
            // to take next. The destination becomes the gate
            // guidance every prompt along the route reads;
            // AdvanceGateRoute engages the first leg (nearest
            // gate, or the corridor to it when this system has
            // no gate) and ResumeGalaxyTrip chains the rest.
            galaxyTripArmed = true;
            galaxyTripTarget = target;
            galaxyTripPhase = GalaxyPhase.Leg1;
            galaxyTripMode = GalaxyTripMode.Gates;
            JumpGateSystem.SetGateGuidanceTarget(target);
            if (!AdvanceGateRoute())
            {
                CancelGalaxyTrip();
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(
                        "AUTOPILOT UNAVAILABLE", 1.5f);
                }
            }
        }

        // Build #430: engage the next leg of the gate route
        // from wherever the ship is now. True = a leg is
        // flying (or the destination space is reached and
        // ResumeGalaxyTrip's Leg 2 takes over next poll).
        private bool AdvanceGateRoute()
        {
            WorldId target = galaxyTripTarget;
            WorldId current = GameManager.CurrentWorld;
            if (current == target && JumpGateSystem.IsInSpace)
            {
                gateRouteStep = GateRouteStep.None;
                return true;
            }
            int currentSystem = GalaxyTravel.SystemIndexFor(current);
            int targetSystem = GalaxyTravel.SystemIndexFor(target);
            if (currentSystem < 0 || targetSystem < 0
                || controller == null)
            {
                return false;
            }
            string destName = GalaxyTravel.DisplayName(target);
            int routeSystem =
                JumpGateSystem.GateRouteSystemIndex(targetSystem);
            WorldId gateWorld =
                JumpGateSystem.GateWorldForGalaxySystem(currentSystem);
            if (gateWorld == (WorldId)(-1))
            {
                // No jumpgate in this system: corridor to the
                // nearest gated system's gate planet (the
                // prev/next gated system needing fewer hops
                // onward to the route's end system).
                int prevEntry = JumpGateSystem
                    .AdjacentGatedSystemIndex(currentSystem, -1);
                int nextEntry = JumpGateSystem
                    .AdjacentGatedSystemIndex(currentSystem, 1);
                int prevHops = System.Math.Min(
                    JumpGateSystem.GateChainSteps(
                        prevEntry, routeSystem, 1),
                    JumpGateSystem.GateChainSteps(
                        prevEntry, routeSystem, -1));
                int nextHops = System.Math.Min(
                    JumpGateSystem.GateChainSteps(
                        nextEntry, routeSystem, 1),
                    JumpGateSystem.GateChainSteps(
                        nextEntry, routeSystem, -1));
                int entry = nextHops <= prevHops
                    ? nextEntry : prevEntry;
                WorldId entryWorld =
                    JumpGateSystem.GateWorldForGalaxySystem(entry);
                gateRouteStep = GateRouteStep.Corridor;
                gateRouteExpectedWorld = entryWorld;
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(
                        "No jumpgate in "
                        + GalaxyTravel.Systems[currentSystem].Name
                        + " — flying to the nearest jumpgate at "
                        + GalaxyTravel.DisplayName(entryWorld)
                        + " (" + GalaxyTravel.Systems[entry].Name
                        + "), route to " + destName, 4f);
                }
                StartCorridorLeg(entryWorld, false);
                return controller.IsAutopilotActive;
            }
            if (currentSystem == routeSystem
                && targetSystem != currentSystem)
            {
                // Destination system has no jumpgate and this
                // is the nearest gated system: gates cannot
                // land there, so the last leg flies through
                // normal space from here.
                gateRouteStep = GateRouteStep.Corridor;
                gateRouteExpectedWorld = target;
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(
                        "No jumpgate in "
                        + GalaxyTravel.Systems[targetSystem].Name
                        + " — nearest gate is here; flying the "
                        + "final leg to " + destName
                        + " through normal space", 4f);
                }
                StartCorridorLeg(target, false);
                return controller.IsAutopilotActive;
            }
            if (current == gateWorld)
            {
                // At the gate planet: straight to its ring
                // (land branch flies the Space Gate leg first,
                // as the old gate trip did). The prompt on
                // arrival stars the choice toward destName.
                gateRouteStep = GateRouteStep.ToGate;
                gateRouteExpectedWorld = current;
                gateRouteFromSystem = currentSystem;
                int jumps;
                int direction = JumpGateSystem.GateGuidanceDirection(
                    currentSystem, target, out jumps);
                if (HUD.IsCreated)
                {
                    // 2026-12-25 (Jesse): AUTO TRAVEL wording —
                    // no choice is asked at the ring.
                    bool autoTravel =
                        JumpGateSystem.GateAutoTravel;
                    HUD.Instance.ShowMessage(autoTravel
                        ? (direction == 0
                            ? "AUTO TRAVEL to " + destName
                                + " — at the gate it will take "
                                + "NEARBY PLANET to " + destName
                                + " automatically"
                            : "AUTO TRAVEL to " + destName
                                + " — heading to the "
                                + GalaxyTravel
                                    .Systems[currentSystem].Name
                                + " jumpgate; it will take "
                                + (direction > 0
                                    ? "NEXT SYSTEM"
                                    : "PREVIOUS SYSTEM")
                                + " automatically (" + jumps
                                + (jumps == 1
                                    ? " jump left)"
                                    : " jumps left)"))
                        : (direction == 0
                            ? "Jumpgate route to " + destName
                                + " — at the gate, choose ★ "
                                + destName + " under NEARBY PLANET"
                            : "Jumpgate route to " + destName
                                + " — heading to the "
                                + GalaxyTravel
                                    .Systems[currentSystem].Name
                                + " jumpgate; at the gate choose "
                                + (direction > 0
                                    ? "NEXT SYSTEM"
                                    : "PREVIOUS SYSTEM")
                                + " (" + jumps + (jumps == 1
                                    ? " jump left)"
                                    : " jumps left)")),
                        4f);
                }
                AutopilotDestination gateRow = new AutopilotDestination
                {
                    Name = GalaxyTravel.SystemFor(current) + " Jumpgate",
                    Position = JumpGateSystem.SystemGatePositionFor(current),
                    IsJumpgate = false,
                    IsInterWorldGate = true,
                    InterWorldDestination = current,
                    Kind = StationKind.Space,
                    World = current,
                    IsMineExit = false
                };
                EngageDestination(gateRow);
                return controller.IsAutopilotActive;
            }
            if (JumpGateSystem.IsInSpace)
            {
                // Nearest jump gate is at this system's gate
                // planet: fly straight at it (neighbouring
                // planet approach, no cells), then to its ring.
                gateRouteStep = GateRouteStep.ToGatePlanet;
                gateRouteExpectedWorld = gateWorld;
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(
                        "Heading to the nearest jumpgate at "
                        + GalaxyTravel.DisplayName(gateWorld)
                        + " (" + GalaxyTravel.Systems[currentSystem].Name
                        + ") — route to " + destName, 4f);
                }
                if (SpaceEnvironment.BeginNeighborTravel(gateWorld))
                {
                    return true;
                }
                // Approach refused (no disc here): corridor to
                // the gate planet's space instead.
                gateRouteStep = GateRouteStep.Corridor;
                StartCorridorLeg(gateWorld, false);
                return controller.IsAutopilotActive;
            }
            // On the ground/sky of a non-gate planet: Space
            // Gate to this planet's space first, then the
            // approach flight to the gate planet.
            gateRouteStep = GateRouteStep.ToSpace;
            gateRouteExpectedWorld = current;
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(
                    "Heading to space, then the nearest jumpgate at "
                    + GalaxyTravel.DisplayName(gateWorld)
                    + " (" + GalaxyTravel.Systems[currentSystem].Name
                    + ") — route to " + destName, 4f);
            }
            EngageJumpgate();
            return controller.IsAutopilotActive;
        }

        // Build #430: a gate-route leg ended (autopilot off,
        // no approach flight, prompt closed). Advance only
        // when the observed world/zone is what the leg was
        // meant to achieve; anything else is the player
        // taking over, cancelling, or a failed leg, and the
        // route cancels instead of fighting them. True =
        // handled here; false = destination space reached,
        // fall through to the shared Leg 1 -> Leg 2 arrival.
        private bool AdvanceGateRouteAfterLeg()
        {
            WorldId target = galaxyTripTarget;
            WorldId current = GameManager.CurrentWorld;
            Vector3 pos = controller.transform.position;
            bool atTarget = current == target
                && JumpGateSystem.IsInSpace
                && GalaxyTravel.IsInWorldSpace(pos, target);
            switch (gateRouteStep)
            {
                case GateRouteStep.AwaitingChoice:
                    if (current == gateRouteExpectedWorld
                        && GalaxyTravel.SystemIndexFor(current)
                            == gateRouteFromSystem)
                    {
                        // Prompt closed with no jump: the
                        // player cancelled the route.
                        CancelGalaxyTrip();
                        if (HUD.IsCreated)
                        {
                            HUD.Instance.ShowMessage(
                                "Jumpgate route cancelled", 2f);
                        }
                        return true;
                    }
                    if (atTarget)
                    {
                        gateRouteStep = GateRouteStep.None;
                        return false;
                    }
                    if (!AdvanceGateRoute())
                    {
                        CancelGalaxyTrip();
                    }
                    return true;
                case GateRouteStep.ToSpace:
                    if (current == gateRouteExpectedWorld
                        && JumpGateSystem.IsInSpace)
                    {
                        if (!AdvanceGateRoute())
                        {
                            CancelGalaxyTrip();
                        }
                        return true;
                    }
                    break;
                case GateRouteStep.ToGatePlanet:
                    if (current == gateRouteExpectedWorld
                        && JumpGateSystem.IsInSpace)
                    {
                        if (!AdvanceGateRoute())
                        {
                            CancelGalaxyTrip();
                        }
                        return true;
                    }
                    break;
                case GateRouteStep.ToGate:
                    if (current != gateRouteExpectedWorld
                        || GalaxyTravel.SystemIndexFor(current)
                            != gateRouteFromSystem)
                    {
                        if (atTarget)
                        {
                            gateRouteStep = GateRouteStep.None;
                            return false;
                        }
                        if (!AdvanceGateRoute())
                        {
                            CancelGalaxyTrip();
                        }
                        return true;
                    }
                    // Still at the gate planet, prompt closed:
                    // autopilot stopped short of the ring (or
                    // the prompt failed to open) — re-engage
                    // when near the ring, else the player took
                    // over and the route cancels below.
                    if (JumpGateSystem.IsInSpace
                        && Vector3.Distance(pos,
                            JumpGateSystem.SystemGatePositionFor(
                                current)) <= 120f)
                    {
                        if (!AdvanceGateRoute())
                        {
                            CancelGalaxyTrip();
                        }
                        return true;
                    }
                    break;
                case GateRouteStep.Corridor:
                    if (GalaxyTravel.IsInWorldSpace(
                            pos, gateRouteExpectedWorld))
                    {
                        if (gateRouteExpectedWorld == target)
                        {
                            gateRouteStep = GateRouteStep.None;
                            return false;
                        }
                        // Intermediate gate planet's space:
                        // this is the current world now, then
                        // straight to its ring.
                        GameManager.CurrentWorld =
                            gateRouteExpectedWorld;
                        GalaxyTravel.InTransit = false;
                        if (!AdvanceGateRoute())
                        {
                            CancelGalaxyTrip();
                        }
                        return true;
                    }
                    break;
                default:
                    return false;
            }
            CancelGalaxyTrip();
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(
                    "Jumpgate route cancelled", 2f);
            }
            return true;
        }

        /// <summary>
        /// 2026-12-08 (build #295 — Jesse: Galaxy Map travel
        /// modes): the Khador trip — open the portal to the
        /// target world's homeworld row (the galaxy map's trip
        /// endpoint: the spawn pad, reached by Kahdor instead).
        /// Same destination AddHomeworldRow builds for the
        /// picker (Name + SpawnPadFor + Ground kind + the
        /// target world). BeginJump owns the portal, the
        /// flight through it and the arrival mode; its own
        /// no-vehicle / in-progress guards still apply, and
        /// its per-world build is a no-op here (BeginKhadorTrip
        /// already built the world). No trip flag is armed —
        /// a Khador jump is a teleport, not a flown trip.
        /// </summary>
        /// <summary>
        /// Build #417 (Jesse): the Khador portal endpoint for a
        /// Galaxy Map trip — sub destination honoured, Void
        /// Boss station only. One builder shared by
        /// StartKhadorTrip and the MobileControls confirmation
        /// dialog, so the Energy Cell cost quoted before YES
        /// is the cost of the destination actually jumped to.
        /// </summary>
        public static AutopilotDestination KhadorDestinationFor(
            WorldId target, GalaxySubDestination sub)
        {
            if (target == WorldId.VoidBoss)
            {
                sub = GalaxySubDestination.SpaceStation;
            }
            if (target == WorldId.BlackHole)
            {
                sub = GalaxySubDestination.SpaceArea;
            }
            Vector3 subPos;
            StationKind subKind;
            string subSuffix;
            switch (sub)
            {
                case GalaxySubDestination.PlanetSky:
                    subPos = GalaxyTravel.SpawnPadFor(target)
                        + new Vector3(0f, 300f, 0f);
                    subKind = StationKind.Sky;
                    subSuffix = " — Sky";
                    break;
                case GalaxySubDestination.SpaceArea:
                    subPos = target == WorldId.BlackHole
                        ? BlackHoleArea.ArrivalPosition
                        : JumpGateSystem.SpaceArrivalPositionFor(target);
                    subKind = StationKind.Space;
                    subSuffix = " — Space";
                    break;
                case GalaxySubDestination.SpaceStation:
                    subPos = StationMaterials.StationDockPositionFor(target);
                    subKind = StationKind.Space;
                    subSuffix = " Station";
                    break;
                default:
                    subPos = GalaxyTravel.SpawnPadFor(target);
                    subKind = StationKind.Ground;
                    subSuffix = "";
                    break;
            }
            return new AutopilotDestination
            {
                Name = GalaxyTravel.DisplayName(target) + subSuffix,
                Position = subPos,
                IsJumpgate = false,
                IsInterWorldGate = false,
                Kind = subKind,
                World = target,
                IsMineExit = false
            };
        }

        private void StartKhadorTrip(WorldId target)
        {
            JumpGateSystem.SetGateGuidanceTarget(null); // build #430
            gateRouteStep = GateRouteStep.None;
            AutopilotDestination dest =
                KhadorDestinationFor(target, galaxySubDestination);
            galaxySubDestination = GalaxySubDestination.PlanetGround;
            KahdorJump.Ensure();
            if (KahdorJump.Instance != null)
            {
                KahdorJump.Instance.BeginJump(dest);
            }
        }

        /// <summary>
        /// 2026-12-12 (build #375 — Jesse: Sol System
        /// planets): Galaxy Map travel to one Sol planet.
        /// 2026-12-12 (build #377 — Sol planet worlds): all
        /// nine planets are homeworlds now (Earth Terran, Mars,
        /// and Mercury / Venus / Jupiter / Saturn / Uranus /
        /// Neptune / Pluto their own worlds), so every planet
        /// takes the normal three modes to its own world — the
        /// #375 Mars-anchor machinery (pendingSolPlanet,
        /// EngageSolPlanet) is deleted. Earth / Mars travel is
        /// unchanged.
        /// mode: 0 = fly through normal space, 1 = jump
        /// gates, 2 = Khador Drive.
        /// </summary>
        public void BeginSolPlanetTravel(int index, int mode,
            GalaxySubDestination sub)
        {
            BeginSolPlanetTravel(index, mode, sub, false);
        }

        // 2026-12-25 (Jesse): AUTO TRAVEL for a Sol-planet
        // gate route (mode 1 only; normal space and the
        // drive never auto-take gates).
        public void BeginSolPlanetTravel(int index, int mode,
            GalaxySubDestination sub, bool autoTravel)
        {
            galaxySubDestination = sub;
            JumpGateSystem.SetGateAutoTravel(
                mode == 1 && autoTravel);
            BeginSolPlanetTravel(index, mode);
        }

        public void BeginSolPlanetTravel(int index, int mode)
        {
            GalaxyTravel.SolPlanetInfo planet = GalaxyTravel.SolPlanets[index];
            if (mode == 1)
            {
                BeginGateTrip(planet.World);
            }
            else if (mode == 2)
            {
                BeginKhadorTrip(planet.World);
            }
            else
            {
                BeginGalaxyTravel(planet.World);
            }
        }

        // 2026-12-08 (build #295): which Begin method a lazy
        // world build resumes into — the corridor trip keeps
        // its own per-world coroutines (BuildVosskThenTravel
        // etc.); only the gate and Khador trips share this one.
        private enum GalaxyTripBuildMode { Gates, Khador }

        /// <summary>
        /// 2026-12-08 (build #295 — Jesse: Galaxy Map travel
        /// modes): the shared lazy world build for the gate and
        /// Khador trips — one coroutine instead of 15 more
        /// per-world ones. Same shape as BuildOctopodThenTravel
        /// (LoadingScreen.RunAsync over the world's
        /// EnsureBuiltAsync, "Building the X homeworld…", the
        /// builder + exception named in the 8 s toast on
        /// failure, and the Begin call re-entered on success —
        /// the guards re-run there, and the build is a no-op
        /// the second time). Short names match the per-world
        /// coroutines' messages ("Martian Prime", "Old Ones").
        /// Toast-only on failure, like the 14 newer per-world
        /// coroutines (BuildVosskThenTravel also writes the
        /// Vossk travel log; this shared one does not).
        /// </summary>
        private System.Collections.IEnumerator BuildWorldThenTrip(WorldId target, GalaxyTripBuildMode mode)
        {
            System.Collections.IEnumerator work = null;
            System.Func<string> lastError = null;
            string shortName = target.ToString();
            // build #390 (Dune system): generic Dune build —
            // without it work stayed null and the trip
            // re-entered unbuilt.
            if (WorldData.IsGenericPlanetWorld(target))
            {
                WorldId duneTarget = target;
                work = DuneWorlds.EnsureBuiltAsync(duneTarget);
                lastError = () => DuneWorlds.LastBuildError(duneTarget);
                shortName = DuneData.NameFor(duneTarget);
            }
            switch (target)
            {
                case WorldId.Vossk:
                    work = VosskWorld.EnsureBuiltAsync();
                    lastError = () => VosskWorld.LastBuildError;
                    shortName = "Vossk";
                    break;
                case WorldId.Void:
                    work = VoidWorld.EnsureBuiltAsync();
                    lastError = () => VoidWorld.LastBuildError;
                    shortName = "Void";
                    break;
                case WorldId.Mars:
                    work = MarsWorld.EnsureBuiltAsync();
                    lastError = () => MarsWorld.LastBuildError;
                    shortName = "Martian Prime";
                    break;
                case WorldId.Nivelian:
                    work = NivelianWorld.EnsureBuiltAsync();
                    lastError = () => NivelianWorld.LastBuildError;
                    shortName = "Nivelian";
                    break;
                case WorldId.Midorian:
                    work = MidorianWorld.EnsureBuiltAsync();
                    lastError = () => MidorianWorld.LastBuildError;
                    shortName = "Midorian";
                    break;
                case WorldId.Pirate:
                    work = PirateWorld.EnsureBuiltAsync();
                    lastError = () => PirateWorld.LastBuildError;
                    shortName = "Pirate";
                    break;
                case WorldId.Octopod:
                    work = OctopodWorld.EnsureBuiltAsync();
                    lastError = () => OctopodWorld.LastBuildError;
                    shortName = "Octopod";
                    break;
                case WorldId.Grey:
                    work = GreyWorld.EnsureBuiltAsync();
                    lastError = () => GreyWorld.LastBuildError;
                    shortName = "Grey";
                    break;
                case WorldId.Bobolian:
                    work = BobolianWorld.EnsureBuiltAsync();
                    lastError = () => BobolianWorld.LastBuildError;
                    shortName = "Bobolian";
                    break;
                case WorldId.Ceti:
                    work = CetiWorld.EnsureBuiltAsync();
                    lastError = () => CetiWorld.LastBuildError;
                    shortName = "Ceti";
                    break;
                case WorldId.Leonid:
                    work = LeonidWorld.EnsureBuiltAsync();
                    lastError = () => LeonidWorld.LastBuildError;
                    shortName = "Leonid";
                    break;
                case WorldId.Occular:
                    work = OccularWorld.EnsureBuiltAsync();
                    lastError = () => OccularWorld.LastBuildError;
                    shortName = "Occular";
                    break;
                case WorldId.OldOnes:
                    work = OldOnesWorld.EnsureBuiltAsync();
                    lastError = () => OldOnesWorld.LastBuildError;
                    shortName = "Old Ones";
                    break;
                case WorldId.Kaamo:
                    work = KaamoWorld.EnsureBuiltAsync();
                    lastError = () => KaamoWorld.LastBuildError;
                    shortName = "Kaamo";
                    break;
                case WorldId.Water:
                    work = WaterWorld.EnsureBuiltAsync();
                    lastError = () => WaterWorld.LastBuildError;
                    shortName = "Water";
                    break;
                case WorldId.Vossk2:
                    work = Vossk2World.EnsureBuiltAsync();
                    lastError = () => Vossk2World.LastBuildError;
                    shortName = "Vossk";
                    break;
                case WorldId.Nivelian2:
                    work = Nivelian2World.EnsureBuiltAsync();
                    lastError = () => Nivelian2World.LastBuildError;
                    shortName = "Nivelian";
                    break;
                case WorldId.Midorian2:
                    work = Midorian2World.EnsureBuiltAsync();
                    lastError = () => Midorian2World.LastBuildError;
                    shortName = "Midorian";
                    break;
                case WorldId.Pirate2:
                    work = Pirate2World.EnsureBuiltAsync();
                    lastError = () => Pirate2World.LastBuildError;
                    shortName = "Pirate";
                    break;
                // 2026-12-12 (build #377 — Sol planet worlds):
                // the seven planets, same shape as Pirate2.
                case WorldId.Mercury:
                    work = MercuryWorld.EnsureBuiltAsync();
                    lastError = () => MercuryWorld.LastBuildError;
                    shortName = "Mercury";
                    break;
                case WorldId.Venus:
                    work = VenusWorld.EnsureBuiltAsync();
                    lastError = () => VenusWorld.LastBuildError;
                    shortName = "Venus";
                    break;
                case WorldId.Jupiter:
                    work = JupiterWorld.EnsureBuiltAsync();
                    lastError = () => JupiterWorld.LastBuildError;
                    shortName = "Jupiter";
                    break;
                case WorldId.Saturn:
                    work = SaturnWorld.EnsureBuiltAsync();
                    lastError = () => SaturnWorld.LastBuildError;
                    shortName = "Saturn";
                    break;
                case WorldId.Uranus:
                    work = UranusWorld.EnsureBuiltAsync();
                    lastError = () => UranusWorld.LastBuildError;
                    shortName = "Uranus";
                    break;
                case WorldId.Neptune:
                    work = NeptuneWorld.EnsureBuiltAsync();
                    lastError = () => NeptuneWorld.LastBuildError;
                    shortName = "Neptune";
                    break;
                case WorldId.Pluto:
                    work = PlutoWorld.EnsureBuiltAsync();
                    lastError = () => PlutoWorld.LastBuildError;
                    shortName = "Pluto";
                    break;
                case WorldId.Earth: // build #383
                    work = EarthWorld.EnsureBuiltAsync();
                    lastError = () => EarthWorld.LastBuildError;
                    shortName = "Earth";
                    break;
                default:
                    // Terran is always built; nothing to build.
                    break;
            }
            if (work == null)
            {
                if (mode == GalaxyTripBuildMode.Gates)
                {
                    BeginGateTrip(target);
                }
                else
                {
                    BeginKhadorTrip(target);
                }
                yield break;
            }
            yield return StartCoroutine(LoadingScreen.RunAsync(
                work, "Building the " + shortName + " homeworld…"));
            string buildError = (lastError != null ? lastError() : null) ?? LoadingScreen.LastError;
            if (buildError != null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Couldn't build the " + shortName + " homeworld ("
                        + buildError + ")", 8f);
                }
                JumpGateSystem.SetGateAutoTravel(false);
                yield break;
            }
            if (mode == GalaxyTripBuildMode.Gates)
            {
                BeginGateTrip(target);
            }
            else
            {
                BeginKhadorTrip(target);
            }
        }

        /// <summary>
        /// 2026-12-02 (Jesse): the second half of a cross-world
        /// trip. The autopilot supports one gate leg per
        /// engagement, so Leg 1 ends when the vehicle arrives in
        /// the destination world's space (ArriveAutopilot
        /// disengages there, still flying — no landing in space).
        /// This poll runs every frame the lock system runs: Leg 1
        /// done + in the destination space = flip CurrentWorld
        /// and engage Leg 2 (the destination Dusthaven, via the
        /// existing return-gate route); Leg 2 done + in the
        /// destination world = the trip is complete. Any other
        /// autopilot-off state (player took over, the gate didn't
        /// fire, death + respawn) cancels the trip — the corridor
        /// clamp's positional test (not the trip flag) is what
        /// keeps a player who took over mid-corridor from
        /// snapping back to the origin box.
        /// </summary>
        private void ResumeGalaxyTrip()
        {
            if (!galaxyTripArmed || controller == null)
            {
                return;
            }
            // Build #430: gate route — the prompt being open
            // means the ship reached the ring and is awaiting
            // the player's starred choice; legs chain through
            // AdvanceGateRouteAfterLeg instead of cancelling
            // after the first hop.
            if (galaxyTripMode == GalaxyTripMode.Gates
                && galaxyTripPhase == GalaxyPhase.Leg1
                && gateRouteStep != GateRouteStep.None)
            {
                if (HUD.IsCreated
                    && HUD.Instance.IsSystemGatePromptOpen)
                {
                    gateRouteStep = GateRouteStep.AwaitingChoice;
                    return;
                }
                // Build #443 (Jesse): a tapped gate choice
                // hides the prompt and starts the async jump
                // while the ship is still in this system.
                // That is not a cancel — wait for the jump
                // so the guidance survives to suggest the
                // next choice at the next system gate, hop
                // after hop, until the destination. CANCEL
                // starts no jump and still cancels below.
                // Build #496 (piece 4): also wait on the
                // watchdog-proof routine flag — a far hop
                // building an unvisited world for over 30 s
                // had jumpInProgress watchdog-cleared, and
                // this poll then read the still-running jump
                // as a cancelled prompt and killed the route.
                if (JumpGateSystem.IsJumpInProgress
                    || JumpGateSystem.IsJumpRoutineActive)
                {
                    return;
                }
                if (controller.IsAutopilotActive
                    || SpaceEnvironment.PlanetApproachActive)
                {
                    return;
                }
                if (AdvanceGateRouteAfterLeg())
                {
                    return;
                }
                // Destination space reached: fall through to
                // the shared Leg 1 -> Leg 2 arrival below.
            }
            if (controller.IsAutopilotActive)
            {
                return;
            }
            Vector3 pos = controller.transform.position;
            if (galaxyTripPhase == GalaxyPhase.Leg1)
            {
                if (GalaxyTravel.IsInWorldSpace(pos, galaxyTripTarget))
                {
                    // Arrived in the destination world's space:
                    // this is the new world now, before Leg 2
                    // routes (the clamp, the lists and the markers
                    // all read CurrentWorld).
                    // 2026-12-04 (build #105): the world switch
                    // is the one step here with no guard — if it
                    // throws, CurrentWorld stays Terran while the
                    // player stands in Vossk space, and the space
                    // clamp (which reads CurrentWorld) shoves them
                    // back into the Terran box: a silent bounce to
                    // Terran with no toast. Catch it, cancel the
                    // trip and name it instead.
                    try
                    {
                        GameManager.CurrentWorld = galaxyTripTarget;
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError("[TargetLockSystem] Galaxy trip world switch failed: "
                            + LoadingScreen.FormatError(e));
                        Debug.LogException(e);
                        // 2026-12-05 (build #145 — Void homeworld):
                        // no Void failures in the Vossk travel log
                        // (see BuildVoidThenTravel).
                        if (galaxyTripTarget != WorldId.Void)
                        {
                            VosskTravelLog.RecordTeleportFailure("GalaxyMap", galaxyTripTarget, e);
                        }
                        CancelGalaxyTrip();
                        if (HUD.IsCreated)
                        {
                            HUD.Instance.ShowMessage("Couldn't reach the "
                                + GalaxyTravel.DisplayName(galaxyTripTarget) + " ("
                                + LoadingScreen.FormatError(e) + ")", 8f);
                        }
                        return;
                    }
                    galaxyTripPhase = GalaxyPhase.Leg2;
                    if (galaxySubDestination
                        == GalaxySubDestination.SpaceArea)
                    {
                        // Build #417: space area is the end —
                        // stay flying in destination space.
                        CompleteGalaxyTrip();
                        return;
                    }
                    if (!EngageGalaxyLeg2())
                    {
                        // In the destination space but no pad
                        // route (should not happen — the world is
                        // built): the player is still in the new
                        // world, so the trip completes.
                        CompleteGalaxyTrip();
                    }
                    return;
                }
                CancelGalaxyTrip();
                return;
            }
            // Leg 2: autopilot off — arrived at the pad, or took
            // over after reaching the new world.
            if (GalaxyTravel.IsInWorldSpace(pos, galaxyTripTarget)
                || GalaxyTravel.IsInWorldGround(pos, galaxyTripTarget))
            {
                CompleteGalaxyTrip();
            }
            else
            {
                CancelGalaxyTrip();
            }
        }

        private bool EngageGalaxyLeg2()
        {
            return EngageGalaxyLeg2Sub();
        }

        private bool EngageGalaxyLeg2Ground()
        {
            // The destination world's Dusthaven garage, from the
            // live list (the list is world-filtered, and
            // CurrentWorld is already the target — set in
            // ResumeGalaxyTrip before this call). EngageStation
            // routes it the usual way: return gate → ground →
            // pad, auto-dock on arrival. The Kind filter is
            // load-bearing: the space dock and moon station carry
            // the same Dusthaven placeholder town.
            // 2026-12-05 (build #145 — Void homeworld): the Void
            // trip lands at the Void Dusthaven — there is no Void
            // moon station, so the placeholder check never fires
            // there (the Leg 2 route is the same return-gate
            // route in all three worlds).
            // 2026-12-08 (build #257 — three new worlds): the
            // Nivelian / Midorian / Pirate trips land at their
            // first ground towns (Nehébru / Var Hastra / Jack
            // Sparrow) — the same placeholder-town lookup, so
            // Leg 2 flies the return-gate route to the pad. Mars
            // was missing from this chain (its trips fell through
            // to Terran Dusthaven, matched no Mars station, and
            // ended in Mars space instead of flying Leg 2) — the
            // MarsDusthaven line fixes that latent gap in the same
            // chain; the Mars trip now lands at the Ares pad like
            // the other worlds.
            // Build #496 (piece 4): FirstTownFor covers every
            // world (generic planets and the named worlds
            // alike). The old hand chain defaulted Octopod /
            // Grey / Bobolian / Ceti / Leonid / Occular /
            // Old Ones / Kaamo / Water and the four copy
            // worlds to Terran Dusthaven, matched no station
            // there, and ended those trips in space instead
            // of flying Leg 2 to the pad.
            TownId dusthaven =
                WorldData.FirstTownFor(galaxyTripTarget);
            List<StationDestination> stations = BuildStationList();
            for (int i = 0; i < stations.Count; i++)
            {
                if (stations[i].Town == dusthaven
                    && stations[i].Kind == StationKind.Ground)
                {
                    return EngageStation(stations[i]);
                }
            }
            return false;
        }

        // Build #417 (Jesse): Leg 2 by sub destination.
        // PlanetGround keeps the pad route below (renamed
        // call); sky/station engage their own destinations.
        private bool EngageGalaxyLeg2Sub()
        {
            switch (galaxySubDestination)
            {
                case GalaxySubDestination.PlanetSky:
                    return EngageGalaxySky(galaxyTripTarget);
                case GalaxySubDestination.SpaceStation:
                    return EngageGalaxySpaceStation(galaxyTripTarget);
                default:
                    return EngageGalaxyLeg2Ground();
            }
        }

        private bool EngageGalaxySky(WorldId world)
        {
            StationDestination sky = new StationDestination
            {
                Name = GalaxyTravel.DisplayName(world) + " — Sky",
                Kind = StationKind.Sky,
                Position = GalaxyTravel.SpawnPadFor(world)
                    + new Vector3(0f, 300f, 0f),
                ArriveRadius = 25f,
                Town = WorldData.FirstTownFor(world),
                World = world,
                IsTargetRange = true
            };
            return EngageStation(sky);
        }

        private bool EngageGalaxySpaceStation(WorldId world)
        {
            Vector3 dockPos =
                StationMaterials.StationDockPositionFor(world);
            List<StationDestination> stations = BuildStationList();
            StationDestination best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < stations.Count; i++)
            {
                if (stations[i].Kind != StationKind.Space)
                {
                    continue;
                }
                float d = Vector3.Distance(stations[i].Position, dockPos);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = stations[i];
                }
            }
            if (best != null && bestDist <= 500f)
            {
                return EngageStation(best);
            }
            // No live station zone found: fly to the dock point.
            StationDestination synthetic = new StationDestination
            {
                Name = GalaxyTravel.DisplayName(world) + " Station",
                Kind = StationKind.Space,
                Position = dockPos,
                ArriveRadius = 25f,
                Town = WorldData.FirstTownFor(world),
                World = world,
                IsTargetRange = true
            };
            return EngageStation(synthetic);
        }

        // Build #417: sub trip on the planet you are already
        // on — no corridor/gate leg, engage directly.
        private void StartLocalSubTrip(WorldId target)
        {
            galaxyTripTarget = target;
            bool ok;
            switch (galaxySubDestination)
            {
                case GalaxySubDestination.PlanetSky:
                    ok = EngageGalaxySky(target);
                    break;
                case GalaxySubDestination.SpaceStation:
                    ok = EngageGalaxySpaceStation(target);
                    break;
                case GalaxySubDestination.SpaceArea:
                    ok = EngageStation(new StationDestination
                    {
                        Name = GalaxyTravel.DisplayName(target) + " — Space",
                        Kind = StationKind.Space,
                        Position = target == WorldId.BlackHole
                            ? BlackHoleArea.ArrivalPosition
                            : JumpGateSystem.SpaceArrivalPositionFor(target),
                        ArriveRadius = 25f,
                        Town = WorldData.FirstTownFor(target),
                        World = target,
                        IsTargetRange = true
                    });
                    break;
                default:
                    ok = EngageGalaxyLeg2Ground();
                    break;
            }
            galaxySubDestination = GalaxySubDestination.PlanetGround;
            if (!ok && HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("AUTOPILOT UNAVAILABLE", 1.5f);
            }
        }

        private void CompleteGalaxyTrip()
        {
            WorldId arrived = galaxyTripTarget;
            JumpGateSystem.SetGateGuidanceTarget(null); // build #430
            JumpGateSystem.SetGateAutoTravel(false);
            gateRouteStep = GateRouteStep.None;
            galaxyTripArmed = false;
            galaxyTripPhase = GalaxyPhase.None;
            GalaxyTravel.InTransit = false;
            // 2026-12-05 (build #145 — Void homeworld): clear
            // the trip's pair with the flag, so a stale pair can
            // never widen a later trip's clamp.
            GalaxyTravel.TransitFrom = WorldId.Terran;
            GalaxyTravel.TransitTo = WorldId.Vossk;
            // 2026-12-05 (build #145 — Void homeworld): no Void
            // arrivals in the Vossk travel log (see
            // BuildVoidThenTravel).
            // 2026-12-08 (build #295): a gate trip's arrival
            // was already logged as "Gate" by the ring routine
            // (JumpGateSystem.InterWorldJumpRoutine) — logging it
            // again here as "GalaxyMap" would double-log one
            // arrival. The welcome toast below still fires for
            // both modes (the ring toasted on entering the
            // target space; this one confirms the pad landing).
            if (arrived != WorldId.Void && galaxyTripMode != GalaxyTripMode.Gates)
            {
                VosskTravelLog.RecordArrived("GalaxyMap", arrived);
            }
            GameManager.CurrentWorld = arrived;
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(
                    "Welcome to the " + GalaxyTravel.DisplayName(arrived), 3f);
            }
            galaxyTripMode = GalaxyTripMode.None;
            galaxySubDestination = GalaxySubDestination.PlanetGround;
        }

        private void CancelGalaxyTrip()
        {
            JumpGateSystem.SetGateGuidanceTarget(null); // build #430
            JumpGateSystem.SetGateAutoTravel(false);
            gateRouteStep = GateRouteStep.None;
            galaxySubDestination = GalaxySubDestination.PlanetGround;
            galaxyTripArmed = false;
            galaxyTripPhase = GalaxyPhase.None;
            galaxyTripMode = GalaxyTripMode.None;
            GalaxyTravel.InTransit = false;
            // 2026-12-05 (build #145 — Void homeworld): clear
            // the trip's pair with the flag (see
            // CompleteGalaxyTrip) — a cancelled trip owns no
            // corridor, and the positional IsInCorridor test is
            // what protects a player who took over mid-corridor.
            GalaxyTravel.TransitFrom = WorldId.Terran;
            GalaxyTravel.TransitTo = WorldId.Vossk;
        }

        // ---------- HUD distance gauge + markers ----------

        private void UpdateLockHud()
        {
            if (!HUD.IsCreated)
            {
                return;
            }
            if (HasStationLock && controller != null && controller.IsAutopilotActive)
            {
                float dist = Vector3.Distance(transform.position, StationTargetPosition);
                if (dist > 10000f)
                {
                    // Build #406: a lock left over from another
                    // world (offset 20,000 m+) is stale — clear
                    // it instead of reading TARGET — 479,801 m.
                    HasStationLock = false;
                    ClearLockHud();
                    return;
                }
                HUD.Instance.SetTargetStatus(
                    "TARGET — " + StationTargetName + " " + FormatMetres(dist) + " m");
            }
            else if (HasGateLock)
            {
                float gateDist = Vector3.Distance(LockedGatePosition, transform.position);
                HUD.Instance.SetTargetStatus(
                    "TARGET — " + (LockedGateIsReturn
                        ? "Return Jumpgate" : SpaceGateDestinationName)
                    + " " + FormatMetres(gateDist) + " m");
            }
            else if (LockedNpc != null)
            {
                float dist = Vector3.Distance(
                    LockedNpc.transform.position, transform.position);
                string status = "TARGET — " + NpcLabel(LockedNpc)
                    + " " + FormatMetres(dist) + " m";
                // Build #415 (Jesse): a fitted scanner reveals
                // the locked NPC's cargo.
                if (EquipmentEffects.HasScanner())
                {
                    status += "  CARGO — "
                        + LockedNpc.ScannerCargoText();
                }
                // Build #415 (Jesse): Spectral Filter ST-X /
                // Omega adds lock-on info — target hull %.
                if (EquipmentEffects.SpectralTier() >= 2)
                {
                    VehicleHealth targetHealth = LockedNpc
                        .GetComponent<VehicleHealth>();
                    if (targetHealth != null
                        && targetHealth.MaxHealth > 0f)
                    {
                        status += "  HULL "
                            + Mathf.RoundToInt(100f
                                * targetHealth.Health
                                / targetHealth.MaxHealth) + "%";
                    }
                }
                HUD.Instance.SetTargetStatus(status);
            }
            else
            {
                ClearLockHud();
            }
        }

        private void ClearLockHud()
        {
            if (HUD.IsCreated)
            {
                HUD.Instance.SetTargetStatus(null);
            }
        }

        private static string FormatMetres(float metres)
        {
            return Mathf.RoundToInt(metres).ToString("N0");
        }

        private void UpdateStationMarker()
        {
            if (stationMarker == null)
            {
                return;
            }
            if (!HasStationLock)
            {
                stationMarker.SetActive(false);
                return;
            }
            stationMarker.transform.position = StationTargetPosition;
            float pulse = 1f + 0.2f * Mathf.Sin(markerPulseTime * 6f);
            stationMarker.transform.localScale = Vector3.one * 0.8f * pulse;
            stationMarker.SetActive(true);
        }

        private void UpdateNpcMarker()
        {
            if (npcMarker == null)
            {
                return;
            }
            if (HasGateLock)
            {
                // The red marker rides the locked gate, 20 m above
                // its centre — no collider lookup (the gate is a
                // trigger ring, not a vehicle).
                npcMarker.transform.position = LockedGatePosition + Vector3.up * 20f;
                float gatePulse = 1f + 0.15f * Mathf.Sin(markerPulseTime * 12f);
                npcMarker.transform.localScale = Vector3.one * 0.6f * gatePulse;
                npcMarker.SetActive(true);
                return;
            }
            if (LockedNpc == null)
            {
                npcMarker.SetActive(false);
                return;
            }
            // Rides just above the roofline, from the target's own
            // collider (same rule as the missile system's marker).
            BoxCollider box = LockedNpc.GetComponent<BoxCollider>();
            float height = 3f;
            if (box != null)
            {
                height = box.center.y + box.size.y * 0.5f + 1.2f;
            }
            npcMarker.transform.position =
                LockedNpc.transform.position + Vector3.up * height;
            float pulse = 1f + 0.15f * Mathf.Sin(markerPulseTime * 12f);
            npcMarker.transform.localScale = Vector3.one * 0.6f * pulse;
            npcMarker.SetActive(true);
        }
    }
}
