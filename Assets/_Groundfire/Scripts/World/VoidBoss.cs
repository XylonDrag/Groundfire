using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Build #416 (staged v408, Jesse 2026-12-19): the Void Boss
    /// system. One space station (a copy of the Void station mesh
    /// and hangar), no planet, no gates, and ONE NPC — the Void
    /// Dragon Boss Ship (Jesse's model, credited Jesse / Made by
    /// Jesse). The station cannot be docked until the boss is
    /// defeated; after that it stocks everything. The boss has
    /// exactly 1,000,000 hit points, is agile and very fast, and
    /// fires very destructive pink lasers from its two eyes, its
    /// tail and two guns below its head. It must be destroyed in
    /// one single battle: leaving the system (only possible by
    /// Khador Drive, 100 Energy Cells each way) resets it to full
    /// health. Defeat is saved per slot.
    /// Numbers beyond Jesse's spec (speed, laser damage/cadence,
    /// ranges) are Jewel's calls, flagged in the build notes.
    /// </summary>
    public class VoidBoss : MonoBehaviour
    {
        public const float BossMaxHealth = 1000000f;
        public const int KhadorCellCost = 100;
        // Build #417 (Jesse): 10 respawning Void hostiles
        // guard the boss system alongside the boss.
        public const int HostileCount = 10;
        public const float HostileRespawnDelay = 20f;

        private static VoidBoss s_instance;
        private static bool s_defeated;
        private static bool s_gateBuilt;
        private static WorldId s_gateWorld = WorldId.Terran;
        private static GameObject s_bossGateRing;
        private static GameObject s_returnGateRing;
        private static bool s_saveSubscribed;
        private static NpcAI s_liveBoss;

        public static bool Defeated { get { return s_defeated; } }
        public static bool GateBuilt { get { return s_gateBuilt; } }
        public static WorldId GateWorld { get { return s_gateWorld; } }
        /// <summary>After the boss, the player chooses ONE
        /// destination on the Galaxy Map and the jump gate
        /// builds automatically (Jesse 2026-12-19).</summary>
        public static bool AwaitingGateChoice
        {
            get { return s_defeated && !s_gateBuilt; }
        }
        public static bool DockingLocked { get { return !s_defeated; } }
        public const string DockLockMessage =
            "DOCKING LOCKED — defeat the Void Dragon Boss first!";
        public static NpcAI LiveBoss { get { return s_liveBoss; } }

        private bool wasInSystem;
        private readonly List<NpcAI> hostiles =
            new List<NpcAI>();
        private readonly List<float> hostileRespawnTimers =
            new List<float>();
        private float volleyTimer;
        private readonly List<PendingBeam> pending =
            new List<PendingBeam>();
        private readonly List<BeamFx> beams = new List<BeamFx>();
        private int beamCursor;
        private float strafePhase;
        // Build #417 (Jesse): three beams at a time — each
        // volley fires this many of the five emitters,
        // rotating the start emitter so eyes, head guns and
        // tail all fire over successive volleys.
        public const int MaxBossBeamsAtOnce = 3;
        private int emitterCursor;

        private struct PendingBeam
        {
            public float atTime;
            public Vector3 aimPoint;
            public float damage;
        }

        private class BeamFx
        {
            public LineRenderer line;
            public float until;
        }

        // Laser anchors in boss-local metres (nose +Z), measured
        // from the converted model at its 450 m boss length
        // (build #417 Jesse: scale 5x, anchors x5):
        // two eyes, two guns below the jaw, tail fork centre.
        private static readonly Vector3[] Emitters =
        {
            new Vector3(33.4f, -39.5f, 180.55f),   // right eye
            new Vector3(-33.4f, -39.5f, 180.55f),  // left eye
            new Vector3(22.55f, -90.25f, 185.05f),  // gun below head R
            new Vector3(-22.55f, -90.25f, 185.05f), // gun below head L
            new Vector3(0f, -30.25f, -218.9f),     // tail
        };

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            Ensure();
            EnsureSaveSubscribed();
        }

        public static void Ensure()
        {
            if (s_instance != null) return;
            GameObject go = new GameObject("VoidBoss");
            s_instance = go.AddComponent<VoidBoss>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Destroy(gameObject);
                return;
            }
            s_instance = this;
            EnsureSaveSubscribed();
        }

        private static void EnsureSaveSubscribed()
        {
            if (s_saveSubscribed) return;
            s_saveSubscribed = true;
            GameManager.OnBuildSaveData += OnBuildSaveData;
            GameManager.OnApplySaveData += OnApplySaveData;
        }

        private static void OnBuildSaveData(SaveData data)
        {
            if (data == null) return;
            data.voidBossDefeated = s_defeated;
            data.voidBossGateBuilt = s_gateBuilt;
            data.voidBossGateWorld = (int)s_gateWorld;
        }

        private static void OnApplySaveData(SaveData data)
        {
            if (data == null) return;
            // Old saves: field absent -> false, boss alive.
            s_defeated = data.voidBossDefeated;
            s_gateBuilt = data.voidBossGateBuilt;
            s_gateWorld = (WorldId)data.voidBossGateWorld;
            DespawnBoss();
            if (s_instance != null) s_instance.DespawnHostiles();
            DestroyGateRings();
            if (s_instance != null) s_instance.wasInSystem = false;
        }

        public static void OnBossDefeated()
        {
            s_defeated = true;
            s_liveBoss = null;
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(
                    "VOID DRAGON BOSS DEFEATED — station docking "
                    + "unlocked, everything in stock! Open the "
                    + "Galaxy Map and choose any system: a jump "
                    + "gate to it will build automatically here.",
                    8f);
            }
        }

        /// <summary>Build #416 (Jesse 2026-12-19): after the
        /// boss is destroyed the player chooses any single
        /// jump-gate destination on the Galaxy Map and the
        /// gate builds AUTOMATICALLY — a two-way link between
        /// the Void Boss system and that system's jump gate.
        /// Saved per slot; one gate only.</summary>
        public static void BuildGateTo(WorldId destination)
        {
            if (!s_defeated || s_gateBuilt
                || destination == WorldId.VoidBoss)
            {
                return;
            }
            s_gateBuilt = true;
            s_gateWorld = destination;
            EnsureGateRings();
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(
                    "JUMP GATE BUILT from the boss ship\u2019s parts — Void Boss System now links "
                    + "to the " + GalaxyTravel.SystemFor(destination)
                    + " jump gate (" + GalaxyTravel.DisplayName(destination)
                    + "). Fly through the pink VOID BOSS GATE ring "
                    + "here to travel there, and back the same way "
                    + "— no Energy Cells needed.", 9f);
            }
        }

        private static void DestroyGateRings()
        {
            if (s_bossGateRing != null) Destroy(s_bossGateRing);
            if (s_returnGateRing != null) Destroy(s_returnGateRing);
            s_bossGateRing = null;
            s_returnGateRing = null;
        }

        // Rings build lazily in whichever space the player is
        // in, at current render positions (origin shifts move
        // scene roots with them afterwards).
        private static void EnsureGateRings()
        {
            if (!s_gateBuilt || !JumpGateSystem.IsInSpace) return;
            Material disc;
            if (GameManager.CurrentWorld == WorldId.VoidBoss
                && s_bossGateRing == null)
            {
                Vector3 pos = JumpGateSystem.StationPositionFor(
                        WorldId.VoidBoss)
                    + new Vector3(650f, 0f, 650f);
                JumpGateSystem.BuildGate(pos, 225f,
                    "VoidBossGate", false, out disc,
                    WorldId.VoidBoss, true, s_gateWorld);
                s_bossGateRing = GameObject.Find("VoidBossGate");
                DecorateGateWithBossParts(s_bossGateRing);
            }
            if (GameManager.CurrentWorld == s_gateWorld
                && s_returnGateRing == null)
            {
                Vector3 pos = JumpGateSystem.SystemGatePositionFor(
                        s_gateWorld)
                    + new Vector3(220f, 0f, 220f);
                JumpGateSystem.BuildGate(pos, 225f,
                    "VoidBossReturnGate", false, out disc,
                    s_gateWorld, true, WorldId.VoidBoss);
                s_returnGateRing =
                    GameObject.Find("VoidBossReturnGate");
                DecorateGateWithBossParts(s_returnGateRing);
            }
        }

        // Jesse 2026-12-19: the gate appears built from the
        // boss ship's parts — two Void Dragon hulls flank the
        // ring as its frame (visual only, no colliders).
        private static void DecorateGateWithBossParts(
            GameObject ring)
        {
            if (ring == null) return;
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject part = VehicleBuilder.BuildVehicle(
                    VehicleId.VoidDragonBossShip, false, true);
                part.name = "VoidBossGatePart";
                part.transform.SetParent(ring.transform, false);
                part.transform.localPosition =
                    new Vector3(side * 26f, 0f, 0f);
                part.transform.localRotation = Quaternion.Euler(
                    0f, side > 0 ? 90f : -90f, 0f);
                part.transform.localScale =
                    Vector3.one * 0.084f; // #417: hull 5x, gate visual same
                Collider[] colliders =
                    part.GetComponentsInChildren<Collider>();
                for (int i = 0; i < colliders.Length; i++)
                    colliders[i].enabled = false;
                VehicleController vc =
                    part.GetComponent<VehicleController>();
                if (vc != null) vc.enabled = false;
            }
        }

        private static void DespawnBoss()
        {
            if (s_liveBoss != null)
            {
                Destroy(s_liveBoss.gameObject);
                s_liveBoss = null;
            }
        }

        private void Update()
        {
            bool inSystem = GameManager.CurrentWorld
                    == WorldId.VoidBoss
                && JumpGateSystem.IsInSpace;
            if (inSystem && !wasInSystem)
            {
                SpaceEnvironment.EnsureVoidBoss();
                // Build #417 (Jesse): fill the 10 Void
                // hostiles, staggered so ten hull builds
                // never land on one frame.
                hostileRespawnTimers.Clear();
                for (int i = 0; i < HostileCount - hostiles.Count; i++)
                {
                    hostileRespawnTimers.Add(i * 0.3f);
                }
                if (!s_defeated && s_liveBoss == null)
                {
                    SpawnBoss();
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage(
                            "VOID DRAGON BOSS — 1,000,000 HP. Destroy "
                            + "it in one battle to unlock the "
                            + "station!", 6f);
                    }
                }
            }
            else if (!inSystem && wasInSystem)
            {
                // The hostiles despawn on leaving either way;
                // the boss resets only before the kill.
                DespawnHostiles();
                if (!s_defeated)
                {
                    // One single battle (Jesse): leaving before
                    // the kill resets the boss to full health.
                    DespawnBoss();
                    pending.Clear();
                }
            }
            wasInSystem = inSystem;
            EnsureGateRings();
            if (inSystem) UpdateHostiles(Time.deltaTime);
            if (!inSystem || s_liveBoss == null) return;
            DriveBoss(Time.deltaTime);
            FireLasers(Time.deltaTime);
            ResolvePending();
            UpdateBeams();
        }

        // Build #417 (Jesse): the 10 respawning Void
        // hostiles. Standard Void space-hostile recipe
        // (NpcSpawner.SpawnSpaceNpc's Void branch): weighted
        // Void ship pick, HullForNpcVehicle hull,
        // HostileDamageFraction of the player's max HP,
        // Voids faction, hostile on sight, space NPC. A
        // killed hostile respawns after HostileRespawnDelay
        // (the standard 20 s NPC respawn) at a fresh point
        // around the station, at least 250 m from the
        // player so one never pops in on top of them. They
        // guard the system before AND after the boss falls.
        private void UpdateHostiles(float dt)
        {
            for (int i = hostiles.Count - 1; i >= 0; i--)
            {
                NpcAI npc = hostiles[i];
                if (npc == null
                    || npc.CurrentState == NpcState.Dead)
                {
                    hostiles.RemoveAt(i);
                    hostileRespawnTimers.Add(HostileRespawnDelay);
                }
            }
            for (int i = hostileRespawnTimers.Count - 1; i >= 0; i--)
            {
                hostileRespawnTimers[i] -= dt;
                if (hostileRespawnTimers[i] <= 0f)
                {
                    hostileRespawnTimers.RemoveAt(i);
                    if (hostiles.Count < HostileCount)
                    {
                        SpawnHostile();
                    }
                }
            }
        }

        private void SpawnHostile()
        {
            VehicleId id = NpcSpawner.PickVoidShipId();
            GameObject go = VehicleBuilder.BuildVehicle(id, false);
            if (go == null) return;
            Vector3 station =
                JumpGateSystem.StationPositionFor(WorldId.VoidBoss);
            Vector3 playerPos = Vector3.zero;
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.PlayerVehicle != null)
            {
                playerPos = gm.PlayerVehicle.transform.position;
            }
            Vector3 spawn = station;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float angle = Random.value * 6.283f;
                float radius = Random.Range(500f, 900f);
                spawn = station + new Vector3(
                    Mathf.Cos(angle) * radius,
                    Random.Range(-120f, 120f),
                    Mathf.Sin(angle) * radius);
                if (Vector3.Distance(spawn, playerPos) >= 250f)
                {
                    break;
                }
            }
            go.transform.position = spawn;
            go.transform.rotation = Quaternion.Euler(
                0f, Random.Range(0f, 360f), 0f);
            NpcAI npc = go.GetComponent<NpcAI>();
            if (npc == null) npc = go.AddComponent<NpcAI>();
            float playerMaxHealth = gm != null
                && gm.PlayerVehicle != null
                && gm.PlayerVehicle.Data != null
                ? Mathf.Max(1f, gm.PlayerVehicle.Data.MaxHealth)
                : 100f;
            npc.Setup(spawn, true, false, id,
                NpcAI.HullForNpcVehicle(id),
                NpcAI.HostileDamageFraction * playerMaxHealth);
            npc.SetFaction(FactionId.Voids);
            npc.MarkSpaceNpc();
            npc.ApplyDarkGlow(WorldId.VoidBoss);
            npc.StartHostileOnSight();
            hostiles.Add(npc);
        }

        private void DespawnHostiles()
        {
            for (int i = 0; i < hostiles.Count; i++)
            {
                if (hostiles[i] != null)
                {
                    Destroy(hostiles[i].gameObject);
                }
            }
            hostiles.Clear();
            hostileRespawnTimers.Clear();
        }

        private void SpawnBoss()
        {
            Vector3 station =
                JumpGateSystem.StationPositionFor(WorldId.VoidBoss);
            Vector3 spawn = station + new Vector3(900f, 80f, 0f); // #417 450 m hull
            GameObject go = VehicleBuilder.BuildVehicle(
                VehicleId.VoidDragonBossShip, false);
            go.transform.position = spawn;
            NpcAI npc = go.AddComponent<NpcAI>();
            // damagePerShot is unused (VoidBoss drives its own
            // lasers); Setup gives health/lock/marker wiring.
            npc.Setup(spawn, true, false,
                VehicleId.VoidDragonBossShip, BossMaxHealth, 1f);
            npc.SetFaction(FactionId.Voids);
            npc.MarkVoidBoss();
            npc.MarkSpaceNpc();
            npc.StartHostileOnSight();
            // Exactly 1,000,000 HP total: no shield/armour pools on
            // top of the hull.
            VehicleHealth health = go.GetComponent<VehicleHealth>();
            if (health != null) health.SetPools(0f, 0f, true);
            s_liveBoss = npc;
            volleyTimer = 2.5f;
            strafePhase = Random.value * 6.283f;
        }

        // Agile, very fast (Jesse): strafing passes around the
        // player, tight turns, banking roll, leashed to the
        // station area. Speed/turn are Jewel's calls.
        private void DriveBoss(float dt)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null) return;
            Transform boss = s_liveBoss.transform;
            Vector3 playerPos = gm.PlayerVehicle.transform.position;
            Vector3 station =
                JumpGateSystem.StationPositionFor(WorldId.VoidBoss);
            strafePhase += dt * 0.55f;
            Vector3 toPlayer = playerPos - boss.position;
            float dist = toPlayer.magnitude;
            Vector3 side = Vector3.Cross(Vector3.up,
                toPlayer.normalized);
            // Desired point: sweep past the player clear of
            // the 450 m hull (build #417 5x), weaving.
            Vector3 anchor = playerPos
                + side * Mathf.Sin(strafePhase) * 320f
                + Vector3.up * (Mathf.Cos(strafePhase * 1.7f) * 90f);
            Vector3 desired = dist > 520f
                ? playerPos : anchor;
            // Leash: never stray far from the station.
            if (Vector3.Distance(boss.position, station) > 1200f)
            {
                desired = station + Vector3.up * 60f;
            }
            Vector3 dir = desired - boss.position;
            if (dir.sqrMagnitude < 1f) return;
            dir.Normalize();
            float speed = dist > 640f ? 118f : 92f;
            Quaternion look = Quaternion.LookRotation(dir);
            boss.rotation = Quaternion.Slerp(boss.rotation, look,
                Mathf.Clamp01(dt * 1.9f));
            boss.position += boss.forward * speed * dt;
            Vector3 p = boss.position;
            p.y = Mathf.Clamp(p.y, 140f, 620f); // #417 194.5 m tall hull
            boss.position = p;
        }

        // Very destructive pink lasers (Jesse) from eyes, tail
        // and the two guns below the head, staggered. Beams are
        // dodgeable: the hit resolves on arrival at the aim
        // point, so a hard manoeuvre shakes it off. Damage and
        // cadence are Jewel's calls: 4% of player max hull per
        // beam, one volley every ~1.6 s inside 340 m — three
        // beams at a time (Jesse, build #417), rotating which
        // three of the five emitters fire.
        private void FireLasers(float dt)
        {
            // Build #417 (Jesse): no relevant beams functional
            // inside the hangar.
            if (GarageUI.GarageOpen) return;
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null) return;
            volleyTimer -= dt;
            if (volleyTimer > 0f) return;
            Transform boss = s_liveBoss.transform;
            Vector3 playerPos = gm.PlayerVehicle.transform.position;
            float dist = Vector3.Distance(boss.position, playerPos);
            if (dist > 700f) // #417 450 m hull
            {
                volleyTimer = 0.3f;
                return;
            }
            volleyTimer = 1.6f;
            // Build #416 (Jesse): boss lasers were silent.
            AudioManager.PlayEnemyFire(
                VehicleId.VoidDragonBossShip, boss.position);
            Rigidbody rb =
                gm.PlayerVehicle.GetComponent<Rigidbody>();
            Vector3 playerVel = rb != null ? rb.linearVelocity
                : Vector3.zero;
            float travel = dist / 280f;
            float playerMax = gm.PlayerVehicle.Data != null
                ? gm.PlayerVehicle.Data.MaxHealth : 1000f;
            float damage = Mathf.Max(35f, playerMax * 0.04f);
            int beamCount = System.Math.Min(MaxBossBeamsAtOnce,
                Emitters.Length);
            for (int n = 0; n < beamCount; n++)
            {
                int i = (emitterCursor + n) % Emitters.Length;
                Vector3 muzzle = boss.TransformPoint(Emitters[i]);
                Vector3 aim = playerPos + playerVel * travel
                    + Random.insideUnitSphere * 3.5f;
                ShowBeam(muzzle, aim);
                pending.Add(new PendingBeam
                {
                    atTime = Time.time + travel + n * 0.05f,
                    aimPoint = aim,
                    damage = damage,
                });
            }
            emitterCursor = (emitterCursor + beamCount)
                % Emitters.Length;
        }

        private void ResolvePending()
        {
            GameManager gm = GameManager.Instance;
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (Time.time < pending[i].atTime) continue;
                PendingBeam shot = pending[i];
                pending.RemoveAt(i);
                if (gm == null || gm.PlayerVehicle == null) continue;
                float miss = Vector3.Distance(
                    gm.PlayerVehicle.transform.position,
                    shot.aimPoint);
                if (miss <= 9f)
                {
                    gm.PlayerVehicle.ApplyDamage(shot.damage);
                }
            }
        }

        private void ShowBeam(Vector3 from, Vector3 to)
        {
            BeamFx fx;
            if (beams.Count < 10)
            {
                GameObject go = new GameObject("VoidBossLaser");
                LineRenderer line = go.AddComponent<LineRenderer>();
                line.positionCount = 2;
                line.startWidth = 0.55f;
                line.endWidth = 0.30f;
                line.material = new Material(
                    Shader.Find("Sprites/Default"));
                line.startColor = new Color(1f, 0.25f, 0.85f, 0.95f);
                line.endColor = new Color(1f, 0.45f, 0.95f, 0.85f);
                fx = new BeamFx { line = line };
                beams.Add(fx);
            }
            else
            {
                fx = beams[beamCursor % beams.Count];
                beamCursor++;
            }
            fx.line.SetPosition(0, from);
            fx.line.SetPosition(1, to);
            fx.line.enabled = true;
            fx.until = Time.time + 0.22f;
        }

        private void UpdateBeams()
        {
            for (int i = 0; i < beams.Count; i++)
            {
                if (beams[i].line != null
                    && Time.time > beams[i].until)
                {
                    beams[i].line.enabled = false;
                }
            }
        }
    }
}
