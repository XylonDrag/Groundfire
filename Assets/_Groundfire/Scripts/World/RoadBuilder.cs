// Groundfire — roads (DESIGN.md §1). One ribbon mesh, 8 m wide, 0.15 m above
// the terrain, along the town triangle (Dusthaven -> IronFlats -> Rustport ->
// Dusthaven) plus a spur from Dusthaven to the player spawn, plus the
// 2026-11-30 new-region connectors (Forest / Savanna / Jungle / Winter /
// Mountains + the two north-row links), plus a 6 m curved driveway ribbon
// from the road to each garage door (2026-11-29 garage approach road: quadratic Bezier fillet, branch 55 m before the
// town centre, door face at the end). Static IsOnRoad / DistanceToRoad
// (and IsOnDriveway / DistanceToDriveway) are the off-road check for the
// vehicle controller and the terrain flattening; they need no scene instance.
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public class RoadBuilder : MonoBehaviour
    {
        public const float RoadWidth = 8f;
        public const float DrivewayWidth = 6f;
        public const float RoadLift = 0.15f;
        private const float SampleStep = 10f;
        // Driveway curve sampling: 20 segments (~1.9 m each) so the
        // ribbon follows the Bezier closely and the distance polyline
        // matches the visible mesh.
        private const int DrivewaySegments = 20;

        // Waypoints are static data: TerrainGenerator flattens along them
        // before any RoadBuilder instance exists.
        public static readonly Vector2[] LoopPoints = new Vector2[]
        {
            new Vector2(-600f, -600f),
            new Vector2(600f, -500f),
            new Vector2(0f, 600f),
            new Vector2(-600f, -600f)
        };

        public static readonly Vector2[] SpurPoints = new Vector2[]
        {
            new Vector2(-600f, -600f),
            new Vector2(-580f, -580f)
        };

        // 2026-11-29 (Jesse): bridge approach road — from the road
        // loop south to the bridge deck at (0, -680). The join point
        // (0, -550) sits exactly ON the southern loop leg
        // (Dusthaven (-600,-600) -> IronFlats (600,-500): at x 0 the
        // leg is at z -600 + (600/1200)*100 = -550), so the approach
        // is a T-junction off the existing road, not a new road.
        // 8 m wide like the loop; the bridge deck itself is 6 m.
        public static readonly Vector2[] BridgeApproachPoints = new Vector2[]
        {
            new Vector2(0f, -550f),
            new Vector2(0f, -680f)
        };

        // 2026-11-30 (Jesse: new towns in the five new regions):
        // connector roads linking every new town into the road graph.
        // Same T-junction discipline as the bridge approach: every
        // branch point sits ON the existing desert loop or on another
        // new connector, so the graph is connected and every new town
        // is reachable from the loop by road.
        //   ForestConnector: branch (-300, 0) sits exactly ON the
        //     western loop leg (Rustport (0,600) -> Dusthaven
        //     (-600,-600): at x -300 the leg is at z 0), west to
        //     Timberfall.
        //   SavannaConnector: branch (300, 50) sits exactly ON the
        //     eastern loop leg (IronFlats (600,-500) -> Rustport
        //     (0,600): at x 300 the leg is at z 50), east to
        //     Goldfield.
        //   JungleConnector: branches at Rustport itself (0, 600), a
        //     loop vertex, north to Canopy.
        //   WinterConnector: branches at Timberfall (-2000, 0), north
        //     to Frostholm — the Timberfall-Frostholm side link.
        //   MountainsConnector: branches at Goldfield (2000, 0),
        //     north to (2000, 2000), then the final leg to Stonepeak
        //     (2070, 2270) — the Goldfield-Stonepeak side link.
        //   NorthWestLink / NorthEastLink: the north-row links
        //     Canopy-Frostholm and Canopy-Stonepeak (the east link
        //     meets the MountainsConnector at (2000, 2000) and shares
        //     its final leg into Stonepeak).
        public static readonly Vector2[] ForestConnectorPoints = new Vector2[]
        {
            new Vector2(-300f, 0f),
            new Vector2(-2000f, 0f)
        };

        public static readonly Vector2[] SavannaConnectorPoints = new Vector2[]
        {
            new Vector2(300f, 50f),
            new Vector2(2000f, 0f)
        };

        public static readonly Vector2[] JungleConnectorPoints = new Vector2[]
        {
            new Vector2(0f, 600f),
            new Vector2(0f, 2000f)
        };

        public static readonly Vector2[] WinterConnectorPoints = new Vector2[]
        {
            new Vector2(-2000f, 0f),
            new Vector2(-2000f, 2000f)
        };

        public static readonly Vector2[] MountainsConnectorPoints = new Vector2[]
        {
            new Vector2(2000f, 0f),
            new Vector2(2000f, 2000f),
            new Vector2(2070f, 2270f)
        };

        public static readonly Vector2[] NorthWestLinkPoints = new Vector2[]
        {
            new Vector2(0f, 2000f),
            new Vector2(-2000f, 2000f)
        };

        public static readonly Vector2[] NorthEastLinkPoints = new Vector2[]
        {
            new Vector2(0f, 2000f),
            new Vector2(2000f, 2000f)
        };

        // Every road polyline (loop + spur + bridge approach + the
        // seven new-region connectors): the ribbon, glow, dashes,
        // arches, guardrails and planters all walk this list, so the
        // connectors get the full road treatment; NearestRoadPoint
        // (terrain flattening, off-road check, splatmap) sees them too.
        private static readonly Vector2[][] RoadPolylines = new Vector2[][]
        {
            LoopPoints, SpurPoints, BridgeApproachPoints,
            ForestConnectorPoints, SavannaConnectorPoints, JungleConnectorPoints,
            WinterConnectorPoints, MountainsConnectorPoints,
            NorthWestLinkPoints, NorthEastLinkPoints
        };

        // 2026-12-02 (galaxy map, build 17 — Vossk copy): the same
        // road graph at +20,000 m X — every polyline offset, same
        // shapes. The query functions below check BOTH networks
        // (they are ~14,000 m apart, so the nearest is always the
        // caller's own world); the builders walk one set or the
        // other. AllRoadPolylines stays Terran — NPC spawning is
        // build 2b and only ever spawns in Terran today.
        private static readonly Vector2[][] VosskRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.WorldOffsetX);

        // 2026-12-05 (build #147 — Void homeworld): the same road
        // graph at +40,000 m X — every polyline offset, same shapes.
        private static readonly Vector2[][] VoidRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.VoidOffsetX);

        // 2026-12-06 (build #186 — Martian Prime): the same road
        // graph at +60,000 m X — every polyline offset, same shapes.
        private static readonly Vector2[][] MarsRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.MarsOffsetX);

        // 2026-12-08 (build #257): the same road graph at
        // +80,000 / +100,000 m X for Nivelian / Midorian — every
        // polyline offset, same shapes.
        private static readonly Vector2[][] NivelianRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.NivelianOffsetX);

        private static readonly Vector2[][] MidorianRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.MidorianOffsetX);

        // 2026-12-08 (build #260): the same road graph at
        // +140,000 m X (Octopod) through +260,000 m X (Old Ones) —
        // every polyline offset, same shapes. The seven new worlds
        // use the standard 8-town layout (Pirate's 16-town
        // intersecting roads are NOT copied).
        private static readonly Vector2[][] OctopodRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.OctopodOffsetX);

        private static readonly Vector2[][] GreyRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.GreyOffsetX);

        private static readonly Vector2[][] BobolianRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.BobolianOffsetX);

        private static readonly Vector2[][] CetiRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.CetiOffsetX);

        private static readonly Vector2[][] LeonidRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.LeonidOffsetX);

        private static readonly Vector2[][] OccularRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.OccularOffsetX);

        private static readonly Vector2[][] OldOnesRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.OldOnesOffsetX);

        // 2026-12-08 (build #264): the same road graph at
        // +280,000 m X (Kaamo) — every polyline offset, same
        // shapes. Kaamo uses the standard 8-town layout.
        private static readonly Vector2[][] KaamoRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.KaamoOffsetX);

        // 2026-12-09 (build #307): the same road graph at
        // +320,000 / +340,000 / +360,000 m X for Vossk2 /
        // Nivelian2 / Midorian2 — every polyline offset, same
        // shapes.
        private static readonly Vector2[][] Vossk2RoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.Vossk2OffsetX);

        private static readonly Vector2[][] Nivelian2RoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.Nivelian2OffsetX);

        private static readonly Vector2[][] Midorian2RoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.Midorian2OffsetX);

        // 2026-12-12 (build #377 — Sol planet worlds): the same road graph
        // at each planet's offset — every polyline offset, same shapes,
        // standard 8-town layout.
        private static readonly Vector2[][] MercuryRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.MercuryOffsetX);
        private static readonly Vector2[][] VenusRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.VenusOffsetX);
        private static readonly Vector2[][] JupiterRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.JupiterOffsetX);
        private static readonly Vector2[][] SaturnRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.SaturnOffsetX);
        private static readonly Vector2[][] UranusRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.UranusOffsetX);
        private static readonly Vector2[][] NeptuneRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.NeptuneOffsetX);
        private static readonly Vector2[][] PlutoRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.PlutoOffsetX);
        // 2026-12-13 (build #383 — Earth separate world)
        private static readonly Vector2[][] EarthRoadPolylines =
            OffsetPolylines(RoadPolylines, WorldData.EarthOffsetX);

        // 2026-12-15 (build #390 / v382 — Dune system): the same
        // road graph at each Dune planet's offset, cached lazily
        // per planet (24 graphs, built on first use — never 24
        // static initialisers). Same shapes, standard 8-town
        // layout, world coords.
        private static readonly Vector2[][][] s_duneRoadPolylines =
            new Vector2[WorldData.GenericWorldCount][][];
        private static Vector2[][] DuneRoadPolylinesFor(WorldId world)
        {
            int i = WorldData.GenericIndex(world);
            if (s_duneRoadPolylines[i] == null)
            {
                s_duneRoadPolylines[i] = OffsetPolylines(RoadPolylines,
                    WorldData.WorldOffsetFor(world));
            }
            return s_duneRoadPolylines[i];
        }

        // 2026-12-08 (build #257 — Jesse, 01:02 EST: the Pirate
        // world has SIXTEEN towns, connected by intersecting
        // roads): the Pirate extra-8 towns sit OFF the Terran
        // graph, so they need their own links — and the links
        // INTERSECT each other and the Terran graph, so the
        // network is a grid, not a single loop. Every link joins
        // the graph at a town (T-junction discipline, like the
        // new-region connectors above), so every one of the 16
        // towns is reachable by road from every other town:
        //   SouthLink: Dusthaven -> Long John Silver -> Captain
        //     Flint -> IronFlats (crosses both loop legs).
        //   WestVertical / EastVertical: the south pair up to the
        //     north pair (x -1500 / +1500, z -300 -> 1200).
        //   MidLink: Mary Read -> Edward Low (z 1000, crosses
        //     both verticals AND the JungleConnector at (0,1000)).
        //   WestLink / EastLink: Timberfall / Goldfield out to
        //     Mary Read / Edward Low and up to Barbossa / Roberts.
        //   NorthLink: Calico Jack -> Canopy -> Bartholomew
        //     Roberts; NorthWestLink / NorthEastLink: Frostholm /
        //     Stonepeak in to Calico Jack / Bartholomew Roberts.
        // Local coords — offset +120,000 m X like the rest.
        public static readonly Vector2[] PirateSouthLinkPoints = new Vector2[]
        {
            new Vector2(-600f, -600f),
            new Vector2(-1500f, -300f),
            new Vector2(1500f, -300f),
            new Vector2(600f, -500f)
        };

        public static readonly Vector2[] PirateWestVerticalPoints = new Vector2[]
        {
            new Vector2(-1500f, -300f),
            new Vector2(-1500f, 1200f)
        };

        public static readonly Vector2[] PirateEastVerticalPoints = new Vector2[]
        {
            new Vector2(1500f, -300f),
            new Vector2(1500f, 1200f)
        };

        public static readonly Vector2[] PirateMidLinkPoints = new Vector2[]
        {
            new Vector2(-2500f, 1000f),
            new Vector2(2500f, 1000f)
        };

        public static readonly Vector2[] PirateWestLinkPoints = new Vector2[]
        {
            new Vector2(-2000f, 0f),
            new Vector2(-2500f, 1000f),
            new Vector2(-1500f, 1200f)
        };

        public static readonly Vector2[] PirateEastLinkPoints = new Vector2[]
        {
            new Vector2(2000f, 0f),
            new Vector2(2500f, 1000f),
            new Vector2(1500f, 1200f)
        };

        public static readonly Vector2[] PirateNorthLinkPoints = new Vector2[]
        {
            new Vector2(-1000f, 2500f),
            new Vector2(0f, 2000f),
            new Vector2(1000f, 2500f)
        };

        public static readonly Vector2[] PirateNorthWestLinkPoints = new Vector2[]
        {
            new Vector2(-2000f, 2000f),
            new Vector2(-1000f, 2500f)
        };

        public static readonly Vector2[] PirateNorthEastLinkPoints = new Vector2[]
        {
            new Vector2(2070f, 2270f),
            new Vector2(1000f, 2500f)
        };

        private static readonly Vector2[][] PirateExtraRoadPolylines = new Vector2[][]
        {
            PirateSouthLinkPoints, PirateWestVerticalPoints, PirateEastVerticalPoints,
            PirateMidLinkPoints, PirateWestLinkPoints, PirateEastLinkPoints,
            PirateNorthLinkPoints, PirateNorthWestLinkPoints, PirateNorthEastLinkPoints
        };

        // The full Pirate graph: the Terran graph at +120,000 m X
        // PLUS the nine intersecting extra links above.
        private static readonly Vector2[][] PirateRoadPolylines =
            ConcatPolylines(
                OffsetPolylines(RoadPolylines, WorldData.PirateOffsetX),
                OffsetPolylines(PirateExtraRoadPolylines, WorldData.PirateOffsetX));

        // The full Pirate2 graph: the Terran graph at +380,000 m X
        // PLUS the same nine intersecting extra links as Pirate.
        private static readonly Vector2[][] Pirate2RoadPolylines =
            ConcatPolylines(
                OffsetPolylines(RoadPolylines, WorldData.Pirate2OffsetX),
                OffsetPolylines(PirateExtraRoadPolylines, WorldData.Pirate2OffsetX));

        private static Vector2[][] ConcatPolylines(Vector2[][] first, Vector2[][] second)
        {
            Vector2[][] result = new Vector2[first.Length + second.Length][];
            for (int i = 0; i < first.Length; i++)
            {
                result[i] = first[i];
            }
            for (int i = 0; i < second.Length; i++)
            {
                result[first.Length + i] = second[i];
            }
            return result;
        }

        private static Vector2[][] OffsetPolylines(Vector2[][] source, float offsetX)
        {
            Vector2[][] result = new Vector2[source.Length][];
            for (int i = 0; i < source.Length; i++)
            {
                result[i] = new Vector2[source[i].Length];
                for (int j = 0; j < source[i].Length; j++)
                {
                    result[i][j] = new Vector2(source[i][j].x + offsetX, source[i][j].y);
                }
            }
            return result;
        }

        // 2026-11-30 (Jesse: new regions): public read-only view of
        // every road polyline (loop + spur + bridge approach + the
        // new-region connector roads) so NPC spawning can pick a
        // length-weighted point anywhere on the road network instead
        // of the desert loop only. Returns the live array — new
        // polylines added here are picked up automatically.
        public static Vector2[][] AllRoadPolylines { get { return RoadPolylines; } }

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): the road
        // network for a world — Terran reads the live Terran array,
        // Vossk reads the Vossk array (same shape, offset +20,000 m
        // X). NPC spawning picks length-weighted points from these.
        public static Vector2[][] AllRoadPolylinesFor(WorldId world)
        {
            // 2026-12-15 (build #390 — Dune system)
            if (WorldData.IsGenericPlanetWorld(world))
            {
                return DuneRoadPolylinesFor(world);
            }
            if (world == WorldId.Void)
            {
                return VoidRoadPolylines;
            }
            if (world == WorldId.Mars)
            {
                return MarsRoadPolylines;
            }
            if (world == WorldId.Nivelian)
            {
                return NivelianRoadPolylines;
            }
            if (world == WorldId.Midorian)
            {
                return MidorianRoadPolylines;
            }
            if (world == WorldId.Pirate)
            {
                return PirateRoadPolylines;
            }
            // 2026-12-08 (build #260): the seven new worlds' road
            // graphs (same Terran graph, offset per world).
            if (world == WorldId.Octopod)
            {
                return OctopodRoadPolylines;
            }
            if (world == WorldId.Grey)
            {
                return GreyRoadPolylines;
            }
            if (world == WorldId.Bobolian)
            {
                return BobolianRoadPolylines;
            }
            if (world == WorldId.Ceti)
            {
                return CetiRoadPolylines;
            }
            if (world == WorldId.Leonid)
            {
                return LeonidRoadPolylines;
            }
            if (world == WorldId.Occular)
            {
                return OccularRoadPolylines;
            }
            if (world == WorldId.OldOnes)
            {
                return OldOnesRoadPolylines;
            }
            if (world == WorldId.Kaamo)
            {
                return KaamoRoadPolylines;
            }
            // 2026-12-09 (build #307): the four copy worlds'
            // road graphs (same Terran graph, offset per world;
            // Pirate2 keeps the nine extra links like Pirate).
            if (world == WorldId.Vossk2)
            {
                return Vossk2RoadPolylines;
            }
            if (world == WorldId.Nivelian2)
            {
                return Nivelian2RoadPolylines;
            }
            if (world == WorldId.Midorian2)
            {
                return Midorian2RoadPolylines;
            }
            if (world == WorldId.Pirate2)
            {
                return Pirate2RoadPolylines;
            }
            // 2026-12-12 (build #377 — Sol planet worlds)
            if (world == WorldId.Mercury)
            {
                return MercuryRoadPolylines;
            }
            if (world == WorldId.Venus)
            {
                return VenusRoadPolylines;
            }
            if (world == WorldId.Jupiter)
            {
                return JupiterRoadPolylines;
            }
            if (world == WorldId.Saturn)
            {
                return SaturnRoadPolylines;
            }
            if (world == WorldId.Uranus)
            {
                return UranusRoadPolylines;
            }
            if (world == WorldId.Neptune)
            {
                return NeptuneRoadPolylines;
            }
            if (world == WorldId.Pluto)
            {
                return PlutoRoadPolylines;
            }
            if (world == WorldId.Earth)
            {
                return EarthRoadPolylines;
            }
            return world == WorldId.Vossk ? VosskRoadPolylines : RoadPolylines;
        }

        /// <summary>The desert-loop triangle for a world — the Vossk loop is the Terran loop offset +20,000 m X.</summary>
        public static Vector2[] LoopPointsFor(WorldId world)
        {
            if (world == WorldId.Terran)
            {
                return LoopPoints;
            }
            float ox = WorldData.WorldOffsetFor(world);
            return new Vector2[]
            {
                new Vector2(LoopPoints[0].x + ox, LoopPoints[0].y),
                new Vector2(LoopPoints[1].x + ox, LoopPoints[1].y),
                new Vector2(LoopPoints[2].x + ox, LoopPoints[2].y),
                new Vector2(LoopPoints[3].x + ox, LoopPoints[3].y),
            };
        }

        private static RoadBuilder instance;

        private void Awake()
        {
            instance = this;
            BuildRoadsForWorld(transform, RoadPolylines,
                WorldData.GroundTownsFor(WorldId.Terran), "", WorldId.Terran);
        }

        // 2026-12-02 (galaxy map, build 17 — Vossk copy): builds
        // the Vossk roads (same graph, same palette). Idempotent;
        // called by VosskWorld.EnsureBuilt on first travel (build
        // 3), never at startup.
        private static bool s_vosskBuilt;
        public static void EnsureVossk()
        {
            if (s_vosskBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureVossk before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderVossk");
            instance.BuildRoadsForWorld(go.transform, VosskRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Vossk), "Vossk", WorldId.Vossk);
            s_vosskBuilt = true;
        }

        // 2026-12-05 (build #147 — Void homeworld): builds the Void
        // roads (same graph, pink neon + dark asphalt through the
        // Void branches of the WorldMaterials For(world) methods).
        // Idempotent; called by VoidWorld.EnsureBuilt on first
        // travel (build 3), never at startup.
        private static bool s_voidBuilt;
        public static void EnsureVoid()
        {
            if (s_voidBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureVoid before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderVoid");
            instance.BuildRoadsForWorld(go.transform, VoidRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Void), "Void", WorldId.Void);
            s_voidBuilt = true;
        }

        // 2026-12-06 (build #186 — Martian Prime): builds the Mars
        // roads (same graph, rust palette through the Mars branches
        // of the WorldMaterials For(world) methods). Idempotent;
        // called by MarsWorld.EnsureBuilt on first travel (build 3),
        // never at startup.
        private static bool s_marsBuilt;
        public static void EnsureMars()
        {
            if (s_marsBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureMars before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderMars");
            instance.BuildRoadsForWorld(go.transform, MarsRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Mars), "Mars", WorldId.Mars);
            s_marsBuilt = true;
        }

        // 2026-12-08 (build #257 — Nivelian Home World): builds
        // the Nivelian roads (same graph, blue palette through the
        // Nivelian branches of the WorldMaterials For(world)
        // methods). Idempotent; called by NivelianWorld.
        // EnsureBuilt on first travel, never at startup.
        private static bool s_nivelianBuilt;
        public static void EnsureNivelian()
        {
            if (s_nivelianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureNivelian before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderNivelian");
            instance.BuildRoadsForWorld(go.transform, NivelianRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Nivelian), "Nivelian", WorldId.Nivelian);
            s_nivelianBuilt = true;
        }

        // 2026-12-08 (build #257 — Midorian Planet): builds the
        // Midorian roads (same graph, yellow palette). Same
        // pattern as EnsureNivelian.
        private static bool s_midorianBuilt;
        public static void EnsureMidorian()
        {
            if (s_midorianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureMidorian before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderMidorian");
            instance.BuildRoadsForWorld(go.transform, MidorianRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Midorian), "Midorian", WorldId.Midorian);
            s_midorianBuilt = true;
        }

        // 2026-12-08 (build #257 — Pirate Home World): builds the
        // Pirate roads (the Terran graph PLUS the nine
        // intersecting extra links, red palette through the Pirate
        // branches of the WorldMaterials For(world) methods — all
        // 16 towns connected). Idempotent; called by
        // PirateWorld.EnsureBuilt on first travel, never at startup.
        private static bool s_pirateBuilt;
        public static void EnsurePirate()
        {
            if (s_pirateBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsurePirate before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderPirate");
            instance.BuildRoadsForWorld(go.transform, PirateRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Pirate), "Pirate", WorldId.Pirate);
            s_pirateBuilt = true;
        }

        // 2026-12-08 (build #260): builds the Octopod roads (the
        // standard Terran graph at the world's offset, 8 ground
        // towns, same pattern as EnsureNivelian). No mine, no stunt
        // area, no Target Range.
        private static bool s_octopodBuilt;
        public static void EnsureOctopod()
        {
            if (s_octopodBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureOctopod before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderOctopod");
            instance.BuildRoadsForWorld(go.transform, OctopodRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Octopod), "Octopod", WorldId.Octopod);
            s_octopodBuilt = true;
        }

        // 2026-12-08 (build #260): builds the Grey roads (the
        // standard Terran graph at the world's offset, 8 ground
        // towns, same pattern as EnsureNivelian). No mine, no stunt
        // area, no Target Range.
        private static bool s_greyBuilt;
        public static void EnsureGrey()
        {
            if (s_greyBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureGrey before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderGrey");
            instance.BuildRoadsForWorld(go.transform, GreyRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Grey), "Grey", WorldId.Grey);
            s_greyBuilt = true;
        }

        // 2026-12-08 (build #260): builds the Bobolian roads (the
        // standard Terran graph at the world's offset, 8 ground
        // towns, same pattern as EnsureNivelian). No mine, no stunt
        // area, no Target Range.
        private static bool s_bobolianBuilt;
        public static void EnsureBobolian()
        {
            if (s_bobolianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureBobolian before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderBobolian");
            instance.BuildRoadsForWorld(go.transform, BobolianRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Bobolian), "Bobolian", WorldId.Bobolian);
            s_bobolianBuilt = true;
        }

        // 2026-12-08 (build #260): builds the Ceti roads (the
        // standard Terran graph at the world's offset, 8 ground
        // towns, same pattern as EnsureNivelian). No mine, no stunt
        // area, no Target Range.
        private static bool s_cetiBuilt;
        public static void EnsureCeti()
        {
            if (s_cetiBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureCeti before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderCeti");
            instance.BuildRoadsForWorld(go.transform, CetiRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Ceti), "Ceti", WorldId.Ceti);
            s_cetiBuilt = true;
        }

        // 2026-12-08 (build #260): builds the Leonid roads (the
        // standard Terran graph at the world's offset, 8 ground
        // towns, same pattern as EnsureNivelian). No mine, no stunt
        // area, no Target Range.
        private static bool s_leonidBuilt;
        public static void EnsureLeonid()
        {
            if (s_leonidBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureLeonid before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderLeonid");
            instance.BuildRoadsForWorld(go.transform, LeonidRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Leonid), "Leonid", WorldId.Leonid);
            s_leonidBuilt = true;
        }

        // 2026-12-08 (build #260): builds the Occular roads (the
        // standard Terran graph at the world's offset, 8 ground
        // towns, same pattern as EnsureNivelian). No mine, no stunt
        // area, no Target Range.
        private static bool s_occularBuilt;
        public static void EnsureOccular()
        {
            if (s_occularBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureOccular before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderOccular");
            instance.BuildRoadsForWorld(go.transform, OccularRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Occular), "Occular", WorldId.Occular);
            s_occularBuilt = true;
        }

        // 2026-12-08 (build #260): builds the OldOnes roads (the
        // standard Terran graph at the world's offset, 8 ground
        // towns, same pattern as EnsureNivelian). No mine, no stunt
        // area, no Target Range.
        private static bool s_oldOnesBuilt;
        public static void EnsureOldOnes()
        {
            if (s_oldOnesBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureOldOnes before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderOldOnes");
            instance.BuildRoadsForWorld(go.transform, OldOnesRoadPolylines,
                WorldData.GroundTownsFor(WorldId.OldOnes), "OldOnes", WorldId.OldOnes);
            s_oldOnesBuilt = true;
        }

        // 2026-12-08 (build #264 — Kaamo World): the Kaamo
        // road graph at +280,000 m X — same pattern as
        // EnsureOldOnes (Terran mirror). Idempotent; called by
        // KaamoWorld.EnsureBuilt on first travel, never at
        // startup.
        private static bool s_kaamoBuilt;
        public static void EnsureKaamo()
        {
            if (s_kaamoBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureKaamo before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderKaamo");
            instance.BuildRoadsForWorld(go.transform, KaamoRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Kaamo), "Kaamo", WorldId.Kaamo);
            s_kaamoBuilt = true;
        }

        // 2026-12-09 (build #307): the four copy worlds' roads —
        // same graph as their sources, at the copy offsets.
        // Deliberately NO EnsureWater (Water has no roads).
        private static bool s_vossk2Built;
        public static void EnsureVossk2()
        {
            if (s_vossk2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureVossk2 before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderVossk2");
            instance.BuildRoadsForWorld(go.transform, Vossk2RoadPolylines,
                WorldData.GroundTownsFor(WorldId.Vossk2), "Vossk2", WorldId.Vossk2);
            s_vossk2Built = true;
        }

        private static bool s_nivelian2Built;
        public static void EnsureNivelian2()
        {
            if (s_nivelian2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureNivelian2 before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderNivelian2");
            instance.BuildRoadsForWorld(go.transform, Nivelian2RoadPolylines,
                WorldData.GroundTownsFor(WorldId.Nivelian2), "Nivelian2", WorldId.Nivelian2);
            s_nivelian2Built = true;
        }

        private static bool s_midorian2Built;
        public static void EnsureMidorian2()
        {
            if (s_midorian2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureMidorian2 before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderMidorian2");
            instance.BuildRoadsForWorld(go.transform, Midorian2RoadPolylines,
                WorldData.GroundTownsFor(WorldId.Midorian2), "Midorian2", WorldId.Midorian2);
            s_midorian2Built = true;
        }

        private static bool s_pirate2Built;
        public static void EnsurePirate2()
        {
            if (s_pirate2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsurePirate2 before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderPirate2");
            instance.BuildRoadsForWorld(go.transform, Pirate2RoadPolylines,
                WorldData.GroundTownsFor(WorldId.Pirate2), "Pirate2", WorldId.Pirate2);
            s_pirate2Built = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Mercury
        // road graph — same pattern as EnsureKaamo (Terran mirror,
        // planet palette through NeonBlueFor/ThemeColor). Idempotent;
        // called by MercuryWorld.EnsureBuilt on first travel.
        private static bool s_mercuryBuilt;
        public static void EnsureMercury()
        {
            if (s_mercuryBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureMercury before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderMercury");
            instance.BuildRoadsForWorld(go.transform, MercuryRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Mercury), "Mercury", WorldId.Mercury);
            s_mercuryBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Venus
        // road graph — same pattern as EnsureKaamo (Terran mirror,
        // planet palette through NeonBlueFor/ThemeColor). Idempotent;
        // called by VenusWorld.EnsureBuilt on first travel.
        private static bool s_venusBuilt;
        public static void EnsureVenus()
        {
            if (s_venusBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureVenus before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderVenus");
            instance.BuildRoadsForWorld(go.transform, VenusRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Venus), "Venus", WorldId.Venus);
            s_venusBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Jupiter
        // road graph — same pattern as EnsureKaamo (Terran mirror,
        // planet palette through NeonBlueFor/ThemeColor). Idempotent;
        // called by JupiterWorld.EnsureBuilt on first travel.
        private static bool s_jupiterBuilt;
        public static void EnsureJupiter()
        {
            if (s_jupiterBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureJupiter before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderJupiter");
            instance.BuildRoadsForWorld(go.transform, JupiterRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Jupiter), "Jupiter", WorldId.Jupiter);
            s_jupiterBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Saturn
        // road graph — same pattern as EnsureKaamo (Terran mirror,
        // planet palette through NeonBlueFor/ThemeColor). Idempotent;
        // called by SaturnWorld.EnsureBuilt on first travel.
        private static bool s_saturnBuilt;
        public static void EnsureSaturn()
        {
            if (s_saturnBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureSaturn before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderSaturn");
            instance.BuildRoadsForWorld(go.transform, SaturnRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Saturn), "Saturn", WorldId.Saturn);
            s_saturnBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Uranus
        // road graph — same pattern as EnsureKaamo (Terran mirror,
        // planet palette through NeonBlueFor/ThemeColor). Idempotent;
        // called by UranusWorld.EnsureBuilt on first travel.
        private static bool s_uranusBuilt;
        public static void EnsureUranus()
        {
            if (s_uranusBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureUranus before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderUranus");
            instance.BuildRoadsForWorld(go.transform, UranusRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Uranus), "Uranus", WorldId.Uranus);
            s_uranusBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Neptune
        // road graph — same pattern as EnsureKaamo (Terran mirror,
        // planet palette through NeonBlueFor/ThemeColor). Idempotent;
        // called by NeptuneWorld.EnsureBuilt on first travel.
        private static bool s_neptuneBuilt;
        public static void EnsureNeptune()
        {
            if (s_neptuneBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureNeptune before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderNeptune");
            instance.BuildRoadsForWorld(go.transform, NeptuneRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Neptune), "Neptune", WorldId.Neptune);
            s_neptuneBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Pluto
        // road graph — same pattern as EnsureKaamo (Terran mirror,
        // planet palette through NeonBlueFor/ThemeColor). Idempotent;
        // called by PlutoWorld.EnsureBuilt on first travel.
        private static bool s_plutoBuilt;
        public static void EnsurePluto()
        {
            if (s_plutoBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsurePluto before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderPluto");
            instance.BuildRoadsForWorld(go.transform, PlutoRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Pluto), "Pluto", WorldId.Pluto);
            s_plutoBuilt = true;
        }

        // 2026-12-13 (build #383 — Earth separate world): the Earth
        // road graph — same pattern as EnsureKaamo (Terran mirror,
        // Terran palette (NeonBlueFor/ThemeColor default)). Idempotent;
        // called by EarthWorld.EnsureBuilt on first travel.
        private static bool s_earthBuilt;
        public static void EnsureEarth()
        {
            if (s_earthBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureEarth before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilderEarth");
            instance.BuildRoadsForWorld(go.transform, EarthRoadPolylines,
                WorldData.GroundTownsFor(WorldId.Earth), "Earth", WorldId.Earth);
            s_earthBuilt = true;
        }

        // 2026-12-15 (build #390 / v382 — Dune system): one Dune
        // planet's road graph — same pattern as EnsureEarth
        // (Terran mirror, planet accent through
        // NeonBlueFor/ThemeColor), generic for all 24.
        // Idempotent per planet; called by
        // DuneWorlds.EnsureBuilt on first travel.
        private static readonly bool[] s_duneBuilt = new bool[WorldData.GenericWorldCount];
        public static void EnsureDune(WorldId world)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || s_duneBuilt[WorldData.GenericIndex(world)])
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[RoadBuilder] EnsureDune before the Terran roads exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("RoadBuilder" + world);
            instance.BuildRoadsForWorld(go.transform, DuneRoadPolylinesFor(world),
                WorldData.GroundTownsFor(world), world.ToString(), world);
            s_duneBuilt[WorldData.GenericIndex(world)] = true;
        }

        // 2026-12-08 (build #266 — Water World, marker
        // WaterNoLand): NO roads for Water World — there is
        // deliberately NO EnsureWater here. The entire planet is
        // water (design §1, §11): no land, no ground towns, so
        // there is nothing to connect by road; the 19 underwater
        // stations connect by water travel. WaterWorld never
        // calls this class. GroundTownsFor(Water) is empty, so
        // even a stray BuildRoadsForWorld call would build
        // nothing — but no such call exists.

        public static bool IsOnRoad(Vector3 pos)
        {
            return DistanceToRoad(pos) <= RoadWidth * 0.5f;
        }

        public static float DistanceToRoad(Vector3 pos)
        {
            float dist;
            NearestRoadPoint(new Vector2(pos.x, pos.z), out dist);
            return dist;
        }

        // 2026-11-29 garage approach road: one curved driveway per town,
        // a quadratic Bezier fillet from the road to the garage door.
        //   P0 (branch)  = town centre - arriveDir * 55 m: on the road
        //                  centreline, leaves along the direction of travel
        //   P1 (control) = town centre - arriveDir * 25 m: the corner
        //                  25 m before the centre
        //   P2 (end)     = garage door face centre, arriving along the
        //                  door axis (door faces the road)
        // The curve is 37.3 m long; min turn radius 10.7 m near the door
        // (t = 0.8), ~70 m at the branch — the best achievable while
        // ending aligned with the door (15 m lateral budget). Garage
        // positions, yaw, distToRoad 22.0 m and door facing are unchanged.
        public static Vector2[] DrivewayPoints(TownId town)
        {
            Vector3 centre = WorldData.TownPos(town);
            Vector2 arriveDir = TownBuilder.ArriveDir(town);
            // 2026-12-06 (build #186 — Martian Prime): the branch
            // and control points scale from the garage's
            // back-distance — Terran 25 m gives the historical
            // P0 55 / P1 25 exactly; Mars 60 m (see
            // GarageCentre2D) branches at 90 m and corners at
            // 60 m, so the longer Mars driveway still leaves the
            // road along the direction of travel and ends aligned
            // with the door.
            float back = WorldData.WorldOf(town) == WorldId.Mars ? 60f : 25f;
            Vector2 p0 = new Vector2(centre.x, centre.z) - arriveDir * (back + 30f);
            Vector2 p1 = new Vector2(centre.x, centre.z) - arriveDir * back;
            Vector2 p2 = TownBuilder.GarageDoorFace2D(town);
            Vector2[] points = new Vector2[DrivewaySegments + 1];
            for (int i = 0; i <= DrivewaySegments; i++)
            {
                float t = i / (float)DrivewaySegments;
                float u = (1f - t) * (1f - t);
                float v = 2f * (1f - t) * t;
                float w = t * t;
                points[i] = p0 * u + p1 * v + p2 * w;
            }
            return points;
        }

        // Cached polylines (built once — DistanceToDriveway runs every
        // frame from the vehicle controller, so it must not allocate).
        // 2026-11-30 (Jesse: new towns): all 8 towns.
        private static readonly Vector2[][] DrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.Dusthaven),
            DrivewayPoints(TownId.IronFlats),
            DrivewayPoints(TownId.Rustport),
            DrivewayPoints(TownId.Timberfall),
            DrivewayPoints(TownId.Goldfield),
            DrivewayPoints(TownId.Canopy),
            DrivewayPoints(TownId.Frostholm),
            DrivewayPoints(TownId.Stonepeak),
        };

        // 2026-12-02 (build 17): the same 8 driveways for the Vossk
        // towns — DrivewayPoints is world-aware (TownPos + the
        // fixed ArriveDir), so these resolve at +20,000 m X.
        private static readonly Vector2[][] VosskDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.VosskDusthaven),
            DrivewayPoints(TownId.VosskIronFlats),
            DrivewayPoints(TownId.VosskRustport),
            DrivewayPoints(TownId.VosskTimberfall),
            DrivewayPoints(TownId.VosskGoldfield),
            DrivewayPoints(TownId.VosskCanopy),
            DrivewayPoints(TownId.VosskFrostholm),
            DrivewayPoints(TownId.VosskStonepeak),
        };

        // 2026-12-05 (build #147 — Void homeworld): the same 8
        // driveways for the Void towns — DrivewayPoints is
        // world-aware (TownPos + the fixed ArriveDir, which #147
        // extended with the Void cases), so these resolve at
        // +40,000 m X.
        private static readonly Vector2[][] VoidDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.VoidDusthaven),
            DrivewayPoints(TownId.VoidIronFlats),
            DrivewayPoints(TownId.VoidRustport),
            DrivewayPoints(TownId.VoidTimberfall),
            DrivewayPoints(TownId.VoidGoldfield),
            DrivewayPoints(TownId.VoidCanopy),
            DrivewayPoints(TownId.VoidFrostholm),
            DrivewayPoints(TownId.VoidStonepeak),
        };

        // 2026-12-06 (build #186 — Martian Prime): the same 8
        // driveways for the Mars towns — DrivewayPoints is
        // world-aware (TownPos + the fixed ArriveDir, which #186
        // extended with the Mars cases), so these resolve at
        // +60,000 m X.
        private static readonly Vector2[][] MarsDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.MarsDusthaven),
            DrivewayPoints(TownId.MarsIronFlats),
            DrivewayPoints(TownId.MarsRustport),
            DrivewayPoints(TownId.MarsTimberfall),
            DrivewayPoints(TownId.MarsGoldfield),
            DrivewayPoints(TownId.MarsCanopy),
            DrivewayPoints(TownId.MarsFrostholm),
            DrivewayPoints(TownId.MarsStonepeak),
        };

        // 2026-12-08 (build #257): the same 8 driveways for the
        // Nivelian towns (+80,000 m X) and the Midorian towns
        // (+100,000 m X) — DrivewayPoints is world-aware (TownPos
        // + ArriveDir, extended with the new cases by #257).
        private static readonly Vector2[][] NivelianDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.NivelianNehebru),
            DrivewayPoints(TownId.NivelianKatashan),
            DrivewayPoints(TownId.NivelianVelar),
            DrivewayPoints(TownId.NivelianSylvara),
            DrivewayPoints(TownId.NivelianAzzurra),
            DrivewayPoints(TownId.NivelianCaelum),
            DrivewayPoints(TownId.NivelianNivara),
            DrivewayPoints(TownId.NivelianThalassa),
        };

        private static readonly Vector2[][] MidorianDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.MidorianVarHastra),
            DrivewayPoints(TownId.MidorianSaoNoma),
            DrivewayPoints(TownId.MidorianAurum),
            DrivewayPoints(TownId.MidorianSolara),
            DrivewayPoints(TownId.MidorianHelios),
            DrivewayPoints(TownId.MidorianCitrine),
            DrivewayPoints(TownId.MidorianTopaz),
            DrivewayPoints(TownId.MidorianSaffron),
        };

        // 2026-12-08 (build #257): all SIXTEEN Pirate driveways
        // (+120,000 m X) — the first 8 mirror the Terran towns,
        // the extra 8 arrive along their intersecting roads
        // (ArriveDir, extended with the Pirate cases by #257).
        private static readonly Vector2[][] PirateDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.PirateJackSparrow),
            DrivewayPoints(TownId.PirateDaveyJones),
            DrivewayPoints(TownId.PirateOneEyedWillie),
            DrivewayPoints(TownId.PirateCaptainHook),
            DrivewayPoints(TownId.PirateBlackbeard),
            DrivewayPoints(TownId.PirateCaptainKidd),
            DrivewayPoints(TownId.PirateAnneBonny),
            DrivewayPoints(TownId.PirateHenryMorgan),
            DrivewayPoints(TownId.PirateLongJohnSilver),
            DrivewayPoints(TownId.PirateCaptainFlint),
            DrivewayPoints(TownId.PirateHectorBarbossa),
            DrivewayPoints(TownId.PirateDreadPirateRoberts),
            DrivewayPoints(TownId.PirateCalicoJack),
            DrivewayPoints(TownId.PirateBartholomewRoberts),
            DrivewayPoints(TownId.PirateMaryRead),
            DrivewayPoints(TownId.PirateEdwardLow),
        };

        // 2026-12-08 (build #260): the seven new worlds' driveways
        // (8 per world — DrivewayPoints is world-aware: TownPos +
        // ArriveDir, extended with the new cases by #260).
        private static readonly Vector2[][] OctopodDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.OctopodJinetali),
            DrivewayPoints(TownId.OctopodOctavia),
            DrivewayPoints(TownId.OctopodInkara),
            DrivewayPoints(TownId.OctopodTentara),
            DrivewayPoints(TownId.OctopodCephala),
            DrivewayPoints(TownId.OctopodKrakara),
            DrivewayPoints(TownId.OctopodNautila),
            DrivewayPoints(TownId.OctopodAbyssa),
        };

        private static readonly Vector2[][] GreyDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.GreyTorus),
            DrivewayPoints(TownId.GreyKhador),
            DrivewayPoints(TownId.GreyFeknor),
            DrivewayPoints(TownId.GreyNetor),
            DrivewayPoints(TownId.GreyZeta),
            DrivewayPoints(TownId.GreyRoswell),
            DrivewayPoints(TownId.GreyGreya),
            DrivewayPoints(TownId.GreySaucer),
        };

        private static readonly Vector2[][] BobolianDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.BobolianZoboon),
            DrivewayPoints(TownId.BobolianJakk),
            DrivewayPoints(TownId.BobolianUmnar),
            DrivewayPoints(TownId.BobolianBobolia),
            DrivewayPoints(TownId.BobolianTrada),
            DrivewayPoints(TownId.BobolianBazaar),
            DrivewayPoints(TownId.BobolianGrumpa),
            DrivewayPoints(TownId.BobolianMercha),
        };

        private static readonly Vector2[][] CetiDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.CetiKoiss),
            DrivewayPoints(TownId.CetiHydra),
            DrivewayPoints(TownId.CetiWhala),
            DrivewayPoints(TownId.CetiCetia),
            DrivewayPoints(TownId.CetiCoral),
            DrivewayPoints(TownId.CetiPearl),
            DrivewayPoints(TownId.CetiTidea),
            DrivewayPoints(TownId.CetiMarina),
        };

        private static readonly Vector2[][] LeonidDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.LeonidLion),
            DrivewayPoints(TownId.LeonidTiger),
            DrivewayPoints(TownId.LeonidLeopard),
            DrivewayPoints(TownId.LeonidJaguar),
            DrivewayPoints(TownId.LeonidCheetah),
            DrivewayPoints(TownId.LeonidPanther),
            DrivewayPoints(TownId.LeonidLynx),
            DrivewayPoints(TownId.LeonidPuma),
        };

        private static readonly Vector2[][] OccularDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.OccularOcula),
            DrivewayPoints(TownId.OccularIris),
            DrivewayPoints(TownId.OccularPupil),
            DrivewayPoints(TownId.OccularRetina),
            DrivewayPoints(TownId.OccularOptica),
            DrivewayPoints(TownId.OccularLens),
            DrivewayPoints(TownId.OccularVista),
            DrivewayPoints(TownId.OccularGaze),
        };

        private static readonly Vector2[][] OldOnesDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.OldOnesCitadel),
            DrivewayPoints(TownId.OldOnesRelic),
            DrivewayPoints(TownId.OldOnesElder),
            DrivewayPoints(TownId.OldOnesMonolith),
            DrivewayPoints(TownId.OldOnesCache),
            DrivewayPoints(TownId.OldOnesPrecursor),
            DrivewayPoints(TownId.OldOnesRuin),
            DrivewayPoints(TownId.OldOnesAncient),
        };

        // 2026-12-12 (build #377 — Sol planet worlds): the Mercury driveways
        // (8 — DrivewayPoints is world-aware: TownPos + slot ArriveDir).
        private static readonly Vector2[][] MercuryDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.MercuryCaloris),
            DrivewayPoints(TownId.MercuryHermes),
            DrivewayPoints(TownId.MercuryCinder),
            DrivewayPoints(TownId.MercuryScorch),
            DrivewayPoints(TownId.MercuryTwilight),
            DrivewayPoints(TownId.MercuryUmbra),
            DrivewayPoints(TownId.MercuryPerihelion),
            DrivewayPoints(TownId.MercurySwift),
        };

        // 2026-12-12 (build #377 — Sol planet worlds): the Venus driveways
        // (8 — DrivewayPoints is world-aware: TownPos + slot ArriveDir).
        private static readonly Vector2[][] VenusDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.VenusAphrodite),
            DrivewayPoints(TownId.VenusIshtar),
            DrivewayPoints(TownId.VenusVeil),
            DrivewayPoints(TownId.VenusAcidia),
            DrivewayPoints(TownId.VenusHesperus),
            DrivewayPoints(TownId.VenusPhosphor),
            DrivewayPoints(TownId.VenusSulphur),
            DrivewayPoints(TownId.VenusCythera),
        };

        // 2026-12-12 (build #377 — Sol planet worlds): the Jupiter driveways
        // (8 — DrivewayPoints is world-aware: TownPos + slot ArriveDir).
        private static readonly Vector2[][] JupiterDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.JupiterIo),
            DrivewayPoints(TownId.JupiterEuropa),
            DrivewayPoints(TownId.JupiterGanymede),
            DrivewayPoints(TownId.JupiterCallisto),
            DrivewayPoints(TownId.JupiterAmalthea),
            DrivewayPoints(TownId.JupiterHimalia),
            DrivewayPoints(TownId.JupiterElara),
            DrivewayPoints(TownId.JupiterPasiphae),
        };

        // 2026-12-12 (build #377 — Sol planet worlds): the Saturn driveways
        // (8 — DrivewayPoints is world-aware: TownPos + slot ArriveDir).
        private static readonly Vector2[][] SaturnDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.SaturnTitan),
            DrivewayPoints(TownId.SaturnEnceladus),
            DrivewayPoints(TownId.SaturnRhea),
            DrivewayPoints(TownId.SaturnIapetus),
            DrivewayPoints(TownId.SaturnDione),
            DrivewayPoints(TownId.SaturnTethys),
            DrivewayPoints(TownId.SaturnMimas),
            DrivewayPoints(TownId.SaturnPhoebe),
        };

        // 2026-12-12 (build #377 — Sol planet worlds): the Uranus driveways
        // (8 — DrivewayPoints is world-aware: TownPos + slot ArriveDir).
        private static readonly Vector2[][] UranusDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.UranusTitania),
            DrivewayPoints(TownId.UranusOberon),
            DrivewayPoints(TownId.UranusUmbriel),
            DrivewayPoints(TownId.UranusAriel),
            DrivewayPoints(TownId.UranusMiranda),
            DrivewayPoints(TownId.UranusPuck),
            DrivewayPoints(TownId.UranusPortia),
            DrivewayPoints(TownId.UranusRosalind),
        };

        // 2026-12-12 (build #377 — Sol planet worlds): the Neptune driveways
        // (8 — DrivewayPoints is world-aware: TownPos + slot ArriveDir).
        private static readonly Vector2[][] NeptuneDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.NeptuneTriton),
            DrivewayPoints(TownId.NeptuneProteus),
            DrivewayPoints(TownId.NeptuneNereid),
            DrivewayPoints(TownId.NeptuneLarissa),
            DrivewayPoints(TownId.NeptuneDespina),
            DrivewayPoints(TownId.NeptuneGalatea),
            DrivewayPoints(TownId.NeptuneNaiad),
            DrivewayPoints(TownId.NeptuneSao),
        };

        // 2026-12-12 (build #377 — Sol planet worlds): the Pluto driveways
        // (8 — DrivewayPoints is world-aware: TownPos + slot ArriveDir).
        private static readonly Vector2[][] PlutoDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.PlutoCharon),
            DrivewayPoints(TownId.PlutoStyx),
            DrivewayPoints(TownId.PlutoNix),
            DrivewayPoints(TownId.PlutoKerberos),
            DrivewayPoints(TownId.PlutoHydra),
            DrivewayPoints(TownId.PlutoTombaugh),
            DrivewayPoints(TownId.PlutoHeart),
            DrivewayPoints(TownId.PlutoKuiper),
        };

        // 2026-12-13 (build #383 — Earth separate world): the Earth driveways
        // (8 — DrivewayPoints is world-aware: TownPos + slot ArriveDir).
        private static readonly Vector2[][] EarthDrivewayPolylines = new Vector2[][]
        {
            DrivewayPoints(TownId.EarthDusthaven),
            DrivewayPoints(TownId.EarthIronFlats),
            DrivewayPoints(TownId.EarthRustport),
            DrivewayPoints(TownId.EarthTimberfall),
            DrivewayPoints(TownId.EarthGoldfield),
            DrivewayPoints(TownId.EarthCanopy),
            DrivewayPoints(TownId.EarthFrostholm),
            DrivewayPoints(TownId.EarthStonepeak),
        };

        // 2026-12-15 (build #390 — Dune system): the eight
        // driveways of one Dune planet, cached lazily per planet
        // (DrivewayPoints is world-aware: TownPos + slot
        // ArriveDir). Lazy, not static-initialised, so 24
        // planets cost nothing until first queried/built.
        private static readonly Vector2[][][] s_duneDrivewayPolylines =
            new Vector2[WorldData.GenericWorldCount][][];
        private static Vector2[][] DuneDrivewayPolylinesFor(WorldId world)
        {
            int i = WorldData.GenericIndex(world);
            if (s_duneDrivewayPolylines[i] == null)
            {
                TownId[] towns = WorldData.GroundTownsFor(world);
                Vector2[][] polys = new Vector2[towns.Length][];
                for (int t = 0; t < towns.Length; t++)
                {
                    polys[t] = DrivewayPoints(towns[t]);
                }
                s_duneDrivewayPolylines[i] = polys;
            }
            return s_duneDrivewayPolylines[i];
        }

        public static bool IsOnDriveway(Vector3 pos)
        {
            return DistanceToDriveway(pos) <= DrivewayWidth * 0.5f;
        }

        public static float DistanceToDriveway(Vector3 pos)
        {
            // 2026-12-15 (build #390 — Dune system): a world-coord
            // query standing in a Dune world scans only that
            // planet's eight cached driveways (the networks are
            // 20,000 m apart, so the nearest is always its own;
            // scanning all 24 would tax every frame). Local-coord
            // queries never route Dune (local |x| <= ~3000), so
            // the legacy scan below is untouched for them.
            WorldId duneWorld = WorldData.WorldForX(pos.x);
            if (WorldData.IsGenericPlanetWorld(duneWorld))
            {
                Vector2 dp = new Vector2(pos.x, pos.z);
                float duneBestDist = float.MaxValue;
                Vector2 duneBest = dp;
                foreach (Vector2[] poly in DuneDrivewayPolylinesFor(duneWorld))
                {
                    NearestOnPolyline(dp, poly, ref duneBest, ref duneBestDist);
                }
                return duneBestDist;
            }
            // 2026-12-02 (build 17): all three worlds' driveways
            // — the networks are ~14,000 m apart, so the nearest is
            // always the caller's own world.
            Vector2 p = new Vector2(pos.x, pos.z);
            float bestDist = float.MaxValue;
            Vector2 best = DrivewayPolylines[0][0];
            foreach (Vector2[] poly in DrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in VosskDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            // 2026-12-05 (build #147 — Void homeworld): the Void
            // driveways — the networks are ~14,000 m apart, so the
            // nearest is always the caller's own world.
            foreach (Vector2[] poly in VoidDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            // 2026-12-06 (build #186 — Martian Prime): the Mars
            // driveways — same nearest-wins rule.
            foreach (Vector2[] poly in MarsDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            // 2026-12-08 (build #257): the Nivelian / Midorian /
            // Pirate driveways — same nearest-wins rule.
            foreach (Vector2[] poly in NivelianDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in MidorianDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in PirateDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            // 2026-12-08 (build #260): the seven new worlds'
            // driveways — same nearest-wins rule.
            foreach (Vector2[] poly in OctopodDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in GreyDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in BobolianDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in CetiDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in LeonidDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in OccularDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in OldOnesDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            // 2026-12-12 (build #377 — Sol planet worlds): the Sol
            // driveways — same nearest-wins rule. (Kaamo/Water/copy
            // worlds were never added to this loop; that older gap is
            // left as-is, Sol is covered from the start.)
            foreach (Vector2[] poly in MercuryDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in VenusDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in JupiterDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in SaturnDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in UranusDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in NeptuneDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in PlutoDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in EarthDrivewayPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            return bestDist;
        }

        // Nearest point on any road polyline (2D) and its distance.
        // 2026-12-02 (build 17): all three worlds' road graphs
        // — the networks are ~14,000 m apart, so the nearest is
        // always the caller's own world.
        public static Vector2 NearestRoadPoint(Vector2 p, out float distance)
        {
            // 2026-12-15 (build #390 — Dune system): a world-coord
            // query standing in a Dune world scans only that
            // planet's cached graph and returns the nearest point
            // in WORLD coords (splatmap, NPCs, off-road check).
            // Terrain flattening passes LOCAL coords, which never
            // route Dune (local |x| <= ~3000), so it keeps reading
            // the Terran graph below and gets the local nearest
            // point its road-height blend expects — the Dune
            // graph is the same shape, so the distance is exact.
            WorldId duneWorld = WorldData.WorldForX(p.x);
            if (WorldData.IsGenericPlanetWorld(duneWorld))
            {
                Vector2 duneBest = p;
                float duneBestDist = float.MaxValue;
                foreach (Vector2[] poly in DuneRoadPolylinesFor(duneWorld))
                {
                    NearestOnPolyline(p, poly, ref duneBest, ref duneBestDist);
                }
                distance = duneBestDist;
                return duneBest;
            }
            Vector2 best = LoopPoints[0];
            float bestDist = float.MaxValue;
            foreach (Vector2[] poly in RoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in VosskRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            // 2026-12-05 (build #147 — Void homeworld): the Void
            // road graph — same nearest-wins rule as the other two
            // worlds.
            foreach (Vector2[] poly in VoidRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            // 2026-12-06 (build #186 — Martian Prime): the Mars
            // road graph — same nearest-wins rule.
            foreach (Vector2[] poly in MarsRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            // 2026-12-08 (build #257): the Nivelian / Midorian /
            // Pirate road graphs — same nearest-wins rule.
            foreach (Vector2[] poly in NivelianRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in MidorianRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in PirateRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            // 2026-12-08 (build #260): the seven new worlds' road
            // graphs — same nearest-wins rule.
            foreach (Vector2[] poly in OctopodRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in GreyRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in BobolianRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in CetiRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in LeonidRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in OccularRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in OldOnesRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            // 2026-12-12 (build #377 — Sol planet worlds): the Sol road
            // graphs — same nearest-wins rule (older Kaamo/copy gap left).
            foreach (Vector2[] poly in MercuryRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in VenusRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in JupiterRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in SaturnRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in UranusRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in NeptuneRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in PlutoRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            foreach (Vector2[] poly in EarthRoadPolylines)
            {
                NearestOnPolyline(p, poly, ref best, ref bestDist);
            }
            distance = bestDist;
            return best;
        }

        private static void NearestOnPolyline(Vector2 p, Vector2[] points, ref Vector2 best, ref float bestDist)
        {
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[i + 1];
                Vector2 ab = b - a;
                float lenSq = ab.x * ab.x + ab.y * ab.y;
                float t = lenSq > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
                Vector2 q = a + ab * t;
                float d = Vector2.Distance(p, q);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = q;
                }
            }
        }

        private void BuildRoadsForWorld(Transform parent, Vector2[][] polylines, TownId[] towns, string nameSuffix, WorldId world)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            List<Vector2> uvs = new List<Vector2>();
            foreach (Vector2[] poly in polylines)
            {
                AddStrip(poly, verts, tris, uvs, world);
            }

            Mesh mesh = new Mesh();
            mesh.name = "Roads" + nameSuffix;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject roadObject = new GameObject("Roads" + nameSuffix);
            roadObject.transform.SetParent(parent, false);
            MeshFilter filter = roadObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = roadObject.AddComponent<MeshRenderer>();
            // 2026-11-29 cities rework: dark glossy asphalt (wet look)
            // like reference image 3 — the low warm sun gives it the
            // golden reflections from the image.
            renderer.sharedMaterial = WorldMaterials.RoadAsphaltFor(world);

            // v5: glowing cyan edge lines (futuristic planet). Two narrow
            // emissive ribbons flanking the ribbon, 0.03 m above it so
            // they never z-fight. Same polylines, one extra draw call.
            BuildGlowStrips(polylines, parent, nameSuffix, world);
            // 2026-11-29 garage approach road: driveway ribbons + glow.
            BuildDriveways(towns, parent, nameSuffix, world);
            // 2026-11-29 cities rework (reference image 3): dashed centre
            // markings, silver arches with neon, guardrails with neon,
            // planters with greenery. Routes/layout unchanged.
            BuildCenterDashes(polylines, parent, nameSuffix, world);
            BuildArches(polylines, towns, parent, nameSuffix, world);
            BuildGuardrails(polylines, towns, parent, nameSuffix, world);
            BuildPlanters(polylines, towns, parent, nameSuffix, world);
        }

        // 2026-11-29 garage approach road: one 6 m asphalt ribbon per
        // town along the driveway Bezier, plus NeonBlue edge glow (same
        // double-line recipe as the road, scaled to the driveway width).
        // Same lift as the road (0.15 m) and the same terrain-following
        // sampling, so the driveway reads as part of the road. The
        // terrain is fully flat within 60 m of each town centre and the
        // branch is at 55 m, so the whole driveway sits on flat ground.
        // One combined mesh per material for all eight driveways.
        private void BuildDriveways(TownId[] towns, Transform parent, string nameSuffix, WorldId world)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            List<Vector2> uvs = new List<Vector2>();
            List<Vector3> glowVerts = new List<Vector3>();
            List<int> glowTris = new List<int>();
            List<Vector2> glowUvs = new List<Vector2>();
            // 2026-11-30 (Jesse: new towns): one driveway per town,
            // all 8 towns of this world.
            foreach (TownId town in towns)
            {
                Vector2[] points = DrivewayPoints(town);
                AddStrip(points, DrivewayWidth, verts, tris, uvs, world);
                AddGlowStrip(points, DrivewayWidth, glowVerts, glowTris, glowUvs, world);
            }

            Mesh mesh = new Mesh();
            mesh.name = "Driveways" + nameSuffix;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject drivewayObject = new GameObject("Driveways" + nameSuffix);
            drivewayObject.transform.SetParent(parent, false);
            drivewayObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            drivewayObject.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.RoadAsphaltFor(world);

            Mesh glowMesh = new Mesh();
            glowMesh.name = "DrivewayGlow" + nameSuffix;
            glowMesh.SetVertices(glowVerts);
            glowMesh.SetTriangles(glowTris, 0);
            glowMesh.SetUVs(0, glowUvs);
            glowMesh.RecalculateNormals();
            glowMesh.RecalculateBounds();
            GameObject glowObject = new GameObject("DrivewayGlow" + nameSuffix);
            glowObject.transform.SetParent(parent, false);
            glowObject.AddComponent<MeshFilter>().sharedMesh = glowMesh;
            glowObject.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.NeonBlueFor(world);
        }

        private void BuildGlowStrips(Vector2[][] polylines, Transform parent, string nameSuffix, WorldId world)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            List<Vector2> uvs = new List<Vector2>();
            foreach (Vector2[] poly in polylines)
            {
                AddGlowStrip(poly, verts, tris, uvs, world);
            }

            Mesh mesh = new Mesh();
            mesh.name = "RoadGlow" + nameSuffix;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject glowObject = new GameObject("RoadGlow" + nameSuffix);
            glowObject.transform.SetParent(parent, false);
            MeshFilter filter = glowObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = glowObject.AddComponent<MeshRenderer>();
            // 2026-11-29 cities rework: neon blue edge lines, same blue
            // family as the tower neon (was cyan).
            // 2026-12-09 (build #310): Mars roadway glow strips are
            // RED, not cyan (Jesse). Every other world keeps
            // NeonBlueFor; NeonBlueFor itself is untouched (the
            // ocean/station neon still uses it).
            renderer.sharedMaterial = world == WorldId.Mars
                ? WorldMaterials.GetEmissive(WorldTheme.MarsNeonRed)
                : WorldMaterials.NeonBlueFor(world);
        }

        // 2026-11-29 cities rework (reference image 3): glowing
        // blue-white dashed centre markings. Walked at 1 m steps along
        // both polylines; a dash is 3.5 m on, 4.5 m off (8 m period).
        // One combined mesh, 0.03 m above the road surface.
        private void BuildCenterDashes(Vector2[][] polylines, Transform parent, string nameSuffix, WorldId world)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            List<Vector2> uvs = new List<Vector2>();
            foreach (Vector2[] poly in polylines)
            {
                float dist = 0f;
                for (int i = 0; i < poly.Length - 1; i++)
                {
                    Vector2 a = poly[i];
                    Vector2 b = poly[i + 1];
                    float len = Vector2.Distance(a, b);
                    Vector2 dir = (b - a) / Mathf.Max(len, 0.001f);
                    Vector2 perp = new Vector2(-dir.y, dir.x);
                    int steps = Mathf.Max(1, Mathf.RoundToInt(len));
                    for (int s = 0; s < steps; s++)
                    {
                        float d0 = dist + s;
                        float d1 = dist + s + 1f;
                        if (d0 % 8f >= 3.5f)
                        {
                            continue;
                        }
                        Vector2 p0 = a + dir * s;
                        Vector2 p1 = a + dir * (s + 1f);
                        float y0 = RoadHeight(p0.x, p0.y, world) + RoadLift + 0.03f;
                        float y1 = RoadHeight(p1.x, p1.y, world) + RoadLift + 0.03f;
                        int baseIndex = verts.Count;
                        verts.Add(new Vector3(p0.x - perp.x * 0.15f, y0, p0.y - perp.y * 0.15f));
                        verts.Add(new Vector3(p0.x + perp.x * 0.15f, y0, p0.y + perp.y * 0.15f));
                        verts.Add(new Vector3(p1.x - perp.x * 0.15f, y1, p1.y - perp.y * 0.15f));
                        verts.Add(new Vector3(p1.x + perp.x * 0.15f, y1, p1.y + perp.y * 0.15f));
                        uvs.Add(new Vector2(0f, 0f));
                        uvs.Add(new Vector2(1f, 0f));
                        uvs.Add(new Vector2(0f, 1f));
                        uvs.Add(new Vector2(1f, 1f));
                        tris.Add(baseIndex);
                        tris.Add(baseIndex + 1);
                        tris.Add(baseIndex + 2);
                        tris.Add(baseIndex + 1);
                        tris.Add(baseIndex + 3);
                        tris.Add(baseIndex + 2);
                    }
                    dist += len;
                }
            }
            if (verts.Count == 0)
            {
                return;
            }
            Mesh mesh = new Mesh();
            mesh.name = "RoadDashes" + nameSuffix;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject dashObject = new GameObject("RoadDashes" + nameSuffix);
            dashObject.transform.SetParent(parent, false);
            dashObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            dashObject.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.DashWhiteFor(world);
        }

        // 2026-11-29 cities rework (reference image 3): silver arches
        // spanning the road every ~120 m, each with a blue neon strip on
        // its inner arc. Skipped within 60 m of a town centre so the
        // garage plazas stay open. Posts stand just outside the road
        // edge; the arc apex is ~9.5 m up — well clear of any vehicle.
        private void BuildArches(Vector2[][] polylines, TownId[] towns, Transform parent, string nameSuffix, WorldId world)
        {
            List<Matrix4x4> silver = new List<Matrix4x4>();
            List<Matrix4x4> neon = new List<Matrix4x4>();
            foreach (Vector2[] poly in polylines)
            {
                List<Vector2> samples = SamplePolyline(poly);
                float dist = 0f;
                for (int i = 0; i < samples.Count; i++)
                {
                    if (i > 0)
                    {
                        dist += Vector2.Distance(samples[i], samples[i - 1]);
                    }
                    if (dist % 120f > 10f)
                    {
                        continue;
                    }
                    Vector2 p = samples[i];
                    if (NearTown(p, 60f, towns))
                    {
                        continue;
                    }
                    Vector2 next = samples[Mathf.Min(i + 1, samples.Count - 1)];
                    Vector2 prev = samples[Mathf.Max(i - 1, 0)];
                    Vector2 dir = next - prev;
                    if (dir.sqrMagnitude < 0.0001f)
                    {
                        dir = Vector2.right;
                    }
                    dir.Normalize();
                    Vector2 perp = new Vector2(-dir.y, dir.x);
                    Vector3 centre = new Vector3(p.x, RoadHeight(p.x, p.y, world) + RoadLift, p.y);
                    Vector3 perp3 = new Vector3(perp.x, 0f, perp.y);
                    // Posts at +-4.6 m, 6 m tall.
                    foreach (float side in new float[] { -4.6f, 4.6f })
                    {
                        Vector3 postPos = centre + perp3 * side;
                        silver.Add(Matrix4x4.TRS(
                            new Vector3(postPos.x, postPos.y + 3f, postPos.z),
                            Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 0f),
                            new Vector3(0.6f, 6f, 0.6f)));
                    }
                    // Arc: semi-ellipse, centre at road level + 6 m,
                    // radiusX 4.6 m, radiusY 3.5 m. 5 chords, 6 samples.
                    // Neon inner arc: radiusX 4.2 m, radiusY 3.1 m.
                    for (int pass = 0; pass < 2; pass++)
                    {
                        float rx = pass == 0 ? 4.6f : 4.2f;
                        float ry = pass == 0 ? 3.5f : 3.1f;
                        Vector3 prevPoint = Vector3.zero;
                        for (int k = 0; k <= 5; k++)
                        {
                            float theta = k * Mathf.PI / 5f;
                            Vector3 pt = centre + perp3 * (Mathf.Cos(theta) * rx)
                                + new Vector3(0f, 6f + Mathf.Sin(theta) * ry, 0f);
                            if (k > 0)
                            {
                                if (pass == 0)
                                {
                                    silver.Add(PropMeshUtil.BeamMatrix(prevPoint, pt, 0.6f, 0.6f));
                                }
                                else
                                {
                                    neon.Add(PropMeshUtil.BeamMatrix(prevPoint, pt, 0.3f, 0.25f));
                                }
                            }
                            prevPoint = pt;
                        }
                    }
                }
            }
            PropMeshUtil.CreateCombined("RoadArches" + nameSuffix, parent, PropMeshUtil.Cube,
                silver, WorldMaterials.ArchSilverFor(world), false);
            PropMeshUtil.CreateCombined("RoadArchNeon" + nameSuffix, parent, PropMeshUtil.Cube,
                neon, WorldMaterials.NeonBlueFor(world), false);
        }

        // 2026-11-29 cities rework (reference image 3): metallic
        // guardrails along both road edges (vertical ribbons, 0.9 m tall)
        // with a blue neon strip on each, plus posts every 20 m.
        // Skipped within 40 m of a town centre so the garage plazas stay
        // open. Both windings are emitted so the rails read from either
        // side of the road.
        private void BuildGuardrails(Vector2[][] polylines, TownId[] towns, Transform parent, string nameSuffix, WorldId world)
        {
            List<Vector3> railVerts = new List<Vector3>();
            List<int> railTris = new List<int>();
            List<Vector2> railUvs = new List<Vector2>();
            List<Vector3> neonVerts = new List<Vector3>();
            List<int> neonTris = new List<int>();
            List<Vector2> neonUvs = new List<Vector2>();
            List<Matrix4x4> posts = new List<Matrix4x4>();
            foreach (Vector2[] poly in polylines)
            {
                List<Vector2> samples = SamplePolyline(poly);
                foreach (float side in new float[] { -4.2f, 4.2f })
                {
                    Vector2 prevPoint = Vector2.zero;
                    bool hasPrev = false;
                    for (int i = 0; i < samples.Count; i++)
                    {
                        Vector2 p = samples[i];
                        bool ok = !NearTown(p, 40f, towns);
                        if (ok && hasPrev)
                        {
                            Vector2 prev = prevPoint;
                            float y0 = RoadHeight(prev.x, prev.y, world) + RoadLift;
                            float y1 = RoadHeight(p.x, p.y, world) + RoadLift;
                            Vector2 perp = PerpOf(samples, i);
                            Vector3 a0 = new Vector3(prev.x + perp.x * side, y0 + 0.3f, prev.y + perp.y * side);
                            Vector3 a1 = new Vector3(prev.x + perp.x * side, y0 + 1.1f, prev.y + perp.y * side);
                            Vector3 b0 = new Vector3(p.x + perp.x * side, y1 + 0.3f, p.y + perp.y * side);
                            Vector3 b1 = new Vector3(p.x + perp.x * side, y1 + 1.1f, p.y + perp.y * side);
                            AddWallQuad(railVerts, railTris, railUvs, a0, a1, b0, b1);
                            // Neon strip on the INNER face of the rail
                            // (toward the road) so drivers see it.
                            float nSide = side + (side > 0f ? -0.12f : 0.12f);
                            Vector3 na0 = new Vector3(prev.x + perp.x * nSide, y0 + 0.55f, prev.y + perp.y * nSide);
                            Vector3 na1 = new Vector3(prev.x + perp.x * nSide, y0 + 0.7f, prev.y + perp.y * nSide);
                            Vector3 nb0 = new Vector3(p.x + perp.x * nSide, y1 + 0.55f, p.y + perp.y * nSide);
                            Vector3 nb1 = new Vector3(p.x + perp.x * nSide, y1 + 0.7f, p.y + perp.y * nSide);
                            AddWallQuad(neonVerts, neonTris, neonUvs, na0, na1, nb0, nb1);
                        }
                        if (ok && i % 2 == 0)
                        {
                            Vector2 perp = PerpOf(samples, i);
                            float y = RoadHeight(p.x, p.y, world) + RoadLift;
                            posts.Add(Matrix4x4.TRS(
                                new Vector3(p.x + perp.x * side, y + 0.7f, p.y + perp.y * side),
                                Quaternion.identity, new Vector3(0.25f, 1.1f, 0.25f)));
                        }
                        prevPoint = p;
                        hasPrev = ok;
                    }
                }
            }
            Mesh railMesh = new Mesh();
            railMesh.name = "RoadRails" + nameSuffix;
            railMesh.SetVertices(railVerts);
            railMesh.SetTriangles(railTris, 0);
            railMesh.SetUVs(0, railUvs);
            railMesh.RecalculateNormals();
            railMesh.RecalculateBounds();
            GameObject railObject = new GameObject("RoadRails" + nameSuffix);
            railObject.transform.SetParent(parent, false);
            railObject.AddComponent<MeshFilter>().sharedMesh = railMesh;
            railObject.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.ArchSilverFor(world);
            Mesh neonMesh = new Mesh();
            neonMesh.name = "RoadRailNeon" + nameSuffix;
            neonMesh.SetVertices(neonVerts);
            neonMesh.SetTriangles(neonTris, 0);
            neonMesh.SetUVs(0, neonUvs);
            neonMesh.RecalculateNormals();
            neonMesh.RecalculateBounds();
            GameObject neonObject = new GameObject("RoadRailNeon" + nameSuffix);
            neonObject.transform.SetParent(parent, false);
            neonObject.AddComponent<MeshFilter>().sharedMesh = neonMesh;
            neonObject.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.NeonBlueFor(world);
            PropMeshUtil.CreateCombined("RoadRailPosts" + nameSuffix, parent, PropMeshUtil.Cube,
                posts, WorldMaterials.ArchSilverFor(world), false);
        }

        // 2026-11-29 cities rework (reference image 3): planters with
        // greenery at intervals along the road edges, alternating sides,
        // outside the town plazas.
        private void BuildPlanters(Vector2[][] polylines, TownId[] towns, Transform parent, string nameSuffix, WorldId world)
        {
            List<Matrix4x4> boxes = new List<Matrix4x4>();
            List<Matrix4x4> bushes = new List<Matrix4x4>();
            List<Matrix4x4> trees = new List<Matrix4x4>();
            int counter = 0;
            foreach (Vector2[] poly in polylines)
            {
                List<Vector2> samples = SamplePolyline(poly);
                for (int i = 0; i < samples.Count; i += 6)
                {
                    Vector2 p = samples[i];
                    if (NearTown(p, 40f, towns))
                    {
                        continue;
                    }
                    float side = (counter % 2 == 0) ? -5.4f : 5.4f;
                    counter++;
                    Vector2 perp = PerpOf(samples, i);
                    float y = RoadHeight(p.x, p.y, world);
                    // 2026-11-30 (Jesse): no trees in the ocean — skip any
                    // planter whose ground is below the waterline. The
                    // roads all stay north of the shore today, so this is
                    // a guard, not a live change.
                    if (y < OceanBuilder.WaterY)
                    {
                        continue;
                    }
                    Vector3 basePos = new Vector3(p.x + perp.x * side, y, p.y + perp.y * side);
                    float yaw = Mathf.Atan2(perp.x, perp.y) * Mathf.Rad2Deg;
                    boxes.Add(Matrix4x4.TRS(
                        new Vector3(basePos.x, y + 0.4f, basePos.z),
                        Quaternion.Euler(0f, yaw, 0f), new Vector3(2.5f, 0.8f, 1.2f)));
                    // 2026-12-05 (build #147 — Void homeworld): no
                    // greenery in the Void city — the planter boxes
                    // stay (dark housings), the bushes / trees do
                    // not grow in a lava-ringed cybernetic city.
                    if (world != WorldId.Void)
                    {
                        bushes.Add(Matrix4x4.TRS(
                            new Vector3(basePos.x, y + 1.25f, basePos.z),
                            Quaternion.identity, new Vector3(1.3f, 0.9f, 1.1f)));
                        trees.Add(Matrix4x4.TRS(
                            new Vector3(basePos.x, y + 0.8f, basePos.z),
                            Quaternion.identity, new Vector3(0.9f, 1.6f, 0.9f)));
                    }
                }
            }
            PropMeshUtil.CreateCombined("RoadPlanterBoxes" + nameSuffix, parent, PropMeshUtil.Cube,
                boxes, WorldMaterials.FrameWhiteFor(world), false);
            PropMeshUtil.CreateCombined("RoadPlanterBushes" + nameSuffix, parent, PropMeshUtil.Sphere,
                bushes, WorldMaterials.TerraceGreenFor(world), false);
            PropMeshUtil.CreateCombined("RoadPlanterTrees" + nameSuffix, parent, PropMeshUtil.Cone,
                trees, WorldMaterials.TerraceGreenFor(world), false);
        }

        // Samples a polyline every ~10 m (same step as the road ribbon).
        private static List<Vector2> SamplePolyline(Vector2[] points)
        {
            List<Vector2> samples = new List<Vector2>();
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[i + 1];
                float len = Vector2.Distance(a, b);
                int steps = Mathf.Max(1, Mathf.RoundToInt(len / SampleStep));
                for (int s = 0; s < steps; s++)
                {
                    samples.Add(Vector2.Lerp(a, b, s / (float)steps));
                }
            }
            samples.Add(points[points.Length - 1]);
            return samples;
        }

        // Horizontal perpendicular of the road direction at sample i.
        private static Vector2 PerpOf(List<Vector2> samples, int i)
        {
            Vector2 next = samples[Mathf.Min(i + 1, samples.Count - 1)];
            Vector2 prev = samples[Mathf.Max(i - 1, 0)];
            Vector2 dir = next - prev;
            if (dir.sqrMagnitude < 0.0001f)
            {
                dir = Vector2.right;
            }
            dir.Normalize();
            return new Vector2(-dir.y, dir.x);
        }

        // One vertical quad (a0-a1-b1-b0) with both windings so a wall
        // reads from either side.
        private static void AddWallQuad(List<Vector3> verts, List<int> tris, List<Vector2> uvs,
            Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1)
        {
            int baseIndex = verts.Count;
            verts.Add(a0);
            verts.Add(a1);
            verts.Add(b0);
            verts.Add(b1);
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(0f, 1f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, 1f));
            tris.Add(baseIndex);
            tris.Add(baseIndex + 1);
            tris.Add(baseIndex + 2);
            tris.Add(baseIndex + 1);
            tris.Add(baseIndex + 3);
            tris.Add(baseIndex + 2);
            tris.Add(baseIndex);
            tris.Add(baseIndex + 2);
            tris.Add(baseIndex + 1);
            tris.Add(baseIndex + 1);
            tris.Add(baseIndex + 2);
            tris.Add(baseIndex + 3);
        }

        private static bool NearTown(Vector2 p, float radius, TownId[] towns)
        {
            // 2026-11-30 (Jesse: new towns): all 8 towns, so arches /
            // guardrails / planters stay out of the new garage plazas
            // exactly as they do for the desert three.
            // 2026-12-02 (build 17): the towns are this world's —
            // TownPos is world-aware, so the Vossk plazas clear too.
            foreach (TownId town in towns)
            {
                Vector3 c = WorldData.TownPos(town);
                if (Vector2.Distance(p, new Vector2(c.x, c.z)) < radius)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-07 (build #226 — Jesse: Mars roads in the sky):
        // every road-following mesh (ribbon, glow, dashes, arches,
        // guardrails, planters, driveways) heights itself from the
        // terrain — but inside the CD2 rect SampleHeight returns the
        // baked LVL1 stunt-terrain heights (up to 200 m), which is
        // the CD2 ground, not Mars land. Mars roads inside the rect
        // climbed the LVL1 terrain (2,810 m of road up to 188 m
        // above the Mars ground — the sky road in Jesse's
        // screenshot). Mars callers use SampleMarsHeight (#213);
        // every other world is unchanged (SampleMarsHeight ==
        // SampleHeight outside the rect, and Vossk/Void never reach
        // the rect). SampleHeight itself stays untouched — the
        // Terran stunt area still needs the LVL1 heights there.
        private static float RoadHeight(float x, float z, WorldId world)
        {
            return world == WorldId.Mars
                ? TerrainGenerator.SampleMarsHeight(x, z)
                : TerrainGenerator.SampleHeight(x, z);
        }

        // Two 0.5 m emissive ribbons at ±(half width − 0.35 m) along a
        // polyline, following the terrain like the road ribbon.
        private void AddGlowStrip(Vector2[] points, List<Vector3> verts, List<int> tris, List<Vector2> uvs, WorldId world)
        {
            AddGlowStrip(points, RoadWidth, verts, tris, uvs, world);
        }

        private void AddGlowStrip(Vector2[] points, float width, List<Vector3> verts, List<int> tris, List<Vector2> uvs, WorldId world)
        {
            List<Vector2> samples = new List<Vector2>();
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[i + 1];
                float len = Vector2.Distance(a, b);
                int steps = Mathf.Max(1, Mathf.RoundToInt(len / SampleStep));
                for (int s = 0; s < steps; s++)
                {
                    samples.Add(Vector2.Lerp(a, b, s / (float)steps));
                }
            }
            samples.Add(points[points.Length - 1]);

            // 2026-11-29 cities rework (reference image 3): DOUBLE neon
            // edge lines per side — an outer line at the road edge and an
            // inner line 0.55 m in, like the image.
            float[] offsets = new float[]
            {
                -(width * 0.5f - 0.35f), -(width * 0.5f - 0.9f),
                width * 0.5f - 0.9f, width * 0.5f - 0.35f
            };
            foreach (float offset in offsets)
            {
                float v = 0f;
                for (int i = 0; i < samples.Count; i++)
                {
                    Vector2 p = samples[i];
                    Vector2 next = samples[Mathf.Min(i + 1, samples.Count - 1)];
                    Vector2 prev = samples[Mathf.Max(i - 1, 0)];
                    Vector2 dir = next - prev;
                    if (dir.sqrMagnitude < 0.0001f)
                    {
                        dir = Vector2.right;
                    }
                    dir.Normalize();
                    Vector2 perp = new Vector2(-dir.y, dir.x);
                    float y = RoadHeight(p.x, p.y, world) + RoadLift + 0.03f;
                    Vector3 left = new Vector3(p.x + perp.x * (offset - 0.125f), y, p.y + perp.y * (offset - 0.125f));
                    Vector3 right = new Vector3(p.x + perp.x * (offset + 0.125f), y, p.y + perp.y * (offset + 0.125f));
                    if (i > 0)
                    {
                        v += Vector2.Distance(samples[i], samples[i - 1]) / width;
                    }
                    int baseIndex = verts.Count;
                    verts.Add(left);
                    verts.Add(right);
                    uvs.Add(new Vector2(0f, v));
                    uvs.Add(new Vector2(1f, v));
                    if (i > 0)
                    {
                        int prevBase = baseIndex - 2;
                        tris.Add(prevBase);
                        tris.Add(prevBase + 1);
                        tris.Add(baseIndex);
                        tris.Add(prevBase + 1);
                        tris.Add(baseIndex + 1);
                        tris.Add(baseIndex);
                    }
                }
            }
        }

        // Samples a polyline every ~10 m and emits a triangle strip ribbon.
        private void AddStrip(Vector2[] points, List<Vector3> verts, List<int> tris, List<Vector2> uvs, WorldId world)
        {
            AddStrip(points, RoadWidth, verts, tris, uvs, world);
        }

        private void AddStrip(Vector2[] points, float width, List<Vector3> verts, List<int> tris, List<Vector2> uvs, WorldId world)
        {
            List<Vector2> samples = new List<Vector2>();
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[i + 1];
                float len = Vector2.Distance(a, b);
                int steps = Mathf.Max(1, Mathf.RoundToInt(len / SampleStep));
                for (int s = 0; s < steps; s++)
                {
                    samples.Add(Vector2.Lerp(a, b, s / (float)steps));
                }
            }
            samples.Add(points[points.Length - 1]);

            float v = 0f;
            for (int i = 0; i < samples.Count; i++)
            {
                Vector2 p = samples[i];
                Vector2 next = samples[Mathf.Min(i + 1, samples.Count - 1)];
                Vector2 prev = samples[Mathf.Max(i - 1, 0)];
                Vector2 dir = next - prev;
                if (dir.sqrMagnitude < 0.0001f)
                {
                    dir = Vector2.right;
                }
                dir.Normalize();
                Vector2 perp = new Vector2(-dir.y, dir.x) * (width * 0.5f);
                float y = RoadHeight(p.x, p.y, world) + RoadLift;
                Vector3 left = new Vector3(p.x - perp.x, y, p.y - perp.y);
                Vector3 right = new Vector3(p.x + perp.x, y, p.y + perp.y);
                if (i > 0)
                {
                    v += Vector2.Distance(samples[i], samples[i - 1]) / width;
                }
                int baseIndex = verts.Count;
                verts.Add(left);
                verts.Add(right);
                uvs.Add(new Vector2(0f, v));
                uvs.Add(new Vector2(1f, v));
                if (i > 0)
                {
                    int prevBase = baseIndex - 2;
                    tris.Add(prevBase);
                    tris.Add(prevBase + 1);
                    tris.Add(baseIndex);
                    tris.Add(prevBase + 1);
                    tris.Add(baseIndex + 1);
                    tris.Add(baseIndex);
                }
            }
        }
    }
}
