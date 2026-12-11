// Groundfire — Martian Prime homeworld coordinator — 2026-12-06 (build #186 — Martian Prime).
//
// The Martian Prime homeworld is the whole Terran world copied +60,000 m on
// X (WorldData.MarsOffsetX): terrain, towns, roads, props, space and all
// populations — rust-themed around the #c1440e burnt-orange palette, no
// ocean (the sea becomes land), rugged hills and mountains, towns built
// from the low-poly Mars outpost GLB. The copy is built LAZILY on first
// travel — never at startup — behind LoadingScreen.Run, the same shape as
// VosskWorld / VoidWorld.
//
// Build order (same step shape as VoidWorld: try/catch, LastBuildError,
// flag only after success):
//   Terrain     — second terrain (+60,000 m X) + rugged Mars heights
//                 (2026-12-06, build #186 — BUILT, TerrainGenerator.EnsureMars)
//   Ocean       — deliberately builds NOTHING: Mars has no sea — no water
//                 plane, no lava, no seabed, no bridge / rig / sky station /
//                 water station / beacons / fishing (2026-12-06, build #186
//                 — BUILT, OceanBuilder.EnsureMars, a no-op + flag)
//   Towns       — the 8 ground towns (Mars outpost GLB instances) +
//                 SkyStation + hangar exteriors (2026-12-06, build #186
//                 — BUILT, TownBuilder.EnsureMars)
//   Roads       — the road graph + driveways (2026-12-06, build #186
//                 — BUILT, RoadBuilder.EnsureMars)
//   Props       — rocks + signs / crates, rust-shifted, no trees / coral
//                 (2026-12-06, build #186 — BUILT, PropPlacer.EnsureMars)
//   Space       — space station + return gate + the three Mars
//                 inter-world rings (68800, facing west) + planet
//                 (2026-12-06, build #186 — BUILT,
//                 SpaceEnvironment.EnsureMars; no moon, no traffic,
//                 no asteroids, no space creatures — Terran template
//                 decision, see BuildMars)
//   JumpGate    — the Mars ground gate + light column
//                 (2026-12-06, build #186 — BUILT,
//                 JumpGateSystem.EnsureMars)
//   NPCs        — Terran template: neutral NPCs (50 ground + 50 regular
//                 air + 100 extra neutral air + 8 road + 4 cross-country),
//                 police respond, no water NPCs, no space NPCs
//                 (2026-12-06, build #186 — BUILT, NpcSpawner.EnsureMars)
//   Creatures   — NONE by the same reasoning as Void (build #151): the
//                 brief names no Mars wildlife, and no creature spawner
//                 is ever created for Mars — every creature reader
//                 (sonar, radar, fishing, bubbles) returns empty for
//                 Mars. If Jesse wants land animals on Mars later,
//                 that is a follow-up build, not a silent default.
//   Music       — Terran world-default (no Mars track was named —
//                 AudioManager falls through to WorldDefaultMusicClip,
//                 NOT a step).
// NOT built here, ever: no mine in the Mars world (no MineGateway
// entrance), no moon (no MoonStation copy), no stunt area (Terran/Vossk
// only), no water/deep stations (no diving), no fishing.
// The galaxy map / MAP button + flown travel and the inter-world gate
// pairs (Terran↔Mars, Vossk↔Mars, Void↔Mars — the fully connected
// six-pair graph, Jesse 2026-12-06) are built.
using System;
using System.Collections;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Lazily builds the Mars copy of the ground world. The travel
    /// paths call EnsureBuilt / EnsureBuiltAsync on first travel.
    /// Build #186 wires in all eight steps (terrain, ocean no-op,
    /// towns, roads, props, space, ground gate, NPCs); creatures
    /// are deliberately ABSENT (no step — see the header) and music
    /// is runtime (Terran world-default, not a step), so the flag
    /// means a complete world. Safe only because the landing agent
    /// lands the whole build together, so no player ever travels to
    /// a Mars world built from a partial state: by the time any
    /// player can reach Martian Prime, the builders below have
    /// landed and the flag means what it says. If this partial state
    /// ever ships on its own, travel to Mars must be refused until
    /// the builders land — do not present the flag as a built world.
    /// </summary>
    public static class MarsWorld
    {
        private static bool s_built;

        public static bool IsBuilt { get { return s_built; } }

        /// <summary>
        /// Builder + exception of the last failed build attempt,
        /// as "Builder: ExceptionType: message", or null when the
        /// last attempt succeeded (or none ran). The travel paths
        /// check this after a build instead of assuming the world
        /// exists (same contract as VoidWorld.LastBuildError).
        /// </summary>
        public static string LastBuildError { get; private set; }

        // 2026-12-06 (build #186 — Martian Prime): the build, as
        // one step per builder — terrain, then the ocean no-op,
        // towns, roads, props, space, ground gate, NPCs. All
        // entries run in EnsureBuilt and EnsureBuiltAsync, so the
        // order never drifts between them. Creatures are NOT a
        // step — deliberately absent (see the header). Music is NOT
        // a step either — it is runtime (Terran world-default).
        // The flag now means a complete world.
        private static readonly string[] s_stepNames = new string[]
        {
            "Terrain", "Ocean", "Towns", "Roads", "Props",
            "Bases", "Space", "JumpGate", "NPCs",
        };

        private static readonly Action[] s_stepRuns = new Action[]
        {
            TerrainGenerator.EnsureMars,
            OceanBuilder.EnsureMars,
            TownBuilder.EnsureMars,
            RoadBuilder.EnsureMars,
            PropPlacer.EnsureMars,
            MarsOneBaseScatter.EnsureBuilt,
            SpaceEnvironment.EnsureMars,
            JumpGateSystem.EnsureMars,
            NpcSpawner.EnsureMars,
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
            Debug.Log("[MarsWorld] Mars world terrain + towns + roads + props + Mars One bases + space + ground gate + NPCs built (no sea, no creatures by spec, music is the Terran world-default).");
        }

        /// <summary>
        /// The same build, one builder per frame, with the loading
        /// bar advancing as builders complete (same contract as
        /// VoidWorld.EnsureBuiltAsync). Never throws: a failure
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
                    "Building the Martian Prime homeworld…");
                if (!TryRunStep(i, out System.Exception stepError))
                {
                    LastBuildError = FormatStepError(s_stepNames[i], stepError);
                    yield break;
                }
                yield return null;
            }
            SafeSetProgress(1f, "Building the Martian Prime homeworld…");
            s_built = true;
            Debug.Log("[MarsWorld] Mars world terrain + towns + roads + props + Mars One bases + space + ground gate + NPCs built (no sea, no creatures by spec, music is the Terran world-default).");
        }

        // One builder, with its name and timing in the log — so a
        // failure (or a suspiciously slow builder) identifies
        // itself in any future log instead of hiding behind the
        // generic "Building the Martian Prime homeworld…" screen
        // (same shape as VoidWorld.RunStep).
        private static void RunStep(int i)
        {
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                s_stepRuns[i]();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MarsWorld] Builder " + s_stepNames[i]
                    + " failed after " + sw.ElapsedMilliseconds + " ms: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                throw;
            }
            Debug.Log("[MarsWorld] Builder " + s_stepNames[i]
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

        // 2026-12-06 (build #186 — Martian Prime): the progress
        // bar is a nicety, not the build — a throw here (a
        // torn-down loading screen) must never break this
        // method's "never throws" contract (same guard as
        // VoidWorld.SafeSetProgress, build #145).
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
                Debug.LogError("[MarsWorld] progress update failed: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
