// Groundfire — Occular Home World coordinator — 2026-12-08 (build #260).
//
// The Occular Home World is the whole Terran world copied +240,000 m on
// X (WorldData.OccularOffsetX): terrain, towns, roads, props, ocean,
// space and all populations — lime around the 85° hue (sky,
// space, water, planet, nebula), built LAZILY on first travel — never
// at startup — behind LoadingScreen.Run, the same shape as
// VosskWorld / VoidWorld / MarsWorld / NivelianWorld.
//
// Build order (same step shape as NivelianWorld: try/catch,
// LastBuildError, flag only after success):
//   Terrain     — second terrain (+240,000 m X), Terran template
//                 (2026-12-08, build #260 — BUILT,
//                 TerrainGenerator.EnsureOccular)
//   Ocean       — water + seabed + bridge + rig + water station +
//                 beacons + fishing, lime water (2026-12-08,
//                 build #260 — BUILT, OceanBuilder.EnsureOccular)
//   Towns       — the 8 ground towns (Ocula, Iris, Pupil, Retina, Optica, Lens, Vista, Gaze) +
//                 SkyStation "Ocula Orbital" +
//                 hangar exteriors (2026-12-08, build #260 —
//                 BUILT, TownBuilder.EnsureOccular)
//   Roads       — the road graph + driveways, Terran mirror
//                 (2026-12-08, build #260 — BUILT,
//                 RoadBuilder.EnsureOccular)
//   Props       — rocks + signs / crates, lime-shifted
//                 (2026-12-08, build #260 — BUILT,
//                 PropPlacer.EnsureOccular)
//   Space       — space station Occular Station (Binon mesh fallback)
//                 + return gate + the thirteen Occular
//                 inter-world rings + planet + dock zone
//                 (2026-12-08, build #260 — BUILT,
//                 SpaceEnvironment.EnsureOccular; no moon, no
//                 space creatures — Terran template decision,
//                 see BuildOccular)
//   JumpGate    — the Occular ground gate + light column
//                 (2026-12-08, build #260 — BUILT,
//                 JumpGateSystem.EnsureOccular)
//   NPCs        — Occular roster (mixture roster (design #260 §6.2 — no Occular ships exist, so a mixture of ships)), Vossk-style
//                 neutral until provoked, ground 50 + air 150 +
//                 sea 4 + space 40, police 0, proximity passes
//                 (2026-12-08, build #260 — BUILT,
//                 NpcSpawner.EnsureOccular)
//   Creatures   — sea-only ambient population (build #306 —
//                 Jesse: same sea animals for every ocean world,
//                 CreatureSpawner.EnsureOccular): fish/sharks/whales +
//                 Deep kinds + submersibles, same counts as Terran;
//                 no land animals, no birds, no sky kinds (sea-only,
//                 see AmbientCreatures.SpawnAll).
//   Music       — Terran world-default (no Occular track was
//                 named — AudioManager falls through to
//                 WorldDefaultMusicClip, NOT a step).
// NOT built here, ever: no mine in the Occular world (no
// MineGateway entrance), no moon (no MoonStation copy), no stunt
// area (Terran/Vossk only), no Target Range. The 14 side/deep ocean stations
// ARE built here (OceanStations step, build #306). The galaxy map / MAP button + flown travel and the
// inter-world gate pairs (Occular to all thirteen other worlds — the
// fully connected 182-pair graph) are built.
// NOTE: the 14 side/deep ocean stations have their own
// EnsureOccular (OceanStations.cs) — a step here since build #306
// (this world's OceanStations step calls it on first travel).
using System;
using System.Collections;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Lazily builds the Occular copy of the ground world. The travel
    /// paths call EnsureBuilt / EnsureBuiltAsync on first travel.
    /// Build #306 wires in all ten steps (terrain, ocean, towns,
    /// roads, props, ocean stations, space, ground gate, NPCs,
    /// creatures) and music is
    /// runtime (Terran world-default, not a step), so the flag means
    /// a complete world. Safe only because the landing agent lands
    /// the whole build together, so no player ever travels to a
    /// Occular world built from a partial state: by the time any
    /// player can reach the Occular Home World, the builders below
    /// have landed and the flag means what it says. If this partial
    /// state ever ships on its own, travel to Occular must be
    /// refused until the builders land — do not present the flag as
    /// a built world.
    /// </summary>
    public static class OccularWorld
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

        // 2026-12-08 (build #260 — Occular Home World): the build,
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
            TerrainGenerator.EnsureOccular,
            OceanBuilder.EnsureOccular,
            TownBuilder.EnsureOccular,
            RoadBuilder.EnsureOccular,
            PropPlacer.EnsureOccular,
            OceanStations.EnsureOccular,
            SpaceEnvironment.EnsureOccular,
            JumpGateSystem.EnsureOccular,
            NpcSpawner.EnsureOccular,
            CreatureSpawner.EnsureOccular,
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
            Debug.Log("[OccularWorld] Occular world terrain + ocean + towns + roads + props + space + ground gate + NPCs built (no mine, no moon, no stunt area, no creatures by spec, music is the Terran world-default).");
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
                    "Building the Occular homeworld…");
                if (!TryRunStep(i, out System.Exception stepError))
                {
                    LastBuildError = FormatStepError(s_stepNames[i], stepError);
                    yield break;
                }
                yield return null;
            }
            SafeSetProgress(1f, "Building the Occular homeworld…");
            s_built = true;
            Debug.Log("[OccularWorld] Occular world terrain + ocean + towns + roads + props + space + ground gate + NPCs built (no mine, no moon, no stunt area, no creatures by spec, music is the Terran world-default).");
        }

        // One builder, with its name and timing in the log — so a
        // failure (or a suspiciously slow builder) identifies
        // itself in any future log instead of hiding behind the
        // generic "Building the Occular homeworld…" screen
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
                Debug.LogError("[OccularWorld] Builder " + s_stepNames[i]
                    + " failed after " + sw.ElapsedMilliseconds + " ms: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                throw;
            }
            Debug.Log("[OccularWorld] Builder " + s_stepNames[i]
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

        // 2026-12-08 (build #260 — Occular Home World): the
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
                Debug.LogError("[OccularWorld] progress update failed: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
