// RaiderSpawner.cs — Groundfire (Android-only vertical slice)
// Spawns and tracks raiders at the DESIGN.md section 1 spawn points,
// capped at 6 active, respawning 20 s after one dies at a different
// spawn point. Also spawns the tougher story raider for StoryManager
// mission 6 (Vex — Mammoth-class) via SpawnVex(Vector3).
// 2026-11-30 (Jesse): raider hull comes from the NPC hull hierarchy
// (NpcAI.HullForNpcVehicle) — the Duster and the Mammoth have no
// source-game hull, so both land on the 3000 fallback. The old
// invented values (60 normal / 300 Vex) are gone.
//
// Android scope (DESIGN.md, scope change 2026-11-27): this script reads
// NO input, contains NO platform checks, NO desktop key hints and NO
// #if UNITY_ANDROID / #if UNITY_EDITOR branches. It is input-agnostic;
// touch is the primary input path and lives in MobileControls +
// InputProvider (W4 / W1). The InputProvider keyboard path being wrapped
// in #if UNITY_EDITOR is W1's file, not this one — see DEVIATIONS.md.

using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public class RaiderSpawner : MonoBehaviour
    {
        public static RaiderSpawner Instance { get; private set; }

        public const int MaxActiveRaiders = 6;
        public const int MinInitialRaiders = 4;
        public const int MaxInitialRaiders = 6;
        public const float MinSpawnDistanceFromPlayer = 150f;
        public const float RespawnDelay = 20f;

        // DESIGN.md section 1 raider spawn points (x, z; y sampled from terrain).
        // 2026-11-30 (Jesse: new regions): one point per new town area, on land
        // and ~200 m off the town centre — off the connector-road centreline,
        // like the desert points — so the five new regions carry the same
        // hostile ground population as the desert instead of none at all.
        // (WorldData.RaiderSpawnPoints in Core/Enums.cs holds the same 4 desert
        // points but is read by nothing; this array is the live one.)
        public static readonly Vector3[] SpawnPoints = new Vector3[]
        {
            new Vector3(-200f, 0f, -200f),
            new Vector3(300f, 0f, 100f),
            new Vector3(-300f, 0f, 300f),
            new Vector3(150f, 0f, -650f),
            // Timberfall (Forest) — NW of the town centre.
            new Vector3(-2150f, 0f, 180f),
            // Goldfield (Savanna) — SE of the town centre.
            new Vector3(2180f, 0f, -160f),
            // Canopy (Jungle) — NE of the town centre.
            new Vector3(170f, 0f, 2180f),
            // Frostholm (Winter) — SW of the town centre.
            new Vector3(-2180f, 0f, 1830f),
            // Stonepeak (Mountains) — NE of the town centre.
            new Vector3(2160f, 0f, 2170f)
        };

        private readonly List<RaiderAI> activeRaiders = new List<RaiderAI>();
        private readonly List<PendingRespawn> pendingRespawns = new List<PendingRespawn>();
        private bool initialSpawnDone;

        // 2026-12-01 (Jesse): no outside vehicles visible inside the
        // hangar — while the garage is open every live raider has its
        // renderers switched off, and they are switched back on
        // exactly when the garage closes. Visibility only (same shape
        // as NpcSpawner): the AI keeps running, nothing is despawned
        // or respawned. Only renderers that were on are recorded;
        // new spawns during the visit (respawn queue, Vex) are hidden
        // at once by the spawn methods below.
        private readonly List<Renderer> garageHiddenRenderers = new List<Renderer>();
        private bool garageHidden;

        public int ActiveRaiders
        {
            get
            {
                PruneActive();
                return activeRaiders.Count;
            }
        }

        /// <summary>Live hostile ground raiders for the auto-turret
        /// target scan (2026-11-30, Jesse: turrets didn't fire while
        /// driving — the ground's hostile population lives here as
        /// RaiderAI, not in NpcSpawner's NpcAI list, so the turret
        /// never saw them). Dead raiders remove themselves via
        /// OnRaiderDestroyed; the state check covers the frame
        /// between death and removal. Returns a fresh list.</summary>
        public List<RaiderAI> GetLiveRaiders()
        {
            PruneActive();
            List<RaiderAI> live = new List<RaiderAI>();
            for (int i = 0; i < activeRaiders.Count; i++)
            {
                RaiderAI raider = activeRaiders[i];
                if (raider == null || raider.CurrentState == RaiderState.Dead)
                {
                    continue;
                }
                live.Add(raider);
            }
            return live;
        }

        /// <summary>
        /// 2026-12-01 (Jesse): hide / restore every live raider while
        /// the garage is open — the hangar sits in the live world, so
        /// a raider driving past would otherwise be visible inside it.
        /// Visibility only (see the field comment). Idempotent.
        /// Called by GarageUI.OpenGarage / CloseGarage.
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
                for (int i = 0; i < activeRaiders.Count; i++)
                {
                    HideRaiderRenderers(activeRaiders[i]);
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
        /// Switches one raider's renderers off and records the ones
        /// that were on. No-op for a null or dead raider. Also called
        /// by the spawn methods below for raiders created while the
        /// garage is open.
        /// </summary>
        private void HideRaiderRenderers(RaiderAI raider)
        {
            if (raider == null || raider.CurrentState == RaiderState.Dead)
            {
                return;
            }
            Renderer[] renderers = raider.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].enabled)
                {
                    garageHiddenRenderers.Add(renderers[i]);
                    renderers[i].enabled = false;
                }
            }
        }

        /// <summary>v6: battle-music check — true if any live raider is
        /// within range (metres, horizontal) of a position. Used by
        /// AudioManager to raise the music to battle volume.</summary>
        public bool AnyRaiderWithin(Vector3 position, float range)
        {
            PruneActive();
            float rangeSq = range * range;
            for (int i = 0; i < activeRaiders.Count; i++)
            {
                RaiderAI raider = activeRaiders[i];
                if (raider == null)
                {
                    continue;
                }
                Vector3 d = raider.transform.position - position;
                d.y = 0f;
                if (d.sqrMagnitude <= rangeSq)
                {
                    return true;
                }
            }
            return false;
        }

        private sealed class PendingRespawn
        {
            public float DueTime;
            public int ExcludePointIndex;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Update()
        {
            if (pendingRespawns.Count == 0)
            {
                return;
            }

            for (int i = pendingRespawns.Count - 1; i >= 0; i--)
            {
                PendingRespawn pending = pendingRespawns[i];
                if (Time.time < pending.DueTime)
                {
                    continue;
                }

                pendingRespawns.RemoveAt(i);
                // 2026-12-05 (build #149 — Void homeworld): NO
                // raiders in Void. The raider population is a
                // single global singleton with Terran-only spawn
                // points (Duster / Mammoth ground vehicles) — it
                // has no per-world population to re-skin, and a
                // Duster / Mammoth in Void would violate Jesse's
                // "ONLY Void ships" rule for the world. While the
                // player is in Void the respawn is DEFERRED, not
                // dropped (re-queued +5 s, the same shape as the
                // at-cap path), so the Terran population resumes
                // on return. The Void world's hostile ground
                // population is already covered by the 50 hostile
                // Void ground NPCs (incl. 12 drive-only) — no gap
                // in gameplay. Terran/Vossk behaviour is unchanged
                // (the churn of Terran raiders spawning 20 km from
                // a Vossk player is pre-existing, not touched here).
                // 2026-12-06 (build #186 — Martian Prime): same
                // deferral in Mars — the raider spawn points are
                // Terran positions, so a Mars raider would spawn
                // 60 km from the player and churn; the Mars
                // population already covers hostiles through the
                // NpcSpawner raider roll.
                if (GameManager.CurrentWorld == WorldId.Void
                    || GameManager.CurrentWorld == WorldId.VoidBoss
                    || GameManager.CurrentWorld == WorldId.BlackHole
                    || GameManager.CurrentWorld == WorldId.Mars)
                {
                    pending.DueTime = Time.time + 5f;
                    pendingRespawns.Add(pending);
                    continue;
                }
                if (ActiveRaiders < MaxActiveRaiders)
                {
                    SpawnOne(pending.ExcludePointIndex);
                }
                else
                {
                    // At the cap: try again in 5 s instead of dropping the respawn.
                    pending.DueTime = Time.time + 5f;
                    pendingRespawns.Add(pending);
                }
            }
        }

        /// <summary>
        /// Spawns the opening population: 4–6 raiders. Safe to call once;
        /// repeat calls are ignored.
        /// </summary>
        public void SpawnInitial()
        {
            if (initialSpawnDone)
            {
                return;
            }

            initialSpawnDone = true;
            int count = UnityEngine.Random.Range(MinInitialRaiders, MaxInitialRaiders + 1);
            for (int i = 0; i < count; i++)
            {
                SpawnOne();
            }
        }

        /// <summary>
        /// Spawns one normal raider at a spawn point at least 150 m from
        /// the player, avoiding excludePointIndex where possible.
        /// Returns null when the cap of 6 active raiders is reached or the
        /// vehicle could not be built.
        /// 2026-12-05 (build #149 — Void homeworld): returns null
        /// while the player is in Void — the safety net under the
        /// Update drain's deferral (no raider ever spawns in Void;
        /// see the drain comment for why). Vex is untouched: the
        /// story ambush only ever runs in Terran.
        /// 2026-12-06 (build #186 — Martian Prime): no raider
        /// ever spawns in Mars either (same reason — Terran spawn
        /// points, 60 km away).
        /// </summary>
        public GameObject SpawnOne(int excludePointIndex = -1)
        {
            if (GameManager.CurrentWorld == WorldId.Void
                || GameManager.CurrentWorld == WorldId.VoidBoss
                    || GameManager.CurrentWorld == WorldId.BlackHole
                || GameManager.CurrentWorld == WorldId.Mars)
            {
                return null;
            }
            if (ActiveRaiders >= MaxActiveRaiders)
            {
                return null;
            }

            int pointIndex;
            Vector3 basePoint = PickSpawnPoint(excludePointIndex, out pointIndex);
            Vector3 playerPosition = PlayerPosition();
            Vector3 spawnPosition = basePoint;

            float distanceToPlayer = FlatDistance(basePoint, playerPosition);
            if (distanceToPlayer < MinSpawnDistanceFromPlayer)
            {
                // No spawn point is far enough away (player near the middle
                // of the map): push the spawn out until it clears 150 m.
                Vector3 away = basePoint - playerPosition;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f)
                {
                    away = Vector3.forward;
                }

                away.Normalize();
                spawnPosition = basePoint + away
                    * (MinSpawnDistanceFromPlayer - distanceToPlayer + 20f);
            }

            spawnPosition += new Vector3(
                UnityEngine.Random.Range(-15f, 15f), 0f,
                UnityEngine.Random.Range(-15f, 15f));
            spawnPosition.y = TerrainGenerator.SampleHeight(spawnPosition.x, spawnPosition.z);

            GameObject raiderObject = VehicleBuilder.BuildVehicle(VehicleId.Duster, true);
            if (raiderObject == null)
            {
                return null;
            }

            raiderObject.name = "Raider";
            raiderObject.transform.position = spawnPosition;
            raiderObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);

            RaiderAI raiderAI = raiderObject.GetComponent<RaiderAI>();
            if (raiderAI == null)
            {
                raiderAI = raiderObject.AddComponent<RaiderAI>();
            }

            raiderAI.Setup(spawnPosition, pointIndex, false,
                NpcAI.HullForNpcVehicle(VehicleId.Duster));
            // 2026-12-06 (build #191): dark glow — a raider at
            // night reads against the dark ground (Terran-only).
            raiderAI.ApplyDarkGlow(WorldId.Terran);
            activeRaiders.Add(raiderAI);
            if (garageHidden)
            {
                HideRaiderRenderers(raiderAI);
            }
            return raiderObject;
        }

        /// <summary>
        /// Spawns Vex, the tougher story raider for StoryManager mission 6
        /// ("The Last Convoy"): Mammoth-class. The position is used
        /// exactly as given (story ambush point on the road) — the 150 m
        /// player-distance rule does NOT apply here. Vex counts toward
        /// ActiveRaiders but bypasses the 6-raider cap, and killing him
        /// does NOT schedule a normal respawn.
        /// </summary>
        public GameObject SpawnVex(Vector3 pos)
        {
            Vector3 spawnPosition = pos;
            spawnPosition.y = TerrainGenerator.SampleHeight(pos.x, pos.z);

            GameObject vexObject = VehicleBuilder.BuildVehicle(VehicleId.Mammoth, true);
            if (vexObject == null)
            {
                return null;
            }

            vexObject.name = "Vex";
            vexObject.transform.position = spawnPosition;
            vexObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);

            RaiderAI raiderAI = vexObject.GetComponent<RaiderAI>();
            if (raiderAI == null)
            {
                raiderAI = vexObject.AddComponent<RaiderAI>();
            }

            raiderAI.Setup(spawnPosition, -1, true,
                NpcAI.HullForNpcVehicle(VehicleId.Mammoth));
            // 2026-12-06 (build #191): dark glow — Vex at night
            // reads against the dark ground (Terran-only).
            raiderAI.ApplyDarkGlow(WorldId.Terran);
            activeRaiders.Add(raiderAI);
            if (garageHidden)
            {
                HideRaiderRenderers(raiderAI);
            }
            return vexObject;
        }

        /// <summary>
        /// Story campaign spawn (v548): a named hostile at an exact
        /// point in whatever world the player is in (bosses, wingmen
        /// and pirate battle raiders). Like SpawnVex it bypasses
        /// the ambient cap/world guards and never respawns; health is
        /// the caller's scaled value.
        /// </summary>
        public GameObject SpawnCampaignRaider(Vector3 pos, string name,
            float maxHealth, bool isBoss, VehicleId vehicleId)
        {
            Vector3 spawnPosition = pos;
            spawnPosition.y = TerrainGenerator.SampleHeight(pos.x, pos.z);
            // Cast build (Jesse): boss commanders and pirate
            // captains arrive in their own unique vehicle; the
            // caller passes the old default hull for wingmen and
            // ordinary raiders.
            GameObject raiderObject = VehicleBuilder.BuildVehicle(
                vehicleId, true);
            if (raiderObject == null)
            {
                return null;
            }
            raiderObject.name = name;
            raiderObject.transform.position = spawnPosition;
            raiderObject.transform.rotation = Quaternion.Euler(
                0f, UnityEngine.Random.Range(0f, 360f), 0f);
            RaiderAI raiderAI = raiderObject.GetComponent<RaiderAI>();
            if (raiderAI == null)
            {
                raiderAI = raiderObject.AddComponent<RaiderAI>();
            }
            raiderAI.Setup(spawnPosition, -1, true, maxHealth);
            raiderAI.ApplyDarkGlow(GameManager.CurrentWorld);
            activeRaiders.Add(raiderAI);
            if (garageHidden)
            {
                HideRaiderRenderers(raiderAI);
            }
            return raiderObject;
        }

        /// <summary>
        /// Called by RaiderAI.Die(). Removes the raider and schedules a
        /// replacement 20 s later at a different spawn point. Vex is
        /// never respawned by this path (story kill).
        /// </summary>
        public void OnRaiderDestroyed(RaiderAI raider)
        {
            if (raider == null)
            {
                return;
            }

            activeRaiders.Remove(raider);
            if (!raider.IsVex)
            {
                ScheduleRespawn(RespawnDelay, raider.SpawnPointIndex);
            }
        }

        /// <summary>
        /// Called by RaiderAI when a raider despawns after fleeing out to
        /// 300 m. No kill credit or rewards — but the population is still
        /// topped back up 20 s later at a different spawn point.
        /// </summary>
        public void OnRaiderDespawned(RaiderAI raider)
        {
            if (raider == null)
            {
                return;
            }

            activeRaiders.Remove(raider);
            if (!raider.IsVex)
            {
                ScheduleRespawn(RespawnDelay, raider.SpawnPointIndex);
            }
        }

        private void ScheduleRespawn(float delay, int excludePointIndex)
        {
            PendingRespawn pending = new PendingRespawn();
            pending.DueTime = Time.time + delay;
            pending.ExcludePointIndex = excludePointIndex;
            pendingRespawns.Add(pending);
        }

        private Vector3 PickSpawnPoint(int excludePointIndex, out int usedIndex)
        {
            Vector3 playerPosition = PlayerPosition();
            int bestIndex = 0;
            float bestDistance = -1f;

            // A few random tries: take the first point >= 150 m from the
            // player and not the excluded one; otherwise keep the farthest.
            for (int attempt = 0; attempt < 8; attempt++)
            {
                int index = UnityEngine.Random.Range(0, SpawnPoints.Length);
                if (index == excludePointIndex)
                {
                    continue;
                }

                float distance = FlatDistance(SpawnPoints[index], playerPosition);
                if (distance > bestDistance)
                {
                    bestDistance = distance;
                    bestIndex = index;
                }

                if (distance >= MinSpawnDistanceFromPlayer)
                {
                    usedIndex = index;
                    return SpawnPoints[index];
                }
            }

            usedIndex = bestIndex;
            return SpawnPoints[bestIndex];
        }

        private void PruneActive()
        {
            activeRaiders.RemoveAll(delegate (RaiderAI raider) { return raider == null; });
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

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
