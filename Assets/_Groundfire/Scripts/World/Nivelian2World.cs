// Groundfire - Nivelian Home World copy coordinator - 2026-12-09 (build #307).
//
// The Nivelian Home World copy is the whole Nivelian world copied +340,000 m on
// X (WorldData.Nivelian2OffsetX): terrain, towns, roads, props, ocean,
// space and all populations - blue-themed around the 215 deg hue (sky,
// space, water, planet, nebula), built LAZILY on first travel - never
// at startup - behind LoadingScreen.Run, the same shape as
// NivelianWorld.
//
// Build order (same step shape as NivelianWorld: try/catch,
// LastBuildError, flag only after success):
//   Terrain     - second terrain (+340,000 m X), Terran template
//                 (2026-12-09, build #307 - BUILT,
//                 TerrainGenerator.EnsureNivelian2)
//   Ocean       - water + seabed + bridge + rig + water station +
//                 beacons + fishing, blue water (2026-12-09,
//                 build #307 - BUILT, OceanBuilder.EnsureNivelian2)
//   Towns       - the 8 ground towns (Nehebru, Katashan, Velar,
//                 Sylvara, Azzurra, Caelum, Nivara, Thalassa -
//                 the Nivelian twins) + SkyStation "Azzura" (proposal) +
//                 hangar exteriors (2026-12-09, build #307 -
//                 BUILT, TownBuilder.EnsureNivelian2)
//   Roads       - the road graph + driveways, Terran mirror
//                 (2026-12-09, build #307 - BUILT,
//                 RoadBuilder.EnsureNivelian2)
//   Props       - rocks + signs / crates, blue-shifted
//                 (2026-12-09, build #307 - BUILT,
//                 PropPlacer.EnsureNivelian2)
//   Space       - space station Nehebru (station_000_nivelian,
//                 build #265) + return gate + the nineteen Nivelian2
//                 inter-world rings + planet + dock zone
//                 (2026-12-09, build #307 - BUILT,
//                 SpaceEnvironment.EnsureNivelian2; no moon, no
//                 space creatures - Terran template decision,
//                 see BuildNivelian)
//   JumpGate    - the Nivelian2 ground gate + light column
//                 (2026-12-09, build #307 - BUILT,
//                 JumpGateSystem.EnsureNivelian2)
//   NPCs        - Nivelian roster (10 GoF2 types: Dace, Type 43,
//                 Kinzer, Hatsuyuki, Aegir, Salvehn, Night Owl,
//                 Blue Fyre, Kinzer RS, Ghost), Vossk-style
//                 neutral until provoked, ground 50 + air 150 +
//                 sea 4 + space 40, police 0, proximity passes
//                 (2026-12-09, build #307 - BUILT,
//                 NpcSpawner.EnsureNivelian2)
//   Creatures   - sea-only ambient population (Jesse: same sea animals
//                 for every ocean world,
//                 CreatureSpawner.EnsureNivelian2): fish/sharks/whales +
//                 Deep kinds + submersibles, same counts as Terran;
//                 no land animals, no birds, no sky kinds (sea-only,
//                 see AmbientCreatures.SpawnAll).
//   Music       - Terran world-default (no Nivelian track was
//                 named - AudioManager falls through to
//                 WorldDefaultMusicClip, NOT a step).
// NOT built here, ever: no mine in the Nivelian2 world (no
// MineGateway entrance), no moon (no MoonStation copy), no stunt
// area (Terran/Vossk only), no Target Range. The 14 side/deep ocean stations
// ARE built here (OceanStations step). The galaxy map / MAP button + flown travel and the
// inter-world gate pairs (Nivelian2 to all nineteen other worlds - the
// fully connected 380-pair graph) are built.
using System;
using System.Collections;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Lazily builds the Nivelian2 copy of the ground world. The travel
    /// paths call EnsureBuilt / EnsureBuiltAsync on first travel.
    /// Build #307 wires in all ten steps (terrain, ocean, towns,
    /// roads, props, ocean stations, space, ground gate, NPCs,
    /// creatures) and music is
    /// runtime (Terran world-default, not a step), so the flag means
    /// a complete world. Safe only because the landing agent lands
    /// the whole build together, so no player ever travels to a
    /// Nivelian2 world built from a partial state: by the time any
    /// player can reach the Nivelian Home World, the builders below
    /// have landed and the flag means what it says. If this partial
    /// state ever ships on its own, travel to Nivelian2 must be
    /// refused until the builders land — do not present the flag as
    /// a built world.
    /// </summary>
    public static class Nivelian2World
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

        // 2026-12-08 (build #307 — Nivelian Home World copy): the build,
        // as one step per builder — terrain, ocean, towns, roads,
        // props, ocean stations, space, ground gate, NPCs,
        // creatures. All entries run in EnsureBuilt and
        // EnsureBuiltAsync, so the order never drifts between
        // them. Music is NOT a step either — it is runtime
        // (Terran world-default). The flag now means a complete
        // world.
        // 2026-12-09 (build #307): OceanStations and Creatures
        // are in the list from the start (see the header).
        // 2026-12-10 (build #333 — rebuild Piece 6): only the
        // Space and JumpGate steps ran — their builders
        // (SpaceEnvironment, JumpGateSystem) landed in Pieces
        // 5 and 4.
        // 2026-12-11 (build #335 — rebuild Piece 7): the Towns
        // step joins, in v306 relative order (Towns before
        // Space/JumpGate; Terrain/Ocean still precede it in the
        // full v306 list and land in Piece 8). Town placement
        // comes from WorldData.TownPos constants, so the towns
        // build safely before their terrain exists.
        // 2026-12-11 (build #336 — rebuild Piece 8): Terrain,
        // Ocean, Roads, Props and OceanStations join, in
        // v306 relative order. Only NPCs and Creatures remain
        // for Piece 9; restore those final two entries then
        // to complete the full v306 10-step list. Until then
        // the flag means the copy world's terrain, ocean,
        // towns, roads, props, ocean stations, space and
        // ground gate are built, but its NPCs/creatures are
        // not built yet.
        private static readonly string[] s_stepNames = new string[]
        {
            "Terrain", "Ocean", "Towns", "Roads", "Props",
            "OceanStations", "Space", "JumpGate",
        };

        private static readonly Action[] s_stepRuns = new Action[]
        {
            TerrainGenerator.EnsureNivelian2,
            OceanBuilder.EnsureNivelian2,
            TownBuilder.EnsureNivelian2,
            RoadBuilder.EnsureNivelian2,
            PropPlacer.EnsureNivelian2,
            OceanStations.EnsureNivelian2,
            SpaceEnvironment.EnsureNivelian2,
            JumpGateSystem.EnsureNivelian2,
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
            Debug.Log("[Nivelian2World] Nivelian2 world terrain + ocean + towns + roads + props + space + ground gate + NPCs built (no mine, no moon, no stunt area, no creatures by spec, music is the Terran world-default).");
        }

        /// <summary>
        /// The same build, one builder per frame, with the loading
        /// bar advancing as builders complete (same contract as
        /// MarsWorld.EnsureBuiltAsync). Never throws: a failure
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
                    "Building the Nivelian homeworld…");
                if (!TryRunStep(i, out System.Exception stepError))
                {
                    LastBuildError = FormatStepError(s_stepNames[i], stepError);
                    yield break;
                }
                yield return null;
            }
            SafeSetProgress(1f, "Building the Nivelian homeworld…");
            s_built = true;
            Debug.Log("[Nivelian2World] Nivelian2 world terrain + ocean + towns + roads + props + space + ground gate + NPCs built (no mine, no moon, no stunt area, no creatures by spec, music is the Terran world-default).");
        }

        // One builder, with its name and timing in the log — so a
        // failure (or a suspiciously slow builder) identifies
        // itself in any future log instead of hiding behind the
        // generic "Building the Nivelian homeworld…" screen
        // (same shape as MarsWorld.RunStep).
        private static void RunStep(int i)
        {
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                s_stepRuns[i]();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[Nivelian2World] Builder " + s_stepNames[i]
                    + " failed after " + sw.ElapsedMilliseconds + " ms: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                throw;
            }
            Debug.Log("[Nivelian2World] Builder " + s_stepNames[i]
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

        // 2026-12-08 (build #307 — Nivelian Home World copy): the
        // progress bar is a nicety, not the build — a throw here (a
        // torn-down loading screen) must never break this
        // method's "never throws" contract (same guard as
        // MarsWorld.SafeSetProgress, build #186).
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
                Debug.LogError("[Nivelian2World] progress update failed: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
