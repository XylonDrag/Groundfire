// Groundfire — moon station (2026-11-30, Jesse): a dockable
// garage on the moon's landing plain, mirroring the space dock
// (SpaceEnvironment.BuildStation + BuildDockZone).
//
// FIXED LAYOUT (shared with the moon-body and rover siblings —
// these numbers are the contract, not a guess): moon centre
// (8750, 0, 650), radius 350 m, top y = 350; flattened landing
// plain radius ~150 m; station centre at (8750, 350, 650). Space zone
// centre (8000, 250, 0); existing station at (8000, 250, 0) — ships
// dock at its centre (build #187; the old dock pad at (8000, 262, 0)
// is gone). The moon station centre is ~1000 m from the
// station centre.
//
// What this builds (code-built, same style as the space station):
//   - NO landing pad mesh (build #187 — Jesse): the old 30 m pad
//     disc + 8 dock lights are removed — ships dock at the
//     station centre itself, no coded round docking mesh. The
//     landing plain IS the landing surface (the pad never had a
//     collider; the vehicle always landed on the plain).
//   - Habitat dome + walkway off the centre, command tower with a
//     pulsing cyan beacon, 2 solar arrays, warm window strips.
//   - Dock = garage: a GarageZone at the station centre (Town =
//     Dusthaven — the space dock's placeholder, exactly like it;
//     see the TownId note below), default radius 25 m. INTERACT
//     opens the garage, autosaves and plays the "welcome home"
//     line via GarageZone itself — no per-station hook exists or
//     is needed.
//   - Findability: a 300 m faint cyan light column over the
//     centre (the ground jump gate's BuildLightColumn recipe), so
//     the station is visible from orbit, plus the pulsing tower
//     beacon.
//
// TOWNID — REUSED Dusthaven, deliberately (verified 2026-11-30
// against the live tree; do not "fix" this without re-checking):
//   - The space dock does exactly this (SpaceEnvironment.cs:
//     "any town works, the garage UI is identical everywhere").
//   - EconomyManager's per-town arrays are still sized [6]
//     (visitCounts / drifts) with guards — a 15th TownId would
//     get neutral 1.0 multipliers AND a Debug.LogWarning on every
//     TownMultiplier call (t > 5), while Dusthaven reuse gets the
//     real Dusthaven price column, no warnings. The OceanStations
//     stub's "grow to 14" note is the ocean agent's job and has
//     not landed (arrays still [6] — checked).
//   - GarageUI.TownName's default already returns "Dusthaven";
//     MissionData.TownName's default returns ToString() (safe);
//     VehicleData.IsStockedAt defaults to stocked everywhere.
//     A new TownId would need coherent edits in Enums,
//     WorldData.TownPos/TownBaseHeight, GarageUI, MissionData and
//     TargetLockSystem while the regions coordinator is editing
//     Enums.cs — all risk, no player-visible gain: the garage UI
//     is identical at every location and the moon has no
//     per-town stock or prices.
//   - Appending would be save-safe (SaveData.currentTown stores
//     the int), so this is a conservatism call, not a safety one.
//     If a MoonStation TownId ever lands, the only change needed
//     here is the one gz.Town assignment below.
//
// HANGAR ENVIRONMENT: the hangar interior is the same GLB
// everywhere (not rebuilt here). MoonDockEnvironment polls the
// player distance to the moon station centre and sets HangarView to Space
// while docked — in LateUpdate, not Update: the space station's
// StationDockEnvironment.Update resets Space -> Ground whenever
// the player is away from the space station, which would clobber the
// moon every frame; LateUpdate runs after all Updates, so near
// the moon station centre this poller re-asserts Space last. It resets only
// what it set (flag-guarded), so the two pollers never fight.
// HangarView.Hide also resets to Ground when the garage closes.
//
// AUTOPILOT: TargetLockSystem.BuildStationList enumerates the
// live GarageZone components, so the moon zone is picked up
// automatically — but the Dusthaven case classified every x >
// 4000 zone as "Space Station", which would have listed TWO
// "Space Station" entries and broken CycleStationLock's
// name-match advance. The Dusthaven case now checks proximity
// to MoonStation.PadPosition first (500 m cleanly separates
// the two stations, ~1000 m apart) and names it "Moon Station",
// Kind Space — the route is the space station's (ground gate,
// then a straight flight from the space arrival point).
//
// The station parts carry NO colliders (same as the space
// station): the sibling's landing plain is the drivable /
// landable surface, and nothing here may snag a rover or a
// landing vehicle.
//
// WIRING: the coordinator calls MoonStation.Ensure() (same
// pattern as SpaceEnvironment.Ensure from JumpGateSystem.Awake).
// Idempotent — calling it twice builds nothing twice.
using UnityEngine;

namespace Groundfire
{
    public class MoonStation : MonoBehaviour
    {
        // Shared fixed layout — see the header comment. The
        // moon-body sibling owns the terrain; these constants are
        // the station's half of the contract.
        // 2026-12-07 (build #251): the whole space layer moved
        // rigidly by (-9550, +550) — the old centre was
        // (8750, 0, 650) and the old pad (8750, 350, 650). Both
        // copies (here and SpaceEnvironment.MoonCentre) must move
        // together — they are the same numbers, expressed through
        // SpaceCenterX / SpaceCenterZ so they can never drift.
        public static readonly Vector3 MoonCentre = new Vector3(JumpGateSystem.SpaceCenterX + 750f, 0f, JumpGateSystem.SpaceCenterZ + 650f);
        public const float MoonRadius = 350f;
        public static readonly Vector3 PadPosition = new Vector3(JumpGateSystem.SpaceCenterX + 750f, 350f, JumpGateSystem.SpaceCenterZ + 650f);
        // 2026-12-06 (build #187): PadTopY is gone with the pad
        // disc — the plain (y 350) is the landing surface now.
        // PadPosition stays: it is the station centre (the dock
        // point), read by the DEST classifier, the radar and the
        // hangar-environment poller.

        // 2026-12-06 (build #174): the Vossk moon station is the
        // same station at the +20,000 m X offset — centre (19200,
        // 350, 1200). The build is all local parts, so only the
        // root position and the dock town change. Town =
        // VosskDusthaven (the real Vossk twin — TownPos,
        // GarageUI.TownName and MissionData.TownName all know it),
        // so the moon garage lists as "Moon Station — Vossk"
        // (DisplayTownName) and the Dusthaven placeholder
        // classifier in TargetLockSystem can tell it from the
        // Terran moon station centre by proximity.
        // 2026-12-07 (build #251): the old Vossk moon station
        // centre was (28750, 350, 650) — the whole space layer
        // moved rigidly by (-9550, +550).
        public static Vector3 MoonCentreFor(WorldId world)
        {
            return MoonCentre + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        public static Vector3 PadPositionFor(WorldId world)
        {
            return PadPosition + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        private static MoonStation instance;

        // 2026-12-02 (build 18): Awake runs synchronously inside
        // AddComponent, so EnsureVossk stages the world in
        // s_createWorld first and Awake consumes it (same pattern
        // as SpaceTraffic). The Terran instance is built by
        // JumpGateSystem.Awake with the default (Terran).
        private static WorldId s_createWorld = WorldId.Terran;
        private static bool s_vosskBuilt;

        /// <summary>Which world's moon this station sits on.</summary>
        public WorldId World { get; private set; }

        public static void EnsureVossk()
        {
            if (s_vosskBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Vossk;
            GameObject go = new GameObject("MoonStationVossk");
            go.AddComponent<MoonStation>();
            s_vosskBuilt = true;
        }

        // Own material instance for the tower beacon (never a
        // WorldMaterials.GetEmissive shared material — pulsing
        // one of those would pulse every window in the world
        // using that colour).
        private Material beaconMat;
        // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
        // the beacon is cyan in Terran, green in Vossk.
        private static Color BeaconColourFor(WorldId world)
        {
            return world == WorldId.Vossk
                ? new Color(0.3f, 1.9f, 0.6f)
                : new Color(0.4f, 1.8f, 2.2f);
        }

        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("MoonStation");
            instance = go.AddComponent<MoonStation>();
        }

        private void Awake()
        {
            World = s_createWorld;
            s_createWorld = WorldId.Terran;
            if (World == WorldId.Terran)
            {
                instance = this;
            }
            transform.position = PadPositionFor(World);
            BuildStation();
            BuildDockZone();
            gameObject.AddComponent<MoonDockEnvironment>();
        }

        private void OnDestroy()
        {
            if (World == WorldId.Terran && instance == this)
            {
                instance = null;
            }
        }

        private void Update()
        {
            // Pulse the tower beacon (own material instance —
            // see the field comment).
            if (beaconMat != null)
            {
                float pulse = 0.6f + 0.6f * (0.5f + 0.5f * Mathf.Sin(Time.time * 2.2f));
                beaconMat.SetColor("_EmissionColor", BeaconColourFor(World) * pulse);
            }
        }

        private void BuildStation()
        {
            // Same palette as the space station (2026-11-29
            // graphics pass: hull metallic 0.35, no reflection
            // probes anywhere — bright hulls read black otherwise).
            Material hull = WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.55f, 0.58f, 0.62f), World), 0.35f, 0.65f);
            Material hullDark = WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.25f, 0.28f, 0.32f), World), 0.3f, 0.6f);
            Material solar = WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.05f, 0.15f, 0.45f), World), 0.25f, 0.85f);
            Material windowMat = WorldMaterials.GetEmissive(WorldTheme.ThemeColor(new Color(1.6f, 1.28f, 0.64f), World), false);
            Material dockMat = WorldMaterials.GetEmissive(new Color(0.32f, 1.44f, 0.8f), false);

            // 2026-12-06 (build #187 — Jesse): NO landing pad
            // disc here any more. The old 30 m pad disc + its 8
            // green dock lights are removed — ships dock at the
            // station centre itself (the plain is the landing
            // surface). The dome, walkway, tower, solar arrays
            // and beacon column below are the station itself
            // and stay exactly where they were.

            // Habitat dome off the centre (west side), sunk 0.5 m so
            // its base meets the plain.
            AddPart(transform, PrimitiveType.Sphere, new Vector3(-30f, 4f, -14f),
                new Vector3(18f, 9f, 18f), hull, "HabitatDome");
            // Warm window strip on the dome's centre-facing side.
            AddPart(transform, PrimitiveType.Cube, new Vector3(-20.8f, 3f, -14f),
                new Vector3(0.4f, 1f, 8f), windowMat, "DomeWindowStrip");
            // Walkway from the dome to the centre.
            AddPart(transform, PrimitiveType.Cube, new Vector3(-16f, 0.5f, -7f),
                new Vector3(14f, 1f, 4f), hullDark, "Walkway");

            // Command tower (east side) + cab + antenna mast.
            AddPart(transform, PrimitiveType.Cube, new Vector3(24f, 9f, 16f),
                new Vector3(5f, 18f, 5f), hull, "CommandTower");
            AddPart(transform, PrimitiveType.Cube, new Vector3(24f, 19.5f, 16f),
                new Vector3(7f, 3f, 7f), hullDark, "TowerCab");
            AddPart(transform, PrimitiveType.Cylinder, new Vector3(24f, 24f, 16f),
                new Vector3(0.5f, 6f, 0.5f), hullDark, "AntennaMast");
            // Warm window strip on the tower's centre-facing side.
            AddPart(transform, PrimitiveType.Cube, new Vector3(21.3f, 12f, 16f),
                new Vector3(0.3f, 8f, 2.5f), windowMat, "TowerWindowStrip");
            // Pulsing cyan beacon on the mast top (own material).
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null)
            {
                beaconMat = new Material(lit);
                beaconMat.SetColor("_BaseColor", BeaconColourFor(World));
                beaconMat.EnableKeyword("_EMISSION");
                beaconMat.SetColor("_EmissionColor", BeaconColourFor(World));
            }
            AddPart(transform, PrimitiveType.Sphere, new Vector3(24f, 27.5f, 16f),
                new Vector3(1.8f, 1.8f, 1.8f),
                beaconMat != null ? beaconMat : dockMat, "TowerBeacon");

            // Solar arrays on short posts, either side of the centre.
            AddPart(transform, PrimitiveType.Cube, new Vector3(18f, 1.5f, -20f),
                new Vector3(1f, 3f, 1f), hullDark, "SolarPostNorth");
            AddPart(transform, PrimitiveType.Cube, new Vector3(18f, 3.2f, -20f),
                new Vector3(16f, 0.4f, 12f), solar, "SolarNorth");
            AddPart(transform, PrimitiveType.Cube, new Vector3(-18f, 1.5f, 20f),
                new Vector3(1f, 3f, 1f), hullDark, "SolarPostSouth");
            AddPart(transform, PrimitiveType.Cube, new Vector3(-18f, 3.2f, 20f),
                new Vector3(16f, 0.4f, 12f), solar, "SolarSouth");

            // Findability: 300 m faint cyan light column over the
            // centre (the ground jump gate's BuildLightColumn recipe —
            // same colour, same alpha), visible from orbit.
            GameObject column = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            column.name = "BeaconColumn";
            column.transform.SetParent(transform, false);
            column.transform.localPosition = new Vector3(0f, 150f, 0f);
            column.transform.localScale = new Vector3(6f, 150f, 6f);
            UnityEngine.Object.Destroy(column.GetComponent<Collider>());
            column.GetComponent<MeshRenderer>().sharedMaterial =
                JumpGateSystem.MakeTransparentUnlit(WorldTheme.ThemeColor(new Color(0.2f, 0.8f, 1.0f, 0.06f), World));
        }

        private static void AddPart(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat, string name)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;
            // No colliders: the landing plain is the drivable /
            // landable surface; station parts are visual only.
            UnityEngine.Object.Destroy(part.GetComponent<Collider>());
            part.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private void BuildDockZone()
        {
            // The station centre IS a garage: same GarageZone trigger as the
            // town garages (INTERACT to open, uniform roster).
            // Town = Dusthaven — the space dock's placeholder, see
            // the header note. Vossk: the Vossk twin (a real TownId
            // with a real TownPos), so the moon garage lists and
            // docks as Dusthaven — Vossk. Radius is the default
            // (WorldData.GarageRadius = 25 m) — do not override.
            GameObject zone = new GameObject(World == WorldId.Vossk ? "MoonStationDockZoneVossk" : "MoonStationDockZone");
            zone.transform.position = PadPositionFor(World);
            GarageZone gz = zone.AddComponent<GarageZone>();
            gz.Town = World == WorldId.Vossk ? TownId.VosskDusthaven : TownId.Dusthaven;
        }
    }

    /// <summary>
    /// Hangar environment hook for the moon station — the same
    /// polling pattern as the space agent's StationDockEnvironment
    /// and OceanBuilder.UpdateEnvironment, but in LateUpdate:
    /// StationDockEnvironment.Update resets Space -> Ground
    /// whenever the player is away from the space station, which
    /// would clobber the moon every frame; LateUpdate runs after
    /// all Updates, so near the moon station centre this
    /// re-asserts Space last. Resets only what it set (flag-guarded), so the two
    /// pollers never fight; HangarView.Hide also resets to Ground
    /// when the garage closes. The hangar interior itself is the
    /// same GLB everywhere — this only records WHERE the garage
    /// is, so the outside view shows space traffic.
    /// </summary>
    public class MoonDockEnvironment : MonoBehaviour
    {
        private bool setSpace;
        private WorldId world;

        private void Awake()
        {
            // The station this is attached to already set its World
            // in its own Awake (this component is added by
            // MoonStation.Awake, after World is set) — read it from
            // the sibling component on the same GameObject.
            MoonStation station = GetComponent<MoonStation>();
            world = station != null ? station.World : WorldId.Terran;
        }

        private void LateUpdate()
        {
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return;
            }
            Vector3 p = GameManager.Instance.PlayerVehicle.transform.position;
            if (Vector3.Distance(p, MoonStation.PadPositionFor(world)) <= WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer())
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Space);
                setSpace = true;
            }
            else if (setSpace)
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Ground);
                setSpace = false;
            }
        }
    }
}
