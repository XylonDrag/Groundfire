// Groundfire — props (DESIGN.md §1). Deterministic scatter (seed 1337):
// ~150 trees (cone + cylinder), ~80 rocks (scaled spheres), ~40 signs and
// crates near roads/towns. Kept off roads, out of town centres, and away
// from the player spawn.
//
// PERFORMANCE (§13): all props of one material are combined into a single
// mesh (5 draw calls for every prop in the world). Only the rocks get a
// collider; trees have no collider by design (see DEVIATIONS.md).
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public class PropPlacer : MonoBehaviour
    {
        public const int TreeCount = 150;
        public const int RockCount = 80;
        public const int SignCrateCount = 40;

        private void Awake()
        {
            Scatter();
        }

        private void Scatter()
        {
            System.Random rng = new System.Random(WorldData.TerrainSeed);
            List<Matrix4x4> trunks = new List<Matrix4x4>();
            List<Matrix4x4> foliage = new List<Matrix4x4>();
            List<Matrix4x4> rocks = new List<Matrix4x4>();
            List<Matrix4x4> crates = new List<Matrix4x4>();
            List<Matrix4x4> signPosts = new List<Matrix4x4>();
            List<Matrix4x4> signBoards = new List<Matrix4x4>();

            ScatterTrees(rng, trunks, foliage);
            ScatterRocks(rng, rocks);
            ScatterSignsAndCrates(rng, crates, signPosts, signBoards);

            // v5 theme: alien flora — dark trunks, bioluminescent teal
            // foliage; dark slate rocks; dark-metal crates; pale-cyan signs.
            PropMeshUtil.CreateCombined("PropTrunks", transform, PropMeshUtil.Cylinder,
                trunks, WorldMaterials.Get(new Color(0.14f, 0.12f, 0.14f)), false);
            PropMeshUtil.CreateCombined("PropFoliage", transform, PropMeshUtil.Cone,
                foliage, WorldMaterials.Get(new Color(0.12f, 0.55f, 0.50f)), false);
            PropMeshUtil.CreateCombined("PropRocks", transform, PropMeshUtil.Sphere,
                rocks, WorldMaterials.Get(new Color(0.18f, 0.19f, 0.23f)), true);
            PropMeshUtil.CreateCombined("PropCrates", transform, PropMeshUtil.Cube,
                crates, WorldMaterials.Get(new Color(0.20f, 0.22f, 0.27f)), false);
            PropMeshUtil.CreateCombined("PropSignPosts", transform, PropMeshUtil.Cylinder,
                signPosts, WorldMaterials.Get(new Color(0.3f, 0.3f, 0.32f)), false);
            PropMeshUtil.CreateCombined("PropSignBoards", transform, PropMeshUtil.Cube,
                signBoards, WorldMaterials.Get(new Color(0.75f, 0.95f, 1.0f)), false);
        }

        private void ScatterTrees(System.Random rng, List<Matrix4x4> trunks, List<Matrix4x4> foliage)
        {
            int placed = 0;
            int attempts = 0;
            while (placed < TreeCount && attempts < TreeCount * 20)
            {
                attempts++;
                Vector2 p = RandomPoint(rng);
                if (!IsValidSpot(p))
                {
                    continue;
                }
                float y = TerrainGenerator.SampleHeight(p.x, p.y);
                float trunkH = 2f + (float)rng.NextDouble() * 1.5f;
                float foliageR = 1.8f + (float)rng.NextDouble() * 1.2f;
                float foliageH = 5f + (float)rng.NextDouble() * 3f;
                float yaw = (float)rng.NextDouble() * 360f;
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                trunks.Add(Matrix4x4.TRS(
                    new Vector3(p.x, y + trunkH * 0.5f, p.y), rot, new Vector3(0.7f, trunkH, 0.7f)));
                foliage.Add(Matrix4x4.TRS(
                    new Vector3(p.x, y + trunkH - 0.5f, p.y), rot,
                    new Vector3(foliageR * 2f, foliageH, foliageR * 2f)));
                placed++;
            }
            if (placed < TreeCount)
            {
                Debug.LogWarning("[PropPlacer] Only placed " + placed + " of " + TreeCount + " trees.");
            }
        }

        private void ScatterRocks(System.Random rng, List<Matrix4x4> rocks)
        {
            int placed = 0;
            int attempts = 0;
            while (placed < RockCount && attempts < RockCount * 20)
            {
                attempts++;
                Vector2 p = RandomPoint(rng);
                if (!IsValidSpot(p))
                {
                    continue;
                }
                float y = TerrainGenerator.SampleHeight(p.x, p.y);
                float sx = 1f + (float)rng.NextDouble() * 2f;
                float sy = 0.7f + (float)rng.NextDouble() * 0.8f;
                float sz = 1f + (float)rng.NextDouble() * 2f;
                Quaternion rot = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                rocks.Add(Matrix4x4.TRS(
                    new Vector3(p.x, y + sy * 0.3f, p.y), rot, new Vector3(sx, sy, sz)));
                placed++;
            }
            if (placed < RockCount)
            {
                Debug.LogWarning("[PropPlacer] Only placed " + placed + " of " + RockCount + " rocks.");
            }
        }

        private void ScatterSignsAndCrates(System.Random rng, List<Matrix4x4> crates,
            List<Matrix4x4> signPosts, List<Matrix4x4> signBoards)
        {
            int placed = 0;
            int attempts = 0;
            while (placed < SignCrateCount && attempts < SignCrateCount * 20)
            {
                attempts++;
                Vector2 p = RandomPoint(rng);
                // Signs/crates sit near roads or towns, but never on a road.
                float roadDist = RoadBuilder.DistanceToRoad(new Vector3(p.x, 0f, p.y));
                bool nearRoad = roadDist > 6f && roadDist < 40f;
                bool nearTown = NearestTownDistance(p) < 160f;
                if (!nearRoad && !nearTown)
                {
                    continue;
                }
                if (!IsValidSpot(p))
                {
                    continue;
                }
                float y = TerrainGenerator.SampleHeight(p.x, p.y);
                float yaw = (float)rng.NextDouble() * 360f;
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                if (placed % 2 == 0)
                {
                    // Crate: a box on the ground, sometimes stacked.
                    float s = 1f + (float)rng.NextDouble() * 0.6f;
                    crates.Add(Matrix4x4.TRS(
                        new Vector3(p.x, y + s * 0.5f, p.y), rot, new Vector3(s, s, s)));
                    if (rng.NextDouble() < 0.4)
                    {
                        crates.Add(Matrix4x4.TRS(
                            new Vector3(p.x + 0.4f, y + s * 1.5f, p.y + 0.3f), rot,
                            new Vector3(s * 0.8f, s * 0.8f, s * 0.8f)));
                    }
                }
                else
                {
                    // Sign: post + board.
                    signPosts.Add(Matrix4x4.TRS(
                        new Vector3(p.x, y + 1.1f, p.y), rot, new Vector3(0.25f, 2.2f, 0.25f)));
                    signBoards.Add(Matrix4x4.TRS(
                        new Vector3(p.x, y + 2.5f, p.y), rot, new Vector3(2.4f, 1.2f, 0.15f)));
                }
                placed++;
            }
            if (placed < SignCrateCount)
            {
                Debug.LogWarning("[PropPlacer] Only placed " + placed + " of " + SignCrateCount + " signs/crates.");
            }
        }

        private Vector2 RandomPoint(System.Random rng)
        {
            float x = (float)(rng.NextDouble() * 1900.0 - 950.0);
            float z = (float)(rng.NextDouble() * 1900.0 - 950.0);
            return new Vector2(x, z);
        }

        private bool IsValidSpot(Vector2 p)
        {
            if (Mathf.Abs(p.x) > 950f || Mathf.Abs(p.y) > 950f)
            {
                return false;
            }
            if (NearestTownDistance(p) < WorldData.TownFlattenRadius + 5f)
            {
                return false;
            }
            if (RoadBuilder.DistanceToRoad(new Vector3(p.x, 0f, p.y)) < 10f)
            {
                return false;
            }
            if (Vector2.Distance(p, new Vector2(WorldData.PlayerSpawn.x, WorldData.PlayerSpawn.z)) < 30f)
            {
                return false;
            }
            return true;
        }

        private float NearestTownDistance(Vector2 p)
        {
            float dust = Vector2.Distance(p, new Vector2(WorldData.DusthavenPos.x, WorldData.DusthavenPos.z));
            float iron = Vector2.Distance(p, new Vector2(WorldData.IronFlatsPos.x, WorldData.IronFlatsPos.z));
            float rust = Vector2.Distance(p, new Vector2(WorldData.RustportPos.x, WorldData.RustportPos.z));
            return Mathf.Min(dust, Mathf.Min(iron, rust));
        }
    }
}
