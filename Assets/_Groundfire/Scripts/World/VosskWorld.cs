// Groundfire — Vossk homeworld coordinator (galaxy map, builds 17-18).
// The Vossk homeworld is the whole Terran world copied +20,000 m on
// X (WorldData.WorldOffsetX): terrain, ocean, towns, roads, props,
// ocean stations, space, moon, mine and all populations. The copy
// is built LAZILY on first travel — never at startup — behind
// LoadingScreen.Run (build 3 calls EnsureBuilt there). Every builder
// owns its own Vossk copy and is idempotent, so calling this twice
// is safe.
//
// Build order (terrain first — the ocean / towns / roads / props
// sample SampleHeight while building; the samples are the pure
// function, so the order is for readability, not a hard
// dependency):
//   TerrainGenerator  — second terrain (+32 MB TerrainData)
//   OceanBuilder      — water + seabed + bridge + rig + sky pad +
//                       water pad + beacons (own water material)
//   TownBuilder       — the 8 ground towns + hangar exteriors
//   RoadBuilder       — the road graph + driveways
//   PropPlacer        — trees / rocks / coral / region vegetation
//   OceanStations     — the 8 underwater stations
//   SpaceEnvironment  — space station + return gate + moon + planet
//                       + traffic + asteroids + space creatures
//   JumpGateSystem    — the Vossk ground gate + light column
//   MoonStation       — the Vossk moon station + dock environment
//   MoonLander        — the Vossk lander
//   MoonNpcSpawner    — Vossk moon rovers + haulers
//   MineGateway       — the Vossk mine entrance + return ring
//   UndergroundMine   — the Vossk tunnel grid (root +20,000 X)
//   MineStations      — the 3 Vossk mine garages
//   NpcSpawner        — 40 Vossk NPCs (Vossk faction only)
//   CreatureSpawner   — the Vossk ambient population (fish / sharks
//                       / whales / birds / land animals / mine rats)
// NOT built here (builds 5-6): the green theme (build 5),
// Kahdor cross-world (build 6), the day/night cycle, the
// ring-course copy. The galaxy map / MAP button + flown travel
// (build 3) and the inter-world gate (build 4) are built. Missions
// need no builder (boards generate from the town). Markers / DEST /
// AUTO lists read the live world, so they need no build step either.
// The copy is built with the Terran palette duplicated — NO green
// yet.
//
// Jesse's decisions that bind the later builds (recorded here, not
// built here): the Vossk homeworld has ONLY Vossk NPCs, neutral
// until the player destroys one, then they ALL attack (how long
// that hostility lasts / how it resets is still open — the build-18
// implementation resets it when the player leaves the Vossk world;
// that is a PROVISIONAL guess, not Jesse's decision — do not
// present it as one); no story in Vossk (free-roam + mission
// boards); HUD chrome stays gold; the ring course gets copied over
// too; everything the player owns carries over.
using System;
using System.Collections;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Lazily builds the Vossk copy of the ground world. Build 3
    /// calls EnsureBuilt inside LoadingScreen.Run on first travel;
    /// until then the Vossk world does not exist and no build cost
    /// is paid at startup.
    ///
    /// 2026-12-02 (build 24 — the Vossk build hang, build 19):
    /// the first travel to Vossk stuck on "Building the Vossk
    /// homeworld…" forever. Two defects shared the blame, both
    /// fixed here:
    /// (1) the build ran synchronously on the main thread inside
    /// LoadingScreen.Run, whose work() ran bare — any throw in
    /// any of the 16 builders killed the coroutine with the
    /// screen still up (and a half-built world marked built, see
    /// (2)). The travel paths now use EnsureBuiltAsync instead:
    /// one builder per frame, so the bar moves and the game
    /// never sits frozen on a single frame, and a failed builder
    /// stops the build with its name in LastBuildError instead
    /// of stranding the player.
    /// (2) s_built was set BEFORE the builders ran, so a failed
    /// build was never retried and the world stayed half-built
    /// while reporting built. It is now set only after every
    /// builder succeeds — and every builder's own s_vosskBuilt
    /// flag moved the same way (set after its build, not
    /// before), so a retry re-runs exactly the builders that
    /// never finished.
    /// </summary>
    public static class VosskWorld
    {
        private static bool s_built;

        public static bool IsBuilt { get { return s_built; } }

        /// <summary>
        /// Builder + exception of the last failed build attempt,
        /// as "Builder: ExceptionType: message" (truncated for
        /// toast use — the full exception still goes to the log
        /// via RunStep's Debug.LogException), or null when the
        /// last attempt succeeded (or none ran). The travel paths
        /// check this after a build instead of assuming the world
        /// exists, and show it in the refusal toast — the v88
        /// bounce named only the builder, and the toast never
        /// fired at all when the build died outside a step.
        /// </summary>
        public static string LastBuildError { get; private set; }

        // The build, as one step per builder, in the order the
        // header documents. Both the synchronous and the async
        // entry points run this same list — never two copies of
        // the order to drift apart.
        private static readonly string[] s_stepNames = new string[]
        {
            "Terrain", "Ocean", "Towns", "Roads", "Props",
            "OceanStations", "Space", "JumpGate", "MoonStation",
            "MoonLander", "MoonNPCs", "MineGateway", "Mine",
            "MineStations", "NPCs", "Creatures", "TargetRange",
        };

        private static readonly Action[] s_stepRuns = new Action[]
        {
            TerrainGenerator.EnsureVossk,
            OceanBuilder.EnsureVossk,
            TownBuilder.EnsureVossk,
            RoadBuilder.EnsureVossk,
            PropPlacer.EnsureVossk,
            OceanStations.EnsureVossk,
            SpaceEnvironment.EnsureVossk,
            JumpGateSystem.EnsureVossk,
            MoonStation.EnsureVossk,
            MoonLander.EnsureVossk,
            MoonNpcSpawner.EnsureVossk,
            MineGateway.EnsureVossk,
            UndergroundMine.EnsureVossk,
            MineStations.EnsureVossk,
            NpcSpawner.EnsureVossk,
            CreatureSpawner.EnsureVossk,
            // 2026-12-02 (build #46 — target practice range): the
            // Vossk range, same spot as Terran + 20,000 m X.
            TargetRange.EnsureVossk,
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
                // 2026-12-04 (build 89): a failed step used to
                // rethrow out of here (RunStep rethrows) — the
                // Kahdor caller never checked the result, so the
                // jump went ahead into a half-built world, and
                // the save-load caller had no failure signal at
                // all. Record the builder + exception and return
                // instead: this method never throws now, and
                // s_built stays false so the next attempt retries
                // the builders that never finished (their own
                // flags moved the same way).
                if (!TryRunStep(i, out System.Exception stepError))
                {
                    LastBuildError = FormatStepError(s_stepNames[i], stepError);
                    return;
                }
            }
            // 2026-12-04 (build 84): Reapply is guarded and the
            // built flag is set AFTER it — Reapply used to run
            // unguarded after s_built = true, so a throw there
            // broke this method's "never throws" contract: the
            // exception escaped through LoadingScreen.RunAsync
            // (which has no catch), killed the jump routine, hid
            // the loading screen, and left the player in Terran
            // with no toast and no LastBuildError. A visibility
            // failure must never kill the build — the world is
            // built, and the visibility re-applies on the next
            // jump or return.
            // 2026-12-02 (build #37): the world can be built while
            // the player is already in space (the inter-world jump
            // builds it before teleporting) — the new land-side
            // objects must start hidden and appear on return.
            try
            {
                SpaceVisibility.Reapply();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[VosskWorld] SpaceVisibility.Reapply failed (world still built): "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
            }
            s_built = true;
            Debug.Log("[VosskWorld] Vossk world built (ground + ocean + towns + space + moon + mine + populations).");
        }

        /// <summary>
        /// The same build, one builder per frame, with the loading
        /// bar advancing as builders complete. The travel paths
        /// (map trip, gate jump) use this through
        /// LoadingScreen.RunAsync — a slow build shows a moving
        /// bar instead of a frozen screen, and a failed builder
        /// stops the build with its name + exception in
        /// LastBuildError. Never throws: a failure is reported
        /// through LastBuildError so the caller can refuse the
        /// trip instead of flying into a half-built world.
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
            // 2026-12-04 (build 84): see EnsureBuilt — Reapply
            // is guarded and the built flag is set after it, so
            // this method keeps its "never throws" contract and a
            // visibility failure can never kill the jump routine.
            // 2026-12-02 (build #37): see EnsureBuilt — a world
            // built while the player is in space starts hidden.
            try
            {
                SpaceVisibility.Reapply();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[VosskWorld] SpaceVisibility.Reapply failed (world still built): "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
            }
            s_built = true;
            Debug.Log("[VosskWorld] Vossk world built (ground + ocean + towns + space + moon + mine + populations).");
        }

        // 2026-12-04 (build 84): the progress bar is a nicety,
        // not the build — a throw here (a torn-down loading
        // screen) must never break this method's "never throws"
        // contract and, through RunAsync, kill the jump routine.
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
                Debug.LogError("[VosskWorld] progress update failed: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }

        // One builder, with its name and timing in the log — so a
        // failure (or a suspiciously slow builder) identifies
        // itself in any future log instead of hiding behind the
        // generic "Building the Vossk homeworld…" screen.
        private static void RunStep(int i)
        {
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                s_stepRuns[i]();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[VosskWorld] Builder " + s_stepNames[i]
                    + " failed after " + sw.ElapsedMilliseconds + " ms: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                throw;
            }
            Debug.Log("[VosskWorld] Builder " + s_stepNames[i]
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
    }
}
