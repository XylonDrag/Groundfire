// Groundfire — Pirate Home World coordinator — 2026-12-08 (build #257).
//
// The Pirate Home World is the whole Terran world copied +120,000 m on
// X (WorldData.PirateOffsetX): terrain, towns, roads, props, ocean,
// space and all populations — red-themed around the 2° hue (sky,
// space, water, planet, nebula), built LAZILY on first travel — never
// at startup — behind LoadingScreen.Run, the same shape as
// VosskWorld / VoidWorld / MarsWorld / NivelianWorld.
//
// Build order (same step shape as NivelianWorld: try/catch,
// LastBuildError, flag only after success):
//   Terrain     — second terrain (+120,000 m X), Terran template
//                 (2026-12-08, build #257 — BUILT,
//                 TerrainGenerator.EnsurePirate)
//   Ocean       — water + seabed + bridge + rig + water station +
//                 beacons + fishing, red water (2026-12-08,
//                 build #257 — BUILT, OceanBuilder.EnsurePirate)
//   Towns       — the 16 ground towns (Jack Sparrow, Davey Jones,
//                 One Eyed Willie, Captain Hook, Blackbeard,
//                 Captain Kidd, Anne Bonny, Henry Morgan, Long John
//                 Silver, Captain Flint, Hector Barbossa, Dread
//                 Pirate Roberts, Calico Jack, Bartholomew Roberts,
//                 Mary Read, Edward Low — Jesse's settled names,
//                 2026-12-08) + SkyStation "The Crow's Nest"
//                 (proposal) + hangar exteriors (2026-12-08,
//                 build #257 — BUILT, TownBuilder.EnsurePirate)
//   Roads       — the Terran graph + 9 extra intersecting links,
//                 so all 16 towns join one connected component
//                 (2026-12-08, build #257 — BUILT,
//                 RoadBuilder.EnsurePirate)
//   Props       — rocks + signs / crates, red-shifted
//                 (2026-12-08, build #257 — BUILT,
//                 PropPlacer.EnsurePirate)
//   Space       — space station pirate outpost
//                 (station_pirates.aem) + return gate + the six
//                 Pirate inter-world rings + planet + dock zone
//                 (2026-12-08, build #257 — BUILT,
//                 SpaceEnvironment.EnsurePirate; no moon, no
//                 space creatures — Terran template decision,
//                 see BuildPirate)
//   JumpGate    — the Pirate ground gate + light column
//                 (2026-12-08, build #257 — BUILT,
//                 JumpGateSystem.EnsurePirate)
//   NPCs        — Pirate roster (10 GoF2 types: Hiro, Hernstein,
//                 Azov, Velasco, Tyrion, Mantis, Wasp, Bloodstar,
//                 Gator Custom, Darkzov), neutral on entry with
//                 Jesse's settled 5%-of-credits bribe — agree
//                 stays neutral, refuse or shoot turns hostile —
//                 ground 50 + air 150 + sea 4 + space 40, police 0,
//                 proximity passes (2026-12-08, build #257 —
//                 BUILT, NpcSpawner.EnsurePirate)
//   Creatures   — sea-only ambient population (build #306 —
//                 Jesse: same sea animals for every ocean world,
//                 CreatureSpawner.EnsurePirate): fish/sharks/whales +
//                 Deep kinds + submersibles, same counts as Terran;
//                 no land animals, no birds, no sky kinds (sea-only,
//                 see AmbientCreatures.SpawnAll).
//   Music       — Terran world-default (no Pirate track was
//                 named — AudioManager falls through to
//                 WorldDefaultMusicClip, NOT a step).
// NOT built here, ever: no mine in the Pirate world (no
// MineGateway entrance — the 3 mine TownIds stay dormant),
// no moon (no MoonStation copy), no stunt area (Terran/Vossk
// only), no Target Range. The 14 side/deep ocean stations
// ARE built here (OceanStations step, build #306). The galaxy map / MAP button + flown travel and the inter-world
// gate pairs (Pirate to all six other worlds — the fully
// connected 42-pair graph) are built.
using System;
using System.Collections;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Lazily builds the Pirate copy of the ground world. The travel
    /// paths call EnsureBuilt / EnsureBuiltAsync on first travel.
    /// Build #306 wires in all ten steps (terrain, ocean, towns,
    /// roads, props, ocean stations, space, ground gate, NPCs,
    /// creatures) and music is
    /// runtime (Terran world-default, not a step), so the flag means
    /// a complete world. Safe only because the landing agent lands
    /// the whole build together, so no player ever travels to a
    /// Pirate world built from a partial state: by the time any
    /// player can reach the Pirate Home World, the builders below
    /// have landed and the flag means what it says. If this partial
    /// state ever ships on its own, travel to Pirate must be
    /// refused until the builders land — do not present the flag as
    /// a built world.
    /// </summary>
    public static class PirateWorld
    {
        private static bool s_built;

        public static bool IsBuilt { get { return s_built; } }

        /// <summary>
        /// Builder + exception of the last failed build attempt,
        /// as "Builder: ExceptionType: message", or null when the
        /// last attempt succeeded (or none ran). The travel paths
        /// check this after a build instead of assuming the world
        /// exists (same contract as NivelianWorld.LastBuildError).
        /// </summary>
        public static string LastBuildError { get; private set; }

        // 2026-12-08 (build #257 — Pirate Home World): the build, as
        // one step per builder — terrain, ocean, towns, roads,
        // props, ocean stations, space, ground gate, NPCs,
        // creatures. All entries run in EnsureBuilt and
        // EnsureBuiltAsync, so the order never drifts between
        // them. Music is NOT a step either — it is runtime
        // (Terran world-default). The flag now means a complete
        // world.
        // 2026-12-08 (build #306 — Jesse: same underwater
        // stations + sea animals for every ocean world):
        // OceanStations and Creatures join the list (see
        // the header).
        private static readonly string[] s_stepNames = new string[]
        {
            "Terrain", "Ocean", "Towns", "Roads", "Props",
            "OceanStations", "Space", "JumpGate", "NPCs", "Creatures",
        };

        private static readonly Action[] s_stepRuns = new Action[]
        {
            TerrainGenerator.EnsurePirate,
            OceanBuilder.EnsurePirate,
            TownBuilder.EnsurePirate,
            RoadBuilder.EnsurePirate,
            PropPlacer.EnsurePirate,
            OceanStations.EnsurePirate,
            SpaceEnvironment.EnsurePirate,
            JumpGateSystem.EnsurePirate,
            NpcSpawner.EnsurePirate,
            CreatureSpawner.EnsurePirate,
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
            Debug.Log("[PirateWorld] Pirate world terrain + ocean + towns + roads + props + space + ground gate + NPCs built (no mine, no moon, no stunt area, no creatures by spec, music is the Terran world-default).");
        }

        /// <summary>
        /// The same build, one builder per frame, with the loading
        /// bar advancing as builders complete (same contract as
        /// NivelianWorld.EnsureBuiltAsync). Never throws: a failure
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
                    "Building the Pirate homeworld…");
                if (!TryRunStep(i, out System.Exception stepError))
                {
                    LastBuildError = FormatStepError(s_stepNames[i], stepError);
                    yield break;
                }
                yield return null;
            }
            SafeSetProgress(1f, "Building the Pirate homeworld…");
            s_built = true;
            Debug.Log("[PirateWorld] Pirate world terrain + ocean + towns + roads + props + space + ground gate + NPCs built (no mine, no moon, no stunt area, no creatures by spec, music is the Terran world-default).");
        }

        // One builder, with its name and timing in the log — so a
        // failure (or a suspiciously slow builder) identifies
        // itself in any future log instead of hiding behind the
        // generic "Building the Pirate homeworld…" screen
        // (same shape as NivelianWorld.RunStep).
        private static void RunStep(int i)
        {
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                s_stepRuns[i]();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[PirateWorld] Builder " + s_stepNames[i]
                    + " failed after " + sw.ElapsedMilliseconds + " ms: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                throw;
            }
            Debug.Log("[PirateWorld] Builder " + s_stepNames[i]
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

        // 2026-12-08 (build #257 — Pirate Home World): the progress
        // bar is a nicety, not the build — a throw here (a
        // torn-down loading screen) must never break this
        // method's "never throws" contract (same guard as
        // NivelianWorld.SafeSetProgress).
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
                Debug.LogError("[PirateWorld] progress update failed: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
