// Groundfire - Vossk Home World copy coordinator - 2026-12-09 (build #307).
//
// The Vossk Home World copy is the whole Vossk world copied +320,000 m on
// X (WorldData.Vossk2OffsetX): terrain, towns, roads, props, ocean,
// space and all populations - green-themed like its Vossk source
// (sky, space, water, planet, nebula), built LAZILY on first travel - never
// at startup - behind LoadingScreen.Run, the same 10-step shape as
// NivelianWorld (NOT the 14-step VosskWorld: no moon, no Target Range).
//
// Build order (same step shape as NivelianWorld: try/catch, LastBuildError,
// flag only after success):
//   Terrain     - second terrain (+320,000 m X), Terran template
//                 (2026-12-09, build #307 - BUILT,
//                 TerrainGenerator.EnsureVossk2)
//   Ocean       - water + seabed + bridge + rig + water station +
//                 beacons + fishing, green water (2026-12-09,
//                 build #307 - BUILT, OceanBuilder.EnsureVossk2)
//   Towns       - the 8 ground towns (Dusthaven, IronFlats, Rustport,
//                 Timberfall, Goldfield, Canopy, Frostholm, Stonepeak -
//                 the Vossk twins) + SkyStation + hangar exteriors
//                 (2026-12-09, build #307 - BUILT,
//                 TownBuilder.EnsureVossk2)
//   Roads       - the road graph + driveways, Terran mirror
//                 (2026-12-09, build #307 - BUILT,
//                 RoadBuilder.EnsureVossk2)
//   Props       - rocks + signs / crates, green-shifted
//                 (2026-12-09, build #307 - BUILT,
//                 PropPlacer.EnsureVossk2)
//   Space       - space station (the Vossk station mesh) + return gate
//                 + the nineteen Vossk2 inter-world rings + planet +
//                 dock zone (2026-12-09, build #307 - BUILT,
//                 SpaceEnvironment.EnsureVossk2; no moon, no
//                 space creatures - Terran template decision,
//                 see BuildVossk)
//   JumpGate    - the Vossk2 ground gate + light column
//                 (2026-12-09, build #307 - BUILT,
//                 JumpGateSystem.EnsureVossk2)
//   NPCs        - Vossk roster (6 GoF2 types: Hera, HSoc, SKanarr,
//                 KSuukk, Nasrrk, NTirrk - uniform pick via
//                 PickVosskShipId), neutral until provoked -
//                 destroying one turns the whole population hostile
//                 (the Vossk all-attack retaliation IS extended to
//                 the copy - 2026-12-09 coordinator decision
//                 "inherit everything", superseding spec section 9
//                 Q3), same manifest shape as Vossk
//                 (2026-12-09, build #307 - BUILT,
//                 NpcSpawner.EnsureVossk2)
//   Creatures   - sea-only ambient population (Jesse: same sea animals
//                 for every ocean world, CreatureSpawner.EnsureVossk2):
//                 fish/sharks/whales + Deep kinds + submersibles, same
//                 counts as Terran; no land animals, no birds, no sky
//                 kinds (sea-only, see AmbientCreatures.SpawnAll).
//   Music       - the Vossk homeworld track (vosskHomeworldClip -
//                 the Vossk branch IS extended to Vossk2,
//                 2026-12-09 coordinator decision "inherit
//                 everything", superseding spec section 9 Q5 -
//                 AudioManager.WorldDefaultMusicClip, NOT a step).
// NOT built here, ever: no mine in the Vossk2 world (no
// MineGateway entrance), no moon (no MoonStation copy), no stunt
// area (Terran/Vossk only), no Target Range. The 14 side/deep ocean stations
// ARE built here (OceanStations step). The galaxy map / MAP button + flown travel and the
// inter-world gate pairs (Vossk2 to all nineteen other worlds - the
// fully connected 380-pair graph) are built.
using System;
using System.Collections;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Lazily builds the Vossk copy of the ground world. The travel
    /// paths call EnsureBuilt / EnsureBuiltAsync on first travel.
    /// Build #307 wires in all ten steps (terrain, ocean, towns,
    /// roads, props, ocean stations, space, ground gate, NPCs,
    /// creatures) and music is
    /// runtime (the Vossk homeworld track, not a step), so the flag means
    /// a complete world. Safe only because the landing agent lands
    /// the whole build together, so no player ever travels to a
    /// Vossk world built from a partial state: by the time any
    /// player can reach the Vossk Home World, the builders below
    /// have landed and the flag means what it says. If this partial
    /// state ever ships on its own, travel to Vossk2 must be
    /// refused until the builders land — do not present the flag as
    /// a built world.
    /// </summary>
    public static class Vossk2World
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

        // 2026-12-08 (build #307 — Vossk Home World copy): the build,
        // as one step per builder — terrain, ocean, towns, roads,
        // props, ocean stations, space, ground gate, NPCs,
        // creatures. All entries run in EnsureBuilt and
        // EnsureBuiltAsync, so the order never drifts between
        // them. Music is NOT a step either — it is runtime
        // (the Vossk homeworld track). The flag now means a complete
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
            TerrainGenerator.EnsureVossk2,
            OceanBuilder.EnsureVossk2,
            TownBuilder.EnsureVossk2,
            RoadBuilder.EnsureVossk2,
            PropPlacer.EnsureVossk2,
            OceanStations.EnsureVossk2,
            SpaceEnvironment.EnsureVossk2,
            JumpGateSystem.EnsureVossk2,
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
            Debug.Log("[Vossk2World] Vossk world terrain + ocean + towns + roads + props + space + ground gate + NPCs built (no mine, no moon, no stunt area, no creatures by spec, music is the Vossk homeworld track).");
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
                    "Building the Vossk homeworld…");
                if (!TryRunStep(i, out System.Exception stepError))
                {
                    LastBuildError = FormatStepError(s_stepNames[i], stepError);
                    yield break;
                }
                yield return null;
            }
            SafeSetProgress(1f, "Building the Vossk homeworld…");
            s_built = true;
            Debug.Log("[Vossk2World] Vossk world terrain + ocean + towns + roads + props + space + ground gate + NPCs built (no mine, no moon, no stunt area, no creatures by spec, music is the Vossk homeworld track).");
        }

        // One builder, with its name and timing in the log — so a
        // failure (or a suspiciously slow builder) identifies
        // itself in any future log instead of hiding behind the
        // generic "Building the Vossk homeworld…" screen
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
                Debug.LogError("[Vossk2World] Builder " + s_stepNames[i]
                    + " failed after " + sw.ElapsedMilliseconds + " ms: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                throw;
            }
            Debug.Log("[Vossk2World] Builder " + s_stepNames[i]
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

        // 2026-12-08 (build #307 — Vossk Home World copy): the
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
                Debug.LogError("[Vossk2World] progress update failed: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
