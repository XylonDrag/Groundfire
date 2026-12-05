// Groundfire — Void homeworld coordinator — 2026-12-05 (build #145 — Void homeworld).
//
//
// The Void homeworld is the whole Terran world copied +40,000 m on
// X (WorldData.VoidOffsetX): terrain, lava, towns, roads, props,
// space and all populations — pink-themed around the Galaxy on
// Fire 2 Void ships, a cybernetic city, lava seas instead of
// oceans. The copy is built LAZILY on first travel — never at
// startup — behind LoadingScreen.Run, the same shape as
// VosskWorld.
//
// SHELL NO LONGER (2026-12-05, build #146 — Void homeworld): the terrain
// and lava builders below ARE wired in now — EnsureBuilt /
// EnsureBuiltAsync run TerrainGenerator.EnsureVoid +
// OceanBuilder.EnsureVoid and set the flag only after both
// succeed. The towns / roads / props ARE wired in now too
// (2026-12-05, build #147 — Void homeworld): the pink theme is
// applied by WorldTheme.ApplyWorldTheme on world change (no
// build step — the theme is a render state, not a builder),
// and the SkyStation is built inside TownBuilder.EnsureVoid.
// The space + ground gate ARE wired in now too (2026-12-05,
// build #148 — Void homeworld): SpaceEnvironment.EnsureVoid
// (station + return gate + Void ring + planet, no moon /
// traffic / asteroids / creatures) and JumpGateSystem.
// EnsureVoid (the ground gate + light column — the method
// itself landed in #145, the step wiring lands here).
// The NPCs ARE wired in now (2026-12-05, build #149 — Void
// homeworld): NpcSpawner.EnsureVoid (Void ships only, all hostile,
// land + air + space, no water, no police). The music is runtime,
// not a build step (2026-12-05, build #150 — Void homeworld: The
// Hive's Will Planet / Space, selected by AudioManager). The
// creatures are NOT built and never will be: the Void homeworld
// has NO ambient population by spec (a lava-ringed cybernetic city
// has no wildlife) — no creature-spawner EnsureVoid method exists
// for Void, and every creature reader (sonar,
// radar, fishing, bubbles) returns empty for Void (2026-12-05,
// build #151 — Void homeworld). The flag now means a complete
// world: terrain + lava + towns + roads + props + space + ground
// gate + NPCs, with music runtime and creatures deliberately
// absent. Safe only because the landing agent lands builds
// #144-#151 together, so no player ever travels to a Void world
// built from a partial state: by the time any player can reach the
// Void homeworld, the builders below have landed and the flag means
// what it says. If this partial state ever ships on its own,
// travel to Void must be refused until the builders land — do
// not present the flag as a built world.
//
// Build order (builders land in #146-#149 — the steps below are
// real calls now. Creatures and music are NOT steps and never
// will be: creatures are deliberately absent (no ambient
// population in the Void homeworld, build #151) and music is
// runtime (build #150) — see the list below):
//   Terrain     — second terrain (+40,000 m X) + cybernetic-city
//                 ground (2026-12-05, build #146 — BUILT, TerrainGenerator.EnsureVoid)
//   Lava        — lava seas replacing the ocean + the ~30 s
//                 lava-deterioration rule (2026-12-05, build #146 — BUILT, OceanBuilder.EnsureVoid + LavaDamage)
//   Towns       — the 8 ground towns + SkyStation + hangar
//                 exteriors (2026-12-05, build #147 — BUILT, TownBuilder.EnsureVoid)
//   Roads       — the road graph + driveways (2026-12-05, build #147 — BUILT, RoadBuilder.EnsureVoid)
//   Props       — city props, pink-lit (2026-12-05, build #147 — BUILT, PropPlacer.EnsureVoid)
//   Theme       — the pink theme: sky / fog / ambient / gate
//                 discs + WorldTheme.ThemeColor pink-aware
//                 (2026-12-05, build #147 — BUILT: applied by
//                 WorldTheme.ApplyWorldTheme on world change, no
//                 build step; the SkyStation is built inside
//                 TownBuilder.EnsureVoid)
//   Space       — space station + return gate + the Void
//                 inter-world ring (48800, facing west) + planet
//                 (2026-12-05, build #148 — BUILT,
//                 SpaceEnvironment.EnsureVoid; no moon, no
//                 traffic, no asteroids, no space creatures)
//   JumpGate    — the Void ground gate + light column
//                 (2026-12-05, build #148 — BUILT,
//                 JumpGateSystem.EnsureVoid)
//   NPCs        — Void ships only (GoF1 + GoF2, incl. both Void
//                 Carrier versions), ALL hostile everywhere in
//                 the Void homeworld (2026-12-05, build #149 —
//                 BUILT, NpcSpawner.EnsureVoid; no water NPCs,
//                 no police, 12 hostile ships in Void space)
//   Creatures   — NONE, by spec: no ambient population in the
//                 Void homeworld (2026-12-05, build #151 — Void
//                 homeworld: no CreatureSpawner / SpaceCreatures
//                 instance is ever created for Void — NOT a step)
//   Music       — The Hive's Will Planet / Space (2026-12-05,
//                 build #150 — Void homeworld: runtime, selected
//                 by AudioManager — NOT a step)
// NOT built here, ever: no mine in the Void world (no
// MineGateway entrance), no moon (no MoonStation copy), no stunt
// area (Terran/Vossk only), no water/deep stations (no diving).
// The galaxy map / MAP button + flown travel (this build) and the
// inter-world gate pairs (this build) are built.
using System;
using System.Collections;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Lazily builds the Void copy of the ground world. The travel
    /// paths call EnsureBuilt / EnsureBuiltAsync on first travel.
    /// Build #146 wires in the terrain + lava builders, build
    /// #147 the towns / roads / props builders (theme is applied
    /// by WorldTheme.ApplyWorldTheme on world change), build
    /// #148 the space + ground-gate builders, and build #149 the
    /// NPC builder; creatures are deliberately ABSENT (no step —
    /// the Void homeworld has no ambient population, build #151)
    /// and music is runtime (build #150, not a step), so the flag
    /// means a complete world — see the header.
    /// </summary>
    public static class VoidWorld
    {
        private static bool s_built;

        public static bool IsBuilt { get { return s_built; } }

        /// <summary>
        /// Builder + exception of the last failed build attempt,
        /// as "Builder: ExceptionType: message", or null when the
        /// last attempt succeeded (or none ran). The travel paths
        /// check this after a build instead of assuming the world
        /// exists (same contract as VosskWorld.LastBuildError).
        /// </summary>
        public static string LastBuildError { get; private set; }

        // 2026-12-05 (build #146 — Void homeworld): the build,
        // as one step per builder — terrain, then lava. Both
        // entries run in EnsureBuilt and EnsureBuiltAsync, so
        // the order never drifts between them.
        // 2026-12-05 (build #147 — Void homeworld): towns, roads
        // and props join the list (same VosskWorld step shape:
        // try/catch, LastBuildError, flag only after success).
        // The theme is NOT a step — WorldTheme.ApplyWorldTheme
        // applies it on world change — and the SkyStation is built
        // inside TownBuilder.EnsureVoid.
        // 2026-12-05 (build #148 — Void homeworld): space and
        // the ground gate join the list, in the VosskWorld order
        // (SpaceEnvironment, then JumpGateSystem). The ground
        // gate method itself landed in #145 — the step wiring
        // lands here.
        // 2026-12-05 (build #149 — Void homeworld): NPCs join
        // the list (NpcSpawner.EnsureVoid, after the ground
        // gate — the VosskWorld step shape: try/catch,
        // LastBuildError, flag only after success).
        // 2026-12-05 (build #151 — Void homeworld): the list is
        // COMPLETE at 8 steps. Creatures are NOT a step — the
        // Void homeworld has no ambient population by spec, so no
        // creature spawner is ever created for Void. Music is NOT
        // a step either — it is runtime (build #150). The flag
        // now means a complete world.
        private static readonly string[] s_stepNames = new string[]
        {
            "Terrain", "Lava", "Towns", "Roads", "Props",
            "Space", "JumpGate", "NPCs",
        };

        private static readonly Action[] s_stepRuns = new Action[]
        {
            TerrainGenerator.EnsureVoid,
            OceanBuilder.EnsureVoid,
            TownBuilder.EnsureVoid,
            RoadBuilder.EnsureVoid,
            PropPlacer.EnsureVoid,
            SpaceEnvironment.EnsureVoid,
            JumpGateSystem.EnsureVoid,
            NpcSpawner.EnsureVoid,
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
            Debug.Log("[VoidWorld] Void world terrain + lava + towns + roads + props + space + ground gate + NPCs built (no creatures by spec, music is runtime).");
        }

        /// <summary>
        /// The same build, one builder per frame, with the loading
        /// bar advancing as builders complete (same contract as
        /// VosskWorld.EnsureBuiltAsync). Never throws: a failure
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
                    "Building the Void homeworld…");
                if (!TryRunStep(i, out System.Exception stepError))
                {
                    LastBuildError = FormatStepError(s_stepNames[i], stepError);
                    yield break;
                }
                yield return null;
            }
            SafeSetProgress(1f, "Building the Void homeworld…");
            s_built = true;
            Debug.Log("[VoidWorld] Void world terrain + lava + towns + roads + props + space + ground gate + NPCs built (no creatures by spec, music is runtime).");
        }

        // One builder, with its name and timing in the log — so a
        // failure (or a suspiciously slow builder) identifies
        // itself in any future log instead of hiding behind the
        // generic "Building the Void homeworld…" screen (same
        // shape as VosskWorld.RunStep).
        private static void RunStep(int i)
        {
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                s_stepRuns[i]();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[VoidWorld] Builder " + s_stepNames[i]
                    + " failed after " + sw.ElapsedMilliseconds + " ms: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                throw;
            }
            Debug.Log("[VoidWorld] Builder " + s_stepNames[i]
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

        // 2026-12-05 (build #145 — Void homeworld): the progress
        // bar is a nicety, not the build — a throw here (a
        // torn-down loading screen) must never break this
        // method's "never throws" contract (same guard as
        // VosskWorld.SafeSetProgress, build #84).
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
                Debug.LogError("[VoidWorld] progress update failed: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
