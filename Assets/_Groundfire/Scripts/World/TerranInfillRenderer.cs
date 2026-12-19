using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Build #386: GPU-instanced Terran city infill (Jesse:
    /// original building textures). One 3k-tri unit-cube mesh,
    /// per-750 m-chunk matrix batches. Only chunks within
    /// MaxDrawDistance of the camera and intersecting its
    /// frustum are submitted, in DrawMeshInstanced batches of
    /// at most 1023. No colliders here — the tapered-box
    /// collider mesh is built separately, scaled with the
    /// visual (build #387).
    ///
    /// Build #387 (Jesse: Terran buildings 5x): draw distance
    /// 1500 -> 3000 m so 96-304 m towers do not pop in at
    /// half the old range; instance count fell ~11x with the
    /// 100 m grid, so the wider draw is still far cheaper
    /// than the v378 city. Chunk bounds pad 60 -> 120 m to
    /// cover the 5x half-diagonal (~56 m) at chunk edges.
    /// </summary>
    public class TerranInfillRenderer : MonoBehaviour
    {
        public const float MaxDrawDistance = 3000f;
        private const int BatchSize = 1023;

        private Mesh mesh;
        private Material material;
        // Build #411 (Jesse: custom Terran meshes on non-Terran
        // planets): the world this infill belongs to (Terran or
        // Earth only) and the floating origin at build time.
        // DrawMeshInstanced ignores the GameObject transform, so
        // origin shifts never moved these matrices -- built at
        // x~0 they drew at x~0 on every planet. Gate on the
        // owner world and translate by the origin delta.
        private WorldId ownerWorld;
        private float buildOriginX;
        private float cachedDelta = float.NaN;
        private readonly List<Matrix4x4[]> shiftedMatrices =
            new List<Matrix4x4[]>();
        private float chunkSize = 750f;
        private readonly List<Bounds> chunkBounds = new List<Bounds>();
        private readonly List<Matrix4x4[]> chunkMatrices = new List<Matrix4x4[]>();
        private readonly Plane[] frustumPlanes = new Plane[6];

        public void Init(Mesh unitMesh, Material mat,
            Dictionary<long, List<Matrix4x4>> chunks, float size,
            WorldId owner)
        {
            ownerWorld = owner;
            buildOriginX = WorldData.OriginX;
            mesh = unitMesh;
            material = mat;
            // Build #392: DrawMeshInstanced needs the
            // INSTANCING_ON shader variant in the player
            // build (see TexturedBuildingMaterial in
            // TownBuilder.cs — the variant was stripped, so
            // the infill rendered nothing on device while
            // its colliders stayed live). The material flag
            // is set at creation; set it here too so no
            // future material swap can re-break the draw.
            if (material != null)
            {
                material.enableInstancing = true;
            }
            chunkSize = size;
            foreach (KeyValuePair<long, List<Matrix4x4>> chunk in chunks)
            {
                int cx = (int)(chunk.Key >> 32);
                int cz = (int)(chunk.Key & 0xffffffffL);
                chunkBounds.Add(new Bounds(
                    new Vector3((cx + 0.5f) * chunkSize, 0f, (cz + 0.5f) * chunkSize),
                    new Vector3(chunkSize + 120f, 1200f, chunkSize + 120f)));
                chunkMatrices.Add(chunk.Value.ToArray());
            }
        }

        private void LateUpdate()
        {
            // Build #392 (Jesse: landmass visible from space):
            // DrawMeshInstanced bypasses renderer culling, so
            // never submit ground buildings while in space —
            // even if a parent root is ever active there. The
            // planet sphere is drawn elsewhere and stays.
            if (JumpGateSystem.IsInSpace)
            {
                return;
            }
            // Build #411: Jesse's Terran meshes draw ONLY on
            // their owner world (Terran/Earth). Every other
            // planet's ground submits nothing.
            if (GameManager.CurrentWorld != ownerWorld
                || (ownerWorld != WorldId.Terran
                    && ownerWorld != WorldId.Earth))
            {
                return;
            }
            if (mesh == null || material == null)
            {
                return;
            }
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }
            float deltaX = buildOriginX - WorldData.OriginX;
            if (deltaX != cachedDelta)
            {
                cachedDelta = deltaX;
                shiftedMatrices.Clear();
                for (int i = 0; i < chunkMatrices.Count; i++)
                {
                    Matrix4x4[] src = chunkMatrices[i];
                    if (deltaX == 0f)
                    {
                        shiftedMatrices.Add(src);
                        continue;
                    }
                    Matrix4x4[] dst = new Matrix4x4[src.Length];
                    for (int j = 0; j < src.Length; j++)
                    {
                        dst[j] = src[j];
                        dst[j].m03 += deltaX;
                    }
                    shiftedMatrices.Add(dst);
                }
            }
            GeometryUtility.CalculateFrustumPlanes(cam, frustumPlanes);
            Vector3 camPos = cam.transform.position;
            for (int i = 0; i < chunkMatrices.Count; i++)
            {
                Bounds bounds = chunkBounds[i];
                if (deltaX != 0f)
                {
                    Vector3 c = bounds.center;
                    c.x += deltaX;
                    bounds.center = c;
                }
                // Build #394: giant-hull chase camera sits ~12 km
                // out; fixed 3000 m cull hid every building near
                // the ship. Follow the camera far plane instead.
                float drawDist = Mathf.Max(MaxDrawDistance, cam.farClipPlane * 0.9f);
                if (bounds.SqrDistance(camPos) > drawDist * drawDist)
                {
                    continue;
                }
                if (!GeometryUtility.TestPlanesAABB(frustumPlanes, bounds))
                {
                    continue;
                }
                Matrix4x4[] matrices = shiftedMatrices[i];
                for (int start = 0; start < matrices.Length; start += BatchSize)
                {
                    int count = Mathf.Min(BatchSize, matrices.Length - start);
                    if (start == 0)
                    {
                        Graphics.DrawMeshInstanced(mesh, 0, material, matrices, count);
                    }
                    else
                    {
                        Matrix4x4[] slice = new Matrix4x4[count];
                        System.Array.Copy(matrices, start, slice, 0, count);
                        Graphics.DrawMeshInstanced(mesh, 0, material, slice, count);
                    }
                }
            }
        }
    }
}
