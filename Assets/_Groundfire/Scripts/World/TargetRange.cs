// TargetRange.cs — Groundfire (build #46, Jesse 2026-12-02):
// Target practice range — three stationary NPCs per homeworld that do
// not move, never fire back, and respawn a few seconds after being
// destroyed.
//
// STANDING RULE (Jesse, 2026-12-02): anything added in one world goes
// in EVERY world unless he explicitly says it is just for that world.
// The range is in Terran AND Vossk — same spot, Vossk = Terran +
// 20,000 m X (WorldData.WorldOffsetX), position-routed like every
// other world copy. A future homeworld gets its range the same way.
//
// THE RANGE: centre (1800, -300) in the open Savanna east of Iron
// Flats — on land, ~1200 m from the nearest town, ~1150 m from the
// road triangle, under no station, reachable by driving and flying.
// Three hover targets 25 m above the terrain (ground weapons can hit
// them, air weapons can too), 60–100 m apart, facing west toward the
// towns (the likely approach):
//   slot 0 — Betty  (GoF2 ship 0, Midorian, hull 950)  at (-60, 0)
//   slot 1 — Badger (GoF2 ship 3, Midorian, hull 1350) at (+60, -40)
//   slot 2 — Teneta (GoF2 ship 1, Terran,   hull 1920) at (+60, +40)
// All three are GoF2 ships with source-game hulls
// (NpcAI.HullForNpcVehicle) and the normal shield/armour pools, so
// they feel like real ships and their health bars drain like any
// NPC's — light / medium / heavy, in that order from the west.
//
// PRACTICE DUMMIES, NOT TRAFFIC: the targets are NpcAI (never
// RaiderAI), flagged IsPracticeTarget (see NpcAI.MarkPracticeTarget).
// They never move (NpcAI holds the hover point), never fire, never
// turn hostile, never trigger a police response, never trigger Vossk
// retaliation, and their destruction costs no faction standing and
// counts toward NO bounty or mission — bounties only ever count
// RaiderAI deaths (MissionManager.OnRaiderKilled, called from
// RaiderAI only), and a practice death never reaches NpcSpawner at
// all (NpcAI.Die routes it here instead). Farming them completes
// nothing. They are also outside the traffic spawner's lists, so
// they never count toward the 40-NPC cap, never far-despawn, and
// never enter the traffic respawn queue.
//
// LIFECYCLE: one instance per world, same Ensure / EnsureVossk /
// presence-gate pattern as NpcSpawner (Terran ungated, Vossk only
// while the player is in the Vossk world; leaving clears the
// population quietly, MoonNpcSpawner pattern). The range spawns its
// three targets on first Update; a destroyed target's slot respawns
// a replacement at the same spot after RespawnDelaySeconds.
// GameManager.Start calls TargetRange.Ensure(); the Vossk build
// calls TargetRange.EnsureVossk().
//
// FINDABLE: the range is a DEST picker entry ("Target Range" /
// "Target Range — Vossk", TargetLockSystem — a synthetic Ground
// destination like the mine exit, dock=false so no garage ever
// opens there), a dot on the world map (WorldMapUI), and the three
// targets carry the normal NPC markers + health bars.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public class TargetRange : MonoBehaviour
    {
        /// <summary>Three targets per world, always.</summary>
        public const int TargetCount = 3;

        /// <summary>Seconds between a target's destruction and its
        /// replacement spawning at the same spot.</summary>
        public const float RespawnDelaySeconds = 5f;

        /// <summary>Hover height above the terrain at each slot, so
        /// both ground and air weapons can hit the targets.</summary>
        public const float HoverHeight = 25f;

        /// <summary>Range centre, Terran-local (x, z). Open Savanna
        /// east of Iron Flats: on land, ~1200 m from the nearest town
        /// (Iron Flats 600, -500), ~1150 m from the road triangle
        /// (its east edge is x 600), under no station. Vossk =
        /// this + WorldOffsetX (20,000 m).</summary>
        public static readonly Vector2 RangeCentreLocal = new Vector2(1800f, -300f);

        /// <summary>The three targets, west to east: light, medium,
        /// heavy (source-game hulls — see the file header).</summary>
        private static readonly VehicleId[] SlotVehicles = new VehicleId[]
        {
            VehicleId.Gof2Betty,
            VehicleId.Gof2Badger,
            VehicleId.Gof2Teneta,
        };

        /// <summary>Slot offsets from the range centre (x, z), in
        /// metres. Slot 0 sits west (first seen on approach from the
        /// towns); slots 1–2 sit east, 80 m apart north/south.</summary>
        private static readonly Vector2[] SlotOffsets = new Vector2[]
        {
            new Vector2(-60f, 0f),
            new Vector2(60f, -40f),
            new Vector2(60f, 40f),
        };

        /// <summary>Yaw the targets face: west (270°), toward the
        /// towns — the likely approach direction.</summary>
        private const float TargetYawDeg = 270f;

        /// <summary>Range centre for a world, on the terrain
        /// (y = sampled ground height). Used by the DEST entry and
        /// the world-map dot, so the map can never disagree with
        /// the world.</summary>
        public static Vector3 RangeCentreFor(WorldId world)
        {
            float x = RangeCentreLocal.x + WorldData.WorldOffsetFor(world);
            float z = RangeCentreLocal.y;
            return new Vector3(x, TerrainGenerator.SampleHeight(x, z), z);
        }

        /// <summary>Hover position of one slot (for verification and
        /// the world-map dot math). y = sampled ground + hover.</summary>
        public static Vector3 TargetPositionFor(WorldId world, int slot)
        {
            Vector2 offset = SlotOffsets[slot];
            float x = RangeCentreLocal.x + offset.x + WorldData.WorldOffsetFor(world);
            float z = RangeCentreLocal.y + offset.y;
            return new Vector3(x, TerrainGenerator.SampleHeight(x, z) + HoverHeight, z);
        }

        private static readonly Dictionary<WorldId, TargetRange> s_instances =
            new Dictionary<WorldId, TargetRange>();

        private static WorldId s_createWorld = WorldId.Terran;

        public static TargetRange Instance
        {
            get { return InstanceFor(WorldId.Terran); }
        }

        public static TargetRange InstanceFor(WorldId world)
        {
            TargetRange range;
            if (s_instances.TryGetValue(world, out range))
            {
                return range;
            }
            return null;
        }

        public static void Ensure()
        {
            if (Instance != null)
            {
                return;
            }

            GameObject go = new GameObject("TargetRange");
            go.AddComponent<TargetRange>();
        }

        public static void EnsureVossk()
        {
            if (InstanceFor(WorldId.Vossk) != null)
            {
                return;
            }
            s_createWorld = WorldId.Vossk;
            GameObject go = new GameObject("TargetRangeVossk");
            go.AddComponent<TargetRange>();
        }

        /// <summary>Called by NpcAI.Die when a practice target is
        /// destroyed. Finds the range that owns it (by the target's
        /// world) and starts that slot's respawn timer. Never spawns
        /// inside the callback — the Update poll does the spawn.</summary>
        public static void OnPracticeTargetDestroyed(NpcAI npc)
        {
            if (npc == null)
            {
                return;
            }

            TargetRange range = InstanceFor(
                WorldData.WorldForX(npc.transform.position.x));
            if (range != null)
            {
                range.OnTargetDestroyed(npc);
            }
        }

        /// <summary>Which world's range this instance runs.</summary>
        public WorldId World { get; private set; }

        private struct Slot
        {
            public NpcAI npc;
            public float respawnAt;
        }

        private Slot[] slots = new Slot[TargetCount];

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
            TargetRange current;
            if (s_instances.TryGetValue(World, out current) && current == this)
            {
                s_instances.Remove(World);
            }
        }

        private void Update()
        {
            // Presence gate (same rule as NpcSpawner's Vossk gate):
            // the Vossk range only exists while the player is in the
            // Vossk world. Leaving clears it quietly (no explosion,
            // no callbacks — this is leaving, not dying) and the
            // respawn timers reset, so returning re-spawns a fresh
            // three. The Terran instance is ungated, as before.
            if (World == WorldId.Vossk)
            {
                if (GameManager.CurrentWorld != WorldId.Vossk)
                {
                    if (HasLiveTargets() || HasPendingRespawns())
                    {
                        ClearRange();
                    }
                    return;
                }
            }

            float now = Time.time;
            for (int i = 0; i < TargetCount; i++)
            {
                if (slots[i].npc == null && now >= slots[i].respawnAt)
                {
                    SpawnSlot(i);
                }
            }
        }

        private bool HasLiveTargets()
        {
            for (int i = 0; i < TargetCount; i++)
            {
                if (slots[i].npc != null)
                {
                    return true;
                }
            }
            return false;
        }

        private bool HasPendingRespawns()
        {
            for (int i = 0; i < TargetCount; i++)
            {
                if (slots[i].npc == null && slots[i].respawnAt > 0f)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Destroy every live target quietly (no explosion,
        /// no Die callbacks — Destroy on the GameObject never calls
        /// NpcAI.Die, and NpcAI.OnDestroy only unregisters the health
        /// bars) and reset the timers, so the next presence spawns a
        /// fresh three.</summary>
        private void ClearRange()
        {
            for (int i = 0; i < TargetCount; i++)
            {
                if (slots[i].npc != null)
                {
                    Destroy(slots[i].npc.gameObject);
                    slots[i].npc = null;
                }
                slots[i].respawnAt = 0f;
            }
        }

        private void OnTargetDestroyed(NpcAI npc)
        {
            for (int i = 0; i < TargetCount; i++)
            {
                if (slots[i].npc == npc)
                {
                    slots[i].npc = null;
                    slots[i].respawnAt = Time.time + RespawnDelaySeconds;
                    return;
                }
            }
        }

        private void SpawnSlot(int index)
        {
            VehicleId id = SlotVehicles[index];
            Vector3 hoverPos = TargetPositionFor(World, index);
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(id, false);
            }
            catch (Exception e)
            {
                // A vehicle whose build throws must never hot-loop
                // the spawn: log and retry in 1 s (same shape as
                // NpcSpawner.SpawnOne's skip-and-retry).
                Debug.LogWarning("[TargetRange] Build failed for target " + id
                    + " (retrying): " + e.Message);
                slots[index].respawnAt = Time.time + 1f;
                return;
            }
            if (npcObject == null)
            {
                slots[index].respawnAt = Time.time + 1f;
                return;
            }

            npcObject.name = "TargetRange_" + id.ToString();
            npcObject.transform.position = hoverPos;
            npcObject.transform.rotation = Quaternion.Euler(0f, TargetYawDeg, 0f);

            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
            {
                npcAI = npcObject.AddComponent<NpcAI>();
            }

            // Same build path as NpcSpawner.SpawnOne (source-game
            // hull, hostile-damage fraction for the unused
            // damagePerShot — a practice target never fires), then
            // the practice flag: it holds this hover point, never
            // provokes, never turns hostile (see NpcAI).
            // Faction follows the world (Vossk = only Vossk NPCs).
            npcAI.Setup(hoverPos, true, false, id,
                NpcAI.HullForNpcVehicle(id),
                NpcAI.HostileDamageFraction * PlayerMaxHealth());
            npcAI.SetFaction(World == WorldId.Vossk
                ? FactionId.VosskEmpire
                : FactionId.TerranFederation);
            npcAI.MarkPracticeTarget();
            // 2026-12-06 (build #191): dark glow — a practice
            // target at night reads against the dark ground.
            npcAI.ApplyDarkGlow(World);
            slots[index].npc = npcAI;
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
