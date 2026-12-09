// Groundfire — Water Home World coordinator — 2026-12-08 (build #266).
//
// The Water Home World is an ALL-WATER world at +300,000 m on X
// (WorldData.WaterOffsetX): the entire planet is water — no land,
// no roads, no ground towns, no mine, no stunt area, no Target
// Range. All 19 towns are underwater stations (TownIds 350-368,
// design §5.3), the sky/space is water blue around the 201° hue
// (#0E3042, sky, space, water, planet, nebula), built LAZILY on
// first travel — never at startup — behind LoadingScreen.Run, the
// same shape as KaamoWorld / VosskWorld / VoidWorld / MarsWorld /
// NivelianWorld.
//
// Build order (same step shape as KaamoWorld: try/catch,
// LastBuildError, flag only after success):
//   Tables      — verify the Water tables Worker A staged
//                 (WorldOffsetFor(Water) == 300,000 m, no ground
//                 towns) — a guard, not a builder
//                 (2026-12-08, build #266 — BUILT,
//                 VerifyWaterTables, private)
//   Towns       — the 19 underwater stations' hangar exteriors +
//                 clouds/stars (no ground towns, no sky station —
//                 the SkyStation slot is the Shoal station)
//                 (2026-12-08, build #266 — BUILT,
//                 TownBuilder.EnsureWater)
//   Ocean       — the ocean IS the world (no land mask) + flat
//                 -30,000 m seabed + fishing, water-blue water,
//                 plus the coral/kelp props (the only props a
//                 landless world has)
//                 (2026-12-08, build #266 — BUILT,
//                 OceanBuilder.EnsureWater +
//                 PropPlacer.EnsureWater)
//   Space       — space station "Coppolite" (the real GoF2
//                 station_009_terran mesh, base + emissive +
//                 lights_add, staged by Worker E) + return gate +
//                 the fifteen Water inter-world rings + planet
//                 + dock zone
//                 (2026-12-08, build #266 — BUILT,
//                 SpaceEnvironment.EnsureWater; no moon, no
//                 space creatures — Terran template decision,
//                 see BuildWater)
//   Stations    — the 19 underwater stations themselves
//                 (2026-12-08, build #266 — BUILT,
//                 OceanStations.EnsureWater)
//   JumpGate    — the Water ground gate + light column
//                 (2026-12-08, build #266 — BUILT,
//                 JumpGateSystem.EnsureWater)
//   NPCs        — Water roster (mixture roster, design #266 §6 —
//                 hostile + neutral water NPCs, 20 s respawn,
//                 Jesse, settled 2026-12-03)
//                 (2026-12-08, build #266 — BUILT,
//                 NpcSpawner.EnsureWater)
//   Creatures   — sea-only ambient population (build #306 —
//                 Jesse: same sea animals for every ocean world,
//                 CreatureSpawner.EnsureWater): fish/sharks/whales +
//                 Deep kinds + submersibles, same counts as Terran;
//                 no land animals, no birds, no sky kinds (sea-only,
//                 see AmbientCreatures.SpawnAll).
//   Khador      — verify Water is in GalaxyTravel.Homeworlds
//                 (the gate/travel graph Worker C + the Khador
//                 worker built) — a guard, not a builder
//                 (2026-12-08, build #266 — BUILT,
//                 VerifyKhadorWater, private)
// NOT built here, ever: no terrain (no land mesh, no
// FlattenNearRoads, no trench — TerrainGenerator has the
// WaterNoLand marker, no EnsureWater), no roads (RoadBuilder
// has the WaterNoLand marker, no EnsureWater), no land props
// (trees/rocks/signs/crates would sit on phantom Terran-mirror
// terrain), no mine (the 3 mine slots 369-371 are dormant),
// no moon, no stunt area, no Target Range, no sky station.
// The galaxy map / MAP button + flown travel and the inter-world
// gate pairs (Water to all fifteen other worlds) are built.
// NOTE: the flag means Worker B's steps complete — the tables
// (Worker A), the gate pair table (Worker C), the NPC roster
// (NPC worker), the Khador travel hooks and the station meshes
// (Worker E) are the other workers' parts, landed in parallel.
// If any of those ever ships missing, travel to Water must be
// refused until they land — do not present the flag as a built
// world. Safe only because the landing agent lands the whole
// build together, so no player ever travels to a Water world
// built from a partial state: by the time any player can reach
// the Water Home World, the builders below have landed and the
// flag means what it says.
using System;
using System.Collections;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Lazily builds the Water home world. The travel paths call
    /// EnsureBuilt / EnsureBuiltAsync on first travel.
    /// Build #306 wires in all nine steps (tables, towns, ocean,
    /// space, stations, ground gate, NPCs, creatures, Khador hooks);
    /// terrain,
    /// roads, land props, the mine, the moon, the stunt area and
    /// the sky station are deliberately ABSENT (no step — see the
    /// header), so the flag means a complete all-water world.
    /// </summary>
    public static class WaterWorld
    {
        private static bool s_built;

        public static bool IsBuilt { get { return s_built; } }

        /// <summary>
        /// Builder + exception of the last failed build attempt,
        /// as "Builder: ExceptionType: message", or null when the
        /// last attempt succeeded (or none ran). The travel paths
        /// check this after a build instead of assuming the world
        /// exists (same contract as KaamoWorld.LastBuildError).
        /// </summary>
        public static string LastBuildError { get; private set; }

        // 2026-12-08 (build #266 — Water Home World): the build,
        // as one step per builder — tables, towns, ocean, space,
        // stations, ground gate, NPCs, creatures, Khador hooks.
        // 2026-12-08 (build #306 — Jesse: sea animals for every ocean
        // world): Creatures joins the list (sea-only — Water has no
        // land). All entries
        // run in EnsureBuilt and EnsureBuiltAsync, so the order
        // never drifts between them. Terrain, roads, land props,
        // the mine, the moon, the stunt area and the sky station
        // are NOT steps — deliberately absent (see the header).
        // The flag now means a complete world.
        private static readonly string[] s_stepNames = new string[]
        {
            "Tables", "Towns", "Ocean", "Space",
            "Stations", "JumpGate", "NPCs", "Creatures", "Khador",
        };

        private static readonly Action[] s_stepRuns = new Action[]
        {
            VerifyWaterTables,
            TownBuilder.EnsureWater,
            BuildOcean,
            SpaceEnvironment.EnsureWater,
            OceanStations.EnsureWater,
            JumpGateSystem.EnsureWater,
            NpcSpawner.EnsureWater,
            CreatureSpawner.EnsureWater,
            VerifyKhadorWater,
        };

        public static void EnsureBuilt()
        {
            if (s_built)
            {
                return;
            }
            LastBuildError = null;
            for (int i = 0; i < s_stepRuns.Length; i++)
            {
                if (!TryRunStep(i, out System.Exception stepError))
                {
                    LastBuildError = FormatStepError(s_stepNames[i], stepError);
                    return;
                }
            }
            s_built = true;
            Debug.Log("[WaterWorld] Water world tables + towns + ocean + space + stations + ground gate + NPCs + Khador hooks built (no terrain, no roads, no land props, no mine, no moon, no stunt area, no sky station by spec).");
        }

        /// <summary>
        /// The same build, one builder per frame, with the loading
        /// bar advancing as builders complete (same contract as
        /// KaamoWorld.EnsureBuiltAsync). Never throws: a failure
        /// is reported through LastBuildError so the caller can
        /// refuse the trip instead of flying into a half-built
        /// world, and s_built stays false so the next attempt
        /// retries the builders that never finished.
        /// </summary>
        public static IEnumerator EnsureBuiltAsync()
        {
            if (s_built)
            {
                yield break;
            }
            LastBuildError = null;
            for (int i = 0; i < s_stepRuns.Length; i++)
            {
                SafeSetProgress(0.25f + 0.75f * i / s_stepRuns.Length,
                    "Building the Water World…");
                if (!TryRunStep(i, out System.Exception stepError))
                {
                    LastBuildError = FormatStepError(s_stepNames[i], stepError);
                    yield break;
                }
                yield return null;
            }
            SafeSetProgress(1f, "Building the Water World…");
            s_built = true;
            Debug.Log("[WaterWorld] Water world tables + towns + ocean + space + stations + ground gate + NPCs + Khador hooks built (no terrain, no roads, no land props, no mine, no moon, no stunt area, no sky station by spec).");
        }

        // Tables step: the Water tables Worker A staged — the
        // offset (+300,000 m X) and the empty ground-town list.
        // A guard, not a builder: if the tables are wrong, the
        // world must not build on top of them.
        private static void VerifyWaterTables()
        {
            if (WorldData.WorldOffsetFor(WorldId.Water) != WorldData.WaterOffsetX)
            {
                throw new InvalidOperationException(
                    "Water world offset is " + WorldData.WorldOffsetFor(WorldId.Water)
                    + ", expected " + WorldData.WaterOffsetX + ".");
            }
            if (WorldData.GroundTownsFor(WorldId.Water).Length != 0)
            {
                throw new InvalidOperationException(
                    "Water world has " + WorldData.GroundTownsFor(WorldId.Water).Length
                    + " ground towns — an all-water world has none.");
            }
        }

        // Ocean step: the ocean (which IS the world) + the coral/
        // kelp props — the only props a landless world has.
        private static void BuildOcean()
        {
            OceanBuilder.EnsureWater();
            PropPlacer.EnsureWater();
        }

        // Khador step: Water must be in the galaxy-travel graph
        // the Khador worker built — otherwise no gate or Khador
        // jump can ever reach it. A guard, not a builder.
        private static void VerifyKhadorWater()
        {
            if (!System.Array.Exists(GalaxyTravel.Homeworlds,
                h => h.Id == WorldId.Water))
            {
                throw new InvalidOperationException(
                    "Water is not in GalaxyTravel.Homeworlds — the Khador travel graph is missing it.");
            }
        }

        // One builder, with its name and timing in the log — so a
        // failure (or a suspiciously slow builder) identifies
        // itself in any future log instead of hiding behind the
        // generic "Building the Water World…" screen
        // (same shape as KaamoWorld.RunStep).
        private static void RunStep(int i)
        {
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                s_stepRuns[i]();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[WaterWorld] Builder " + s_stepNames[i]
                    + " failed after " + sw.ElapsedMilliseconds + " ms: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                throw;
            }
            Debug.Log("[WaterWorld] Builder " + s_stepNames[i]
                + " done in " + sw.ElapsedMilliseconds + " ms.");
        }

        /// <summary>"Builder: ExceptionType: message" for the
        /// refusal toast (the builder name first, so it survives
        /// the truncation in LoadingScreen.FormatError).</summary>
        private static string FormatStepError(string stepName, System.Exception e)
        {
            return stepName + ": " + LoadingScreen.FormatError(e);
        }

        private static bool TryRunStep(int i, out System.Exception error)
        {
            error = null;
            try
            {
                RunStep(i);
                return true;
            }
            catch (System.Exception e)
            {
                error = e;
                return false;
            }
        }

        // 2026-12-08 (build #266 — Water Home World): the
        // progress bar is a nicety, not the build — a throw here (a
        // torn-down loading screen) must never break this
        // method's "never throws" contract (same guard as
        // KaamoWorld.SafeSetProgress).
        private static void SafeSetProgress(float value, string status)
        {
            try
            {
                if (LoadingScreen.IsCreated)
                {
                    LoadingScreen.Instance.SetProgress(value, status);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[WaterWorld] progress update failed: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
