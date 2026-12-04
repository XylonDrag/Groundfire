// 2026-12-04 build #95 (Jesse): "Every vehicle that has wheels, it should
// appear that the wheels are spinning when the vehicle is driving."
//
// VehicleWheelSplitter separates a Body mesh's wheel components into
// their own child GameObjects (one per wheel, positioned at the measured
// axle, mesh vertices pre-offset by -axle) so WheelSpinner can rotate
// them about the axle. It runs once per vehicle type; the split meshes
// are cached and reused for every later instance of that vehicle.
//
// How a wheel is found (mirrors build95/measure_wheels.py v7, which
// measured the data in VehicleWheelData): connected components of the
// Body mesh's triangles (union-find over shared vertices). A component
// belongs to a wheel slot iff its bbox centre is inside the cylinder
// around the measured axle (YZ distance <= 1.05 * radius, |dx| <=
// halfWidth + 0.1 * radius) AND it is wheel-like (a disc in the YZ
// plane, or a small tread patch of aspect up to 4:1).
//
// FAIL-SAFE: the selection is validated per slot (the union must look
// like a tyre, the union radius and centre must match the measured
// radius/axle within 15%, the axle height above the mesh floor must
// match the radius within 20%, wheel verts <= 25% of the mesh). If ANY
// slot fails, the whole split is aborted and the Body is left exactly
// as it was — the vehicle renders as before, with no spinning wheels.
// A failed vehicle is remembered so the (expensive) union-find is not
// retried on every spawn.
//
// The shared source mesh is NEVER modified: the split builds new Mesh
// objects (wheel meshes + a body-remainder mesh) and assigns the
// remainder to the Body's filter. Submesh / material structure is
// preserved: the remainder keeps every submesh slot (empty ones included)
// with the Body's original materials array, so its rendering is
// byte-identical; each wheel mesh carries only its non-empty submeshes
// with the matching materials. Triangles in submeshes the Body does not
// render (submesh index >= materials) are never moved to a wheel —
// they stay in the remainder, still unrendered.
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public static class VehicleWheelSplitter
    {
        private sealed class SplitMeshes
        {
            public Mesh BodyRemainder;
            public Mesh[] WheelMeshes;
            public Material[][] WheelMaterials;
            public float[] WheelRadii;
            public string[] WheelNames;
            public Vector3[] WheelAxles;
        }

        private static readonly Dictionary<VehicleId, SplitMeshes> s_cache =
            new Dictionary<VehicleId, SplitMeshes>();
        private static readonly HashSet<VehicleId> s_failed = new HashSet<VehicleId>();

        private sealed class CompInfo
        {
            public List<int> Tris = new List<int>();
            public Vector3 Min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            public Vector3 Max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            public int VertCount = -1;
        }

        /// <summary>
        /// Split the Body mesh's wheels into spinning children, if this
        /// vehicle has measured wheel data and the split validates.
        /// No-op (Body untouched) for vehicles without data, for a
        /// failed validation, and when there is no Body mesh.
        /// </summary>
        public static void Split(GameObject root, VehicleId id)
        {
            if (root == null || s_failed.Contains(id))
            {
                return;
            }
            if (!VehicleWheelData.TryGet(id, out VehicleWheelSet set) || set == null
                || set.Wheels == null || set.Wheels.Length == 0)
            {
                return;
            }
            Transform bodyT = root.transform.Find("Body");
            if (bodyT == null)
            {
                return;
            }
            MeshFilter filter = bodyT.GetComponent<MeshFilter>();
            MeshRenderer renderer = bodyT.GetComponent<MeshRenderer>();
            if (filter == null || renderer == null || filter.sharedMesh == null)
            {
                return;
            }
            if (!s_cache.TryGetValue(id, out SplitMeshes meshes))
            {
                int matCount = renderer.sharedMaterials != null
                    && renderer.sharedMaterials.Length > 0
                    ? renderer.sharedMaterials.Length
                    : filter.sharedMesh.subMeshCount;
                if (!TrySplit(filter.sharedMesh, set, bodyT.localScale.x,
                    matCount, renderer.sharedMaterials, out meshes))
                {
                    s_failed.Add(id);
                    return;
                }
                s_cache[id] = meshes;
            }
            ApplySplit(bodyT.gameObject, filter, renderer, meshes);
        }

        private static void ApplySplit(GameObject body, MeshFilter filter,
            MeshRenderer renderer, SplitMeshes meshes)
        {
            filter.mesh = meshes.BodyRemainder;
            for (int i = 0; i < meshes.WheelMeshes.Length; i++)
            {
                GameObject wheel = new GameObject(meshes.WheelNames[i]);
                wheel.transform.SetParent(body.transform, false);
                wheel.transform.localPosition = meshes.WheelAxles[i];
                wheel.transform.localRotation = Quaternion.identity;
                wheel.transform.localScale = Vector3.one;
                MeshFilter wf = wheel.AddComponent<MeshFilter>();
                wf.mesh = meshes.WheelMeshes[i];
                MeshRenderer wr = wheel.AddComponent<MeshRenderer>();
                wr.sharedMaterials = meshes.WheelMaterials[i];
                WheelInfo info = wheel.AddComponent<WheelInfo>();
                info.Radius = meshes.WheelRadii[i];
            }
        }

        // matCount = the renderer's materials length: only submeshes
        // below it render. Triangles in unrendered submeshes stay in
        // the body remainder (still unrendered) and are never moved
        // to a wheel, where they would newly become visible.
        // sourceMats is the Body's materials array (kept for the
        // remainder; each wheel mesh gets the matching subset).
        private static bool TrySplit(Mesh source, VehicleWheelSet set,
            float bodyScale, int matCount, Material[] sourceMats,
            out SplitMeshes result)
        {
            result = null;
            Vector3[] verts = source.vertices;
            if (verts == null || verts.Length == 0)
            {
                return false;
            }
            int subCount = Mathf.Max(1, source.subMeshCount);
            int vertCount = verts.Length;

            // ---- flat triangle list (all submeshes, tagged) ----
            List<int> triVerts = new List<int>();
            List<int> triSub = new List<int>();
            for (int s = 0; s < subCount; s++)
            {
                int[] subTris = source.GetTriangles(s);
                for (int i = 0; i + 2 < subTris.Length; i += 3)
                {
                    triVerts.Add(subTris[i]);
                    triVerts.Add(subTris[i + 1]);
                    triVerts.Add(subTris[i + 2]);
                    triSub.Add(s);
                }
            }
            int triCount = triSub.Count;
            if (triCount == 0)
            {
                return false;
            }

            // ---- union-find over shared vertices ----
            int[] parent = new int[vertCount];
            for (int i = 0; i < vertCount; i++)
            {
                parent[i] = i;
            }
            for (int t = 0; t < triCount; t++)
            {
                int a = triVerts[t * 3];
                int b = triVerts[t * 3 + 1];
                int c = triVerts[t * 3 + 2];
                Union(parent, a, b);
                Union(parent, b, c);
            }

            // ---- group triangles into components, with bboxes ----
            Dictionary<int, CompInfo> comps = new Dictionary<int, CompInfo>();
            for (int t = 0; t < triCount; t++)
            {
                int root = Find(parent, triVerts[t * 3]);
                if (!comps.TryGetValue(root, out CompInfo info))
                {
                    info = new CompInfo();
                    comps[root] = info;
                }
                info.Tris.Add(t);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 v = verts[triVerts[t * 3 + k]];
                    info.Min = Vector3.Min(info.Min, v);
                    info.Max = Vector3.Max(info.Max, v);
                }
            }

            // ---- select components per wheel slot ----
            float meshYMin = source.bounds.min.y;
            List<int>[] slotTris = new List<int>[set.Wheels.Length];
            for (int w = 0; w < set.Wheels.Length; w++)
            {
                VehicleWheel wheel = set.Wheels[w];
                float r = wheel.Radius;
                if (r <= 0f)
                {
                    return false;
                }
                List<int> chosen = new List<int>();
                foreach (KeyValuePair<int, CompInfo> kv in comps)
                {
                    CompInfo info = kv.Value;
                    Vector3 centre = (info.Min + info.Max) * 0.5f;
                    float dyz = Mathf.Sqrt(
                        (centre.y - wheel.Axle.y) * (centre.y - wheel.Axle.y)
                        + (centre.z - wheel.Axle.z) * (centre.z - wheel.Axle.z));
                    if (dyz > 1.05f * r)
                    {
                        continue;
                    }
                    if (Mathf.Abs(centre.x - wheel.Axle.x) > wheel.HalfWidth + 0.1f * r)
                    {
                        continue;
                    }
                    if (!IsWheelLike(info, verts, triVerts, r))
                    {
                        continue;
                    }
                    // Only rendered-submesh triangles move to the
                    // wheel; unrendered ones stay in the body.
                    foreach (int t in info.Tris)
                    {
                        if (triSub[t] < matCount)
                        {
                            chosen.Add(t);
                        }
                    }
                }
                if (chosen.Count == 0)
                {
                    return false;
                }
                slotTris[w] = chosen;
            }

            // ---- validate every slot (fail-safe: any failure aborts) ----
            if (!ValidateSlots(source, set, slotTris, triVerts, triSub, verts, meshYMin))
            {
                return false;
            }

            // ---- build the meshes ----
            return BuildSplitMeshes(source, set, slotTris, triVerts, triSub,
                verts, bodyScale, subCount, sourceMats, out result);
        }

        private static int Find(int[] parent, int x)
        {
            int root = x;
            while (parent[root] != root)
            {
                root = parent[root];
            }
            while (parent[x] != root)
            {
                int next = parent[x];
                parent[x] = root;
                x = next;
            }
            return root;
        }

        private static void Union(int[] parent, int a, int b)
        {
            int ra = Find(parent, a);
            int rb = Find(parent, b);
            if (ra != rb)
            {
                parent[ra] = rb;
            }
        }

        private static bool IsWheelShaped(CompInfo info, float r)
        {
            float ysp = info.Max.y - info.Min.y;
            float zsp = info.Max.z - info.Min.z;
            float xsp = info.Max.x - info.Min.x;
            float m = Mathf.Max(ysp, zsp);
            if (m <= 0f)
            {
                return false;
            }
            return Mathf.Abs(ysp - zsp) / m <= 0.25f && xsp <= 1.1f * m;
        }

        private static bool IsTreadPatch(CompInfo info, float r)
        {
            float ysp = info.Max.y - info.Min.y;
            float zsp = info.Max.z - info.Min.z;
            if (ysp <= 0f || zsp <= 0f)
            {
                return false;
            }
            if (info.VertCount < 0)
            {
                return false;
            }
            return info.VertCount <= 1000 && ysp <= 0.5f * r && zsp <= 0.5f * r
                && Mathf.Min(ysp, zsp) >= 0.25f * Mathf.Max(ysp, zsp);
        }

        private static bool IsWheelLike(CompInfo info, Vector3[] verts,
            List<int> triVerts, float r)
        {
            if (IsWheelShaped(info, r))
            {
                return true;
            }
            if (info.VertCount < 0)
            {
                info.VertCount = CountUniqueVerts(info, triVerts);
            }
            return IsTreadPatch(info, r);
        }

        private static int CountUniqueVerts(CompInfo info, List<int> triVerts)
        {
            HashSet<int> seen = new HashSet<int>();
            foreach (int t in info.Tris)
            {
                seen.Add(triVerts[t * 3]);
                seen.Add(triVerts[t * 3 + 1]);
                seen.Add(triVerts[t * 3 + 2]);
            }
            return seen.Count;
        }

        private static bool ValidateSlots(Mesh source, VehicleWheelSet set,
            List<int>[] slotTris, List<int> triVerts, List<int> triSub,
            Vector3[] verts, float meshYMin)
        {
            float[] unionR = new float[set.Wheels.Length];
            Vector3[] unionCentre = new Vector3[set.Wheels.Length];
            for (int w = 0; w < set.Wheels.Length; w++)
            {
                Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                HashSet<int> seen = new HashSet<int>();
                foreach (int t in slotTris[w])
                {
                    for (int k = 0; k < 3; k++)
                    {
                        int vi = triVerts[t * 3 + k];
                        Vector3 v = verts[vi];
                        min = Vector3.Min(min, v);
                        max = Vector3.Max(max, v);
                        seen.Add(vi);
                    }
                }
                float ysp = max.y - min.y;
                float zsp = max.z - min.z;
                float xsp = max.x - min.x;
                float m = Mathf.Max(ysp, zsp);
                if (m <= 0f || Mathf.Abs(ysp - zsp) / m > 0.25f)
                {
                    return false;
                }
                if (xsp > 1.1f * ysp)
                {
                    return false;
                }
                float rUnion = ysp * 0.5f;
                unionR[w] = rUnion;
                unionCentre[w] = (min + max) * 0.5f;
                // The selected set must match the measurement: same
                // radius and the same axle (within 15%).
                float rMeasured = set.Wheels[w].Radius;
                if (Mathf.Abs(rUnion - rMeasured) / rMeasured > 0.15f)
                {
                    return false;
                }
                float centreDist = Mathf.Sqrt(
                    (unionCentre[w].y - set.Wheels[w].Axle.y)
                        * (unionCentre[w].y - set.Wheels[w].Axle.y)
                    + (unionCentre[w].z - set.Wheels[w].Axle.z)
                        * (unionCentre[w].z - set.Wheels[w].Axle.z));
                if (centreDist > 0.15f * rMeasured)
                {
                    return false;
                }
                // Axle height above the mesh floor ~= radius.
                if (Mathf.Abs((unionCentre[w].y - meshYMin) - rUnion) / rUnion > 0.20f)
                {
                    return false;
                }
                // Wheel verts <= 25% of the mesh.
                if (seen.Count > 0.25f * verts.Length)
                {
                    return false;
                }
            }
            // L/R symmetry on the recomputed radii and axle z.
            if (set.Wheels.Length == 4)
            {
                int lf = IndexOfWheel(set, "WheelFL");
                int rf = IndexOfWheel(set, "WheelFR");
                int lr = IndexOfWheel(set, "WheelRL");
                int rr = IndexOfWheel(set, "WheelRR");
                if (lf >= 0 && rf >= 0)
                {
                    if (Mathf.Abs(unionR[lf] - unionR[rf])
                            / Mathf.Max(unionR[lf], unionR[rf]) > 0.10f)
                    {
                        return false;
                    }
                    float zMax = Mathf.Max(
                        Mathf.Abs(unionCentre[lf].z), Mathf.Abs(unionCentre[rf].z));
                    if (zMax > 0f && Mathf.Abs(unionCentre[lf].z - unionCentre[rf].z)
                            / zMax > 0.20f)
                    {
                        return false;
                    }
                }
                if (lr >= 0 && rr >= 0)
                {
                    if (Mathf.Abs(unionR[lr] - unionR[rr])
                            / Mathf.Max(unionR[lr], unionR[rr]) > 0.10f)
                    {
                        return false;
                    }
                    float zMax = Mathf.Max(
                        Mathf.Abs(unionCentre[lr].z), Mathf.Abs(unionCentre[rr].z));
                    if (zMax > 0f && Mathf.Abs(unionCentre[lr].z - unionCentre[rr].z)
                            / zMax > 0.20f)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private static int IndexOfWheel(VehicleWheelSet set, string name)
        {
            for (int i = 0; i < set.Wheels.Length; i++)
            {
                if (set.Wheels[i].Name == name)
                {
                    return i;
                }
            }
            return -1;
        }

        private static bool BuildSplitMeshes(Mesh source, VehicleWheelSet set,
            List<int>[] slotTris, List<int> triVerts, List<int> triSub,
            Vector3[] verts, float bodyScale, int subCount,
            Material[] sourceMats, out SplitMeshes result)
        {
            result = new SplitMeshes();
            int wheelCount = set.Wheels.Length;
            result.WheelMeshes = new Mesh[wheelCount];
            result.WheelMaterials = new Material[wheelCount][];
            result.WheelRadii = new float[wheelCount];
            result.WheelNames = new string[wheelCount];
            result.WheelAxles = new Vector3[wheelCount];

            HashSet<int> wheelTriSet = new HashSet<int>();
            for (int w = 0; w < wheelCount; w++)
            {
                foreach (int t in slotTris[w])
                {
                    wheelTriSet.Add(t);
                }
            }

            for (int w = 0; w < wheelCount; w++)
            {
                VehicleWheel wheel = set.Wheels[w];
                Material[] mats;
                Mesh wheelMesh = BuildSubsetMesh(source, slotTris[w], triVerts,
                    triSub, verts, -wheel.Axle, subCount, false,
                    sourceMats, out mats);
                if (wheelMesh == null)
                {
                    return false;
                }
                result.WheelMeshes[w] = wheelMesh;
                result.WheelMaterials[w] = mats;
                result.WheelRadii[w] = wheel.Radius * bodyScale;
                result.WheelNames[w] = wheel.Name;
                result.WheelAxles[w] = wheel.Axle;
            }

            List<int> bodyTris = new List<int>();
            for (int t = 0; t < triSub.Count; t++)
            {
                if (!wheelTriSet.Contains(t))
                {
                    bodyTris.Add(t);
                }
            }
            Material[] bodyMats;
            Mesh bodyMesh = BuildSubsetMesh(source, bodyTris, triVerts,
                triSub, verts, Vector3.zero, subCount, true,
                sourceMats, out bodyMats);
            if (bodyMesh == null)
            {
                return false;
            }
            result.BodyRemainder = bodyMesh;
            return true;
        }

        // Builds a new Mesh from a subset of the source's triangles.
        // Vertices are offset by `offset` (wheels: -axle, so they are
        // relative to the axle; body: zero). When keepAllSubmeshes is
        // false, only submeshes with triangles are kept and the
        // materials array is compacted to match; when true, every
        // submesh slot is kept (empty ones included) and the full
        // materials array is returned, so the rendering is unchanged.
        private static Mesh BuildSubsetMesh(Mesh source, List<int> tris,
            List<int> triVerts, List<int> triSub, Vector3[] verts,
            Vector3 offset, int subCount, bool keepAllSubmeshes,
            Material[] sourceMats, out Material[] outMats)
        {
            outMats = null;
            Dictionary<int, int> remap = new Dictionary<int, int>();
            foreach (int t in tris)
            {
                for (int k = 0; k < 3; k++)
                {
                    int old = triVerts[t * 3 + k];
                    if (!remap.ContainsKey(old))
                    {
                        remap[old] = remap.Count;
                    }
                }
            }
            int newVertCount = remap.Count;
            if (newVertCount == 0)
            {
                return null;
            }
            Vector3[] newVerts = new Vector3[newVertCount];
            Vector3[] srcNormals = source.normals;
            Vector2[] srcUv = source.uv;
            Vector4[] srcTangents = source.tangents;
            Vector3[] newNormals = srcNormals != null && srcNormals.Length == verts.Length
                ? new Vector3[newVertCount] : null;
            Vector2[] newUv = srcUv != null && srcUv.Length == verts.Length
                ? new Vector2[newVertCount] : null;
            Vector4[] newTangents = srcTangents != null && srcTangents.Length == verts.Length
                ? new Vector4[newVertCount] : null;
            foreach (KeyValuePair<int, int> kv in remap)
            {
                int old = kv.Key;
                int nw = kv.Value;
                newVerts[nw] = verts[old] + offset;
                if (newNormals != null)
                {
                    newNormals[nw] = srcNormals[old];
                }
                if (newUv != null)
                {
                    newUv[nw] = srcUv[old];
                }
                if (newTangents != null)
                {
                    newTangents[nw] = srcTangents[old];
                }
            }

            // Group the new triangles by submesh, in source order.
            Dictionary<int, List<int>> bySub = new Dictionary<int, List<int>>();
            foreach (int t in tris)
            {
                int sub = triSub[t];
                if (!bySub.TryGetValue(sub, out List<int> list))
                {
                    list = new List<int>();
                    bySub[sub] = list;
                }
                list.Add(remap[triVerts[t * 3]]);
                list.Add(remap[triVerts[t * 3 + 1]]);
                list.Add(remap[triVerts[t * 3 + 2]]);
            }

            List<int> subOrder = new List<int>();
            if (keepAllSubmeshes)
            {
                for (int s = 0; s < subCount; s++)
                {
                    subOrder.Add(s);
                }
            }
            else
            {
                foreach (int s in bySub.Keys)
                {
                    subOrder.Add(s);
                }
                subOrder.Sort();
            }

            Mesh mesh = new Mesh();
            if (newVertCount > 65535)
            {
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }
            mesh.vertices = newVerts;
            if (newNormals != null)
            {
                mesh.normals = newNormals;
            }
            if (newUv != null)
            {
                mesh.uv = newUv;
            }
            if (newTangents != null)
            {
                mesh.tangents = newTangents;
            }
            mesh.subMeshCount = subOrder.Count;
            List<Material> mats = new List<Material>();
            for (int i = 0; i < subOrder.Count; i++)
            {
                int sub = subOrder[i];
                if (bySub.TryGetValue(sub, out List<int> list) && list.Count > 0)
                {
                    mesh.SetTriangles(list.ToArray(), i);
                }
                else
                {
                    mesh.SetTriangles(new int[0], i);
                }
                Material mat = null;
                if (sourceMats != null && sub < sourceMats.Length)
                {
                    mat = sourceMats[sub];
                }
                mats.Add(mat);
            }
            mesh.RecalculateBounds();
            if (newNormals == null)
            {
                mesh.RecalculateNormals();
            }
            outMats = keepAllSubmeshes
                ? (sourceMats != null ? sourceMats : mats.ToArray())
                : mats.ToArray();
            return mesh;
        }
    }
}
