using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Runtime OBJ loader (Groundfire mod system, 2026-11-28).
    /// Parses OBJ text into a Unity Mesh at runtime — no Unity import
    /// pipeline, no prefabs. Used for mod vehicles dropped into the
    /// Groundfire/Mods folder (see ModManager).
    ///
    /// Supported: v / vt / vn / f lines, multiple objects/groups (o/g —
    /// merged into one mesh, single material), usemtl (read and ignored:
    /// mod meshes get one material built by RuntimeTextureLoader).
    /// Faces may be triangles or n-gons (fan-triangulated); negative
    /// (relative) indices are handled; face tokens may be v, v/vt,
    /// v//vn or v/vt/vn. Vertices are de-duplicated on the (v, vt, vn)
    /// triple so an indexed soup stays indexed.
    ///
    /// NOT supported: mtllib (never loaded — the .mtl is not required),
    /// free-form curves/surfaces, s (smoothing groups), l/p. A file
    /// with no usable faces returns null.
    ///
    /// Scale/offset: the caller passes the mod's scale and ground
    /// offset; they are baked into the vertex positions here (not left
    /// to the GameObject transform) so the Mesh.bounds / collider math
    /// in VehicleBuilder sees real metres.
    /// </summary>
    public static class RuntimeObjLoader
    {
        private struct VertKey : IEquatable<VertKey>
        {
            public int v;
            public int vt;
            public int vn;

            public bool Equals(VertKey other)
            {
                return v == other.v && vt == other.vt && vn == other.vn;
            }

            public override bool Equals(object obj)
            {
                return obj is VertKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = 17;
                    hash = hash * 31 + v;
                    hash = hash * 31 + vt;
                    hash = hash * 31 + vn;
                    return hash;
                }
            }
        }

        /// <summary>Loads OBJ text with unit scale and no offset.</summary>
        public static Mesh LoadObj(string text)
        {
            return LoadObj(text, 1f, Vector3.zero);
        }

        /// <summary>
        /// Loads OBJ text, baking <paramref name="scale"/> and
        /// <paramref name="offset"/> into the vertex positions.
        /// Returns null (and logs) when the text has no usable faces.
        /// </summary>
        public static Mesh LoadObj(string text, float scale, Vector3 offset)
        {
            if (string.IsNullOrEmpty(text))
            {
                Debug.LogWarning("[RuntimeObjLoader] Empty OBJ text.");
                return null;
            }
            if (scale <= 0f)
            {
                scale = 1f;
            }

            List<Vector3> positions = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<Vector3> normals = new List<Vector3>();

            List<Vector3> outPositions = new List<Vector3>();
            List<Vector2> outUvs = new List<Vector2>();
            List<Vector3> outNormals = new List<Vector3>();
            List<int> outTriangles = new List<int>();
            Dictionary<VertKey, int> vertMap = new Dictionary<VertKey, int>();
            bool hasAnyUv = false;
            bool hasAnyNormal = false;

            // Split on \n only; strip a trailing \r per line (CRLF files).
            string[] lines = text.Split('\n');
            for (int li = 0; li < lines.Length; li++)
            {
                string line = lines[li].Trim();
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }
                // Keyword is the text up to the first space/tab.
                int sp = line.IndexOfAny(new char[] { ' ', '\t' });
                string keyword = sp < 0 ? line : line.Substring(0, sp);
                string rest = sp < 0 ? string.Empty : line.Substring(sp + 1).Trim();
                if (rest.Length == 0)
                {
                    continue;
                }
                string[] parts = rest.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

                if (keyword == "v")
                {
                    if (parts.Length >= 3)
                    {
                        float x;
                        float y;
                        float z;
                        if (TryParseFloat(parts[0], out x) && TryParseFloat(parts[1], out y)
                            && TryParseFloat(parts[2], out z))
                        {
                            positions.Add(new Vector3(x, y, z));
                        }
                    }
                }
                else if (keyword == "vt")
                {
                    if (parts.Length >= 2)
                    {
                        float u;
                        float v;
                        if (TryParseFloat(parts[0], out u) && TryParseFloat(parts[1], out v))
                        {
                            // OBJ UVs are v = 0 at the bottom, same as
                            // Unity — used as read, no flip.
                            uvs.Add(new Vector2(u, v));
                        }
                    }
                }
                else if (keyword == "vn")
                {
                    if (parts.Length >= 3)
                    {
                        float x;
                        float y;
                        float z;
                        if (TryParseFloat(parts[0], out x) && TryParseFloat(parts[1], out y)
                            && TryParseFloat(parts[2], out z))
                        {
                            normals.Add(new Vector3(x, y, z));
                        }
                    }
                }
                else if (keyword == "f")
                {
                    if (parts.Length < 3)
                    {
                        continue;
                    }
                    // Fan-triangulate: (0, i, i+1) for i = 1..n-2.
                    int[] cornerIndices = new int[parts.Length];
                    bool ok = true;
                    for (int ci = 0; ci < parts.Length; ci++)
                    {
                        int vertIndex;
                        if (!TryAddCorner(parts[ci], positions, uvs, normals,
                                outPositions, outUvs, outNormals, vertMap,
                                ref hasAnyUv, ref hasAnyNormal, out vertIndex))
                        {
                            ok = false;
                            break;
                        }
                        cornerIndices[ci] = vertIndex;
                    }
                    if (!ok)
                    {
                        continue;
                    }
                    for (int ci = 1; ci + 1 < cornerIndices.Length; ci++)
                    {
                        outTriangles.Add(cornerIndices[0]);
                        outTriangles.Add(cornerIndices[ci]);
                        outTriangles.Add(cornerIndices[ci + 1]);
                    }
                }
                // o / g / usemtl / mtllib / s / l / p: intentionally ignored.
            }

            if (outTriangles.Count == 0 || outPositions.Count == 0)
            {
                Debug.LogWarning("[RuntimeObjLoader] OBJ has no usable faces.");
                return null;
            }

            // Bake scale + offset into positions.
            for (int i = 0; i < outPositions.Count; i++)
            {
                outPositions[i] = outPositions[i] * scale + offset;
            }

            Mesh mesh = new Mesh();
            mesh.name = "RuntimeObj";
            if (outPositions.Count > 65535)
            {
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }
            mesh.SetVertices(outPositions);
            mesh.SetUVs(0, outUvs);
            if (hasAnyNormal)
            {
                mesh.SetNormals(outNormals);
            }
            else
            {
                mesh.RecalculateNormals();
            }
            mesh.SetTriangles(outTriangles, 0);
            mesh.RecalculateBounds();
            if (!hasAnyNormal)
            {
                // RecalculateNormals already ran; tangents are not needed
                // (URP Lit works without them; normal maps still sample).
            }
            return mesh;
        }

        private static bool TryAddCorner(string token,
            List<Vector3> positions, List<Vector2> uvs, List<Vector3> normals,
            List<Vector3> outPositions, List<Vector2> outUvs, List<Vector3> outNormals,
            Dictionary<VertKey, int> vertMap,
            ref bool hasAnyUv, ref bool hasAnyNormal, out int vertIndex)
        {
            vertIndex = -1;
            // Token forms: v | v/vt | v//vn | v/vt/vn. Empty fields are -1.
            string[] fields = token.Split('/');
            int vRaw;
            if (fields.Length == 0 || !int.TryParse(fields[0], NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out vRaw))
            {
                return false;
            }
            // NOTE: the "absent" sentinel must NOT be -1: in OBJ, -1 is
            // a valid relative index meaning "the last element". Use
            // int.MinValue for absent so v//-1 resolves correctly.
            const int absent = int.MinValue;
            int vtRaw = absent;
            int vnRaw = absent;
            if (fields.Length > 1 && fields[1].Length > 0)
            {
                int.TryParse(fields[1], NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out vtRaw);
            }
            if (fields.Length > 2 && fields[2].Length > 0)
            {
                int.TryParse(fields[2], NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out vnRaw);
            }

            // OBJ indices are 1-based; negative values are relative to
            // the end of the list as it stands at this face.
            int v = ResolveIndex(vRaw, positions.Count);
            int vt = vtRaw == absent ? -1 : ResolveIndex(vtRaw, uvs.Count);
            int vn = vnRaw == absent ? -1 : ResolveIndex(vnRaw, normals.Count);
            if (v < 0 || v >= positions.Count)
            {
                return false;
            }
            if (vt >= uvs.Count)
            {
                vt = -1;
            }
            if (vn >= normals.Count)
            {
                vn = -1;
            }

            VertKey key = new VertKey { v = v, vt = vt, vn = vn };
            if (vertMap.TryGetValue(key, out vertIndex))
            {
                return true;
            }
            vertIndex = outPositions.Count;
            vertMap[key] = vertIndex;
            outPositions.Add(positions[v]);
            if (vt >= 0)
            {
                outUvs.Add(uvs[vt]);
                hasAnyUv = true;
            }
            else
            {
                outUvs.Add(Vector2.zero);
            }
            if (vn >= 0)
            {
                outNormals.Add(normals[vn]);
                hasAnyNormal = true;
            }
            else
            {
                outNormals.Add(Vector3.up);
            }
            return true;
        }

        /// <summary>Converts an OBJ index to 0-based, handling negatives.</summary>
        private static int ResolveIndex(int raw, int count)
        {
            if (raw > 0)
            {
                return raw - 1;
            }
            if (raw < 0)
            {
                return count + raw;
            }
            return -1;
        }

        private static bool TryParseFloat(string s, out float value)
        {
            return float.TryParse(s, NumberStyles.Float,
                CultureInfo.InvariantCulture, out value);
        }
    }
}
