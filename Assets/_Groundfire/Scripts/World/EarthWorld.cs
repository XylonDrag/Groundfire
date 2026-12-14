// Groundfire — Earth Home World coordinator — 2026-12-13 (build #383).
//
// Jesse (v374 follow-up): Earth is a SEPARATE world from Eden
// Prime/Terran. The #382 dual-identity flag is gone: Terran is
// Eden Prime only (Astere), Earth is WorldId.Earth (27, appended —
// saves additive), offset +540,000 m on X (WorldData.EarthOffsetX),
// towns 759-786 (Earth-prefixed TownIds, Terran-twin display names:
// Dusthaven, IronFlats, Rustport, Timberfall, Goldfield, Canopy,
// Frostholm, Stonepeak + sky/water/deep/mine stations).
//
// Theme: Earth keeps the TERRAN theme/buildings/NPC behaviour it
// had as Terran — it is deliberately NOT in WorldData.IsSolWorld
// (the seven #377 Sol mixture worlds), so terrain heights/splat,
// water colour, road palette, props, town buildings, the Binon
// space station, gate textures, NPC model/faction and land+sea
// creatures all fall through to the Terran defaults. Built LAZILY
// on first travel — never at startup — behind LoadingScreen, the
// same ten-step shape as MercuryWorld.
//
// Build order:
//   Terrain     — Terran template at +540,000 m
//                 (TerrainGenerator.EnsureEarth)
//   Ocean       — water + seabed + bridge + rig + water station +
//                 beacons + fishing, Terran water colour
//                 (OceanBuilder.EnsureEarth)
//   Towns       — the 8 ground towns (Terran twins) + SkyStation
//                 + hangar exteriors, Terran buildings
//                 (TownBuilder.EnsureEarth — added by the
//                 coordinator, signature: public static void
//                 EnsureEarth(), idempotent, root
//                 "TownBuilderEarth" expected by SpaceVisibility)
//   Roads       — the road graph + driveways, Terran mirror
//                 (RoadBuilder.EnsureEarth)
//   Props       — Terran trees/rocks (PropPlacer.EnsureEarth)
//   OceanStations — the fourteen side/deep pads
//                 (OceanStations.EnsureEarth)
//   Space       — Binon station + return gate + inter-world rings
//                 to the other twenty-seven worlds + planet +
//                 dock zone (SpaceEnvironment.EnsureEarth; no
//                 moon, no space creatures, like Mercury)
//   JumpGate    — the Earth ground gate + light column
//                 (JumpGateSystem.EnsureEarth)
//   NPCs        — Terran model/faction (NpcSpawner.EnsureEarth)
//   Creatures   — land+sea Terran kinds
//                 (CreatureSpawner.EnsureEarth)
//   Music       — world default (NOT a step).
// NOT built here, ever: no mine interior, no moon, no stunt area,
// no Target Range — same omissions as Mercury.
using System;
using System.Collections;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Lazily builds the Earth world (separate from Eden Prime/Terran). The travel
    /// paths call EnsureBuilt / EnsureBuiltAsync on first travel.
    /// Build #383 wires in all ten steps (terrain, ocean, towns,
    /// roads, props, ocean stations, space, ground gate, NPCs,
    /// creatures) and music is
    /// runtime (Terran world-default, not a step), so the flag means
    /// a complete world. Safe only because the landing agent lands
    /// the whole build together, so no player ever travels to a
    /// Earth world built from a partial state: by the time any
    /// player can reach the Earth Home World, the builders below
    /// have landed and the flag means what it says. If this partial
    /// state ever ships on its own, travel to Earth must be
    /// refused until the builders land — do not present the flag as
    /// a built world.
    /// </summary>
    public static class EarthWorld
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
            TerrainGenerator.EnsureEarth,
            OceanBuilder.EnsureEarth,
            TownBuilder.EnsureEarth,
            RoadBuilder.EnsureEarth,
            PropPlacer.EnsureEarth,
            OceanStations.EnsureEarth,
            SpaceEnvironment.EnsureEarth,
            JumpGateSystem.EnsureEarth,
            NpcSpawner.EnsureEarth,
            CreatureSpawner.EnsureEarth,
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
            Debug.Log("[EarthWorld] Earth world terrain + ocean + towns + roads + props + ocean stations + space + ground gate + NPCs + creatures built (no mine, no moon, no stunt area, no target range, music is the world default).");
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
                    "Building the Earth homeworld…");
                if (!TryRunStep(i, out System.Exception stepError))
                {
                    LastBuildError = FormatStepError(s_stepNames[i], stepError);
                    yield break;
                }
                yield return null;
            }
            SafeSetProgress(1f, "Building the Earth homeworld…");
            s_built = true;
            Debug.Log("[EarthWorld] Earth world terrain + ocean + towns + roads + props + ocean stations + space + ground gate + NPCs + creatures built (no mine, no moon, no stunt area, no target range, music is the world default).");
        }

        // One builder, with its name and timing in the log — so a
        // failure (or a suspiciously slow builder) identifies
        // itself in any future log instead of hiding behind the
        // generic "Building the Earth homeworld…" screen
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
                Debug.LogError("[EarthWorld] Builder " + s_stepNames[i]
                    + " failed after " + sw.ElapsedMilliseconds + " ms: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                throw;
            }
            Debug.Log("[EarthWorld] Builder " + s_stepNames[i]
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
                Debug.LogError("[EarthWorld] progress update failed: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
