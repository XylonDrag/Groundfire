// Groundfire — Void homeworld coordinator — 2026-12-05 (build #145 — Void homeworld).
//
// The Void homeworld is the whole Terran world copied +40,000 m on
// X (WorldData.VoidOffsetX): terrain, lava, towns, roads, props,
// space and all populations — pink-themed around the Galaxy on
// Fire 2 Void ships, a cybernetic city, lava seas instead of
// oceans. The copy is built LAZILY on first travel — never at
// startup — behind LoadingScreen.Run, the same shape as
// VosskWorld.
//
// SHELL ONLY — 2026-12-05 (build #145 — Void homeworld): the
// built flag is set true with NOTHING built — the builders land
// in #146-#149, and this shell exists only so the travel paths
// (gate / Kahdor / galaxy map) can call EnsureBuilt on first
// travel without a missing type. Safe only because the landing
// agent lands builds #144-#151 together, so no player ever
// travels to a Void world built from this shell: by the time any
// player can reach the Void homeworld, the builders below have
// landed and the flag means what it says. If this partial state
// ever ships on its own, travel to Void must be refused until
// the builders land — do not present the flag as a built world.
//
// Build order (builders land in #146-#149 — the steps below are
// comments, not stub methods, until then):
//   Terrain     — second terrain (+40,000 m X) + cybernetic-city
//                 ground (build #146, TerrainGenerator.EnsureVoid)
//   Lava        — lava seas replacing the ocean + the ~30 s
//                 lava-deterioration rule (build #146,
//                 OceanBuilder.EnsureVoid + LavaDamage)
//   Towns       — the 8 ground towns + SkyStation + hangar
//                 exteriors (build #147, TownBuilder.EnsureVoid)
//   Roads       — the road graph + driveways (build #147,
//                 RoadBuilder.EnsureVoid)
//   Props       — city props, pink-lit (build #147,
//                 PropPlacer.EnsureVoid)
//   Theme       — the pink theme: sky / fog / ambient / gate
//                 discs + WorldTheme.ThemeColor pink-aware
//                 (build #147: applied by
//                 WorldTheme.ApplyWorldTheme on world change, no
//                 build step; the SkyStation is built inside
//                 TownBuilder.EnsureVoid)
//   Space       — space station + return gate + the Void
//                 inter-world ring (48800, facing west) + planet
//                 (build #148, SpaceEnvironment.EnsureVoid; no
//                 moon, no traffic, no asteroids, no space
//                 creatures)
//   JumpGate    — the Void ground gate + light column
//                 (build #148, JumpGateSystem.EnsureVoid)
//   NPCs        — Void ships only (GoF1 + GoF2, incl. both Void
//                 Carrier versions), ALL hostile everywhere in
//                 the Void homeworld (build #149,
//                 NpcSpawner.EnsureVoid; no water NPCs,
//                 no police, 12 hostile ships in Void space)
//   Creatures   — NONE, by spec: no ambient population in the
//                 Void homeworld (build #151: no CreatureSpawner /
//                 SpaceCreatures instance is ever created for
//                 Void — NOT a step)
//   Music       — The Hive's Will Planet / Space (build #150:
//                 runtime, selected by AudioManager — NOT a step)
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
    /// SHELL ONLY — 2026-12-05 (build #145 — Void homeworld): the flag is set true with no
    /// builders wired in yet — build #146 wires in the terrain +
    /// lava builders, build #147 the towns / roads / props
    /// builders (theme is applied by WorldTheme.ApplyWorldTheme
    /// on world change), build #148 the space + ground-gate
    /// builders, and build #149 the NPC builder; creatures are
    /// deliberately ABSENT (no step — the Void homeworld has no
    /// ambient population, build #151) and music is runtime
    /// (build #150, not a step) — see the header.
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

        public static void EnsureBuilt()
        {
            if (s_built)
            {
                return;
            }
            LastBuildError = null;
            // SHELL — 2026-12-05 (build #145 — Void homeworld): no builders yet — the flag is
            // set true with nothing built. The builders land in
            // #146-#149; until then this is a no-op that marks
            // the world built (see the header — do not ship
            // this state on its own).
            s_built = true;
            Debug.Log("[VoidWorld] Void world built (shell — no builders yet).");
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
            SafeSetProgress(1f, "Building the Void homeworld…");
            // SHELL — 2026-12-05 (build #145 — Void homeworld): see EnsureBuilt.
            s_built = true;
            Debug.Log("[VoidWorld] Void world built (shell — no builders yet).");
            yield return null;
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
