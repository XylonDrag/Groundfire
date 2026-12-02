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
                Subtitle = "22 stations — Vossk mirror",
                RowColor = new Color(0.06f, 0.28f, 0.12f, 0.85f),
                AccentColor = new Color(0.35f, 0.95f, 0.45f, 1f),
            },
        };

        public static string DisplayName(WorldId world)
        {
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

        /// <summary>True while a cross-world trip is active. Set
        /// by TargetLockSystem on trip start, cleared on trip
        /// end / cancel. The trip owns the corridor while it is
        /// set (see the file doc above).</summary>
        public static bool InTransit { get; set; }

        /// <summary>Is this position in the corridor — in space,
        /// between the two space boxes? True for a trip flyer AND
        /// for a player who took over mid-corridor: the space
        /// clamp reads this, not the trip flag, so taking over
        /// mid-corridor can never snap the player back to the
        /// origin box.</summary>
        public static bool IsInCorridor(Vector3 pos)
        {
            return JumpGateSystem.IsInSpace
                && pos.x > CorridorMinX && pos.x < CorridorMaxX;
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
