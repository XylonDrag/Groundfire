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
    /// past the last one clears the lock. The lock holds by RANGE,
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
    /// STATION LOCK / AUTOPILOT (AUTO button / Y in the editor):
    /// taps cycle the stations nearest-first — the three towns, the
    /// oil rig, the sky station, the water station, and the space
    /// station — and engage the autopilot in VehicleController at
    /// once. The vehicle takes off if needed and flies the route:
    /// ground towns and the rig via a 150 m cruise point (clears
    /// the 120 m hero towers), the sky station up to its 200 m pad,
    /// the water station down through the trench mouth into a dive,
    /// the space station via the jump gate at (0, 300, 0) — and
    /// back through the return gate when the player is already in
    /// space and picks a ground station. Arrival lands the vehicle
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

        private static TargetLockSystem instance;
        public static TargetLockSystem Instance { get { return instance; } }

        /// <summary>The locked NPC, or null. Read by the missile
        /// system and the gun's aim assist (the turrets ignore it —
        /// nearest hostile only).</summary>
        public NpcAI LockedNpc { get; private set; }

        public bool HasNpcLock { get { return LockedNpc != null; } }

        /// <summary>Station lock: display name of the autopilot
        /// destination ("Dusthaven", "Sky Station", …).</summary>
        public string StationTargetName { get; private set; }

        /// <summary>Station lock: final waypoint (the garage / pad /
        /// dock itself) — the distance gauge measures to this.</summary>
        public Vector3 StationTargetPosition { get; private set; }

        public bool HasStationLock { get; private set; }

        private enum StationKind { Ground, Sky, Water, Space }

        private sealed class StationDestination
        {
            public string Name;
            public StationKind Kind;
            // The garage zone centre itself (the trigger the player
            // drives/flys into) — the autopilot's final waypoint.
            public Vector3 Position;
            public float ArriveRadius;
        }

        /// <summary>
        /// The seven autopilot destinations, discovered from the
        /// live GarageZone components — the same triggers that open
        /// the garage, so the autopilot always aims at the real
        /// pad, never a stale constant. Rebuilt on every AUTO tap
        /// (7 objects; the zones are all built by then). The space
        /// dock's zone carries Town = Dusthaven (placeholder), so it
        /// is classified by POSITION (x &gt; 4000 = space), not by
        /// TownId. Names are unique across the seven.
        /// </summary>
        private static List<StationDestination> BuildStationList()
        {
            List<StationDestination> list = new List<StationDestination>();
            GarageZone[] zones = FindObjectsByType<GarageZone>(FindObjectsSortMode.None);
            for (int i = 0; i < zones.Length; i++)
            {
                GarageZone zone = zones[i];
                if (zone == null)
                {
                    continue;
                }
                Vector3 pos = zone.transform.position;
                StationDestination dest = new StationDestination
                {
                    Position = pos,
                    ArriveRadius = zone.Radius
                };
                if (pos.x > 4000f)
                {
                    dest.Name = "Space Station";
                    dest.Kind = StationKind.Space;
                }
                else
                {
                    switch (zone.Town)
                    {
                        case TownId.Dusthaven:
                            dest.Name = "Dusthaven";
                            dest.Kind = StationKind.Ground;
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
                        default: // WaterStation
                            dest.Name = "Water Station";
                            dest.Kind = StationKind.Water;
                            break;
                    }
                }
                list.Add(dest);
            }
            return list;
        }

        private VehicleController controller;
        private int stationCycleIndex = -1;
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
            instance = this;
            BuildStationMarker();
            BuildNpcMarker();
        }

        private void OnDestroy()
        {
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
            ClearLockHud();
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

        private void Update()
        {
            markerPulseTime += Time.deltaTime;
            if (controller == null)
            {
                controller = GameManager.Instance != null
                    ? GameManager.Instance.PlayerVehicle
                    : null;
            }
            if (controller == null)
            {
                ClearNpcLock(false);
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
                ClearStationLock(false);
                ClearLockHud();
                UpdateNpcMarker();
                UpdateStationMarker();
                return;
            }

            ValidateNpcLock();
            SyncStationLock();
            if (!DialogueUI.IsDialogueOpen
                && (GarageUI.Instance == null || !GarageUI.Instance.IsOpen))
            {
                if (InputProvider.LockPressed)
                {
                    CycleNpcLock();
                }
                if (InputProvider.AutoPressed)
                {
                    CycleStationLock();
                }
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
        /// </summary>
        private void CycleNpcLock()
        {
            NpcSpawner spawner = NpcSpawner.Instance;
            if (spawner == null)
            {
                return;
            }
            List<NpcAI> npcs = spawner.GetLiveNpcs();
            Vector3 myPos = transform.position;
            List<NpcAI> inRange = new List<NpcAI>(npcs.Count);
            for (int i = 0; i < npcs.Count; i++)
            {
                NpcAI npc = npcs[i];
                if (npc == null)
                {
                    continue;
                }
                if (Vector3.Distance(npc.transform.position, myPos) > NpcLockRange)
                {
                    continue;
                }
                inRange.Add(npc);
            }
            inRange.Sort(delegate (NpcAI a, NpcAI b)
            {
                float da = Vector3.Distance(a.transform.position, myPos);
                float db = Vector3.Distance(b.transform.position, myPos);
                return da.CompareTo(db);
            });
            if (inRange.Count == 0)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("NO TARGETS IN RANGE", 1.5f);
                }
                return;
            }
            if (LockedNpc == null)
            {
                LockedNpc = inRange[0];
            }
            else
            {
                int index = inRange.IndexOf(LockedNpc);
                if (index < 0)
                {
                    LockedNpc = inRange[0];
                }
                else if (index + 1 < inRange.Count)
                {
                    LockedNpc = inRange[index + 1];
                }
                else
                {
                    ClearNpcLock(true);
                    return;
                }
            }
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("TARGET — " + NpcLabel(LockedNpc), 1.5f);
            }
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
                // Still in the spawner's live list — a despawned
                // NPC (removed from the list, object not yet
                // destroyed) must not hold the lock.
                NpcSpawner spawner = NpcSpawner.Instance;
                valid = spawner == null || spawner.GetLiveNpcs().Contains(LockedNpc);
            }
            if (valid)
            {
                valid = Vector3.Distance(
                    LockedNpc.transform.position, transform.position)
                    <= NpcLockBreakRange;
            }
            if (!valid)
            {
                ClearNpcLock(true);
            }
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
        /// station the autopilot disengages.
        /// </summary>
        private void CycleStationLock()
        {
            if (controller == null)
            {
                return;
            }
            List<StationDestination> stations = BuildStationList();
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
            EngageStation(stations[stationCycleIndex]);
        }

        private void EngageStation(StationDestination station)
        {
            if (controller == null)
            {
                return;
            }
            bool startInSpace = JumpGateSystem.IsInSpace;
            Vector3[] waypoints = BuildWaypoints(station, startInSpace, controller.IsDiving,
                controller.transform.position.y);
            int gateIndex = -1;
            bool gateExpectSpace = true;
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
            controller.EngageAutopilot(waypoints, station.ArriveRadius, gateIndex, gateExpectSpace);
            if (!controller.IsAutopilotActive)
            {
                return;
            }
            HasStationLock = true;
            StationTargetName = station.Name;
            StationTargetPosition = waypoints[waypoints.Length - 1];
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("AUTOPILOT — " + station.Name, 2f);
            }
        }

        /// <summary>
        /// The route for a station. Ground towns + the rig fly via
        /// a cruise point 150 m above the pad (clears the 120 m
        /// hero towers) then 14 m over it to descend; the sky
        /// station climbs to 15 m over its 200 m pad then onto it;
        /// the water station flies to the surface at the trench
        /// mouth (-150, 5, -710), swims south at shallow depth to a
        /// column waypoint over the pad (-150, -20, -950), then
        /// drops straight down the 10 km shaft to the -9998 m pad
        /// (the dive engages when the vehicle enters the water over
        /// the trench; the vertical drop is the DIVE button's
        /// autopilot form — see VehicleController UpdateAutopilot).
        /// Already diving, the route goes to a column waypoint over
        /// the pad at the player's current depth (clamped to
        /// -9990..-20 m) and then straight down. The space station
        /// goes via the ground gate, or straight to the dock when
        /// already in space. A ground station picked while in space
        /// is prefixed with the return gate. The final waypoint is
        /// always the station's own garage-zone centre.
        /// </summary>
        private static Vector3[] BuildWaypoints(StationDestination station, bool startInSpace, bool startDiving, float currentY)
        {
            List<Vector3> points = new List<Vector3>();
            if (station.Kind != StationKind.Space && startInSpace)
            {
                points.Add(JumpGateSystem.ReturnGatePosition);
            }
            switch (station.Kind)
            {
                case StationKind.Ground:
                    points.Add(station.Position + new Vector3(0f, 150f, 0f));
                    points.Add(station.Position + new Vector3(0f, 14f, 0f));
                    break;
                case StationKind.Sky:
                    points.Add(station.Position + new Vector3(0f, 15f, 0f));
                    break;
                case StationKind.Water:
                    // 2026-11-30 (Jesse): DIVE button, autopilot
                    // form — the route puts a column waypoint over
                    // the pad first, then the pad itself: from the
                    // column the autopilot drops straight down the
                    // 10 km shaft (see VehicleController
                    // UpdateAutopilot) instead of yo-yoing at the
                    // 30° pitch cap. From the surface the column is
                    // at -20 m (entered via the trench mouth);
                    // already diving, it is at the player's current
                    // depth (clamped to -9990..-20 m).
                    if (!startDiving)
                    {
                        points.Add(new Vector3(-150f, 5f, -710f));
                        points.Add(new Vector3(-150f, -20f, -950f));
                    }
                    else
                    {
                        float columnY = Mathf.Clamp(currentY, -9990f, -20f);
                        points.Add(new Vector3(-150f, columnY, -950f));
                    }
                    break;
                default: // Space
                    if (!startInSpace)
                    {
                        points.Add(JumpGateSystem.GroundGatePosition);
                    }
                    break;
            }
            points.Add(station.Position);
            return points.ToArray();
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
            if (toast && hadLock && HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("AUTOPILOT OFF", 1.5f);
            }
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
                HUD.Instance.SetTargetStatus(
                    "TARGET — " + StationTargetName + " " + FormatMetres(dist) + " m");
            }
            else if (LockedNpc != null)
            {
                float dist = Vector3.Distance(
                    LockedNpc.transform.position, transform.position);
                HUD.Instance.SetTargetStatus(
                    "TARGET — " + NpcLabel(LockedNpc) + " " + FormatMetres(dist) + " m");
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
