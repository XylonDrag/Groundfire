// Groundfire — CD2 Level One terrain data (build #103, 2026-12-04, Jesse).
// The LVL1 heightmap (1500x1500 m, 257x257 samples, heights 1.1..200 m)
// baked from crashdrive2/level1_layout/lvl1_terrain_heights_m.npy into
// Resources/StuntTerrain/lvl1_heights.bytes (float32 little-endian,
// 257x257 = 66049 floats, row-major h[z, x] — row = z, col = x, the
// standard Unity layout, NO transpose).
//
// Terrain orientation (verified 2026-12-04, NOT the plan's guess): the
// .npy is h[z, x]. Evidence: all 48 town buildings at fixed y=22.584
// sit on terrain 11.3 m under it (range 11.3-11.4, a 0.1 m band —
// impossible by chance), and 10 of 11 spawnpoints sit 14-17 m above it;
// under the transposed reading 5 spawnpoints are BELOW the terrain.
// The plan's "~26-28 m at Spawnpoint1" was wrong (actual 12.7 m).
// Sample() bilinearly interpolates the grid, so it matches the Unity
// Terrain object's own bilinear sampling of the same data (the
// TerrainData heightmap is built from SampleHeight, which routes here).
using System;
using UnityEngine;

namespace Groundfire
{
    /// <summary>Baked CD2 Level One heightmap (plan coords 0..1500).</summary>
    public static class StuntTerrainData
    {
        public const int GridSize = 257; // samples per side
        public const float PlanSize = 1500f; // metres per side

        private static float[] s_heights; // row-major h[z, x], GridSize^2
        private static bool s_loadAttempted;
        private static bool s_loaded;

        public static bool IsLoaded
        {
            get { EnsureLoaded(); return s_loaded; }
        }

        private static void EnsureLoaded()
        {
            if (s_loadAttempted)
            {
                return;
            }
            s_loadAttempted = true;
            TextAsset asset = Resources.Load<TextAsset>("StuntTerrain/lvl1_heights");
            if (asset == null || asset.bytes == null || asset.bytes.Length < GridSize * GridSize * 4)
            {
                Debug.LogError("[StuntTerrainData] lvl1_heights.bytes missing or short ("
                    + (asset == null ? "null" : asset.bytes.Length + " bytes")
                    + ") — the stunt area falls back to flat desert.");
                return;
            }
            s_heights = new float[GridSize * GridSize];
            Buffer.BlockCopy(asset.bytes, 0, s_heights, 0, GridSize * GridSize * 4);
            s_loaded = true;
        }

        /// <summary>Bilinear height at a WORLD point in the stunt rect.
        /// 0 outside the rect (the caller checks Contains first).</summary>
        public static float Sample(float worldX, float worldZ)
        {
            EnsureLoaded();
            if (!s_loaded)
            {
                return 0f;
            }
            float px = worldX - StuntArea.OriginX;
            float pz = worldZ - StuntArea.OriginZ;
            if (px < 0f || px > PlanSize || pz < 0f || pz > PlanSize)
            {
                return 0f;
            }
            float fx = px / PlanSize * (GridSize - 1);
            float fz = pz / PlanSize * (GridSize - 1);
            int ix = Mathf.Min((int)fx, GridSize - 2);
            int iz = Mathf.Min((int)fz, GridSize - 2);
            float tx = fx - ix;
            float tz = fz - iz;
            float h00 = s_heights[iz * GridSize + ix];
            float h10 = s_heights[iz * GridSize + ix + 1];
            float h01 = s_heights[(iz + 1) * GridSize + ix];
            float h11 = s_heights[(iz + 1) * GridSize + ix + 1];
            return Mathf.Lerp(
                Mathf.Lerp(h00, h10, tx),
                Mathf.Lerp(h01, h11, tx), tz);
        }
    }
}
