// NpcSpawner.cs — Groundfire (Android-only vertical slice)
// Spawns and tracks neutral NPC traffic (50 ground + 150 air, incl. 12
// drive-only and 100 extra neutral air) and the police response squad
// (up to 3 DeLorean police cars).
//
// VOID (2026-12-05, build #149 — Void homeworld): the Void instance
// is the same spawner with a different population — ONLY Void ships
// (Gof2VoidX + Jesse's VoidCarrierV2, VoidNecro, VoidCommandShip),
// ALL hostile from spawn, on land, in the air AND in space (12
// extra space NPCs around the Void station — there is no hostile
// space-NPC mechanism in Terran/Vossk to reuse: air NPCs clamp to
// the land rect and SpaceTraffic is ambient, so the space
// population is a new NpcAI mode, IsSpaceNpc). NO water NPCs (the
// seas are lava), NO police (no Midorian marshals in Void), NO
// raider roll (a Void NPC is already hostile — the roll would add
// raider bounties, not hostility). Ground NPCs never drive into
// the lava (NpcAI.MoveInDirection guards the step). The Void
// population simulates only while CurrentWorld == Void (the #121
// presence-gate pattern, same as Vossk) and clears on leaving.
//
// 2026-12-08 (build #255, Jesse): Vossk has the same space
// mechanism now — 40 neutral Vossk ships around the Vossk
// station, all six Vossk ships (PickVosskShipId), neutral until
// the player destroys one, then they ALL attack (space included,
// TriggerVosskRetaliation). Terran/Mars still have no space NPCs.
//
// ROSTER (Jesse, 2026-11-29): neutral NPCs use RANDOM vehicles from
// the garages. The roster is NOT hardcoded: at spawn time the spawner
// enumerates the VehicleId enum and keeps every id that has a real
// VehicleData table entry, so every vehicle Jesse adds is
// automatically in the mix — including the DeLorean police car, which
// is a garage vehicle too (a police-car neutral NPC is just another
// skin: it follows the 3-hit rule, and destroying it while neutral
// still calls the police). If the garagevehicles build adds a new id
// without a VehicleData entry yet, it is skipped until the entry
// lands; if it adds the entry without a VehicleBuilder branch, the
// NPC builds as a Mammoth (wrong mesh, right stats) — that is
// garagevehicles work, not NPC work.
//
// POLICE (Jesse, 2026-11-29): when the player destroys a NEUTRAL NPC
// (0–2 hits, never hostile), 3 police cars spawn after a 4 s delay,
// arrive hostile, fly, chase and shoot back. Destroying an
// already-hostile NPC is self-defence and calls no police; destroyed
// police call no more police; only one response runs at a time. The
// police give up when ALL of them are >450 m from the player for
// 10 s ("You lost the police"). While the player drives the police
// car, the trigger is suppressed entirely and police already present
// stand down (PlayerIsDrivingPoliceCar — see below); regular
// provoked NPCs still attack in that case.
//
// NPCs are ambient: no state is saved, no rewards are paid, no
// mission is advanced. Destroyed / far-away NPCs respawn as fresh
// neutral ones 20 s later.
//
// Android scope (DESIGN.md, scope change 2026-11-27): this script
// reads NO input, contains NO platform checks, NO desktop key hints
// and NO #if UNITY_ANDROID / #if UNITY_EDITOR branches.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public class NpcSpawner : MonoBehaviour
    {
        private static readonly Dictionary<WorldId, NpcSpawner> s_instances =
            new Dictionary<WorldId, NpcSpawner>();
        public static NpcSpawner Instance
        {
            get { return InstanceFor(WorldId.Terran); }
        }

        public static NpcSpawner InstanceFor(WorldId world)
        {
            NpcSpawner found;
            return s_instances.TryGetValue(world, out found) ? found : null;
        }

        /// <summary>Build #422: generic per-world spawner ensure
        /// (Void incursions can fall on any planet, including one
        /// whose population spawner was never created).</summary>
        public static NpcSpawner EnsureFor(WorldId world)
        {
            NpcSpawner existing = InstanceFor(world);
            if (existing != null)
            {
                return existing;
            }
            s_createWorld = world;
            GameObject go = new GameObject("NpcSpawner" + world);
            go.AddComponent<NpcSpawner>();
            return InstanceFor(world);
        }

        /// <summary>Build #422 (Jesse): one Void incursion ship —
        /// a real Void hull (PickVoidShipId), flying, hostile from
        /// spawn, emerging at the wormhole point. Counts in the
        /// owning world's population like any raider.</summary>
        public GameObject SpawnVoidIncursionNpc(Vector3 spawnPosition)
        {
            VehicleId id = PickVoidShipId();
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(id, false);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NpcSpawner] Void incursion build failed for "
                    + id + " (skipped): " + e.Message);
                return null;
            }
            if (npcObject == null)
            {
                return null;
            }
            npcObject.name = "VoidIncursion_" + id.ToString();
            npcObject.transform.position = spawnPosition;
            npcObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);
            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
            {
                npcAI = npcObject.AddComponent<NpcAI>();
            }
            npcAI.Setup(spawnPosition, true, false, id,
                NpcAI.HullForNpcVehicle(id),
                NpcAI.HostileDamageFraction * PlayerMaxHealth());
            npcAI.ApplyDarkGlow(World);
            npcAI.SetFaction(FactionId.Voids);
            npcAI.OwningSpawner = this;
            // Build #470 (Jesse): mark as an incursion ship so
            // destroying it pays 500 cr (NpcAI.Die). Regular
            // Void-world spawns never call this.
            npcAI.MarkVoidIncursion();
            npcAI.StartHostile();
            activeNpcs.Add(npcAI);
            if (garageHidden)
            {
                HideNpcRenderers(npcAI);
            }
            return npcObject;
        }

        /// <summary>Build #516 (Jesse 2026-12-24): one Black
        /// Hole incursion fighter — an alien ID4 craft, flying,
        /// hostile from spawn, emerging at the portal point,
        /// firing purple energy plasma blasts. Same incursion
        /// marking as the Void ships, so destroying it pays
        /// the same 500 cr (Jewel's call, flagged).</summary>
        public GameObject SpawnBlackHoleIncursionNpc(
            Vector3 spawnPosition)
        {
            VehicleId id = VehicleId.AlienFighterID4;
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(id, false);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NpcSpawner] Black Hole "
                    + "incursion build failed (skipped): "
                    + e.Message);
                return null;
            }
            if (npcObject == null)
            {
                return null;
            }
            npcObject.name = "BlackHoleIncursion_ID4";
            npcObject.transform.position = spawnPosition;
            npcObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);
            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
            {
                npcAI = npcObject.AddComponent<NpcAI>();
            }
            npcAI.Setup(spawnPosition, true, false, id,
                NpcAI.HullForNpcVehicle(id),
                NpcAI.HostileDamageFraction * PlayerMaxHealth());
            npcAI.ApplyDarkGlow(World);
            npcAI.SetFaction(FactionId.Voids);
            npcAI.MarkBlackHoleAlien();
            npcAI.OwningSpawner = this;
            npcAI.MarkVoidIncursion();
            npcAI.StartHostile();
            activeNpcs.Add(npcAI);
            if (garageHidden)
            {
                HideNpcRenderers(npcAI);
            }
            return npcObject;
        }


        /// <summary>v657 (Jesse): one pirate space-incursion
        /// ship — a real pirate hull (PickPirateShipId), space
        /// NPC mode, hostile from spawn. Same incursion marking
        /// as the Void ships, so destroying it pays 500 cr.</summary>
        public GameObject SpawnPirateIncursionNpc(Vector3 spawnPosition)
        {
            VehicleId id = PickPirateShipId();
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(id, false);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NpcSpawner] Pirate incursion build failed for "
                    + id + " (skipped): " + e.Message);
                return null;
            }
            if (npcObject == null)
            {
                return null;
            }
            npcObject.name = "PirateIncursion_" + id.ToString();
            npcObject.transform.position = spawnPosition;
            npcObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);
            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
            {
                npcAI = npcObject.AddComponent<NpcAI>();
            }
            npcAI.Setup(spawnPosition, true, false, id,
                NpcAI.HullForNpcVehicle(id),
                NpcAI.HostileDamageFraction * PlayerMaxHealth());
            npcAI.SetFaction(FactionId.Pirates);
            npcAI.OwningSpawner = this;
            npcAI.MarkSpaceNpc();
            npcAI.ApplyDarkGlow(World);
            npcAI.MarkVoidIncursion();
            npcAI.StartHostile();
            activeSpaceNpcs.Add(npcAI);
            if (garageHidden)
            {
                HideNpcRenderers(npcAI);
            }
            return npcObject;
        }

        /// Build #518 (Jesse 2026-12-24): one mission ship —
        /// escort freighter, pirate attacker, space-waste
        /// chunk (practice hull), stranded rescue ship.
        /// Same build/setup path as the incursion spawns.
        public GameObject SpawnMissionNpc(VehicleId id,
            Vector3 spawnPosition, FactionId faction, bool hostile,
            bool practice, float hullScale)
        {
            // Build #527 (v519, Jesse): mission NPCs are
            // outside the boss area, so the Void Dragon can
            // never spawn as one — substitute a regular Void
            // hull if a caller ever asks for it.
            if (id == VehicleId.VoidDragonBossShip)
            {
                Debug.LogWarning("[NpcSpawner] Void Dragon mission "
                    + "NPC substituted with a Void hull "
                    + "(boss-area boss NPC only).");
                id = PickVoidShipId();
            }
            // Build #529 (Jesse): the Terran aircraft carrier
            // only appears in space.
            // Build #530 (v522, Jesse): "Also the freighters
            // and battleships should be space only as well" —
            // every capital hull (freighters 392-395,
            // battleships 396-397, carrier 398) is space-only
            // as an NPC. A mission ship asked for one outside
            // space gets a regular faction ship instead, so
            // the mission still has a ship to escort/rescue.
            if (IsSpaceOnlyCapital(id)
                && !JumpGateSystem.IsInSpace)
            {
                Debug.LogWarning("[NpcSpawner] Capital mission "
                    + "NPC " + id + " substituted with a faction "
                    + "ship (freighters/battleships/carrier are "
                    + "space-only).");
                id = PickFactionShipId(World);
            }
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(id, false);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NpcSpawner] Mission build failed for "
                    + id + " (skipped): " + e.Message);
                return null;
            }
            if (npcObject == null) return null;
            npcObject.name = "Mission_" + id.ToString();
            npcObject.transform.position = spawnPosition;
            npcObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);
            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
                npcAI = npcObject.AddComponent<NpcAI>();
            npcAI.Setup(spawnPosition, true, false, id,
                NpcAI.HullForNpcVehicle(id) * Mathf.Max(0.05f, hullScale),
                NpcAI.HostileDamageFraction * PlayerMaxHealth());
            npcAI.SetFaction(faction);
            npcAI.OwningSpawner = this;
            // Build #529 (Jesse: Vex not seen in the battle):
            // mission ships are exempt from the generic hostile
            // far-despawn (300 m / 30 s) -- they spawn at their
            // marker wherever the player is and must still be
            // there when he travels to them.
            npcAI.MarkMissionNpc();
            if (practice) npcAI.MarkPracticeTarget();
            if (hostile) npcAI.StartHostile();
            activeNpcs.Add(npcAI);
            if (garageHidden) HideNpcRenderers(npcAI);
            AttachTerranCarrierDockZone(npcObject, id);
            return npcObject;
        }

        /// <summary>v683 (Jesse 2027-01-02): "the user should
        /// be able to land onto the carrier and dock in its
        /// hangar" -- a roaming NPC Terran carrier (space
        /// traffic flagship, or a space mission escort)
        /// carries the same dock zone as the static dockable
        /// carrier (SpaceEnvironment.BuildTerranCarrierDock):
        /// same 140 m reach covering the 216 m hull/deck,
        /// same "Terran Carrier" hangar, stock/storage/saves
        /// sharing the station twin town. The zone rides the
        /// carrier (child of its root), is space-only, and is
        /// ManualDockOnly -- the carrier crosses the player's
        /// path in traffic, so a fly-past within reach prompts
        /// but never auto-docks; landing on it and tapping
        /// INTERACT (or DOCK) opens the hangar. No collision
        /// with the hull either
        /// (VehicleController.IsTerranCarrierCollider), so the
        /// deck can actually be landed on. The zone is
        /// destroyed with the carrier; GarageZone.OnDestroy
        /// clears the inside counter.</summary>
        private void AttachTerranCarrierDockZone(
            GameObject npcObject, VehicleId id)
        {
            if (id != VehicleId.Gof2TerranCarrier
                || npcObject == null)
            {
                return;
            }
            GameObject zoneObject = new GameObject(
                "TerranCarrierDockZone");
            zoneObject.transform.SetParent(
                npcObject.transform, false);
            zoneObject.transform.localPosition = Vector3.zero;
            GarageZone zone =
                zoneObject.AddComponent<GarageZone>();
            zone.Town = World == WorldId.Earth
                ? TownId.EarthDusthaven : TownId.Dusthaven;
            zone.Radius =
                SpaceEnvironment.TerranCarrierDockRadius;
            zone.DockLabel = "Terran Carrier";
            zone.SpaceOnlyDock = true;
            zone.ManualDockOnly = true;
        }

        /// Build #518: the GoF2 freighter of a world's
        /// faction (Terran/Vossk/Nivelian/Midorian; other
        /// worlds get the Midorian freighter — GoF2 has no
        /// pirate/other-faction freighter hull).
        public static VehicleId PickFreighterId(WorldId world)
        {
            switch (WorldMaterials.FactionBuildingKind(world))
            {
                case "Terran":
                case "Colonial":
                    return VehicleId.Gof2TerranFreighter;
                case "Vossk":
                    return VehicleId.Gof2VosskFreighter;
                case "Nivelian":
                    return VehicleId.Gof2NivelianFreighter;
                default:
                    return VehicleId.Gof2MidorianFreighter;
            }
        }

        /// Build #518: GoF2 battleships exist only for
        /// Terran and Vossk in the game data.
        public static VehicleId PickBattleshipId(WorldId world)
        {
            return WorldMaterials.FactionBuildingKind(world) == "Vossk"
                ? VehicleId.Gof2VosskBattleship
                : VehicleId.Gof2TerranBattleship;
        }

        /// Build #530 (v522, Jesse): capital hulls — the
        /// four GoF2 freighters, both battleships and the
        /// Terran carrier — only appear in space as NPCs
        /// (the carrier rule from build #529, extended to
        /// freighters and battleships). Player purchase/
        /// ownership/flying one himself is unchanged.
        public static bool IsSpaceOnlyCapital(VehicleId id)
        {
            return Gof2ShipSpecs.IsCapital(id);
        }

        /// Build #530: a regular (non-capital) ship of a
        /// world's faction — the substitute wherever a
        /// capital was asked for outside space.
        public static VehicleId PickFactionShipId(WorldId world)
        {
            switch (WorldMaterials.FactionBuildingKind(world))
            {
                case "Terran":
                case "Colonial":
                    return PickTerranShipId();
                case "Vossk":
                    return PickVosskShipId();
                case "Nivelian":
                    return PickNivelianShipId();
                case "Void":
                    return PickVoidShipId();
                default:
                    return PickMidorianShipId();
            }
        }

        /// Build #519: Terran carrier flagship for Terran/
        /// Colonial escort missions; other worlds keep
        /// their faction freighter.
        /// Build #529 (Jesse): "The Terran aircraft carrier
        /// should only appear in space."
        /// Build #530 (Jesse): freighters and battleships
        /// are space-only too. Board escort missions run in
        /// planet sky (y=260, town to town), so they now
        /// escort a regular faction ship; a capital is only
        /// picked for an escort that is actually in space
        /// (Terran/Colonial: carrier, other factions: their
        /// freighter), and otherwise capitals appear as
        /// faction space traffic (SpawnSpaceNpc).
        public static VehicleId PickEscortId(WorldId world,
            bool inSpace = false)
        {
            if (!inSpace)
            {
                return PickFactionShipId(world);
            }
            string kind = WorldMaterials.FactionBuildingKind(world);
            return (kind == "Terran" || kind == "Colonial")
                ? VehicleId.Gof2TerranCarrier
                : PickFreighterId(world);
        }

        public static FactionId FactionForWorld(WorldId world)
        {
            switch (WorldMaterials.FactionBuildingKind(world))
            {
                case "Terran":
                case "Colonial":
                    return FactionId.TerranFederation;
                case "Vossk":
                    return FactionId.VosskEmpire;
                case "Nivelian":
                    return FactionId.NivelianRepublic;
                case "Void":
                    return FactionId.Voids;
                default:
                    return FactionId.MidorianConfederation;
            }
        }

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): one
        // population per world. Awake runs synchronously inside
        // AddComponent, so EnsureVossk stages the world in
        // s_createWorld first and Awake consumes it (same pattern as
        // MoonNpcSpawner). The Terran instance is built by
        // GameManager.Start with the default (Terran).
        private static WorldId s_createWorld = WorldId.Terran;

        /// <summary>Which world's ground/air population this spawns.</summary>
        public WorldId World { get; private set; }

        public static void EnsureVossk()
        {
            if (InstanceFor(WorldId.Vossk) != null)
            {
                return;
            }
            s_createWorld = WorldId.Vossk;
            GameObject go = new GameObject("NpcSpawnerVossk");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-05 (build #149 — Void homeworld): creates
        /// the Void instance (same pattern as EnsureVossk).
        /// Called by the VoidWorld NPCs step; idempotent.
        /// The population itself is presence-gated in Update
        /// and only seeds once the player is in the Void world.
        /// </summary>
        public static void EnsureVoid()
        {
            if (InstanceFor(WorldId.Void) != null)
            {
                return;
            }
            s_createWorld = WorldId.Void;
            GameObject go = new GameObject("NpcSpawnerVoid");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-06 (build #186 — Martian Prime): creates the
        /// Mars instance (same pattern as EnsureVossk / EnsureVoid).
        /// Called by the MarsWorld NPCs step; idempotent. The
        /// population itself is presence-gated in Update and only
        /// seeds once the player is in the Mars world. Terran
        /// template: neutral NPCs, police respond, no water NPCs
        /// (no ocean), no space NPCs (Terran/Vossk have none
        /// either — their space traffic is the ambient
        /// SpaceTraffic population).
        /// </summary>
        public static void EnsureMars()
        {
            if (InstanceFor(WorldId.Mars) != null)
            {
                return;
            }
            s_createWorld = WorldId.Mars;
            GameObject go = new GameObject("NpcSpawnerMars");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-08 (build #257 — Nivelian Home World): creates
        /// the Nivelian instance (same pattern as EnsureVossk /
        /// EnsureVoid / EnsureMars). Called by the NivelianWorld
        /// NPCs step; idempotent. The population itself is
        /// presence-gated in Update and only seeds once the player
        /// is in the Nivelian world.
        /// </summary>
        public static void EnsureNivelian()
        {
            if (InstanceFor(WorldId.Nivelian) != null)
            {
                return;
            }
            s_createWorld = WorldId.Nivelian;
            GameObject go = new GameObject("NpcSpawnerNivelian");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-08 (build #257 — Midorian Planet): creates
        /// the Midorian instance (same pattern as EnsureNivelian).
        /// Called by the MidorianWorld NPCs step; idempotent. The
        /// population itself is presence-gated in Update and only
        /// seeds once the player is in the Midorian world.
        /// </summary>
        public static void EnsureMidorian()
        {
            if (InstanceFor(WorldId.Midorian) != null)
            {
                return;
            }
            s_createWorld = WorldId.Midorian;
            GameObject go = new GameObject("NpcSpawnerMidorian");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-08 (build #257 — Pirate Home World): creates
        /// the Pirate instance (same pattern as EnsureNivelian).
        /// Called by the PirateWorld NPCs step; idempotent. The
        /// population itself is presence-gated in Update and only
        /// seeds once the player is in the Pirate world.
        /// </summary>
        public static void EnsurePirate()
        {
            if (InstanceFor(WorldId.Pirate) != null)
            {
                return;
            }
            s_createWorld = WorldId.Pirate;
            GameObject go = new GameObject("NpcSpawnerPirate");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-08 (build #260 — Octopod Home World): creates
        /// the Octopod instance (same pattern as EnsureNivelian).
        /// Called by the OctopodWorld NPCs step; idempotent. The
        /// population itself is presence-gated in Update and only
        /// seeds once the player is in the Octopod world.
        /// </summary>
        public static void EnsureOctopod()
        {
            if (InstanceFor(WorldId.Octopod) != null)
            {
                return;
            }
            s_createWorld = WorldId.Octopod;
            GameObject go = new GameObject("NpcSpawnerOctopod");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-08 (build #260 — Grey Home World, Torus):
        /// creates the Grey instance (same pattern as
        /// EnsureOctopod). Called by the GreyWorld NPCs step;
        /// idempotent. Presence-gated in Update; only seeds once
        /// the player is in the Grey world.
        /// </summary>
        public static void EnsureGrey()
        {
            if (InstanceFor(WorldId.Grey) != null)
            {
                return;
            }
            s_createWorld = WorldId.Grey;
            GameObject go = new GameObject("NpcSpawnerGrey");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-08 (build #260 — Bobolian Home World):
        /// creates the Bobolian instance (same pattern as
        /// EnsureOctopod). Called by the BobolianWorld NPCs
        /// step; idempotent. Presence-gated in Update; only
        /// seeds once the player is in the Bobolian world.
        /// </summary>
        public static void EnsureBobolian()
        {
            if (InstanceFor(WorldId.Bobolian) != null)
            {
                return;
            }
            s_createWorld = WorldId.Bobolian;
            GameObject go = new GameObject("NpcSpawnerBobolian");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-08 (build #260 — Ceti Home World, Koiss):
        /// creates the Ceti instance (same pattern as
        /// EnsureOctopod). Called by the CetiWorld NPCs step;
        /// idempotent. Presence-gated in Update; only seeds once
        /// the player is in the Ceti world.
        /// </summary>
        public static void EnsureCeti()
        {
            if (InstanceFor(WorldId.Ceti) != null)
            {
                return;
            }
            s_createWorld = WorldId.Ceti;
            GameObject go = new GameObject("NpcSpawnerCeti");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-08 (build #260 — Leonid Home World): creates
        /// the Leonid instance (same pattern as EnsureOctopod).
        /// Called by the LeonidWorld NPCs step; idempotent.
        /// Presence-gated in Update; only seeds once the player
        /// is in the Leonid world.
        /// </summary>
        public static void EnsureLeonid()
        {
            if (InstanceFor(WorldId.Leonid) != null)
            {
                return;
            }
            s_createWorld = WorldId.Leonid;
            GameObject go = new GameObject("NpcSpawnerLeonid");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-08 (build #260 — Occular Home World):
        /// creates the Occular instance (same pattern as
        /// EnsureOctopod). Called by the OccularWorld NPCs step;
        /// idempotent. Presence-gated in Update; only seeds once
        /// the player is in the Occular world.
        /// </summary>
        public static void EnsureOccular()
        {
            if (InstanceFor(WorldId.Occular) != null)
            {
                return;
            }
            s_createWorld = WorldId.Occular;
            GameObject go = new GameObject("NpcSpawnerOccular");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-08 (build #260 — Old Ones Home World):
        /// creates the Old Ones instance (same pattern as
        /// EnsureOctopod). Called by the OldOnesWorld NPCs step;
        /// idempotent. Presence-gated in Update; only seeds once
        /// the player is in the Old Ones world.
        /// </summary>
        public static void EnsureOldOnes()
        {
            if (InstanceFor(WorldId.OldOnes) != null)
            {
                return;
            }
            s_createWorld = WorldId.OldOnes;
            GameObject go = new GameObject("NpcSpawnerOldOnes");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-08 (build #264 — Kaamo World, Shima System):
        /// creates the Kaamo instance (same pattern as
        /// EnsureOldOnes). Called by the KaamoWorld NPCs step;
        /// idempotent. Presence-gated in Update; only seeds once
        /// the player is in the Kaamo world.
        /// </summary>
        public static void EnsureKaamo()
        {
            if (InstanceFor(WorldId.Kaamo) != null)
            {
                return;
            }
            s_createWorld = WorldId.Kaamo;
            GameObject go = new GameObject("NpcSpawnerKaamo");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-08 (build #266 — Water World, Aqua System):
        /// creates the Water instance (same pattern as
        /// EnsureKaamo). Called by the WaterWorld NPCs step;
        /// idempotent. Presence-gated in Update; only seeds once
        /// the player is in the Water world.
        /// </summary>
        public static void EnsureWater()
        {
            if (InstanceFor(WorldId.Water) != null)
            {
                return;
            }
            s_createWorld = WorldId.Water;
            GameObject go = new GameObject("NpcSpawnerWater");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-09 (build #307 — Vossk System): creates
        /// the Vossk2 instance (same pattern as EnsureNivelian).
        /// Called by the Vossk2World NPCs step; idempotent. The
        /// population itself is presence-gated in Update and only
        /// seeds once the player is in the Vossk2 world.
        /// </summary>
        public static void EnsureVossk2()
        {
            if (InstanceFor(WorldId.Vossk2) != null)
            {
                return;
            }
            s_createWorld = WorldId.Vossk2;
            GameObject go = new GameObject("NpcSpawnerVossk2");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-09 (build #307 — Nivelian System): creates
        /// the Nivelian2 instance (same pattern as EnsureNivelian).
        /// Called by the Nivelian2World NPCs step; idempotent.
        /// Presence-gated in Update; only seeds once the player
        /// is in the Nivelian2 world.
        /// </summary>
        public static void EnsureNivelian2()
        {
            if (InstanceFor(WorldId.Nivelian2) != null)
            {
                return;
            }
            s_createWorld = WorldId.Nivelian2;
            GameObject go = new GameObject("NpcSpawnerNivelian2");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-09 (build #307 — Midorian System): creates
        /// the Midorian2 instance (same pattern as EnsureNivelian).
        /// Called by the Midorian2World NPCs step; idempotent.
        /// Presence-gated in Update; only seeds once the player
        /// is in the Midorian2 world.
        /// </summary>
        public static void EnsureMidorian2()
        {
            if (InstanceFor(WorldId.Midorian2) != null)
            {
                return;
            }
            s_createWorld = WorldId.Midorian2;
            GameObject go = new GameObject("NpcSpawnerMidorian2");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-09 (build #307 — Shima System): creates
        /// the Pirate2 instance (same pattern as EnsureNivelian).
        /// Called by the Pirate2World NPCs step; idempotent.
        /// Presence-gated in Update; only seeds once the player
        /// is in the Pirate2 world.
        /// </summary>
        public static void EnsurePirate2()
        {
            if (InstanceFor(WorldId.Pirate2) != null)
            {
                return;
            }
            s_createWorld = WorldId.Pirate2;
            GameObject go = new GameObject("NpcSpawnerPirate2");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-12 (build #377 — Sol planet worlds): creates
        /// the Mercury instance (same pattern as EnsureWater).
        /// Called by the MercuryWorld NPCs step; idempotent.
        /// Presence-gated in Update; only seeds once the player
        /// is in the Mercury world. Mixture NPCs (Water model).
        /// </summary>
        public static void EnsureMercury()
        {
            if (InstanceFor(WorldId.Mercury) != null)
            {
                return;
            }
            s_createWorld = WorldId.Mercury;
            GameObject go = new GameObject("NpcSpawnerMercury");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-12 (build #377 — Sol planet worlds): creates
        /// the Venus instance (same pattern as EnsureWater).
        /// Called by the VenusWorld NPCs step; idempotent.
        /// Presence-gated in Update; only seeds once the player
        /// is in the Venus world. Mixture NPCs (Water model).
        /// </summary>
        public static void EnsureVenus()
        {
            if (InstanceFor(WorldId.Venus) != null)
            {
                return;
            }
            s_createWorld = WorldId.Venus;
            GameObject go = new GameObject("NpcSpawnerVenus");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-12 (build #377 — Sol planet worlds): creates
        /// the Jupiter instance (same pattern as EnsureWater).
        /// Called by the JupiterWorld NPCs step; idempotent.
        /// Presence-gated in Update; only seeds once the player
        /// is in the Jupiter world. Mixture NPCs (Water model).
        /// </summary>
        public static void EnsureJupiter()
        {
            if (InstanceFor(WorldId.Jupiter) != null)
            {
                return;
            }
            s_createWorld = WorldId.Jupiter;
            GameObject go = new GameObject("NpcSpawnerJupiter");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-12 (build #377 — Sol planet worlds): creates
        /// the Saturn instance (same pattern as EnsureWater).
        /// Called by the SaturnWorld NPCs step; idempotent.
        /// Presence-gated in Update; only seeds once the player
        /// is in the Saturn world. Mixture NPCs (Water model).
        /// </summary>
        public static void EnsureSaturn()
        {
            if (InstanceFor(WorldId.Saturn) != null)
            {
                return;
            }
            s_createWorld = WorldId.Saturn;
            GameObject go = new GameObject("NpcSpawnerSaturn");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-12 (build #377 — Sol planet worlds): creates
        /// the Uranus instance (same pattern as EnsureWater).
        /// Called by the UranusWorld NPCs step; idempotent.
        /// Presence-gated in Update; only seeds once the player
        /// is in the Uranus world. Mixture NPCs (Water model).
        /// </summary>
        public static void EnsureUranus()
        {
            if (InstanceFor(WorldId.Uranus) != null)
            {
                return;
            }
            s_createWorld = WorldId.Uranus;
            GameObject go = new GameObject("NpcSpawnerUranus");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-12 (build #377 — Sol planet worlds): creates
        /// the Neptune instance (same pattern as EnsureWater).
        /// Called by the NeptuneWorld NPCs step; idempotent.
        /// Presence-gated in Update; only seeds once the player
        /// is in the Neptune world. Mixture NPCs (Water model).
        /// </summary>
        public static void EnsureNeptune()
        {
            if (InstanceFor(WorldId.Neptune) != null)
            {
                return;
            }
            s_createWorld = WorldId.Neptune;
            GameObject go = new GameObject("NpcSpawnerNeptune");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-12 (build #377 — Sol planet worlds): creates
        /// the Pluto instance (same pattern as EnsureWater).
        /// Called by the PlutoWorld NPCs step; idempotent.
        /// Presence-gated in Update; only seeds once the player
        /// is in the Pluto world. Mixture NPCs (Water model).
        /// </summary>
        public static void EnsurePluto()
        {
            if (InstanceFor(WorldId.Pluto) != null)
            {
                return;
            }
            s_createWorld = WorldId.Pluto;
            GameObject go = new GameObject("NpcSpawnerPluto");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-13 (build #383 — Earth separate world): creates
        /// the Earth instance (same pattern as EnsureWater).
        /// Called by the EarthWorld NPCs step; idempotent.
        /// Presence-gated in Update; only seeds once the player
        /// is in the Earth world. Terran-model NPCs (Earth keeps its pre-#383 Terran population: earth-traffic mixture, police, raider roll — NOT the #377 mixture model).
        /// </summary>
        public static void EnsureEarth()
        {
            if (InstanceFor(WorldId.Earth) != null)
            {
                return;
            }
            s_createWorld = WorldId.Earth;
            GameObject go = new GameObject("NpcSpawnerEarth");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// 2026-12-15 (build #390 / v382 — Dune system):
        /// creates one Dune world's instance (same pattern as
        /// EnsurePluto). Called by the DuneWorlds NPCs step;
        /// idempotent. Presence-gated in Update; only seeds
        /// once the player is in that Dune world. Mixture NPCs
        /// (Pluto/Water model — no police, no raider roll,
        /// world retaliation on a neutral kill).
        /// </summary>
        public static void EnsureDune(WorldId world)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || InstanceFor(world) != null)
            {
                return;
            }
            s_createWorld = world;
            GameObject go = new GameObject("NpcSpawner" + world);
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// Snapshot of every live NPC in both worlds (ground + air +
        /// police + both moons) — the list target lock, turrets and
        /// missiles read. Callers that used NpcSpawner.Instance.
        /// GetLiveNpcs() (Terran only) should use this instead when
        /// the player can be in either world.
        /// </summary>
        // Build #427 (Jesse v415 video: space choppy, land
        // fine): the merged live list, built at most once per
        // frame and shared. Every caller only reads it (lock
        // validation, sight lock, turrets, missiles, equipment,
        // separation); before this, each call allocated a fresh
        // list and re-walked every spawner, several times a
        // frame, over a population that in space also carries
        // the 40 space NPCs. A spawn/death mid-frame is visible
        // from the next frame.
        private static readonly List<NpcAI> s_liveNpcCache =
            new List<NpcAI>();
        private static int s_liveNpcCacheFrame = -1;

        public static List<NpcAI> GetAllLiveNpcs()
        {
            if (s_liveNpcCacheFrame == Time.frameCount)
            {
                return s_liveNpcCache;
            }
            s_liveNpcCacheFrame = Time.frameCount;
            List<NpcAI> live = s_liveNpcCache;
            live.Clear();
            foreach (NpcSpawner spawner in s_instances.Values)
            {
                if (spawner != null)
                {
                    live.AddRange(spawner.GetLiveNpcs());
                }
            }
            // 2026-12-11 (build #349): Kaamo quest pirates live in
            // the outpost manager, not a spawner list. Include them
            // so LOCK, turret, missiles, wingmen and defenders can
            // see/attack them like every other hostile NPC.
            List<NpcAI> questPirates = KaamoPirateOutposts.LivePirates;
            for (int i = 0; i < questPirates.Count; i++)
            {
                NpcAI pirate = questPirates[i];
                if (pirate != null && pirate.CurrentState != NpcState.Dead
                    && !live.Contains(pirate))
                {
                    live.Add(pirate);
                }
            }
            // Build #416: the Void Boss is lockable/shootable
            // like the Kaamo quest pirates.
            NpcAI boss = VoidBoss.LiveBoss;
            if (boss != null && boss.CurrentState != NpcState.Dead
                && !live.Contains(boss))
            {
                live.Add(boss);
            }
            return live;
        }

        /// <summary>Hides / restores every world's NPCs (GarageUI).</summary>
        public static void SetGarageHiddenAll(bool hidden)
        {
            foreach (NpcSpawner spawner in s_instances.Values)
            {
                if (spawner != null)
                {
                    spawner.SetGarageHidden(hidden);
                }
            }
        }

        // 2026-11-30 (Jesse): 5x neutral NPCs — 8 at a time (4 ground
        // + 4 air) became 40 (20 ground + 20 air). MaxActiveNpcs is
        // the hard cap enforced by SpawnOne / SpawnHostileRaider and
        // the respawn queue; it must stay equal to Ground + Air +
        // Drive or the cap silently defeats the counts.
        // 2026-12-03 (build #76, Jesse — minimum 100 active NPCs
        // across air and land at all times): 50 ground + 50 air per
        // world (ground = 38 generic + 12 drive-only from #74, kept
        // exactly as #74 set them: 8 road + 4 cross-country). The
        // cap / respawn queue already top the population back up to
        // the target 20 s after any loss, so the minimum is
        // maintained by the existing mechanism — no new spawner logic.
        // 2026-12-04 (build #91, Jesse — 100 more neutral NPCs in
        // the sky, both worlds): air 50 -> 150 per world (50 regular
        // + 100 extra neutral — see RegularAirNpcCount /
        // ExtraAirNpcCount), total 100 -> 200. The extra 100 are
        // NEVER raiders: they bypass the 15% raider roll entirely
        // (extraNeutralAir set + PendingRespawn.IsExtraNeutralAir),
        // in both worlds. Ground (38 + 12 drive), the raider cap
        // (2), the 3-hit rule and police are unchanged.
        public const int MaxActiveNpcs = 200;
        public const int GroundNpcCount = 38;
        public const int AirNpcCount = 150;
        // 2026-12-05 (build #125, Jesse — air NPCs at various
        // altitudes): the old band was one thin slab, terrain +
        // 12–25 m, for every flyer in both worlds, so the sky
        // read as one flat layer. Now three layered bands, rolled
        // in equal thirds, so the 150 flyers per world genuinely
        // fly at different heights. All heights are
        // terrain-relative (SampleHeight + band), so the layers
        // hold over hills and in both worlds (the spawn picks
        // are world-routed — WorldOffsetFor / GroundTownsFor —
        // and SetupOrbit is per-NPC, so Vossk uses this exact
        // code, not a separate band). Bounds: the low floor
        // (15 m) clears trees / lamps / ground traffic; the high
        // ceiling (180 m) clears the ~120 m hero towers in both
        // worlds and stays well under the player's fly ceiling
        // (terrain + 400 m, VehicleController.FlyMaxAltitude);
        // the space station sits at (8000, 250, 0), far outside
        // the ground roam rect, so no band reaches it. One shared
        // pick — the four spawn points AND NpcAI.SetupOrbit all
        // call it, so an NPC never re-levels to a different band
        // when it orbits. Combat is untouched and descends to
        // the player on its own (chase / pass / reposition are
        // player-relative), and the 20 m fire chain is flat /
        // 3D-position based, never band-based — a high NPC that
        // engages comes down to fire, exactly as a 25 m one did.
        public const float AirAltitudeLowMin = 15f;
        public const float AirAltitudeLowMax = 30f;
        public const float AirAltitudeMidMin = 45f;
        public const float AirAltitudeMidMax = 70f;
        public const float AirAltitudeHighMin = 130f;
        public const float AirAltitudeHighMax = 180f;

        /// <summary>Roll one air NPC's cruise altitude: low /
        /// mid / high in equal thirds, uniform inside the band.
        /// The single source of truth — every air spawn pick and
        /// NpcAI.SetupOrbit call this, never Random.Range(12, 25).
        /// </summary>
        public static float PickAirAltitude()
        {
            float roll = UnityEngine.Random.value;
            if (roll < 1f / 3f)
            {
                return UnityEngine.Random.Range(
                    AirAltitudeLowMin, AirAltitudeLowMax);
            }
            if (roll < 2f / 3f)
            {
                return UnityEngine.Random.Range(
                    AirAltitudeMidMin, AirAltitudeMidMax);
            }
            return UnityEngine.Random.Range(
                AirAltitudeHighMin, AirAltitudeHighMax);
        }

        // 2026-12-08 (build #266 — Water World): the ground reference
        // for FLYERS (spawn, orbit centre, chase/pass/reposition aims).
        // Water World has no land, so SampleHeight answers the -30,000 m
        // seabed and a flyer would spawn/orbit 30 km underwater. In
        // Water World the reference is the water surface (WaterY = -1 m);
        // everywhere else this is SampleHeight, unchanged. Divers use
        // the seabed directly (seabed = SampleHeight + 3f) and are
        // unaffected — this helper is flyers only.
        public static float FlyerGroundY(float x, float z)
        {
            return WorldData.WorldForX(x) == WorldId.Water
                ? OceanBuilder.WaterY
                : TerrainGenerator.SampleHeight(x, z);
        }
        // 2026-12-04 (build #91): the air split — 50 regular air
        // NPCs (same as #76: subject to the 15% raider roll on
        // respawn in Terran) + 100 extra air NPCs that are neutral
        // forever (never raiders, never hostile on spawn). The two
        // add up to AirNpcCount; keep them in sync.
        public const int RegularAirNpcCount = 50;
        public const int ExtraAirNpcCount = 100;
        // 2026-12-08 (build #262 — wingmen, Jesse: purchase 3–100
        // wingmen in the hangars). The wingman caps (settled range)
        // and the live squad list. Wingmen are a SEPARATE population
        // (design §6.2): they live in activeWingmen, modelled on
        // activeSpaceNpcs / activeWaterNpcs, and are NOT counted in
        // MaxActiveNpcs (200), which stays 200. They are global —
        // they follow the player across worlds — so the list is
        // static and world-independent (one squad, not one per
        // world). Spawned by SpawnWingman below; owned by
        // WingmanManager (lifecycle) + WingmanStore (roster).
        public const int WingmanMaxOwned = 100;
        public const int WingmanMinPurchase = 3;
        public static List<WingmanRuntime> activeWingmen = new List<WingmanRuntime>();

        /// <summary>Live wingmen right now (runtimes with a live
        /// NpcAI). Read by WingmanManager.LiveCount and by the
        /// ambient scale-down below.</summary>
        public static int LiveWingmanCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < activeWingmen.Count; i++)
                {
                    if (activeWingmen[i] != null && activeWingmen[i].alive
                        && activeWingmen[i].ai != null)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        /// <summary>2026-12-08 (build #262 §6.2(c), PROPOSAL):
        /// ambient scale-down. The effective extra-air count is
        /// max(0, 100 − live wingmen), so live wingmen + extra air
        /// never exceed 100. ExtraAirNpcCount itself stays 100 (the
        /// field is the design cap); this is the RUNTIME effective
        /// count, enforced at spawn time in SpawnExtraAirNpc (both
        /// the initial seeding and the 20 s respawn top-up flow
        /// through there). As extra-air NPCs die while a full squad
        /// is live they are not replaced, so the air+land total
        /// drifts back toward 200 — the squad trades ambient
        /// traffic for the player's own wingmen.</summary>
        public static int EffectiveExtraAirNpcCount
        {
            get { return Mathf.Max(0, ExtraAirNpcCount - LiveWingmanCount); }
        }
        // 2026-12-03 (build #74, Jesse — drive-only NPCs): 12 more
        // per world on top of the 20 + 20 — ground vehicles that
        // NEVER fly: 8 follow the road network (any of the 10 road
        // polylines) and 4 roam the open terrain. NOTE for build #76
        // (minimum 200 air+land NPCs): the 200 counts ALL air+land
        // NPCs including these 12 — this is the drive population
        // #76 folds into its minimum, not 12 extra on top of it.
        public const int DriveNpcCount = 12;
        public const int RoadDriveNpcCount = 8;
        public const int CrossCountryDriveNpcCount = 4;
        // 2026-12-03 (build #79, Jesse — hostile water NPCs): 4
        // submarines per world in the ocean — a SEPARATE population
        // with its own cap, NOT inside the 200 air+land NPCs (the
        // 200 = 38 ground + 150 air + 12 drive, unchanged) and NOT
        // counted against the max-2 raider cap (see SpawnWaterNpc).
        public const int WaterNpcCount = 4;
        // 2026-12-08 (build #270, Jesse — "B5 ships as npcs and
        // user ships"): 6 Babylon 5 ships per world in the sky — a
        // SEPARATE population with its own picker (PickB5ShipId),
        // NOT inside any faction roster (the B5 ships are Jesse's
        // own ships from many B5 races and do not belong to a
        // Groundfire faction — they are never added to
        // VosskShipIds / TerranShipIds / NivelianShipIds /
        // MidorianShipIds / PirateShipIds / VoidShipIds). 6 matches
        // ProximityNpcCount, the smallest flyer group, so the
        // per-world total rises by exactly 6 (204 -> 210 planet
        // NPCs where the sea is 4; 200 -> 206 in Void/Mars) and
        // the 200 air+land cap is unchanged. B5 NPCs are flyers
        // only — never ground (they are spaceships), never water
        // (not submarines), never space (space stays faction-pure
        // by Jesse's #255/#256/#257 decisions).
        public const int B5NpcCount = 6;
        // 2026-12-05 (build #149 — Void homeworld): 12 hostile
        // Void ships in Void space — a SEPARATE population with
        // its own cap, NOT inside the 200 air+land NPCs (the 200
        // = 38 ground + 150 air + 12 drive, unchanged) and NOT
        // counted against the max-2 raider cap (see
        // SpawnSpaceNpc). The count is a build decision — Jesse
        // specified hostile Void ships in space, not a number:
        // 12 keeps a visible hostile presence around the station
        // without rivalling the 40 ambient traffic ships of
        // Terran/Vossk space, and 12 NpcAI chasers is a small
        // frame cost next to the 200 on the ground. Void-only.
        public const int SpaceNpcCount = 12;

        // 2026-12-08 (build #255, Jesse — "many vossk npcs in
        // vossk space", "only vossk ships", "variety"): 40
        // neutral Vossk ships in Vossk space — a SEPARATE
        // population with its own cap, NOT inside the 200
        // air+land NPCs and NOT counted against the max-2
        // raider cap (see SpawnSpaceNpc). 40 matches the 40
        // ambient traffic ships, so real Vossk ships at least
        // match the generic traffic numerically and Vossk space
        // reads as populated, not empty. All 40 use
        // PickVosskShipId (the six Vossk ships, uniform) — no
        // Terran or other-faction ship — and the neutral-until-
        // attacked Vossk rule applies in space exactly as on
        // the ground (TriggerVosskRetaliation covers the space
        // list too). Frame cost is the same NpcAI Update loop
        // as the 200 ground/air NPCs, and the presence gate
        // clears the far world's population, so only one
        // world's population simulates at a time.
        public const int VosskSpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)

        // 2026-12-08 (build #256, Jesse — "a large variety of
        // many Terran ships in Terran space"): 40 neutral Terran
        // ships in Terran space — a SEPARATE population with its
        // own cap, NOT inside the 200 air+land NPCs and NOT
        // counted against the max-2 raider cap (see
        // SpawnSpaceNpc). 40 matches the 40 ambient traffic
        // ships and #255's Vossk 40, so the two homeworlds have
        // the same population size. Monte Carlo (seeded, 20,000
        // trials, uniform pick over the 17 Terran types): N=40
        // shows ~15.5 of 17 types live at once, P(>=14) = 0.967
        // — that is "large variety" (see BUILD256_NOTES.md §3).
        // All 40 use PickTerranShipId (uniform over the 17
        // Terran ships) — no other-faction ship — and they are
        // neutral at spawn, retaliating individually when shot
        // (BecomeHostile); destroying one while neutral costs
        // -3 Terran standing (the existing NeutralDestroyedDelta
        // rule, same as a neutral Terran air NPC).
        public const int TerranSpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)

        // 2026-12-08 (build #257, Jesse — "Nivelian Home World
        // and Space should be full of Nivelian ships, likewise
        // Midorian for Midorian", and the Pirate world follows the
        // same guidelines): 40 neutral ships of the world's own
        // faction in each new world's space — a SEPARATE
        // population with its own cap, NOT inside the 200
        // air+land NPCs and NOT counted against the max-2
        // raider cap (see SpawnSpaceNpc). 40 matches the 40
        // ambient traffic ships and the Vossk/Terran 40, so
        // every homeworld's space reads as populated, not
        // empty. All 40 use the world's own picker
        // (PickNivelianShipId / PickMidorianShipId /
        // PickPirateShipId, uniform over the roster) — no
        // other-faction ship — and the world's hostility rule
        // applies in space exactly as on the ground (Nivelian /
        // Midorian: neutral until provoked, retaliation; Pirate:
        // neutral until the bribe is refused or a pirate is
        // shot, then all hostile).
        public const int NivelianSpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)
        public const int MidorianSpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)
        public const int PirateSpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)

        // 2026-12-09 (build #307 — four copy worlds): 40 neutral
        // ships of the world's own faction in each copy world's
        // space — the same separate population as #257 (own cap,
        // NOT inside the 200 air+land NPCs, NOT counted against
        // the max-2 raider cap — see SpawnSpaceNpc). All 40 use
        // the world's own picker (PickVosskShipId /
        // PickNivelianShipId / PickMidorianShipId /
        // PickPirateShipId — the Nivelian2 pick carries the 30%
        // Spectre roll inside PickNivelianShipId) — no
        // other-faction ship — and the world's hostility rule
        // applies in space exactly as on the ground (Vossk2 /
        // Nivelian2 / Midorian2: neutral until provoked,
        // retaliation; Pirate2: neutral until the bribe is
        // refused or a pirate is shot, then all hostile).
        public const int Vossk2SpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)
        public const int Nivelian2SpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)
        public const int Midorian2SpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)
        public const int Pirate2SpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)

        // 2026-12-08 (build #260 — seven new home worlds):
        // 40 neutral ships of the world's own roster in each
        // new world's space — the same separate population as
        // #257 (own cap, NOT inside the 200 air+land NPCs,
        // NOT counted against the max-2 raider cap — see
        // SpawnSpaceNpc). Grey uses PickGreyShipId (Vol Noor
        // only, with the shade roll), Leonid PickLeonidShipId
        // (Draaken only, with the shade roll), the five mixture
        // worlds PickMixtureShipId (uniform over the 184-type
        // pool). All seven are neutral until provoked, under
        // their world's retaliation rule (see
        // TriggerVosskRetaliation generalisation below).
        public const int OctopodSpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)
        public const int GreySpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)
        public const int BobolianSpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)
        public const int CetiSpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)
        public const int LeonidSpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)
        public const int OccularSpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)
        public const int OldOnesSpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)

        // 2026-12-08 (build #264 — Kaamo World, Jesse, SETTLED
        // 2026-12-08 ~01:44 EST: "All neutral npcs, no hostiles",
        // "mixture"): 40 neutral ships of the mixture roster in
        // Kaamo's space — the same separate population as #260
        // (own cap, NOT inside the 200 air+land NPCs, NOT counted
        // against the max-2 raider cap — see SpawnSpaceNpc).
        // Kaamo uses PickMixtureShipId (uniform over the 184-type
        // pool, via IsMixtureWorld) — the Kaamo race has no ships
        // of their own in GoF2, so faction purity cannot apply
        // here. All 40 are neutral, always — see
        // KaamoNoRetaliation (TriggerKaamoRetaliation).
        public const int KaamoSpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)

        // 2026-12-08 (build #266 — Water World, Jesse, SETTLED
        // 2026-12-08 ~01:52 EST: "Mixture NPCs"): 40 neutral
        // ships of the mixture roster in Water's space — the
        // same separate population as #260/#264 (own cap, NOT
        // inside the 200 air+land NPCs, NOT counted against
        // the max-2 raider cap — see SpawnSpaceNpc). Water uses
        // PickMixtureShipId (uniform over the 184-type pool,
        // via IsMixtureWorld) — the Water World has no faction
        // of its own, so faction purity cannot apply here.
        // All 40 are neutral-until-provoked under the world's
        // retaliation rule — see TriggerWaterRetaliation
        // (PROPOSED, design §6.3, not Jesse's decision).
        public const int WaterSpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)

        // 2026-12-12 (build #377 — Sol planet worlds): 40
        // neutral mixture ships in each Sol planet world's
        // space (Mercury..Pluto) — the same separate
        // population as Water/Kaamo (own cap, NOT inside the
        // 200 air+land NPCs, NOT counted against the max-2
        // raider cap — see SpawnSpaceNpc). PickMixtureShipId
        // via IsMixtureWorld; neutral-until-provoked under
        // the world's retaliation rule (TriggerSolRetaliation).
        public const int SolSpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)

        // 2026-12-15 (build #390 / v382 — Dune system): 40
        // neutral mixture ships in each Dune world's space —
        // the Pluto/Water model (own cap, PickMixtureShipId
        // via IsMixtureWorld, neutral-until-provoked under
        // the world's retaliation rule).
        public const int DuneSpaceNpcCount = 20; // build #428: 40 -> 20, framerate (Jesse)

        // 2026-12-08 (build #266 — Water World): the sea count
        // — 12 Deep submarines in Water (PROPOSED, design §6.1:
        // 3x the standard 4, because the world is all water).
        // Read by WaterNpcCap, the sea cap for this spawner's
        // world; the standard 4 stays WaterNpcCount.
        public const int WaterSeaNpcCount = 12;

        /// <summary>2026-12-08 (build #255): the space cap for
        /// THIS spawner's world — 40 neutral Vossk ships in
        /// Vossk, 12 hostile Void ships in Void, 12 (unused)
        /// elsewhere. 2026-12-08 (build #256): 40 neutral Terran
        /// ships in Terran. 2026-12-08 (build #257): 40 neutral
        /// ships of the world's own faction in Nivelian,
        /// Midorian and Pirate. The manifest, the respawn top-up
        /// and SpawnSpaceNpc all read this, never SpaceNpcCount
        /// directly, so a faction slot can never be capped by
        /// the Void number.
        /// </summary>
        private int SpaceNpcCap
        {
            get
            {
                if (World == WorldId.Vossk) return VosskSpaceNpcCount;
                if (World == WorldId.Terran || World == WorldId.Earth) return TerranSpaceNpcCount; // build #383 Earth = Terran count
                if (World == WorldId.Nivelian) return NivelianSpaceNpcCount;
                if (World == WorldId.Midorian) return MidorianSpaceNpcCount;
                if (World == WorldId.Pirate) return PirateSpaceNpcCount;
                // 2026-12-09 (build #307): the four copy worlds
                // each carry 40 space NPCs (see the
                // <Copy>SpaceNpcCount consts above).
                if (World == WorldId.Vossk2) return Vossk2SpaceNpcCount;
                if (World == WorldId.Nivelian2) return Nivelian2SpaceNpcCount;
                if (World == WorldId.Midorian2) return Midorian2SpaceNpcCount;
                if (World == WorldId.Pirate2) return Pirate2SpaceNpcCount;
                // 2026-12-08 (build #260): the seven new worlds
                // each carry 40 space NPCs (see the
                // <World>SpaceNpcCount consts above).
                if (World == WorldId.Octopod) return OctopodSpaceNpcCount;
                if (World == WorldId.Grey) return GreySpaceNpcCount;
                if (World == WorldId.Bobolian) return BobolianSpaceNpcCount;
                if (World == WorldId.Ceti) return CetiSpaceNpcCount;
                if (World == WorldId.Leonid) return LeonidSpaceNpcCount;
                if (World == WorldId.Occular) return OccularSpaceNpcCount;
                if (World == WorldId.OldOnes) return OldOnesSpaceNpcCount;
                // 2026-12-08 (build #264): Kaamo carries 40 space
                // NPCs (see KaamoSpaceNpcCount above).
                if (World == WorldId.Kaamo) return KaamoSpaceNpcCount;
                // 2026-12-08 (build #266): Water carries 40 space
                // NPCs (see WaterSpaceNpcCount above).
                if (World == WorldId.Water) return WaterSpaceNpcCount;
                // 2026-12-12 (build #377 — Sol planet worlds):
                // each Sol world carries 40 space NPCs (see
                // SolSpaceNpcCount above).
                if (IsSolWorld(World)) return SolSpaceNpcCount;
                // Build #390 / v382: each Dune world carries
                // 40 space NPCs (see DuneSpaceNpcCount above).
                if (WorldData.IsGenericPlanetWorld(World)) return DuneSpaceNpcCount;
                return SpaceNpcCount;
            }
        }

        /// <summary>2026-12-08 (build #266 — Water World): the sea
        /// cap for THIS spawner's world — 12 Deep submarines in
        /// Water (WaterSeaNpcCount), the standard 4 (WaterNpcCount)
        /// everywhere else. SpawnWaterNpc, the respawn top-up, the
        /// initial-spawn drain and the SpawnInitial manifest all
        /// read this, never WaterNpcCount directly, so a sea slot
        /// can never be capped by the standard number.
        /// </summary>
        private int WaterNpcCap
        {
            get
            {
                if (World == WorldId.Water) return WaterSeaNpcCount;
                // Build #392 / v384 (Jesse): Arrakis has no
                // ocean — no submarine NPCs in its desert.
                if (World == WorldId.Arrakis) return 0;
                return WaterNpcCount;
            }
        }
        public const float MinSpawnDistanceFromPlayer = 150f;
        public const float RespawnDelay = 20f;
        public const float NeutralDespawnDistance = 300f;
        public const float HostileFarDespawnTime = 30f;
        public const int PoliceCount = 3;
        public const float PoliceSpawnDelay = 4f;
        public const float PoliceDespawnDistance = 450f;
        public const float PoliceEscapeTime = 10f;

        // 2026-11-29 (factions): hostile raiders (Pirates / Voids /
        // Black Guard) arrive through the respawn queue, never in the
        // opening population — the player meets them only after the
        // world is already alive. 15% of respawns, at most 2 active,
        // so the road never becomes a warzone.
        public const float RaiderRespawnChance = 0.15f;
        public const int MaxActiveRaiders = 2;

        // 2026-12-08 (build #257 — proximity NPCs, Jesse,
        // SETTLED 2026-12-08 01:17–01:18 EST: "in ALL worlds,
        // NPCs randomly fly (air/space), drive (land), or dive
        // (underwater) NEAR THE USER" and "They MAKE PASSES" —
        // they approach and fly/drive/dive PAST the user and
        // continue on, rather than hovering or circling in
        // place). A SEPARATE set from the world-wide counts
        // (§6.1) — in addition to, not instead of, the standard
        // 200 + 4 water + 40 space. The mix / bubble / closest
        // approach / loop-back numbers are PROPOSALS from the
        // #260 design §6.5, NOT Jesse's words: 6 per world (3
        // fly / 2 drive / 1 dive), 300 m bubble, passes at
        // 30–60 m closest approach, 50% loop-back / 50%
        // disperse after a pass. A slot only spawns while the
        // player is in its medium (fly: air or space; drive:
        // land; dive: underwater), so in space only the 3 fly
        // slots are live and underwater only the 1 dive slot.
        public const int ProximityNpcCount = 6;
        public const int ProximityFlyCount = 3;
        public const int ProximityDriveCount = 2;
        public const int ProximityDiveCount = 1;
        // 2026-12-08 (build #266 — Water World, design §6.5,
        // PROPOSED): the proximity split for Water — 3 fly /
        // 0 drive / 3 dive (the 2 drive slots become divers;
        // there is no land to drive on). Read by
        // ProximityCountFor when this spawner's world is
        // Water; the shared Proximity*Count consts above are
        // untouched and still serve every other world.
        public const int WaterProximityFlyCount = 3;
        public const int WaterProximityDriveCount = 0;
        public const int WaterProximityDiveCount = 3;
        public const float ProximityBubbleRadius = 300f;
        public const float ProximityPassClosestMin = 30f;
        public const float ProximityPassClosestMax = 60f;
        // A proximity slot that freed (destroyed / dispersed /
        // domain left) waits the standard 20 s before it
        // re-seeds, like every other respawn.
        private const float ProximityTopUpInterval = 2f;

        // Police car asset (converted from the police GLB by the NPC
        // build's converter run — see npc_work/converted/PoliceCar/;
        // the NPC build copies it into Resources/PoliceCar/ before
        // building, same Batmobile/DeLorean pattern). The garagevehicles
        // build converts the same model for the garage; if its copy is
        // already in Resources/PoliceCar/ the copy step is a no-op.
        private const string PoliceMeshPath = "PoliceCar/PoliceCar";
        private const string PoliceTexturePath = "PoliceCar/PoliceCar_tex0";
        // Converted PoliceCar manifest (npc_work/converted/PoliceCar/
        // PoliceCar_manifest.json): 4.6 m long, 2.73 m wide, 1.22 m
        // tall, groundOffset 0.611 m, hoverLift 0.15 m; 1 material
        // (base white + PoliceCar_tex0.png), metallic 0.0, smoothness
        // 0.4, double-sided, opaque; 4,995 verts / 1,905 tris.
        private const float PoliceLength = 4.6f;
        private const float PoliceWidth = 2.73f;
        private const float PoliceHeight = 1.22f;
        private const float PoliceGroundOffset = 0.611f;

        private readonly List<NpcAI> activeNpcs = new List<NpcAI>();
        private readonly List<NpcAI> activePolice = new List<NpcAI>();
        // 2026-12-03 (build #79): the water population — hostile
        // (Terran) or neutral (Vossk) submarines. Its own list so it
        // never consumes an air+land slot (MaxActiveNpcs) and never
        // counts toward the max-2 raider cap (ActiveRaiders reads
        // activeNpcs only). Pruned and swept with the other lists.
        private readonly List<NpcAI> activeWaterNpcs = new List<NpcAI>();
        // 2026-12-05 (build #149 — Void homeworld): the space
        // population — hostile Void ships in the Void space box.
        // 2026-12-08 (builds #255/#256): 40 neutral Vossk ships
        // in the Vossk space box, 40 neutral Terran ships in the
        // Terran space box. Its own list so it never consumes an
        // air+land slot (MaxActiveNpcs) and never counts toward
        // the max-2 raider cap (ActiveRaiders reads activeNpcs
        // only). Pruned and swept with the other lists. Empty in
        // Mars (no space population there).
        private readonly List<NpcAI> activeSpaceNpcs = new List<NpcAI>();
        // 2026-12-08 (build #257 — proximity NPCs, Jesse,
        // 2026-12-08 01:17–01:18 EST): the near-the-user set —
        // 6 per world (3 fly / 2 drive / 1 dive), anchored to
        // the player, making passes past them. Its own list so
        // it never consumes an air+land slot (MaxActiveNpcs)
        // and never counts toward the max-2 raider cap
        // (ActiveRaiders reads activeNpcs only). Pruned and
        // swept with the other lists; cleared on leaving the
        // world. Empty while the player is in the stunt area
        // or underground (no passes there).
        private readonly List<NpcAI> activeProximityNpcs = new List<NpcAI>();
        // 2026-12-08 (build #257): per-kind re-seed gate — a
        // freed proximity slot (destroyed / dispersed / domain
        // left) may not re-seed until this time (standard 20 s
        // respawn delay). Indexed by ProximityKind (Fly 0,
        // Drive 1, Dive 2). The top-up tick reads these, never
        // the respawn queue — proximity slots never ride
        // PendingRespawn (no raider roll, no slot-type flags).
        private readonly float[] proximityNextSpawnTime = new float[3];
        private float proximityTopUpTimer;
        private readonly List<PendingRespawn> pendingRespawns = new List<PendingRespawn>();
        // 2026-12-04 (build #91): the extra neutral air NPCs
        // (100 per world) — live instances, tracked by reference so
        // a death / despawn knows its slot comes back neutral
        // (ScheduleRespawn, no raider roll) instead of through the
        // 15% roll. NpcAI carries no never-raider flag, so the
        // spawner owns the index: entries are added by
        // SpawnExtraAirNpc, removed by OnNpcDestroyed /
        // OnNpcDespawned, and null-pruned by PruneActive. Cleared
        // by ClearPopulation (leaving the world drops the whole
        // population, extra slots included).
        private readonly HashSet<NpcAI> extraNeutralAir = new HashSet<NpcAI>();
        // 2026-12-08 (build #270, Jesse — "B5 ships as npcs and
        // user ships"): the B5 index — the same shape as
        // extraNeutralAir (NpcAI carries no B5 flag, so the
        // spawner owns the index): entries are added by
        // SpawnB5Npc, removed by OnNpcDestroyed /
        // OnNpcDespawned, and null-pruned by PruneActive. Cleared
        // by ClearPopulation (leaving the world drops the whole
        // population, B5 slots included). A B5 NPC's death /
        // despawn comes back as a B5 NPC (no raider roll, ever).
        private readonly HashSet<NpcAI> b5Npcs = new HashSet<NpcAI>();
        // 2026-12-04 (build #91): staggered initial spawn — the
        // opening population (204 vehicles) is enqueued by
        // SpawnInitial and built a few per frame by Update, instead
        // of all synchronously in one frame (the #76 note flagged
        // 100 synchronous spawns as a possible load hitch; 204
        // would double it). InitialSpawnsPerFrame is the per-frame
        // budget: 10/frame fills the world in ~21 frames (~0.35 s
        // at 60 fps) with no single-frame spike. initialSpawnDone
        // is set only when the queue drains.
        private const int InitialSpawnsPerFrame = 10;
        private readonly Queue<InitialSpawnEntry> initialSpawnQueue = new Queue<InitialSpawnEntry>();
        private bool initialSpawnStarted;
        private int initialGroundSpawned;
        private int initialAirSpawned;
        private int initialExtraSpawned;
        private int initialDriveSpawned;
        private int initialWaterSpawned;
        // 2026-12-05 (build #149 — Void homeworld): the space
        // manifest count (12 in Void, 40 in Vossk, 0 elsewhere).
        private int initialSpaceSpawned;
        // 2026-12-08 (build #270): the B5 manifest count (6 per
        // world, B5NpcCount) — successes only, reset in
        // SpawnInitial.
        private int initialB5Spawned;
        private int initialFailed;
        private bool initialSpawnDone;
        // 2026-12-05 (build #151 — Void homeworld): the one-shot
        // Void arrival toast (see the Void presence gate in
        // Update) — set the first time the Void population
        // seeds, never reset, so returning to Void never
        // re-toasts.
        private bool voidArrivalToastShown;
        // 2026-12-04 (build #103, Jesse — same NPC count in the
        // stunt area): whether the population this spawner
        // currently owns is the stunt manifest (true) or the land
        // manifest (false). Flipped by the stunt presence gate in
        // Update; SpawnInitial enqueues the matching manifest.
        // Terran only — the Vossk instance never sees the stunt
        // area (no Vossk CD2 copy yet).
        private bool stuntPopulationActive;
        private bool policePending;
        private float policeDueTime;
        private float sweepTimer;

        // 2026-12-01 (Jesse): no outside vehicles visible inside the
        // hangar — while the garage is open every live NPC vehicle
        // this spawner owns has its renderers switched off, and they
        // are switched back on exactly when the garage closes.
        // Visibility only: the AI keeps running, positions keep
        // updating, nothing is despawned or respawned, and no standing
        // changes. Only renderers that were on are recorded, so
        // restoring never switches on a flame that was off; a renderer
        // destroyed while hidden (despawn) is null-checked on restore.
        // New spawns during the visit (respawn queue, police response)
        // are hidden at once by the spawn methods below.
        private readonly List<Renderer> garageHiddenRenderers = new List<Renderer>();
        private bool garageHidden;

        public int ActiveNpcs
        {
            get
            {
                PruneActive();
                return activeNpcs.Count;
            }
        }

        public int ActivePolice
        {
            get
            {
                PruneActive();
                return activePolice.Count;
            }
        }

        /// <summary>
        /// 2026-12-03 (build #79): live water NPCs in this world
        /// (submarines, 4 per world). Separate from ActiveNpcs —
        /// the 200 air+land cap never counts them.
        /// </summary>
        public int ActiveWaterNpcs
        {
            get
            {
                PruneActive();
                return activeWaterNpcs.Count;
            }
        }

        /// <summary>
        /// 2026-12-12 (build #376, Jesse: sea-creature detection):
        /// true while a live water NPC (hostile or neutral
        /// submarine) in this world is within range metres of
        /// pos. Allocation-free and prune-free — OceanFishing
        /// polls it every frame while underwater; dead/null
        /// entries are skipped, never removed here.
        /// </summary>
        public static bool HasWaterNpcWithin(WorldId world,
            Vector3 pos, float range)
        {
            NpcSpawner spawner = InstanceFor(world);
            if (spawner == null)
            {
                return false;
            }
            float rangeSq = range * range;
            for (int i = 0; i < spawner.activeWaterNpcs.Count; i++)
            {
                NpcAI npc = spawner.activeWaterNpcs[i];
                if (npc == null || npc.CurrentState == NpcState.Dead)
                {
                    continue;
                }
                if ((npc.transform.position - pos).sqrMagnitude <= rangeSq)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 2026-12-05 (build #149 — Void homeworld): live space
        /// NPCs in this world (hostile Void ships, 12 in Void).
        /// Separate from ActiveNpcs — the 200 air+land cap never
        /// counts them. Zero in Terran/Vossk.
        /// </summary>
        public int ActiveSpaceNpcs
        {
            get
            {
                PruneActive();
                return activeSpaceNpcs.Count;
            }
        }

        /// <summary>
        /// 2026-11-29 (lock-on missiles): snapshot of the live NPCs —
        /// neutral + hostile + police — for targeting. Pruned of nulls
        /// and dead entries; a fresh list each call, so callers may
        /// iterate it freely. Despawned/destroyed NPCs are already
        /// removed from both lists by OnNpcDestroyed/OnNpcDespawned.
        /// 2026-11-30 (moon NPCs): the lunar rovers are included too
        /// (MoonNpcSpawner.GetLiveMoonNpcs) — target lock, turrets
        /// and missiles can lock and fire on a moon rover exactly
        /// like a ground NPC. They are NOT counted in ActiveNpcs /
        /// MaxActiveNpcs (40): the moon population (7) is separate
        /// and presence-gated, and never consumes a ground slot.
        /// </summary>
        public List<NpcAI> GetLiveNpcs()
        {
            PruneActive();
            List<NpcAI> live = new List<NpcAI>(activeNpcs.Count + activePolice.Count + activeWaterNpcs.Count + activeSpaceNpcs.Count);
            for (int i = 0; i < activeNpcs.Count; i++)
            {
                NpcAI npc = activeNpcs[i];
                if (npc != null && npc.CurrentState != NpcState.Dead)
                {
                    live.Add(npc);
                }
            }
            for (int i = 0; i < activePolice.Count; i++)
            {
                NpcAI npc = activePolice[i];
                if (npc != null && npc.CurrentState != NpcState.Dead)
                {
                    live.Add(npc);
                }
            }
            // 2026-12-03 (build #79): water NPCs are live NPCs —
            // target lock, turrets and missiles read this list, so
            // a submarine can be locked and shot exactly like a
            // ground NPC. They are NOT counted in ActiveNpcs /
            // MaxActiveNpcs (200): the water population (4) is
            // separate and never consumes a ground/air slot.
            for (int i = 0; i < activeWaterNpcs.Count; i++)
            {
                NpcAI npc = activeWaterNpcs[i];
                if (npc != null && npc.CurrentState != NpcState.Dead)
                {
                    live.Add(npc);
                }
            }
            // 2026-12-05 (build #149 — Void homeworld): space
            // NPCs are live NPCs too — target lock, turrets and
            // missiles read this list, so a Void ship in space
            // can be locked and shot exactly like a ground NPC.
            // They are NOT counted in ActiveNpcs /
            // MaxActiveNpcs (200): the space population (12) is
            // separate and never consumes a ground/air slot.
            for (int i = 0; i < activeSpaceNpcs.Count; i++)
            {
                NpcAI npc = activeSpaceNpcs[i];
                if (npc != null && npc.CurrentState != NpcState.Dead)
                {
                    live.Add(npc);
                }
            }
            // 2026-12-08 (build #257 — proximity NPCs): the
            // near-the-user set are live NPCs too — target lock,
            // turrets and missiles read this list, so a passer
            // can be locked and shot exactly like a ground NPC.
            // They are NOT counted in ActiveNpcs /
            // MaxActiveNpcs (200): the proximity population (6)
            // is separate and never consumes a ground/air slot.
            for (int i = 0; i < activeProximityNpcs.Count; i++)
            {
                NpcAI npc = activeProximityNpcs[i];
                if (npc != null && npc.CurrentState != NpcState.Dead)
                {
                    live.Add(npc);
                }
            }
            MoonNpcSpawner moonSpawner = MoonNpcSpawner.InstanceFor(World);
            if (moonSpawner != null)
            {
                List<NpcAI> moonLive = moonSpawner.GetLiveMoonNpcs();
                for (int i = 0; i < moonLive.Count; i++)
                {
                    live.Add(moonLive[i]);
                }
            }
            return live;
        }

        /// <summary>
        /// 2026-12-01 (Jesse): hide / restore every NPC vehicle this
        /// spawner owns while the garage is open — the hangar sits in
        /// the live world, so traffic driving past would otherwise be
        /// visible inside it through the doors and window. Visibility
        /// only (see the field comment): renderers off while hidden,
        /// back on exactly at close. Own lists only (activeNpcs +
        /// activePolice) — the moon rovers belong to MoonNpcSpawner,
        /// which hides its own; GetLiveNpcs() would double-track them.
        /// Idempotent: a second call with the same value is a no-op.
        /// Called by GarageUI.OpenGarage / CloseGarage.
        /// </summary>
        public void SetGarageHidden(bool hidden)
        {
            if (hidden == garageHidden)
            {
                return;
            }
            garageHidden = hidden;
            // 2026-12-08 (build #262 — wingmen): the garage open /
            // close IS the hangar dock / exit — dock the squad when
            // the player docks (despawn, keep the roster), launch it
            // in Formation when the player leaves. Only the current
            // world's spawner fires it (SetGarageHiddenAll calls
            // every world's spawner; the squad is global, so one
            // launch / dock is enough). Both calls are idempotent.
            if (World == GameManager.CurrentWorld)
            {
                if (hidden)
                {
                    WingmanManager.DockWingmen();
                }
                else
                {
                    WingmanManager.LaunchWingmen();
                }
            }
            if (hidden)
            {
                // Build #416 (Jesse): NPCs stay VISIBLE while the
                // user is docked — seen flying/driving OUTSIDE the
                // hangar, never inside it. The blanket renderer
                // hide (2026-12-01) is gone; HangarView.
                // KeepOutsideHangar (called from NpcAI.Update)
                // physically keeps every NPC out of the interior.
                // The wingman dock above is unchanged.
                return;
            }
            for (int i = 0; i < garageHiddenRenderers.Count; i++)
            {
                Renderer r = garageHiddenRenderers[i];
                if (r != null)
                {
                    r.enabled = true;
                }
            }
            garageHiddenRenderers.Clear();
        }

        /// <summary>
        /// Switches one NPC's renderers off and records the ones that
        /// were on, so SetGarageHidden(false) restores exactly those.
        /// No-op for a null or dead NPC. Also called by the spawn
        /// methods below for NPCs created while the garage is open
        /// (respawn queue, police response) — they must never flash
        /// visible inside the hangar on spawn.
        /// </summary>
        private void HideNpcRenderers(NpcAI npc)
        {
            // Build #416 (Jesse): no-op — NPCs spawned while docked
            // stay visible outside the hangar like the rest (see
            // SetGarageHidden). Kept so the spawn call sites and
            // the close-restore list stay valid.
            // (intentionally empty — see above)
        }

        private sealed class PendingRespawn
        {
            public float DueTime;
            public bool IsFlyer;
            // 2026-11-29: retries used after a failed build (see
            // Update) — a permanently broken vehicle gives up after 3.
            public int Attempts;
            // 2026-11-29 (factions): a rolled hostile raider respawn —
            // SpawnHostileRaider(RaiderFaction) instead of SpawnOne.
            public bool IsRaider;
            public FactionId RaiderFaction;
            // 2026-12-03 (build #74): a drive-only respawn — the
            // slot comes back as a drive NPC (DriveOnRoad: road
            // network vs cross-country), never as a generic ground
            // or air NPC. Combined with IsRaider: a hostile drive
            // raider.
            public bool IsDriveNpc;
            public bool DriveOnRoad;
            // 2026-12-03 (build #79): a water respawn — the slot
            // comes back as a water NPC (submarine in the ocean),
            // never as a ground or air NPC. Never combined with
            // IsRaider: water slots are always raiders in Terran
            // and always neutral in Vossk, so no raider roll runs
            // for them (see OnNpcDestroyed / OnNpcDespawned).
            public bool IsWater;
            // 2026-12-04 (build #91): an extra-neutral air respawn
            // — the slot comes back as an extra neutral air NPC
            // (SpawnExtraAirNpc), never as a regular air NPC and
            // never as a raider: no raider roll runs for it (see
            // OnNpcDestroyed / OnNpcDespawned). Never combined with
            // IsRaider, IsDriveNpc or IsWater.
            public bool IsExtraNeutralAir;
            // 2026-12-05 (build #149 — Void homeworld): a space
            // respawn — the slot comes back as a space NPC (a
            // hostile Void ship in the Void space box,
            // SpawnSpaceNpc), never as a ground or air NPC.
            // Never combined with IsRaider, IsDriveNpc, IsWater
            // or IsExtraNeutralAir: space slots are always
            // hostile Void ships, so no raider roll runs for
            // them (see OnNpcDestroyed / OnNpcDespawned).
            public bool IsSpace;
            // 2026-12-08 (build #270): a B5 respawn — the slot
            // comes back as a B5 NPC (SpawnB5Npc), never as a
            // regular air NPC and never as a raider: no raider
            // roll runs for it (see OnNpcDestroyed /
            // OnNpcDespawned). Never combined with IsRaider,
            // IsDriveNpc, IsWater, IsExtraNeutralAir or IsSpace.
            public bool IsB5Npc;
            // 2026-12-04 (build #103, Jesse — same NPC count in
            // the stunt area): a stunt respawn — the slot comes
            // back as a stunt-area NPC (SpawnOne / SpawnDriveNpc /
            // SpawnExtraAirNpc / SpawnHostileRaider with
            // isStunt), driving the race courses / flying the air
            // maneuvers over the stunt area, never as a land NPC.
            // The slot keeps its kind (ground / air / drive /
            // extra-neutral) — only the area changes.
            public bool IsStunt;
        }

        /// <summary>
        /// 2026-12-04 (build #91): one entry of the staggered
        /// initial-spawn manifest — the slot type to build, plus the
        /// retry count for a failed build (same 3-attempt rule as
        /// PendingRespawn). A spawn that returns null because the
        /// population is already at its cap is dropped, not retried.
        /// </summary>
        private sealed class InitialSpawnEntry
        {
            public bool IsFlyer;
            public bool IsDriveNpc;
            public bool DriveOnRoad;
            public bool IsWater;
            public bool IsExtraNeutralAir;
            // 2026-12-05 (build #149 — Void homeworld): a space
            // manifest entry — spawned in the world's space box
            // (SpawnSpaceNpc): a hostile Void ship in Void, a
            // neutral Vossk ship in Vossk (build #255), a neutral
            // Terran ship in Terran (build #256) — never on land.
            public bool IsSpace;
            // 2026-12-08 (build #270): a B5 manifest entry —
            // spawned as a B5 flyer (SpawnB5Npc) in the world's
            // sky, never on land and never in space.
            public bool IsB5Npc;
            // 2026-12-04 (build #103): a stunt-manifest entry —
            // spawned in the stunt area (MarkStuntNpc), driving
            // the race courses / flying the air maneuvers, never
            // on land. Same counts as the land manifest.
            public bool IsStunt;
            public int Attempts;
        }

        /// <summary>
        /// Creates the spawner GameObject when the scene has none (the
        /// scene ships without one — MainScene has GameManager and
        /// RaiderSpawner only). Safe to call repeatedly; the Awake
        /// duplicate guard keeps a single instance.
        /// </summary>
        public static void Ensure()
        {
            if (Instance != null)
            {
                return;
            }

            GameObject go = new GameObject("NpcSpawner");
            go.AddComponent<NpcSpawner>();
        }

        /// <summary>
        /// Jesse (2026-11-29): "when you use the police vehicle, the
        /// police npcs do not attack you." While the player's CURRENT
        /// vehicle is the DeLorean police car, police NPCs do not
        /// attack: the destroy trigger is suppressed and police already
        /// present stand down. The exemption is police-only — regular
        /// provoked NPCs still attack. The moment the player switches
        /// to a different vehicle, normal police rules apply again.
        ///
        /// Checked by DISPLAY NAME (contains "Police"): the
        /// garagevehicles build picks the police car's VehicleId, so
        /// the id is not knowable here — but its display name will
        /// contain "Police" (e.g. "DeLorean Police Car"). No other
        /// garage vehicle has "Police" in its name. Evaluated live on
        /// every check, so switching vehicles takes effect at once.
        /// </summary>
        public static bool PlayerIsDrivingPoliceCar()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null || gm.PlayerVehicle.Data == null)
            {
                return false;
            }

            string name = gm.PlayerVehicle.Data.DisplayName;
            return !string.IsNullOrEmpty(name)
                && name.IndexOf("Police", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// The garage roster, discovered at spawn time: every VehicleId
        /// with a real VehicleData table entry. VehicleData.Get returns
        /// a default entry (DisplayName == id.ToString(), price 0) for
        /// an id with no table row — those are skipped. Never
        /// hardcoded: new garage vehicles join the mix automatically.
        /// </summary>
        public static VehicleId PickRandomVehicleId()
        {
            Array values = Enum.GetValues(typeof(VehicleId));
            List<VehicleId> roster = new List<VehicleId>();
            for (int i = 0; i < values.Length; i++)
            {
                VehicleId id = (VehicleId)values.GetValue(i);
                // 2026-11-29 (Jesse: "Keep them out"): traffic NPCs never
                // use submarines. SubIno..SubAquarius are enum 204-214
                // (submarine ENUM_CLAIM); they are underwater-only and
                // would spawn on land roads / in the air. Numeric range
                // because the Sub members live only in the staged
                // submarine patches, not in the tree yet. SeaQuest = 221
                // (2026-12-01) is a submarine too — excluded by name.
                // 2026-12-08: the 20 new submarines (enums 334..353)
                // are player-drivable only too — same exclusion, by
                // range. (The hostile water-NPC roster is the separate
                // WaterVehicleIds list — the 11 Deep subs only; the
                // 20 new ones are NOT added there.)
                if (((int)id >= 204 && (int)id <= 214) || id == VehicleId.SeaQuest
                    || ((int)id >= 334 && (int)id <= 353))
                {
                    continue;
                }
                // 2026-11-30 moon-rovers: traffic NPCs never use the
                // moon rovers. MoonRover = 219, MoonHauler = 220 are
                // lunar-surface vehicles — they would spawn on desert
                // roads / in the air. Moon NPC traffic spawns them
                // explicitly on the moon (separate work); this only
                // stops the ground spawner picking them.
                if (id == VehicleId.MoonRover || id == VehicleId.MoonHauler)
                {
                    continue;
                }
                // 2026-12-02 crashdrive2: traffic NPCs never use the
                // Crash Drive 2 cars (enums 261..295). The picker
                // serves BOTH the ground and the air spawns, and a
                // taxi / bus / tank flying in the sky is wrong; the
                // cars are garage-only until Jesse asks for CD2
                // traffic (which would need a ground-only picker).
                if ((int)id >= 261 && (int)id <= 295)
                {
                    continue;
                }
                // 2026-12-16 build #395 (v387, Jesse): the City
                // Destroyer is user-vehicle only, never an NPC.
                // This dynamic garage-roster picker is the only
                // traffic/proximity/space path that could select
                // it; the faction, mixture, ground, water, B5 and
                // Void rosters are fixed lists/ranges that do not
                // contain enum 368. It stays in every garage.
                if (id == VehicleId.CityDestroyerID4)
                {
                    continue;
                }
                // Build #527 (v519, Jesse 2026-12-24): the Void
                // Dragon is never an NPC outside the boss area
                // — it is only the Void Boss NPC. This dynamic
                // garage-roster picker (traffic / proximity /
                // space) was the path that could select it;
                // the faction, mixture, ground, water, B5 and
                // Void rosters are fixed lists/ranges without
                // enum 387. Player purchase/ownership is not
                // an NPC use and is unchanged.
                if (id == VehicleId.VoidDragonBossShip)
                {
                    continue;
                }
                // Build #518: GoF2 capital ships never drive
                // roads / generic traffic — they spawn as
                // faction space traffic and mission ships.
                if (Gof2ShipSpecs.IsCapital(id))
                {
                    continue;
                }
                // 2026-12-24: 250 die-cast cars are garage-only
                // (they would flood the traffic picker).
                if (DieCastCatalog.IsDieCast(id))
                {
                    continue;
                }
                VehicleData data = VehicleData.Get(id);
                if (data != null && data.DisplayName != id.ToString())
                {
                    roster.Add(id);
                }
            }

            if (roster.Count == 0)
            {
                return VehicleId.Duster;
            }

            return roster[UnityEngine.Random.Range(0, roster.Count)];
        }

        // 2026-12-04 (build #91, Jesse — Vossk skies are Vossk
        // ships): the authoritative Vossk ship set, from the tree
        // — the five GoF2 ships whose Gof2ShipSpecs.Faction is
        // "vossk" / "vossk_prototype" (VehicleOrigin.FromGof2Faction
        // maps both to VosskEmpire) plus GoF1 Hera, enum 89, display
        // "Vossk Carrier". All six have real VehicleData entries and
        // builder branches (GoF2: Gof2ShipSpecs.IsImported;
        // Hera: GarageVehicleSpecs.IsImported), so a Vossk flyer is
        // always a real Vossk ship — no Terran share is needed and
        // none is mixed in. The picker applies the same
        // VehicleData-entry rule as PickRandomVehicleId, so a ship
        // whose entry has not landed yet can never be picked.
        private static readonly VehicleId[] VosskShipIds = new VehicleId[]
        {
            VehicleId.Gof2HSoc, VehicleId.Gof2SKanarr, VehicleId.Gof2KSuukk,
            VehicleId.Gof2Nasrrk, VehicleId.Gof2NTirrk, VehicleId.Hera,
        };

        public static VehicleId PickVosskShipId()
        {
            for (int attempt = 0; attempt < VosskShipIds.Length; attempt++)
            {
                VehicleId id = VosskShipIds[UnityEngine.Random.Range(0, VosskShipIds.Length)];
                VehicleData data = VehicleData.Get(id);
                if (data != null && data.DisplayName != id.ToString())
                {
                    return id;
                }
            }
            return VehicleId.Hera;
        }

        // 2026-12-08 (build #256, Jesse — "a large variety of
        // many Terran ships in Terran space"): the authoritative
        // Terran ship set — the 17 GoF2 ships whose
        // Gof2ShipSpecs.Faction is "terran" (see
        // BUILD256_NOTES.md §2). All 17 have real VehicleData
        // entries and builder branches (Gof2ShipSpecs.IsImported),
        // so a Terran space NPC is always a real Terran ship.
        // Gof2Hera (GoF2 ship 26, Terran) is a DIFFERENT enum
        // member from Hera (GoF1, "Vossk Carrier") in
        // VosskShipIds — no conflict. GoF1 ships (81–97) carry
        // NO faction data in the tree and are excluded, not
        // invented. The picker applies the same VehicleData-entry
        // rule as PickVosskShipId, so a ship whose entry has not
        // landed yet can never be picked. Fallback is Gof2Teneta.
        private static readonly VehicleId[] TerranShipIds = new VehicleId[]
        {
            VehicleId.Gof2Teneta, VehicleId.Gof2Inflict, VehicleId.Gof2Anaan,
            VehicleId.Gof2Phantom, VehicleId.Gof2Ward, VehicleId.Gof2Groza,
            VehicleId.Gof2Hera, VehicleId.Gof2Taipan, VehicleId.Gof2Veteran,
            VehicleId.Gof2Furious, VehicleId.Gof2Razor6, VehicleId.Gof2Cormorant,
            VehicleId.Gof2Rhino, VehicleId.Gof2Gryphon, VehicleId.Gof2GrozaMkII,
            VehicleId.Gof2PhantomXT, VehicleId.Gof2TenetaRED,
        };

        public static VehicleId PickTerranShipId()
        {
            for (int attempt = 0; attempt < TerranShipIds.Length; attempt++)
            {
                VehicleId id = TerranShipIds[UnityEngine.Random.Range(0, TerranShipIds.Length)];
                VehicleData data = VehicleData.Get(id);
                if (data != null && data.DisplayName != id.ToString())
                {
                    return id;
                }
            }
            return VehicleId.Gof2Teneta;
        }

        // 2026-12-08 (build #257, Jesse — "Nivelian Home World
        // and Space should be full of Nivelian ships"): the
        // authoritative Nivelian ship set — the 10 GoF2 ships
        // whose Gof2ShipSpecs.Faction is "nivelian" (9) or
        // "elite_nivelian" (1, Ghost) — see BUILD257_NOTES.md
        // §6.2. Uniform pick, same VehicleData-entry rule as
        // PickVosskShipId / PickTerranShipId, so a ship whose
        // entry has not landed yet can never be picked.
        // GoF3 Nivelian ships (24 entries) are NOT used: they
        // carry no Faction field (name-prefix only), and the
        // design (§12.11) leaves that as an open decision for
        // Jesse — GoF2-only (10 types) until he says otherwise.
        // GoF1 ships carry no faction data and are excluded,
        // not invented. Fallback is Gof2Dace.
        private static readonly VehicleId[] NivelianShipIds = new VehicleId[]
        {
            VehicleId.Gof2Dace, VehicleId.Gof2Type43, VehicleId.Gof2Kinzer,
            VehicleId.Gof2Hatsuyuki, VehicleId.Gof2Aegir, VehicleId.Gof2Salvhn,
            VehicleId.Gof2NightOwl, VehicleId.Gof2BlueFyre, VehicleId.Gof2KinzerRS,
            VehicleId.Gof2Ghost,
        };

        public static VehicleId PickNivelianShipId()
        {
            // 2026-12-08 (build #302, Jesse — "have 30% of the
            // NPCs on the Nivelian homeworld the Spectre"): the
            // Spectre (GoF2 ship 63, black_guard) rolls first at
            // 30% before the uniform pick below, so ~30% of ALL
            // Nivelian NPC traffic is Spectres — air, ground-drive,
            // space, and proximity all funnel through this one
            // picker. The Spectre is black_guard, not a
            // Nivelian-faction ship, so this is Jesse's explicit
            // exception to the #257 faction set above. Same
            // VehicleData-entry rule as the uniform pick: if the
            // Spectre entry is ever invalid, fall through to the
            // uniform pick below (never return an invalid ship).
            // The remaining ~70% stays uniform over the 10
            // Nivelian ships (~7% each). Fallback stays Gof2Dace.
            if (UnityEngine.Random.Range(0, 100) < 30)
            {
                VehicleData specterData = VehicleData.Get(VehicleId.Gof2Specter);
                if (specterData != null && specterData.DisplayName != VehicleId.Gof2Specter.ToString())
                {
                    return VehicleId.Gof2Specter;
                }
            }
            for (int attempt = 0; attempt < NivelianShipIds.Length; attempt++)
            {
                VehicleId id = NivelianShipIds[UnityEngine.Random.Range(0, NivelianShipIds.Length)];
                VehicleData data = VehicleData.Get(id);
                if (data != null && data.DisplayName != id.ToString())
                {
                    return id;
                }
            }
            return VehicleId.Gof2Dace;
        }

        // 2026-12-08 (build #257, Jesse — "likewise Midorian
        // for Midorian"): the authoritative Midorian ship set —
        // the 7 GoF2 ships whose Gof2ShipSpecs.Faction is
        // "midorian" (see BUILD257_NOTES.md §6.2). Uniform pick,
        // same VehicleData-entry rule as the other faction
        // pickers. 7 types is the weakest variety of the three
        // (150 air ÷ 7 ≈ 21 each) — flagged to Jesse in the
        // design (§12.10: accept 7, or approve adding non-GoF2
        // Midorian hulls, none of which exist in the tree
        // today). Zero GoF3 / SC / GoF1 Midorian with faction
        // data. Fallback is Gof2Betty.
        private static readonly VehicleId[] MidorianShipIds = new VehicleId[]
        {
            VehicleId.Gof2Betty, VehicleId.Gof2Badger, VehicleId.Gof2Hector,
            VehicleId.Gof2NuyangII, VehicleId.Gof2Cicero, VehicleId.Gof2BergerCrossXT,
            VehicleId.Gof2BergerCrossSpecial,
        };

        public static VehicleId PickMidorianShipId()
        {
            for (int attempt = 0; attempt < MidorianShipIds.Length; attempt++)
            {
                VehicleId id = MidorianShipIds[UnityEngine.Random.Range(0, MidorianShipIds.Length)];
                VehicleData data = VehicleData.Get(id);
                if (data != null && data.DisplayName != id.ToString())
                {
                    return id;
                }
            }
            return VehicleId.Gof2Betty;
        }

        // 2026-12-08 (build #257, Jesse — the Pirate Home World
        // follows all the same guidelines as Nivelian and
        // Midorian): the authoritative Pirate ship set — the 10
        // GoF2 ships whose Gof2ShipSpecs.Faction is "pirates"
        // (see BUILD257_NOTES.md §6.2). Uniform pick, same
        // VehicleData-entry rule as the other faction pickers.
        // NOT counted: Black Guard Specter / Scimitar (a
        // separate hostile faction) and Gr'Gath paint variants
        // (Nivelian/Terran hulls with a paint job, not pirate
        // ships). GoF1 ships carry no faction data and are
        // excluded, not invented. Fallback is Gof2Hiro.
        private static readonly VehicleId[] PirateShipIds = new VehicleId[]
        {
            VehicleId.Gof2Hiro, VehicleId.Gof2Hernstein, VehicleId.Gof2Azov,
            VehicleId.Gof2Velasco, VehicleId.Gof2Tyrion, VehicleId.Gof2Mantis,
            VehicleId.Gof2Wasp, VehicleId.Gof2Bloodstar, VehicleId.Gof2GatorCustom,
            VehicleId.Gof2Darkzov,
        };

        public static VehicleId PickPirateShipId()
        {
            for (int attempt = 0; attempt < PirateShipIds.Length; attempt++)
            {
                VehicleId id = PirateShipIds[UnityEngine.Random.Range(0, PirateShipIds.Length)];
                VehicleData data = VehicleData.Get(id);
                if (data != null && data.DisplayName != id.ToString())
                {
                    return id;
                }
            }
            return VehicleId.Gof2Hiro;
        }

        // 2026-12-08 (build #260 — seven new home worlds):
        // world classification. IsNewWorld is all seven #260
        // worlds (Octopod 7 .. OldOnes 13); IsMixtureWorld is
        // the five with NO ship of their own (Octopod,
        // Bobolian, Ceti, Occular, Old Ones — Jesse, settled:
        // "mixture of ships for those that don't have any").
        // Grey and Leonid are NOT mixture worlds — each has
        // exactly one ship (Vol Noor / Draaken).
        // 2026-12-08 (build #264 — Kaamo World, Shima System):
        // Kaamo (14) joins both lists — it is the sixth
        // mixture world (Jesse, settled: "mixture"; the Kaamo
        // race has no ships of their own in GoF2, so faction
        // purity cannot apply here). IsNewWorld is now the
        // eight worlds Octopod 7 .. Kaamo 14; IsMixtureWorld
        // is now the six with no ship of their own.
        // 2026-12-08 (build #266 — Water World, Aqua System):
        // Water (15) joins both lists — it is the seventh
        // mixture world (Jesse, settled: "Mixture NPCs"; the
        // Water World has no faction of its own, so faction
        // purity cannot apply here). IsNewWorld is now the
        // nine worlds Octopod 7 .. Water 15; IsMixtureWorld
        // is now the seven with no ship of their own.
        // 2026-12-12 (build #377 — Sol planet worlds): the
        // seven Sol worlds are appended contiguously
        // (Mercury 20 .. Pluto 26), so one range test covers
        // them all instead of seven copies at every gate.
        private static bool IsSolWorld(WorldId world)
        {
            // Build #383: Earth (27) is deliberately outside
            // this range — it keeps the Terran NPC model
            // (presence gate, earth-traffic mixture, police,
            // raider roll), not the #377 mixture model.
            return (int)world >= 20 && (int)world <= 26;
        }

        private static bool IsNewWorld(WorldId world)
        {
            // 2026-12-12 (build #377 — Sol planet worlds):
            // Mercury..Pluto join — police suppressed and the
            // placeholder faction apply via this list.
            // Build #390 / v382: the 24 Dune worlds join —
            // police suppressed and the placeholder faction
            // apply via this list (Pluto model).
            return world == WorldId.Octopod || world == WorldId.Grey
                || world == WorldId.Bobolian || world == WorldId.Ceti
                || world == WorldId.Leonid || world == WorldId.Occular
                || world == WorldId.OldOnes || world == WorldId.Kaamo
                || world == WorldId.Water || IsSolWorld(world)
                || WorldData.IsGenericPlanetWorld(world);
        }

        private static bool IsMixtureWorld(WorldId world)
        {
            // 2026-12-12 (build #377 — Sol planet worlds):
            // Mercury..Pluto are mixture worlds (Water model:
            // neutral, 3-hit provoke, world retaliation on a
            // neutral kill, no police/raiders) — air, ground,
            // drive, sea, space and proximity all take the
            // PickMixtureShipId / neutral-sub branches below.
            // Build #390 / v382: the 24 Dune worlds are
            // mixture worlds too (Pluto model: neutral, 3-hit
            // provoke, world retaliation on a neutral kill, no
            // police/raiders).
            return world == WorldId.Octopod || world == WorldId.Bobolian
                || world == WorldId.Ceti || world == WorldId.Occular
                || world == WorldId.OldOnes || world == WorldId.Kaamo
                || world == WorldId.Water || IsSolWorld(world)
                || WorldData.IsGenericPlanetWorld(world);
        }

        // 2026-12-08 (build #260): the faction placeholder for
        // the seven new worlds. FactionId has NO minor-race
        // factions (no Grey / Octopod / Bobolian / Ceti /
        // Leonid / Occular / Old Ones entry — FactionData.cs
        // is another worker's file), so until those land, a
        // new-world NPC flies a random major faction — the
        // Terran/Mars precedent (PickRandomMajorFaction).
        // 2026-12-08 (build #264): Kaamo joins the same
        // placeholder (no Kaamo faction exists either — the
        // Kaamo Club is a station, not a faction with ships).
        // 2026-12-08 (build #266): Water joins the same
        // placeholder (no Water faction exists either — the
        // Water World is a planet of water, not a race's
        // homeworld with ships of its own).
        // The faction value is only the marker / tracer colour
        // and the -3 standing hit on a neutral kill; the
        // world's hostility grouping is the per-spawner
        // retaliation flag (RetaliationActiveForWorld), NOT
        // the faction, so a mixed marker never breaks the
        // "all NPCs of the world turn hostile" rule. FLAG:
        // when FactionData gains the seven minor-race
        // factions, point this helper at them instead.

        // Build #415 (Jesse 2026-12-19): the faction NPCs of a
        // world fly — every system in game (GoF1 kinds, GoF2
        // factions, GoF3 Neox, Alliances, Deep, Kaamo, Dune,
        // minor-race homeworlds), so ally/enemy standing and
        // Signatures work everywhere, not just the homeworlds.
        private FactionId FactionForWorld()
        {
            WorldId world = World;
            if (world == WorldId.Void) return FactionId.Voids;
            if (world == WorldId.Vossk || world == WorldId.Vossk2)
                return FactionId.VosskEmpire;
            if (world == WorldId.Nivelian || world == WorldId.Nivelian2)
                return FactionId.NivelianRepublic;
            if (world == WorldId.Midorian || world == WorldId.Midorian2
                || IsMidoSystemWorld(world))
                return FactionId.MidorianConfederation;
            if (world == WorldId.Pirate || world == WorldId.Pirate2
                || IsPirateTributeWorld(world))
                return FactionId.Pirates;
            if (world == WorldId.Kaamo) return FactionId.KaamoClub;
            if (WorldData.IsDuneWorld(world))
                return FactionId.Dune;
            switch (world)
            {
                case WorldId.Leonid: return FactionId.Leonid;
                case WorldId.Grey: return FactionId.Grey;
                case WorldId.Octopod: return FactionId.Octopod;
                case WorldId.Bobolian: return FactionId.Bobolian;
                case WorldId.Ceti: return FactionId.Ceti;
                case WorldId.Occular: return FactionId.Occular;
                case WorldId.OldOnes: return FactionId.OldOnes;
            }
            if (WorldData.IsGof2World(world))
            {
                switch (Gof2Data.FactionFor(world))
                {
                    case "Terran Federation":
                        return FactionId.TerranFederation;
                    case "Vossk Empire": return FactionId.VosskEmpire;
                    case "Nivelian Republic":
                        return FactionId.NivelianRepublic;
                    case "Mido Confederation":
                    case "Mido Confederation (pirate-run)":
                        return FactionId.MidorianConfederation;
                    default:
                        return FactionData.PickRandomMajorFaction();
                }
            }
            if (WorldData.IsNeoxWorld(world))
            {
                switch (NeoxData.NpcKindFor(world))
                {
                    case "Terran": return FactionId.TerranFederation;
                    case "Vossk": return FactionId.VosskEmpire;
                    case "Grey": return FactionId.Grey;
                    case "Pirate": return FactionId.Pirates;
                    default: return FactionId.Neox;
                }
            }
            if (WorldData.IsExtraWorld(world))
            {
                int xi = WorldData.ExtraIndex(world);
                if (xi >= 251)
                {
                    // Deep (Jewel's assignment): colonist, rebel,
                    // pirate and Aquarian worlds.
                    if (xi == 251) return FactionId.DeepColonists;
                    if (xi == 252) return FactionId.DeepRebels;
                    if (xi == 253) return FactionId.Pirates;
                    return FactionId.Aquarians;
                }
                if (xi >= 243) return FactionId.Alliances;
                switch (ExtraData.NpcKindFor(world))
                {
                    case "Terran": return FactionId.TerranFederation;
                    case "Vossk": return FactionId.VosskEmpire;
                    case "Nivelian":
                        return FactionId.NivelianRepublic;
                    case "Grey": return FactionId.Grey;
                    case "Pirate": return FactionId.Pirates;
                    default:
                        return FactionData.PickRandomMajorFaction();
                }
            }
            return FactionData.PickRandomMajorFaction();
        }

        private static FactionId FactionForNewWorld()
        {
            return FactionData.PickRandomMajorFaction();
        }

        // 2026-12-12 (build #377 — Sol planet worlds, Earth
        // 30/70, Jesse: Earth NPCs 30% Terran, mixture of the
        // rest): one coherent Earth traffic pick — the faction
        // is rolled ONCE (FactionData.PickRandomMajorFaction:
        // 30% Terran / 20% Vossk / 20% Nivelian / 30%
        // Midorian, i.e. 30% Terran and 70% the other major
        // factions) and the hull comes from THAT faction's
        // own picker, so hull and faction marker/tracer always
        // agree (no re-roll at SetFaction — callers thread the
        // out faction through). Wired for Earth (WorldId.
        // Terran, not the stunt area) flyers in SpawnOne
        // (regular + extra air), SpawnSpaceNpc and proximity
        // flyers. Ground/drive keep cars (PickRandomVehicleId
        // ground roster / PickGroundVehicleId) with the
        // existing PickRandomMajorFaction faction roll, sea
        // hostile subs, B5, raiders and police are unchanged.
        // The Nivelian pick carries its 30% Spectre roll
        // inside PickNivelianShipId, as in Nivelian space.
        private static VehicleId PickEarthTrafficShip(out FactionId faction)
        {
            faction = FactionData.PickRandomMajorFaction();
            switch (faction)
            {
                case FactionId.VosskEmpire: return PickVosskShipId();
                case FactionId.NivelianRepublic: return PickNivelianShipId();
                case FactionId.MidorianConfederation: return PickMidorianShipId();
                default: return PickTerranShipId();
            }
        }

        // 2026-12-08 (build #260, Jesse, SETTLED — Grey have
        // the Vol Noor; "fill the appropriate world with
        // each"): the Grey world is filled with Vol Noors
        // ONLY. Gof2VolNoor is GoF2 ship 42, the only Grey
        // ship ("The Vol Noor scout, a ship of the Grey
        // fleet"). Same VehicleData-entry rule as the other
        // faction pickers; the GoF1 VolNoor (218, same model)
        // is the fallback if the GoF2 entry has not landed.
        // The shade roll is NOT an id — it is the tint step
        // (RollGreyShadeIndex + ApplyWorldShadeTint, below):
        // the picker returns the hull, the spawn path rolls
        // 0 = original colours, 1..GreyShadeCount = a grey
        // shade, and tints the built NPC's hull materials.
        public static VehicleId PickGreyShipId()
        {
            VehicleData data = VehicleData.Get(VehicleId.Gof2VolNoor);
            if (data != null && data.DisplayName != VehicleId.Gof2VolNoor.ToString())
            {
                return VehicleId.Gof2VolNoor;
            }
            VehicleData fallback = VehicleData.Get(VehicleId.VolNoor);
            if (fallback != null && fallback.DisplayName != VehicleId.VolNoor.ToString())
            {
                return VehicleId.VolNoor;
            }
            return VehicleId.Gof2VolNoor;
        }

        // 2026-12-08 (build #260, Jesse, SETTLED — Leonid
        // have the Draaken; "fill the appropriate world with
        // each"): the Leonid world is filled with Draakens
        // ONLY. Draaken is GoF1 ship 45, a Bomber, the only
        // Leonid ship. Same shape as PickGreyShipId: the
        // picker returns the hull, the spawn path rolls the
        // shade (RollLeonidShadeIndex + ApplyWorldShadeTint).
        public static VehicleId PickLeonidShipId()
        {
            VehicleData data = VehicleData.Get(VehicleId.Draaken);
            if (data != null && data.DisplayName != VehicleId.Draaken.ToString())
            {
                return VehicleId.Draaken;
            }
            return VehicleId.Draaken;
        }

        // 2026-12-08 (build #260, Jesse, SETTLED — shade
        // painting: "Paint the ships in the Grey and Leonid
        // worlds various color shades based on the world
        // colors" + "Also include ships with original
        // colors"): 6 looks per world — 1 original + 5
        // shades — uniform pick (1/6 original, 5/6 shaded).
        // The 5 shades per world are fixed _BaseColor
        // multipliers (see GreyShades / LeonidShades below).
        // Runtime material tint at spawn, NOT separate vehicle
        // entries: these shades are NPC-only paints — making
        // 10 new garage entries would put ten near-duplicate
        // ships in every garage (design §6.2; the variants
        // rule is about player-facing garage vehicles).
        public const int GreyShadeCount = 5;
        public const int LeonidShadeCount = 5;

        // 2026-12-08 (build #260): the five Grey shades —
        // charcoal 0.55x, slate 0.75x, silver 1.25x,
        // blue-grey, warm-grey (multipliers on the stock
        // Vol Noor grey). Exact RGB values are an
        // implementation detail (design §6.2).
        private static readonly Color[] GreyShades = new Color[]
        {
            new Color(0.55f, 0.55f, 0.55f),
            new Color(0.75f, 0.75f, 0.78f),
            new Color(1.25f, 1.25f, 1.25f),
            new Color(0.75f, 0.82f, 0.95f),
            new Color(0.95f, 0.88f, 0.78f),
        };

        // 2026-12-08 (build #260): the five Leonid shades —
        // pale gold, deep gold, bronze, amber, bright gold
        // (multipliers on the stock Draaken hull). Jesse,
        // SETTLED: "Leonid world should be Gold."
        private static readonly Color[] LeonidShades = new Color[]
        {
            new Color(1.15f, 1.05f, 0.75f),
            new Color(0.85f, 0.65f, 0.25f),
            new Color(0.80f, 0.55f, 0.30f),
            new Color(1.10f, 0.70f, 0.25f),
            new Color(1.30f, 1.05f, 0.35f),
        };

        /// <summary>
        /// 2026-12-08 (build #260): roll one Grey look — 0 =
        /// original colours (no tint), 1..GreyShadeCount = a
        /// grey shade (GreyShades[index - 1]). Uniform pick:
        /// 1/6 original, 5/6 shaded.
        /// </summary>
        public static int RollGreyShadeIndex()
        {
            return UnityEngine.Random.Range(0, GreyShadeCount + 1);
        }

        /// <summary>
        /// 2026-12-08 (build #260): roll one Leonid look — 0 =
        /// original colours (no tint), 1..LeonidShadeCount = a
        /// gold shade (LeonidShades[index - 1]). Uniform pick:
        /// 1/6 original, 5/6 shaded.
        /// </summary>
        public static int RollLeonidShadeIndex()
        {
            return UnityEngine.Random.Range(0, LeonidShadeCount + 1);
        }

        /// <summary>
        /// 2026-12-08 (build #260): apply one shade tint to a
        /// built NPC — multiplies _BaseColor on the textured
        /// hull materials (URP/Lit + _BaseMap, the same filter
        /// NpcDarkGlow.CloneGlowMaterials uses, so flames /
        /// markers / tracers are never tinted). One clone per
        /// shared material, assigned back via sharedMaterial
        /// (same shape as the dark glow). Call BEFORE
        /// ApplyDarkGlow so the glow clones inherit the tint.
        /// </summary>
        private static void ApplyShadeTint(GameObject npcObject, Color tint)
        {
            if (npcObject == null)
            {
                return;
            }
            Renderer[] renderers = npcObject.GetComponentsInChildren<Renderer>(true);
            Dictionary<Material, Material> byShared = new Dictionary<Material, Material>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Material shared = renderers[i].sharedMaterial;
                if (shared == null || !shared.HasProperty("_BaseMap"))
                {
                    continue;
                }
                if (shared.shader == null || shared.shader.name != "Universal Render Pipeline/Lit")
                {
                    continue;
                }
                if (shared.GetTexture("_BaseMap") == null)
                {
                    continue;
                }
                Material clone;
                if (!byShared.TryGetValue(shared, out clone))
                {
                    clone = new Material(shared);
                    Color baseColor = clone.HasProperty("_BaseColor")
                        ? clone.GetColor("_BaseColor")
                        : Color.white;
                    clone.SetColor("_BaseColor", new Color(
                        baseColor.r * tint.r,
                        baseColor.g * tint.g,
                        baseColor.b * tint.b,
                        baseColor.a));
                    byShared.Add(shared, clone);
                }
                renderers[i].sharedMaterial = clone;
            }
        }

        /// <summary>
        /// 2026-12-08 (build #260): the shade step for a spawn
        /// path — rolls the look for this spawner's world and
        /// tints the built NPC, or does nothing. Grey + Vol
        /// Noor (either enum) rolls a grey shade; Leonid +
        /// Draaken rolls a gold shade; every other world / hull
        /// is untouched (mixture worlds fly stock colours).
        /// Call right after BuildVehicle, before Setup /
        /// ApplyDarkGlow.
        /// </summary>
        private void ApplyWorldShadeTint(GameObject npcObject, VehicleId id)
        {
            if (World == WorldId.Grey
                && (id == VehicleId.Gof2VolNoor || id == VehicleId.VolNoor))
            {
                int shade = RollGreyShadeIndex();
                if (shade > 0)
                {
                    ApplyShadeTint(npcObject, GreyShades[shade - 1]);
                }
                return;
            }
            if (World == WorldId.Leonid && id == VehicleId.Draaken)
            {
                int shade = RollLeonidShadeIndex();
                if (shade > 0)
                {
                    ApplyShadeTint(npcObject, LeonidShades[shade - 1]);
                }
            }
        }

        // 2026-12-08 (build #260 — mixture worlds, Jesse,
        // SETTLED: "mixture of ships for those that don't have
        // any"): the mixture pool — uniform pick over ALL
        // ship-type vehicles in the tree, 184 types:
        // GoF2 59 (enums 22..80) + GoF1 19 (17 ships 81..97
        // + Zephyr 217 + VolNoor 218) + Space Commander 26
        // (99..124) + GoF3 79 (125..203) + VoidCarrierV2 (98).
        // EXCLUDED by construction (outside every range):
        // ground vehicles (cars/buses — enums 0..21, 215/216
        // and the CD2 band 261..295), submarines (204..214,
        // 221, 334..353), moon rovers (219/220), the SC colour
        // variants (222..244), and the Batmobile/Batwing
        // specials (enums 0..21 — not ships in the NPC sense,
        // same exclusion the air picker already applies).
        // The pool INCLUDES the Vol Noor and the Draaken (they
        // are ships in the tree) — a mixture world can
        // occasionally show one; that is correct under
        // "mixture of ships". It also includes Void ships and
        // pirate ships (Bloodstar included — it is a Most
        // Wanted / pirate ship, NOT an Octopod ship, and is
        // never counted as one; it only appears here as one
        // mixture type among 184). No exclusions (proposed —
        // design §6.2). Same VehicleData-entry rule as
        // PickRandomVehicleId, so a ship whose entry has not
        // landed yet can never be picked; the live pool is
        // the design pool minus unlanded entries.
        public const int MixtureShipPoolCount = 184;

        // Build #402 (GoF2 systems): faction-appropriate NPC
        // ships — Terran / Vossk / Nivelian / Midorian fleets
        // in their own systems, pirates in pirate-run Loma,
        // mixture elsewhere (Alda / Her Jaza / Skavac /
        // Skor Terpa). Shima/Kaamo keeps its settled neutral
        // mixture (existing world, untouched).
        public static VehicleId PickGof2ShipId(WorldId world)
        {
            string faction = Gof2Data.FactionFor(world);
            if (faction == "Terran Federation") return PickTerranShipId();
            if (faction == "Vossk Empire") return PickVosskShipId();
            if (faction == "Nivelian Republic") return PickNivelianShipId();
            if (faction == "Mido Confederation") return PickMidorianShipId();
            if (faction.StartsWith("Mido Confederation")) return PickPirateShipId();
            return PickMixtureShipId();
        }

        // Build #403 (Neox Sector): location-appropriate NPC
        // ships — pirates in Icicles / Neo Vegas and the
        // other pirate-held locations, Vossk at Thorn /
        // Cornucopia / Shharrt, Grey at Transit 12 (Khador),
        // Terran at the colony/resort/base locations, mixture
        // elsewhere. Kind per location in NeoxData.
        public static VehicleId PickNeoxShipId(WorldId world)
        {
            string kind = NeoxData.NpcKindFor(world);
            if (kind == "Pirate") return PickPirateShipId();
            if (kind == "Vossk") return PickVosskShipId();
            if (kind == "Terran") return PickTerranShipId();
            if (kind == "Grey") return PickGreyShipId();
            return PickMixtureShipId();
        }

        public static VehicleId PickExtraShipId(WorldId world)
        {
            string kind = ExtraData.NpcKindFor(world);
            if (kind == "Pirate") return PickPirateShipId();
            if (kind == "Vossk") return PickVosskShipId();
            if (kind == "Terran") return PickTerranShipId();
            if (kind == "Nivelian") return PickNivelianShipId();
            if (kind == "Grey") return PickGreyShipId();
            return PickMixtureShipId();
        }

        public static VehicleId PickMixtureShipId()
        {
            List<VehicleId> roster = new List<VehicleId>();
            for (int v = 22; v <= 80; v++)
            {
                TryAddMixtureShip(roster, (VehicleId)v);
            }
            for (int v = 81; v <= 97; v++)
            {
                TryAddMixtureShip(roster, (VehicleId)v);
            }
            TryAddMixtureShip(roster, VehicleId.VoidCarrierV2);
            for (int v = 99; v <= 124; v++)
            {
                TryAddMixtureShip(roster, (VehicleId)v);
            }
            for (int v = 125; v <= 203; v++)
            {
                TryAddMixtureShip(roster, (VehicleId)v);
            }
            TryAddMixtureShip(roster, VehicleId.Zephyr);
            TryAddMixtureShip(roster, VehicleId.VolNoor);
            if (roster.Count == 0)
            {
                return VehicleId.Gof2Teneta;
            }
            return roster[UnityEngine.Random.Range(0, roster.Count)];
        }

        private static void TryAddMixtureShip(List<VehicleId> roster, VehicleId id)
        {
            VehicleData data = VehicleData.Get(id);
            if (data != null && data.DisplayName != id.ToString())
            {
                roster.Add(id);
            }
        }

        // 2026-12-05 (build #149 — Void homeworld, Jesse: "ONLY
        // Void ships from Galaxy on Fire 1 and 2, including Jesse's
        // Void Carrier — BOTH versions he has"): the authoritative
        // Void ship set, researched from the tree — NOT guessed:
        //   GoF2 "void" faction: EXACTLY ONE ship — Gof2VoidX (30,
        //     Gof2ShipSpecs.cs:264, Faction "void"). Every other
        //     GoF2 faction is terran / nivelian / midorian /
        //     pirates / vossk / etc.
        //   Jesse's Void ships: VoidCarrierV2 (98), VoidNecro
        //     (259), VoidCommandShip (260) — all with real
        //     VehicleData entries and builder branches.
        //   GoF1 Void ships: NONE — no GoF1 ship (81–97: Icarus,
        //     Centaur, Hiro, Hawk, H'Soc, Phantom, Ward, Groza,
        //     Hera, Razor 6, Fury, Wraith, Draaken, Rhino, Gryphon,
        //     Nasrrk, Skanarr) carries Void faction in the tree:
        //     VehicleOrigin.FactionFor only reads GoF2 (22–80),
        //     and the gof1ships work carries no faction data at
        //     all. Jesse's "Void ships from Galaxy on Fire 1"
        //     has NO matching roster entry — flag it, do not
        //     invent one (see BUILD149_NOTES.md).
        //   "BOTH Void Carrier versions": only VoidCarrierV2
        //     exists as a spawnable roster entry. "Void Carrier
        //     (v1)" is BLOCKED (no mesh, no texture) and "Void
        //     Carrier V3" is BLOCKED (no mesh — textures only)
        //     per driveships2_work/README.md. The second capital
        //     ship here is therefore VoidCommandShip (260,
        //     Jesse's own Void capital ship) alongside
        //     VoidCarrierV2 (98) — the best-evidenced reading,
        //     NOT a certainty (see BUILD149_NOTES.md).
        // The picker applies the same VehicleData-entry rule as
        // PickVosskShipId, so a ship whose entry has not landed
        // yet can never be picked. Fallback is Gof2VoidX — the
        // one GoF2 Void-faction ship.
        // Build #167 (2026-12-05, Jesse: "30% of void ships
        // should be voidx, 30% my void necro ship, 20% of one
        // void carrier, 20% of the other void carrier"):
        // VoidShipWeights are the pick weights (out of 100) in
        // VoidShipIds order — VoidX 30, VoidCarrierV2 20,
        // VoidNecro 30, VoidCommandShip 20. Was uniform 1/4
        // each. The #164 PLANET floors (first 5 air / 3 ground
        // forced VoidX) stay, so the REALIZED VoidX share runs
        // above 30% on the planet (air ~32%, ground ~34%). The
        // space floor (3 of 12) was dropped in the build #167
        // revision ("Make space exactly 30% VoidX"), so space is
        // now exactly 30/30/20/20 on average.
        // See BUILD167_NOTES.md for the Monte Carlo means.
        private static readonly VehicleId[] VoidShipIds = new VehicleId[]
        {
            VehicleId.Gof2VoidX, VehicleId.VoidCarrierV2,
            VehicleId.VoidNecro, VehicleId.VoidCommandShip,
        };

        private static readonly int[] VoidShipWeights = new int[] { 30, 20, 30, 20 };

        public static VehicleId PickVoidShipId()
        {
            for (int attempt = 0; attempt < VoidShipIds.Length; attempt++)
            {
                int roll = UnityEngine.Random.Range(0, 100);
                int acc = 0;
                VehicleId id = VehicleId.Gof2VoidX;
                for (int i = 0; i < VoidShipIds.Length; i++)
                {
                    acc += VoidShipWeights[i];
                    if (roll < acc)
                    {
                        id = VoidShipIds[i];
                        break;
                    }
                }
                VehicleData data = VehicleData.Get(id);
                if (data != null && data.DisplayName != id.ToString())
                {
                    return id;
                }
            }
            return VehicleId.Gof2VoidX;
        }

        // 2026-12-08 (build #270, Jesse — "B5 ships as npcs and
        // user ships"): the authoritative Babylon 5 ship set — all
        // 35 B5 ships (the 33 added by build #267, VehicleIds
        // 301–333, plus the 2 already in the tree: StarFury = 257
        // and ShadowShip = 258, "Babylon 5 Shadow Ship"). These
        // are Jesse's own ships, from many B5 races (Minbari,
        // Vorlon, Narn, Centauri, Shadow, etc.) — they do NOT
        // belong to any Groundfire faction, so they are NEVER
        // added to the faction rosters above. Instead they get
        // their own picker and their own NPC group (B5NpcCount
        // per world, SpawnB5Npc), so B5 ships fly as NPC traffic
        // in EVERY world alongside the faction rosters. Uniform
        // pick, same VehicleData-entry rule as the faction
        // pickers, so a ship whose entry has not landed yet can
        // never be picked. Fallback is StarFury — the most
        // established B5 ship in the tree (in since before #267).
        private static readonly VehicleId[] B5ShipIds = new VehicleId[]
        {
            VehicleId.StarFury, VehicleId.ShadowShip,
            VehicleId.BlueStarScout, VehicleId.NarnFrazi, VehicleId.MinbariNial,
            VehicleId.ShadowVessel, VehicleId.MinbariSharlin, VehicleId.VorlonTransport,
            VehicleId.VorlonDreadnaught, VehicleId.VorlonPlanetKiller, VehicleId.NarnBinTak,
            VehicleId.Zephyr109, VehicleId.Liandra, VehicleId.VorlonLightning,
            VehicleId.Whitestar, VehicleId.CentauriSentri, VehicleId.Excalibur,
            VehicleId.SoulHunter, VehicleId.AuroraStarfury, VehicleId.BadgerStarfury,
            VehicleId.ThunderboltStarfury, VehicleId.DraziSunHawk, VehicleId.VreeXorr,
            VehicleId.AuroraStarfuryV2, VehicleId.TestStarFury, VehicleId.DilgarCruiser,
            VehicleId.StribeCruiser, VehicleId.TechnomageShip, VehicleId.Lintira,
            VehicleId.MinbariGlider, VehicleId.GQuan, VehicleId.TLoth,
            VehicleId.Spitfire, VehicleId.ShadowScout, VehicleId.Tinashi,
        };

        public static VehicleId PickB5ShipId()
        {
            for (int attempt = 0; attempt < B5ShipIds.Length; attempt++)
            {
                VehicleId id = B5ShipIds[UnityEngine.Random.Range(0, B5ShipIds.Length)];
                VehicleData data = VehicleData.Get(id);
                if (data != null && data.DisplayName != id.ToString())
                {
                    return id;
                }
            }
            return VehicleId.StarFury;
        }

        /// <summary>
        /// 2026-12-04 (build #91): spawns one EXTRA neutral air NPC
        /// — one of the 100-per-world sky slots that are neutral
        /// forever (never raiders, never hostile on spawn). Same
        /// build path as SpawnOne(true) plus the extraNeutralAir
        /// index entry, so its death / despawn comes back neutral
        /// (no raider roll). Returns null at the cap of 200 or when
        /// the vehicle could not be built.
        /// 2026-12-05 (build #149 — Void homeworld): in Void the
        /// slot is the same shape but NOT neutral — SpawnOne
        /// makes every Void NPC a hostile Void ship, so a Void
        /// "extra air" NPC is a hostile Void ship that respawns
        /// as one (the extraNeutralAir index is a slot-type
        /// marker, not a neutrality guarantee, in Void).
        /// </summary>
        public GameObject SpawnExtraAirNpc(bool isStunt = false)
        {
            // 2026-12-08 (build #262 §6.2(c)): ambient scale-down —
            // an extra-air slot only spawns while the live extra-air
            // count is below the effective count (100 − live
            // wingmen). Gates both the initial seeding and the 20 s
            // respawn top-up (both flow through here); the initial
            // queue treats this as at-cap (see the atCap branch),
            // so a gated entry is dropped, not retried forever.
            if (extraNeutralAir.Count >= EffectiveExtraAirNpcCount)
            {
                return null;
            }
            GameObject npcObject = SpawnOne(true, isStunt);
            if (npcObject == null)
            {
                return null;
            }
            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI != null)
            {
                extraNeutralAir.Add(npcAI);
            }
            return npcObject;
        }

        /// <summary>
        /// 2026-12-08 (build #262 — wingmen, Jesse: GoF2-style
        /// wingmen): spawn one owned wingman in Formation around the
        /// player, reusing the ship-spawn machinery (VehicleBuilder +
        /// NpcAI.Setup, like SpawnSpaceNpc) — NOT the roam manifests.
        /// Wingmen live in activeWingmen, a separate population: they
        /// are NEVER counted in MaxActiveNpcs (200), never in the
        /// air+land lists, never in the respawn queue, and never
        /// subject to the raider roll. The five GoF2 orders the squad
        /// obeys (WingmanManager.CurrentOrder) are "Fire at will",
        /// "Attack my target", "Secure next waypoint",
        /// "Use EMP blaster" and "Use Laser" (the last two are the
        /// gun toggle, WingmanManager.CurrentGun — one shows at a
        /// time). A submarine ship (204–214) spawns as a water NPC;
        /// every other ship spawns as a flyer — and since build
        /// #337 (Jesse) every wingman dives with the player
        /// whatever it flies (NpcAI.UpdateWingman), so a launch
        /// from an underwater hangar simply starts in Formation at
        /// the player's depth.
        /// Returns null when the vehicle could not be built.
        /// </summary>
        public GameObject SpawnWingman(WingmanRuntime runtime)
        {
            if (runtime == null || runtime.data == null)
            {
                return null;
            }
            VehicleId id = runtime.data.shipId;
            // 2026-12-16 build #395 (v387, Jesse): never spawn a
            // City Destroyer wingman — it is user-vehicle only.
            // WingmanStore.AllShips no longer offers it; this
            // guard covers a pre-v387 save that already hired
            // one, substituting a Duster for the spawn only
            // (the saved roster entry is not rewritten).
            if (id == VehicleId.CityDestroyerID4)
            {
                Debug.LogWarning("[NpcSpawner] City Destroyer wingman "
                    + "substituted with Duster (user-vehicle only).");
                id = VehicleId.Duster;
            }
            // Build #527 (v519, Jesse): never spawn a Void
            // Dragon wingman — it is only the boss-area boss
            // NPC. WingmanStore.AllShips no longer offers it;
            // this covers a pre-v519 save that hired one,
            // substituting a Duster for the spawn only.
            if (id == VehicleId.VoidDragonBossShip)
            {
                Debug.LogWarning("[NpcSpawner] Void Dragon wingman "
                    + "substituted with Duster "
                    + "(boss-area boss NPC only).");
                id = VehicleId.Duster;
            }
            // Build #529 (Jesse): the Terran aircraft carrier
            // only appears in space.
            // Build #530 (v522, Jesse): freighters and
            // battleships are space-only too — a capital
            // wingman only launches in space; on a planet a
            // Duster flies the slot instead (spawn only,
            // roster unchanged).
            if (IsSpaceOnlyCapital(id)
                && !JumpGateSystem.IsInSpace)
            {
                Debug.LogWarning("[NpcSpawner] Capital wingman "
                    + id + " substituted with Duster "
                    + "(freighters/battleships/carrier are "
                    + "space-only).");
                id = VehicleId.Duster;
            }
            bool isSub = (int)id >= 204 && (int)id <= 214;
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(id, false);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NpcSpawner] Build failed for wingman vehicle " + id + " (skipped): " + e.Message);
                return null;
            }
            if (npcObject == null)
            {
                return null;
            }

            // 2026-12-08 (build #260): Grey / Leonid shade tint —
            // before Setup / ApplyDarkGlow, so the dark-glow clones
            // inherit the tint. No-op outside Grey / Leonid.
            ApplyWorldShadeTint(npcObject, id);

            npcObject.name = "NPC_Wingman_" + id.ToString() + "_" + runtime.rosterIndex;
            Vector3 playerPos = PlayerPosition();
            Vector3 playerFwd = Vector3.forward;
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.PlayerVehicle != null)
            {
                playerFwd = gm.PlayerVehicle.transform.forward;
            }
            Vector3 spawnPosition = WingmanManager.FormationSlotFor(
                runtime.rosterIndex, playerPos, playerFwd, 10f);
            npcObject.transform.position = spawnPosition;
            npcObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);

            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
            {
                npcAI = npcObject.AddComponent<NpcAI>();
            }

            // 2026-11-30 (Jesse): NPC hull comes from the source
            // games (NpcAI.HullForNpcVehicle — GoF2 / source-game
            // hull, else the 3000 fallback), never from the player's
            // weapon damage. The chosen ship's hull / armour / speed /
            // handling apply (design §3.2); the guns do not vary by
            // ship — lasers + EMP only (NpcAI wingman mode).
            float playerMaxHealth = PlayerMaxHealth();
            npcAI.Setup(spawnPosition, !isSub, false, id,
                NpcAI.HullForNpcVehicle(id),
                NpcAI.HostileDamageFraction * playerMaxHealth,
                isWater: isSub);
            npcAI.OwningSpawner = this;
            npcAI.MarkWingman(runtime);
            // 2026-12-06 (build #191): dark glow — visible in
            // space and at night, off by day (NpcDarkGlow).
            npcAI.ApplyDarkGlow(World);
            runtime.ai = npcAI;
            runtime.alive = true;
            activeWingmen.Add(runtime);
            if (garageHidden)
            {
                HideNpcRenderers(npcAI);
            }
            return npcObject;
        }

        /// <summary>
        /// 2026-12-08 (build #270, Jesse — "B5 ships as npcs and
        /// user ships"): spawns one Babylon 5 NPC — a flyer from
        /// the B5 roster (PickB5ShipId), at least 150 m from the
        /// player. Same build path as SpawnOne(true) plus the
        /// b5Npcs index entry, so its death / despawn comes back
        /// as a B5 NPC (no raider roll, ever — like the extra
        /// neutral air slots). Returns null at the cap of 200 or
        /// when the vehicle could not be built. The ship is a B5
        /// ship, but the NPC's faction follows the world's rule
        /// (SpawnOne's rule: the world's own faction in Vossk /
        /// Void / Nivelian / Midorian / Pirate, a random major
        /// faction in Terran / Mars) — faction here is the
        /// marker / tracer / retaliation grouping every NPC in
        /// the world shares, NOT a claim that the B5 ship
        /// belongs to that faction (no B5 ship is in any faction
        /// roster). In Void the slot is hostile from spawn, like
        /// every Void NPC (the b5Npcs index is a slot-type marker,
        /// not a neutrality guarantee, in Void).
        /// </summary>
        public GameObject SpawnB5Npc(bool isStunt = false)
        {
            if (ActiveNpcs >= MaxActiveNpcs)
            {
                return null;
            }

            VehicleId id = PickB5ShipId();
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(id, false);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NpcSpawner] Build failed for B5 NPC vehicle " + id + " (skipped): " + e.Message);
                return null;
            }
            if (npcObject == null)
            {
                return null;
            }

            npcObject.name = "NPC_B5_" + id.ToString();
            Vector3 spawnPosition = isStunt
                ? PickStuntAirPoint()
                : PickAirPoint();
            npcObject.transform.position = spawnPosition;
            npcObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);

            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
            {
                npcAI = npcObject.AddComponent<NpcAI>();
            }

            float playerMaxHealth = PlayerMaxHealth();
            npcAI.Setup(spawnPosition, true, false, id,
                NpcAI.HullForNpcVehicle(id),
                NpcAI.HostileDamageFraction * playerMaxHealth);
            npcAI.ApplyDarkGlow(World);
            npcAI.SetFaction(FactionForWorld());
            npcAI.OwningSpawner = this;
            if (isStunt)
            {
                npcAI.MarkStuntNpc();
            }
            if (World == WorldId.Void)
            {
                npcAI.StartHostileOnSight();
            }
            else if (RetaliationActiveForWorld())
            {
                npcAI.StartRetaliation();
            }
            b5Npcs.Add(npcAI);
            activeNpcs.Add(npcAI);
            if (garageHidden)
            {
                HideNpcRenderers(npcAI);
            }
            return npcObject;
        }

        /// <summary>
        /// 2026-12-03 (build #74, Jesse — drive-only NPCs): the
        /// ground-vehicle roster for the drive-only population.
        /// Car-shaped garage vehicles ONLY — never a ship (a GoF2
        /// ship "driving" a road is what the mixed roster does
        /// today), never a submarine, never a moon rover, never a
        /// CD2 vehicle (Jesse has not asked for CD2 traffic — the
        /// ground-only CD2 picker stays unoffered / unbuilt), never
        /// the raider vehicles (Duster / Mammoth — those ARE the
        /// RaiderSpawner raiders), never the police vehicles
        /// (DeLorean / PoliceCar — those ARE the police response),
        /// never the VTOL Nemesis (an aircraft). Same
        /// VehicleData-entry rule as PickRandomVehicleId: an id
        /// without a real table entry is skipped, so a vehicle
        /// whose entry has not landed yet can never be picked.
        /// Falls back to the Batmobile — a ground vehicle with an
        /// entry and a builder branch since the first builds.
        /// </summary>
        public static VehicleId PickGroundVehicleId()
        {
            VehicleId[] groundVehicles = new VehicleId[]
            {
                VehicleId.Batmobile,
                VehicleId.Bulwark,
                VehicleId.TerzoMillennio,
                VehicleId.MercHovercar,
                VehicleId.CyberpunkHovercar,
                VehicleId.FlyingCar,
                VehicleId.SciFiCar,
                VehicleId.TronCitizenCar,
                VehicleId.RetroCar,
                VehicleId.FutureCar,
                VehicleId.Whaler,
                VehicleId.CyberpunkCar,
                VehicleId.Corvette,
                VehicleId.MuscleCar,
                VehicleId.CyberpunkCar2,
                VehicleId.MagicSchoolBus,
                VehicleId.MagicSchoolBusNormal,
                VehicleId.Tumbler,
                VehicleId.Batpod,
                VehicleId.TumblerRigged,
                VehicleId.TumblerTracks,
                VehicleId.TumblerCanon,
            };
            List<VehicleId> roster = new List<VehicleId>();
            for (int i = 0; i < groundVehicles.Length; i++)
            {
                VehicleData data = VehicleData.Get(groundVehicles[i]);
                if (data != null && data.DisplayName != groundVehicles[i].ToString())
                {
                    roster.Add(groundVehicles[i]);
                }
            }
            if (roster.Count == 0)
            {
                return VehicleId.Batmobile;
            }
            return roster[UnityEngine.Random.Range(0, roster.Count)];
        }

        private void Awake()
        {
            World = s_createWorld;
            s_createWorld = WorldId.Terran;
            if (s_instances.ContainsKey(World) && s_instances[World] != this)
            {
                Destroy(gameObject);
                return;
            }

            s_instances[World] = this;
        }

        private void OnDestroy()
        {
            NpcSpawner current;
            if (s_instances.TryGetValue(World, out current) && current == this)
            {
                s_instances.Remove(World);
            }
        }

        private void Update()
        {
            float now = Time.time;

            // 2026-12-02 (galaxy map, build 18 — Vossk copy):
            // presence gate. The Vossk population only exists while
            // the player is in the Vossk world — without this it
            // would churn (spawn at Vossk points, far-despawn,
            // respawn) from the moment EnsureVossk runs, even before
            // the player ever visits. The first presence spawns the
            // opening population (GameManager.Start only spawns the
            // Terran one). Leaving clears the population quietly
            // (MoonNpcSpawner pattern) and resets the retaliation
            // flag — the PROVISIONAL reset rule (see
            // TriggerVosskRetaliation): hostile while on the Vossk
            // homeworld after a Vossk kill, resetting when the player
            // leaves the Vossk world. Jesse has NOT specified the
            // duration / reset — this is a guess for him to confirm
            // or change. 2026-12-05 (build #121): the Terran
            // instance has the mirror gate below — it used to run
            // ungated while the player was in Vossk (it already
            // churns the same way in space / the mine, where
            // CurrentWorld stays Terran).
            if (World == WorldId.Vossk)
            {
                if (GameManager.CurrentWorld != WorldId.Vossk)
                {
                    // 2026-12-08 (build #255): the clear guard
                    // includes activeSpaceNpcs — the Void gate
                    // below already does. Without it the 40
                    // Vossk space NPCs would keep simulating
                    // after the player left Vossk.
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (vosskRetaliationActive)
                    {
                        ClearRetaliation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-05 (build #149 — Void homeworld): presence
            // gate, Void mirror of the Vossk gate above (the #121
            // pattern). The Void population only exists while the
            // player is in the Void world — without this it would
            // churn (spawn at Void points, far-despawn, respawn)
            // from the moment EnsureVoid runs, even before the
            // player ever visits. The first presence spawns the
            // opening population (GameManager.Start only spawns
            // the Terran one). Leaving clears the population
            // quietly (ClearPopulation, same count guard so an
            // already-empty world never resets the spawn flag)
            // and returns; coming back re-seeds via
            // !initialSpawnDone, exactly like the Vossk return.
            // No retaliation flag to reset: Void NPCs are hostile
            // from spawn, not neutral-until-destroyed, so there
            // is no flag to clear. Space and the mine keep the
            // population: CurrentWorld stays Void there, so the
            // gate does not fire — the land/air NPCs keep
            // simulating (clamped to the land rect, as in
            // Terran/Vossk) and the space NPCs keep orbiting
            // while the player is in Void space.
            if (World == WorldId.Void)
            {
                if (GameManager.CurrentWorld != WorldId.Void)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                    // 2026-12-05 (build #151 — Void homeworld):
                    // the one-shot arrival heads-up (build #149
                    // flag): the 200 hostile Void ships start
                    // chasing the moment the population seeds, with
                    // no heads-up until now. Fired here — the one
                    // place every arrival channel (gate / Kahdor /
                    // galaxy map) passes through — and only once per
                    // session (the flag is never reset; returning to
                    // Void re-seeds but never re-toasts).
                    if (!voidArrivalToastShown && HUD.IsCreated)
                    {
                        voidArrivalToastShown = true;
                        HUD.Instance.ShowMessage("Welcome to the Void — everything here is hostile", 4f);
                    }
                }
            }

            // 2026-12-06 (build #186 — Martian Prime): presence
            // gate, Mars mirror of the Vossk/Void gates above.
            // The Mars population only exists while the player is
            // in the Mars world — without this it would churn
            // (spawn at Mars points, far-despawn, respawn) from
            // the moment EnsureMars runs, even before the player
            // ever visits. The first presence spawns the opening
            // population. Leaving clears the population quietly
            // (ClearPopulation, same count guard so an already-
            // empty world never resets the spawn flag) and
            // returns; coming back re-seeds via !initialSpawnDone,
            // exactly like the Vossk return. No retaliation flag
            // to reset: Mars NPCs are neutral like Terran's, and
            // the police response is the Terran one. Space and
            // the mine keep the population: CurrentWorld stays
            // Mars there, so the gate does not fire.
            if (World == WorldId.Mars)
            {
                if (GameManager.CurrentWorld != WorldId.Mars)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-08 (build #257 — Nivelian Home World):
            // presence gate, Nivelian mirror of the Vossk/Mars
            // gates above. Leaving clears the population quietly
            // and resets the retaliation flag (the Vossk
            // provisional reset — see TriggerNivelianRetaliation:
            // a PROPOSAL, not Jesse's decision). Space and the
            // mine keep the population: CurrentWorld stays
            // Nivelian there, so the gate does not fire.
            if (World == WorldId.Nivelian)
            {
                if (GameManager.CurrentWorld != WorldId.Nivelian)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (nivelianRetaliationActive)
                    {
                        ClearRetaliation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-08 (build #257 — Midorian Planet):
            // presence gate, Midorian mirror of the Nivelian gate
            // above. Same rules: population only while the player
            // is in the Midorian world; leaving clears it quietly
            // and resets the retaliation flag (provisional reset
            // — see TriggerMidorianRetaliation).
            if (World == WorldId.Midorian)
            {
                if (GameManager.CurrentWorld != WorldId.Midorian)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (midorianRetaliationActive)
                    {
                        ClearRetaliation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-08 (build #257 — Pirate Home World):
            // presence gate, Pirate mirror of the Nivelian gate
            // above. Leaving clears the population quietly and
            // resets the whole bribe state (offered / paid /
            // hostile), so re-entering shows a fresh offer
            // computed from the player's current credits. The
            // first presence also shows the bribe offer (Jesse,
            // SETTLED 2026-12-08 00:55 EST — see OfferPirate-
            // Bribe). No police in the Pirate world (police = 0,
            // task brief; Vossk/Void precedent) and no raider
            // roll (a pirate NPC is already a pirate).
            if (World == WorldId.Pirate)
            {
                if (GameManager.CurrentWorld != WorldId.Pirate)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (pirateBribeOffered || pirateBribePaid || pirateHostile)
                    {
                        ClearPirateBribeState();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
                if (!pirateBribeOffered)
                {
                    OfferPirateBribe();
                }
            }

            // 2026-12-08 (build #260 — Octopod Home World):
            // presence gate, Octopod mirror of the Nivelian gate
            // above. Population only while the player is in the
            // Octopod world; leaving clears it quietly and resets
            // the retaliation flag (the Vossk provisional reset
            // — see TriggerOctopodRetaliation: a PROPOSAL, not
            // Jesse's decision). No police, no raider roll.
            if (World == WorldId.Octopod)
            {
                if (GameManager.CurrentWorld != WorldId.Octopod)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (octopodRetaliationActive)
                    {
                        ClearRetaliation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-08 (build #260 — Grey Home World, Torus):
            // presence gate, Grey mirror of the Octopod gate
            // above. Same rules: population only while the player
            // is in the Grey world; leaving clears it quietly
            // and resets the retaliation flag (provisional reset
            // — see TriggerGreyRetaliation). No police, no raider
            // roll, no water NPCs (a sub is not a Vol Noor).
            if (World == WorldId.Grey)
            {
                if (GameManager.CurrentWorld != WorldId.Grey)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (greyRetaliationActive)
                    {
                        ClearRetaliation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-08 (build #260 — Bobolian Home World):
            // presence gate, Bobolian mirror of the Octopod gate
            // above. Same rules (provisional retaliation reset —
            // see TriggerBobolianRetaliation). No police, no
            // raider roll.
            if (World == WorldId.Bobolian)
            {
                if (GameManager.CurrentWorld != WorldId.Bobolian)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (bobolianRetaliationActive)
                    {
                        ClearRetaliation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-08 (build #260 — Ceti Home World, Koiss):
            // presence gate, Ceti mirror of the Octopod gate
            // above. Same rules (provisional retaliation reset —
            // see TriggerCetiRetaliation). No police, no raider
            // roll.
            if (World == WorldId.Ceti)
            {
                if (GameManager.CurrentWorld != WorldId.Ceti)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (cetiRetaliationActive)
                    {
                        ClearRetaliation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-08 (build #260 — Leonid Home World):
            // presence gate, Leonid mirror of the Octopod gate
            // above. Same rules (provisional retaliation reset —
            // see TriggerLeonidRetaliation). No police, no raider
            // roll, no water NPCs (a sub is not a Draaken).
            if (World == WorldId.Leonid)
            {
                if (GameManager.CurrentWorld != WorldId.Leonid)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (leonidRetaliationActive)
                    {
                        ClearRetaliation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-08 (build #260 — Occular Home World):
            // presence gate, Occular mirror of the Octopod gate
            // above. Same rules (provisional retaliation reset —
            // see TriggerOccularRetaliation). No police, no raider
            // roll.
            if (World == WorldId.Occular)
            {
                if (GameManager.CurrentWorld != WorldId.Occular)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (occularRetaliationActive)
                    {
                        ClearRetaliation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-08 (build #260 — Old Ones Home World):
            // presence gate, Old Ones mirror of the Octopod gate
            // above. Same rules (provisional retaliation reset —
            // see TriggerOldOnesRetaliation). No police, no raider
            // roll. The hostile-guardian alternative (Void-style,
            // attack on sight, defending the caches) is NOT
            // implemented — proposed in design §6.3 as the one
            // exception to consider; the default here is the
            // same neutral-until-provoked rule as the other six.
            if (World == WorldId.OldOnes)
            {
                if (GameManager.CurrentWorld != WorldId.OldOnes)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (oldOnesRetaliationActive)
                    {
                        ClearRetaliation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-08 (build #264 — Kaamo World, Jesse,
            // SETTLED 2026-12-08 ~01:44 EST: "All neutral npcs,
            // no hostiles"): presence gate, Kaamo mirror of the
            // Old Ones gate above. Population only while the
            // player is in the Kaamo world; leaving clears it
            // quietly. There is NO retaliation flag to reset
            // here — Kaamo NPCs never turn hostile (see
            // KaamoNoRetaliation / TriggerKaamoRetaliation),
            // so no ClearRetaliation call. No police, no raider
            // roll.
            if (World == WorldId.Kaamo)
            {
                if (GameManager.CurrentWorld != WorldId.Kaamo)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-08 (build #266 — Water World, Aqua
            // System): presence gate, Water mirror of the
            // Kaamo gate above. Population only while the
            // player is in the Water world; leaving clears it
            // quietly and resets the retaliation flag (the
            // Vossk provisional reset — see TriggerWater-
            // Retaliation: a PROPOSAL, not Jesse's decision).
            // No police, no raider roll.
            if (World == WorldId.Water)
            {
                if (GameManager.CurrentWorld != WorldId.Water)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (waterRetaliationActive)
                    {
                        ClearRetaliation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-09 (build #307 — Vossk System): presence
            // gate, Vossk2 mirror of the Vossk gate above.
            // Population only while the player is in the Vossk2
            // world; leaving clears it quietly and resets the
            // retaliation flag (the Vossk provisional reset —
            // the copy inherits the source's rule: neutral until
            // provoked, then ALL attack). No police, no raider
            // roll.
            if (World == WorldId.Vossk2)
            {
                if (GameManager.CurrentWorld != WorldId.Vossk2)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (vosskRetaliationActive)
                    {
                        ClearRetaliation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-09 (build #307 — Nivelian System): presence
            // gate, Nivelian2 mirror of the Nivelian gate above.
            // Same rules: population only while the player is in
            // the Nivelian2 world; leaving clears it quietly and
            // resets the retaliation flag (the Vossk provisional
            // reset — see TriggerNivelianRetaliation).
            if (World == WorldId.Nivelian2)
            {
                if (GameManager.CurrentWorld != WorldId.Nivelian2)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (nivelianRetaliationActive)
                    {
                        ClearRetaliation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-09 (build #307 — Midorian System): presence
            // gate, Midorian2 mirror of the Midorian gate above.
            // Same rules: population only while the player is in
            // the Midorian2 world; leaving clears it quietly and
            // resets the retaliation flag (the Vossk provisional
            // reset — see TriggerMidorianRetaliation).
            if (World == WorldId.Midorian2)
            {
                if (GameManager.CurrentWorld != WorldId.Midorian2)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (midorianRetaliationActive)
                    {
                        ClearRetaliation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-09 (build #307 — Shima System): presence
            // gate, Pirate2 mirror of the Pirate gate above.
            // Leaving clears the population quietly and resets
            // the whole bribe state (offered / paid / hostile),
            // so re-entering shows a fresh offer computed from
            // the player's current credits. The first presence
            // also shows the bribe offer (the copy inherits the
            // source's bribe rule). No police in the Pirate2
            // world (police = 0) and no raider roll (a pirate
            // NPC is already a pirate).
            if (World == WorldId.Pirate2)
            {
                if (GameManager.CurrentWorld != WorldId.Pirate2)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (pirateBribeOffered || pirateBribePaid || pirateHostile)
                    {
                        ClearPirateBribeState();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
                if (!pirateBribeOffered)
                {
                    OfferPirateBribe();
                }
            }

            // 2026-12-12 (build #377 — Sol planet worlds):
            // presence gate, one block for all seven Sol
            // worlds (IsSolWorld) instead of seven copies —
            // each spawner instance only ever owns its own
            // World, so comparing CurrentWorld to World is
            // the same test the per-world gates above make.
            // Population only while the player is in this
            // Sol world; leaving clears it quietly and resets
            // the retaliation flag (the Vossk provisional
            // reset — see TriggerSolRetaliation). No police,
            // no raider roll (mixture worlds, Water model).
            // Build #390 / v382: the same presence gate covers
            // the 24 Dune worlds — each spawner instance owns
            // its own population / retaliation flag, so Dune
            // planets never share state.
            if (IsSolWorld(World) || WorldData.IsGenericPlanetWorld(World))
            {
                if (GameManager.CurrentWorld != World)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || activeSpaceNpcs.Count > 0 || activeProximityNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    if (solRetaliationActive)
                    {
                        ClearRetaliation();
                    }
                    // Build #403 / v395 (Jesse): leaving a GoF2 /
                    // Neox pirate planet resets its tribute state
                    // exactly like leaving the Pirate world.
                    if (IsPirateTributeWorld(World)
                        && (pirateBribeOffered || pirateBribePaid
                            || pirateHostile))
                    {
                        ClearPirateBribeState();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
                // Build #403 / v395 (Jesse): first presence on a
                // GoF2 / Neox pirate planet shows the tribute
                // offer, same as the Pirate world gate above.
                if (IsPirateTributeWorld(World) && !pirateBribeOffered)
                {
                    OfferPirateBribe();
                }
            }

            // 2026-12-08 (build #269 — Pirate bribe PAY/REFUSE
            // buttons, Jesse, 2026-12-08 10:45 EST "Yes make the
            // pirate pay/refuse button"): the pay / refuse window.
            // While the offer is pending, the player pays with the
            // PAY button or refuses with the REFUSE button
            // (MobileControls — the provisional INTERACT binding
            // is REMOVED: an unrelated INTERACT press could
            // accidentally pay). Silence past the deadline counts
            // as a refusal. Runs only while the player is in the
            // Pirate world (the gate above returns otherwise).
            // 2026-12-09 (build #307): the Pirate2 copy inherits
            // the same window — the gate above covers both
            // worlds, and the per-spawner instance state carries
            // the copy's own bribe state.
            if (IsPirateTributeWorld(World) && pirateBribeOfferPending)
            {
                if (Time.time > pirateBribeDueTime)
                {
                    RefusePirateBribe();
                }
            }

            // 2026-12-05 (build #121, Jesse — Vossk is very laggy):
            // presence gate, Terran mirror of the Vossk gate above.
            // The Terran population (204 NPCs: 50 ground + 50
            // regular air + 100 extra neutral air + 12 drive + 4
            // water, each with its own NpcAI steering / scanning
            // every frame) used to keep simulating while the player
            // was in Vossk — 20,000 m away, past the 6,000 m far
            // plane, invisible, and build #112 removed the 300 m
            // far-despawn so they roam the whole Terran map and
            // never die. Leaving for Vossk now clears them quietly
            // (same ClearPopulation, same count guard so an already
            // empty world never resets the spawn flag) and returns;
            // coming back re-seeds via !initialSpawnDone, exactly
            // like the Vossk return. Space and the mine keep the
            // population: CurrentWorld stays Terran there, so the
            // gate does not fire. The stunt swap below still runs
            // on return and corrects the manifest if the player
            // comes back into / out of the stunt rect.
            if (World == WorldId.Terran)
            {
                if (GameManager.CurrentWorld != WorldId.Terran)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-13 (build #383 — Earth separate world):
            // presence gate, Terran mirror — the Earth
            // population only exists while the player is in
            // Earth; leaving clears it and return re-seeds.
                        if (World == WorldId.Earth)
            {
                if (GameManager.CurrentWorld != WorldId.Earth)
                {
                    if (activeNpcs.Count > 0 || activePolice.Count > 0 || activeWaterNpcs.Count > 0 || pendingRespawns.Count > 0)
                    {
                        ClearPopulation();
                    }
                    return;
                }
                if (!initialSpawnDone)
                {
                    SpawnInitial();
                }
            }

            // 2026-12-04 (build #103, Jesse — same NPC count in
            // the stunt area): stunt presence gate (Terran only).
            // The same pattern as the Vossk gate above, but for
            // the stunt area: the Terran land population only
            // exists while the player is on land, and the stunt
            // population only while the player is in the stunt
            // area. Without this the Terran spawner picks land
            // points 60 km from a player in the stunt area, so
            // they instantly far-despawn and churn — the stunt
            // area stays empty. Entering clears the land
            // population and enqueues the stunt manifest (the
            // same 200 counts); leaving clears the stunt
            // population and re-enqueues the land manifest.
            // POSITION-based (StuntArea.Contains), NOT the
            // StuntGate.IsInStuntArea flag: the flag is only set
            // / cleared by the gate teleports, so a Kahdor jump
            // out of the stunt area to a land town would leave
            // it stale-true and the stunt population would stay
            // active 60 km from the player. The rect is the
            // authority — it is right for gate transit, Kahdor
            // jumps, and save loads alike. Runs before the
            // queue drain below, so a swap never lets a land
            // NPC spawn into the stunt area (or vice versa).
            if (World == WorldId.Terran)
            {
                // 2026-12-24 (build #514, Jesse): stunt area removed —
                // the Terran population never swaps to a stunt manifest.
                bool playerInStunt = false;
                if (playerInStunt != stuntPopulationActive)
                {
                    ClearPopulation();
                    stuntPopulationActive = playerInStunt;
                    SpawnInitial();
                }
            }

            // 2026-12-04 (build #91): drain the staggered initial
            // spawn (a few per frame). Runs after the Vossk presence
            // gate above, so it never builds the Vossk population
            // while the player is elsewhere.
            // 2026-12-08 (build #257 — proximity NPCs, Jesse,
            // 2026-12-08 01:17–01:18 EST): top up the
            // near-the-user set. Placed AFTER every presence gate
            // (including the Terran gate above — a call before it
            // would top up the Terran set while the player is in
            // another world) and after the stunt swap (entering
            // the stunt area clears the population; the top-up
            // itself never spawns in the stunt area or
            // underground — see UpdateProximityNpcs).
            UpdateProximityNpcs();
            ProcessInitialSpawnQueue();

            if (policePending && now >= policeDueTime)
            {
                policePending = false;
                try
                {
                    SpawnPolice();
                }
                catch (Exception e)
                {
                    // 2026-11-29: a police-build failure must not abort
                    // the rest of Update (respawns + sweep below).
                    Debug.LogWarning("[NpcSpawner] Police spawn failed: " + e.Message);
                }
            }

            for (int i = pendingRespawns.Count - 1; i >= 0; i--)
            {
                PendingRespawn pending = pendingRespawns[i];
                if (now < pending.DueTime)
                {
                    continue;
                }

                pendingRespawns.RemoveAt(i);
                // 2026-12-03 (build #79): water slots top up
                // against their own cap (4), not the 200 air+land
                // cap — a full air+land population must never
                // starve a water respawn, and vice versa.
                // 2026-12-05 (build #149 — Void homeworld):
                // space slots top up against their own cap (12)
                // the same way.
                // 2026-12-08 (build #255): the cap is per-world
                // (SpaceNpcCap — 40 in Vossk, 12 in Void).
                bool atCap;
                if (pending.IsWater)
                {
                    atCap = ActiveWaterNpcs >= WaterNpcCap;
                }
                else if (pending.IsSpace)
                {
                    atCap = ActiveSpaceNpcs >= SpaceNpcCap;
                }
                else
                {
                    atCap = ActiveNpcs >= MaxActiveNpcs;
                }
                if (!atCap)
                {
                    GameObject spawned = null;
                    try
                    {
                        // 2026-11-29 (factions): a rolled raider entry
                        // spawns hostile (Pirate / Void / Black Guard)
                        // instead of a fresh neutral NPC.
                        // 2026-12-03 (build #74): a rolled drive entry
                        // comes back as a drive NPC (or a hostile
                        // drive raider), never as a generic ground or
                        // air NPC.
                        // 2026-12-03 (build #79): a water entry comes
                        // back as a water NPC, never as a generic
                        // ground or air NPC.
                        if (pending.IsRaider && pending.IsDriveNpc)
                        {
                            spawned = SpawnHostileDriveRaider(pending.RaiderFaction, pending.IsStunt);
                        }
                        else if (pending.IsRaider)
                        {
                            spawned = SpawnHostileRaider(pending.RaiderFaction, pending.IsFlyer, pending.IsStunt);
                        }
                        else if (pending.IsDriveNpc)
                        {
                            spawned = SpawnDriveNpc(pending.DriveOnRoad, pending.IsStunt);
                        }
                        else if (pending.IsWater)
                        {
                            spawned = SpawnWaterNpc();
                        }
                        else if (pending.IsSpace)
                        {
                            spawned = SpawnSpaceNpc();
                        }
                        else if (pending.IsExtraNeutralAir)
                        {
                            spawned = SpawnExtraAirNpc(pending.IsStunt);
                        }
                        else if (pending.IsB5Npc)
                        {
                            spawned = SpawnB5Npc(pending.IsStunt);
                        }
                        else
                        {
                            spawned = SpawnOne(pending.IsFlyer, pending.IsStunt);
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[NpcSpawner] Respawn build failed: " + e.Message);
                    }
                    if (spawned == null && pending.Attempts < 3)
                    {
                        // 2026-11-29: a failed build used to eat the
                        // respawn outright (the entry was already
                        // removed). Re-queue it; give up after 3 tries
                        // so a permanently broken vehicle cannot spin
                        // the queue forever.
                        pending.Attempts++;
                        pending.DueTime = now + 5f;
                        pendingRespawns.Add(pending);
                    }
                }
                else
                {
                    pending.DueTime = now + 5f;
                    pendingRespawns.Add(pending);
                }
            }

            sweepTimer -= Time.deltaTime;
            if (sweepTimer <= 0f)
            {
                sweepTimer = 1f;
                SweepFarNpcs();
            }
        }

        /// <summary>
        /// Enqueues the opening population: 50 ground + 150 air NPCs
        /// (50 regular + 100 extra neutral, incl. 12 drive-only) +
        /// 4 water NPCs. Safe to call once; repeat calls are ignored.
        /// Nothing spawns here — Update builds InitialSpawnsPerFrame
        /// entries per frame from initialSpawnQueue (build #91
        /// stagger: 204 synchronous builds in one frame would hitch
        /// load), and initialSpawnDone is set only when the queue
        /// drains. A failed build is re-queued (3 attempts, same rule
        /// as the respawn queue); a spawn refused by the cap is
        /// dropped, not retried.
        ///
        /// 2026-12-05 (build #149 — Void homeworld): the Void
        /// manifest is the SAME 200 air+land counts (38 ground +
        /// 50 regular air + 100 extra air + 12 drive-only), with
        /// NO water entries (lava, not water) and 12 extra SPACE
        /// entries (hostile Void ships around the Void station)
        /// on top — 212 entries in the queue, 10 per frame
        /// (~22 frames to fill). Every Void entry is a Void ship
        /// (PickVoidShipId) and hostile from spawn (the "extra
        /// neutral air" slots keep their slot type — they just
        /// are not neutral in Void).
        ///
        /// 2026-12-04 (build #103, Jesse — same NPC count in the
        /// stunt area): when stuntPopulationActive (the player is
        /// in the stunt area) the manifest is the SAME 200 counts
        /// — 38 ground + 50 regular air + 100 extra neutral air +
        /// 12 drive-only — with every entry flagged IsStunt, and
        /// NO water entries: there is no water in the stunt area,
        /// and the land population's 4 water NPCs stay with the
        /// land manifest (they respawn when the player leaves).
        /// The drive entries keep their road / cross-country split
        /// for slot fidelity, but in the stunt area the road /
        /// cross-country distinction is meaningless (no roads) —
        /// all 50 ground NPCs drive the race courses (NpcAI).
        ///
        /// 2026-11-29: a failed pick used to abort the batch — a
        /// DeLorean pick throws in DeLoreanMaterial (unreadable
        /// metallic map), the throw escaped the loop, and
        /// initialSpawnDone was already true so it never retried
        /// (0–2 NPCs forever). The per-spawn guards (each Spawn*
        /// call catches its own build failure and returns null)
        /// plus the re-queue keep that impossible now, and an
        /// escaping throw here leaves the flags unset so a later call
        /// retries the enqueue — it can never abort GameManager.Start.
        /// </summary>
        public void SpawnInitial()
        {
            if (initialSpawnDone || initialSpawnStarted)
            {
                return;
            }

            try
            {
                initialGroundSpawned = 0;
                initialAirSpawned = 0;
                initialExtraSpawned = 0;
                initialDriveSpawned = 0;
                initialWaterSpawned = 0;
                initialSpaceSpawned = 0;
                initialB5Spawned = 0;
                initialFailed = 0;
                bool stunt = stuntPopulationActive;
                // 2026-12-08 (build #266 — Water World): ground
                // 0 — there is no land, so no ground NPCs. The
                // loop is skipped for Water (the air / extra /
                // B5 / water / space entries below still seed).
                if (World != WorldId.Water)
                {
                    for (int i = 0; i < GroundNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsFlyer = false, IsStunt = stunt });
                    }
                }
                for (int i = 0; i < RegularAirNpcCount; i++)
                {
                    initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsFlyer = true, IsStunt = stunt });
                }
                for (int i = 0; i < ExtraAirNpcCount; i++)
                {
                    initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsFlyer = true, IsExtraNeutralAir = true, IsStunt = stunt });
                }
                // 2026-12-08 (build #270, Jesse — "B5 ships as
                // npcs and user ships"): the B5 manifest — 6 B5
                // flyers per world (B5NpcCount), in EVERY world
                // (the every-world rule) including the stunt area
                // (they are flyers, and the stunt area has
                // airspace). Same 20 s respawn as every other NPC.
                for (int i = 0; i < B5NpcCount; i++)
                {
                    initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsFlyer = true, IsB5Npc = true, IsStunt = stunt });
                }
                // 2026-12-08 (build #266 — Water World): no
                // drive entries in the Water manifest either —
                // there is no land to drive on. SpawnDriveNpc
                // also returns null for Water (WaterNoDrive),
                // so a stale drive entry can never spawn there.
                if (World != WorldId.Water)
                {
                    for (int i = 0; i < RoadDriveNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsDriveNpc = true, DriveOnRoad = true, IsStunt = stunt });
                    }
                    for (int i = 0; i < CrossCountryDriveNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsDriveNpc = true, DriveOnRoad = false, IsStunt = stunt });
                    }
                }
                // No water entries in the stunt manifest (no water
                // in the stunt area — see the header above).
                // 2026-12-05 (build #149 — Void homeworld): no
                // water entries in the Void manifest either — the
                // seas are lava (LavaDamage), there are no
                // submarines in Void, and a water NPC would need
                // a dive the Void world forbids.
                // 2026-12-06 (build #186 — Martian Prime): no
                // water entries in the Mars manifest either —
                // there is no ocean on Mars.
                // 2026-12-08 (build #260): no water entries in
                // the Grey / Leonid manifests either — a sub is
                // not a Vol Noor or a Draaken, so the single-type
                // rule leaves those seas empty (design §6.4,
                // proposed). The five mixture worlds keep their
                // 4 subs (no purity to break there).
                // 2026-12-08 (build #264): Kaamo keeps its 4
                // subs too — the sixth mixture world, same rule
                // (design §6.1 / §6.4, proposed). The guard
                // below already admits Kaamo (it excludes only
                // Void / Mars / Grey / Leonid).
                // 2026-12-08 (build #266): Water keeps its sea
                // too — the seventh mixture world, same rule,
                // but 12 subs (WaterNpcCap), not 4 (design
                // §6.1, proposed: 3x the standard count,
                // because the world is all water).
                if (!stunt && World != WorldId.Void && World != WorldId.Mars
                    && World != WorldId.Grey && World != WorldId.Leonid
                    && World != WorldId.Arrakis)
                {
                    for (int i = 0; i < WaterNpcCap; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsWater = true });
                    }
                }
                // 2026-12-05 (build #149 — Void homeworld): the
                // space manifest — 12 hostile Void ships around
                // the Void station.
                // 2026-12-08 (build #255, Jesse — Vossk space
                // NPCs): the Vossk manifest is 40 neutral Vossk
                // ships around the Vossk station (VosskSpaceNpc-
                // Count). 2026-12-08 (build #256, Jesse — Terran
                // space NPCs): the Terran manifest is 40 neutral
                // Terran ships around the Terran station
                // (TerranSpaceNpcCount). Mars has no space NPCs
                // (its space traffic is the ambient SpaceTraffic
                // population).
                if (World == WorldId.Void)
                {
                    for (int i = 0; i < SpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                if (World == WorldId.Vossk)
                {
                    for (int i = 0; i < VosskSpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                if (World == WorldId.Terran || World == WorldId.Earth) // build #383
                {
                    for (int i = 0; i < TerranSpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                // 2026-12-08 (build #257): the new worlds' space
                // manifests — 40 neutral ships of the world's own
                // faction around its station (NivelianSpaceNpc-
                // Count / MidorianSpaceNpcCount / PirateSpaceNpc-
                // Count). Same 200 air+land + 4 water counts as
                // every other world, so each new world's opening
                // population is 244 live NpcAI (240 if the sea
                // were 0 — it is 4 subs, see the water note in
                // SpawnWaterNpc) + 6 proximity NPCs on top.
                if (World == WorldId.Nivelian)
                {
                    for (int i = 0; i < NivelianSpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                if (World == WorldId.Midorian)
                {
                    for (int i = 0; i < MidorianSpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                if (World == WorldId.Pirate)
                {
                    for (int i = 0; i < PirateSpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                // 2026-12-08 (build #260): the seven new worlds'
                // space manifests — 40 neutral ships of the
                // world's own roster around its station
                // (OctopodSpaceNpcCount / GreySpaceNpcCount /
                // BobolianSpaceNpcCount / CetiSpaceNpcCount /
                // LeonidSpaceNpcCount / OccularSpaceNpcCount /
                // OldOnesSpaceNpcCount). Same 200 air+land counts
                // as every other world, so each new world's opening
                // population is 244 live NpcAI (240 in Grey /
                // Leonid, where the sea is 0) + 6 proximity NPCs
                // on top.
                if (World == WorldId.Octopod)
                {
                    for (int i = 0; i < OctopodSpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                if (World == WorldId.Grey)
                {
                    for (int i = 0; i < GreySpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                if (World == WorldId.Bobolian)
                {
                    for (int i = 0; i < BobolianSpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                if (World == WorldId.Ceti)
                {
                    for (int i = 0; i < CetiSpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                if (World == WorldId.Leonid)
                {
                    for (int i = 0; i < LeonidSpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                if (World == WorldId.Occular)
                {
                    for (int i = 0; i < OccularSpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                if (World == WorldId.OldOnes)
                {
                    for (int i = 0; i < OldOnesSpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                // 2026-12-08 (build #264 — Kaamo World): the
                // Kaamo space manifest — 40 neutral mixture
                // ships around the Kaamo Club station
                // (KaamoSpaceNpcCount). Same 200 air+land + 4
                // water counts as every other world, so Kaamo's
                // opening population is 244 live NpcAI + 6
                // proximity NPCs on top. All neutral, always —
                // see KaamoNoRetaliation.
                if (World == WorldId.Kaamo)
                {
                    for (int i = 0; i < KaamoSpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                // 2026-12-08 (build #266 — Water World): the
                // Water space manifest — 40 neutral mixture
                // ships around the Water station
                // (WaterSpaceNpcCount). Ground 0 / air 150 /
                // sea 12 / space 40, so Water's opening
                // population is 202 live NpcAI (plus the 6 B5
                // flyers, which still seed in every world) + 6
                // proximity NPCs on top. Neutral-until-provoked
                // — see TriggerWaterRetaliation (PROPOSED).
                if (World == WorldId.Water)
                {
                    for (int i = 0; i < WaterSpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                // 2026-12-09 (build #307): the four copy worlds'
                // space manifests — 40 neutral ships of the
                // world's own faction around its station
                // (Vossk2SpaceNpcCount / Nivelian2SpaceNpcCount /
                // Midorian2SpaceNpcCount / Pirate2SpaceNpcCount).
                // Same 200 air+land + 4 water counts as every
                // other world, so each copy's opening population
                // is 244 live NpcAI + 6 proximity NPCs on top.
                if (World == WorldId.Vossk2)
                {
                    for (int i = 0; i < Vossk2SpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                if (World == WorldId.Nivelian2)
                {
                    for (int i = 0; i < Nivelian2SpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                if (World == WorldId.Midorian2)
                {
                    for (int i = 0; i < Midorian2SpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                if (World == WorldId.Pirate2)
                {
                    for (int i = 0; i < Pirate2SpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                // 2026-12-12 (build #377 — Sol planet worlds):
                // each Sol world's space manifest — 40 neutral
                // mixture ships around its station
                // (SolSpaceNpcCount). Same 200 air+land + 4
                // water counts as every other mixture world, so
                // the opening population is 244 live NpcAI + 6
                // proximity NPCs on top. Neutral-until-provoked
                // — see TriggerSolRetaliation.
                if (IsSolWorld(World))
                {
                    for (int i = 0; i < SolSpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                // 2026-12-15 (build #390 / v382 — Dune system):
                // each Dune world's space manifest — 40 neutral
                // mixture ships around its station
                // (DuneSpaceNpcCount), same ground/air/drive/
                // water counts as every other mixture world.
                if (WorldData.IsGenericPlanetWorld(World))
                {
                    for (int i = 0; i < DuneSpaceNpcCount; i++)
                    {
                        initialSpawnQueue.Enqueue(new InitialSpawnEntry { IsSpace = true });
                    }
                }
                initialSpawnStarted = true;
            }
            catch (Exception e)
            {
                initialSpawnQueue.Clear();
                Debug.LogWarning("[NpcSpawner] SpawnInitial failed: " + e.Message);
            }
        }

        /// <summary>
        /// 2026-12-04 (build #91): builds the next
        /// InitialSpawnsPerFrame entries of the opening population
        /// (enqueued by SpawnInitial). Called from Update, after the
        /// Vossk presence gate — so a Vossk queue only drains while
        /// the player is in the Vossk world, and ClearPopulation
        /// (leaving the world) drops the unfinished manifest with it.
        /// Sets initialSpawnDone when the queue drains and warns if
        /// any build failed all of its retries.
        /// </summary>
        private void ProcessInitialSpawnQueue()
        {
            if (!initialSpawnStarted || initialSpawnDone)
            {
                return;
            }
            int budget = InitialSpawnsPerFrame;
            while (budget > 0 && initialSpawnQueue.Count > 0)
            {
                budget--;
                InitialSpawnEntry entry = initialSpawnQueue.Dequeue();
                GameObject spawned = null;
                try
                {
                    if (entry.IsWater)
                    {
                        spawned = SpawnWaterNpc();
                    }
                    else if (entry.IsSpace)
                    {
                        spawned = SpawnSpaceNpc();
                    }
                    else if (entry.IsDriveNpc)
                    {
                        spawned = SpawnDriveNpc(entry.DriveOnRoad, entry.IsStunt);
                    }
                    else if (entry.IsExtraNeutralAir)
                    {
                        spawned = SpawnExtraAirNpc(entry.IsStunt);
                    }
                    else if (entry.IsB5Npc)
                    {
                        spawned = SpawnB5Npc(entry.IsStunt);
                    }
                    else
                    {
                        spawned = SpawnOne(entry.IsFlyer, entry.IsStunt);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[NpcSpawner] Initial spawn build failed: " + e.Message);
                }
                if (spawned != null)
                {
                    if (entry.IsWater)
                    {
                        initialWaterSpawned++;
                    }
                    else if (entry.IsSpace)
                    {
                        initialSpaceSpawned++;
                    }
                    else if (entry.IsDriveNpc)
                    {
                        initialDriveSpawned++;
                    }
                    else if (entry.IsExtraNeutralAir)
                    {
                        initialExtraSpawned++;
                    }
                    else if (entry.IsB5Npc)
                    {
                        initialB5Spawned++;
                    }
                    else if (entry.IsFlyer)
                    {
                        initialAirSpawned++;
                    }
                    else
                    {
                        initialGroundSpawned++;
                    }
                    continue;
                }
                // Null spawn: at the cap, the population is already
                // full — drop the entry (the rest will drop the same
                // way as the queue drains). Any other null is a
                // build failure — re-queue for another try, up to 3
                // attempts, then count it failed.
                // 2026-12-05 (build #149 — Void homeworld): a
                // space entry tops up against its own cap (12),
                // not the 200 air+land cap.
                // 2026-12-08 (build #255): the cap is per-world
                // (SpaceNpcCap — 40 in Vossk, 12 in Void).
                bool atCap;
                if (entry.IsWater)
                {
                    atCap = ActiveWaterNpcs >= WaterNpcCap;
                }
                else if (entry.IsSpace)
                {
                    atCap = ActiveSpaceNpcs >= SpaceNpcCap;
                }
                else if (entry.IsExtraNeutralAir)
                {
                    // 2026-12-08 (build #262 §6.2(c)): an extra-air
                    // entry gated by the ambient scale-down (live
                    // wingmen + extra air ≤ 100) is at-cap — drop
                    // it, do not retry it 3 times.
                    atCap = extraNeutralAir.Count >= EffectiveExtraAirNpcCount;
                }
                else
                {
                    atCap = ActiveNpcs >= MaxActiveNpcs;
                }
                if (!atCap && entry.Attempts < 3)
                {
                    entry.Attempts++;
                    initialSpawnQueue.Enqueue(entry);
                }
                else if (!atCap)
                {
                    initialFailed++;
                }
            }
            if (initialSpawnQueue.Count == 0)
            {
                initialSpawnDone = true;
                if (initialFailed > 0)
                {
                    Debug.LogWarning("[NpcSpawner] Initial population short: "
                        + initialGroundSpawned + " ground, "
                        + initialAirSpawned + " air, "
                        + initialExtraSpawned + " extra air, "
                        + initialB5Spawned + " B5, "
                        + initialDriveSpawned + " drive, "
                        + initialWaterSpawned + " water, "
                        + initialSpaceSpawned + " space ("
                        + initialFailed + " failed).");
                }
            }
        }

        /// <summary>
        /// Spawns one neutral NPC with a random garage vehicle, at least
        /// 150 m from the player. Returns null at the cap of 200 or when
        /// the vehicle could not be built. 2026-12-04 (build #103):
        /// isStunt spawns in the stunt area (PickStuntAirPoint /
        /// PickStuntGroundPoint) and flags the NPC (MarkStuntNpc) so
        /// it drives the race courses / flies the air maneuvers there
        /// instead of the land wander.
        /// </summary>
        public GameObject SpawnOne(bool isFlyer, bool isStunt = false)
        {
            if (ActiveNpcs >= MaxActiveNpcs)
            {
                return null;
            }

            // 2026-12-04 (build #91, Jesse — Vossk skies are Vossk
            // ships): a Vossk flyer is always one of the six Vossk
            // ships (GoF2 Vossk faction + Hera / Vossk Carrier) —
            // never a Terran ship or car in the Vossk sky. Ground
            // NPCs keep the mixed roster (drive-only must be cars).
            // 2026-12-05 (build #149 — Void homeworld, Jesse:
            // "ONLY Void ships"): a Void NPC is ALWAYS one of
            // the four Void ships — flyer AND ground alike. The
            // Vossk rule only restricts the sky; the Void rule
            // restricts everything, so a Void ship drives the
            // roads too (the mixed roster already drives ships
            // on roads in Terran — a Void ship on a road is the
            // same behaviour, not a new one).
            // 2026-12-05 (build #164 hardening — Jesse: "MULTIPLE
            // VoidXes EVERYWHERE"): the first few slots of each
            // Void PLANET population are forced VoidX, so a
            // minimum is guaranteed on every seeding — 5 air,
            // 3 ground. The space floor (3 of 12) was dropped in
            // the build #167 revision ("Make space exactly 30%
            // VoidX"), so space is now a pure weighted pick. The
            // counters reset in SpawnInitial and count successes
            // only, so a failed build does not consume a
            // guaranteed slot; the rest keep the weighted
            // PickVoidShipId roll (30/30/20/20 since build #167).
            // Drive NPCs roll on top (the 3 ground slots already
            // guarantee the ground+drive minimum of 3).
            // 2026-12-08 (build #257 — faction purity, Jesse,
            // 2026-12-08 00:34 EST: "Nivelian Home World and
            // Space should be full of Nivelian ships, likewise
            // Midorian for Midorian", and the Pirate world
            // follows the same guidelines): a Nivelian /
            // Midorian / Pirate NPC is ALWAYS one of its own
            // faction's ships — flyer AND ground alike (the
            // Void shape: PickVoidShipId is used for flyers
            // AND ground in Void; the Vossk rule only
            // restricts the sky, and Vossk ground stays mixed
            // — design §12.16, an open decision for Jesse, NOT
            // fixed in this build).
            // 2026-12-08 (build #260 — seven new worlds, Jesse,
            // settled: Grey = Vol Noors only, Leonid = Draakens
            // only, the other five = a mixture of ships): the
            // Void shape — a Grey / Leonid / mixture NPC is one
            // of its world's ships, flyer AND ground alike
            // (drive NPCs get the same bypass in SpawnDriveNpc).
            // The shade roll for Grey / Leonid happens at the
            // tint step below (ApplyWorldShadeTint), not here.
            // 2026-12-08 (build #264 — Kaamo World): Kaamo is
            // the sixth mixture world — IsMixtureWorld covers
            // it, so a Kaamo NPC (flyer AND ground alike) is a
            // PickMixtureShipId pick, no new picker, no
            // exclusions (design §6.2 / §12.9 — the pool
            // includes Vol Noor and Draaken; that is correct
            // under "mixture").
            // 2026-12-08 (build #266 — Water World): Water is
            // the seventh mixture world — IsMixtureWorld covers
            // it, so a Water NPC is a PickMixtureShipId pick,
            // no new picker, no exclusions. Water has no ground
            // NPCs (the manifest never enqueues one), so the
            // flyer branch is the live one here.
            bool forceVoidX = World == WorldId.Void && (isFlyer
                ? initialAirSpawned + initialExtraSpawned < 5
                : initialGroundSpawned < 3);
            // 2026-12-12 (build #377 — Earth 30/70): an Earth
            // flyer (regular + extra air both come through
            // here) is a coherent faction pick — 30% Terran
            // hull+faction, 70% Vossk/Nivelian/Midorian
            // hull+faction (PickEarthTrafficShip). Ground
            // NPCs keep the mixed car roster and the existing
            // faction roll below; the stunt area is excluded
            // (its manifest is unchanged).
            bool earthFlyer = (World == WorldId.Terran || World == WorldId.Earth) && isFlyer && !isStunt; // build #383
            FactionId earthFaction = FactionId.TerranFederation;
            VehicleId id = earthFlyer
                ? PickEarthTrafficShip(out earthFaction)
                : forceVoidX
                ? VehicleId.Gof2VoidX
                : World == WorldId.Void
                    ? PickVoidShipId()
                    : World == WorldId.Nivelian
                        ? PickNivelianShipId()
                        : World == WorldId.Midorian
                            ? PickMidorianShipId()
                            : World == WorldId.Pirate
                                ? PickPirateShipId()
                                : World == WorldId.Nivelian2
                                    ? PickNivelianShipId()
                                    : World == WorldId.Midorian2
                                        ? PickMidorianShipId()
                                        : World == WorldId.Pirate2
                                            ? PickPirateShipId()
                                            : World == WorldId.Grey
                                                ? PickGreyShipId()
                                                : World == WorldId.Leonid
                                                    ? PickLeonidShipId()
                                                    : WorldData.IsExtraWorld(World)
                                                        ? PickExtraShipId(World)
                                                        : WorldData.IsNeoxWorld(World)
                                                        ? PickNeoxShipId(World)
                                                        : WorldData.IsGof2World(World)
                                                        ? PickGof2ShipId(World)
                                                        : IsMixtureWorld(World)
                                                        ? PickMixtureShipId()
                                                        : ((World == WorldId.Vossk || World == WorldId.Vossk2) && isFlyer)
                                                            ? PickVosskShipId()
                                                            : PickRandomVehicleId();
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(id, false);
            }
            catch (Exception e)
            {
                // 2026-11-29: a vehicle whose material build throws
                // (the DeLorean's unreadable metallic map) used to
                // abort the whole initial batch and never retry. Log
                // and skip the pick — the caller tops up / re-queues.
                Debug.LogWarning("[NpcSpawner] Build failed for NPC vehicle " + id + " (skipped): " + e.Message);
                return null;
            }
            if (npcObject == null)
            {
                return null;
            }

            // 2026-12-08 (build #260): Grey / Leonid shade tint
            // — before Setup / ApplyDarkGlow, so the dark-glow
            // clones inherit the tint. No-op outside Grey /
            // Leonid (mixture worlds fly stock colours).
            ApplyWorldShadeTint(npcObject, id);

            npcObject.name = "NPC_" + id.ToString();
            Vector3 spawnPosition = isStunt
                ? (isFlyer ? PickStuntAirPoint() : PickStuntGroundPoint())
                : (isFlyer ? PickAirPoint() : PickRoadPoint());
            npcObject.transform.position = spawnPosition;
            npcObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);

            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
            {
                npcAI = npcObject.AddComponent<NpcAI>();
            }

            // 2026-11-30 (Jesse): NPC hull comes from the source
            // games (NpcAI.HullForNpcVehicle — GoF2 / source-game
            // hull, else the 3000 fallback), never from the player's
            // weapon damage.
            float playerMaxHealth = PlayerMaxHealth();
            npcAI.Setup(spawnPosition, isFlyer, false, id,
                NpcAI.HullForNpcVehicle(id),
                NpcAI.HostileDamageFraction * playerMaxHealth);
            // 2026-12-06 (build #191): dark glow — visible in
            // space and at night, off by day (NpcDarkGlow).
            npcAI.ApplyDarkGlow(World);
            // 2026-11-29 (factions): neutral traffic flies as one of
            // the 4 major factions — Terran / Vossk / Nivelian /
            // Midorian. Marker + tracer take the faction colors.
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
            // Vossk homeworld has ONLY Vossk NPCs (Jesse) — no
            // Terran, Nivelian, Midorian or other-faction NPCs there.
            // While the retaliation is active, fresh Vossk spawns
            // start hostile with the rest of the population.
            // 2026-12-05 (build #149 — Void homeworld): the Void
            // homeworld has ONLY Void NPCs (Jesse) — every Void
            // NPC flies the Voids faction (purple marker/tracer)
            // and is hostile from spawn (StartHostileOnSight) —
            // the Vossk "neutral until destroyed" rule does NOT
            // apply in Void, so there is no neutral state to
            // retaliate from and no retaliation flag to check.
            // 2026-12-12 (build #377 — Earth 30/70): the
            // flyer's faction is the one rolled with its hull
            // (earthFaction) — never re-rolled here.
            npcAI.SetFaction(earthFlyer
                ? earthFaction
                : FactionForWorld());
            npcAI.OwningSpawner = this;
            if (isStunt)
            {
                npcAI.MarkStuntNpc();
            }
            if (World == WorldId.Void)
            {
                npcAI.StartHostileOnSight();
            }
            else if (RetaliationActiveForWorld())
            {
                npcAI.StartRetaliation();
            }
            activeNpcs.Add(npcAI);
            if (garageHidden)
            {
                HideNpcRenderers(npcAI);
            }
            return npcObject;
        }

        /// <summary>
        /// 2026-11-29 (factions): spawns one hostile-from-spawn raider
        /// — Pirates, Voids, or the Black Guard. Same build path as a
        /// neutral NPC, but it starts hostile (no 3-hit rule, like
        /// police) and never calls the police when destroyed. Voids
        /// always fly; Pirates and Black Guard take the rolled side.
        /// Same health / damage as a hostile NPC (8 hits to kill).
        /// Returns null at the cap of 200 or when the vehicle could not
        /// be built. 2026-12-04 (build #103): isStunt spawns in the
        /// stunt area and flags the NPC — a stunt raider still
        /// attacks (hostile), and returns to stunt driving when it
        /// drops back to Wander there.
        /// </summary>
        public GameObject SpawnHostileRaider(FactionId faction, bool isFlyer, bool isStunt = false)
        {
            if (ActiveNpcs >= MaxActiveNpcs)
            {
                return null;
            }
            if (!FactionData.IsHostileFaction(faction))
            {
                faction = FactionId.Pirates;
            }
            if (faction == FactionId.Voids)
            {
                isFlyer = true;
            }

            VehicleId id = PickRandomVehicleId();
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(id, false);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NpcSpawner] Build failed for raider vehicle " + id + " (skipped): " + e.Message);
                return null;
            }
            if (npcObject == null)
            {
                return null;
            }

            npcObject.name = "Raider_" + faction.ToString();
            // 2026-12-04 (build #112): raiders keep the town
            // pick (PickAirPointNearTown) — a raider must arrive
            // while its 30 s far-grace lasts, so it still spawns
            // near a town instead of anywhere in the rect.
            Vector3 spawnPosition = isStunt
                ? (isFlyer ? PickStuntAirPoint() : PickStuntGroundPoint())
                : (isFlyer ? PickAirPointNearTown() : PickRoadPoint());
            npcObject.transform.position = spawnPosition;
            npcObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);

            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
            {
                npcAI = npcObject.AddComponent<NpcAI>();
            }

            float playerMaxHealth = PlayerMaxHealth();
            npcAI.Setup(spawnPosition, isFlyer, false, id,
                NpcAI.HullForNpcVehicle(id),
                NpcAI.HostileDamageFraction * playerMaxHealth);
            // 2026-12-06 (build #191): dark glow — visible in
            // space and at night, off by day (NpcDarkGlow).
            npcAI.ApplyDarkGlow(World);
            npcAI.SetFaction(faction);
            npcAI.OwningSpawner = this;
            if (isStunt)
            {
                npcAI.MarkStuntNpc();
            }
            npcAI.StartHostile();
            activeNpcs.Add(npcAI);
            if (garageHidden)
            {
                HideNpcRenderers(npcAI);
            }

            HUD hud = HUD.Instance;
            if (hud != null)
            {
                Vector3 playerPosition = PlayerPosition();
                float dist = Vector3.Distance(spawnPosition, playerPosition);
                if (dist < 300f)
                {
                    string warning = "RAIDER — ";
                    switch (faction)
                    {
                        case FactionId.Voids:
                            warning += "Void raider in the sky!";
                            break;
                        case FactionId.BlackGuard:
                            warning += "Black Guard raider inbound!";
                            break;
                        default:
                            warning += "Pirate raider on the road!";
                            break;
                    }
                    hud.ShowMessage(warning, 3f);
                }
            }
            return npcObject;
        }

        // 2026-12-08 (build #302, Jesse — "If the user starts
        // firing on any ships in the Nivelian homeworld have a
        // squad of five Spectres come out from the distance and
        // start attacking the user."): the Nivelian Spectre
        // response squad. lastSpecterSquadTime is the Time.time
        // of the last spawn; specterSquad tracks the spawned
        // members so the gate can tell whether a squad is still
        // alive. Per-spawner instance — the Nivelian spawner is
        // the only one whose World is Nivelian, so only it ever
        // spawns a squad. Triggered from NpcAI.OnHit on the
        // first player hit on a neutral Nivelian-world NPC.
        private float lastSpecterSquadTime = -1000f;
        private List<NpcAI> specterSquad = new List<NpcAI>();
        private const int SpecterSquadSize = 5;
        private const float SpecterSquadCooldown = 60f;
        private const float SpecterSquadMinRange = 600f;
        private const float SpecterSquadMaxRange = 800f;

        /// <summary>
        /// 2026-12-08 (build #302, Jesse): spawn the Nivelian
        /// Spectre response squad — exactly 5 Spectres, hostile,
        /// attacking the player. Anti-spam: only when no squad
        /// from a previous trigger is still alive AND 60 s have
        /// passed since the last squad spawned — never one squad
        /// per hit. Returns true when a squad spawned. Squad
        /// members count toward MaxActiveNpcs like any NPC
        /// (stops cleanly at the cap; a fully-blocked trigger
        /// does not start the cooldown, so the next hit retries).
        /// Members are ordinary hostile NPCs once spawned
        /// (StartHostile, BlackGuard faction, IsRaider) — they do
        /// not themselves re-trigger the squad (OnHit returns
        /// early for already-hostile NPCs).
        /// </summary>
        public bool TrySpawnSpecterSquad()
        {
            specterSquad.RemoveAll(delegate (NpcAI npc) { return npc == null || !activeNpcs.Contains(npc); });
            if (specterSquad.Count > 0)
            {
                return false;
            }
            if (Time.time - lastSpecterSquadTime < SpecterSquadCooldown)
            {
                return false;
            }
            PlayerDomain domain = CurrentPlayerDomain();
            int spawned = 0;
            for (int i = 0; i < SpecterSquadSize; i++)
            {
                if (ActiveNpcs >= MaxActiveNpcs)
                {
                    break;
                }
                GameObject npcObject = null;
                try
                {
                    npcObject = VehicleBuilder.BuildVehicle(VehicleId.Gof2Specter, false);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[NpcSpawner] Build failed for Spectre squad vehicle (skipped): " + e.Message);
                    continue;
                }
                if (npcObject == null)
                {
                    continue;
                }
                Vector3 spawnPosition = domain == PlayerDomain.Space
                    ? PickSquadPointSpace()
                    : PickSquadPointLand(domain == PlayerDomain.Water);
                npcObject.name = "SpecterSquad";
                npcObject.transform.position = spawnPosition;
                npcObject.transform.rotation = Quaternion.Euler(
                    0f, UnityEngine.Random.Range(0f, 360f), 0f);
                NpcAI npcAI = npcObject.GetComponent<NpcAI>();
                if (npcAI == null)
                {
                    npcAI = npcObject.AddComponent<NpcAI>();
                }
                float playerMaxHealth = PlayerMaxHealth();
                npcAI.Setup(spawnPosition, true, false, VehicleId.Gof2Specter,
                    NpcAI.HullForNpcVehicle(VehicleId.Gof2Specter),
                    NpcAI.HostileDamageFraction * playerMaxHealth);
                npcAI.ApplyDarkGlow(World);
                npcAI.SetFaction(FactionId.BlackGuard);
                npcAI.OwningSpawner = this;
                if (domain == PlayerDomain.Space)
                {
                    npcAI.MarkSpaceNpc();
                }
                npcAI.StartHostile();
                activeNpcs.Add(npcAI);
                specterSquad.Add(npcAI);
                if (garageHidden)
                {
                    HideNpcRenderers(npcAI);
                }
                spawned++;
            }
            if (spawned == 0)
            {
                return false;
            }
            lastSpecterSquadTime = Time.time;
            HUD hud = HUD.Instance;
            if (hud != null)
            {
                hud.ShowMessage("SPECTRE SQUAD — Five Spectres inbound!", 3f);
            }
            return true;
        }

        // 2026-12-08 (build #302): squad spawn points — a random
        // bearing 600–800 m from the player ("from the distance":
        // well beyond MinSpawnDistanceFromPlayer 150 m and the
        // 300 m raider warning, close enough to arrive and fight).
        // Player-relative, never town-anchored.
        private Vector3 PickSquadPointLand(bool overWater)
        {
            Vector3 playerPosition = PlayerPosition();
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float range = UnityEngine.Random.Range(SpecterSquadMinRange, SpecterSquadMaxRange);
            Vector3 point = playerPosition + new Vector3(Mathf.Cos(angle) * range, 0f, Mathf.Sin(angle) * range);
            // Underwater edge: Spectres cannot dive, so the squad
            // spawns as flyers ABOVE the water — the ground
            // reference is the water surface (WaterY), not the
            // seabed (FlyerGroundY would answer the -30,000 m
            // seabed under Nivelian ocean). Same WaterY rule as
            // FlyerGroundY's Water World branch.
            float groundY = overWater ? OceanBuilder.WaterY : FlyerGroundY(point.x, point.z);
            point.y = groundY + PickAirAltitude();
            return point;
        }

        private Vector3 PickSquadPointSpace()
        {
            Vector3 playerPosition = PlayerPosition();
            float centreX = JumpGateSystem.StationPositionFor(World).x;
            float centreZ = JumpGateSystem.StationPositionFor(World).z;
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float range = UnityEngine.Random.Range(SpecterSquadMinRange, SpecterSquadMaxRange);
            Vector3 point = playerPosition + new Vector3(Mathf.Cos(angle) * range, 0f, Mathf.Sin(angle) * range);
            point.y = Mathf.Clamp(playerPosition.y, 200f, 300f);
            point.x = Mathf.Clamp(point.x, centreX - 800f, centreX + 800f);
            point.z = Mathf.Clamp(point.z, centreZ - 800f, centreZ + 800f);
            // Edge case: the clamp can pull the point close to the
            // player at the box edge — push it back out to the
            // minimum spawn distance, same shape as PickSpacePoint.
            float dx = point.x - playerPosition.x;
            float dz = point.z - playerPosition.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist < MinSpawnDistanceFromPlayer)
            {
                Vector3 away = new Vector3(dx, 0f, dz);
                if (away.sqrMagnitude < 0.01f)
                {
                    away = Vector3.forward;
                }
                away.Normalize();
                point = new Vector3(playerPosition.x, 0f, playerPosition.z)
                    + away * (MinSpawnDistanceFromPlayer + 50f);
                point.y = Mathf.Clamp(playerPosition.y, 200f, 300f);
                point.x = Mathf.Clamp(point.x, centreX - 800f, centreX + 800f);
                point.z = Mathf.Clamp(point.z, centreZ - 800f, centreZ + 800f);
            }
            return point;
        }

        /// <summary>
        /// 2026-12-03 (build #74, Jesse — drive-only NPCs): spawns
        /// one neutral drive-only NPC — a ground vehicle (see
        /// PickGroundVehicleId) that NEVER flies: it drives the
        /// road network (onRoad) or roams the open terrain
        /// (cross-country), at terrain height, under the 3-hit rule
        /// and the police rules exactly like any neutral NPC.
        /// Returns null at the cap of 200 or when the vehicle could
        /// not be built. 2026-12-04 (build #103): isStunt spawns
        /// in the stunt area and flags the NPC — there are no
        /// roads there, so the road / cross-country split is
        /// meaningless and the NPC drives the race courses like
        /// every other stunt ground NPC.
        /// </summary>
        public GameObject SpawnDriveNpc(bool onRoad, bool isStunt = false)
        {
            // 2026-12-08 (build #266 — Water World):
            // WaterNoDrive — there is no land to drive on, so
            // Water has no drive NPCs. Returns null immediately;
            // the manifest never enqueues a drive entry for
            // Water, and this is the guard for a stale respawn
            // entry.
            if (World == WorldId.Water)
            {
                return null;
            }
            if (ActiveNpcs >= MaxActiveNpcs)
            {
                return null;
            }

            // 2026-12-08 (build #257 — faction purity, Jesse,
            // 2026-12-08 00:34 EST): a Nivelian / Midorian /
            // Pirate drive NPC is one of its own faction's
            // ships driving the road network / open terrain —
            // never a car. The drive-only PickGroundVehicleId
            // 22-car list is bypassed for the new worlds (the
            // Void shape — a Void drive NPC is a Void ship, not
            // a car); the road / cross-country split is
            // unchanged, only the hull is. Vossk ground stays
            // mixed (design §12.16, NOT fixed in this build).
            // 2026-12-08 (build #260 — seven new worlds): a
            // Grey / Leonid / mixture drive NPC is one of its
            // world's ships driving the road network / open
            // terrain — never a car. The drive-only
            // PickGroundVehicleId 22-car list is bypassed for
            // the new worlds (the Void / #257 shape); the road
            // / cross-country split is unchanged, only the hull
            // is. The shade roll for Grey / Leonid happens at
            // the tint step below (ApplyWorldShadeTint).
            // 2026-12-08 (build #264 — Kaamo World): a Kaamo
            // drive NPC is a mixture ship too — IsMixtureWorld
            // covers Kaamo, so the 22-car list is bypassed
            // here exactly like the five #260 mixture worlds.
            // 2026-12-08 (build #266 — Water World): moot —
            // Water has no drive NPCs at all (WaterNoDrive
            // above), so the mixture bypass never runs here.
            VehicleId id = World == WorldId.Void
                ? PickVoidShipId()
                : World == WorldId.Nivelian
                    ? PickNivelianShipId()
                    : World == WorldId.Midorian
                        ? PickMidorianShipId()
                        : World == WorldId.Pirate
                            ? PickPirateShipId()
                            : World == WorldId.Nivelian2
                                ? PickNivelianShipId()
                                : World == WorldId.Midorian2
                                    ? PickMidorianShipId()
                                    : World == WorldId.Pirate2
                                        ? PickPirateShipId()
                                        : World == WorldId.Grey
                                ? PickGreyShipId()
                                : World == WorldId.Leonid
                                    ? PickLeonidShipId()
                                    : WorldData.IsExtraWorld(World)
                                        ? PickExtraShipId(World)
                                        : WorldData.IsNeoxWorld(World)
                                        ? PickNeoxShipId(World)
                                        : WorldData.IsGof2World(World)
                                        ? PickGof2ShipId(World)
                                        : IsMixtureWorld(World)
                                        ? PickMixtureShipId()
                                        : PickGroundVehicleId();
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(id, false);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NpcSpawner] Build failed for drive NPC vehicle " + id + " (skipped): " + e.Message);
                return null;
            }
            if (npcObject == null)
            {
                return null;
            }

            // 2026-12-08 (build #260): Grey / Leonid shade tint
            // — before Setup / ApplyDarkGlow, so the dark-glow
            // clones inherit the tint. No-op outside Grey /
            // Leonid.
            ApplyWorldShadeTint(npcObject, id);

            npcObject.name = "NPC_Drive_" + id.ToString();
            Vector3 spawnPosition = isStunt
                ? PickStuntGroundPoint()
                : (onRoad ? PickRoadPoint() : PickLandPoint());
            npcObject.transform.position = spawnPosition;
            npcObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);

            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
            {
                npcAI = npcObject.AddComponent<NpcAI>();
            }

            float playerMaxHealth = PlayerMaxHealth();
            npcAI.Setup(spawnPosition, false, false, id,
                NpcAI.HullForNpcVehicle(id),
                NpcAI.HostileDamageFraction * playerMaxHealth,
                driveMode: onRoad ? NpcAI.NpcDriveMode.RoadNetwork : NpcAI.NpcDriveMode.CrossCountry);
            // 2026-12-06 (build #191): dark glow — visible in
            // space and at night, off by day (NpcDarkGlow).
            npcAI.ApplyDarkGlow(World);
            // 2026-12-05 (build #149 — Void homeworld): Void
            // drive NPCs fly the Voids faction and are hostile
            // from spawn, like every Void NPC — the Vossk
            // "neutral until destroyed" rule does not apply.
            // 2026-12-08 (build #257): the new worlds fly their
            // own faction (NivelianRepublic / MidorianConfed-
            // eration / Pirates) and start hostile only while
            // their world's retaliation / bribe-hostile flag is
            // set (RetaliationActiveForWorld).
            npcAI.SetFaction(FactionForWorld());
            npcAI.OwningSpawner = this;
            if (isStunt)
            {
                npcAI.MarkStuntNpc();
            }
            if (World == WorldId.Void)
            {
                npcAI.StartHostileOnSight();
            }
            else if (RetaliationActiveForWorld())
            {
                npcAI.StartRetaliation();
            }
            activeNpcs.Add(npcAI);
            if (garageHidden)
            {
                HideNpcRenderers(npcAI);
            }
            return npcObject;
        }

        /// <summary>
        /// 2026-12-03 (build #74): spawns one hostile-from-spawn
        /// drive raider — a Pirate / Black Guard in a ground
        /// vehicle, driving the road network, hostile on sight (no
        /// 3-hit rule, like police) and never calling the police
        /// when destroyed. Voids never drive: a rolled Void faction
        /// becomes Pirates (Voids always fly). Its death counts
        /// toward bounty missions (NpcAI.Die calls
        /// MissionManager.OnRaiderKilled for drive raiders).
        /// Returns null at the cap of 200 or when the vehicle could
        /// not be built. 2026-12-04 (build #103): isStunt spawns
        /// in the stunt area and flags the NPC — a stunt drive
        /// raider attacks from the courses, and returns to course
        /// driving when it drops back to Wander there.
        /// </summary>
        public GameObject SpawnHostileDriveRaider(FactionId faction, bool isStunt = false)
        {
            if (ActiveNpcs >= MaxActiveNpcs)
            {
                return null;
            }
            if (!FactionData.IsHostileFaction(faction) || faction == FactionId.Voids)
            {
                faction = FactionId.Pirates;
            }

            VehicleId id = PickGroundVehicleId();
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(id, false);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NpcSpawner] Build failed for drive raider vehicle " + id + " (skipped): " + e.Message);
                return null;
            }
            if (npcObject == null)
            {
                return null;
            }

            npcObject.name = "Raider_Drive_" + faction.ToString();
            Vector3 spawnPosition = isStunt ? PickStuntGroundPoint() : PickRoadPoint();
            npcObject.transform.position = spawnPosition;
            npcObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);

            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
            {
                npcAI = npcObject.AddComponent<NpcAI>();
            }

            float playerMaxHealth = PlayerMaxHealth();
            npcAI.Setup(spawnPosition, false, false, id,
                NpcAI.HullForNpcVehicle(id),
                NpcAI.HostileDamageFraction * playerMaxHealth,
                driveMode: NpcAI.NpcDriveMode.RoadNetwork);
            // 2026-12-06 (build #191): dark glow — visible in
            // space and at night, off by day (NpcDarkGlow).
            npcAI.ApplyDarkGlow(World);
            npcAI.SetFaction(faction);
            npcAI.OwningSpawner = this;
            if (isStunt)
            {
                npcAI.MarkStuntNpc();
            }
            npcAI.StartHostile();
            activeNpcs.Add(npcAI);
            if (garageHidden)
            {
                HideNpcRenderers(npcAI);
            }

            HUD hud = HUD.Instance;
            if (hud != null)
            {
                Vector3 playerPosition = PlayerPosition();
                float dist = Vector3.Distance(spawnPosition, playerPosition);
                if (dist < 300f)
                {
                    string warning = "RAIDER — ";
                    switch (faction)
                    {
                        case FactionId.BlackGuard:
                            warning += "Black Guard raider inbound!";
                            break;
                        default:
                            warning += "Pirate raider on the road!";
                            break;
                    }
                    hud.ShowMessage(warning, 3f);
                }
            }
            return npcObject;
        }

        /// <summary>
        /// 2026-12-03 (build #79, Jesse): spawns one water NPC — a
        /// Deep submarine in the ocean, diving and ascending through
        /// the -5..-250 m band. TERRAN: hostile from spawn (a Pirate /
        /// Black Guard raider — Voids never dive: a rolled Void
        // faction becomes Pirates, Voids always fly), no 3-hit rule,
        /// never calls the police when destroyed, and its death counts
        /// toward bounty missions (NpcAI.Die calls
        /// MissionManager.OnRaiderKilled for water raiders). VOSSK:
        /// a neutral VosskEmpire sub under the 3-hit rule — killing
        /// one triggers Vossk retaliation like any Vossk neutral, and
        /// fresh spawns start hostile while retaliation is active.
        /// 2026-12-08 (build #257): NIVELIAN / MIDORIAN / PIRATE —
        /// the same neutral-sub shape, flying the world's faction
        /// (a Deep hull — no faction submarine exists, so the sea
        /// breaks faction purity; see the note in the body and
        /// design §6.4 / §12.6, still open for Jesse). Destroying
        /// one triggers the world's retaliation / pirate hostility
        /// like any neutral of that world.
        /// Its own cap (4 per world) — it never consumes an air+land
        /// slot and never counts against the max-2 raider cap. No HUD
        /// warning on spawn: a sub in the ocean cannot reach a player
        /// on land, so a "raider inbound" toast would be noise — the
        /// threat starts when the player dives. Returns null at the
        /// water cap or when the vehicle could not be built.
        /// </summary>
        public GameObject SpawnWaterNpc()
        {
            // 2026-12-08 (build #260): NO water NPCs in Grey /
            // Leonid — a sub is not a Vol Noor or a Draaken, so
            // the single-type rule leaves those seas empty
            // (design §6.4, proposed). The manifest never
            // enqueues a water entry there; this is the guard
            // for a stale respawn entry.
            if (World == WorldId.Grey || World == WorldId.Leonid)
            {
                return null;
            }

            if (ActiveWaterNpcs >= WaterNpcCap)
            {
                return null;
            }

            VehicleId id = PickWaterVehicleId();
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(id, false);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NpcSpawner] Build failed for water NPC vehicle " + id + " (skipped): " + e.Message);
                return null;
            }
            if (npcObject == null)
            {
                return null;
            }

            // 2026-12-08 (build #260 — sea, task brief: sea = 4
            // in the mixture worlds, 0 in Grey / Leonid): the
            // five mixture worlds get 4 Deep submarines each,
            // like Terran/Vossk — the only water vehicles that
            // exist. HONEST BREAK OF FACTION PURITY (recorded,
            // not hidden — same shape as the #257 note): there
            // is NO faction submarine, so the sea cannot be
            // "full of mixture ships" — the subs are Deep hulls
            // flying the world's placeholder faction, neutral
            // under the world's hostility rule (destroying one
            // triggers the world's retaliation like any neutral
            // of that world). The sea decision is still OPEN for
            // Jesse (design §6.4 / §12.6). Do NOT invent a dive
            // mode for faction ships.
            // 2026-12-08 (build #264 — Kaamo World): Kaamo's
            // sea is the same 4 Deep subs (IsMixtureWorld
            // covers Kaamo in the neutral-water and faction
            // branches below), neutral under Kaamo's rule —
            // destroying one triggers NO retaliation at all
            // (KaamoNoRetaliation — see OnNeutralNpcDestroyed
            // / TriggerKaamoRetaliation).
            // 2026-12-08 (build #266 — Water World): Water's
            // sea is 12 Deep subs (WaterNpcCap — the only
            // water vehicles that exist, uniform over the band
            // 204–214 via PickWaterVehicleId), neutral under
            // Water's rule — destroying one triggers Water
            // retaliation like any neutral of that world (see
            // TriggerWaterRetaliation; explicitly NOT Kaamo's
            // KaamoNoRetaliation carve-out).
            bool isNeutralWaterWorld = World == WorldId.Vossk
                || World == WorldId.Nivelian
                || World == WorldId.Midorian
                || World == WorldId.Pirate
                || World == WorldId.Vossk2
                || World == WorldId.Nivelian2
                || World == WorldId.Midorian2
                || World == WorldId.Pirate2
                || IsMixtureWorld(World);
            FactionId faction;
            if (World == WorldId.Nivelian || World == WorldId.Nivelian2)
            {
                faction = FactionId.NivelianRepublic;
            }
            else if (World == WorldId.Midorian || World == WorldId.Midorian2 || IsMidoSystemWorld(World))
            {
                faction = FactionId.MidorianConfederation;
            }
            else if (IsPirateTributeWorld(World))
            {
                faction = FactionId.Pirates;
            }
            else if (World == WorldId.Vossk || World == WorldId.Vossk2)
            {
                faction = FactionId.VosskEmpire;
            }
            else if (IsMixtureWorld(World))
            {
                faction = FactionForWorld();
            }
            else
            {
                faction = FactionData.PickRandomRaiderFaction();
                if (!FactionData.IsHostileFaction(faction) || faction == FactionId.Voids)
                {
                    faction = FactionId.Pirates;
                }
            }

            npcObject.name = (isNeutralWaterWorld ? "NPC_Water_" : "Raider_Water_") + id.ToString();
            Vector3 spawnPosition = PickWaterPoint();
            npcObject.transform.position = spawnPosition;
            npcObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);

            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
            {
                npcAI = npcObject.AddComponent<NpcAI>();
            }

            float playerMaxHealth = PlayerMaxHealth();
            npcAI.Setup(spawnPosition, false, false, id,
                NpcAI.HullForNpcVehicle(id),
                NpcAI.HostileDamageFraction * playerMaxHealth,
                isWater: true);
            // 2026-12-06 (build #191): dark glow — underwater is
            // always dark, so a sub's glow never toggles off.
            npcAI.ApplyDarkGlow(World);
            npcAI.SetFaction(faction);
            npcAI.OwningSpawner = this;
            if (isNeutralWaterWorld)
            {
                if (RetaliationActiveForWorld())
                {
                    npcAI.StartRetaliation();
                }
            }
            else
            {
                npcAI.StartHostile();
            }
            activeWaterNpcs.Add(npcAI);
            if (garageHidden)
            {
                HideNpcRenderers(npcAI);
            }
            return npcObject;
        }

        /// <summary>
        /// 2026-12-05 (build #149 — Void homeworld, Jesse:
        /// hostile Void ships flying in space too): spawns one
        /// space NPC — a hostile Void ship in the Void space box
        /// around the station (48000, 250, 0), or — 2026-12-08
        /// (build #255, Jesse) — a neutral Vossk ship in the
        /// Vossk space box around the Vossk station. Terran /
        /// Mars have no space-NPC mechanism to mirror: land/air
        /// NPCs clamp to the land rect (NpcAI.ClampWorldX/Z)
        /// and can never reach the station 8 km out, and
        /// SpaceTraffic is ambient code-built hulls with no AI,
        /// no health and no weapons. So this is a real NpcAI
        /// flyer with the space mode (MarkSpaceNpc):
        /// it orbits a space centre at a fixed altitude, chases
        /// and attack-passes the player ONLY while the player
        /// is in space (NpcAI's space gates), and measures
        /// range / far-despawn in 3D. Same health / damage as a
        /// hostile NPC (8 hits to kill — the kill window is
        /// BecomeHostile's, via StartHostileOnSight at spawn),
        /// same 20 m fire range, same 20 s respawn as a fresh
        /// hostile Void ship (a fresh neutral Vossk ship in
        /// Vossk). Its own cap (12 Void / 40 Vossk) — it never
        /// consumes an air+land slot and never counts toward
        /// the max-2 raider cap. No HUD warning on spawn: the
        /// ships orbit 8 km from the ground towns, so a
        /// "raider inbound" toast would be noise until the
        /// player gates up — the threat starts in space.
        /// Returns null at the space cap or when the vehicle
        /// could not be built.
        /// </summary>
        public GameObject SpawnSpaceNpc()
        {
            if (ActiveSpaceNpcs >= SpaceNpcCap)
            {
                return null;
            }

            // 2026-12-05 (build #167 revision — Jesse: "Make space
            // exactly 30% VoidX"): the space floor is GONE — all
            // 12 Void space slots use the weighted PickVoidShipId
            // roll (30/30/20/20), so the Void space distribution
            // is exactly 30/30/20/20 on average. Consequence:
            // the VoidX guarantee in space is gone too — on a
            // fresh seeding P(zero VoidX) is back to ~1.4%
            // (0.7^12). The planet floors (5 air / 3 ground, see
            // SpawnOne) stay.
            // 2026-12-08 (build #257, Jesse — "Nivelian Home
            // World and Space should be full of Nivelian ships,
            // likewise Midorian for Midorian", Pirate the same):
            // the pick is per-world. Nivelian uses PickNivelian-
            // ShipId, Midorian PickMidorianShipId, Pirate
            // PickPirateShipId — uniform over the world's own
            // roster, so the 40 slots carry real variety and no
            // other-faction ship can ever appear in that world's
            // space. Mars has no space population — the manifest
            // never enqueues a space entry there, so this returns
            // null rather than spawning a wrong-world ship.
            // initialSpaceSpawned counts successes only (reset in
            // SpawnInitial).
            // 2026-12-08 (build #260): the pick is per-world.
            // Grey uses PickGreyShipId (Vol Noor only, with the
            // shade roll), Leonid PickLeonidShipId (Draaken only,
            // with the shade roll), the five mixture worlds
            // PickMixtureShipId (uniform over the 184-type pool)
            // — so the 40 slots carry the world's own roster and
            // no other-faction ship can ever appear in that
            // world's space (Grey / Leonid) or outside the
            // mixture (mixture worlds).
            // 2026-12-08 (build #264 — Kaamo World): Kaamo is
            // the sixth mixture world — IsMixtureWorld covers
            // it in the pick below, so the 40 slots are
            // PickMixtureShipId picks (no exclusions).
            // 2026-12-08 (build #266 — Water World): Water is
            // the seventh mixture world — IsMixtureWorld covers
            // it in the pick below, so the 40 slots are
            // PickMixtureShipId picks (no exclusions).
            // 2026-12-12 (build #377 — Earth 30/70): Earth
            // space traffic is the same coherent pick as the
            // air (30% Terran / 70% other major factions,
            // hull+faction together — PickEarthTrafficShip);
            // earthFaction is threaded to SetFaction below,
            // never re-rolled. Sol space takes the mixture
            // branch (IsMixtureWorld) further down.
            FactionId earthFaction = FactionId.TerranFederation;
            VehicleId id;
            if (World == WorldId.Vossk || World == WorldId.Vossk2)
            {
                // Build #530 (v522, Jesse): freighters and
                // battleships are space-only NPCs — in space
                // they fly as rare faction capital traffic
                // (~1 in 20 slots each, Jewel's call).
                int capitalRoll = UnityEngine.Random.Range(0, 20);
                if (capitalRoll == 0)
                {
                    id = VehicleId.Gof2VosskFreighter;
                }
                else if (capitalRoll == 1)
                {
                    id = VehicleId.Gof2VosskBattleship;
                }
                else
                {
                    id = PickVosskShipId();
                }
            }
            else if (World == WorldId.Void)
            {
                id = PickVoidShipId();
            }
            else if (World == WorldId.Terran || World == WorldId.Earth) // build #383
            {
                // Build #529 (Jesse): the Terran aircraft
                // carrier only appears in space — a rare
                // flagship among Terran/Earth space traffic
                // (~1 in 20 space slots, Jewel's call), never
                // in planet sky/ground/water or escort missions
                // on a planet (PickEscortId).
                // Build #530 (v522, Jesse): the Terran
                // freighter and battleship are space-only too
                // and join the same rare capital traffic
                // (~1 in 20 slots each, Jewel's call).
                int capitalRoll = UnityEngine.Random.Range(0, 20);
                if (capitalRoll == 0)
                {
                    id = VehicleId.Gof2TerranCarrier;
                    earthFaction = FactionId.TerranFederation;
                }
                else if (capitalRoll == 1)
                {
                    id = VehicleId.Gof2TerranFreighter;
                    earthFaction = FactionId.TerranFederation;
                }
                else if (capitalRoll == 2)
                {
                    id = VehicleId.Gof2TerranBattleship;
                    earthFaction = FactionId.TerranFederation;
                }
                else
                {
                    id = PickEarthTrafficShip(out earthFaction);
                }
            }
            else if (World == WorldId.Nivelian || World == WorldId.Nivelian2)
            {
                // Build #530 (v522, Jesse): the Nivelian
                // freighter is a space-only NPC — rare
                // capital traffic in Nivelian space
                // (~2 in 20 slots, Jewel's call; GoF2 has no
                // Nivelian battleship).
                id = UnityEngine.Random.Range(0, 20) < 2
                    ? VehicleId.Gof2NivelianFreighter
                    : PickNivelianShipId();
            }
            else if (World == WorldId.Midorian || World == WorldId.Midorian2 || IsMidoSystemWorld(World))
            {
                // Build #530 (v522, Jesse): the Midorian
                // freighter is a space-only NPC — rare
                // capital traffic in Midorian space
                // (~2 in 20 slots, Jewel's call; GoF2 has no
                // Midorian battleship).
                id = UnityEngine.Random.Range(0, 20) < 2
                    ? VehicleId.Gof2MidorianFreighter
                    : PickMidorianShipId();
            }
            else if (World == WorldId.Pirate || World == WorldId.Pirate2)
            {
                id = PickPirateShipId();
            }
            else if (World == WorldId.Grey)
            {
                id = PickGreyShipId();
            }
            else if (World == WorldId.Leonid)
            {
                id = PickLeonidShipId();
            }
            else if (WorldData.IsExtraWorld(World))
            {
                id = PickExtraShipId(World);
            }
            else if (WorldData.IsNeoxWorld(World))
            {
                id = PickNeoxShipId(World);
            }
            else if (WorldData.IsGof2World(World))
            {
                id = PickGof2ShipId(World);
            }
            else if (IsMixtureWorld(World))
            {
                id = PickMixtureShipId();
            }
            else
            {
                return null;
            }
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(id, false);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NpcSpawner] Build failed for space NPC vehicle " + id + " (skipped): " + e.Message);
                return null;
            }
            if (npcObject == null)
            {
                return null;
            }

            // 2026-12-08 (build #260): Grey / Leonid shade tint
            // — before Setup / ApplyDarkGlow, so the dark-glow
            // clones inherit the tint. No-op in the mixture
            // worlds (stock colours).
            ApplyWorldShadeTint(npcObject, id);

            npcObject.name = "NPC_Space_" + id.ToString();
            Vector3 spawnPosition = PickSpacePoint();
            npcObject.transform.position = spawnPosition;
            npcObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);

            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
            {
                npcAI = npcObject.AddComponent<NpcAI>();
            }

            float playerMaxHealth = PlayerMaxHealth();
            npcAI.Setup(spawnPosition, true, false, id,
                NpcAI.HullForNpcVehicle(id),
                NpcAI.HostileDamageFraction * playerMaxHealth);
            // 2026-12-08 (build #257): faction and hostility are
            // per-world. Nivelian flies NivelianRepublic,
            // Midorian MidorianConfederation, Pirate Pirates —
            // all NEUTRAL at spawn under their world's rule
            // (Nivelian / Midorian: neutral until provoked, then
            // all attack; Pirate: neutral until the bribe is
            // refused or a pirate is shot, then all hostile). A
            // fresh space spawn starts hostile only while its
            // world's retaliation / bribe-hostile flag is set
            // (RetaliationActiveForWorld — same as SpawnOne).
            npcAI.SetFaction((World == WorldId.Terran || World == WorldId.Earth) ? earthFaction : FactionForWorld());
            npcAI.OwningSpawner = this;
            npcAI.MarkSpaceNpc();
            // 2026-12-06 (build #191): dark glow — space is always
            // dark, so a space NPC's glow never toggles off. After
            // MarkSpaceNpc so the first state is right.
            npcAI.ApplyDarkGlow(World);
            if (World == WorldId.Void)
            {
                npcAI.StartHostileOnSight();
            }
            else if (RetaliationActiveForWorld())
            {
                npcAI.StartRetaliation();
            }
            activeSpaceNpcs.Add(npcAI);
            if (garageHidden)
            {
                HideNpcRenderers(npcAI);
            }
            AttachTerranCarrierDockZone(npcObject, id);
            return npcObject;
        }

        /// <summary>
        /// 2026-12-05 (build #149 — Void homeworld): a spawn
        /// point in this world's space box — inside the roam box
        /// (station X ±800 m, z ±800 m, y 200–300 m), at least
        /// 150 m (3D) from the player, so a space NPC never
        /// spawns on top of a player gating in. 8 retries,
        /// then a push-away fallback (same pattern as
        /// PickLandPoint) clamped to the box so the fallback
        /// can never land outside it. The box is the NpcAI
        /// space roam box (same extents as its clamps), so a
        /// spawn can never start outside the orbit's bounds.
        /// 2026-12-08 (build #255): the centre is THIS
        /// spawner's world's station (StationPositionFor
        /// (World)) — the Void centre was hardcoded before,
        /// which would have spawned every Vossk space NPC in
        /// the Void box. 2026-12-08 (build #256): the Z centre
        /// is the station Z too (550 for every world), not 0 —
        /// the old ±800 around 0 stuck out of the post-#251
        /// box (z -450..1550) on the low side and wasted 250 m
        /// on the high side. This also closes the live #255 gap
        /// (Vossk space NPCs were spawning/roaming around z=0
        /// too).
        /// </summary>
        private Vector3 PickSpacePoint()
        {
            Vector3 playerPosition = PlayerPosition();
            float centreX = JumpGateSystem.StationPositionFor(World).x;
            float centreZ = JumpGateSystem.StationPositionFor(World).z;
            // v658 (Jesse): all Void NPCs in the Void System
            // space area spawn closer to the space station --
            // +-300 m box around it instead of +-800 m (300 m
            // is Jewel's call; still >=150 m from the player
            // below). Other worlds keep +-800 m.
            // v661 (Jesse): hostile Void NPCs in Void Boss
            // area also spawn closer to its station.
            float half = (World == WorldId.Void
                || World == WorldId.VoidBoss) ? 300f : 800f;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector3 point = new Vector3(
                    centreX + UnityEngine.Random.Range(-half, half),
                    UnityEngine.Random.Range(200f, 300f),
                    centreZ + UnityEngine.Random.Range(-half, half));
                if (Vector3.Distance(point, playerPosition) >= MinSpawnDistanceFromPlayer)
                {
                    return point;
                }
            }
            Vector3 fallback = new Vector3(
                centreX + UnityEngine.Random.Range(-half, half),
                UnityEngine.Random.Range(200f, 300f),
                centreZ + UnityEngine.Random.Range(-half, half));
            Vector3 flat = fallback - new Vector3(playerPosition.x, 0f, playerPosition.z);
            if (flat.sqrMagnitude < 0.01f)
            {
                flat = new Vector3(1f, 0f, 0f);
            }
            fallback = new Vector3(playerPosition.x, 0f, playerPosition.z)
                + flat.normalized * (MinSpawnDistanceFromPlayer + 50f);
            fallback.x = Mathf.Clamp(fallback.x, centreX - half, centreX + half);
            fallback.z = Mathf.Clamp(fallback.z, centreZ - half, centreZ + half);
            fallback.y = Mathf.Clamp(fallback.y, 200f, 300f);
            return fallback;
        }

        // 2026-12-03 (build #79): the water roster — the 11 Deep
        // submarines (SubIno..SubAquarius). SeaQuest (221) is
        // excluded on purpose: it is the player's hero ship, not a
        // raider hull. All 11 have real VehicleData entries with
        // source-game hulls (750-2200) and BuildVehicle support.
        private static readonly VehicleId[] WaterVehicleIds = new VehicleId[]
        {
            VehicleId.SubIno, VehicleId.SubOkeanos, VehicleId.SubTriops,
            VehicleId.SubDagon, VehicleId.SubDerketo, VehicleId.SubNymphe,
            VehicleId.SubTitan, VehicleId.SubHyperion, VehicleId.SubPontos,
            VehicleId.SubLir, VehicleId.SubAquarius,
        };

        public static VehicleId PickWaterVehicleId()
        {
            for (int attempt = 0; attempt < 5; attempt++)
            {
                VehicleId id = WaterVehicleIds[UnityEngine.Random.Range(0, WaterVehicleIds.Length)];
                if (VehicleData.Get(id) != null)
                {
                    return id;
                }
            }
            return VehicleId.SubIno;
        }

        /// <summary>
        /// 2026-12-03 (build #79): a spawn point in this world's
        /// ocean — outside the land rect, at least 150 m (flat) from
        /// the player, at a random depth inside the water band
        /// (-5..-250 m). 8 retries, then a push-away fallback
        /// (same pattern as PickLandPoint) with a land-rect guard
        /// so the fallback can never land on dry land.
        /// </summary>
        private Vector3 PickWaterPoint()
        {
            Vector3 playerPosition = PlayerPosition();
            float worldOffset = WorldData.WorldOffsetFor(World);
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float x = worldOffset + UnityEngine.Random.Range(
                    OceanBuilder.OceanWestLimit, OceanBuilder.OceanEastLimit);
                float z = UnityEngine.Random.Range(
                    OceanBuilder.OceanSouthLimit, OceanBuilder.OceanNorthLimit);
                if (!WorldData.IsOutsideLandRectFor(x, z, World))
                {
                    continue;
                }
                Vector3 point = new Vector3(x, 0f, z);
                float flatDist = Vector3.Distance(
                    new Vector3(point.x, 0f, point.z),
                    new Vector3(playerPosition.x, 0f, playerPosition.z));
                if (flatDist < MinSpawnDistanceFromPlayer)
                {
                    continue;
                }
                point.y = UnityEngine.Random.Range(
                    NpcAI.WaterDiveBottomY, NpcAI.WaterDiveTopY);
                return point;
            }
            Vector3 fallback = new Vector3(
                worldOffset + UnityEngine.Random.Range(
                    OceanBuilder.OceanWestLimit, OceanBuilder.OceanEastLimit),
                0f,
                UnityEngine.Random.Range(
                    OceanBuilder.OceanSouthLimit, OceanBuilder.OceanNorthLimit));
            Vector3 flat = fallback - new Vector3(playerPosition.x, 0f, playerPosition.z);
            if (flat.sqrMagnitude < 0.01f)
            {
                flat = new Vector3(1f, 0f, 0f);
            }
            fallback = new Vector3(playerPosition.x, 0f, playerPosition.z)
                + flat.normalized * (MinSpawnDistanceFromPlayer + 50f);
            fallback.x = Mathf.Clamp(fallback.x,
                OceanBuilder.OceanWestLimitFor(World), OceanBuilder.OceanEastLimitFor(World));
            fallback.z = Mathf.Clamp(fallback.z,
                OceanBuilder.OceanSouthLimit, OceanBuilder.OceanNorthLimit);
            if (!WorldData.IsOutsideLandRectFor(fallback.x, fallback.z, World))
            {
                float centreX = (WorldData.LandMinXFor(World) + WorldData.LandMaxXFor(World)) * 0.5f;
                fallback.x = fallback.x < centreX
                    ? WorldData.LandMinXFor(World) - 50f
                    : WorldData.LandMaxXFor(World) + 50f;
                fallback.x = Mathf.Clamp(fallback.x,
                    OceanBuilder.OceanWestLimitFor(World), OceanBuilder.OceanEastLimitFor(World));
            }
            fallback.y = UnityEngine.Random.Range(
                NpcAI.WaterDiveBottomY, NpcAI.WaterDiveTopY);
            return fallback;
        }

        // ---------- Proximity NPCs (build #257) ----------
        //
        // Jesse, SETTLED 2026-12-08 01:17–01:18 EST: in ALL
        // worlds, NPCs randomly fly (air/space), drive (land),
        // or dive (underwater) NEAR THE USER — they stay in the
        // player's vicinity and move randomly around them, and
        // they MAKE PASSES (flyby / drive-by / dive-by) rather
        // than hovering or circling in place. This is a standing
        // rule for every world (existing Eden Prime / Vossk /
        // Void / Mars, the three #257 worlds, and the seven
        // #260 worlds). The numbers are PROPOSALS from the #260
        // design §6.5, not Jesse's words (see the constants
        // above). A slot only spawns while the player is in its
        // medium (fly: air or space; drive: land; dive:
        // underwater) and never in the stunt area or
        // underground. The pass itself lives in NpcAI
        // (MarkProximityNpc / UpdateProximityPass); this file
        // owns the set, the top-up, and the domain gate.

        private enum ProximityKind { Fly, Drive, Dive }

        private enum PlayerDomain { Land, Space, Water, None }

        /// <summary>
        /// 2026-12-08 (build #257): live proximity NPCs in this
        /// world (6 per world: 3 fly / 2 drive / 1 dive).
        /// Separate from ActiveNpcs — the 200 air+land cap never
        /// counts them.
        /// </summary>
        public int ActiveProximityNpcs
        {
            get
            {
                PruneActive();
                return activeProximityNpcs.Count;
            }
        }

        private PlayerDomain CurrentPlayerDomain()
        {
            if (MineGateway.IsUnderground)
            {
                return PlayerDomain.None;
            }
            Vector3 playerPos = PlayerPosition();
            if (World == WorldId.Terran && StuntArea.Contains(playerPos.x, playerPos.z))
            {
                return PlayerDomain.None;
            }
            if (JumpGateSystem.IsInSpace)
            {
                return PlayerDomain.Space;
            }
            GameManager gm = GameManager.Instance;
            bool diving = gm != null && gm.PlayerVehicle != null && gm.PlayerVehicle.IsDiving;
            if (diving || playerPos.y < OceanBuilder.WaterY)
            {
                return PlayerDomain.Water;
            }
            return PlayerDomain.Land;
        }

        private bool ProximityKindMatchesDomain(ProximityKind kind, PlayerDomain domain)
        {
            // No ocean on Mars, lava (not water) on Void — a
            // dive slot can never spawn there, whatever the
            // player is doing.
            if (kind == ProximityKind.Dive
                && (World == WorldId.Void || World == WorldId.Mars))
            {
                return false;
            }
            switch (kind)
            {
                case ProximityKind.Fly: return domain == PlayerDomain.Land || domain == PlayerDomain.Space;
                case ProximityKind.Drive: return domain == PlayerDomain.Land;
                default: return domain == PlayerDomain.Water;
            }
        }

        private int LiveProximityCount(ProximityKind kind)
        {
            int count = 0;
            for (int i = 0; i < activeProximityNpcs.Count; i++)
            {
                NpcAI npc = activeProximityNpcs[i];
                if (npc != null && npc.CurrentState != NpcState.Dead
                    && ProximityKindOf(npc) == kind)
                {
                    count++;
                }
            }
            return count;
        }

        private int ProximityCountFor(ProximityKind kind)
        {
            // 2026-12-08 (build #266 — Water World, design
            // §6.5, PROPOSED): Water runs 3 fly / 0 drive /
            // 3 dive (WaterProximity*Count) — the drive slots
            // become divers; there is no land to drive on.
            if (World == WorldId.Water)
            {
                switch (kind)
                {
                    case ProximityKind.Fly: return WaterProximityFlyCount;
                    case ProximityKind.Drive: return WaterProximityDriveCount;
                    default: return WaterProximityDiveCount;
                }
            }
            switch (kind)
            {
                case ProximityKind.Fly: return ProximityFlyCount;
                case ProximityKind.Drive: return ProximityDriveCount;
                default: return ProximityDiveCount;
            }
        }

        private static ProximityKind ProximityKindOf(NpcAI npc)
        {
            if (npc.IsWater)
            {
                return ProximityKind.Dive;
            }
            if (npc.IsDriveOnly)
            {
                return ProximityKind.Drive;
            }
            return ProximityKind.Fly;
        }

        private void NoteProximitySlotFreed(NpcAI npc)
        {
            proximityNextSpawnTime[(int)ProximityKindOf(npc)] = Time.time + RespawnDelay;
        }

        /// <summary>
        /// 2026-12-08 (build #257): the proximity top-up, run
        /// every 2 s from Update (presence-gated, so only while
        /// the player is in this world). Drops NPCs whose medium
        /// no longer matches the player's domain (flew to space,
        /// dived, landed, left the stunt area) or that the
        /// player outran (past 2x the bubble), then re-seeds any
        /// short kind whose domain matches and whose 20 s
        /// re-seed gate has passed. Never spawns while the
        /// player is underground or in the stunt area.
        /// </summary>
        private void UpdateProximityNpcs()
        {
            proximityTopUpTimer -= Time.deltaTime;
            if (proximityTopUpTimer > 0f)
            {
                return;
            }
            proximityTopUpTimer = ProximityTopUpInterval;
            PruneActive();
            PlayerDomain domain = CurrentPlayerDomain();
            Vector3 playerPos = PlayerPosition();
            List<NpcAI> stale = null;
            for (int i = 0; i < activeProximityNpcs.Count; i++)
            {
                NpcAI npc = activeProximityNpcs[i];
                if (npc == null)
                {
                    continue;
                }
                ProximityKind kind = ProximityKindOf(npc);
                bool domainOk = domain != PlayerDomain.None
                    && ProximityKindMatchesDomain(kind, domain);
                // Neutrals outran by the player (past 2x the
                // bubble) despawn at once; hostiles get the
                // standard 30 s far-grace (FarTimer) so a chase
                // is never cut short by the top-up tick.
                bool near = npc.IsHostile
                    ? npc.FarTimer < HostileFarDespawnTime
                    : Vector3.Distance(npc.transform.position, playerPos)
                        <= ProximityBubbleRadius * 2f;
                // Enemy pursuit (Jesse 2026-12-25): a hostile
                // proximity NPC is never dropped for changing
                // domain (land/sky/space/sea) or distance -- it
                // keeps coming after the player.
                if (!npc.IsHostile && (!domainOk || !near))
                {
                    if (stale == null)
                    {
                        stale = new List<NpcAI>();
                    }
                    stale.Add(npc);
                }
            }
            if (stale != null)
            {
                for (int i = 0; i < stale.Count; i++)
                {
                    stale[i].Despawn();
                }
                PruneActive();
            }
            if (domain == PlayerDomain.None)
            {
                return;
            }
            float now = Time.time;
            // 2026-12-08 (build #266 — Water World): the top-up
            // reads ProximityCountFor(kind), not the shared
            // consts directly — so in Water the drive slot
            // never seeds (WaterProximityDriveCount = 0) and
            // the dive slots top up to 3.
            if (LiveProximityCount(ProximityKind.Fly) < ProximityCountFor(ProximityKind.Fly)
                && ProximityKindMatchesDomain(ProximityKind.Fly, domain)
                && now >= proximityNextSpawnTime[(int)ProximityKind.Fly])
            {
                SpawnProximityNpc(ProximityKind.Fly);
            }
            if (LiveProximityCount(ProximityKind.Drive) < ProximityCountFor(ProximityKind.Drive)
                && ProximityKindMatchesDomain(ProximityKind.Drive, domain)
                && now >= proximityNextSpawnTime[(int)ProximityKind.Drive])
            {
                SpawnProximityNpc(ProximityKind.Drive);
            }
            if (LiveProximityCount(ProximityKind.Dive) < ProximityCountFor(ProximityKind.Dive)
                && ProximityKindMatchesDomain(ProximityKind.Dive, domain)
                && now >= proximityNextSpawnTime[(int)ProximityKind.Dive])
            {
                SpawnProximityNpc(ProximityKind.Dive);
            }
        }

        /// <summary>
        /// 2026-12-08 (build #257): spawns one proximity NPC —
        /// a flyer / driver / diver placed 300 m from the player
        /// (TryPickProximityStart) whose NpcAI then makes passes
        /// past the player (MarkProximityNpc). The vehicle and
        /// faction follow the world's rule: the world's own
        /// faction picker in the pure worlds (Nivelian /
        // Midorian / Pirate, flyers AND drivers), PickVoidShipId
        // in Void, PickVosskShipId for Vossk flyers (Vossk
        // drivers keep the mixed car list — the Vossk ground
        // gap, design §12.16, NOT fixed in this build), the
        // existing mix in Terran / Mars, and always a Deep sub
        // for divers (the only water vehicles that exist — the
        // sea purity break, recorded in SpawnWaterNpc). Hostility
        // follows the world's rule at spawn (Void hostile;
        // retaliation / bribe-hostile flag if set; otherwise
        // neutral). Never a raider (no raider roll for this
        // set). Returns null when the domain does not match, the
        // kind is at its count, or the vehicle could not be
        /// built.
        /// </summary>
        private GameObject SpawnProximityNpc(ProximityKind kind)
        {
            PlayerDomain domain = CurrentPlayerDomain();
            if (domain == PlayerDomain.None || !ProximityKindMatchesDomain(kind, domain))
            {
                return null;
            }
            if (LiveProximityCount(kind) >= ProximityCountFor(kind))
            {
                return null;
            }
            Vector3 start;
            if (!TryPickProximityStart(kind, domain, out start))
            {
                return null;
            }
            // 2026-12-12 (build #377 — Earth 30/70): an Earth
            // proximity flyer is the coherent faction pick
            // (PickEarthTrafficShip, hull+faction together);
            // drivers keep cars + the existing faction roll
            // and divers keep Deep subs. Proximity never
            // spawns in the stunt area (CurrentPlayerDomain
            // returns None there), so no stunt gate is needed.
            bool earthFlyer = (World == WorldId.Terran || World == WorldId.Earth) // build #383
                && kind == ProximityKind.Fly;
            FactionId earthFaction = FactionId.TerranFederation;
            VehicleId id = earthFlyer
                ? PickEarthTrafficShip(out earthFaction)
                : PickProximityVehicleId(kind);
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(id, false);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NpcSpawner] Build failed for proximity NPC vehicle " + id + " (skipped): " + e.Message);
                return null;
            }
            if (npcObject == null)
            {
                return null;
            }

            // 2026-12-08 (build #260): Grey / Leonid shade tint
            // — before Setup / ApplyDarkGlow, so the dark-glow
            // clones inherit the tint. A proximity Vol Noor /
            // Draaken carries the same shade/original mix as
            // every other NPC of its world. No-op in the mixture
            // worlds (stock colours).
            ApplyWorldShadeTint(npcObject, id);

            npcObject.name = "NPC_Proximity_" + kind.ToString() + "_" + id.ToString();
            npcObject.transform.position = start;
            npcObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);

            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
            {
                npcAI = npcObject.AddComponent<NpcAI>();
            }

            float playerMaxHealth = PlayerMaxHealth();
            bool isSpaceFlyer = kind == ProximityKind.Fly && domain == PlayerDomain.Space;
            bool isWater = kind == ProximityKind.Dive;
            npcAI.Setup(start, kind == ProximityKind.Fly, false, id,
                NpcAI.HullForNpcVehicle(id),
                NpcAI.HostileDamageFraction * playerMaxHealth,
                driveMode: kind == ProximityKind.Drive
                    ? NpcAI.NpcDriveMode.RoadNetwork
                    : NpcAI.NpcDriveMode.RoadLoop,
                isWater: isWater);
            // 2026-12-06 (build #191): dark glow — visible in
            // space and at night, off by day (NpcDarkGlow).
            npcAI.ApplyDarkGlow(World);
            npcAI.SetFaction(earthFlyer ? earthFaction : ProximityFactionForWorld());
            npcAI.OwningSpawner = this;
            if (isSpaceFlyer)
            {
                npcAI.MarkSpaceNpc();
            }
            npcAI.MarkProximityNpc();
            if (World == WorldId.Void)
            {
                npcAI.StartHostileOnSight();
            }
            else if (RetaliationActiveForWorld())
            {
                npcAI.StartRetaliation();
            }
            activeProximityNpcs.Add(npcAI);
            if (garageHidden)
            {
                HideNpcRenderers(npcAI);
            }
            return npcObject;
        }

        private VehicleId PickProximityVehicleId(ProximityKind kind)
        {
            if (kind == ProximityKind.Dive)
            {
                return PickWaterVehicleId();
            }
            // 2026-12-08 (build #260): the proximity set covers
            // the seven new worlds with the world's own ships —
            // Grey: Vol Noors (with the shade/original mix, via
            // the tint step in SpawnProximityNpc), Leonid:
            // Draakens (same), the five mixture worlds: the
            // 184-type mixture (PickMixtureShipId) — flyers AND
            // drivers alike (the Nivelian / Midorian / Pirate
            // shape). Divers are always Deep subs (the Dive
            // branch above) — the same rule as every other
            // world, Grey / Leonid included: no faction
            // submarine exists, so the proximity dive slot is a
            // sub, never a Vol Noor / Draaken.
            // 2026-12-08 (build #264 — Kaamo World): Kaamo is
            // the sixth mixture world — the explicit case below
            // returns PickMixtureShipId for flyers AND drivers
            // (the #260 coordinator's explicit-case pattern).
            // The 6 proximity NPCs (3 fly, 2 drive, 1 dive)
            // follow the world's hostility rule — in Kaamo that
            // means the passes are always friendly flybys: a
            // hostile proximity NPC cannot exist here (see
            // KaamoNoRetaliation — no retaliation flag, no
            // raider roll, no police; the pass steering itself
            // is world-agnostic, see NpcAI.MarkProximityNpc).
            // 2026-12-08 (build #266 — Water World): Water is
            // the seventh mixture world — the explicit case
            // below returns PickMixtureShipId for flyers AND
            // drivers (the #260 coordinator's explicit-case
            // pattern). The 6 proximity NPCs run 3 fly / 0
            // drive / 3 dive here (ProximityCountFor), so the
            // drive case never seeds; the divers are Deep subs
            // (the Dive branch above).
            switch (World)
            {
                case WorldId.Void: return PickVoidShipId();
                case WorldId.Vossk:
                    return kind == ProximityKind.Fly ? PickVosskShipId() : PickGroundVehicleId();
                case WorldId.Vossk2:
                    return kind == ProximityKind.Fly ? PickVosskShipId() : PickGroundVehicleId();
                case WorldId.Nivelian: return PickNivelianShipId();
                case WorldId.Nivelian2: return PickNivelianShipId();
                case WorldId.Midorian: return PickMidorianShipId();
                case WorldId.Midorian2: return PickMidorianShipId();
                case WorldId.Pirate: return PickPirateShipId();
                case WorldId.Pirate2: return PickPirateShipId();
                case WorldId.Grey: return PickGreyShipId();
                case WorldId.Leonid: return PickLeonidShipId();
                case WorldId.Octopod: return PickMixtureShipId();
                case WorldId.Bobolian: return PickMixtureShipId();
                case WorldId.Ceti: return PickMixtureShipId();
                case WorldId.Occular: return PickMixtureShipId();
                case WorldId.OldOnes: return PickMixtureShipId();
                case WorldId.Kaamo: return PickMixtureShipId();
                case WorldId.Water: return PickMixtureShipId();
                default:
                    if (IsMidoSystemWorld(World))
                    {
                        return kind == ProximityKind.Drive ? PickGroundVehicleId() : PickMidorianShipId();
                    }
                    if (IsMixtureWorld(World))
                    {
                        return PickMixtureShipId();
                    }
                    return kind == ProximityKind.Drive ? PickGroundVehicleId() : PickRandomVehicleId();
            }
        }

        private FactionId ProximityFactionForWorld()
        {
            return FactionForWorld();
        }

        /// <summary>
        /// 2026-12-08 (build #257): a pass start point — 300 m
        /// from the player in a random flat direction, with a
        /// random 30–60 m lateral offset (the pass line's closest
        /// approach to the player, NpcAI.PickProximityPass
        /// re-rolls it per pass). Clamped to the medium's
        /// bounds: the land rect (air flyers at a layered cruise
        /// altitude, drivers on the terrain — a water landing
        /// falls back to the nearest road point), the space box
        /// (space flyers at the player's altitude, clamped
        /// 200–300 m), or the ocean rect (divers at the player's
        /// depth, clamped to the dive band, never on dry land).
        /// </summary>
        private bool TryPickProximityStart(ProximityKind kind, PlayerDomain domain, out Vector3 start)
        {
            Vector3 playerPos = PlayerPosition();
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
            float lateral = UnityEngine.Random.Range(ProximityPassClosestMin, ProximityPassClosestMax)
                * (UnityEngine.Random.value < 0.5f ? -1f : 1f);
            Vector3 flat = playerPos + dir * ProximityBubbleRadius + perp * lateral;
            if (kind == ProximityKind.Fly && domain == PlayerDomain.Space)
            {
                Vector3 centre = JumpGateSystem.StationPositionFor(World);
                flat.x = Mathf.Clamp(flat.x, centre.x - 800f, centre.x + 800f);
                flat.z = Mathf.Clamp(flat.z, centre.z - 800f, centre.z + 800f);
                start = new Vector3(flat.x, Mathf.Clamp(playerPos.y, 200f, 300f), flat.z);
                return true;
            }
            if (kind == ProximityKind.Dive)
            {
                flat.x = Mathf.Clamp(flat.x,
                    OceanBuilder.OceanWestLimitFor(World), OceanBuilder.OceanEastLimitFor(World));
                flat.z = Mathf.Clamp(flat.z,
                    OceanBuilder.OceanSouthLimit, OceanBuilder.OceanNorthLimit);
                if (!WorldData.IsOutsideLandRectFor(flat.x, flat.z, World))
                {
                    float centreX = (WorldData.LandMinXFor(World) + WorldData.LandMaxXFor(World)) * 0.5f;
                    flat.x = flat.x < centreX
                        ? WorldData.LandMinXFor(World) - 50f
                        : WorldData.LandMaxXFor(World) + 50f;
                    flat.x = Mathf.Clamp(flat.x,
                        OceanBuilder.OceanWestLimitFor(World), OceanBuilder.OceanEastLimitFor(World));
                }
                float depth = Mathf.Clamp(playerPos.y, NpcAI.WaterDiveBottomY, NpcAI.WaterDiveTopY);
                start = new Vector3(flat.x, depth, flat.z);
                return true;
            }
            float offsetX = WorldData.WorldOffsetFor(World);
            flat.x = Mathf.Clamp(flat.x, offsetX - 2900f, offsetX + 2900f);
            flat.z = Mathf.Clamp(flat.z, -650f, 2950f);
            if (kind == ProximityKind.Drive)
            {
                if (TerrainGenerator.SampleHeight(flat.x, flat.z) <= OceanBuilder.WaterY)
                {
                    float roadDist;
                    Vector2 near = RoadBuilder.NearestRoadPoint(
                        new Vector2(flat.x, flat.z), out roadDist);
                    flat.x = near.x;
                    flat.z = near.y;
                }
                start = new Vector3(flat.x, TerrainGenerator.SampleHeight(flat.x, flat.z), flat.z);
                return true;
            }
            start = new Vector3(flat.x,
                FlyerGroundY(flat.x, flat.z) + PickAirAltitude(), flat.z);
            return true;
        }

        /// <summary>Live hostile raiders (Pirate / Void / Black Guard).</summary>
        public int ActiveRaiders
        {
            get
            {
                PruneActive();
                int count = 0;
                for (int i = 0; i < activeNpcs.Count; i++)
                {
                    NpcAI npc = activeNpcs[i];
                    if (npc != null && npc.IsRaider)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        /// <summary>
        /// 2026-12-03 (build #76): raider entries already queued in
        /// the respawn list. The raider roll (ScheduleRespawnWith-
        /// RaiderRoll) counts these alongside live raiders, so a
        /// burst of losses cannot queue more raiders than the max 2.
        /// </summary>
        private int PendingRaiders
        {
            get
            {
                int count = 0;
                for (int i = 0; i < pendingRespawns.Count; i++)
                {
                    if (pendingRespawns[i] != null && pendingRespawns[i].IsRaider)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        /// <summary>
        /// Called by NpcAI.Die when a NEUTRAL NPC is destroyed. The
        /// player is the only damage source for NPCs, so a neutral
        /// death is always the player destroying one. Dispatches the
        /// police response — unless the player is driving the police
        /// car (suppressed: "one of them") or a response is already
        /// running (one response at a time).
        /// 2026-12-02 (galaxy map, build 18 — Vossk copy): in the
        /// Vossk world there is NO police response — Midorian
        /// marshals are not Vossk NPCs (they would violate "only
        /// Vossk NPCs") — the retaliation replaces it: destroying
        /// one Vossk NPC turns the whole Vossk population hostile
        /// (see TriggerVosskRetaliation).
        /// </summary>
        public void OnNeutralNpcDestroyed(NpcAI npc)
        {
            // 2026-12-09 (build #307): the four copy worlds
            // inherit their source world's retaliation — the
            // copies reuse the source world's flag and Trigger
            // method (per-spawner instance state, so each copy
            // tracks its own hostility).
            if (World == WorldId.Vossk || World == WorldId.Vossk2)
            {
                TriggerVosskRetaliation();
                return;
            }

            // 2026-12-08 (build #257 — Nivelian / Midorian
            // hostility, PROPOSAL not Jesse's decision): the
            // Vossk pattern — destroying one neutral turns the
            // whole world's population hostile (see
            // TriggerNivelianRetaliation /
            // TriggerMidorianRetaliation). No police response
            // in either world (police = 0, task brief;
            // Vossk/Void precedent).
            if (World == WorldId.Nivelian || World == WorldId.Nivelian2)
            {
                TriggerNivelianRetaliation();
                return;
            }
            if (World == WorldId.Midorian || World == WorldId.Midorian2 || IsMidoSystemWorld(World))
            {
                TriggerMidorianRetaliation();
                return;
            }

            // 2026-12-08 (build #260 — seven new worlds,
            // hostility PROPOSAL, not Jesse's decision): the
            // Vossk pattern — destroying one neutral turns the
            // whole world's population hostile (see the
            // Trigger<World>Retaliation methods below). No
            // police response in any of the seven worlds
            // (police = 0, task brief; Vossk/Void precedent).
            // Old Ones uses the same rule — the hostile-guardian
            // alternative (Void-style, attack on sight) is NOT
            // implemented (design §6.3, flagged as the one
            // exception to consider).
            if (World == WorldId.Octopod)
            {
                TriggerOctopodRetaliation();
                return;
            }
            if (World == WorldId.Grey)
            {
                TriggerGreyRetaliation();
                return;
            }
            if (World == WorldId.Bobolian)
            {
                TriggerBobolianRetaliation();
                return;
            }
            if (World == WorldId.Ceti)
            {
                TriggerCetiRetaliation();
                return;
            }
            if (World == WorldId.Leonid)
            {
                TriggerLeonidRetaliation();
                return;
            }
            if (World == WorldId.Occular)
            {
                TriggerOccularRetaliation();
                return;
            }
            if (World == WorldId.OldOnes)
            {
                TriggerOldOnesRetaliation();
                return;
            }

            // 2026-12-08 (build #266 — Water World, hostility
            // PROPOSAL, not Jesse's decision): the Vossk
            // pattern — destroying one neutral turns the whole
            // world's population hostile (see TriggerWater-
            // Retaliation). This is explicitly NOT Kaamo's
            // KaamoNoRetaliation carve-out: Water NPCs are
            // neutral-until-provoked, not neutral-always
            // (design §6.3). No police response in Water
            // (police = 0, task brief; Vossk/Void precedent)
            // — this return arms none.
            if (World == WorldId.Water)
            {
                TriggerWaterRetaliation();
                return;
            }

            // 2026-12-12 (build #377 — Sol planet worlds):
            // the Water model — destroying one neutral turns
            // the whole Sol world's population hostile (see
            // TriggerSolRetaliation). No police response in
            // any Sol world (police = 0; Vossk/Water
            // precedent) — this return arms none.
            // Build #390 / v382: Dune worlds take the same
            // Water/Pluto retaliation path (toast names the
            // planet via SolPlanetName's Dune branch).
            if (IsSolWorld(World) || WorldData.IsGenericPlanetWorld(World))
            {
                // Build #403 / v395 (Jesse): on a pirate-tribute
                // planet a kill breaks the deal (all hostile, no
                // police), exactly like the Pirate world below.
                if (IsPirateTributeWorld(World))
                {
                    TriggerPirateHostility();
                }
                else
                {
                    TriggerSolRetaliation();
                }
                return;
            }

            // 2026-12-08 (build #264 — Kaamo World, Jesse,
            // SETTLED 2026-12-08 ~01:44 EST: "All neutral npcs,
            // no hostiles" — design §6.3 proposal (a), the
            // cleanest reading of "no hostiles", adopted as the
            // default): KaamoNoRetaliation — destroying a Kaamo
            // NPC NEVER turns the world hostile and fires NO
            // retaliation, no matter what the player does. The
            // world is neutral ground, like a casino floor with
            // an absolute no-fighting rule. The NPC is still
            // destructible (it dies like any neutral), but
            // nothing flips hostile and no police response is
            // armed (SpawnPolice is guarded too). This is NOT
            // the Vossk neutral-until-provoked model and NOT
            // the Pirate bribe model — Kaamo is neutral,
            // always. This is Jesse's settled rule, not a
            // proposal (unlike the #260 Trigger<World>-
            // Retaliation methods above).
            if (World == WorldId.Kaamo)
            {
                TriggerKaamoRetaliation();
                return;
            }

            // 2026-12-08 (build #257 — Pirate bribe, Jesse,
            // SETTLED 2026-12-08 00:55 EST): destroying a
            // neutral pirate breaks the deal — they ALL turn
            // hostile. No police response in the Pirate world
            // either (police = 0, task brief).
            if (World == WorldId.Pirate || World == WorldId.Pirate2)
            {
                TriggerPirateHostility();
                return;
            }

            // 2026-12-05 (build #149 — Void homeworld): NO
            // police response in Void either — Midorian marshals
            // are not Void NPCs (they would violate "only Void
            // ships"), and a Void NPC is never neutral in the
            // first place (hostile from spawn), so this is a
            // safety net, not a live path: NpcAI.Die only calls
            // here while still neutral, and a Void NPC's
            // wasHostile is set at spawn.
            if (World == WorldId.Void)
            {
                return;
            }

            if (PlayerIsDrivingPoliceCar())
            {
                return;
            }

            if (activePolice.Count > 0 || policePending)
            {
                return;
            }

            HUD hud = HUD.Instance;
            if (hud != null)
            {
                hud.ShowMessage("POLICE — responding to the destroyed NPC", 4f);
            }

            policePending = true;
            policeDueTime = Time.time + PoliceSpawnDelay;
        }

        // 2026-12-02 (galaxy map, build 18 — Vossk retaliation,
        // Jesse: "if the player destroys one of them, they ALL
        // attack the player"). Set by OnNeutralNpcDestroyed on the
        // Vossk instance: every live Vossk NPC turns hostile at
        // once, and every fresh Vossk spawn starts hostile while
        // the flag is set (SpawnOne).
        //
        // RESET (PROVISIONAL — Jesse has NOT specified how long the
        // hostility lasts or how it resets): the flag clears when
        // the player leaves the Vossk world (Update's presence
        // gate), and the live hostile population is cleared with
        // it. FLAG LOUDLY in the build report as a guess for Jesse
        // to confirm or change with one word — do NOT present it as
        // his decision. Standing still applies on top: ~17 Vossk
        // kills also push Vossk standing to Hostile (≤ -50), which
        // makes Vossk NPCs attack on sight via
        // NpcAI.CheckFactionHostility even without the flag — that
        // is the global standing rule, not this flag.
        private bool vosskRetaliationActive;

        public bool VosskRetaliationActive
        {
            get { return vosskRetaliationActive; }
        }

        // 2026-12-08 (build #257 — Nivelian / Midorian
        // hostility): the Vossk pattern, generalised per
        // world — neutral at spawn; destroying one calls
        // OnNeutralNpcDestroyed → the world's retaliation
        // (all live ground/water/space NPCs hostile, fresh
        // spawns start hostile while the flag is set). Reset:
        // the flag clears when the player leaves the world
        // (the Vossk provisional reset). PROPOSAL, NOT
        // Jesse's decision — the design (§6.3 / §12.5) records
        // Vossk-style neutral-until-provoked for Nivelian /
        // Midorian as the natural default, still a choice, not
        // yet his word. Do NOT present it as his decision.
        private bool nivelianRetaliationActive;
        private bool midorianRetaliationActive;

        public bool NivelianRetaliationActive
        {
            get { return nivelianRetaliationActive; }
        }

        public bool MidorianRetaliationActive
        {
            get { return midorianRetaliationActive; }
        }

        // 2026-12-08 (build #260 — seven new worlds,
        // hostility): the Vossk pattern, generalised per
        // world — neutral at spawn; destroying one calls
        // OnNeutralNpcDestroyed → the world's retaliation
        // (all live ground/water/space NPCs hostile, fresh
        // spawns start hostile while the flag is set). Reset:
        // the flag clears when the player leaves the world
        // (the Vossk provisional reset). PROPOSAL, NOT
        // Jesse's decision — the design (§6.3 / §12.5)
        // records Vossk-style neutral-until-provoked for all
        // seven as the natural default, still a choice, not
        // yet his word. Do NOT present it as his decision.
        // Old Ones: the hostile-guardian alternative is NOT
        // implemented here (see the presence gate + design
        // §6.3).
        private bool octopodRetaliationActive;
        private bool greyRetaliationActive;
        private bool bobolianRetaliationActive;
        private bool cetiRetaliationActive;
        private bool leonidRetaliationActive;
        private bool occularRetaliationActive;
        private bool oldOnesRetaliationActive;

        public bool OctopodRetaliationActive
        {
            get { return octopodRetaliationActive; }
        }

        public bool GreyRetaliationActive
        {
            get { return greyRetaliationActive; }
        }

        public bool BobolianRetaliationActive
        {
            get { return bobolianRetaliationActive; }
        }

        public bool CetiRetaliationActive
        {
            get { return cetiRetaliationActive; }
        }

        public bool LeonidRetaliationActive
        {
            get { return leonidRetaliationActive; }
        }

        public bool OccularRetaliationActive
        {
            get { return occularRetaliationActive; }
        }

        public bool OldOnesRetaliationActive
        {
            get { return oldOnesRetaliationActive; }
        }

        // 2026-12-08 (build #266 — Water World, hostility):
        // the Vossk pattern, generalised per world — neutral
        // at spawn; destroying one calls OnNeutralNpcDestroyed
        // → TriggerWaterRetaliation (all live air/water/space
        // NPCs hostile, fresh spawns start hostile while the
        // flag is set). Reset: the flag clears when the player
        // leaves the world (the Vossk provisional reset).
        // PROPOSAL, NOT Jesse's decision — the design (§6.3 /
        // §12.3) records Vossk-style neutral-until-provoked
        // for Water as the natural default, still a choice,
        // not yet his word. Do NOT present it as his decision.
        // Explicitly NOT Kaamo's KaamoNoRetaliation carve-out.
        private bool waterRetaliationActive;

        public bool WaterRetaliationActive
        {
            get { return waterRetaliationActive; }
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the
        // Water pattern, one flag shared by all seven Sol
        // worlds — each spawner instance owns only its own
        // world, so the single field is per-planet in
        // practice. Neutral at spawn; destroying one calls
        // OnNeutralNpcDestroyed -> TriggerSolRetaliation
        // (all live air/ground/water/space/proximity NPCs
        // hostile, fresh spawns start hostile while the flag
        // is set). Reset: clears when the player leaves the
        // world (the Vossk provisional reset).
        private bool solRetaliationActive;

        public bool SolRetaliationActive
        {
            get { return solRetaliationActive; }
        }

        // 2026-12-08 (build #257 — Pirate bribe, Jesse,
        // SETTLED 2026-12-08 00:55 EST: "neutral when the
        // player enters; the pirates offer a bribe of 5% of
        // the player's credits. If the player agrees (pays),
        // they remain neutral. If the player refuses, they turn
        // hostile. If the player shoots them, they turn
        // hostile."). The three states the task brief names:
        // offered once per entry, paid, hostile. The offer is
        // shown on first presence in the Pirate world (Update's
        // presence gate) via DialogueUI; the player pays with the
        // PAY button (or refuses with REFUSE) inside
        // PirateBribeWindowSeconds of the dialogue closing
        // (PayPirateBribe / RefusePirateBribe — wired to the
        // MobileControls buttons, build #269); silence past the
        // window counts as a refusal (a proposal-level detail —
        // the window length and timeout-means-refusal are my
        // choices, not Jesse's words); shooting any neutral
        // pirate NPC turns them all hostile at once (NpcAI.
        // OnHit first-shot hook + OnNeutralNpcDestroyed).
        // Reset: all three clear when the player leaves the
        // Pirate world, so re-entering shows a fresh offer
        // computed from the player's current credits.
        // 2026-12-08 (build #269 — Jesse, 2026-12-08 10:45 EST):
        // the provisional INTERACT binding is REMOVED — an
        // unrelated INTERACT press could accidentally pay. The
        // real PAY / REFUSE button pair lives in MobileControls
        // (UpdatePirateBribeButtons polls PirateBribeOfferPending
        // and shows the buttons; OnPiratePayTapped /
        // OnPirateRefuseTapped call PayPirateBribe() /
        // RefusePirateBribe()). The state machine is unchanged:
        // the buttons call the same public methods the INTERACT
        // binding used to, without touching the hostility logic.
        public const float PirateBribeFraction = 0.05f;
        public const float PirateBribeWindowSeconds = 60f;

        private bool pirateBribeOffered;
        private bool pirateBribePaid;
        private bool pirateHostile;
        private long pirateBribeAmount;
        private float pirateBribeDueTime;
        private bool pirateBribeOfferPending;

        public bool PirateBribeOffered
        {
            get { return pirateBribeOffered; }
        }

        // 2026-12-08 (build #269 — Pirate bribe PAY/REFUSE
        // buttons): the pay / refuse window is open — read by
        // MobileControls to show the PAY / REFUSE buttons.
        public bool PirateBribeOfferPending
        {
            get { return pirateBribeOfferPending; }
        }

        public bool PirateBribePaid
        {
            get { return pirateBribePaid; }
        }

        public bool PirateHostile
        {
            get { return pirateHostile; }
        }

        // Build #403 / v395 (Jesse, 2026-12-18): the Pirate /
        // Pirate2 tribute rule (build #257/#269) applies to
        // every Galaxy on Fire 2/3 pirate planet too. GoF2:
        // the Var pirate stations Var Lupra (Ginoya), Var
        // Destro (Loma), plus Quineros (Var Hastra in Mido
        // was removed in build #415 — Mido is not pirate)
        // (Jesse: "Quineros in Loma. That's the one I couldn't
        // remember") and Sao Perula -- Loma is the pirate-run
        // system in Gof2Data. Neox: every location whose
        // NeoxData NpcKind is "Pirate" (Icicles, Paragon, Neo
        // Vegas, Geminus, Qhufu's Thirst, Colossus, Incident
        // Ash, Rupture; Thorn/Cornucopia/Shharrt are Vossk).
        // Same state machine per spawner instance: offer on
        // entry, PAY/REFUSE in 60 s, refuse/shoot/kill turns
        // the whole world hostile, clears on leaving.
        // Build #415 (Jesse, 2026-12-19): the Mido system
        // should not be pirate. Its five worlds fly the
        // Midorian Confederation (faction, ships, marshals),
        // never Pirates, and Var Hastra takes no tribute.
        public static bool IsMidoSystemWorld(WorldId world)
        {
            return world == WorldId.DeuterIV
                || world == WorldId.YrdalGedal
                || world == WorldId.Heinsten
                || world == WorldId.VarHastra
                || world == WorldId.Kernstal;
        }

        public static bool IsPirateTributeWorld(WorldId world)
        {
            if (world == WorldId.Pirate || world == WorldId.Pirate2
                || world == WorldId.VarLupra
                || world == WorldId.VarDestro
                || world == WorldId.Quineros
                || world == WorldId.SaoPerula)
            {
                return true;
            }
            return (WorldData.IsNeoxWorld(world)
                && NeoxData.NpcKindFor(world) == "Pirate")
                || ExtraData.IsPirateWorld(world);
        }

        private void TriggerVosskRetaliation()
        {
            if (vosskRetaliationActive)
            {
                return;
            }
            vosskRetaliationActive = true;
            RetaliateLiveNpcs("VOSSK — the empire turns on you!");
        }

        // 2026-12-08 (build #257): the per-world retaliation
        // test — true while this spawner's world is in its
        // retaliated / hostile state. Read by every spawn path
        // (SpawnOne / SpawnDriveNpc / SpawnWaterNpc /
        // SpawnSpaceNpc / SpawnProximityNpc) so a fresh spawn
        // starts hostile while the flag is set, exactly like
        // the Vossk rule. Terran / Mars / Void have no such
        // flag (Terran retaliates individually; Void is
        // hostile from spawn), so they read false.
        private bool RetaliationActiveForWorld()
        {
            // 2026-12-12 (build #377 — Sol planet worlds):
            // all seven Sol worlds read the shared flag.
            // Build #390 / v382: Dune worlds read the same
            // per-instance flag field (each spawner owns its
            // own, so planets never share retaliation state).
            if (IsSolWorld(World) || WorldData.IsGenericPlanetWorld(World))
            {
                // Build #403 / v395 (Jesse): a pirate-tribute
                // planet reads the bribe-hostile flag, not the
                // generic retaliation flag.
                return IsPirateTributeWorld(World)
                    ? pirateHostile
                    : solRetaliationActive;
            }
            switch (World)
            {
                case WorldId.Vossk: return vosskRetaliationActive;
                case WorldId.Vossk2: return vosskRetaliationActive;
                case WorldId.Nivelian: return nivelianRetaliationActive;
                case WorldId.Nivelian2: return nivelianRetaliationActive;
                case WorldId.Midorian: return midorianRetaliationActive;
                case WorldId.Midorian2: return midorianRetaliationActive;
                case WorldId.Pirate: return pirateHostile;
                case WorldId.Pirate2: return pirateHostile;
                // 2026-12-08 (build #260): the seven new worlds
                // read their own flag (see the Trigger<World>-
                // Retaliation methods below).
                case WorldId.Octopod: return octopodRetaliationActive;
                case WorldId.Grey: return greyRetaliationActive;
                case WorldId.Bobolian: return bobolianRetaliationActive;
                case WorldId.Ceti: return cetiRetaliationActive;
                case WorldId.Leonid: return leonidRetaliationActive;
                case WorldId.Occular: return occularRetaliationActive;
                case WorldId.OldOnes: return oldOnesRetaliationActive;
                // 2026-12-08 (build #266): Water reads its own
                // flag (see TriggerWaterRetaliation below).
                case WorldId.Water: return waterRetaliationActive;
                // 2026-12-08 (build #264 — Kaamo World):
                // Kaamo has NO case here by design — there is
                // no Kaamo retaliation flag (KaamoNoRetaliation),
                // so it falls through to default: false. A fresh
                // Kaamo spawn can never start hostile.
                default: return false;
            }
        }

        // 2026-12-08 (build #257 — Nivelian hostility,
        // PROPOSAL, not Jesse's decision): the Vossk pattern
        // for the Nivelian world — every live Nivelian NPC
        // turns hostile at once (ground / water / space /
        // proximity), and every fresh Nivelian spawn starts
        // hostile while the flag is set (SpawnOne). Reset is
        // PROVISIONAL (the Vossk provisional reset): the flag
        // clears when the player leaves the Nivelian world.
        // FLAG LOUDLY in the build report as a guess for Jesse
        // to confirm or change — do NOT present it as his
        // decision. Standing still applies on top: ~17 Nivelian
        // kills also push Nivelian standing to Hostile
        // (≤ -50), which makes Nivelian NPCs attack on sight
        // via NpcAI.CheckFactionHostility even without the
        // flag — that is the global standing rule, not this
        // flag.
        private void TriggerNivelianRetaliation()
        {
            if (nivelianRetaliationActive)
            {
                return;
            }
            nivelianRetaliationActive = true;
            RetaliateLiveNpcs("NIVELIAN — the republic turns on you!");
        }

        // 2026-12-08 (build #257 — Midorian hostility,
        // PROPOSAL, not Jesse's decision): the Vossk pattern
        // for the Midorian world — same shape, same
        // provisional reset, same standing caveat as
        // TriggerNivelianRetaliation above.
        private void TriggerMidorianRetaliation()
        {
            if (midorianRetaliationActive)
            {
                return;
            }
            midorianRetaliationActive = true;
            RetaliateLiveNpcs("MIDORIAN — the confederation turns on you!");
        }

        // 2026-12-08 (build #260 — seven new worlds,
        // hostility PROPOSAL, not Jesse's decision): one
        // Trigger<World>Retaliation per new world, same shape
        // as TriggerNivelianRetaliation — every live NPC of
        // the world turns hostile at once (ground / water /
        // space / proximity, via RetaliateLiveNpcs), and every
        // fresh spawn starts hostile while the flag is set
        // (RetaliationActiveForWorld). Reset is PROVISIONAL
        // (the Vossk provisional reset): the flag clears when
        // the player leaves the world. FLAG LOUDLY in the build
        // report as a guess for Jesse to confirm or change —
        // do NOT present it as his decision.
        private void TriggerOctopodRetaliation()
        {
            if (octopodRetaliationActive)
            {
                return;
            }
            octopodRetaliationActive = true;
            RetaliateLiveNpcs("OCTOPOD — the Octopods turn on you!");
        }

        private void TriggerGreyRetaliation()
        {
            if (greyRetaliationActive)
            {
                return;
            }
            greyRetaliationActive = true;
            RetaliateLiveNpcs("GREY — the Grey turn on you!");
        }

        private void TriggerBobolianRetaliation()
        {
            if (bobolianRetaliationActive)
            {
                return;
            }
            bobolianRetaliationActive = true;
            RetaliateLiveNpcs("BOBOLIAN — the Bobolians turn on you!");
        }

        private void TriggerCetiRetaliation()
        {
            if (cetiRetaliationActive)
            {
                return;
            }
            cetiRetaliationActive = true;
            RetaliateLiveNpcs("CETI — the Ceti turn on you!");
        }

        private void TriggerLeonidRetaliation()
        {
            if (leonidRetaliationActive)
            {
                return;
            }
            leonidRetaliationActive = true;
            RetaliateLiveNpcs("LEONID — the Leonids turn on you!");
        }

        private void TriggerOccularRetaliation()
        {
            if (occularRetaliationActive)
            {
                return;
            }
            occularRetaliationActive = true;
            RetaliateLiveNpcs("OCCULAR — the Occular turn on you!");
        }

        private void TriggerOldOnesRetaliation()
        {
            if (oldOnesRetaliationActive)
            {
                return;
            }
            oldOnesRetaliationActive = true;
            RetaliateLiveNpcs("OLD ONES — the guardians turn on you!");
        }

        // 2026-12-08 (build #266 — Water World, hostility
        // PROPOSAL, not Jesse's decision): the Vossk pattern
        // for the Water world — every live Water NPC turns
        // hostile at once (air / water / space / proximity,
        // via RetaliateLiveNpcs), and every fresh spawn starts
        // hostile while the flag is set (RetaliationActive-
        // ForWorld). Reset is PROVISIONAL (the Vossk
        // provisional reset): the flag clears when the player
        // leaves the Water world. FLAG LOUDLY in the build
        // report as a guess for Jesse to confirm or change —
        // do NOT present it as his decision.
        private void TriggerWaterRetaliation()
        {
            if (waterRetaliationActive)
            {
                return;
            }
            waterRetaliationActive = true;
            RetaliateLiveNpcs("WATER — the seas turn on you!");
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the
        // Water pattern for Mercury..Pluto — every live NPC
        // of this planet's world turns hostile at once
        // (ground / water / space / proximity, via
        // RetaliateLiveNpcs), and every fresh spawn starts
        // hostile while the flag is set (RetaliationActive-
        // ForWorld). Reset is PROVISIONAL (the Vossk
        // provisional reset): the flag clears when the
        // player leaves the world.
        private void TriggerSolRetaliation()
        {
            if (solRetaliationActive)
            {
                return;
            }
            solRetaliationActive = true;
            string planet = SolPlanetName();
            RetaliateLiveNpcs(planet.ToUpperInvariant()
                + " — " + planet + " forces retaliate!");
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the
        // display name of this spawner's Sol planet, for the
        // retaliation toast.
        private string SolPlanetName()
        {
            // Build #390 / v382: Dune retaliation toast names
            // the planet (Arrakis, Caladan, ...).
            if (WorldData.IsGenericPlanetWorld(World))
            {
                return DuneData.NameFor(World);
            }
            switch (World)
            {
                case WorldId.Mercury: return "Mercury";
                case WorldId.Venus: return "Venus";
                case WorldId.Jupiter: return "Jupiter";
                case WorldId.Saturn: return "Saturn";
                case WorldId.Uranus: return "Uranus";
                case WorldId.Neptune: return "Neptune";
                case WorldId.Pluto: return "Pluto";
                default: return "Sol";
            }
        }

        // 2026-12-08 (build #264 — Kaamo World, Jesse,
        // SETTLED 2026-12-08 ~01:44 EST: "All neutral npcs,
        // no hostiles" — design §6.3 proposal (a)).
        // KaamoNoRetaliation: this method NEVER fires a
        // retaliation — deliberately. There is NO Kaamo
        // retaliation flag, NO world hostile flip, NO toast,
        // and NO RetaliateLiveNpcs call: destroying a Kaamo
        // NPC leaves every live Kaamo NPC neutral, and every
        // fresh Kaamo spawn starts neutral (RetaliationActive-
        // ForWorld has no Kaamo case and reads false). Called
        // from OnNeutralNpcDestroyed so the Kaamo path is
        // explicit and greppable — the call itself is the
        // carve-out; the body is intentionally a no-op. Do NOT
        // "complete" this method by adding a flag or a
        // RetaliateLiveNpcs call — that would break Jesse's
        // settled "no hostiles" rule. HONEST LIMIT (flagged,
        // not hidden — see the Kaamo note in NpcAI.cs OnHit):
        // this carve-out covers the world-level retaliation /
        // police / raider paths in this file; NpcAI's generic
        // 3-hit individual provoke and the faction-standing
        // on-sight rule are NOT gated by it.
        private void TriggerKaamoRetaliation()
        {
            return;
        }

        // 2026-12-08 (build #257 — Pirate bribe, Jesse,
        // SETTLED 2026-12-08 00:55 EST): the deal is broken —
        // every live pirate NPC turns hostile at once (ground /
        // water / space / proximity), and every fresh pirate
        // spawn starts hostile while the flag is set
        // (RetaliationActiveForWorld). Called from three
        // places: a refused bribe (RefusePirateBribe), a
        // destroyed neutral pirate (OnNeutralNpcDestroyed),
        // and a first shot at a neutral pirate (NpcAI.OnHit
        // first-shot hook). Idempotent: a second call while
        // already hostile is a no-op, so the three paths can
        // never double-toast.
        public void TriggerPirateHostility()
        {
            if (pirateHostile)
            {
                return;
            }
            pirateHostile = true;
            pirateBribeOfferPending = false;
            RetaliateLiveNpcs("PIRATES — the deal is off. They turn hostile!");
        }

        // 2026-12-08 (build #257): the shared body of every
        // per-world retaliation — turns every live NPC of this
        // spawner's world hostile (ground + water + space +
        // proximity; a sub / space ship / proximity passer is
        // still an NPC of the world) and toasts once. The flag
        // itself is set by the caller (TriggerVosskRetaliation
        // etc.), so this never runs twice for one kill.
        private void RetaliateLiveNpcs(string toast)
        {
            PruneActive();
            for (int i = 0; i < activeNpcs.Count; i++)
            {
                NpcAI npc = activeNpcs[i];
                if (npc != null)
                {
                    npc.StartRetaliation();
                }
            }
            // 2026-12-03 (build #79): the water population turns
            // hostile too — a Vossk sub is a Vossk NPC.
            for (int i = 0; i < activeWaterNpcs.Count; i++)
            {
                NpcAI npc = activeWaterNpcs[i];
                if (npc != null)
                {
                    npc.StartRetaliation();
                }
            }
            // 2026-12-08 (build #255): the space population
            // turns hostile too — a Vossk space NPC is a Vossk
            // NPC. Without this the 40 space ships would stay
            // neutral forever after a kill, even though the
            // flag itself is set by OnNeutralNpcDestroyed.
            for (int i = 0; i < activeSpaceNpcs.Count; i++)
            {
                NpcAI npc = activeSpaceNpcs[i];
                if (npc != null)
                {
                    npc.StartRetaliation();
                }
            }
            // 2026-12-08 (build #257): the proximity population
            // turns hostile too — a passer near the player is
            // still an NPC of the world.
            for (int i = 0; i < activeProximityNpcs.Count; i++)
            {
                NpcAI npc = activeProximityNpcs[i];
                if (npc != null)
                {
                    npc.StartRetaliation();
                }
            }
            HUD hud = HUD.Instance;
            if (hud != null)
            {
                hud.ShowMessage(toast, 4f);
            }
        }

        private void ClearRetaliation()
        {
            vosskRetaliationActive = false;
            nivelianRetaliationActive = false;
            midorianRetaliationActive = false;
            // 2026-12-08 (build #260): the seven new worlds'
            // flags clear the same way (their presence gates
            // call this when the player leaves the world).
            octopodRetaliationActive = false;
            greyRetaliationActive = false;
            bobolianRetaliationActive = false;
            cetiRetaliationActive = false;
            leonidRetaliationActive = false;
            occularRetaliationActive = false;
            oldOnesRetaliationActive = false;
            // 2026-12-08 (build #266): Water's flag clears
            // the same way (its presence gate calls this when
            // the player leaves the world).
            waterRetaliationActive = false;
            // 2026-12-12 (build #377 — Sol planet worlds):
            // the shared Sol flag clears the same way (the
            // Sol presence gate calls this on leaving).
            solRetaliationActive = false;
        }

        // 2026-12-08 (build #257 — Pirate bribe, Jesse,
        // SETTLED 2026-12-08 00:55 EST): shows the bribe offer
        // once per entry into the Pirate world. The amount is
        // 5% of the player's CURRENT credits at offer time
        // (integer division — 500 starting credits → 25).
        // The offer is a DialogueUI speech from the pirates
        // (the only NPC-speech API in the tree); the pay
        // window opens when the player dismisses it (onDone),
        // so the INTERACT press that dismisses the last line
        // can never accidentally pay (DialogueUI consumes it).
        // If DialogueUI is not created, the offer falls back
        // to a HUD toast and the window opens at once.
        private void OfferPirateBribe()
        {
            pirateBribeOffered = true;
            // A fresh offer supersedes any stale pending window
            // (e.g. the player left while the previous offer's
            // dialogue was still open and dismissed it elsewhere
            // — its onDone already armed a window that must not
            // refuse the new offer on arrival).
            pirateBribeOfferPending = false;
            GameManager gm = GameManager.Instance;
            long credits = gm != null ? gm.Credits : 0L;
            pirateBribeAmount = credits / 20L;
            if (pirateBribeAmount < 0L)
            {
                pirateBribeAmount = 0L;
            }
            string amountText = pirateBribeAmount.ToString() + " credits";
            string[] lines = new string[]
            {
                "Halt, traveller. These are pirate waters — and pirate space.",
                "Pay us a tribute of 5% of your credits — " + amountText + " — and we leave you be.",
                "Tap PAY within 60 seconds to pay, or REFUSE to decline. Refuse, or shoot at us, and every pirate in this world turns hostile.",
            };
            if (DialogueUI.IsCreated && DialogueUI.Instance != null)
            {
                DialogueUI.Instance.ShowDialogue("PIRATES", lines, delegate
                {
                    pirateBribeOfferPending = true;
                    pirateBribeDueTime = Time.time + PirateBribeWindowSeconds;
                    HUD hud = HUD.Instance;
                    if (hud != null)
                    {
                        hud.ShowMessage("PIRATES demand " + amountText + " — PAY to pay, REFUSE to decline (60 s)", 5f);
                    }
                });
            }
            else
            {
                HUD hud = HUD.Instance;
                if (hud != null)
                {
                    hud.ShowMessage("PIRATES demand a tribute of " + amountText + " — PAY within 60 s or REFUSE, or they turn hostile", 6f);
                }
                pirateBribeOfferPending = true;
                pirateBribeDueTime = Time.time + PirateBribeWindowSeconds;
            }
        }

        // 2026-12-08 (build #257 — Pirate bribe, Jesse,
        // SETTLED 2026-12-08 00:55 EST): the player agrees
        // and pays. Deducts the offered amount (5% of the
        // credits at offer time — if the player earned more
        // since, the deal stays at the offered amount) and
        // the pirates remain neutral for this entry. Public
        // so the PAY button (MobileControls, build #269) can
        // call it directly — the INTERACT binding in Update
        // was provisional and is removed (build #269). A failed
        // SpendCredits (credits spent down since the offer)
        // still counts as paid when the amount is 0, and
        // refuses otherwise — the player cannot pay what they
        // no longer have, so the deal falls through to a
        // refusal rather than going negative.
        public void PayPirateBribe()
        {
            if (!pirateBribeOfferPending || pirateBribePaid || pirateHostile)
            {
                return;
            }
            pirateBribeOfferPending = false;
            GameManager gm = GameManager.Instance;
            bool paid = pirateBribeAmount <= 0L;
            if (!paid && gm != null)
            {
                // SpendCredits takes an int: clamp the tribute
                // (a huge balance's 5% can exceed int range).
                int amount = pirateBribeAmount > int.MaxValue
                    ? int.MaxValue
                    : (int)pirateBribeAmount;
                paid = gm.SpendCredits(amount);
            }
            if (!paid)
            {
                RefusePirateBribe();
                return;
            }
            pirateBribePaid = true;
            HUD hud = HUD.Instance;
            if (hud != null)
            {
                hud.ShowMessage("Tribute paid — the pirates leave you alone", 4f);
            }
        }

        // 2026-12-08 (build #257 — Pirate bribe, Jesse,
        // SETTLED 2026-12-08 00:55 EST): the player refuses
        // (silence past the window, or a failed payment) — the
        // pirates turn hostile. Public so the REFUSE button
        // (MobileControls, build #269) can call it directly.
        public void RefusePirateBribe()
        {
            if (pirateBribePaid || pirateHostile)
            {
                return;
            }
            pirateBribeOfferPending = false;
            TriggerPirateHostility();
        }

        private void ClearPirateBribeState()
        {
            pirateBribeOffered = false;
            pirateBribePaid = false;
            pirateHostile = false;
            pirateBribeAmount = 0L;
            pirateBribeOfferPending = false;
        }

        /// <summary>
        /// Leaving the world: destroy every NPC quietly (no
        /// explosion, no callbacks — this is leaving, not dying)
        /// and drop every pending respawn + the police timer
        /// (MoonNpcSpawner.ClearPopulation pattern).
        /// </summary>
        private void ClearPopulation()
        {
            for (int i = activeNpcs.Count - 1; i >= 0; i--)
            {
                NpcAI npc = activeNpcs[i];
                if (npc != null)
                {
                    UnityEngine.Object.Destroy(npc.gameObject);
                }
            }
            for (int i = activePolice.Count - 1; i >= 0; i--)
            {
                NpcAI npc = activePolice[i];
                if (npc != null)
                {
                    UnityEngine.Object.Destroy(npc.gameObject);
                }
            }
            // 2026-12-03 (build #79): the water population leaves
            // with the rest of the world.
            for (int i = activeWaterNpcs.Count - 1; i >= 0; i--)
            {
                NpcAI npc = activeWaterNpcs[i];
                if (npc != null)
                {
                    UnityEngine.Object.Destroy(npc.gameObject);
                }
            }
            // 2026-12-05 (build #149 — Void homeworld): the space
            // population leaves with the rest of the world.
            for (int i = activeSpaceNpcs.Count - 1; i >= 0; i--)
            {
                NpcAI npc = activeSpaceNpcs[i];
                if (npc != null)
                {
                    UnityEngine.Object.Destroy(npc.gameObject);
                }
            }
            // 2026-12-08 (build #257): the proximity population
            // leaves with the rest of the world (destroyed
            // directly, like the rest here — no Despawn report,
            // so no re-seed cooldown is set and the next visit
            // re-seeds at once).
            for (int i = activeProximityNpcs.Count - 1; i >= 0; i--)
            {
                NpcAI npc = activeProximityNpcs[i];
                if (npc != null)
                {
                    UnityEngine.Object.Destroy(npc.gameObject);
                }
            }
            activeNpcs.Clear();
            activePolice.Clear();
            activeWaterNpcs.Clear();
            activeSpaceNpcs.Clear();
            activeProximityNpcs.Clear();
            extraNeutralAir.Clear();
            b5Npcs.Clear();
            pendingRespawns.Clear();
            policePending = false;
            // 2026-12-03 (build #76 — minimum 100): the population
            // is gone and the queue is empty, so the next visit must
            // re-seed it — without this, Update's `if
            // (!initialSpawnDone) SpawnInitial()` never fires again
            // and the world stays empty forever after the first
            // departure. 2026-12-05 (build #121): the Terran
            // instance calls this too now (leaving for Vossk), so
            // the same re-seed runs on the Terran return.
            // 2026-12-04 (build #91): the staggered initial-spawn
            // manifest is dropped too, and the started flag resets so
            // the next visit re-enqueues it from scratch.
            initialSpawnQueue.Clear();
            initialSpawnStarted = false;
            initialSpawnDone = false;
        }

        /// <summary>
        /// Called by NpcAI.Die. Removes the NPC; neutral NPCs are
        /// respawned as fresh neutral ones 20 s later. Police are
        /// never respawned and never call more police.
        /// </summary>
        public void OnNpcDestroyed(NpcAI npc)
        {
            if (npc == null)
            {
                return;
            }

            activeNpcs.Remove(npc);
            activePolice.Remove(npc);
            activeWaterNpcs.Remove(npc);
            activeSpaceNpcs.Remove(npc);
            activeProximityNpcs.Remove(npc);
            // 2026-12-04 (build #91): an extra neutral air NPC
            // leaves the index with its slot — its respawn below
            // comes back neutral (no raider roll).
            bool isExtraNeutralAir = extraNeutralAir.Remove(npc);
            // 2026-12-08 (build #270): a B5 NPC leaves the index
            // with its slot — its respawn below comes back as a
            // B5 NPC (no raider roll, ever).
            bool isB5Npc = b5Npcs.Remove(npc);

            // 2026-11-29 (factions): standing for the kill. Police:
            // -5 Midorian (you destroyed a marshal). Hostile raider
            // (2026-11-30, item 8): -2 with its faction and + with
            // its enemies (FactionData.EnemiesOf) — Midorian +2, the
            // existing frontier-defence reward, every other enemy
            // +1. Neutral NPC destroyed while still neutral: -3 with
            // its faction — unless the player is driving the police
            // car (suppressed, same as the police trigger). A
            // provoked NPC killed in self-defence costs nothing,
            // same rule as the police trigger — the hostile-kill
            // shift above applies ONLY to hostile-from-spawn
            // raiders, never to a provoked neutral. Standing only —
            // never credits or mission credit. The killer is not
            // distinguished: a hostile destroyed by a defending
            // allied NPC (item 7) shifts standing exactly like a
            // player kill, because the death is reported here
            // without a killer handle.
            if (npc.KilledByVoidIncursion)
            {
                // Build #422: the Void killed them, not Keith —
                // no standing shift either way.
            }
            else if (npc.IsPolice)
            {
                // Build #417 (Jesse): police are Midorian
                // faction NPCs — same incremental swing as
                // any faction NPC: Midorian -10 points toward
                // 0%, rival Nivelian +10 toward 100%, per kill.
                FactionStanding.ApplyKillStanding(
                    FactionId.MidorianConfederation, false);
            }
            else if (npc.IsRaider)
            {
                FactionStanding.ApplyKillStanding(npc.Faction, true);
            }
            else if (!PlayerIsDrivingPoliceCar())
            {
                // Build #415 (Jesse): neutral AND provoked kills
                // count — destroying a faction's vehicles turns
                // it hostile and its rival allied (GoF2-style).
                FactionStanding.ApplyKillStanding(npc.Faction, false);
            }

            if (!npc.IsPolice && !npc.IsKaamoQuestPirate)
            {
                // 2026-12-08 (build #257 — proximity NPCs): a
                // proximity slot never rides the respawn queue —
                // the 2 s top-up tick re-seeds it after the 20 s
                // gate (NoteProximitySlotFreed), and only while
                // the player is in its medium. Standing above
                // still applies exactly like any other neutral.
                if (npc.IsProximityNpc)
                {
                    NoteProximitySlotFreed(npc);
                }
                // 2026-12-03 (build #74): a drive NPC's slot comes
                // back as a drive NPC (same road / cross-country
                // split), never as a generic ground or air NPC.
                // 2026-12-03 (build #79): a water NPC's slot comes
                // back as a water NPC — no raider roll (water slots
                // are always raiders in Terran, always neutral in
                // Vossk).
                // 2026-12-04 (build #91): an extra neutral air slot
                // comes back as an extra neutral air NPC — no raider
                // roll, ever.
                // 2026-12-08 (build #270): a B5 slot comes back as
                // a B5 NPC — no raider roll, ever.
                // 2026-12-04 (build #103): a stunt NPC's slot comes
                // back as a stunt NPC (same kind, same area) — the
                // IsStunt flag rides along in both respawn paths
                // below, so the population stays 200 in the area
                // the player is actually in.
                // 2026-12-05 (build #149 — Void homeworld): a
                // space NPC's slot comes back as a space NPC —
                // no raider roll (space slots are always hostile
                // Void ships — or neutral Vossk ships, build
                // #255; a Vossk space slot comes back as a
                // neutral Vossk space NPC, same as a ground
                // slot comes back neutral).
                else if (npc.IsSpaceNpc)
                {
                    ScheduleRespawn(RespawnDelay, false, isSpace: true);
                }
                else if (npc.IsWater)
                {
                    ScheduleRespawn(RespawnDelay, false, isWater: true);
                }
                else if (isB5Npc)
                {
                    ScheduleRespawn(RespawnDelay, true, isB5Npc: true, isStunt: npc.IsStuntNpc);
                }
                else if (isExtraNeutralAir)
                {
                    ScheduleRespawn(RespawnDelay, true, isExtraNeutralAir: true, isStunt: npc.IsStuntNpc);
                }
                else
                {
                    ScheduleRespawnWithRaiderRoll(RespawnDelay, npc.IsFlyer,
                        npc.IsDriveOnly, npc.DriveMode == NpcAI.NpcDriveMode.RoadNetwork,
                        npc.IsStuntNpc);
                }
            }
        }

        /// <summary>
        /// Called by NpcAI.Despawn (too far away). The population is
        /// topped back up 20 s later as a fresh neutral NPC — or, on
        /// the raider roll, a hostile raider.
        /// </summary>
        public void OnNpcDespawned(NpcAI npc)
        {
            if (npc == null)
            {
                return;
            }

            activeNpcs.Remove(npc);
            activePolice.Remove(npc);
            activeWaterNpcs.Remove(npc);
            activeSpaceNpcs.Remove(npc);
            activeProximityNpcs.Remove(npc);
            // 2026-12-04 (build #91): an extra neutral air NPC
            // leaves the index with its slot — its respawn below
            // comes back neutral (no raider roll).
            bool isExtraNeutralAir = extraNeutralAir.Remove(npc);
            // 2026-12-08 (build #270): a B5 NPC leaves the index
            // with its slot — its respawn below comes back as a
            // B5 NPC (no raider roll, ever).
            bool isB5Npc = b5Npcs.Remove(npc);
            if (!npc.IsPolice && !npc.IsKaamoQuestPirate)
            {
                // 2026-12-08 (build #257 — proximity NPCs): a
                // proximity slot never rides the respawn queue —
                // the 2 s top-up tick re-seeds it after the 20 s
                // gate (NoteProximitySlotFreed), and only while
                // the player is in its medium.
                if (npc.IsProximityNpc)
                {
                    NoteProximitySlotFreed(npc);
                }
                // 2026-12-03 (build #74): a drive NPC's slot comes
                // back as a drive NPC (same road / cross-country
                // split), never as a generic ground or air NPC.
                // 2026-12-03 (build #79): a water NPC's slot comes
                // back as a water NPC — no raider roll (water slots
                // are always raiders in Terran, always neutral in
                // Vossk).
                // 2026-12-04 (build #91): an extra neutral air slot
                // comes back as an extra neutral air NPC — no raider
                // roll, ever.
                // 2026-12-08 (build #270): a B5 slot comes back as
                // a B5 NPC — no raider roll, ever.
                // 2026-12-04 (build #103): a stunt slot comes back
                // as a stunt NPC (see OnNpcDestroyed above).
                // 2026-12-05 (build #149 — Void homeworld): a
                // space NPC's slot comes back as a space NPC —
                // no raider roll (see OnNpcDestroyed above).
                else if (npc.IsSpaceNpc)
                {
                    ScheduleRespawn(RespawnDelay, false, isSpace: true);
                }
                else if (npc.IsWater)
                {
                    ScheduleRespawn(RespawnDelay, false, isWater: true);
                }
                else if (isB5Npc)
                {
                    ScheduleRespawn(RespawnDelay, true, isB5Npc: true, isStunt: npc.IsStuntNpc);
                }
                else if (isExtraNeutralAir)
                {
                    ScheduleRespawn(RespawnDelay, true, isExtraNeutralAir: true, isStunt: npc.IsStuntNpc);
                }
                else
                {
                    ScheduleRespawnWithRaiderRoll(RespawnDelay, npc.IsFlyer,
                        npc.IsDriveOnly, npc.DriveMode == NpcAI.NpcDriveMode.RoadNetwork,
                        npc.IsStuntNpc);
                }
            }
        }

        private void SpawnPolice()
        {
            // 2026-12-08 (build #260): NO police response in
            // the seven new worlds (police = 0, task brief;
            // Vossk/Void precedent — Midorian marshals are not
            // NPCs of these worlds). OnNeutralNpcDestroyed
            // already returns before arming the response there;
            // this is the guard for any other caller.
            // 2026-12-08 (build #264): Kaamo too (police = 0)
            // — IsNewWorld covers Kaamo, and OnNeutralNpc-
            // Destroyed returns via TriggerKaamoRetaliation
            // (KaamoNoRetaliation) before arming a response.
            // 2026-12-08 (build #266): Water too (police = 0)
            // — IsNewWorld covers Water, and OnNeutralNpc-
            // Destroyed returns via TriggerWaterRetaliation
            // before arming a response.
            // 2026-12-12 (build #377 — Sol planet worlds):
            // Mercury..Pluto too (police = 0) — IsNewWorld
            // covers them via IsSolWorld, and
            // OnNeutralNpcDestroyed returns via
            // TriggerSolRetaliation before arming a response.
            if (IsNewWorld(World))
            {
                return;
            }
            // 2026-12-09 (build #307): the four copy worlds too
            // (police = 0) — the copies are NOT IsNewWorld
            // worlds (spec §3.17), so the guard above does not
            // cover them; OnNeutralNpcDestroyed returns before
            // arming a response in all four, and this is the
            // guard for any other caller.
            if (World == WorldId.Vossk2 || World == WorldId.Nivelian2
                || World == WorldId.Midorian2 || World == WorldId.Pirate2)
            {
                return;
            }

            // The player may have switched into the police car during
            // the 4 s response delay: then there is no response.
            if (PlayerIsDrivingPoliceCar())
            {
                return;
            }

            for (int i = 0; i < PoliceCount; i++)
            {
                GameObject policeObject = null;
                try
                {
                    policeObject = BuildPoliceCar();
                }
                catch (Exception e)
                {
                    // 2026-11-29: one bad police build must not lose
                    // the other two cars in the response.
                    Debug.LogWarning("[NpcSpawner] Police car build failed: " + e.Message);
                }
                if (policeObject == null)
                {
                    continue;
                }

                policeObject.name = "Police_" + i;
                // 2026-11-30 (new regions): spawn at the NEAREST
                // town's orbit, not a random one — with 8 towns
                // spread over 6000 m, a random town could put the
                // response kilometres away from a player in Winter
                // or the Mountains. The ≥150 m rule still applies.
                // 2026-12-04 (build #103): in the stunt area there
                // are no towns — the response spawns over the area
                // itself (PickStuntAirPoint) and is flagged stunt,
                // so when it stands down / drops to Wander there it
                // flies the air maneuvers instead of orbiting a
                // town 60 km away.
                bool policeInStunt = World == WorldId.Terran
                    && StuntArea.Contains(PlayerPosition().x, PlayerPosition().z);
                Vector3 spawnPosition = policeInStunt
                    ? PickStuntAirPoint()
                    : PickAirPoint(nearestTown: true);
                policeObject.transform.position = spawnPosition;
                policeObject.transform.rotation = Quaternion.Euler(
                    0f, UnityEngine.Random.Range(0f, 360f), 0f);

                NpcAI policeAI = policeObject.GetComponent<NpcAI>();
                if (policeAI == null)
                {
                    policeAI = policeObject.AddComponent<NpcAI>();
                }

                float playerMaxHealth = PlayerMaxHealth();
                policeAI.Setup(spawnPosition, true, true, VehicleId.DeLorean,
                    NpcAI.HullForNpcVehicle(VehicleId.DeLorean),
                    NpcAI.PoliceDamageFraction * playerMaxHealth);
                // 2026-12-06 (build #191): dark glow — a police
                // car at night reads against the dark ground
                // (police never had the #181 Void glow: they go
                // through BuildPoliceCar, not the spawn paths).
                policeAI.ApplyDarkGlow(World);
                // 2026-11-29 (factions): the police are Midorian
                // Confederation marshals. SetFaction records that and
                // leaves the red marker + pale blue tracer alone.
                policeAI.SetFaction(FactionId.MidorianConfederation);
                policeAI.OwningSpawner = this;
                if (policeInStunt)
                {
                    policeAI.MarkStuntNpc();
                }
                activePolice.Add(policeAI);
                if (garageHidden)
                {
                    HideNpcRenderers(policeAI);
                }
            }
        }

        /// <summary>
        /// Builds one police car: the converted DeLorean police mesh
        /// (Resources/PoliceCar/), BoxCollider from the converted
        /// bounds, health + disabled controller + weapon (same tail as
        /// every vehicle build, written out here because
        /// VehicleBuilder.AttachCommonComponents is private and the
        /// police car is not a VehicleBuilder branch — it is NPC-only
        /// data; the garage vehicle's own VehicleData entry is
        /// separate). Falls back to the DeLorean mesh if the police
        /// mesh is missing, so a missing import can never break the
        /// spawn. Hover mode: the blue underside jets are built from
        /// the collider footprint (same proxy as BuildModVehicle) and
        /// switched on by NpcAI.Setup for flyers.
        /// </summary>
        private GameObject BuildPoliceCar()
        {
            GameObject root = new GameObject("PoliceCar");

            Mesh mesh = Resources.Load<Mesh>(PoliceMeshPath);
            bool usedFallbackMesh = false;
            if (mesh == null)
            {
                Debug.LogError("[NpcSpawner] Police mesh not found at Resources/" + PoliceMeshPath + " — using the DeLorean mesh as a fallback.");
                mesh = Resources.Load<Mesh>("DeLorean/DeLorean");
                usedFallbackMesh = true;
            }
            if (mesh == null)
            {
                Debug.LogError("[NpcSpawner] DeLorean mesh also missing — cannot build a police car.");
                UnityEngine.Object.Destroy(root);
                return null;
            }

            GameObject body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, PoliceGroundOffset, 0f);
            body.transform.localScale = Vector3.one;
            MeshFilter filter = body.AddComponent<MeshFilter>();
            filter.mesh = mesh;
            MeshRenderer renderer = body.AddComponent<MeshRenderer>();
            Material material = PoliceCarMaterial();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }
            else
            {
                Shader fallbackShader = VehicleBuilder.FindLitShader();
                if (fallbackShader != null)
                {
                    Material fallback = new Material(fallbackShader);
                    fallback.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.08f));
                    renderer.sharedMaterial = fallback;
                }
            }

            // Collider from the converted bounds (4.6 long, 2.73 wide,
            // 1.22 tall; centre y = groundOffset). The DeLorean
            // fallback mesh is 4.2 m long with the same footprint
            // class, so the same collider stays sane.
            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, PoliceGroundOffset, 0f);
            box.size = new Vector3(PoliceWidth, PoliceHeight, PoliceLength);

            VehicleHealth health = root.AddComponent<VehicleHealth>();
            health.IsPlayer = false;

            // NPC-only data: the police car's garage VehicleData entry
            // (garagevehicles build) is separate. Id is DeLorean as a
            // stand-in — only TopSpeed / Accel / TurnRate / MaxHealth
            // are read by NpcAI. MaxHealth is the NPC hull hierarchy
            // (DeLorean has no source-game hull → the 3000 fallback).
            VehicleData policeData = new VehicleData(VehicleId.DeLorean,
                "DeLorean Police Car", 0, 45f, 26f, 1.7f,
                NpcAI.HullForNpcVehicle(VehicleId.DeLorean),
                0, "Police MG", 10f, 8f);
            VehicleController controller = root.AddComponent<VehicleController>();
            controller.IsPlayerVehicle = false;
            controller.SetData(policeData);
            controller.ThrusterGlow = null;
            controller.FlyExhaust = AddPoliceFlyExhaust(root, box);
            // 2026-12-01 GoF2 look: rear turbine flame at the
            // rear centre (the police car has no thruster bar, so
            // this IS its rear exhaust). Same GoF2 assembly as
            // every VehicleBuilder vehicle, in the DeLorean's
            // exhaust settings (the police car IS a DeLorean).
            VehicleExhaustStore.VehicleExhaustSettings policeExhaustSettings =
                VehicleExhaustStore.GetEffective(VehicleExhaustStore.KeyFor(VehicleId.DeLorean),
                    VehicleExhaustStore.DefaultSettings());
            VehicleBuilder.RearExhaustParts policeExhaust =
                VehicleBuilder.AddRearExhaustFlame(root,
                    new Vector3[] { new Vector3(0f, PoliceGroundOffset, -PoliceLength * 0.5f) },
                    0.40f, null, null, false, policeExhaustSettings);
            if (policeExhaust != null)
            {
                controller.ThrusterFlameBlues = policeExhaust.FlameBlues;
                controller.ThrusterFlameCores = policeExhaust.FlameCores;
                controller.ThrusterFlameAnchorZs = policeExhaust.AnchorZs;
                controller.ThrusterGlowSpill = policeExhaust.GlowSpill;
                controller.FlameColor = policeExhaustSettings.Color;
                controller.FlameBaseLength = policeExhaust.BaseLength;
                controller.FlameCoreBaseLength = policeExhaust.CoreBaseLength;
                controller.FlameBlueGlow = policeExhaust.BlueMat;
                controller.FlameCoreGlow = policeExhaust.WhiteMat;
                controller.FlameOuterGlow = policeExhaust.FlameMat;
            }

            VehicleWeapon weapon = root.AddComponent<VehicleWeapon>();
            weapon.IsPlayerControlled = false;
            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 1f, PoliceLength * 0.5f + 0.3f);
            weapon.Muzzle = muzzle.transform;

            if (usedFallbackMesh)
            {
                // The fallback mesh is a DeLorean, not a police car:
                // still a valid police NPC (light bar + marker sell
                // it), but the build log must say so.
                Debug.LogWarning("[NpcSpawner] Police car built with the DeLorean fallback mesh.");
            }

            return root;
        }

        private static Material policeCarMaterialCache;

        /// <summary>
        /// Police car material: the converted diffuse texture as Base
        /// Map (same diffuse-only call as the Batmobile). The manifest
        /// authors metallic 0.0 / smoothness 0.4, so the fallback
        /// scalars are overridden to match instead of the brushed-metal
        /// 0.9 / 0.6 the loader uses when no metal/rough maps exist.
        /// Cached — the police car is one vehicle, not per-instance.
        /// </summary>
        private static Material PoliceCarMaterial()
        {
            if (policeCarMaterialCache != null)
            {
                return policeCarMaterialCache;
            }

            Shader shader = VehicleBuilder.FindLitShader();
            if (shader == null)
            {
                return null;
            }

            Texture2D diffuse = Resources.Load<Texture2D>(PoliceTexturePath);
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(
                diffuse, null, null, null, null, null, shader);
            if (mat == null)
            {
                return null;
            }

            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.4f);
            policeCarMaterialCache = mat;
            return mat;
        }

        // Four small blue underside jets (same blue as the Batmobile
        // rear exhaust #3067C1), from the collider footprint: 0.15 m
        // inboard of the half-width, 0.4 m inboard of the half-length,
        // floor = collider bottom. Built inactive; NpcAI switches the
        // group on for flyers.
        private static GameObject AddPoliceFlyExhaust(GameObject root, BoxCollider box)
        {
            Shader shader = VehicleBuilder.FindLitShader();
            if (shader == null)
            {
                return null;
            }

            Material flyMat = new Material(shader);
            flyMat.SetColor("_BaseColor", new Color(0.19f, 0.40f, 0.76f));
            flyMat.EnableKeyword("_EMISSION");
            flyMat.SetColor("_EmissionColor", new Color(0.19f, 0.40f, 0.76f));

            GameObject group = new GameObject("FlyExhaust");
            group.transform.SetParent(root.transform, false);
            float halfWidth = box.size.x * 0.5f - 0.15f;
            float frontZ = box.size.z * 0.5f - 0.4f;
            float rearZ = -frontZ;
            float floorY = Mathf.Max(box.center.y - box.size.y * 0.5f - 0.07f, 0.06f);
            Vector3 size = new Vector3(0.2f, 0.06f, 0.2f);
            AddFlyJet(group, "FlyJetFL", new Vector3(-halfWidth, floorY, frontZ), size, flyMat);
            AddFlyJet(group, "FlyJetFR", new Vector3(halfWidth, floorY, frontZ), size, flyMat);
            AddFlyJet(group, "FlyJetRL", new Vector3(-halfWidth, floorY, rearZ), size, flyMat);
            AddFlyJet(group, "FlyJetRR", new Vector3(halfWidth, floorY, rearZ), size, flyMat);
            group.SetActive(false);
            return group;
        }

        private static void AddFlyJet(GameObject group, string name, Vector3 pos, Vector3 size, Material mat)
        {
            GameObject jet = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            jet.name = name;
            jet.transform.SetParent(group.transform, false);
            jet.transform.localPosition = pos;
            jet.transform.localScale = size;
            jet.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void SweepFarNpcs()
        {
            PruneActive();

            // 2026-12-04 (build #112): neutral NPCs that left their
            // world's roam bounds despawn at once; hostile ones get
            // 30 s of grace to catch up before they despawn (they
            // stay hostile until destroyed — despawning is the player
            // escaping, not the NPC calming down). Either way the slot
            // refills with a fresh neutral NPC 20 s later. (Before
            // #112 neutrals despawned past 300 m from the player —
            // the funnel that kept the population in one area.)
            for (int i = activeNpcs.Count - 1; i >= 0; i--)
            {
                NpcAI npc = activeNpcs[i];
                if (npc == null)
                {
                    continue;
                }

                // 2026-11-30 (item 7): a neutral NPC in the Defend
                // state is mid-fight — never despawn it out from
                // under its target (it exits Defend to Wander when
                // the fight ends, and the sweep catches it then).
                // 2026-12-04 (build #112, Jesse — NPCs roam the
                // ENTIRE map): neutrals no longer despawn at 300 m
                // — that funnel kept the whole population in a disc
                // around the player. A neutral despawns only when
                // it has left its world's roam bounds (land rect +
                // 500 m, IsOutsideRoamBounds). Hostiles keep the
                // 30 s far-grace (they chase the player; despawning
                // is the player escaping).
                if (!npc.IsHostile && npc.CurrentState != NpcState.Defend
                    && npc.IsOutsideRoamBounds())
                {
                    npc.Despawn();
                }
                else if (npc.IsHostile && npc.FarTimer >= HostileFarDespawnTime)
                {
                    npc.Despawn();
                }
            }

            // Police escape: ALL police farther than 450 m for 10 s
            // continuously means the player lost them.
            if (activePolice.Count > 0)
            {
                bool allFar = true;
                for (int i = 0; i < activePolice.Count; i++)
                {
                    NpcAI police = activePolice[i];
                    if (police == null || police.FarTimer < PoliceEscapeTime)
                    {
                        allFar = false;
                        break;
                    }
                }

                if (allFar)
                {
                    for (int i = activePolice.Count - 1; i >= 0; i--)
                    {
                        NpcAI police = activePolice[i];
                        if (police != null)
                        {
                            police.Despawn();
                        }
                    }

                    HUD hud = HUD.Instance;
                    if (hud != null)
                    {
                        hud.ShowMessage("You lost the police", 3f);
                    }
                }
            }

            // 2026-12-03 (build #79): the water population sweeps
            // by the same rules — neutrals past 300 m (3D) despawn
            // at once, hostiles get 30 s of grace. Their FarTimer
            // is 3D (NpcAI.UpdateFarTimer), so a sub directly below
            // a player on the surface counts as far, not near.
            for (int i = activeWaterNpcs.Count - 1; i >= 0; i--)
            {
                NpcAI npc = activeWaterNpcs[i];
                if (npc == null)
                {
                    continue;
                }

                if (!npc.IsHostile && npc.FarTimer > 0f
                    && npc.CurrentState != NpcState.Defend)
                {
                    npc.Despawn();
                }
                else if (npc.IsHostile && npc.FarTimer >= HostileFarDespawnTime)
                {
                    npc.Despawn();
                }
            }

            // 2026-12-05 (build #149 — Void homeworld): the space
            // population sweeps by the hostile rule only — Void
            // space NPCs are always hostile, so there is no
            // neutral branch (no roam-bounds despawn:
            // IsOutsideRoamBounds never reports outside for a
            // space NPC). Their FarTimer is 3D (NpcAI.
            // UpdateFarTimer), so a space NPC 300 m above a
            // player on the ground counts as far and despawns
            // after the 30 s grace — the slot refills with a
            // fresh hostile Void ship 20 s later.
            // 2026-12-08 (build #255): Vossk space NPCs are
            // neutral, so the hostile-only sweep never despawns
            // them — they persist at the cap (destroyed ones
            // still respawn via OnNpcDestroyed, 20 s later).
            for (int i = activeSpaceNpcs.Count - 1; i >= 0; i--)
            {
                NpcAI npc = activeSpaceNpcs[i];
                if (npc == null)
                {
                    continue;
                }

                if (npc.IsHostile && npc.FarTimer >= HostileFarDespawnTime)
                {
                    npc.Despawn();
                }
            }
        }

        private void ScheduleRespawn(float delay, bool isFlyer,
            bool isDriveNpc = false, bool driveOnRoad = true, bool isWater = false,
            bool isExtraNeutralAir = false, bool isStunt = false, bool isSpace = false,
            bool isB5Npc = false)
        {
            PendingRespawn pending = new PendingRespawn();
            pending.DueTime = Time.time + delay;
            pending.IsFlyer = isFlyer;
            pending.IsDriveNpc = isDriveNpc;
            pending.DriveOnRoad = driveOnRoad;
            pending.IsWater = isWater;
            pending.IsExtraNeutralAir = isExtraNeutralAir;
            pending.IsStunt = isStunt;
            // 2026-12-05 (build #149 — Void homeworld): a space
            // respawn rides the same queue — the slot comes back
            // as a space NPC (SpawnSpaceNpc), never as a ground
            // or air NPC.
            pending.IsSpace = isSpace;
            // 2026-12-08 (build #270): a B5 respawn rides the
            // same queue — the slot comes back as a B5 NPC
            // (SpawnB5Npc), never as a regular air NPC.
            pending.IsB5Npc = isB5Npc;
            pendingRespawns.Add(pending);
        }

        /// <summary>
        /// 2026-11-29 (factions): respawn with the raider roll — a
        /// 15% chance this slot comes back as a hostile raider
        /// (Pirate / Void / Black Guard) instead of a fresh neutral
        /// NPC, capped at 2 active raiders. The roll happens at
        /// schedule time so a queued entry keeps its decision even if
        /// the population changes while it waits.
        /// </summary>
        private void ScheduleRespawnWithRaiderRoll(float delay, bool isFlyer,
            bool isDriveNpc = false, bool driveOnRoad = true, bool isStunt = false)
        {
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): NO
            // raider roll in Vossk — raiders are hostile-from-spawn
            // Pirates / Voids / Black Guard, none of them Vossk NPCs
            // (Jesse: only Vossk NPCs in the Vossk world). Every
            // Vossk respawn is a fresh neutral Vossk NPC (or a
            // hostile one while the retaliation is active — SpawnOne
            // handles that). Terran keeps the 15% roll, max 2.
            // 2026-12-03 (build #74): the drive flags ride along —
            // a Vossk drive slot still comes back as a drive NPC.
            // 2026-12-05 (build #149 — Void homeworld): NO raider
            // roll in Void either — for the mirror reason and one
            // more: a Void NPC is ALREADY hostile from spawn, so
            // the roll would add nothing but raider bounties and
            // standing deltas to a population Jesse asked to be
            // plain hostile Void ships. Every Void respawn is a
            // fresh hostile Void NPC — SpawnOne / SpawnDriveNpc
            // handle that.
            // 2026-12-08 (build #257): NO raider roll in
            // Nivelian / Midorian / Pirate either (Vossk/Void
            // precedent — raiders are hostile-from-spawn Pirates
            // / Voids / Black Guard, none of them NPCs of these
            // worlds; a Pirate-world raider roll would add
            // hostile pirate raiders on top of the bribe
            // mechanic, and a Nivelian/Midorian roll would break
            // faction purity). Every respawn there is a fresh
            // neutral NPC of the world's own faction (or a
            // hostile one while the retaliation / bribe-hostile
            // flag is set — SpawnOne handles that).
            // 2026-12-08 (build #260): NO raider roll in the
            // seven new worlds either (same precedent — a
            // raider is a hostile-from-spawn Pirate / Void /
            // Black Guard, none of them an NPC of these worlds;
            // a roll in Grey would put a pirate raider among
            // the Vol Noors, and in a mixture world it would
            // add hostile raiders on top of the neutral-until-
            // provoked rule). Every respawn there is a fresh
            // neutral NPC of the world's own roster (or a
            // hostile one while the world's retaliation flag is
            // set — SpawnOne handles that).
            // 2026-12-08 (build #264 — Kaamo World, Jesse,
            // SETTLED: "All neutral npcs, no hostiles"): NO
            // raider roll in Kaamo either — a hostile raider
            // would be a hostile NPC in a world that has none.
            // Every Kaamo respawn is a fresh neutral mixture
            // NPC, always (there is no retaliation flag that
            // could flip one hostile — KaamoNoRetaliation).
            // 2026-12-08 (build #266 — Water World): NO raider
            // roll in Water either (same precedent — a raider
            // is a hostile-from-spawn Pirate / Void / Black
            // Guard, none of them an NPC of this world; a roll
            // would add hostile raiders on top of the
            // neutral-until-provoked rule). Every Water respawn
            // is a fresh neutral mixture NPC (or a hostile one
            // while the world's retaliation flag is set —
            // SpawnOne handles that).
            // 2026-12-09 (build #307): NO raider roll in the
            // four copy worlds either — same precedent as their
            // sources (a raider is a hostile-from-spawn Pirate /
            // Void / Black Guard, none of them an NPC of these
            // worlds). Every copy respawn is a fresh neutral NPC
            // of the world's own roster (or a hostile one while
            // the world's retaliation flag is set — SpawnOne
            // handles that).
            // 2026-12-12 (build #377 — Sol planet worlds): NO
            // raider roll in Mercury..Pluto either (Water
            // model — a roll would add hostile raiders on top
            // of the neutral-until-provoked rule).
            if (World == WorldId.Vossk || World == WorldId.Void
                || World == WorldId.Nivelian || World == WorldId.Midorian
                || World == WorldId.Pirate
                || World == WorldId.Octopod || World == WorldId.Grey
                || World == WorldId.Bobolian || World == WorldId.Ceti
                || World == WorldId.Leonid || World == WorldId.Occular
                || World == WorldId.OldOnes || World == WorldId.Kaamo
                || World == WorldId.Water
                || World == WorldId.Vossk2 || World == WorldId.Nivelian2
                || World == WorldId.Midorian2 || World == WorldId.Pirate2
                || IsSolWorld(World)
                // Build #390 / v382: no raider roll in Dune
                // worlds either (Pluto/Water model).
                || WorldData.IsGenericPlanetWorld(World))
            {
                ScheduleRespawn(delay, isFlyer, isDriveNpc, driveOnRoad, isStunt: isStunt);
                return;
            }
            PendingRespawn pending = new PendingRespawn();
            pending.DueTime = Time.time + delay;
            pending.IsFlyer = isFlyer;
            pending.IsDriveNpc = isDriveNpc;
            pending.DriveOnRoad = driveOnRoad;
            pending.IsStunt = isStunt;
            // 2026-12-03 (build #76): the cap counts raiders already
            // QUEUED as well as live ones — the roll used to read live
            // raiders only, so a burst of losses could queue several
            // raider entries at once and the live count overshot 2
            // when they spawned. At the 200 minimum the scheduling
            // volume is 5x, so the burst case is routine, not rare.
            if (ActiveRaiders + PendingRaiders < MaxActiveRaiders
                && UnityEngine.Random.value < RaiderRespawnChance)
            {
                pending.IsRaider = true;
                pending.RaiderFaction = FactionData.PickRandomRaiderFaction();
                // 2026-12-03 (build #74): a drive raider can never
                // be a Void (Voids always fly) — a rolled Void
                // becomes Pirates, and the slot stays on the ground.
                if (isDriveNpc && pending.RaiderFaction == FactionId.Voids)
                {
                    pending.RaiderFaction = FactionId.Pirates;
                }
                if (pending.RaiderFaction == FactionId.Voids)
                {
                    pending.IsFlyer = true;
                }
            }
            pendingRespawns.Add(pending);
        }

        /// <summary>
        /// 2026-11-30 (Jesse: new regions): picks a point on ANY road
        /// polyline (desert loop + spur + bridge approach + the
        /// new-region connector roads in RoadBuilder.AllRoadPolylines),
        /// weighted by segment length so NPCs spread across the whole
        /// road network instead of clustering in the desert. The
        /// ≥150 m player-distance rule, the 8 retries and the
        /// push-away fallback are unchanged.
        /// </summary>
        private Vector3 PickRoadPoint()
        {
            Vector3 playerPosition = PlayerPosition();
            Vector2 point = RoadBuilder.LoopPointsFor(World)[0];
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector2 p = PickLengthWeightedRoadPoint();
                p += new Vector2(
                    UnityEngine.Random.Range(-2f, 2f),
                    UnityEngine.Random.Range(-2f, 2f));
                float dx = p.x - playerPosition.x;
                float dz = p.y - playerPosition.z;
                if (dx * dx + dz * dz >= MinSpawnDistanceFromPlayer * MinSpawnDistanceFromPlayer)
                {
                    point = p;
                    break;
                }
                point = p;
            }

            Vector3 spawn = new Vector3(point.x, 0f, point.y);
            float dx2 = spawn.x - playerPosition.x;
            float dz2 = spawn.z - playerPosition.z;
            float dist = Mathf.Sqrt(dx2 * dx2 + dz2 * dz2);
            if (dist < MinSpawnDistanceFromPlayer)
            {
                Vector3 away = spawn - playerPosition;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f)
                {
                    away = Vector3.forward;
                }
                away.Normalize();
                spawn = spawn + away * (MinSpawnDistanceFromPlayer - dist + 20f);
            }

            // 2026-12-05 (build #149 — Void homeworld): the
            // push-away above can shove a road spawn off the
            // shore into the lava when the player is standing
            // on the lava near the shore — a ground NPC must
            // never SPAWN in the lava either (the MoveInDirection
            // guard only covers movement after spawn). Fall back
            // to the un-pushed road point (on a road = on land);
            // the 150 m rule is soft, spawning in lava is not.
            // The test is the same LavaDamage definition the
            // movement guard uses. False in every other world.
            if (LavaDamage.IsInLava(new Vector3(spawn.x, OceanBuilder.WaterY, spawn.z)))
            {
                spawn = new Vector3(point.x, 0f, point.y);
            }

            spawn.y = TerrainGenerator.SampleHeight(spawn.x, spawn.z);
            return spawn;
        }

        /// <summary>
        /// 2026-12-03 (build #74): picks a random LAND point for a
        /// cross-country drive NPC — inside this world's roam rect
        /// (the land rect inset 100 m), above the waterline, at
        /// least 150 m from the player. Same 8 retries + push-away
        /// fallback as PickRoadPoint; a pushed point that lands in
        /// the water falls back to the nearest road point instead
        /// of spawning a driver on the seabed.
        /// </summary>
        private Vector3 PickLandPoint()
        {
            Vector3 playerPosition = PlayerPosition();
            float offsetX = WorldData.WorldOffsetFor(World);
            Vector2 point = new Vector2(offsetX, 0f);
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector2 p = new Vector2(
                    offsetX + UnityEngine.Random.Range(-2900f, 2900f),
                    UnityEngine.Random.Range(-650f, 2950f));
                if (TerrainGenerator.SampleHeight(p.x, p.y) <= OceanBuilder.WaterY)
                {
                    continue;
                }
                float dx = p.x - playerPosition.x;
                float dz = p.y - playerPosition.z;
                if (dx * dx + dz * dz >= MinSpawnDistanceFromPlayer * MinSpawnDistanceFromPlayer)
                {
                    point = p;
                    break;
                }
                point = p;
            }

            Vector3 spawn = new Vector3(point.x, 0f, point.y);
            float dx2 = spawn.x - playerPosition.x;
            float dz2 = spawn.z - playerPosition.z;
            float dist = Mathf.Sqrt(dx2 * dx2 + dz2 * dz2);
            if (dist < MinSpawnDistanceFromPlayer)
            {
                Vector3 away = spawn - playerPosition;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f)
                {
                    away = Vector3.forward;
                }
                away.Normalize();
                spawn = spawn + away * (MinSpawnDistanceFromPlayer - dist + 20f);
            }

            if (TerrainGenerator.SampleHeight(spawn.x, spawn.z) <= OceanBuilder.WaterY)
            {
                float roadDist;
                Vector2 near = RoadBuilder.NearestRoadPoint(
                    new Vector2(spawn.x, spawn.z), out roadDist);
                spawn = new Vector3(near.x, 0f, near.y);
            }

            spawn.y = TerrainGenerator.SampleHeight(spawn.x, spawn.z);
            return spawn;
        }

        // One length-weighted random point on this world's road
        // network: pick a random distance along the total length of
        // every polyline, then walk the segments until that distance
        // is reached. A long road gets proportionally more NPCs; a
        // short spur gets few. Falls back to the desert loop start
        // if the network is ever empty.
        private Vector2 PickLengthWeightedRoadPoint()
        {
            Vector2[][] polylines = RoadBuilder.AllRoadPolylinesFor(World);
            float totalLength = 0f;
            for (int p = 0; p < polylines.Length; p++)
            {
                Vector2[] poly = polylines[p];
                for (int i = 0; i < poly.Length - 1; i++)
                {
                    totalLength += Vector2.Distance(poly[i], poly[i + 1]);
                }
            }
            if (totalLength <= 0f)
            {
                return RoadBuilder.LoopPointsFor(World)[0];
            }

            float target = UnityEngine.Random.value * totalLength;
            for (int p = 0; p < polylines.Length; p++)
            {
                Vector2[] poly = polylines[p];
                for (int i = 0; i < poly.Length - 1; i++)
                {
                    float segLen = Vector2.Distance(poly[i], poly[i + 1]);
                    if (target <= segLen)
                    {
                        float t = segLen > 0.0001f ? target / segLen : 0f;
                        return poly[i] + (poly[i + 1] - poly[i]) * t;
                    }
                    target -= segLen;
                }
            }
            return RoadBuilder.LoopPointsFor(World)[0];
        }

        // 2026-12-04 (build #112, Jesse — air NPCs should fly
        // around the ENTIRE map): the default pick is a uniform
        // random point in this world's land rect (inset 100 m,
        // same bounds as PickLandPoint), at least 150 m from the
        // player, at a layered cruise altitude (PickAirAltitude:
        // low 15–30 / mid 45–70 / high 130–180 m above terrain).
        // The old town-orbit pick
        // (100–250 m from a random town) is kept as
        // PickAirPointNearTown for raiders only — with the 300 m
        // far-despawn gone, a town pick is no longer the
        // distribution; the rect pick is. Same 8 retries +
        // push-away fallback as PickLandPoint. Police keep the
        // nearest-town branch (the response must arrive close by).
        // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
        // rect is world-routed (WorldOffsetFor), so Vossk flyers
        // spawn across the Vossk rect, never the Terran one.
        private Vector3 PickAirPoint(bool nearestTown = false)
        {
            Vector3 playerPosition = PlayerPosition();
            float offsetX = WorldData.WorldOffsetFor(World);

            // Police only: orbit the nearest town so the response
            // arrives from close by wherever the player is.
            if (nearestTown)
            {
                TownId[] groundTowns = WorldData.GroundTownsFor(World);
                Vector3 nearest = WorldData.TownPos(groundTowns[0]);
                float best = float.MaxValue;
                for (int i = 0; i < groundTowns.Length; i++)
                {
                    Vector3 town = WorldData.TownPos(groundTowns[i]);
                    float dx = town.x - playerPosition.x;
                    float dz = town.z - playerPosition.z;
                    float d = dx * dx + dz * dz;
                    if (d < best)
                    {
                        best = d;
                        nearest = town;
                    }
                }
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float radius = UnityEngine.Random.Range(100f, 250f);
                Vector3 point = nearest + new Vector3(
                    Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                float altitude = PickAirAltitude();
                point.y = FlyerGroundY(point.x, point.z) + altitude;
                return point;
            }

            Vector3 rectPoint = new Vector3(offsetX, 0f, 0f);
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector3 p = new Vector3(
                    offsetX + UnityEngine.Random.Range(-2900f, 2900f),
                    0f,
                    UnityEngine.Random.Range(-650f, 2950f));
                float dx = p.x - playerPosition.x;
                float dz = p.z - playerPosition.z;
                if (dx * dx + dz * dz >= MinSpawnDistanceFromPlayer * MinSpawnDistanceFromPlayer)
                {
                    rectPoint = p;
                    break;
                }
                rectPoint = p;
            }

            float dx2 = rectPoint.x - playerPosition.x;
            float dz2 = rectPoint.z - playerPosition.z;
            float dist = Mathf.Sqrt(dx2 * dx2 + dz2 * dz2);
            if (dist < MinSpawnDistanceFromPlayer)
            {
                Vector3 away = rectPoint - playerPosition;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f)
                {
                    away = Vector3.forward;
                }
                away.Normalize();
                rectPoint = rectPoint + away * (MinSpawnDistanceFromPlayer - dist + 20f);
                rectPoint.x = Mathf.Clamp(rectPoint.x, offsetX - 2900f, offsetX + 2900f);
                rectPoint.z = Mathf.Clamp(rectPoint.z, -650f, 2950f);
            }

            float rectAltitude = PickAirAltitude();
            rectPoint.y = FlyerGroundY(rectPoint.x, rectPoint.z) + rectAltitude;
            return rectPoint;
        }

        /// <summary>
        /// 2026-12-04 (build #112): the pre-#112 air spawn pick —
        /// 100–250 m from a random town, at least 150 m from the
        /// player. Kept for hostile raiders only (SpawnHostileRaider):
        /// a raider must arrive while its 30 s far-grace lasts, so
        /// it still spawns near a town (and usually near the
        /// player) instead of anywhere in the rect.
        /// </summary>
        private Vector3 PickAirPointNearTown()
        {
            Vector3 playerPosition = PlayerPosition();
            TownId[] groundTowns = WorldData.GroundTownsFor(World);
            Vector3[] towns = new Vector3[groundTowns.Length];
            for (int i = 0; i < groundTowns.Length; i++)
            {
                towns[i] = WorldData.TownPos(groundTowns[i]);
            }

            Vector3 point = towns[UnityEngine.Random.Range(0, towns.Length)];
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector3 town = towns[UnityEngine.Random.Range(0, towns.Length)];
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float radius = UnityEngine.Random.Range(100f, 250f);
                Vector3 p = town + new Vector3(
                    Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                float dx = p.x - playerPosition.x;
                float dz = p.z - playerPosition.z;
                if (dx * dx + dz * dz >= MinSpawnDistanceFromPlayer * MinSpawnDistanceFromPlayer)
                {
                    point = p;
                    break;
                }
                point = p;
            }

            float dx2 = point.x - playerPosition.x;
            float dz2 = point.z - playerPosition.z;
            float dist = Mathf.Sqrt(dx2 * dx2 + dz2 * dz2);
            if (dist < MinSpawnDistanceFromPlayer)
            {
                Vector3 away = point - playerPosition;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f)
                {
                    away = Vector3.forward;
                }
                away.Normalize();
                point = point + away * (MinSpawnDistanceFromPlayer - dist + 20f);
            }

            float altitude = PickAirAltitude();
            point.y = FlyerGroundY(point.x, point.z) + altitude;
            return point;
        }

        /// <summary>
        /// 2026-12-04 (build #103, Jesse — same NPC count in the
        /// stunt area): a spawn point for a stunt flyer — a random
        /// point inside the stunt rect (inset 50 m, so an orbit
        /// never starts on the boundary), at least 150 m from the
        /// player, at a layered cruise altitude (PickAirAltitude,
        /// the same bands as PickAirPoint). No town orbit: there are no towns in the
        /// stunt area. Same 8 retries + push-away fallback as
        /// PickAirPoint, clamped to the rect so the fallback can
        /// never land outside it.
        /// </summary>
        private Vector3 PickStuntAirPoint()
        {
            Vector3 playerPosition = PlayerPosition();
            float minX = StuntArea.RectMinX + 50f;
            float maxX = StuntArea.RectMaxX - 50f;
            float minZ = StuntArea.RectMinZ + 50f;
            float maxZ = StuntArea.RectMaxZ - 50f;
            Vector3 point = new Vector3(
                (minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f);
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector3 p = new Vector3(
                    UnityEngine.Random.Range(minX, maxX), 0f,
                    UnityEngine.Random.Range(minZ, maxZ));
                float dx = p.x - playerPosition.x;
                float dz = p.z - playerPosition.z;
                if (dx * dx + dz * dz >= MinSpawnDistanceFromPlayer * MinSpawnDistanceFromPlayer)
                {
                    point = p;
                    break;
                }
                point = p;
            }

            float dx2 = point.x - playerPosition.x;
            float dz2 = point.z - playerPosition.z;
            float dist = Mathf.Sqrt(dx2 * dx2 + dz2 * dz2);
            if (dist < MinSpawnDistanceFromPlayer)
            {
                Vector3 away = point - playerPosition;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f)
                {
                    away = Vector3.forward;
                }
                away.Normalize();
                point = point + away * (MinSpawnDistanceFromPlayer - dist + 20f);
                point.x = Mathf.Clamp(point.x, minX, maxX);
                point.z = Mathf.Clamp(point.z, minZ, maxZ);
            }

            float altitude = PickAirAltitude();
            point.y = FlyerGroundY(point.x, point.z) + altitude;
            return point;
        }

        /// <summary>
        /// 2026-12-04 (build #103): a spawn point for a stunt
        /// ground NPC — a random point inside the stunt rect (inset
        /// 50 m), at least 150 m from the player, at the stunt
        /// terrain height (SampleHeight routes the rect to the
        /// baked LVL1 heightmap). Same 8 retries + push-away
        /// fallback as PickLandPoint, clamped to the rect.
        /// </summary>
        private Vector3 PickStuntGroundPoint()
        {
            Vector3 playerPosition = PlayerPosition();
            float minX = StuntArea.RectMinX + 50f;
            float maxX = StuntArea.RectMaxX - 50f;
            float minZ = StuntArea.RectMinZ + 50f;
            float maxZ = StuntArea.RectMaxZ - 50f;
            Vector3 point = new Vector3(
                (minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f);
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector3 p = new Vector3(
                    UnityEngine.Random.Range(minX, maxX), 0f,
                    UnityEngine.Random.Range(minZ, maxZ));
                float dx = p.x - playerPosition.x;
                float dz = p.z - playerPosition.z;
                if (dx * dx + dz * dz >= MinSpawnDistanceFromPlayer * MinSpawnDistanceFromPlayer)
                {
                    point = p;
                    break;
                }
                point = p;
            }

            float dx2 = point.x - playerPosition.x;
            float dz2 = point.z - playerPosition.z;
            float dist = Mathf.Sqrt(dx2 * dx2 + dz2 * dz2);
            if (dist < MinSpawnDistanceFromPlayer)
            {
                Vector3 away = point - playerPosition;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f)
                {
                    away = Vector3.forward;
                }
                away.Normalize();
                point = point + away * (MinSpawnDistanceFromPlayer - dist + 20f);
                point.x = Mathf.Clamp(point.x, minX, maxX);
                point.z = Mathf.Clamp(point.z, minZ, maxZ);
            }

            point.y = TerrainGenerator.SampleHeight(point.x, point.z);
            return point;
        }

        private void PruneActive()
        {
            activeNpcs.RemoveAll(delegate (NpcAI npc) { return npc == null; });
            activePolice.RemoveAll(delegate (NpcAI npc) { return npc == null; });
            activeWaterNpcs.RemoveAll(delegate (NpcAI npc) { return npc == null; });
            // 2026-12-05 (build #149 — Void homeworld): the space
            // list holds the same instances — prune dead references
            // with the lists above.
            activeSpaceNpcs.RemoveAll(delegate (NpcAI npc) { return npc == null; });
            // 2026-12-08 (build #257): the proximity list holds
            // the same instances — prune dead references with the
            // lists above.
            activeProximityNpcs.RemoveAll(delegate (NpcAI npc) { return npc == null; });
            // 2026-12-04 (build #91): the extra-neutral index holds
            // the same instances — prune dead references with the
            // lists above so a destroyed NPC can never be mistaken
            // for a live extra slot.
            extraNeutralAir.RemoveWhere(delegate (NpcAI npc) { return npc == null; });
            // 2026-12-08 (build #270): the B5 index holds the same
            // instances — prune dead references with the lists
            // above so a destroyed NPC can never be mistaken for
            // a live B5 slot.
            b5Npcs.RemoveWhere(delegate (NpcAI npc) { return npc == null; });
        }

        private Vector3 PlayerPosition()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null && gameManager.PlayerVehicle != null)
            {
                return gameManager.PlayerVehicle.transform.position;
            }

            return WorldData.PlayerSpawn;
        }

        private float PlayerMaxHealth()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.PlayerVehicle != null && gm.PlayerVehicle.Data != null)
            {
                return Mathf.Max(1f, gm.PlayerVehicle.Data.MaxHealth);
            }
            return 100f;
        }
    }
}
