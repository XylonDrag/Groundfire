using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Groundfire
{
    /// <summary>
    /// 2026-12-08 (build #281, Jesse): "Asteroids and the moon are showing up on the Terran planet."
    ///
    /// Root cause. Build #251 (2026-12-07) moved the whole space layer rigidly by (-9550, +550)
    /// so the station sits above the existing land rect. SpaceCenterX went from 8000 to -1550,
    /// SpaceCenterZ from 0 to 550. The station (-1550, 250, 550), the moon (-800, 0, 1200, radius
    /// 350 m), the asteroid belt (300-900 m ring around the station, y 100-400 m), the return gate
    /// and the 15 inter-world rings (all y 250), the 40 traffic ships and the 8 space creatures all
    /// now sit directly above the Terran land rect (x -9200..9200, z -6900..9200) at altitudes a
    /// ground player flies at (the screenshots show ALT ~250 m). Before #251 the space zone was
    /// 7-9 km east of the terrain edge, so the moon and the belt were too far away to be a problem.
    /// SpaceVisibility only hides LAND objects while in space — there was no corresponding system
    /// hiding SPACE objects while on the ground. This class is that mirror: it hides the
    /// space-side objects when the player is NOT in space and restores them when the player
    /// enters space, driven by the same JumpGateSystem funnel (ApplySpaceRendering /
    /// RestoreGroundRendering) so the two sides stay in lock-step.
    ///
    /// What is hidden (space-side only, all 16 worlds — the player can only ever see the current
    /// world's space objects; the other worlds are 20,000+ m away, past the far clip):
    ///   - The moon. BuildMoon names EVERY non-Vossk world's moon "Moon" (only Vossk is
    ///     "MoonVossk"), so there are 15 roots called "Moon" — GameObject.Find returns only
    ///     one of them, which is why the moon is matched by the "Moon" PREFIX in the root scan
    ///     below, not by Find. The prefix also catches the moon station, the lander, the moon
    ///     NPC spawner and the moon NPCs (all moon-family roots, all space-side).
    ///   - The moon station and its dock zone ("MoonStation*", "MoonStationDockZone*").
    ///   - The parked moon lander ("MoonLander*").
    ///   - The moon NPCs ("MoonNPC_*", scene roots driving on the moon surface) and their
    ///     spawner ("MoonNpcSpawner*"). The rovers are NOT children of the spawner root —
    ///     SpawnMoonNpc builds them as scene roots — so the spawner prefix alone would not
    ///     hide them; the "Moon" prefix catches them.
    ///   - The asteroid belts (24 rocks each) — "SpaceAsteroidsVossk" etc. for the other worlds.
    ///     The TERRAN belt has no root of its own: the belt, the traffic and the creatures are
    ///     components added to the "SpaceEnvironment" host GameObject (SpaceEnvironment.Awake),
    ///     so the Terran rocks ("SpaceAsteroid0..23"), traffic ships ("SpaceTrafficShip0..39")
    ///     and drifters ("SpaceCreature_*") are collected as HOST children, not scene roots.
    ///   - The space stations ("SpaceStation*").
    ///   - The return gates ("JumpGateSpace*") and all 240 inter-world rings ("InterWorldGate*").
    ///   - The space traffic ships ("SpaceTraffic*") and the space creatures ("SpaceCreatures*").
    ///
    /// Deliberately NOT hidden (must stay usable from the ground):
    ///   - The ground gates ("JumpGateGround*") — the player flies through them to enter space.
    ///   - The station dock zones ("StationDockZone*") — invisible trigger volumes, unreachable
    ///     from the ground.
    ///   - The "SpaceEnvironment" host itself — the manager. Its Update pulses the gate discs and
    ///     follows the nebula shells; hiding it would stop those. Only its space-side children
    ///     are hidden, never the host.
    ///
    /// 2026-12-15 (build #391, Jesse: black sky sectors while flying on planets): the planet
    /// spheres ("Planet*"), star shells ("StarShell*"), nebula shells ("NebulaShell*") and
    /// corridor stars ("CorridorStars") USED to be in the not-hidden list above, on the
    /// assumption the 1000 m ground far plane hid them. ChaseCamera now writes farClipPlane
    /// every frame with a 3000 m floor (City Destroyer framing), which exposed them: the
    /// nebula shell (radius 3800 m, centred on the station above the land rect, Background
    /// queue, Cull Off, ZWrite 0) renders its near side over the blue skybox while its far
    /// side is clipped by the far plane — a huge black curved wedge with stars, rotating as
    /// the player turns. They are space backdrop, so they are hidden on the ground and
    /// restored in space by this same funnel. Neighbor-planet roots stay uncollected (see
    /// s_spaceRootPrefixes) — UpdateNeighborPlanets already shows them only in space.
    ///
    /// Behaviour mirrors SpaceVisibility exactly: idempotent (hiding an already-hidden object is a
    /// no-op), driven by the funnel (not a per-frame poll), roots re-collected and cached on every
    /// call (a hidden object cannot be found again, so the cache is never cleared), and it does not
    /// pause any builder's Update — it only toggles GameObject active state. A hidden object is
    /// restored by the funnel when the player re-enters space; the asteroid collapse / respawn
    /// timers keep running because AsteroidMining only disables colliders, never the GameObject.
    ///
    /// Driving points (all in JumpGateSystem, plus SpaceEnvironment.Awake):
    ///   - ApplySpaceRendering / RestoreGroundRendering — the funnel, shows / hides the space
    ///     side in lock-step with the land side.
    ///   - SpaceEnvironment.Awake — startup. The player starts on the ground, so the space side
    ///     must start hidden (before this fix the moon and belt were visible from the first
    ///     frame of a fresh session).
    ///   - JumpGateSystem.TeleportPlayer, end of method — same-side teleports (ground to
    ///     ground, or space to space) never touch the funnel, so a Khador jump to a newly
    ///     built world would leave the new world's space objects visible. Reapply fixes the
    ///     side after the move; after a cross-side funnel call it is an idempotent no-op.
    ///   - JumpGateSystem.OnApplySaveData, ground-save path — a loaded ground save in a newly
    ///     built world never touches the funnel either (the world is built by ApplySaveData
    ///     before the event fires). Reapply hides the new world's space side on load.
    ///   - No hook is needed for inter-world gate jumps: they are space-to-space, the destination
    ///     world is built before the teleport, and the player is already in space.
    ///
    /// Known caveat, same as SpaceVisibility: the side is read from JumpGateSystem.IsInSpace, which
    /// is only ever set true by OnApplySaveData and never set false there. Loading a ground save
    /// from the pause menu while in space leaves it stale-true, so both visibility classes apply
    /// the space side until the next gate. A fresh load from the main menu (the normal case) is
    /// correct.
    /// </summary>
    public static class GroundVisibility
    {
        // Scene-root prefixes hidden while on the ground. A prefix scan (not GameObject.Find)
        // is what finds DUPLICATED names: BuildMoon names every non-Vossk world's moon "Moon",
        // MoonStation / MoonLander / MoonNpcSpawner are likewise one name per world, and the
        // moon NPCs are scene roots named "MoonNPC_*". Find would return only the first of
        // each; the root scan finds them all. No ground-side object starts with "Moon" outside
        // the moon family (verified 2026-12-08), so the bare "Moon" prefix is safe.
        private static readonly string[] s_spaceRootPrefixes = new string[]
        {
            "Moon",             // the moons (15 x "Moon" + "MoonVossk"), the moon station +
                                // dock zone (MoonStation*, MoonStationDockZone*), the parked
                                // lander (MoonLander*), the moon NPC spawner (MoonNpcSpawner*)
                                // and the moon NPCs themselves (MoonNPC_MoonRover_0, ...).
            "SpaceAsteroid",    // asteroid belt roots (SpaceAsteroidsVossk, SpaceAsteroidsMars, ...).
                                // There is no bare "SpaceAsteroids" root — the Terran belt lives on
                                // the SpaceEnvironment host (see s_hostChildPrefixes).
            "SpaceTraffic",     // traffic roots (SpaceTrafficVossk, ...).
            "SpaceCreatures",   // creature roots (SpaceCreaturesVossk, ...).
            "SpaceStation",     // space stations (SpaceStation, SpaceStationVossk, ...).
            "JumpGateSpace",    // return gates (JumpGateSpace, JumpGateSpaceVossk, ...).
            "SystemJumpGate",   // build #404: the ONE prev/next system gate per system
                                // (SystemJumpGate<World>) — space-side like the return
                                // gate; without this prefix it stood in the planet sky.
            "InterWorldGate",   // all inter-world rings (InterWorldGate, InterWorldGateTerranEast, ...).
            "Planet",           // build #391: planet spheres + atmospheres + Saturn ring
                                // (Planet<World>, PlanetAtmosphere<World>, PlanetSaturnRing) —
                                // scene roots, space backdrop only. No ground-side root starts
                                // with "Planet" (neighbor roots are host children named
                                // "NeighborPlanets_<Host>", not collected here).
            // 2026-12-15 (build #390 / v382 — Dune system):
            // no new prefix needed — every Dune space root
            // already matches above by construction
            // (SpaceStation<World>, JumpGateSpace<World>,
            // InterWorldGate<World>Grid27..50,
            // SpaceTraffic<World>, SpaceAsteroids<World>).
            // Neighbor-planet roots (NeighborPlanets_<Host>,
            // children of the SpaceEnvironment host) are
            // deliberately NOT collected here: UpdateNeighbor-
            // Planets shows only the current host's sky, and
            // collecting them would fight that toggling.
        };

        // Children of the SpaceEnvironment host hidden while on the ground. The Terran belt,
        // traffic and creatures are components added to the host (SpaceEnvironment.Awake), so
        // their rocks / ships / drifters are host children, not scene roots. Build #391 adds
        // the backdrop shells (StarShell<World>, NebulaShell<World>, CorridorStars) — they
        // were only ever hidden by the old 1000 m ground far plane, and ChaseCamera's 3000 m
        // far floor exposed their near side as black sky sectors over the planet skybox.
        // NeighborPlanets_<Host> children deliberately still do NOT match: UpdateNeighbor-
        // Planets owns their visibility (space + current host only).
        private static readonly string[] s_hostChildPrefixes = new string[]
        {
            "SpaceAsteroid",    // Terran belt rocks SpaceAsteroid0..23.
            "SpaceTrafficShip", // Terran traffic ships SpaceTrafficShip0..39.
            "SpaceCreature_",   // Terran drifters SpaceCreature_SpaceWhale_0..,
                                // SpaceCreature_VoidJellyfish_0...
            "StarShell",        // build #391: per-world star shells (radius 2300 m).
            "NebulaShell",      // build #391: per-world nebula shells (radius 2500 m).
            "CorridorStars",    // build #391: corridor star parent (host child).
            "NeighborPlanets_", // build #404: neighbor discs hide-only
                                // on ground (blue shards in sky when
                                // their per-frame owner was dead);
                                // never force-shown in space.
        };

        // Build #404: hide-only prefixes — hidden on ground,
        // NOT restored by SetSpaceMode(true). Their per-frame
        // owners (UpdateNeighborPlanets / UpdateBackdropShells)
        // decide visibility in space; force-showing every
        // world's shells/neighbors on entry flickered.
        private static readonly string[] s_hideOnlyPrefixes = new string[]
        {
            "NeighborPlanets_", "StarShell", "NebulaShell",
            "CorridorStars",
        };

        private static bool IsHideOnly(GameObject go)
        {
            for (int i = 0; i < s_hideOnlyPrefixes.Length; i++)
            {
                if (go.name.StartsWith(s_hideOnlyPrefixes[i]))
                {
                    return true;
                }
            }
            return false;
        }

        // Persistent cache — never cleared (a hidden object cannot be found again, same as
        // SpaceVisibility). Destroyed entries are pruned on the next SetSpaceMode call.
        private static readonly List<GameObject> s_cached = new List<GameObject>();
        private static readonly HashSet<GameObject> s_cachedSet =
            new HashSet<GameObject>();

        // Build #403 (Jesse v394: asteroids still in the sky at
        // Io Ombak, ALT 138, blue sky + land + belt together):
        // root-prefix collection alone missed the belt on device
        // (parented/renamed/late-built root, or a root re-activated
        // after the funnel). Mirror SpaceVisibility's belt-and-
        // braces: while NOT in space every Renderer under a cached
        // space root is disabled outright (prior state remembered,
        // restored exactly in space), so even a re-activated root
        // draws nothing. NO asteroids in ANY planet's sky.
        private static readonly Dictionary<Renderer, bool> s_rendererWasEnabled =
            new Dictionary<Renderer, bool>();
        private static int s_lastComponentScanFrame = -100000;

        private static void Cache(GameObject go)
        {
            // Build #404: NEVER cache the SpaceEnvironment host.
            // Terran belt/traffic/creatures are components on it,
            // so component collection pulled the host in and the
            // ground funnel SetActive(false) on it — killing
            // UpdateBackdropShells/UpdateNeighborPlanets and every
            // host child (shells, neighbor roots). Its space-side
            // children are collected individually below.
            if (go != null && go.name != "SpaceEnvironment"
                && go.GetComponent<SpaceEnvironment>() == null
                && s_cachedSet.Add(go))
            {
                s_cached.Add(go);
            }
        }

        // Build #432 (Jesse space-lag video): renderer-traversal
        // latch, mirroring SpaceVisibility. Reapply runs every
        // 60-120 frames on the ground; re-traversing every
        // cached space root's renderers each pass is the same
        // recurring hitch #404 throttled the component scan for.
        // Full traversal on mode transition / 600-frame
        // backstop; newly cached roots only in between.
        private static int s_lastAppliedMode = -1;
        private static int s_lastRendererSweepFrame = -100000;

        private static void SetSpaceRenderersEnabled(bool enabled,
            int startIndex = 0)
        {
            for (int i = startIndex; i < s_cached.Count; i++)
            {
                GameObject go = s_cached[i];
                if (go == null)
                {
                    continue;
                }
                Renderer[] renderers =
                    go.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < renderers.Length; r++)
                {
                    Renderer rend = renderers[r];
                    if (rend == null)
                    {
                        continue;
                    }
                    if (!enabled)
                    {
                        if (!s_rendererWasEnabled.ContainsKey(rend))
                        {
                            s_rendererWasEnabled[rend] = rend.enabled;
                        }
                        rend.enabled = false;
                    }
                    else if (s_rendererWasEnabled.TryGetValue(rend, out bool was))
                    {
                        // was || current: a renderer re-enabled
                        // while hidden (asteroid respawn, garage
                        // close) must not be switched back off.
                        rend.enabled = was || rend.enabled;
                    }
                }
            }
            if (enabled)
            {
                s_rendererWasEnabled.Clear();
            }
        }

        /// <summary>Re-applies the space-side visibility for the current side (space vs ground).</summary>
        public static void Reapply()
        {
            SetSpaceMode(JumpGateSystem.IsInSpace);
        }

        /// <summary>
        /// Shows the space-side objects when inSpace, hides them otherwise. Idempotent — a
        /// call that changes nothing logs nothing.
        /// </summary>
        public static void SetSpaceMode(bool inSpace)
        {
            bool modeChanged =
                s_lastAppliedMode != (inSpace ? 1 : 0);
            int cachedBefore = s_cached.Count;
            Collect();
            if (!inSpace)
            {
                // Build #404: registry sweep — every rock ever
                // spawned (Asteroid.All), name/parent/collection
                // free, every world. A rock that escaped root
                // collection still draws nothing over land.
                System.Collections.Generic.List<Asteroid> rocks =
                    Asteroid.All;
                for (int i = 0; i < rocks.Count; i++)
                {
                    Asteroid rock = rocks[i];
                    if (rock == null)
                    {
                        continue;
                    }
                    Renderer rend =
                        rock.GetComponent<Renderer>();
                    if (rend != null && rend.enabled)
                    {
                        rend.enabled = false;
                    }
                }
            }
            if (!inSpace)
            {
                if (modeChanged
                    || Time.frameCount
                        - s_lastRendererSweepFrame >= 600)
                {
                    s_lastRendererSweepFrame = Time.frameCount;
                    SetSpaceRenderersEnabled(false);
                }
                else if (s_cached.Count > cachedBefore)
                {
                    SetSpaceRenderersEnabled(false, cachedBefore);
                }
            }
            int changed = 0;
            for (int i = s_cached.Count - 1; i >= 0; i--)
            {
                GameObject go = s_cached[i];
                if (go == null)
                {
                    s_cachedSet.Remove(go);
                    s_cached.RemoveAt(i);
                    continue;
                }
                // Build #404: hide-only objects stay as their
                // per-frame owner left them in space.
                if (inSpace && IsHideOnly(go))
                {
                    continue;
                }
                if (go.activeSelf != inSpace)
                {
                    go.SetActive(inSpace);
                    changed++;
                }
            }
            if (inSpace && modeChanged)
            {
                SetSpaceRenderersEnabled(true);
            }
            s_lastAppliedMode = inSpace ? 1 : 0;
            if (changed > 0)
            {
                Debug.Log("[GroundVisibility] " + (inSpace ? "Restored " : "Hid ")
                    + changed + " space-side objects (" + s_cached.Count + " tracked).");
            }
        }

        private static void CacheComponents<T>() where T : Component
        {
            T[] found = Resources.FindObjectsOfTypeAll<T>();
            for (int i = 0; i < found.Length; i++)
            {
                T comp = found[i];
                if (comp == null || comp.gameObject == null
                    || !comp.gameObject.scene.IsValid()
                    || !comp.gameObject.scene.isLoaded)
                {
                    continue;
                }
                Cache(comp.gameObject);
            }
        }

        private static void Collect()
        {
            // Scene-root prefixes (finds every root, including duplicated names).
            GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                GameObject root = roots[r];
                if (root == null || s_cachedSet.Contains(root))
                {
                    continue;
                }
                for (int p = 0; p < s_spaceRootPrefixes.Length; p++)
                {
                    if (root.name.StartsWith(s_spaceRootPrefixes[p]))
                    {
                        Cache(root);
                        break;
                    }
                }
            }
            // Build #403: component-based collection, name/parent-
            // free (SpaceVisibility's shape). Every belt / traffic /
            // creature host and every individual asteroid rock is
            // space-side by definition, whatever its root is called
            // or parented under — all 186 worlds, current and
            // future, with no prefix list to fall behind.
            // Build #404: component scan throttled — four
            // FindObjectsOfTypeAll sweeps every second with
            // hundreds of built worlds is a recurring hitch
            // that reads as flicker. Root-prefix scan above
            // runs every call; belts also self-hide and the
            // Asteroid.All registry sweep needs no scan.
            if (Time.frameCount - s_lastComponentScanFrame >= 600
                || s_lastComponentScanFrame < 0)
            {
                s_lastComponentScanFrame = Time.frameCount;
                CacheComponents<SpaceAsteroids>();
                CacheComponents<SpaceTraffic>();
                CacheComponents<SpaceCreatures>();
                CacheComponents<Asteroid>();
            }
            // The SpaceEnvironment host's children (Terran belt / traffic / creatures).
            GameObject host = GameObject.Find("SpaceEnvironment");
            if (host != null)
            {
                Transform ht = host.transform;
                for (int c = 0; c < ht.childCount; c++)
                {
                    GameObject child = ht.GetChild(c).gameObject;
                    if (child == null || s_cachedSet.Contains(child))
                    {
                        continue;
                    }
                    for (int p = 0; p < s_hostChildPrefixes.Length; p++)
                    {
                        if (child.name.StartsWith(s_hostChildPrefixes[p]))
                        {
                            Cache(child);
                            break;
                        }
                    }
                }
            }
        }
    }
}
