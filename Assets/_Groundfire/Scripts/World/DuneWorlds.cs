// Groundfire — Dune System worlds coordinator (build #390 / v382, Jesse).
//
// 24 Dune planet worlds (Arrakis .. Sikun), each a full world in
// the Sol/Earth template: terrain, ocean, towns, roads, props,
// ocean stations, space, ground gate, NPCs, creatures — built
// LAZILY on first travel, never at startup, one generic path for
// all 24 (data in DuneData, slot arithmetic in WorldData).
// No mine interior, no moon, no stunt area, no Target Range —
// same omissions as Sol/Earth. Arrakis dressing (wind trap,
// sandworms, ornithopter/harvester NPCs) is a later build.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public static class DuneWorlds
    {
        private static readonly HashSet<WorldId> s_built = new HashSet<WorldId>();
        private static readonly Dictionary<WorldId, string> s_errors = new Dictionary<WorldId, string>();

        public static bool IsBuilt(WorldId world) { return s_built.Contains(world); }

        public static string LastBuildError(WorldId world)
        {
            string e;
            return s_errors.TryGetValue(world, out e) ? e : null;
        }

        private static readonly string[] s_stepNames = new string[]
        {
            "Terrain", "Ocean", "Towns", "Roads", "Props",
            "OceanStations", "Space", "JumpGate", "NPCs", "Creatures",
            "ArrakisDressing",
        };

        private static Action[] StepsFor(WorldId world)
        {
            return new Action[]
            {
                () => TerrainGenerator.EnsureDune(world),
                () => OceanBuilder.EnsureDune(world),
                () => TownBuilder.EnsureDune(world),
                () => RoadBuilder.EnsureDune(world),
                () => PropPlacer.EnsureDune(world),
                () => OceanStations.EnsureDune(world),
                () => SpaceEnvironment.EnsureDune(world),
                () => JumpGateSystem.EnsureDune(world),
                () => NpcSpawner.EnsureDune(world),
                () => CreatureSpawner.EnsureDune(world),
                // Build #392 / v384: Arrakis dressing (wind traps,
                // dune patches, sandworms, ornithopter/harvester
                // NPCs) — no-op on every other Dune world.
                () => ArrakisDressing.EnsureBuilt(world),
            };
        }

        public static void EnsureBuilt(WorldId world)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || s_built.Contains(world))
            {
                return;
            }
            s_errors.Remove(world);
            Action[] steps = StepsFor(world);
            for (int i = 0; i < steps.Length; i++)
            {
                Exception err;
                if (!TryRunStep(world, i, steps[i], out err))
                {
                    s_errors[world] = s_stepNames[i] + ": " + LoadingScreen.FormatError(err);
                    return;
                }
            }
            s_built.Add(world);
            Debug.Log("[DuneWorlds] " + DuneData.NameFor(world) + " world built (terrain + ocean + towns + roads + props + ocean stations + space + ground gate + NPCs + creatures; no mine, no moon, no stunt area, no target range).");
        }

        public static IEnumerator EnsureBuiltAsync(WorldId world)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || s_built.Contains(world))
            {
                yield break;
            }
            s_errors.Remove(world);
            Action[] steps = StepsFor(world);
            for (int i = 0; i < steps.Length; i++)
            {
                // v664: name the step on the loading screen,
                // so a slow first build (Valkyrie) shows
                // progress instead of looking stuck.
                SafeSetProgress(0.25f + 0.75f * i / steps.Length,
                    "Building the " + DuneData.NameFor(world)
                    + " homeworld — " + s_stepNames[i] + "…");
                // v666 (Jesse: Valkyrie stuck on OceanStations):
                // yield AFTER naming the step, before running it,
                // so the label actually paints first. Before, the
                // step ran in the same MoveNext that set its
                // label, so the screen always showed the PREVIOUS
                // step — the OceanStations screenshot was really
                // the Space step (battlestation first load)
                // blocking. OceanStations and Space also run as
                // sub-step coroutines now, yielding between
                // stations / space parts, so no single frame
                // carries the whole step on a memory-tight phone.
                yield return null;
                if (s_stepNames[i] == "OceanStations"
                    || s_stepNames[i] == "Space")
                {
                    int stepIndex = i;
                    System.Action<string> sub = delegate(string label)
                    {
                        SafeSetProgress(0.25f + 0.75f * stepIndex / steps.Length,
                            "Building the " + DuneData.NameFor(world)
                            + " homeworld — " + label + "…");
                    };
                    System.Collections.IEnumerator work =
                        s_stepNames[i] == "OceanStations"
                            ? OceanStations.EnsureDuneAsync(world, sub)
                            : SpaceEnvironment.EnsureDuneAsync(world, sub);
                    System.Diagnostics.Stopwatch sw =
                        System.Diagnostics.Stopwatch.StartNew();
                    while (true)
                    {
                        bool moved;
                        try { moved = work.MoveNext(); }
                        catch (Exception e)
                        {
                            s_errors[world] = s_stepNames[i] + ": "
                                + LoadingScreen.FormatError(e);
                            Debug.LogException(e);
                            yield break;
                        }
                        if (!moved) break;
                        yield return work.Current;
                    }
                    Debug.Log("[DuneWorlds] " + DuneData.NameFor(world)
                        + " builder " + s_stepNames[i] + " done in "
                        + sw.ElapsedMilliseconds + " ms.");
                    continue;
                }
                Exception err;
                if (!TryRunStep(world, i, steps[i], out err))
                {
                    s_errors[world] = s_stepNames[i] + ": " + LoadingScreen.FormatError(err);
                    yield break;
                }
                yield return null;
            }
            SafeSetProgress(1f, "Building the " + DuneData.NameFor(world) + " homeworld…");
            s_built.Add(world);
            Debug.Log("[DuneWorlds] " + DuneData.NameFor(world) + " world built.");
        }

        private static bool TryRunStep(WorldId world, int i, Action run, out Exception error)
        {
            error = null;
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                run();
            }
            catch (Exception e)
            {
                error = e;
                Debug.LogError("[DuneWorlds] " + DuneData.NameFor(world) + " builder " + s_stepNames[i]
                    + " failed after " + sw.ElapsedMilliseconds + " ms: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                return false;
            }
            Debug.Log("[DuneWorlds] " + DuneData.NameFor(world) + " builder " + s_stepNames[i]
                + " done in " + sw.ElapsedMilliseconds + " ms.");
            return true;
        }

        private static void SafeSetProgress(float value, string status)
        {
            try
            {
                if (LoadingScreen.IsCreated)
                {
                    LoadingScreen.Instance.SetProgress(value, status);
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[DuneWorlds] progress update failed: "
                    + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
