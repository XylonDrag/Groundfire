using System;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Garage EXTERIOR (2026-12-02, Jesse): "Replace the outside
    /// of the garages with the hanger mesh." The building a player
    /// sees from the world when approaching a ground-town garage is
    /// the military aircraft shelter itself — the same GLB the
    /// interior hangar (HangarView) is built from — instead of the
    /// 18 x 14 m gunmetal cube TownBuilder used to put there. The
    /// cube, its roof slab, door, sign boards and neon trim are all
    /// gone; the shelter is the whole exterior now.
    ///
    /// Measured bounds of the loaded model (Unity space — the
    /// loader flips Z, so these are post-flip; measured from the
    /// file with the node chain applied, all 8 parts, "Background"
    /// skipped): X -15.30..+15.30 (30.60 wide), Y 0..13.04,
    /// Z -28.90..+17.00 (45.90 long). The doors sit at local -Z
    /// (DoorLeafA/B z ~-17, DoorFrame z -17.25..-16.32), the back
    /// wall at local +Z (+15.3), and the floor slab runs 11.9 m
    /// out in front of the doors (to -28.9) as a forecourt apron.
    /// So the doorway faces local -Z: the shelter yaw is the old
    /// garage yaw + 180 deg (see ShelterYawDegrees). The doorway
    /// is centred ~2 m off the model's centreline (leaves span
    /// x -11.05..7.31); the opening is ~18 m wide, so the offset
    /// never matters.
    ///
    /// Fit (see SetbackFromCentre): the root sits 12 m behind the
    /// garage centre, away from the road. The doorway then lands
    /// 5 m out from the centre (the old door face was 7 m) and the
    /// apron tip stops 1.1 m short of the road's near edge (road
    /// centreline 22 m out, half-width 4 m) instead of paving over
    /// the road. The back wall sits 27.3 m behind the centre, out
    /// in open terrain away from the town. The floor top is flush
    /// with the garage ground level (the model child is offset by
    /// -floorTop, exactly like the interior), so the slab sinks
    /// 0.11 m into the terrain and the player drives onto it flat.
    ///
    /// Doors: the same skips as the interior (HangarView.
    /// IsSkippedHangarPart) — Window glass and DoorLeaf leaves —
    /// so the outside has no doors either, matching what Jesse
    /// had removed on all hangars. The door frame stays (it is
    /// hangar structure, not a door).
    ///
    /// Colliders: Arch, Shell and DoorFrame get non-convex
    /// MeshColliders, so VehicleController.ResolveCollisions pushes
    /// the player out of the walls exactly like the old cube's
    /// collider did. The Floor gets NONE — it is flush with the
    /// terrain, and the push-out's 2.4 m sphere (centred 1 m above
    /// the vehicle) would read the slab under the wheels as a hit
    /// and shove the vehicle up every frame while it drives over
    /// the apron. Vent and Lamp get none (out of reach). While a
    /// garage is open the whole exterior is inactive (see below),
    /// so its colliders can never fight the docked vehicle.
    ///
    /// Shadows: renderers keep the defaults (cast + receive) — the
    /// old cube cast shadows, and the exterior should too. The
    /// interior's shadowCastingMode Off exists so the sun lights
    /// the interior through the walls; it is interior-only and is
    /// NOT applied here.
    ///
    /// Hide-while-open: the root is named "&lt;town&gt;_Garage", so
    /// TownBuilder.SetGarageBuildingHidden finds it exactly like
    /// the old body — hidden while the garage is open, restored on
    /// close. The interior shelter (HangarView) is a separate
    /// instance placed at the vehicle; the two never show together.
    ///
    /// Scope: only the ground towns have an exterior building to
    /// replace. The oil rig, sky station, water station and the
    /// eight deep stations are pads/decks, the space station and
    /// moon pad are station structures, and the mine garages are
    /// pads — none of them ever had a TownBuilder building, so
    /// there is nothing to replace there and no buildings are
    /// invented for them.
    ///
    /// The GLB is loaded once (static cache) and the meshes +
    /// materials are shared by all 8 towns; each town gets its own
    /// GameObjects. The interior (HangarView.EnsureBuilt) keeps
    /// its own separate load — the two never share instances.
    /// </summary>
    public static class HangarExterior
    {
        /// <summary>How far behind the garage centre (away from
        /// the road) the shelter root sits, in metres. 12 m puts
        /// the doorway 5 m out from the centre (old door face: 7 m)
        /// and the apron tip 16.9 m out — 1.1 m clear of the road's
        /// near edge (22 m centreline, 4 m half-width) — while the
        /// back wall lands 27.3 m behind the centre in open
        /// terrain.</summary>
        public const float SetbackFromCentre = 12f;

        /// <summary>Footprint of the loaded model in shelter-local
        /// metres (Unity space, measured from the file): the floor
        /// slab spans X -15.30..+15.30, Z -28.90..+17.00. Used only
        /// by IsInsideFootprint (keeping the garage light poles out
        /// of the shelter).</summary>
        private const float FootprintMinX = -15.3f;
        private const float FootprintMaxX = 15.3f;
        private const float FootprintMinZ = -28.9f;
        private const float FootprintMaxZ = 17.0f;

        /// <summary>Margin around the footprint for the pole test —
        /// a pole 1 m outside the walls still reads as inside the
        /// building.</summary>
        private const float FootprintMargin = 1f;

        private static bool cacheLoaded;
        private static bool cacheFailed;
        private static List<GlbPart> cacheParts;
        private static Material[] cacheMaterials;
        // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
        // a second material set with the green-tinted shelter
        // paints, so the Vossk exteriors match the interior.
        private static Material[] cacheMaterialsVossk;
        // 2026-12-05 (build #151 — Void homeworld): a third
        // material set with the pink-tinted shelter paints
        // (BuildHangarMaterial routes through the pink-aware
        // ThemeColor for Void, build #147), so the Void
        // exteriors match the interior.
        private static Material[] cacheMaterialsVoid;
        private static float cacheFloorTop;

        /// <summary>
        /// Shelter yaw for a garage whose old yaw was
        /// <paramref name="garageYaw"/> (the yaw that put the old
        /// cube's +Z door face toward the road). The shelter's
        /// doorway sits at local -Z, so the shelter needs the old
        /// yaw + 180 deg to face its doorway at the road.
        /// </summary>
        public static float ShelterYawDegrees(float garageYaw)
        {
            return garageYaw + 180f;
        }

        /// <summary>
        /// Builds one exterior shelter under <paramref name="parent"/>,
        /// named <paramref name="name"/> (TownBuilder passes
        /// "&lt;town&gt;_Garage" so SetGarageBuildingHidden keeps
        /// finding it), at <paramref name="position"/> /
        /// <paramref name="rotation"/>. Returns the root, or null
        /// when the hangar GLB could not be loaded (the error is
        /// logged; the garage then has no exterior building, but
        /// the zone and the garage UI still work).
        /// </summary>
        public static GameObject Build(Transform parent, string name,
            Vector3 position, Quaternion rotation, WorldId world = WorldId.Terran)
        {
            EnsureCache();
            if (cacheFailed || cacheParts == null)
            {
                return null;
            }
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = rotation;

            Transform model = new GameObject("HangarModel").transform;
            model.SetParent(root.transform, false);
            // Floor top flush with the ground plane, exactly like
            // the interior (HangarView.EnsureBuilt): the slab sinks
            // 0.11 m into the terrain and the player drives onto it
            // flat.
            model.localPosition = new Vector3(0f, -cacheFloorTop, 0f);

            for (int i = 0; i < cacheParts.Count; i++)
            {
                GlbPart part = cacheParts[i];
                if (part == null || part.Mesh == null)
                {
                    continue;
                }
                if (HangarView.IsSkippedHangarPart(part.Name))
                {
                    continue;
                }
                GameObject go = new GameObject(part.Name ?? "HangarPart");
                go.transform.SetParent(model, false);
                MeshFilter filter = go.AddComponent<MeshFilter>();
                filter.sharedMesh = part.Mesh;
                MeshRenderer renderer = go.AddComponent<MeshRenderer>();
                // Vossk exteriors wear the green-tinted set,
                // Void exteriors the pink-tinted set (2026-12-05,
                // build #151 — Void homeworld).
                renderer.sharedMaterial = world == WorldId.Void
                    ? cacheMaterialsVoid[i]
                    : world == WorldId.Vossk
                    ? cacheMaterialsVossk[i]
                    : cacheMaterials[i];
                // Structural shell blocks the player like the old
                // cube did (VehicleController.ResolveCollisions
                // pushes out of any non-trigger collider). The
                // Floor is deliberately left without one — see the
                // class comment.
                if (IsStructuralPart(part.Name))
                {
                    MeshCollider collider = go.AddComponent<MeshCollider>();
                    collider.sharedMesh = part.Mesh;
                    collider.convex = false;
                }
            }
            return root;
        }

        /// <summary>
        /// True when <paramref name="worldPos"/> falls inside the
        /// shelter footprint (plus margin) for a shelter placed at
        /// <paramref name="shelterPos"/> / <paramref name="shelterRot"/>.
        /// Y is ignored — a lamp post at any height inside the
        /// footprint would stand inside the building. Used by
        /// TownBuilder to keep the garage light poles out of the
        /// shelter (its far corners reach ~31 m from the garage
        /// centre, past the 30 m pole ring).
        /// </summary>
        public static bool IsInsideFootprint(Vector3 worldPos,
            Vector3 shelterPos, Quaternion shelterRot)
        {
            Vector3 local = Quaternion.Inverse(shelterRot) * (worldPos - shelterPos);
            return local.x >= FootprintMinX - FootprintMargin
                && local.x <= FootprintMaxX + FootprintMargin
                && local.z >= FootprintMinZ - FootprintMargin
                && local.z <= FootprintMaxZ + FootprintMargin;
        }

        /// <summary>Parts that form the walls/roof/door frame — the
        /// only parts that get a collider. The Floor is flush with
        /// the terrain and must not have one (see the class
        /// comment); Vent and Lamp are out of reach.</summary>
        private static bool IsStructuralPart(string partName)
        {
            if (partName == null)
            {
                return false;
            }
            return partName.IndexOf("Arch", StringComparison.OrdinalIgnoreCase) >= 0
                || partName.IndexOf("Shell", StringComparison.OrdinalIgnoreCase) >= 0
                || partName.IndexOf("DoorFrame", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Loads the hangar GLB once and builds one shared
        /// material per part (HangarView.BuildHangarMaterial — the
        /// same builder the interior uses, so the outside matches
        /// the inside). Idempotent; a failed load is remembered so
        /// later towns fail the same way instead of retrying.</summary>
        private static void EnsureCache()
        {
            if (cacheLoaded || cacheFailed)
            {
                return;
            }
            TextAsset glb = Resources.Load<TextAsset>(HangarView.HangarResourcePath);
            if (glb == null || glb.bytes == null || glb.bytes.Length == 0)
            {
                Debug.LogError("[HangarExterior] Hangar GLB not found at Resources/"
                    + HangarView.HangarResourcePath + ".glb.bytes — garages will have no exterior.");
                cacheFailed = true;
                return;
            }
            List<GlbPart> parts = RuntimeGlbLoader.LoadGlbParts(glb.bytes, null, "Background");
            if (parts == null || parts.Count == 0)
            {
                Debug.LogError("[HangarExterior] Hangar GLB loaded no parts — garages will have no exterior.");
                cacheFailed = true;
                return;
            }
            cacheParts = parts;
            cacheFloorTop = HangarView.MeasureHangarFloorTop(parts);
            cacheMaterials = new Material[parts.Count];
            cacheMaterialsVossk = new Material[parts.Count];
            cacheMaterialsVoid = new Material[parts.Count];
            for (int i = 0; i < parts.Count; i++)
            {
                GlbPart part = parts[i];
                cacheMaterials[i] = HangarView.BuildHangarMaterial(
                    part != null ? part.Material : null,
                    part != null ? part.Name : null);
                cacheMaterialsVossk[i] = HangarView.BuildHangarMaterial(
                    part != null ? part.Material : null,
                    part != null ? part.Name : null, WorldId.Vossk);
                // 2026-12-05 (build #151 — Void homeworld): the
                // pink set — BuildHangarMaterial tints through
                // the pink-aware ThemeColor for Void (build #147).
                cacheMaterialsVoid[i] = HangarView.BuildHangarMaterial(
                    part != null ? part.Material : null,
                    part != null ? part.Name : null, WorldId.Void);
            }
            cacheLoaded = true;
            Debug.Log("[HangarExterior] Loaded " + parts.Count + " parts, floor top "
                + cacheFloorTop.ToString("F2") + " m (shared by all towns).");
        }
    }
}
