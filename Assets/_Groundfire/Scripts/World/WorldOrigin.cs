// Groundfire — floating origin (build #407 / v399, Jesse:
// "do the relayout as its own build").
//
// The 466 worlds keep their logical X offsets ((int)world * 20000 m,
// farthest 9,300,000 m), but the scene origin floats to the player's
// world so the ship, camera, terrain and physics always work near
// x = 0, where float32 spacing is sub-millimetre instead of ~1 m on
// the far worlds (the Kappa ship/terrain warp). WorldData is the
// single conversion point (WorldOffsetFor / named offsets /
// WorldForX / TownPos all speak render space = logical - OriginX);
// this class is the single mover: on a world change it shifts every
// scene root by the delta and raises WorldData.OnOriginShifted so
// cached render positions adjust by the same delta. Relative
// geometry never changes — other worlds stay 20,000 m+ away, so
// visibility, colliders, labels and distances behave exactly as
// before. Called from GameManager.CurrentWorld's setter, which every
// travel funnel already goes through (gate jump, Khador, Galaxy Map
// legs, save load, respawn, new game, position-adopt reconcile).
using UnityEngine;

namespace Groundfire
{
    public static class WorldOrigin
    {
        /// <summary>Move the scene origin to the given world.
        /// No-op when it is already there (the common case: every
        /// same-world CurrentWorld assignment).</summary>
        public static void ShiftTo(WorldId world)
        {
            float deltaX = WorldData.OriginX - WorldData.LogicalOffsetFor(world);
            if (deltaX == 0f)
            {
                WorldData.SetOrigin(world);
                return;
            }
            // Helpers speak the new render space from here on.
            WorldData.SetOrigin(world);
            Vector3 delta = new Vector3(deltaX, 0f, 0f);
            // Every root, inactive included, DontDestroyOnLoad
            // included: built worlds, towns, terrain, NPCs, the
            // player, the camera, world-space label canvases.
            // Skipped: screen-space overlay canvases (their
            // transform is not a world position), the EventSystem,
            // and the Model Settings preview rig (layer 7 + its
            // menu root — it lives at a fixed far rig position and
            // must keep its own precision, not ride the shift).
            Transform[] all = Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            int moved = 0;
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (t == null || t.parent != null)
                {
                    continue;
                }
                GameObject go = t.gameObject;
                if (go.layer == 7 || go.name == "EventSystem"
                    || go.name == "ModelSettingsMenu")
                {
                    continue;
                }
                Canvas canvas = go.GetComponent<Canvas>();
                if (canvas != null
                    && canvas.renderMode != RenderMode.WorldSpace)
                {
                    continue;
                }
                t.position += delta;
                moved++;
            }
            // Colliders / rigidbodies follow the teleported roots
            // before the next physics step reads them.
            Physics.SyncTransforms();
            // Build #408: see AnchorBakedGeometry.
            // Cached render positions (autopilot waypoints, NPC
            // homes, mission targets, neighbour discs...) adjust
            // by the same delta.
            WorldData.RaiseOriginShifted(deltaX);
            Debug.Log("[WorldOrigin] origin -> " + world
                + " (logical " + WorldData.OriginX + "), shifted "
                + moved + " roots by " + deltaX + " m");
        }

        /// <summary>Build #408 (Jesse Dune video): baked-geometry
        /// children of a pre-existing builder root (OceanBuilder
        /// land bands / water / seabed, rig/sky/water station
        /// roots) carry render-space vertices and a zero local
        /// position. The builder root itself rides every origin
        /// shift (its position is -OriginX), so a child built
        /// AFTER a shift to its own world (load-direct save:
        /// ApplySaveData assigns CurrentWorld, shifting, BEFORE
        /// EnsureBuilt builds the world) landed double-offset —
        /// Arrakis land bands sat 560 km west, leaving the grey
        /// void beyond the terrain rect Jesse filmed. Anchoring
        /// the child's WORLD position to zero right after
        /// parenting makes its baked vertices land exactly in
        /// render space whenever it was built; future shifts
        /// move the root and carry it correctly.</summary>
        public static void AnchorBakedGeometry(GameObject go)
        {
            if (go != null) go.transform.position = Vector3.zero;
        }
    }
}
