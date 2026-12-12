// Groundfire — Mercury Home World coordinator — 2026-12-12 (build #377 — Sol planet worlds).
//
// Jesse: the Sol planets are real worlds, like everything else.
// Mercury is a full world (grey cratered, offset +400,000 m on X,
// WorldData.MercuryOffsetX) — the whole Terran template copied there:
// terrain, towns, roads, props, ocean, space and all populations,
// built LAZILY on first travel — never at startup — behind
// LoadingScreen.Run, the same ten-step shape as KaamoWorld.
//
// Build order (Kaamo shape: try/catch, LastBuildError, flag only
// after success):
//   Terrain     — Terran template at +400,000 m
//                 (TerrainGenerator.EnsureMercury)
//   Ocean       — water + seabed + bridge + rig + water station +
//                 beacons + fishing, themed water
//                 (OceanBuilder.EnsureMercury)
//   Towns       — the 8 ground towns (Caloris, Hermes, Cinder, Scorch, Twilight, Umbra, Perihelion, Swift) +
//                 SkyStation "Hermes Ring" + hangar exteriors
//                 (TownBuilder.EnsureMercury)
//   Roads       — the road graph + driveways, Terran mirror
//                 (RoadBuilder.EnsureMercury)
//   Props       — rocks + signs / crates, theme-shifted
//                 (PropPlacer.EnsureMercury)
//   OceanStations — the fourteen side/deep pads
//                 (OceanStations.EnsureMercury)
//   Space       — space station (GreyStation mesh reused) + return
//                 gate + inter-world rings to the other twenty-six
//                 worlds + themed planet + dock zone
//                 (SpaceEnvironment.EnsureMercury; no moon, no
//                 space creatures, like Kaamo)
//   JumpGate    — the Mercury ground gate + light column
//                 (JumpGateSystem.EnsureMercury)
//   NPCs        — mixture roster, neutral (NpcSpawner.EnsureMercury)
//   Creatures   — sea-only ambient population, like Kaamo
//                 (CreatureSpawner.EnsureMercury)
//   Music       — world default (no Mercury track named, NOT a step).
// NOT built here, ever: no mine, no moon, no stunt area, no
// Target Range — same omissions as Kaamo.
using System;
using System.Collections;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Lazily builds the Mercury copy of the ground world. The travel
    /// paths call EnsureBuilt / EnsureBuiltAsync on first travel.
    /// Build #306 wires in all ten steps (terrain, ocean, towns,
    /// roads, props, ocean stations, space, ground gate, NPCs,
    /// creatures) and music is
    /// runtime (Terran world-default, not a step), so the flag means
    /// a complete world. Safe only because the landing agent lands
    /// the whole build together, so no player ever travels to a
    /// Mercury world built from a partial state: by the time any
    /// player can reach the Mercury Home World, the builders below
    /// have landed and the flag means what it says. If this partial
    /// state ever ships on its own, travel to Mercury must be
    /// refused until the builders land — do not present the flag as
    /// a built world.
    /// </summary>
    public static class MercuryWorld
    {
        private static bool s_built;

        public static bool IsBuilt { get { return s_built; } }

        /// <summary>
        /// Builder + exception of the last failed build attempt,
        /// as "Builder: ExceptionType: message", or null when the
        /// last attempt succeeded (or none ran). The travel paths
        /// check this after a build instead of assuming the world
        /// exists (same contract as MarsWorld.LastBuildError).
        /// </summary>
        public static string LastBuildError { get; private set; }

        // 2026-12-12 (build #377 — Sol planet worlds): the build,
        // one step per builder — terrain, ocean, towns, roads,
        // props, ocean stations, space, ground gate, NPCs,
        // creatures. All entries run in EnsureBuilt and
        // EnsureBuiltAsync, so the order never drifts between
        // them. Music is NOT a step either — it is runtime
        // (Terran world-default). The flag now means a complete
        // world.
        private static readonly string[] s_stepNames = new string[]
        {
            "Terrain", "Ocean", "Towns", "Roads", "Props",
            "OceanStations", "Space", "JumpGate", "NPCs", "Creatures",
        };

        private static readonly Action[] s_stepRuns = new Action[]
        {
            TerrainGenerator.EnsureMercury,
            OceanBuilder.EnsureMercury,
            TownBuilder.EnsureMercury,
            RoadBuilder.EnsureMercury,
            PropPlacer.EnsureMercury,
            OceanStations.EnsureMercury,
            SpaceEnvironment.EnsureMercury,
            JumpGateSystem.EnsureMercury,
            NpcSpawner.EnsureMercury,
            CreatureSpawner.EnsureMercury,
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
            Debug.Log("[MercuryWorld] Mercury world terrain + ocean + towns + roads + props + ocean stations + space + ground gate + NPCs + creatures built (no mine, no moon, no stunt area, no target range, music is the world default).");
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
                    "Building the Mercury homeworld…");
                if (!TryRunStep(i, out System.Exception stepError))
                {
                    LastBuildError = FormatStepError(s_stepNames[i], stepError);
                    yield break;
                }
                yield return null;
            }
            SafeSetProgress(1f, "Building the Mercury homeworld…");
            s_built = true;
            Debug.Log("[MercuryWorld] Mercury world terrain + ocean + towns + roads + props + ocean stations + space + ground gate + NPCs + creatures built (no mine, no moon, no stunt area, no target range, music is the world default).");
        }

        // One builder, with its name and timing in the log — so a
        // failure (or a suspiciously slow builder) identifies
        // itself in any future log instead of hiding behind the
        // generic "Building the Mercury homeworld…" screen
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
                Debug.LogError("[MercuryWorld] Builder " + s_stepNames[i]
                    + " failed after " + sw.ElapsedMilliseconds + " ms: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                throw;
            }
            Debug.Log("[MercuryWorld] Builder " + s_stepNames[i]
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

        // 2026-12-12 (build #377 — Sol planet worlds): the
        // progress bar is a nicety, not the build — a throw here (a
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
                Debug.LogError("[MercuryWorld] progress update failed: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
