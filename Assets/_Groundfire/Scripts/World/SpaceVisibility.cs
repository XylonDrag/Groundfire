using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Groundfire
{
    /// <summary>
    /// 2026-12-02 (build #37, Jesse): "You should not be able to see the land area from space."
    /// In space near the Moon Station the whole land-side world was plainly visible floating in
    /// the blackness — the terrain slab (brown-sided, coloured town strips on top) and the blue
    /// ocean band — while the planet sphere below was correct.
    ///
    /// ROOT CAUSE: JumpGateSystem.ApplySpaceRendering() hid the ground world only with the camera
    /// far clip plane (6000 m), on the assumption "Ground terrain is ~7 km away". That distance
    /// is wrong. The space zone is clamped to x 7000..9000, y 60..500 (SpaceCenterX 8000,
    /// SpaceHalfExtent 1000, SpaceMinY 60, SpaceMaxY 500); the ocean reaches x 5000 (2-3 km from
    /// any legal space position) and the terrain reaches x 3300 (3.7-4.7 km). Both are inside the
    /// 6000 m far clip at EVERY legal space position, so the clip never hid them. The fix is to
    /// hide the land-side roots outright while JumpGateSystem.IsInSpace is true, and restore them
    /// on return. The far clip stays as it is (a second layer of culling for distant objects).
    ///
    /// WHAT IS HIDDEN (land-side only, both worlds + stunt area). Every entry is an object that
    /// is unconditionally active whenever it exists — no builder ever SetActive(false) on one of
    /// these roots (TownBuilder's SetActive calls are on garage building parts, children of the
    /// town roots) — so restoring is a plain SetActive(true):
    ///   Terrain, TerrainVossk, TerrainVoid, TerrainMars,
    ///     TerrainNivelian, TerrainMidorian, TerrainPirate,
    ///     TerrainOctopod, TerrainGrey, TerrainBobolian, TerrainCeti,
    ///     TerrainLeonid, TerrainOccular, TerrainOldOnes, TerrainKaamo,
    ///     TerrainStunt, TerrainMarsRect — the terrain meshes
    ///     (children of the TerrainGenerator scene host; the host
    ///     itself stays enabled, so SampleHeight keeps working and
    ///     no builder Update is paused). Water has no terrain.
    ///   OceanBuilder — the whole ocean root: water bands, seabed, bridge, Oil Rig, Sky Station,
    ///     water station, guide beacons, garage zones (both worlds build into this one root).
    ///     Hiding it pauses OceanBuilder.Update (water scroll + underwater fog) and OceanFishing
    ///     — all in-world only, and all resume on return.
    ///   OceanStations — the extra water/deep stations (own root; its Update is environment-only).
    ///   TownBuilder (+ Vossk/Void/Mars/Nivelian/Midorian/Pirate/
    ///     Octopod/Grey/Bobolian/Ceti/Leonid/Occular/OldOnes/Kaamo/
    ///     Water) — the ground towns per world, with buildings, roads,
    ///     props, city glass and the sunset clouds (all children of the builder hosts).
    ///     DayNightCycle is a SEPARATE root and is NOT touched — ApplySpaceRendering /
    ///     RestoreGroundRendering keep owning its enabled flag.
    ///   RoadBuilder (+ Vossk/Void/Mars and the 12 new worlds — no
    ///     Water, it has no roads), PropPlacer (+ Vossk/Void/Mars and
    ///     the 12 new worlds + Water) — roads, driveways, glows,
    ///     rails and ground props (children of the builder hosts; neither builder has an Update).
    ///   StuntArea — the CD2 stunt area (build #103: the exact LVL1
    ///     copy, 457 props; no volcano — LVL1 has none, and the
    ///     "StuntVolcano" root no longer exists). The stunt rect
    ///     (x 60000..61500) sits ~30 km east of the Vossk space zone,
    ///     far beyond the far clip — it never renders from space, and
    ///     it is hidden by name here anyway.
    ///   StuntGateTerran, StuntGateReturn — the magenta ground/stunt gates + light columns.
    ///     The "StuntGate" component host stays enabled (its Update only pulses the disc
    ///     material — invisible while hidden, harmless).
    ///   StuntCourses — the 2 real race courses' 23 gate rings live
    ///     under this root's ring objects (see prefixes). Hiding it
    ///     pauses StuntCourses.Update (proximity/popup logic) — nothing
    ///     can trigger 31+ km from the courses, and it resumes on
    ///     return. Its StuntCourseUI popup child is hidden with it; the
    ///     popup can never be open in space (it only opens within
    ///     500 m of a course start on the ground and dismisses 1200 m
    ///     out — the nearest space gate is 31+ km away).
    ///   SkyRingCourse — the sky course root (the 300 m gold start beacon is a child). Hiding it
    ///     pauses SkyRingCourse.Update the same way; its RingCourseUI popup child follows the
    ///     same argument as StuntCourses. The 15 rings themselves are scene roots (see prefixes).
    /// Scene-root PREFIXES (course rings are scene roots, not children of the course roots):
    ///   "RingCourse_Ring" — the 15 sky rings (SkyRingCourse.RingCount, x = 1500, y = 120).
    ///   "StuntCourse_" — the 23 stunt-course gate rings (the trailing underscore keeps the
    ///     "StuntCourses" root itself out of the prefix match; it is hidden by exact name).
    ///
    /// WHAT STAYS VISIBLE, no exceptions: the planet + atmosphere, stars, asteroids, the moon,
    /// the Moon Station / Space Station / space dock, the jump gates (ground + inter-world +
    /// return), space NPC traffic, the player's ship, and all HUD/marker UI. The mine
    /// (UndergroundMine) is out of scope and is never touched.
    ///
    /// DELIBERATELY NOT HIDDEN: ground NPCs (NpcSpawner / NpcSpawnerVossk) and ambient creatures
    /// (CreatureSpawner / CreatureSpawnerVossk) — car/fish-sized, ~4 km away at the nearest legal
    /// space position, sub-pixel; hiding the spawner roots would also freeze their spawn logic,
    /// and mine creatures share the CreatureSpawner root. The invisible "StuntGateTrigger" and
    /// "OceanBubbles" (underwater, DontDestroyOnLoad) are skipped for the same reason.
    ///
    /// DRIVEN BY the existing rendering-swap funnel, not a poll: JumpGateSystem.ApplySpaceRendering
    /// calls SetSpaceMode(true) and RestoreGroundRendering calls SetSpaceMode(false), so every
    /// transition is covered — gate jump, Kahdor TeleportPlayer, space-save restore
    /// (RestoreSpaceAfterLoad) and the grounded-in-world safety net. VosskWorld and StuntArea call
    /// Reapply() when their builds complete, because a world can be built WHILE the player is
    /// already in space (the inter-world jump builds Vossk before teleporting) — the newly built
    /// land-side objects must start hidden and appear on return. SetSpaceMode is idempotent, so
    /// repeated jumps and re-applies cannot leak a hidden object.
    ///
    /// COLLECTION: roots are re-collected (GameObject.Find by exact name + a scene-root prefix
    /// scan) on every call and merged into a persistent cache — never cleared, because a hidden
    /// object cannot be found again and the cache is the only handle back to it. Collection runs
    /// once per jump / world build, never per frame.
    /// </summary>
    public static class SpaceVisibility
    {
        // Exact GameObject names hidden while in space (see the header for what each covers).
        // 2026-12-05 (build #145 — Void homeworld): the Void
        // land-side roots (TerrainVoid / TownBuilderVoid /
        // RoadBuilderVoid / PropPlacerVoid — built by #146-#149;
        // GameObject.Find returns null until they exist, so
        // listing them now is a no-op until the builders land).
        // The Void space station / gates live in space and are
        // never hidden; the Void ocean is lava, built into the
        // same OceanBuilder root pattern by #146.
        // 2026-12-08 (build #283 — Jesse: "The land should be
        // hidden from space"): the Mars + new-world land-side
        // roots were never added when those worlds landed (#186
        // Mars, #257 Nivelian/Midorian/Pirate, #260 seven worlds,
        // #264 Kaamo, #266 Water), so each of those worlds' terrain
        // / towns / roads / props stayed visible from its own space.
        // TerrainMarsRect is the CD2 rect patch (TerrainGenerator
        // ~line 1271, explicitly noted there as NOT in this list).
        // Water has no terrain and no roads (all water), but it does
        // have TownBuilderWater / PropPlacerWater. GameObject.Find
        // returns null for any root that does not exist yet, so
        // listing a root before its builder lands is a no-op.
        // 2026-12-11 (build #343 — Rebuild Piece 10): the four
        // copy worlds' land roots, missing since v306 — without
        // these, a built copy world's terrain/towns/roads/props
        // stayed visible from its space beside the planet sphere.
        // Names verified against the builders (TerrainGenerator
        // "Terrain"+suffix; TownBuilder/RoadBuilder/PropPlacer
        // "<Builder><Copy>" GameObjects).
        private static readonly string[] s_landRoots = new string[]
        {
            "Terrain",
            "TerrainVossk",
            "TerrainVoid",
            "TerrainMars",
            "TerrainNivelian",
            "TerrainMidorian",
            "TerrainPirate",
            "TerrainOctopod",
            "TerrainGrey",
            "TerrainBobolian",
            "TerrainCeti",
            "TerrainLeonid",
            "TerrainOccular",
            "TerrainOldOnes",
            "TerrainKaamo",
            "TerrainVossk2",
            "TerrainNivelian2",
            "TerrainMidorian2",
            "TerrainPirate2",
            // 2026-12-12 (build #377 — Sol planet worlds)
            "TerrainMercury",
            "TerrainVenus",
            "TerrainJupiter",
            "TerrainSaturn",
            "TerrainUranus",
            "TerrainNeptune",
            "TerrainPluto", "TerrainEarth", // build #383
            "TerrainStunt",
            "TerrainMarsRect",
            "OceanBuilder",
            "OceanStations",
            "TownBuilder",
            "TownBuilderVossk",
            "TownBuilderVoid",
            "TownBuilderMars",
            "TownBuilderNivelian",
            "TownBuilderMidorian",
            "TownBuilderPirate",
            "TownBuilderOctopod",
            "TownBuilderGrey",
            "TownBuilderBobolian",
            "TownBuilderCeti",
            "TownBuilderLeonid",
            "TownBuilderOccular",
            "TownBuilderOldOnes",
            "TownBuilderKaamo",
            "TownBuilderWater",
            "TownBuilderVossk2",
            "TownBuilderNivelian2",
            "TownBuilderMidorian2",
            "TownBuilderPirate2",
            // 2026-12-12 (build #377 — Sol planet worlds)
            "TownBuilderMercury",
            "TownBuilderVenus",
            "TownBuilderJupiter",
            "TownBuilderSaturn",
            "TownBuilderUranus",
            "TownBuilderNeptune",
            "TownBuilderPluto", "TownBuilderEarth", // build #383
            "RoadBuilder",
            "RoadBuilderVossk",
            "RoadBuilderVoid",
            "RoadBuilderMars",
            "RoadBuilderNivelian",
            "RoadBuilderMidorian",
            "RoadBuilderPirate",
            "RoadBuilderOctopod",
            "RoadBuilderGrey",
            "RoadBuilderBobolian",
            "RoadBuilderCeti",
            "RoadBuilderLeonid",
            "RoadBuilderOccular",
            "RoadBuilderOldOnes",
            "RoadBuilderKaamo",
            "RoadBuilderVossk2",
            "RoadBuilderNivelian2",
            "RoadBuilderMidorian2",
            "RoadBuilderPirate2",
            // 2026-12-12 (build #377 — Sol planet worlds)
            "RoadBuilderMercury",
            "RoadBuilderVenus",
            "RoadBuilderJupiter",
            "RoadBuilderSaturn",
            "RoadBuilderUranus",
            "RoadBuilderNeptune",
            "RoadBuilderPluto", "RoadBuilderEarth", // build #383
            "PropPlacer",
            "PropPlacerVossk",
            "PropPlacerVoid",
            "PropPlacerMars",
            "PropPlacerNivelian",
            "PropPlacerMidorian",
            "PropPlacerPirate",
            "PropPlacerOctopod",
            "PropPlacerGrey",
            "PropPlacerBobolian",
            "PropPlacerCeti",
            "PropPlacerLeonid",
            "PropPlacerOccular",
            "PropPlacerOldOnes",
            "PropPlacerKaamo",
            "PropPlacerWater",
            "PropPlacerVossk2",
            "PropPlacerNivelian2",
            "PropPlacerMidorian2",
            "PropPlacerPirate2",
            // 2026-12-12 (build #377 — Sol planet worlds)
            "PropPlacerMercury",
            "PropPlacerVenus",
            "PropPlacerJupiter",
            "PropPlacerSaturn",
            "PropPlacerUranus",
            "PropPlacerNeptune",
            "PropPlacerPluto", "PropPlacerEarth", // build #383
            "StuntArea",
            "StuntVolcano",
            "StuntGateTerran",
            "StuntGateReturn",
            "StuntCourses",
            "SkyRingCourse",
            "ArrakisDressing",
        };

        // Scene-root prefixes hidden while in space (course rings are scene roots).
        private static readonly string[] s_landRootPrefixes = new string[]
        {
            "RingCourse_Ring",
            "StuntCourse_",
        };

        // Persistent cache — never cleared (a hidden object cannot be found again).
        private static readonly List<GameObject> s_cached = new List<GameObject>();
        // Build #392: membership mirror of s_cached. The generic
        // scene scan below tests every GameObject once a second;
        // List.Contains over the cache would make that quadratic.
        private static readonly HashSet<GameObject> s_cachedSet =
            new HashSet<GameObject>();

        // Build #393 (Jesse v384 screenshot: tan land plane still
        // visible from space): SetActive alone did not keep the
        // land hidden on device. The space zone sits directly
        // over the terrain rect (local x -2550..-550 inside
        // terrain x -3300..3300), so any root that is missed,
        // duplicated, or re-activated by a later builder pass
        // shows as the full tan slab under the ship. Belt and
        // braces: while in space every Renderer and every Unity
        // Terrain component under a cached land root is disabled
        // outright (prior enabled state remembered and restored
        // exactly on return), so even a re-activated root draws
        // nothing. Terrain is NOT a Renderer subclass, which is
        // why it is handled separately.
        private static readonly Dictionary<Renderer, bool> s_rendererWasEnabled =
            new Dictionary<Renderer, bool>();
        private static readonly Dictionary<Terrain, bool> s_terrainWasEnabled =
            new Dictionary<Terrain, bool>();

        // Build #432 (Jesse space-lag video): full-collect latch.
        // The 1 s space safety net used to run the full Collect()
        // (FindObjectsOfTypeAll over every scene object + seven
        // component sweeps) and re-traverse every land root's
        // renderers on EVERY pass -- a once-a-second hitch in
        // space only. GroundVisibility got this latch in #404;
        // the space side now matches: full collect on mode
        // transition / world change / every 600 frames, cheap
        // root scan in between (CollectRootsOnly).
        private static int s_lastFullCollectFrame = -100000;
        private static int s_lastAppliedMode = -1;
        private static WorldId s_lastCollectWorld = (WorldId)(-1);

        private static void SetLandRenderersEnabled(bool enabled,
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
                        rend.enabled = was;
                    }
                }
                Terrain[] terrains =
                    go.GetComponentsInChildren<Terrain>(true);
                for (int t = 0; t < terrains.Length; t++)
                {
                    Terrain terrain = terrains[t];
                    if (terrain == null)
                    {
                        continue;
                    }
                    if (!enabled)
                    {
                        if (!s_terrainWasEnabled.ContainsKey(terrain))
                        {
                            s_terrainWasEnabled[terrain] = terrain.enabled;
                        }
                        terrain.enabled = false;
                    }
                    else if (s_terrainWasEnabled.TryGetValue(terrain, out bool wasT))
                    {
                        terrain.enabled = wasT;
                    }
                }
            }
            if (enabled)
            {
                s_rendererWasEnabled.Clear();
                s_terrainWasEnabled.Clear();
            }
        }

        // Build #392 (Jesse: "The landmass is still visible from
        // space — it should be invisible from any space"): land
        // builder prefixes for the generic scan. A name matches
        // only as <prefix><WorldId enum name> (or bare prefix for
        // Terran, or TerrainStunt / TerrainMarsRect), so the
        // TerrainGenerator host and builder children (TownNeon_*,
        // Roads*, OceanWater*) are never matched, and every
        // current/future world (Sol, Earth, Dune, GoF2, Neox,
        // GoF1, Alliances) is covered with no list edit.
        private static readonly string[] s_landBuilderPrefixes = new string[]
        {
            "Terrain", "TownBuilder", "RoadBuilder", "PropPlacer",
        };
        private static HashSet<string> s_worldSuffixes;

        private static bool IsLandRootName(string name)
        {
            if (name == "OceanBuilder" || name == "OceanStations"
                || name == "StuntArea" || name == "StuntVolcano"
                || name == "StuntGateTerran" || name == "StuntGateReturn"
                || name == "StuntCourses" || name == "SkyRingCourse"
                || name == "ArrakisDressing")
            {
                return true;
            }
            if (s_worldSuffixes == null)
            {
                s_worldSuffixes = new HashSet<string>(
                    System.Enum.GetNames(typeof(WorldId)));
                s_worldSuffixes.Add("");
                s_worldSuffixes.Add("Stunt");
                s_worldSuffixes.Add("MarsRect");
                s_worldSuffixes.Add("Water");
            }
            for (int p = 0; p < s_landBuilderPrefixes.Length; p++)
            {
                string prefix = s_landBuilderPrefixes[p];
                if (name.StartsWith(prefix)
                    && s_worldSuffixes.Contains(name.Substring(prefix.Length)))
                {
                    return true;
                }
            }
            return false;
        }

        private static void Cache(GameObject go)
        {
            if (go != null && s_cachedSet.Add(go))
            {
                s_cached.Add(go);
            }
        }

        /// <summary>Re-applies the visibility for the current side (space vs ground).</summary>
        public static void Reapply()
        {
            SetSpaceMode(JumpGateSystem.IsInSpace);
        }

        // Build #432: cheap between-full-collects scan. Scene
        // roots by land-root name pattern (town/road/prop/ocean
        // builder hosts are roots) plus the TerrainGenerator
        // host's children (terrain roots live there). Catches a
        // world built while in space within the 1 s net without
        // sweeping every object in the scene.
        private static void CollectRootsOnly()
        {
            GameObject[] roots =
                SceneManager.GetActiveScene().GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                GameObject root = roots[r];
                if (root == null || s_cachedSet.Contains(root))
                {
                    continue;
                }
                if (IsLandRootName(root.name))
                {
                    Cache(root);
                    continue;
                }
                for (int p = 0; p < s_landRootPrefixes.Length; p++)
                {
                    if (root.name.StartsWith(s_landRootPrefixes[p]))
                    {
                        Cache(root);
                        break;
                    }
                }
            }
            GameObject host = GameObject.Find("TerrainGenerator");
            if (host != null)
            {
                Transform ht = host.transform;
                for (int c = 0; c < ht.childCount; c++)
                {
                    GameObject child = ht.GetChild(c).gameObject;
                    if (child != null
                        && !s_cachedSet.Contains(child)
                        && IsLandRootName(child.name))
                    {
                        Cache(child);
                    }
                }
            }
        }

        /// <summary>Hides the land-side world when inSpace, restores it otherwise. Idempotent.</summary>
        public static void SetSpaceMode(bool inSpace)
        {
            // Build #432: see the latch note above. Full collect
            // on transition / world change / 600-frame backstop;
            // root scan + new-roots-only renderer work between.
            bool modeChanged =
                s_lastAppliedMode != (inSpace ? 1 : 0);
            bool fullCollect = modeChanged
                || GameManager.CurrentWorld != s_lastCollectWorld
                || Time.frameCount - s_lastFullCollectFrame >= 600;
            int cachedBefore = s_cached.Count;
            if (fullCollect)
            {
                s_lastFullCollectFrame = Time.frameCount;
                s_lastCollectWorld = GameManager.CurrentWorld;
                Collect(inSpace);
            }
            else
            {
                CollectRootsOnly();
            }
            if (inSpace)
            {
                if (fullCollect)
                {
                    SetLandRenderersEnabled(false);
                }
                else if (s_cached.Count > cachedBefore)
                {
                    SetLandRenderersEnabled(false, cachedBefore);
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
                bool wantActive = !inSpace;
                if (go.activeSelf != wantActive)
                {
                    go.SetActive(wantActive);
                    changed++;
                }
            }
            if (!inSpace && modeChanged)
            {
                SetLandRenderersEnabled(true);
            }
            s_lastAppliedMode = inSpace ? 1 : 0;
            if (changed > 0)
            {
                Debug.Log("[SpaceVisibility] " + (inSpace ? "Hid " : "Restored ")
                    + changed + " land-side objects (" + s_cached.Count + " tracked).");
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

        private static void CollectRoot(string name)
        {
            Cache(GameObject.Find(name));
        }

        // Re-collects the land-side roots and merges them into the cache. GameObject.Find only
        // finds ACTIVE objects, so this runs on every call: objects built since the last call
        // (a world built while in space) are picked up here, and objects already hidden stay
        // tracked through the cache.
        // Build #397 (Jesse 2026-12-17, v387 screenshot: tan land
        // plane still visible from space, ALT 231, photo freeze):
        // name/component collection has now missed the plane on
        // device three rounds running, so collection no longer
        // trusts names alone. While in space, any ACTIVE renderer
        // whose world bounds are a huge flat slab at ground level
        // (>=1500 m x >=1000 m, height <=35% of the long side,
        // centre y < 800) is land by geometry whatever it is
        // called and is cached/killed/restored like every other
        // land root. Excluded by ancestor name: planet discs and
        // rings, moon, stations, gates, hangar, vehicles/traffic/
        // creatures (a flat 7.5 km City Destroyer must never be
        // hidden), sky/nebula/star shells; also anything whose
        // bounds contain the player (own ship) or centre within
        // 100 m of the player. Planet spheres are excluded by the
        // flatness ratio alone (height == width).
        private static readonly string[] s_sweepExclusions = new string[]
        {
            "Planet", "Moon", "Station", "Gate", "Hangar", "Vehicle",
            "Traffic", "Creature", "Wingman", "Asteroid", "Sky",
            "Nebula", "Star", "Player", "Npc", "NPC", "Ring",
            "Saturn", "Jupiter", "Backdrop", "Corridor",
        };

        private static WorldId s_lastSweepWorld = (WorldId)(-1);
        private static int s_lastSweepFrame = -100000;

        private static bool SweepExcluded(GameObject go, Bounds bounds)
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.PlayerVehicle != null)
            {
                Vector3 playerPos = gm.PlayerVehicle.transform.position;
                if (bounds.Contains(playerPos)
                    || Vector3.Distance(bounds.center, playerPos) < 100f)
                {
                    return true;
                }
            }
            for (Transform t = go.transform; t != null; t = t.parent)
            {
                string n = t.name;
                for (int i = 0; i < s_sweepExclusions.Length; i++)
                {
                    if (n.IndexOf(s_sweepExclusions[i],
                            System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static void CollectGeometricLandSlabs()
        {
            Renderer[] renderers = Resources.FindObjectsOfTypeAll<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer rend = renderers[i];
                if (rend == null || !rend.enabled
                    || rend.gameObject == null
                    || !rend.gameObject.scene.IsValid()
                    || !rend.gameObject.scene.isLoaded
                    || !rend.gameObject.activeInHierarchy
                    || s_cachedSet.Contains(rend.gameObject))
                {
                    continue;
                }
                Bounds b = rend.bounds;
                Vector3 size = b.size;
                float longest = Mathf.Max(size.x, size.z);
                if (size.x < 1500f || size.z < 1000f
                    || size.y > 0.35f * longest
                    || b.center.y >= 800f)
                {
                    continue;
                }
                if (SweepExcluded(rend.gameObject, b))
                {
                    continue;
                }
                Cache(rend.gameObject);
            }
            // Unity Terrain draws outside the Renderer list; every
            // Terrain component is already cached by type above,
            // but a terrain-sized slab check costs nothing here.
            Terrain[] terrains = Resources.FindObjectsOfTypeAll<Terrain>();
            for (int i = 0; i < terrains.Length; i++)
            {
                if (terrains[i] != null && terrains[i].gameObject != null
                    && terrains[i].gameObject.activeInHierarchy)
                {
                    Cache(terrains[i].gameObject);
                }
            }
        }

        private static void Collect(bool inSpace)
        {
            for (int i = 0; i < s_landRoots.Length; i++)
            {
                Cache(GameObject.Find(s_landRoots[i]));
            }
            // Build #392: generic land-root scan. GameObject.Find
            // above returns only the first ACTIVE object of each
            // exact name — a duplicate terrain/town/ocean root
            // (rebuilt or copy world) or a world missing from the
            // hand list stayed visible from space forever, and
            // the 1 s safety net missed it identically. Scan
            // every scene GameObject (inactive and children
            // included, so already-hidden roots are re-found and
            // duplicates are all caught) and cache every land
            // root by name pattern. Planet spheres (Planet*),
            // moon, station, gates and traffic never match.
            GameObject[] all = Resources.FindObjectsOfTypeAll<GameObject>();
            for (int i = 0; i < all.Length; i++)
            {
                GameObject go = all[i];
                if (go == null || !go.scene.IsValid()
                    || !go.scene.isLoaded)
                {
                    continue;
                }
                if (IsLandRootName(go.name))
                {
                    Cache(go);
                }
            }
            // 2026-12-15 (build #390 / v382 — Dune system):
            // the 24 Dune worlds' land roots, collected
            // generically instead of 96 literal names. Root
            // names follow the Earth/Pluto pattern
            // (Terrain/TownBuilder/RoadBuilder/PropPlacer +
            // enum name — verified for Terrain/Road/Prop
            // against their Dune builders). GameObject.Find
            // returns null until a world builds, so unbuilt
            // Dune worlds are a no-op. OceanBuilder /
            // OceanStations are shared roots, already listed.
            for (int w = WorldData.DuneFirstWorld;
                w < WorldData.DuneFirstWorld + WorldData.DuneWorldCount; w++)
            {
                string suffix = ((WorldId)w).ToString();
                CollectRoot("Terrain" + suffix);
                CollectRoot("TownBuilder" + suffix);
                CollectRoot("RoadBuilder" + suffix);
                CollectRoot("PropPlacer" + suffix);
            }
            // Build #393: component-based collection, name-free.
            // Every Unity Terrain in the scene is land by
            // definition; every builder host (town/road/prop/
            // ocean/dressing) is a land root whatever its
            // GameObject is called. The TerrainGenerator host
            // itself is NOT cached (SampleHeight must keep
            // working) — only its Terrain children are.
            CacheComponents<Terrain>();
            CacheComponents<TownBuilder>();
            CacheComponents<RoadBuilder>();
            CacheComponents<PropPlacer>();
            CacheComponents<OceanBuilder>();
            CacheComponents<OceanStations>();
            CacheComponents<ArrakisDressing>();
            if (inSpace)
            {
                // Build #403 (Jesse: flickering still happening):
                // the geometric sweep scans every Renderer in the
                // scene; running it on every 1 s safety-net pass
                // with up to 186 built worlds is a recurring hitch
                // that reads as flicker, and re-caching slabs can
                // toggle land pieces. Latch it: sweep on entering
                // space / changing world, then at most every 10 s
                // (a world built mid-space is picked up by the
                // name/component collection above immediately; the
                // sweep is only the name-free backstop).
                WorldId current = GameManager.CurrentWorld;
                if (current != s_lastSweepWorld
                    || Time.frameCount - s_lastSweepFrame >= 600)
                {
                    s_lastSweepWorld = current;
                    s_lastSweepFrame = Time.frameCount;
                    CollectGeometricLandSlabs();
                }
            }
            GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                GameObject root = roots[r];
                if (root == null || s_cachedSet.Contains(root))
                {
                    continue;
                }
                for (int p = 0; p < s_landRootPrefixes.Length; p++)
                {
                    if (root.name.StartsWith(s_landRootPrefixes[p]))
                    {
                        Cache(root);
                        break;
                    }
                }
            }
        }
    }
}
