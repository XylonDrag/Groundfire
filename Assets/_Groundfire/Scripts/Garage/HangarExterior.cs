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
    ///
    /// Per-world hangar meshes (2026-12-08, build #278 —
    /// Jesse: "Actually use Var Hastra for both"): a world can
    /// name a staged station OBJ as its ground-hangar exterior
    /// instead of the shared shelter (see CustomHangarMeshes).
    /// The mesh set is resolved per world and cached; worlds
    /// with no entry keep the shelter, unchanged. The mesh is
    /// the same file the station uses — no duplicate mesh.
    /// 2026-12-12 (build #379 / v371 — Jesse correction): the
    /// Var Hastra mesh was meant for the INSIDE of Kaamo's
    /// hangars, not the outside. Kaamo's entry is removed, so
    /// its ground-hangar exterior is the standard shared
    /// shelter like every other world; HangarView now places
    /// the Var Hastra mesh inside Kaamo hangars instead.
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
        // 2026-12-12 (build #377 — Sol planet worlds): themed shelter
        // material sets per Sol planet, built lazily from the shared
        // parts through BuildHangarMaterial(part, world) — ThemeColor
        // does the tinting, same recipe as the Vossk/Void sets.
        private static readonly Dictionary<WorldId, Material[]> cacheMaterialsSol =
            new Dictionary<WorldId, Material[]>();
        private static float cacheFloorTop;

        /// <summary>
        /// Per-world hangar-mesh override (2026-12-08, build
        /// #278 — Jesse: "Actually use Var Hastra for both").
        /// StationResource is the file under Resources/Stations/
        /// (no extension) — the same mesh the station uses, so
        /// no mesh file is duplicated. Scale is the uniform
        /// scale; station meshes are unit-baked, so this is the
        /// hangar size in metres of mesh width.
        /// </summary>
        private struct HangarMeshOverride
        {
            public string StationResource;
            public float Scale;
        }

        /// <summary>
        /// Per-world hangar-mesh selection (2026-12-08, build
        /// #278). A world maps to the station OBJ it wears as
        /// its ground-hangar exterior. Worlds with no entry
        /// keep the shared shelter GLB, unchanged. To give a
        /// future world its own hangar mesh, add one line here
        /// (world → staged station resource + scale); nothing
        /// else needs to change. The space-station meshes
        /// (#265's scope) are a separate selection and are NOT
        /// affected by this table.
        /// </summary>
        private static readonly Dictionary<WorldId, HangarMeshOverride> CustomHangarMeshes =
            new Dictionary<WorldId, HangarMeshOverride>
        {
            // 2026-12-12 (build #379 / v371 — Jesse correction):
            // Kaamo's Var Hastra entry (MidorianStation at scale
            // 30, build #278) is REMOVED — Var Hastra belongs
            // INSIDE Kaamo hangars (HangarView), and the exterior
            // is the standard shared shelter like other worlds.
            // No world currently overrides its exterior; the
            // table + LoadCustomSet stay for a future world.
        };

        /// <summary>
        /// A resolved hangar exterior mesh set for one world:
        /// the meshes to build, their materials, which parts
        /// get colliders, and the placement/footprint geometry.
        /// The default set is the shared shelter GLB (materials
        /// tinted per world from the shared cache); a custom set
        /// is a staged station OBJ (fixed station materials).
        /// </summary>
        private sealed class HangarMeshSet
        {
            public List<Mesh> Meshes = new List<Mesh>();
            public List<string> Names = new List<string>();
            public List<bool> Colliders = new List<bool>();
            // Fixed materials for a custom station set, parallel
            // to Meshes; null for the default GLB set (whose
            // materials come from the shared per-world cache:
            // Terran / Vossk / Void).
            public Material[] FixedMaterials;
            // Model-child local Y: lifts the mesh so its base
            // sits at ground level (default: -cacheFloorTop, the
            // shelter floor top; custom: -minY*scale - sink).
            public float ModelOffsetY;
            // Uniform scale on the model child (default 1; custom
            // station meshes are unit-baked).
            public float Scale = 1f;
            // Footprint bounds, model-local metres (used by
            // IsInsideFootprint to keep light poles out of the
            // building).
            public float FootMinX, FootMaxX, FootMinZ, FootMaxZ;
            public bool Failed;
        }

        // Resolved mesh sets, one per world that has asked for
        // one (default shelter included). A failed load is
        // remembered as a Failed set so later towns fail the
        // same way instead of retrying.
        private static readonly Dictionary<WorldId, HangarMeshSet> meshSets =
            new Dictionary<WorldId, HangarMeshSet>();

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
            HangarMeshSet set = GetMeshSet(world);
            if (set == null)
            {
                return null;
            }
            // Default GLB set: per-world tinted cache arrays
            // (Terran / Vossk green / Void pink). Custom station
            // set: its fixed station materials.
            Material[] materials = set.FixedMaterials;
            if (materials == null)
            {
                // 2026-12-12 (build #377 — Sol planet worlds): Sol
                // planets wear their themed set; other worlds keep
                // their existing set (Terran default where none).
                // Build #411: every non-Terran/Earth world wears
                // its faction-tinted shelter set -- the Terran
                // set was the default on most planets.
                materials = world == WorldId.Terran || world == WorldId.Earth
                    ? cacheMaterials
                    : world == WorldId.Void
                    ? cacheMaterialsVoid
                    : FactionMaterialsFor(world) ?? cacheMaterials;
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
            // flat. A custom station mesh is lifted by the same
            // offset so its base sits at ground level (see
            // LoadCustomSet).
            model.localPosition = new Vector3(0f, set.ModelOffsetY, 0f);
            model.localScale = Vector3.one * set.Scale;

            for (int i = 0; i < set.Meshes.Count; i++)
            {
                Mesh mesh = set.Meshes[i];
                if (mesh == null)
                {
                    continue;
                }
                string partName = i < set.Names.Count ? set.Names[i] : null;
                if (HangarView.IsSkippedHangarPart(partName))
                {
                    continue;
                }
                GameObject go = new GameObject(partName ?? "HangarPart");
                go.transform.SetParent(model, false);
                MeshFilter filter = go.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                MeshRenderer renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = (materials != null && i < materials.Length)
                    ? materials[i]
                    : null;
                // Structural shell blocks the player like the old
                // cube did (VehicleController.ResolveCollisions
                // pushes out of any non-trigger collider). The
                // Floor is deliberately left without one — see the
                // class comment. A custom station's base mesh is
                // its structure, so it gets one; its emissive /
                // lights overlays do not.
                if (i < set.Colliders.Count && set.Colliders[i])
                {
                    MeshCollider collider = go.AddComponent<MeshCollider>();
                    collider.sharedMesh = mesh;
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
            Vector3 shelterPos, Quaternion shelterRot, WorldId world = WorldId.Terran)
        {
            // The footprint is the world's mesh set (a custom
            // station mesh is a different size to the shelter);
            // fall back to the shelter constants when the set
            // could not be loaded.
            float minX = FootprintMinX, maxX = FootprintMaxX;
            float minZ = FootprintMinZ, maxZ = FootprintMaxZ;
            HangarMeshSet set = GetMeshSet(world);
            if (set != null)
            {
                minX = set.FootMinX; maxX = set.FootMaxX;
                minZ = set.FootMinZ; maxZ = set.FootMaxZ;
            }
            Vector3 local = Quaternion.Inverse(shelterRot) * (worldPos - shelterPos);
            return local.x >= minX - FootprintMargin
                && local.x <= maxX + FootprintMargin
                && local.z >= minZ - FootprintMargin
                && local.z <= maxZ + FootprintMargin;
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

        /// <summary>
        /// Resolved mesh set for a world (cached per world). A
        /// world with a CustomHangarMeshes entry gets its station
        /// mesh; every other world gets the shared shelter GLB.
        /// A failed custom load falls back to the shelter (with
        /// an error logged) so the garage still gets a building.
        /// Returns null only when no set could be loaded at all.
        /// </summary>
        private static HangarMeshSet GetMeshSet(WorldId world)
        {
            HangarMeshSet set;
            if (meshSets.TryGetValue(world, out set))
            {
                return set != null && !set.Failed ? set : null;
            }
            HangarMeshOverride ov;
            if (CustomHangarMeshes.TryGetValue(world, out ov))
            {
                set = LoadCustomSet(world, ov);
                if (set == null || set.Failed)
                {
                    Debug.LogError("[HangarExterior] Custom hangar mesh failed for " + world
                        + " — falling back to the shared shelter.");
                    set = LoadDefaultSet();
                }
            }
            else
            {
                set = LoadDefaultSet();
            }
            meshSets[world] = set;
            return set != null && !set.Failed ? set : null;
        }

        /// <summary>
        /// The shared shelter GLB as a mesh set. Every part is
        /// kept (by index) so the set's meshes line up with the
        /// per-world tinted material arrays; Build skips null
        /// meshes and skipped part names, exactly as before.
        /// </summary>
        private static HangarMeshSet LoadDefaultSet()
        {
            EnsureCache();
            if (cacheFailed || cacheParts == null)
            {
                return new HangarMeshSet { Failed = true };
            }
            HangarMeshSet set = new HangarMeshSet();
            for (int i = 0; i < cacheParts.Count; i++)
            {
                GlbPart part = cacheParts[i];
                set.Meshes.Add(part != null ? part.Mesh : null);
                set.Names.Add(part != null ? part.Name : null);
                set.Colliders.Add(IsStructuralPart(part != null ? part.Name : null));
            }
            set.ModelOffsetY = -cacheFloorTop;
            set.Scale = 1f;
            set.FootMinX = FootprintMinX; set.FootMaxX = FootprintMaxX;
            set.FootMinZ = FootprintMinZ; set.FootMaxZ = FootprintMaxZ;
            // FixedMaterials stays null: Build resolves the
            // per-world tinted cache arrays for the default.
            return set;
        }

        /// <summary>
        /// A staged station OBJ as a hangar mesh set. The base
        /// mesh is required; the emissive and lights meshes are
        /// staged alongside it when they exist (the same three
        /// parts SpaceEnvironment.BuildStation stages for the
        /// station itself). The base mesh is the structure
        /// (collider); the emissive / lights meshes are
        /// overlays. The mesh is unit-baked, so the override
        /// scale is the hangar size; the model is lifted so the
        /// base sits at ground level, sunk 0.5 m so it never
        /// floats on uneven terrain. The footprint comes from
        /// the base mesh bounds at that scale.
        /// </summary>
        private static HangarMeshSet LoadCustomSet(WorldId world, HangarMeshOverride ov)
        {
            Mesh baseMesh = Resources.Load<Mesh>("Stations/" + ov.StationResource);
            if (baseMesh == null)
            {
                Debug.LogError("[HangarExterior] Custom hangar mesh not found for " + world
                    + " at Resources/Stations/" + ov.StationResource + ".");
                return new HangarMeshSet { Failed = true };
            }
            Material baseMat = StationMaterials.StationBaseMaterial(ov.StationResource);
            if (baseMat == null)
            {
                Debug.LogError("[HangarExterior] Custom hangar base material failed for " + world
                    + " (" + ov.StationResource + ").");
                return new HangarMeshSet { Failed = true };
            }
            HangarMeshSet set = new HangarMeshSet();
            set.Scale = ov.Scale;
            List<Material> mats = new List<Material>();
            set.Meshes.Add(baseMesh);
            set.Names.Add(ov.StationResource);
            set.Colliders.Add(true);
            mats.Add(baseMat);
            Mesh emissiveMesh = Resources.Load<Mesh>("Stations/" + ov.StationResource + "_Emissive");
            if (emissiveMesh != null)
            {
                AddStationPart(set, mats, emissiveMesh,
                    StationMaterials.StationEmissiveMaterial(ov.StationResource),
                    ov.StationResource + "_Emissive", false);
            }
            Mesh lightsMesh = Resources.Load<Mesh>("Stations/" + ov.StationResource + "_LightsAdd");
            if (lightsMesh != null)
            {
                AddStationPart(set, mats, lightsMesh,
                    StationMaterials.StationLightsMaterial(ov.StationResource),
                    ov.StationResource + "_LightsAdd", false);
            }
            set.FixedMaterials = mats.ToArray();
            set.ModelOffsetY = -baseMesh.bounds.min.y * ov.Scale - 0.5f;
            set.FootMinX = baseMesh.bounds.min.x * ov.Scale;
            set.FootMaxX = baseMesh.bounds.max.x * ov.Scale;
            set.FootMinZ = baseMesh.bounds.min.z * ov.Scale;
            set.FootMaxZ = baseMesh.bounds.max.z * ov.Scale;
            Debug.Log("[HangarExterior] Custom hangar mesh for " + world + ": " + ov.StationResource
                + " at scale " + ov.Scale + " (" + set.Meshes.Count + " parts).");
            return set;
        }

        /// <summary>
        /// Appends an optional station overlay part (emissive /
        /// lights) to a custom set. Skipped when the mesh or the
        /// material is missing — the base mesh already carries
        /// the building, so a missing overlay only loses glow.
        /// </summary>
        private static void AddStationPart(HangarMeshSet set, List<Material> mats,
            Mesh mesh, Material mat, string name, bool collider)
        {
            if (mesh == null || mat == null)
            {
                return;
            }
            set.Meshes.Add(mesh);
            set.Names.Add(name);
            set.Colliders.Add(collider);
            mats.Add(mat);
        }

        /// <summary>Loads the hangar GLB once        // 2026-12-12 (build #377 — Sol planet worlds): the themed
        // shelter set for a Sol planet, or null for any other world
        // (caller falls back to the Terran set). Built once per planet.
        private static Material[] FactionMaterialsFor(WorldId world)
        {
            // Build #411: themed shelter set for ANY world
            // (was Sol/Dune only). BuildHangarMaterial themes
            // where ThemeColor knows the world; the faction
            // accent tint below covers the rest. Cached per world.
            if (world == WorldId.Terran || world == WorldId.Earth)
            {
                return null;
            }
            Material[] mats;
            if (cacheMaterialsSol.TryGetValue(world, out mats))
            {
                return mats;
            }
            EnsureCache();
            if (cacheFailed || cacheParts == null)
            {
                return null;
            }
            mats = new Material[cacheParts.Count];
            for (int i = 0; i < cacheParts.Count; i++)
            {
                GlbPart part = cacheParts[i];
                mats[i] = HangarView.BuildHangarMaterial(
                    part != null ? part.Material : null,
                    part != null ? part.Name : null, world);
                if (mats[i] != null)
                {
                    Color tint = WorldMaterials.FactionAccentColor(world);
                    Color bc = mats[i].GetColor("_BaseColor");
                    mats[i].SetColor("_BaseColor",
                        Color.Lerp(bc, tint, 0.45f));
                }
            }
            cacheMaterialsSol[world] = mats;
            return mats;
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
