// Groundfire — Midorian Planet coordinator — 2026-12-08 (build #257).
//
// The Midorian Planet is the whole Terran world copied +100,000 m on
// X (WorldData.MidorianOffsetX): terrain, towns, roads, props, ocean,
// space and all populations — yellow-themed around the 57° hue (sky,
// space, water, planet, nebula), built LAZILY on first travel — never
// at startup — behind LoadingScreen.Run, the same shape as
// VosskWorld / VoidWorld / MarsWorld / NivelianWorld.
//
// Build order (same step shape as NivelianWorld: try/catch,
// LastBuildError, flag only after success):
//   Terrain     — second terrain (+100,000 m X), Terran template
//                 (2026-12-08, build #257 — BUILT,
//                 TerrainGenerator.EnsureMidorian)
//   Ocean       — water + seabed + bridge + rig + water station +
//                 beacons + fishing, yellow water (2026-12-08,
//                 build #257 — BUILT, OceanBuilder.EnsureMidorian)
//   Towns       — the 8 ground towns (Var Hastra, Sao Noma, Aurum,
//                 Solara, Helios, Citrine, Topaz, Saffron —
//                 design proposals, Jesse has not approved the
//                 names) + SkyStation "Aurea" (proposal) +
//                 hangar exteriors (2026-12-08, build #257 —
//                 BUILT, TownBuilder.EnsureMidorian)
//   Roads       — the road graph + driveways, Terran mirror
//                 (2026-12-08, build #257 — BUILT,
//                 RoadBuilder.EnsureMidorian)
//   Props       — rocks + signs / crates, yellow-shifted
//                 (2026-12-08, build #257 — BUILT,
//                 PropPlacer.EnsureMidorian)
//   Space       — space station Var Hastra
//                 (station_078_midorian, build #265) + return gate
//                 + the six Midorian inter-world rings + planet +
//                 dock zone (2026-12-08, build #257 — BUILT,
//                 SpaceEnvironment.EnsureMidorian; no moon, no
//                 space creatures — Terran template decision,
//                 see BuildMidorian)
//   JumpGate    — the Midorian ground gate + light column
//                 (2026-12-08, build #257 — BUILT,
//                 JumpGateSystem.EnsureMidorian)
//   NPCs        — Midorian roster (7 GoF2 types: Betty, Badger,
//                 Hector, Nuyang II, Cicero, Berger CrossXT,
//                 Berger Cross Special), Vossk-style neutral until
//                 provoked, ground 50 + air 150 + sea 4 + space 40,
//                 police 0, proximity passes (2026-12-08,
//                 build #257 — BUILT, NpcSpawner.EnsureMidorian)
//   Creatures   — sea-only ambient population (build #306 —
//                 Jesse: same sea animals for every ocean world,
//                 CreatureSpawner.EnsureMidorian): fish/sharks/whales +
//                 Deep kinds + submersibles, same counts as Terran;
//                 no land animals, no birds, no sky kinds (sea-only,
//                 see AmbientCreatures.SpawnAll).
//   Music       — Terran world-default (no Midorian track was
//                 named — AudioManager falls through to
//                 WorldDefaultMusicClip, NOT a step).
// NOT built here, ever: no mine in the Midorian world (no
// MineGateway entrance), no moon (no MoonStation copy), no stunt
// area (Terran/Vossk only), no Target Range. The 14 side/deep ocean stations
// ARE built here (OceanStations step, build #306). The galaxy map / MAP button + flown travel and the
// inter-world gate pairs (Midorian to all six other worlds — the
// fully connected 42-pair graph) are built.
using System;
using System.Collections;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Lazily builds the Midorian copy of the ground world. The travel
    /// paths call EnsureBuilt / EnsureBuiltAsync on first travel.
    /// Build #306 wires in all ten steps (terrain, ocean, towns,
    /// roads, props, ocean stations, space, ground gate, NPCs,
    /// creatures) and music is
    /// runtime (Terran world-default, not a step), so the flag means
    /// a complete world. Safe only because the landing agent lands
    /// the whole build together, so no player ever travels to a
    /// Midorian world built from a partial state: by the time any
    /// player can reach the Midorian Planet, the builders below
    /// have landed and the flag means what it says. If this partial
    /// state ever ships on its own, travel to Midorian must be
    /// refused until the builders land — do not present the flag as
    /// a built world.
    /// </summary>
    public static class MidorianWorld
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

        // 2026-12-08 (build #257 — Midorian Planet): the build, as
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
            TerrainGenerator.EnsureMidorian,
            OceanBuilder.EnsureMidorian,
            TownBuilder.EnsureMidorian,
            RoadBuilder.EnsureMidorian,
            PropPlacer.EnsureMidorian,
            OceanStations.EnsureMidorian,
            SpaceEnvironment.EnsureMidorian,
            JumpGateSystem.EnsureMidorian,
            NpcSpawner.EnsureMidorian,
            CreatureSpawner.EnsureMidorian,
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
            Debug.Log("[MidorianWorld] Midorian world terrain + ocean + towns + roads + props + space + ground gate + NPCs built (no mine, no moon, no stunt area, no creatures by spec, music is the Terran world-default).");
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
                    "Building the Midorian homeworld…");
                if (!TryRunStep(i, out System.Exception stepError))
                {
                    LastBuildError = FormatStepError(s_stepNames[i], stepError);
                    yield break;
                }
                yield return null;
            }
            SafeSetProgress(1f, "Building the Midorian homeworld…");
            s_built = true;
            Debug.Log("[MidorianWorld] Midorian world terrain + ocean + towns + roads + props + space + ground gate + NPCs built (no mine, no moon, no stunt area, no creatures by spec, music is the Terran world-default).");
        }

        // One builder, with its name and timing in the log — so a
        // failure (or a suspiciously slow builder) identifies
        // itself in any future log instead of hiding behind the
        // generic "Building the Midorian homeworld…" screen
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
                Debug.LogError("[MidorianWorld] Builder " + s_stepNames[i]
                    + " failed after " + sw.ElapsedMilliseconds + " ms: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                throw;
            }
            Debug.Log("[MidorianWorld] Builder " + s_stepNames[i]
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

        // 2026-12-08 (build #257 — Midorian Planet): the progress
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
                Debug.LogError("[MidorianWorld] progress update failed: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
