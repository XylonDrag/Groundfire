// Groundfire — galaxy map + cross-world travel (2026-12-02, Jesse:
// galaxy map step 3 of 6).
//
// The galaxy map's data (the homeworld list — data-driven, so the
// third, fourth, … homeworlds slot in by appending to Homeworlds)
// and the corridor transit flag.
//
// THE CORRIDOR (build 17's gap): Terran space ends at x 9000, Vossk
// space starts at x 27000 — 18,000 m of deep space with no world in
// it, and WorldData.WorldForX routes everything past the midpoint
// (x 10000) to Vossk. While a cross-world trip is active
// (InTransit), nothing may sample the wrong world's terrain for the
// player: the space clamp spans BOTH boxes (7000..29000) and the
// trip state machine (TargetLockSystem) owns CurrentWorld's flip.
// The clamp also reads the positional test (IsInCorridor), not the
// trip flag alone — a player who takes over mid-corridor is still
// physically in it, and the flag clearing must never snap them back
// to the origin box.
//
// Everything here is offline (local constants, no network anywhere).
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// The galaxy map's data + the corridor transit flag. No
    /// MonoBehaviour, no GameObject — pure data and static state,
    /// the same shape as WorldData.
    /// </summary>
    public static class GalaxyTravel
    {
        /// <summary>One row on the galaxy map.</summary>
        public struct HomeworldInfo
        {
            public WorldId Id;
            public string Name;
            public string Subtitle;
            // Row background. Vossk's is green-tinted (the theme
            // greens are build 5's job — this is only the map row).
            public Color RowColor;
            // Subtitle text color.
            public Color AccentColor;
        }

        /// <summary>The homeworlds, in map order. Data-driven:
        /// the third, fourth, … homeworlds slot in by appending
        /// here — the map rows, the travel and the trip state all
        /// read this list, never a hardcoded pair.</summary>
        public static readonly HomeworldInfo[] Homeworlds = new HomeworldInfo[]
        {
            new HomeworldInfo
            {
                Id = WorldId.Terran,
                Name = "Terran Homeworld",
                Subtitle = "22 stations — land, sea, space, mine",
                RowColor = new Color(0.12f, 0.14f, 0.18f, 0.85f),
                AccentColor = new Color(0.85f, 0.82f, 0.75f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Vossk,
                Name = "Vossk Homeworld",
                // 2026-12-07 (build #202 — Jesse: no mine in
                // Vossk): 19 stations, not 22 — the 3 mine
                // stations are gone.
                Subtitle = "19 stations — Vossk mirror",
                RowColor = new Color(0.06f, 0.28f, 0.12f, 0.85f),
                AccentColor = new Color(0.35f, 0.95f, 0.45f, 1f),
            },
            // 2026-12-05 (build #144 — Void homeworld): pink row.
            // The 9 built stations are the 8 ground towns +
            // SkyStation (no water/deep stations, no oil rig, no
            // mine). 2026-12-05 (build #147 — Void homeworld):
            // colours are the SAMPLED theme pinks, not the #144
            // provisional values — row is the dark Void base
            // #302030, accent is the bright carrier pink #C02080.
            new HomeworldInfo
            {
                Id = WorldId.Void,
                Name = "Void Homeworld",
                Subtitle = "9 stations — cybernetic city, lava seas",
                RowColor = new Color(0.19f, 0.13f, 0.19f, 0.85f),
                AccentColor = new Color(0.75f, 0.13f, 0.50f, 1f),
            },
            // 2026-12-06 (build #186 — Martian Prime): rust row.
            // The 9 built stations are the 8 ground towns +
            // SkyStation (no ocean, no water/deep stations, no oil
            // rig, no mine). Row is the dark rust #c1440e at 0.37
            // value, accent is the rust itself #c1440e.
            new HomeworldInfo
            {
                Id = WorldId.Mars,
                Name = "Martian Prime Homeworld",
                Subtitle = "9 stations — rust deserts, no seas",
                RowColor = new Color(0.28f, 0.10f, 0.03f, 0.85f),
                AccentColor = new Color(0.76f, 0.27f, 0.05f, 1f),
            },
        };

        public static string DisplayName(WorldId world)
        {
            if (world == WorldId.Mars) return "Martian Prime Homeworld";
            if (world == WorldId.Void) return "Void Homeworld";
            return world == WorldId.Vossk ? "Vossk Homeworld" : "Terran Homeworld";
        }

        // --- the corridor ---
        // Terran space box ends x 9000; Vossk space box starts
        // x 27000. Between them is 18,000 m of deep space.
        public const float CorridorMinX = 9000f;
        public const float CorridorMaxX = 27000f;
        // The clamp while in transit spans BOTH space boxes
        // (Terran 7000..9000, Vossk 27000..29000).
        public const float TransitClampMinX = 7000f;
        public const float TransitClampMaxX = 29000f;
        // 2026-12-05 (build #144 — Void homeworld): the second
        // corridor. Vossk space box ends x 29000; Void space
        // box starts x 47000 (centre 48000 ± 1000). Same 18,000 m
        // of deep space; the clamp spans both boxes (27000..49000).
        public const float CorridorMinXVoid = 29000f;
        public const float CorridorMaxXVoid = 47000f;
        public const float TransitClampMinXVoid = 27000f;
        public const float TransitClampMaxXVoid = 49000f;
        // 2026-12-06 (build #186 — Martian Prime): the third
        // corridor. Void space box ends x 49000; Mars space box
        // starts x 67000 (centre 68000 ± 1000). Same 18,000 m
        // of deep space; the clamp spans both boxes (47000..69000).
        public const float CorridorMinXMars = 49000f;
        public const float CorridorMaxXMars = 67000f;
        public const float TransitClampMinXMars = 47000f;
        public const float TransitClampMaxXMars = 69000f;

        /// <summary>Corridor (deep-space gap) between two worlds:
        /// Terran↔Vossk 9000..27000, Vossk↔Void 29000..47000,
        /// Terran↔Void the whole span 9000..47000 (a direct trip
        /// flies straight through Vossk space). The pair is
        /// unordered — (a, b) and (b, a) give the same gap.
        /// 2026-12-06 (build #186 — Martian Prime): Void↔Mars
        /// 49000..67000, Vossk↔Mars 29000..67000, Terran↔Mars the
        /// whole span 9000..67000 (a direct trip flies straight
        /// through Vossk and Void space).</summary>
        public static float CorridorMinXFor(WorldId from, WorldId to)
        {
            if ((from == WorldId.Void && to == WorldId.Mars)
                || (from == WorldId.Mars && to == WorldId.Void)) return CorridorMinXMars;
            if ((from == WorldId.Vossk && to == WorldId.Mars)
                || (from == WorldId.Mars && to == WorldId.Vossk)) return CorridorMinXVoid;
            if ((from == WorldId.Terran && to == WorldId.Void)
                || (from == WorldId.Void && to == WorldId.Terran)) return CorridorMinX;
            if ((from == WorldId.Vossk && to == WorldId.Void)
                || (from == WorldId.Void && to == WorldId.Vossk)) return CorridorMinXVoid;
            return CorridorMinX;
        }

        public static float CorridorMaxXFor(WorldId from, WorldId to)
        {
            if (from == WorldId.Mars || to == WorldId.Mars) return CorridorMaxXMars;
            if ((from == WorldId.Terran && to == WorldId.Void)
                || (from == WorldId.Void && to == WorldId.Terran)) return CorridorMaxXVoid;
            if ((from == WorldId.Vossk && to == WorldId.Void)
                || (from == WorldId.Void && to == WorldId.Vossk)) return CorridorMaxXVoid;
            return CorridorMaxX;
        }

        /// <summary>Transit clamp (both space boxes) for a trip
        /// between two worlds: Terran↔Vossk 7000..29000,
        /// Vossk↔Void 27000..49000, Terran↔Void the whole span
        /// 7000..49000. 2026-12-06 (build #186 — Martian Prime):
        /// Void↔Mars 47000..69000, Vossk↔Mars 27000..69000,
        /// Terran↔Mars the whole span 7000..69000.</summary>
        public static float TransitClampMinXFor(WorldId from, WorldId to)
        {
            if ((from == WorldId.Void && to == WorldId.Mars)
                || (from == WorldId.Mars && to == WorldId.Void)) return TransitClampMinXMars;
            if ((from == WorldId.Vossk && to == WorldId.Mars)
                || (from == WorldId.Mars && to == WorldId.Vossk)) return TransitClampMinXVoid;
            if ((from == WorldId.Terran && to == WorldId.Void)
                || (from == WorldId.Void && to == WorldId.Terran)) return TransitClampMinX;
            if ((from == WorldId.Vossk && to == WorldId.Void)
                || (from == WorldId.Void && to == WorldId.Vossk)) return TransitClampMinXVoid;
            return TransitClampMinX;
        }

        public static float TransitClampMaxXFor(WorldId from, WorldId to)
        {
            if (from == WorldId.Mars || to == WorldId.Mars) return TransitClampMaxXMars;
            if ((from == WorldId.Terran && to == WorldId.Void)
                || (from == WorldId.Void && to == WorldId.Terran)) return TransitClampMaxXVoid;
            if ((from == WorldId.Vossk && to == WorldId.Void)
                || (from == WorldId.Void && to == WorldId.Vossk)) return TransitClampMaxXVoid;
            return TransitClampMaxX;
        }

        /// <summary>True while a cross-world trip is active. Set
        /// by TargetLockSystem on trip start, cleared on trip
        /// end / cancel. The trip owns the corridor while it is
        /// set (see the file doc above).</summary>
        public static bool InTransit { get; set; }

        // 2026-12-05 (build #145 — Void homeworld): the trip's
        // pair, while InTransit. The transit clamp is per-pair
        // (TransitClampMin/MaxXFor) — the trip start sets both,
        // the trip end / cancel clears them with InTransit, so
        // the clamp code never has to guess which corridor the
        // trip is flying. Defaults are the original pair
        // (Terran<->Vossk), so any stale read behaves exactly
        // like the old constants.
        public static WorldId TransitFrom { get; set; } = WorldId.Terran;
        public static WorldId TransitTo { get; set; } = WorldId.Vossk;

        /// <summary>Is this position in the corridor — in space,
        /// between the two space boxes? True for a trip flyer AND
        /// for a player who took over mid-corridor: the space
        /// clamp reads this, not the trip flag, so taking over
        /// mid-corridor can never snap the player back to the
        /// origin box.</summary>
        public static bool IsInCorridor(Vector3 pos)
        {
            // 2026-12-05 (build #145 — Void homeworld): TWO gaps
            // now — Terran<->Vossk (9000..27000) and Vossk<->Void
            // (29000..47000). The Vossk space box (27000..29000)
            // sits BETWEEN the gaps, so a player in Vossk space
            // is not "in the corridor" — the two ranges are
            // checked separately, never as one 9000..47000 span.
            // 2026-12-06 (build #186 — Martian Prime): THREE gaps
            // — Void<->Mars (49000..67000) joins them, the Void
            // space box (47000..49000) sitting between the second
            // and third gaps the same way.
            return JumpGateSystem.IsInSpace
                && ((pos.x > CorridorMinX && pos.x < CorridorMaxX)
                    || (pos.x > CorridorMinXVoid && pos.x < CorridorMaxXVoid)
                    || (pos.x > CorridorMinXMars && pos.x < CorridorMaxXMars));
        }

        /// <summary>Is this position in the corridor for one
        /// pair — the deep-space gap between `from` and `to`?
        /// The pair-aware form of IsInCorridor, for callers that
        /// know the trip (the trip state machine, the clamp):
        /// Terran<->Vossk 9000..27000, Vossk<->Void 29000..47000,
        /// Terran<->Void the whole span 9000..47000.</summary>
        public static bool IsInCorridorFor(Vector3 pos, WorldId from, WorldId to)
        {
            return JumpGateSystem.IsInSpace
                && pos.x > CorridorMinXFor(from, to) && pos.x < CorridorMaxXFor(from, to);
        }

        /// <summary>The destination world's spawn pad: Terran
        /// PlayerSpawn (-580, 12, -580), Vossk the same point
        /// +20,000 m X (19420, 12, -580). The trip's final leg
        /// lands here — Leg 2 engages the Dusthaven garage, whose
        /// zone centre is the pad.</summary>
        public static Vector3 SpawnPadFor(WorldId world)
        {
            return WorldData.PlayerSpawn
                + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        /// <summary>Is this position inside the given world's
        /// space box (the 2000x2000 m box around its station)?</summary>
        public static bool IsInWorldSpace(Vector3 pos, WorldId world)
        {
            if (!JumpGateSystem.IsInSpace)
            {
                return false;
            }
            float centreX = JumpGateSystem.SpaceCenterXFor(world);
            return Mathf.Abs(pos.x - centreX) <= JumpGateSystem.SpaceHalfExtent
                && Mathf.Abs(pos.z) <= JumpGateSystem.SpaceHalfExtent;
        }

        /// <summary>Is this position on the given world's ground
        /// (land or ocean — not underground, not in space, and
        /// inside that world's ocean rect)? The trip-completion
        /// test: a player who took over during Leg 2 and landed
        /// on the pad by hand is still in the new world.</summary>
        public static bool IsInWorldGround(Vector3 pos, WorldId world)
        {
            if (JumpGateSystem.IsInSpace || MineGateway.IsUnderground)
            {
                return false;
            }
            return WorldData.WorldForX(pos.x) == world
                && pos.x >= WorldData.OceanMinXFor(world)
                && pos.x <= WorldData.OceanMaxXFor(world)
                && pos.z >= WorldData.OceanMinZFor(world)
                && pos.z <= WorldData.OceanMaxZFor(world);
        }
    }
}
