// MoonNpcSpawner.cs — Groundfire (2026-11-30, Jesse: moon rovers
// as NPCs).
//
// The ambient MoonTraffic population is GONE — replaced by this
// spawner. The 5 rovers + 2 haulers are now real NPCs: built with
// the REAL rover models (VehicleBuilder.BuildVehicle, VehicleIds
// 219/220 — the same meshes/materials as the drivable rovers),
// driven by NpcAI in moon mode (Setup isMoon), with colliders,
// VehicleHealth and a place in NpcSpawner.GetLiveNpcs() — so the
// player can hit them, lock them, and the turrets can shoot them.
// The parked lander did NOT become an NPC: it stays as static
// scenery in World/MoonLander.cs.
//
// POPULATION (7 — the same 7 the ambient traffic had, same loops,
// same speeds, same seeded layout so the plain looks identical):
//   - 5 Moon Rovers: loops radius 62/72/84/96/108 m, 3.5–6 m/s.
//   - 2 Moon Haulers: loops radius 66/118 m, 2.5–3 m/s.
// The loops are centred on the plain centre, so the closest any
// wandering rover ever gets to the station pad (pad centre = plain
// centre) is 62 m — clear of the pad by design. A HOSTILE rover
// chasing the player is not loop-bound and may cross the pad.
//
// PER-RULE STATEMENT — what applies on the moon and what doesn't:
//   - NEUTRAL: YES. Moon rovers spawn neutral, exactly like ground
//     NPCs (Terran Federation — the lunar station's crew). They
//     never attack, never damage the player, and keep driving
//     their loops until provoked.
//   - SPAWN / DESPAWN: the moon population exists ONLY while the
//     player is on or near the moon — horizontal distance from the
//     player vehicle to the moon's vertical axis <= 600 m
//     (PresenceRadius: the 350 m disc plus approach room). When
//     the player arrives, the full population spawns at once (no
//     150 m spawn rule — the whole plain is visible from the pad
//     and the population is always present while you are there,
//     like the ambient traffic was). When the player leaves, the
//     whole population despawns quietly at once — no explosion,
//     no police, no respawn queue — and any pending respawns are
//     dropped. A destroyed rover respawns 20 s later as a fresh
//     neutral rover, but only while the player is still near the
//     moon; leave and the respawn is dropped with the rest.
//   - 3-HIT RULE: YES — the shared NpcAI.OnHit path. Hits 1–2
//     flinch only (swerve + slowdown, cannot die); hit 3 turns
//     the rover HOSTILE until destroyed.
//   - HOSTILE BEHAVIOUR: YES, they shoot. A hostile rover chases
//     on the ground and fires its Light MG (the weapon its
//     VehicleData carries — 10 dmg @ 8.0/s as a drivable vehicle;
//     as an NPC it uses the same NpcAI attack machine as a ground
//     hostile: ground strafe attack, 2% of the player's max HP
//     per shot, GoF2 2700 m ranges — the stock Light MG / GoF2
//     starter gun Nirai Impulse EX 1, VehicleWeapon.DefaultRange).
//     It cannot fly, so it never
//     makes attack passes — it drives. It follows the spherical
//     terrain (MoonSurfaceY) and wraps at the limb exactly like
//     the player (NpcAI.ApplyMoonWrap).
//   - POLICE: NO. There is no law enforcement on the moon — it is
//     a remote lunar outpost, and the DeLorean police cars are
//     ground/air vehicles with no moon driving. Destroying a
//     neutral moon rover calls NO police response, and costs NO
//     faction standing either (a lunar crew vehicle is not a
//     faction asset in the ground sense). NpcAI.Die routes moon
//     deaths here, never to NpcSpawner.OnNeutralNpcDestroyed.
//   - RAIDERS: NO. RaiderSpawner only spawns on the desert roads;
//     no raider population reaches the moon, and there is no
//     raider roll on the moon — every moon respawn is a fresh
//     neutral rover. The moon is not a warzone.
//   - COUNTS: the ground rules are untouched — MaxActiveNpcs 100
//     (50 ground + 50 air, incl. 12 drive-only) does not include the 7 moon NPCs, and
//     this spawner never touches NpcSpawner's lists. Moon NPCs
//     ARE in NpcSpawner.GetLiveNpcs() (target lock, turrets and
//     missiles all read that list), but they are not counted in
//     ActiveNpcs and never consume a ground slot.
//
// No state is saved: like ground NPCs, moon NPCs are ambient —
// destroyed / left-behind rovers are simply gone until the player
// comes back to the moon.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public class MoonNpcSpawner : MonoBehaviour
    {
        private static readonly Dictionary<WorldId, MoonNpcSpawner> s_instances =
            new Dictionary<WorldId, MoonNpcSpawner>();
        public static MoonNpcSpawner Instance
        {
            get { return InstanceFor(WorldId.Terran); }
        }

        public static MoonNpcSpawner InstanceFor(WorldId world)
        {
            MoonNpcSpawner found;
            return s_instances.TryGetValue(world, out found) ? found : null;
        }

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): one moon
        // population per world. Awake runs synchronously inside
        // AddComponent, so EnsureVossk stages the world in
        // s_createWorld first and Awake consumes it (same pattern as
        // NpcSpawner). The presence gate (PlayerNearMoon) already
        // scopes each instance to its own moon, so the Vossk
        // population only ever exists while the player is at the
        // Vossk moon.
        private static WorldId s_createWorld = WorldId.Terran;

        /// <summary>Which world's moon this population lives on.</summary>
        public WorldId World { get; private set; }

        public static void EnsureVossk()
        {
            if (InstanceFor(WorldId.Vossk) != null)
            {
                return;
            }
            s_createWorld = WorldId.Vossk;
            GameObject go = new GameObject("MoonNpcSpawnerVossk");
            go.AddComponent<MoonNpcSpawner>();
        }

        /// <summary>Hides / restores every world's moon NPCs (GarageUI).</summary>
        public static void SetGarageHiddenAll(bool hidden)
        {
            foreach (MoonNpcSpawner s in s_instances.Values)
            {
                if (s != null)
                {
                    s.SetGarageHidden(hidden);
                }
            }
        }

        // Population — the ambient traffic's 7, unchanged.
        public const int MoonRoverCount = 5;
        public const int MoonHaulerCount = 2;
        public const int MoonNpcCount = MoonRoverCount + MoonHaulerCount;
        // Destroyed-rover respawn, same 20 s as the ground rule.
        public const float RespawnDelay = 20f;
        // Presence gate: the moon population exists only while the
        // player is within this horizontal distance of the moon's
        // vertical axis (350 m disc + approach room).
        public const float PresenceRadius = 600f;

        // Ambient layout, preserved exactly: same radii, same
        // speeds, same seeded draw order (speed then phase per
        // vehicle, rovers first, haulers after) so the plain looks
        // identical to the MoonTraffic population it replaces.
        private static readonly float[] RoverLoopRadii =
            new float[] { 62f, 72f, 84f, 96f, 108f };
        private static readonly float[] HaulerLoopRadii =
            new float[] { 66f, 118f };

        private readonly List<NpcAI> activeMoonNpcs = new List<NpcAI>();
        private readonly List<PendingRespawn> pendingRespawns = new List<PendingRespawn>();
        private float checkTimer;

        // 2026-12-01 (Jesse): no outside vehicles visible inside the
        // hangar — while the garage is open every live moon rover /
        // hauler has its renderers switched off, and they are switched
        // back on exactly when the garage closes. Visibility only
        // (same shape as NpcSpawner): the AI keeps running, nothing
        // is despawned or respawned. Only renderers that were on are
        // recorded; new spawns during the visit (respawn queue) are
        // hidden at once by SpawnMoonNpc below.
        private readonly List<Renderer> garageHiddenRenderers = new List<Renderer>();
        private bool garageHidden;

        public int ActiveMoonNpcs
        {
            get
            {
                PruneActive();
                return activeMoonNpcs.Count;
            }
        }

        /// <summary>
        /// Snapshot of the live moon NPCs — neutral + hostile — for
        /// NpcSpawner.GetLiveNpcs() (target lock / turrets /
        /// missiles). Pruned of nulls and dead entries; a fresh list
        /// each call, so callers may iterate it freely.
        /// </summary>
        public List<NpcAI> GetLiveMoonNpcs()
        {
            PruneActive();
            List<NpcAI> live = new List<NpcAI>(activeMoonNpcs.Count);
            for (int i = 0; i < activeMoonNpcs.Count; i++)
            {
                NpcAI npc = activeMoonNpcs[i];
                if (npc != null && npc.CurrentState != NpcState.Dead)
                {
                    live.Add(npc);
                }
            }
            return live;
        }

        /// <summary>
        /// 2026-12-01 (Jesse): hide / restore every live moon NPC
        /// while the garage is open — the hangar sits in the live
        /// world, so a rover driving past the moon pad would otherwise
        /// be visible inside it. Visibility only (see the field
        /// comment). Idempotent. Called by GarageUI.OpenGarage /
        /// CloseGarage. Own list only — NpcSpawner.GetLiveNpcs()
        /// includes the moon NPCs for targeting, but it must not hide
        /// them or they would be double-tracked.
        /// </summary>
        public void SetGarageHidden(bool hidden)
        {
            if (hidden == garageHidden)
            {
                return;
            }
            garageHidden = hidden;
            if (hidden)
            {
                PruneActive();
                for (int i = 0; i < activeMoonNpcs.Count; i++)
                {
                    HideNpcRenderers(activeMoonNpcs[i]);
                }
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
        /// Switches one moon NPC's renderers off and records the ones
        /// that were on. No-op for a null or dead NPC. Also called by
        /// SpawnMoonNpc for rovers created while the garage is open.
        /// </summary>
        private void HideNpcRenderers(NpcAI npc)
        {
            if (npc == null || npc.CurrentState == NpcState.Dead)
            {
                return;
            }
            Renderer[] renderers = npc.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].enabled)
                {
                    garageHiddenRenderers.Add(renderers[i]);
                    renderers[i].enabled = false;
                }
            }
        }

        private sealed class PendingRespawn
        {
            public float DueTime;
            public VehicleId Vehicle;
            public float LoopRadius;
            public float LoopSpeed;
            public int Attempts;
        }

        /// <summary>
        /// Creates the spawner GameObject when the scene has none
        /// (same pattern as NpcSpawner.Ensure / MoonTraffic.Ensure).
        /// Idempotent; the coordinator wires this call in.
        /// </summary>
        public static void Ensure()
        {
            if (Instance != null)
            {
                return;
            }
            GameObject go = new GameObject("MoonNpcSpawner");
            go.AddComponent<MoonNpcSpawner>();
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
            MoonNpcSpawner current;
            if (s_instances.TryGetValue(World, out current) && current == this)
            {
                s_instances.Remove(World);
            }
        }

        private void Update()
        {
            checkTimer -= Time.deltaTime;
            if (checkTimer > 0f)
            {
                return;
            }
            checkTimer = 0.5f;

            float now = Time.time;
            bool present = PlayerNearMoon();

            if (!present)
            {
                // Player left the moon: the whole population goes
                // quietly — no explosion, no police, no respawn
                // queue — and any pending respawns are dropped.
                if (activeMoonNpcs.Count > 0 || pendingRespawns.Count > 0)
                {
                    ClearPopulation();
                }
                return;
            }

            for (int i = pendingRespawns.Count - 1; i >= 0; i--)
            {
                PendingRespawn pending = pendingRespawns[i];
                if (now < pending.DueTime)
                {
                    continue;
                }

                pendingRespawns.RemoveAt(i);
                GameObject spawned = null;
                try
                {
                    spawned = SpawnMoonNpc(
                        pending.Vehicle, pending.LoopRadius, pending.LoopSpeed);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[MoonNpcSpawner] Respawn build failed: " + e.Message);
                }
                if (spawned == null && pending.Attempts < 3)
                {
                    // A failed build used to eat the respawn
                    // outright. Re-queue it; give up after 3 tries
                    // so a permanently broken vehicle cannot spin
                    // the queue forever (NpcSpawner pattern).
                    pending.Attempts++;
                    pending.DueTime = now + 5f;
                    pendingRespawns.Add(pending);
                }
            }

            // Full population on arrival — but never on top of a
            // pending respawn: if the list is empty because every
            // rover was destroyed, the pending entries refill it
            // one by one instead of duplicating it.
            if (activeMoonNpcs.Count == 0 && pendingRespawns.Count == 0)
            {
                SpawnAll();
            }
        }

        /// <summary>
        /// Spawns the full moon population: 5 rovers + 2 haulers on
        /// the ambient loops. Each build is guarded so one bad
        /// vehicle cannot abort the batch (NpcSpawner pattern).
        /// </summary>
        public void SpawnAll()
        {
            System.Random rng = new System.Random(20261130);
            int spawned = 0;
            for (int i = 0; i < RoverLoopRadii.Length; i++)
            {
                float speed = 3.5f + (float)rng.NextDouble() * 2.5f;
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                if (SpawnMoonNpc(VehicleId.MoonRover, RoverLoopRadii[i], speed, angle) != null)
                {
                    spawned++;
                }
            }
            for (int i = 0; i < HaulerLoopRadii.Length; i++)
            {
                float speed = 2.5f + (float)rng.NextDouble() * 0.5f;
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                if (SpawnMoonNpc(VehicleId.MoonHauler, HaulerLoopRadii[i], speed, angle) != null)
                {
                    spawned++;
                }
            }
            if (spawned < MoonNpcCount)
            {
                Debug.LogWarning("[MoonNpcSpawner] Moon population short: "
                    + spawned + " of " + MoonNpcCount + " NPCs spawned.");
            }
        }

        /// <summary>
        /// Spawns one moon NPC rover on its loop: the REAL rover
        /// model via the vehicle builder path (same mesh/materials
        /// as the drivable rover), NpcAI in moon mode, Terran
        /// faction (lunar station crew) — VosskEmpire on the Vossk
        /// moon (Jesse: only Vossk NPCs in the Vossk world).
        /// Returns null when the vehicle could not be built.
        /// </summary>
        public GameObject SpawnMoonNpc(VehicleId id, float loopRadius, float loopSpeed)
        {
            return SpawnMoonNpc(id, loopRadius, loopSpeed,
                UnityEngine.Random.Range(0f, Mathf.PI * 2f));
        }

        private GameObject SpawnMoonNpc(VehicleId id, float loopRadius, float loopSpeed, float angle)
        {
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(id, false);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MoonNpcSpawner] Build failed for moon NPC vehicle " + id + " (skipped): " + e.Message);
                return null;
            }
            if (npcObject == null)
            {
                return null;
            }

            npcObject.name = "MoonNPC_" + id.ToString() + "_" + activeMoonNpcs.Count;
            Vector3 plainCentre = new Vector3(
                SpaceEnvironment.MoonCentreFor(World).x,
                SpaceEnvironment.MoonTopY,
                SpaceEnvironment.MoonCentreFor(World).z);
            Vector3 spawnPosition = new Vector3(
                plainCentre.x + Mathf.Cos(angle) * loopRadius,
                0f,
                plainCentre.z + Mathf.Sin(angle) * loopRadius);
            spawnPosition.y = SpaceEnvironment.MoonSurfaceY(spawnPosition.x, spawnPosition.z);
            npcObject.transform.position = spawnPosition;
            // Face along the loop tangent, like the ambient rovers did.
            float yaw = Mathf.Atan2(-Mathf.Sin(angle), Mathf.Cos(angle)) * Mathf.Rad2Deg;
            npcObject.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
            {
                npcAI = npcObject.AddComponent<NpcAI>();
            }

            // 2026-11-30 (Jesse): moon rovers have no source-game
            // hull (PROPOSED stats) → the 3000 fallback, same as
            // every other garage vehicle.
            float playerMaxHealth = PlayerMaxHealth();
            npcAI.Setup(spawnPosition, false, false, id,
                NpcAI.HullForNpcVehicle(id),
                NpcAI.HostileDamageFraction * playerMaxHealth,
                true, loopRadius, loopSpeed);
            // 2026-12-06 (build #191): dark glow — the moon is
            // always dark (space ambient), so a rover's glow
            // never toggles off. Moon rovers never had the #181
            // Void glow (separate spawner).
            npcAI.ApplyDarkGlow(World);
            // Lunar station crew — Terran Federation on the Terran
            // moon, VosskEmpire on the Vossk moon (Jesse: only Vossk
            // NPCs in the Vossk world). The faction dresses the
            // marker/tracer only: a destroyed moon rover costs no
            // standing (see OnMoonNpcDestroyed) — and a destroyed
            // VOSSK moon rover does NOT trigger the Vossk ground
            // retaliation either (2026-12-02, build 18 judgment call:
            // the moon mirrors the Terran moon exemption — no police,
            // no standing, no retaliation. One-word change to wire
            // it if Jesse wants moon kills to count).
            npcAI.SetFaction(World == WorldId.Vossk ? FactionId.VosskEmpire : FactionId.TerranFederation);
            npcAI.OwningMoonSpawner = this;
            activeMoonNpcs.Add(npcAI);
            if (garageHidden)
            {
                HideNpcRenderers(npcAI);
            }
            return npcObject;
        }

        /// <summary>
        /// Called by NpcAI.Die for a moon NPC. Removes it and
        /// schedules a fresh neutral replacement 20 s later —
        /// but only while the player is still near the moon
        /// (Update drops the entry if the player left). No police,
        /// no faction standing: destroying a moon rover is not a
        /// crime the ground rules know about.
        /// </summary>
        public void OnMoonNpcDestroyed(NpcAI npc)
        {
            if (npc == null)
            {
                return;
            }

            activeMoonNpcs.Remove(npc);
            ScheduleRespawn(npc);
        }

        /// <summary>
        /// Called by NpcAI.Despawn for a moon NPC. Removes it with
        /// no respawn — moon despawns only ever happen when the
        /// population is being cleared, and the respawn queue is
        /// dropped with it.
        /// </summary>
        public void OnMoonNpcDespawned(NpcAI npc)
        {
            if (npc == null)
            {
                return;
            }

            activeMoonNpcs.Remove(npc);
        }

        private void ScheduleRespawn(NpcAI npc)
        {
            if (!PlayerNearMoon())
            {
                return;
            }

            // The loop is a property of the NPC, not the vehicle id:
            // read it back from the dead rover so its replacement
            // drives the same loop. NpcAI keeps the loop radius /
            // speed private, so the respawn re-derives them from
            // the rover's distance to the plain centre and the
            // ambient speed band for its kind instead.
            Vector3 plainCentre = new Vector3(
                SpaceEnvironment.MoonCentreFor(World).x,
                SpaceEnvironment.MoonTopY,
                SpaceEnvironment.MoonCentreFor(World).z);
            Vector3 flat = npc.transform.position - plainCentre;
            flat.y = 0f;
            float radius = Mathf.Clamp(flat.magnitude, 62f, 118f);
            float speed = npc.Vehicle == VehicleId.MoonHauler
                ? UnityEngine.Random.Range(2.5f, 3f)
                : UnityEngine.Random.Range(3.5f, 6f);
            PendingRespawn pending = new PendingRespawn();
            pending.DueTime = Time.time + RespawnDelay;
            pending.Vehicle = npc.Vehicle;
            pending.LoopRadius = radius;
            pending.LoopSpeed = speed;
            pendingRespawns.Add(pending);
        }

        /// <summary>
        /// Player left the moon: destroy every moon NPC quietly
        /// (no explosion, no callbacks — this is leaving, not
        /// dying) and drop every pending respawn.
        /// </summary>
        private void ClearPopulation()
        {
            for (int i = activeMoonNpcs.Count - 1; i >= 0; i--)
            {
                NpcAI npc = activeMoonNpcs[i];
                if (npc != null)
                {
                    UnityEngine.Object.Destroy(npc.gameObject);
                }
            }
            activeMoonNpcs.Clear();
            pendingRespawns.Clear();
        }

        private void PruneActive()
        {
            activeMoonNpcs.RemoveAll(delegate (NpcAI npc) { return npc == null; });
        }

        /// <summary>
        /// True while the player vehicle is on or near the moon:
        /// horizontal distance to the moon's vertical axis within
        /// PresenceRadius. No player vehicle yet (or none at all)
        /// counts as absent — the population only exists for a
        /// player who is actually there.
        /// </summary>
        private bool PlayerNearMoon()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return false;
            }

            Vector3 playerPosition = gm.PlayerVehicle.transform.position;
            Vector3 moon = SpaceEnvironment.MoonCentreFor(World);
            float dx = playerPosition.x - moon.x;
            float dz = playerPosition.z - moon.z;
            return dx * dx + dz * dz <= PresenceRadius * PresenceRadius;
        }

        // Copies of NpcSpawner's helpers (same formulas — hostile
        // damage is 2% of the player's max HP per shot). Kept
        // as copies, not shared, because the ground spawner owns
        // its own counts and this spawner must never touch them.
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
