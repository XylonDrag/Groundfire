using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Result of a GLB load: the combined mesh plus the first
    /// material's base colour (embedded texture and/or factor), so
    /// ModManager can use them when the mod folder has no diffuse
    /// texture of its own.
    /// </summary>
    public class GlbLoadResult
    {
        public Mesh Mesh;
        public Texture2D BaseColorTexture;
        public Color BaseColorFactor = Color.white;
        public bool HasBaseColorFactor;
    }

    /// <summary>
    /// One material resolved from a glTF material: base colour (factor
    /// and/or texture), normal map, emissive, and the URP Lit scalars.
    /// Covers both the core pbrMetallicRoughness workflow and the
    /// KHR_materials_pbrSpecularGlossiness extension (Sketchfab
    /// exports carry ALL colour data in the extension — their
    /// pbrMetallicRoughness is empty, so a loader that ignores the
    /// extension ships those models grey).
    /// </summary>
    public class GlbMaterial
    {
        public string Name;
        public Color BaseColor = Color.white;
        public Texture2D BaseMap;
        public Texture2D NormalMap;
        public float NormalScale = 1f;
        public Color Emissive = Color.black;
        public Texture2D EmissiveMap;
        public float Metallic;
        public float Smoothness = 0.5f;
        public bool Transparent;
        public float Alpha = 1f;
        public bool DoubleSided;
    }

    /// <summary>
    /// One mesh primitive with its own material — the multi-material
    /// load keeps parts separate (a hangar's Walls, Floor, Lights and
    /// Window must NOT be merged into one mesh with one material).
    /// </summary>
    public class GlbPart
    {
        public string Name;
        public Mesh Mesh;
        public GlbMaterial Material;
    }

    /// <summary>
    /// Runtime GLB (glTF 2.0 binary) loader (Groundfire mod system,
    /// 2026-11-29). Parses a .glb at runtime — Unity 6 has no
    /// built-in glTF import, and this project takes no new package
    /// dependencies, so the parser is self-contained (including a
    /// minimal JSON parser for the glTF JSON chunk).
    ///
    /// Supported (the common Blender-export case):
    ///   - GLB container: 12-byte header, JSON chunk + BIN chunk.
    ///   - Default scene, node hierarchies with matrix or TRS
    ///     transforms (translation / rotation / scale).
    ///   - Mesh primitives with POSITION / NORMAL / TEXCOORD_0
    ///     attributes, indexed (uint16 / uint32 / uint8) or
    ///     non-indexed triangle soup; triangle mode only (mode 4,
    ///     the default). Multiple meshes / primitives are merged
    ///     into ONE Unity Mesh, single material — mod vehicles get
    ///     one material (see RuntimeObjLoader's convention).
    ///   - First primitive's material: pbrMetallicRoughness
    ///     baseColorFactor and baseColorTexture. The texture may be
    ///     embedded (image.bufferView), a data: URI, or an external
    ///     file next to the .glb.
    ///   - GLB units are metres (scale 1, like .obj); the mesh is
    ///     NOT re-scaled here — ModManager's def.Scale applies at
    ///     the Body transform like .aem.
    ///
    /// Coordinate conversion (glTF is right-handed, Unity is
    /// left-handed): positions/normals get z negated, triangle
    /// winding is reversed, UV v is flipped (1 - v) — so a model
    /// whose nose points -Z in glTF space points +Z in Unity space,
    /// matching the mod convention (nose +Z, up +Y); a +Z-nose glTF
    /// model lands nose-backwards. (2026-11-29: this comment
    /// previously claimed a +Z nose maps to +Z — it does not, the
    /// code negates Z — and that misreading shipped the Forever
    /// Batwing flying backwards.)
    ///
    /// NOT supported (skipped with a warning, never a crash):
    /// sparse accessors, skins / morph targets / animations,
    /// primitive modes other than triangles, KHR extensions OTHER
    /// than KHR_materials_pbrSpecularGlossiness (see LoadGlbParts),
    /// multi-material meshes in the single-mesh path (first material
    /// wins — use LoadGlbParts when parts must keep their own
    /// materials), buffers other than the embedded BIN chunk
    /// (buffer 0).
    ///
    /// Multi-material load (LoadGlbParts, 2026-11-29, garage hangar):
    /// returns one GlbPart per triangle primitive, each with its own
    /// GlbMaterial resolved from pbrMetallicRoughness OR
    /// KHR_materials_pbrSpecularGlossiness (diffuseFactor /
    /// diffuseTexture / specularFactor / glossinessFactor) plus the
    /// top-level emissiveFactor / emissiveTexture / normalTexture /
    /// alphaMode / doubleSided. Spec-gloss has no metallic channel,
    /// so metallic is approximated: a dark diffuse with a bright
    /// specular reads as metal (Chrome, Floor); a bright diffuse
    /// with a bright specular reads as painted dielectric (Walls).
    /// Nodes whose name is in skipNodeNames are skipped with their
    /// whole subtree (the hangar's giant Background backdrop plane).
    ///
    /// A file with no usable triangles returns null. Every failure
    /// path logs a warning and returns null — callers must
    /// null-check (ModManager.LoadModMesh does).
    /// </summary>
    public static class RuntimeGlbLoader
    {
        private const uint GlbMagic = 0x46546C67; // "glTF"
        private const uint GlbVersion = 2;
        private const uint ChunkJson = 0x4E4F534A; // "JSON"
        private const uint ChunkBin = 0x004E4942; // "BIN\0"

        private const int CompByte = 5120;
        private const int CompUByte = 5121;
        private const int CompShort = 5122;
        private const int CompUShort = 5123;
        private const int CompUInt = 5125;
        private const int CompFloat = 5126;

        /// <summary>
        /// Loads a GLB from raw bytes. <paramref name="folder"/> is
        /// the directory the .glb lives in, used to resolve external
        /// image URIs. Returns null (and logs) on any failure.
        /// </summary>
        public static GlbLoadResult LoadGlb(byte[] bytes, string folder)
        {
            if (bytes == null || bytes.Length < 20)
            {
                Debug.LogWarning("[RuntimeGlbLoader] File too small to be a GLB.");
                return null;
            }
            try
            {
                return LoadGlbInner(bytes, folder);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RuntimeGlbLoader] GLB parse failed: " + e.Message);
                return null;
            }
        }

        private static GlbLoadResult LoadGlbInner(byte[] bytes, string folder)
        {
            uint magic = BitConverter.ToUInt32(bytes, 0);
            if (magic != GlbMagic)
            {
                Debug.LogWarning("[RuntimeGlbLoader] Not a GLB file (bad magic).");
                return null;
            }
            uint version = BitConverter.ToUInt32(bytes, 4);
            if (version != GlbVersion)
            {
                Debug.LogWarning("[RuntimeGlbLoader] Unsupported glTF version " + version + " (need 2).");
                return null;
            }
            uint totalLength = BitConverter.ToUInt32(bytes, 8);
            if (totalLength > bytes.Length)
            {
                Debug.LogWarning("[RuntimeGlbLoader] GLB length header exceeds file size.");
                return null;
            }

            string jsonText;
            byte[] bin;
            if (!TryParseChunks(bytes, out jsonText, out bin))
            {
                Debug.LogWarning("[RuntimeGlbLoader] GLB has no JSON chunk.");
                return null;
            }

            object rootObj = MiniJson.Parse(jsonText);
            Dictionary<string, object> root = rootObj as Dictionary<string, object>;
            if (root == null)
            {
                Debug.LogWarning("[RuntimeGlbLoader] glTF JSON root is not an object.");
                return null;
            }
            GltfDoc doc = new GltfDoc(root, bin, folder);

            List<Vector3> outPositions = new List<Vector3>();
            List<Vector2> outUvs = new List<Vector2>();
            List<Vector3> outNormals = new List<Vector3>();
            List<int> outTriangles = new List<int>();
            bool hasAnyNormal = false;
            bool hasAnyUv = false;
            int baseColorMaterial = -1;

            int sceneIndex = doc.GetInt(root, "scene", 0);
            List<object> scenes = doc.GetArray(root, "scenes");
            List<object> nodes = doc.GetArray(root, "nodes");
            List<object> rootNodes = null;
            if (scenes != null && sceneIndex >= 0 && sceneIndex < scenes.Count)
            {
                Dictionary<string, object> scene = scenes[sceneIndex] as Dictionary<string, object>;
                if (scene != null)
                {
                    rootNodes = doc.GetArray(scene, "nodes");
                }
            }
            if (rootNodes == null)
            {
                // No scene list: treat every node without a parent as
                // a root (covers minimal hand-written GLBs).
                rootNodes = doc.FindRootNodes(nodes);
            }
            if (rootNodes == null || rootNodes.Count == 0)
            {
                Debug.LogWarning("[RuntimeGlbLoader] GLB has no scene nodes.");
                return null;
            }
            for (int i = 0; i < rootNodes.Count; i++)
            {
                int nodeIndex = MiniJson.ToInt(rootNodes[i], -1);
                if (nodeIndex >= 0)
                {
                    doc.WalkNode(nodeIndex, Matrix4x4.identity, outPositions, outUvs,
                        outNormals, outTriangles, ref hasAnyNormal, ref hasAnyUv,
                        ref baseColorMaterial);
                }
            }

            if (outTriangles.Count == 0 || outPositions.Count == 0)
            {
                Debug.LogWarning("[RuntimeGlbLoader] GLB has no usable triangles.");
                return null;
            }

            Mesh mesh = new Mesh();
            mesh.name = "RuntimeGlb";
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

            GlbLoadResult result = new GlbLoadResult();
            result.Mesh = mesh;
            if (baseColorMaterial >= 0)
            {
                doc.ReadBaseColor(baseColorMaterial, result);
            }
            return result;
        }

        // ---------- glTF document access ----------

        /// <summary>
        /// Splits a GLB into its JSON chunk text and BIN chunk bytes.
        /// Returns false when there is no JSON chunk. Shared by the
        /// single-mesh path (LoadGlbInner) and the parts path.
        /// </summary>
        private static bool TryParseChunks(byte[] bytes, out string jsonText, out byte[] bin)
        {
            jsonText = null;
            bin = null;
            int offset = 12;
            while (offset + 8 <= bytes.Length)
            {
                uint chunkLength = BitConverter.ToUInt32(bytes, offset);
                uint chunkType = BitConverter.ToUInt32(bytes, offset + 4);
                int chunkStart = offset + 8;
                if (chunkStart + chunkLength > bytes.Length)
                {
                    Debug.LogWarning("[RuntimeGlbLoader] Chunk overruns file; stopping.");
                    break;
                }
                if (chunkType == ChunkJson)
                {
                    jsonText = System.Text.Encoding.UTF8.GetString(bytes, chunkStart, (int)chunkLength);
                }
                else if (chunkType == ChunkBin)
                {
                    bin = new byte[chunkLength];
                    Buffer.BlockCopy(bytes, chunkStart, bin, 0, (int)chunkLength);
                }
                offset = chunkStart + (int)chunkLength;
            }
            if (jsonText == null)
            {
                return false;
            }
            if (bin == null)
            {
                bin = new byte[0];
            }
            return true;
        }

        /// <summary>
        /// Multi-material GLB load: one GlbPart per triangle primitive,
        /// each with its own resolved material (see the class summary
        /// for the KHR_materials_pbrSpecularGlossiness mapping).
        /// <paramref name="skipNodeNames"/> skips whole node subtrees
        /// by node name (e.g. "Background"). Never returns null — an
        /// empty list means "nothing usable" (and a warning was
        /// logged). <paramref name="folder"/> resolves external image
        /// URIs; pass null when all textures are embedded.
        /// </summary>
        public static List<GlbPart> LoadGlbParts(byte[] bytes, string folder, params string[] skipNodeNames)
        {
            List<GlbPart> parts = new List<GlbPart>();
            if (bytes == null || bytes.Length < 20)
            {
                Debug.LogWarning("[RuntimeGlbLoader] File too small to be a GLB.");
                return parts;
            }
            try
            {
                return LoadGlbPartsInner(bytes, folder, skipNodeNames);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RuntimeGlbLoader] GLB parts parse failed: " + e.Message);
                return parts;
            }
        }

        private static List<GlbPart> LoadGlbPartsInner(byte[] bytes, string folder, string[] skipNodeNames)
        {
            List<GlbPart> parts = new List<GlbPart>();
            uint magic = BitConverter.ToUInt32(bytes, 0);
            if (magic != GlbMagic)
            {
                Debug.LogWarning("[RuntimeGlbLoader] Not a GLB file (bad magic).");
                return parts;
            }
            uint version = BitConverter.ToUInt32(bytes, 4);
            if (version != GlbVersion)
            {
                Debug.LogWarning("[RuntimeGlbLoader] Unsupported glTF version " + version + " (need 2).");
                return parts;
            }
            uint totalLength = BitConverter.ToUInt32(bytes, 8);
            if (totalLength > bytes.Length)
            {
                Debug.LogWarning("[RuntimeGlbLoader] GLB length header exceeds file size.");
                return parts;
            }
            string jsonText;
            byte[] bin;
            if (!TryParseChunks(bytes, out jsonText, out bin))
            {
                Debug.LogWarning("[RuntimeGlbLoader] GLB has no JSON chunk.");
                return parts;
            }
            object rootObj = MiniJson.Parse(jsonText);
            Dictionary<string, object> root = rootObj as Dictionary<string, object>;
            if (root == null)
            {
                Debug.LogWarning("[RuntimeGlbLoader] glTF JSON root is not an object.");
                return parts;
            }
            GltfDoc doc = new GltfDoc(root, bin, folder);
            HashSet<string> skip = null;
            if (skipNodeNames != null && skipNodeNames.Length > 0)
            {
                skip = new HashSet<string>(skipNodeNames);
            }
            List<object> scenes = doc.GetArray(root, "scenes");
            List<object> nodes = doc.GetArray(root, "nodes");
            int sceneIndex = doc.GetInt(root, "scene", 0);
            List<object> rootNodes = null;
            if (scenes != null && sceneIndex >= 0 && sceneIndex < scenes.Count)
            {
                Dictionary<string, object> scene = scenes[sceneIndex] as Dictionary<string, object>;
                if (scene != null)
                {
                    rootNodes = doc.GetArray(scene, "nodes");
                }
            }
            if (rootNodes == null)
            {
                rootNodes = doc.FindRootNodes(nodes);
            }
            if (rootNodes == null || rootNodes.Count == 0)
            {
                Debug.LogWarning("[RuntimeGlbLoader] GLB has no scene nodes.");
                return parts;
            }
            for (int i = 0; i < rootNodes.Count; i++)
            {
                int nodeIndex = MiniJson.ToInt(rootNodes[i], -1);
                if (nodeIndex >= 0)
                {
                    doc.WalkNodeParts(nodeIndex, Matrix4x4.identity, parts, skip);
                }
            }
            if (parts.Count == 0)
            {
                Debug.LogWarning("[RuntimeGlbLoader] GLB has no usable triangles.");
            }
            return parts;
        }

        private class GltfDoc
        {
            private readonly Dictionary<string, object> root;
            private readonly byte[] bin;
            private readonly string folder;

            public GltfDoc(Dictionary<string, object> root, byte[] bin, string folder)
            {
                this.root = root;
                this.bin = bin;
                this.folder = folder;
            }

            public List<object> GetArray(Dictionary<string, object> obj, string key)
            {
                if (obj == null)
                {
                    return null;
                }
                object value;
                if (!obj.TryGetValue(key, out value))
                {
                    return null;
                }
                return value as List<object>;
            }

            public Dictionary<string, object> GetObject(Dictionary<string, object> obj, string key)
            {
                if (obj == null)
                {
                    return null;
                }
                object value;
                if (!obj.TryGetValue(key, out value))
                {
                    return null;
                }
                return value as Dictionary<string, object>;
            }

            public int GetInt(Dictionary<string, object> obj, string key, int defaultValue)
            {
                if (obj == null)
                {
                    return defaultValue;
                }
                object value;
                if (!obj.TryGetValue(key, out value))
                {
                    return defaultValue;
                }
                return MiniJson.ToInt(value, defaultValue);
            }

            public List<object> FindRootNodes(List<object> nodes)
            {
                if (nodes == null)
                {
                    return null;
                }
                HashSet<int> hasParent = new HashSet<int>();
                for (int i = 0; i < nodes.Count; i++)
                {
                    Dictionary<string, object> node = nodes[i] as Dictionary<string, object>;
                    if (node == null)
                    {
                        continue;
                    }
                    List<object> children = GetArray(node, "children");
                    if (children == null)
                    {
                        continue;
                    }
                    for (int c = 0; c < children.Count; c++)
                    {
                        int child = MiniJson.ToInt(children[c], -1);
                        if (child >= 0)
                        {
                            hasParent.Add(child);
                        }
                    }
                }
                List<object> roots = new List<object>();
                for (int i = 0; i < nodes.Count; i++)
                {
                    if (!hasParent.Contains(i))
                    {
                        roots.Add((double)i);
                    }
                }
                return roots;
            }

            public void WalkNode(int nodeIndex, Matrix4x4 parentMatrix,
                List<Vector3> outPositions, List<Vector2> outUvs,
                List<Vector3> outNormals, List<int> outTriangles,
                ref bool hasAnyNormal, ref bool hasAnyUv,
                ref int baseColorMaterial)
            {
                List<object> nodes = GetArray(root, "nodes");
                if (nodes == null || nodeIndex < 0 || nodeIndex >= nodes.Count)
                {
                    return;
                }
                Dictionary<string, object> node = nodes[nodeIndex] as Dictionary<string, object>;
                if (node == null)
                {
                    return;
                }
                Matrix4x4 local = NodeLocalMatrix(node);
                Matrix4x4 world = parentMatrix * local;

                int meshIndex = GetInt(node, "mesh", -1);
                if (meshIndex >= 0)
                {
                    ReadMesh(meshIndex, world, outPositions, outUvs, outNormals,
                        outTriangles, ref hasAnyNormal, ref hasAnyUv, ref baseColorMaterial);
                }
                List<object> children = GetArray(node, "children");
                if (children != null)
                {
                    for (int i = 0; i < children.Count; i++)
                    {
                        int child = MiniJson.ToInt(children[i], -1);
                        if (child >= 0)
                        {
                            WalkNode(child, world, outPositions, outUvs, outNormals,
                                outTriangles, ref hasAnyNormal, ref hasAnyUv, ref baseColorMaterial);
                        }
                    }
                }
            }

            private Matrix4x4 NodeLocalMatrix(Dictionary<string, object> node)
            {
                List<object> matrix = GetArray(node, "matrix");
                if (matrix != null && matrix.Count >= 16)
                {
                    // glTF matrices are column-major, same layout as
                    // Unity's Matrix4x4 column vectors.
                    Vector4 c0 = new Vector4(MiniJson.ToFloat(matrix[0]), MiniJson.ToFloat(matrix[1]),
                        MiniJson.ToFloat(matrix[2]), MiniJson.ToFloat(matrix[3]));
                    Vector4 c1 = new Vector4(MiniJson.ToFloat(matrix[4]), MiniJson.ToFloat(matrix[5]),
                        MiniJson.ToFloat(matrix[6]), MiniJson.ToFloat(matrix[7]));
                    Vector4 c2 = new Vector4(MiniJson.ToFloat(matrix[8]), MiniJson.ToFloat(matrix[9]),
                        MiniJson.ToFloat(matrix[10]), MiniJson.ToFloat(matrix[11]));
                    Vector4 c3 = new Vector4(MiniJson.ToFloat(matrix[12]), MiniJson.ToFloat(matrix[13]),
                        MiniJson.ToFloat(matrix[14]), MiniJson.ToFloat(matrix[15]));
                    return new Matrix4x4(c0, c1, c2, c3);
                }
                Vector3 translation = Vector3.zero;
                Quaternion rotation = Quaternion.identity;
                Vector3 scale = Vector3.one;
                List<object> t = GetArray(node, "translation");
                if (t != null && t.Count >= 3)
                {
                    translation = new Vector3(MiniJson.ToFloat(t[0]), MiniJson.ToFloat(t[1]), MiniJson.ToFloat(t[2]));
                }
                List<object> r = GetArray(node, "rotation");
                if (r != null && r.Count >= 4)
                {
                    rotation = new Quaternion(MiniJson.ToFloat(r[0]), MiniJson.ToFloat(r[1]),
                        MiniJson.ToFloat(r[2]), MiniJson.ToFloat(r[3]));
                }
                List<object> s = GetArray(node, "scale");
                if (s != null && s.Count >= 3)
                {
                    scale = new Vector3(MiniJson.ToFloat(s[0]), MiniJson.ToFloat(s[1]), MiniJson.ToFloat(s[2]));
                }
                return Matrix4x4.TRS(translation, rotation, scale);
            }

            private void ReadMesh(int meshIndex, Matrix4x4 world,
                List<Vector3> outPositions, List<Vector2> outUvs,
                List<Vector3> outNormals, List<int> outTriangles,
                ref bool hasAnyNormal, ref bool hasAnyUv,
                ref int baseColorMaterial)
            {
                List<object> meshes = GetArray(root, "meshes");
                if (meshes == null || meshIndex < 0 || meshIndex >= meshes.Count)
                {
                    return;
                }
                Dictionary<string, object> mesh = meshes[meshIndex] as Dictionary<string, object>;
                if (mesh == null)
                {
                    return;
                }
                List<object> primitives = GetArray(mesh, "primitives");
                if (primitives == null)
                {
                    return;
                }
                // Normal matrix: inverse-transpose of the 3x3, so
                // non-uniform node scales do not skew the normals.
                Matrix4x4 normalMatrix = world.inverse.transpose;
                for (int pi = 0; pi < primitives.Count; pi++)
                {
                    Dictionary<string, object> prim = primitives[pi] as Dictionary<string, object>;
                    if (prim == null)
                    {
                        continue;
                    }
                    int mode = GetInt(prim, "mode", 4);
                    if (mode != 4)
                    {
                        Debug.LogWarning("[RuntimeGlbLoader] Skipping non-triangle primitive (mode " + mode + ").");
                        continue;
                    }
                    Dictionary<string, object> attrs = GetObject(prim, "attributes");
                    if (attrs == null)
                    {
                        continue;
                    }
                    int posAccessor = GetInt(attrs, "POSITION", -1);
                    if (posAccessor < 0)
                    {
                        continue;
                    }
                    int normAccessor = GetInt(attrs, "NORMAL", -1);
                    int uvAccessor = GetInt(attrs, "TEXCOORD_0", -1);
                    int indexAccessor = GetInt(prim, "indices", -1);
                    int material = GetInt(prim, "material", -1);
                    if (baseColorMaterial < 0 && material >= 0)
                    {
                        baseColorMaterial = material;
                    }

                    float[] positions = ReadAccessorFloats(posAccessor, 3);
                    if (positions == null || positions.Length == 0)
                    {
                        continue;
                    }
                    int vertCount = positions.Length / 3;
                    float[] normals = normAccessor >= 0 ? ReadAccessorFloats(normAccessor, 3) : null;
                    float[] uvs = uvAccessor >= 0 ? ReadAccessorFloats(uvAccessor, 2) : null;
                    int baseIndex = outPositions.Count;
                    for (int v = 0; v < vertCount; v++)
                    {
                        Vector3 p = new Vector3(positions[v * 3], positions[v * 3 + 1], positions[v * 3 + 2]);
                        p = world.MultiplyPoint3x4(p);
                        outPositions.Add(new Vector3(p.x, p.y, -p.z));
                        if (normals != null && v * 3 + 2 < normals.Length)
                        {
                            Vector3 n = new Vector3(normals[v * 3], normals[v * 3 + 1], normals[v * 3 + 2]);
                            n = normalMatrix.MultiplyVector(n);
                            n = new Vector3(n.x, n.y, -n.z);
                            outNormals.Add(n.sqrMagnitude > 0f ? n.normalized : Vector3.up);
                            hasAnyNormal = true;
                        }
                        else
                        {
                            outNormals.Add(Vector3.up);
                        }
                        if (uvs != null && v * 2 + 1 < uvs.Length)
                        {
                            outUvs.Add(new Vector2(uvs[v * 2], 1f - uvs[v * 2 + 1]));
                            hasAnyUv = true;
                        }
                        else
                        {
                            outUvs.Add(Vector2.zero);
                        }
                    }

                    if (indexAccessor >= 0)
                    {
                        int[] indices = ReadAccessorIndices(indexAccessor);
                        if (indices == null)
                        {
                            continue;
                        }
                        // Winding is reversed by the z-flip.
                        for (int i = 0; i + 2 < indices.Length; i += 3)
                        {
                            int a = indices[i];
                            int b = indices[i + 1];
                            int c = indices[i + 2];
                            if (a < 0 || a >= vertCount || b < 0 || b >= vertCount || c < 0 || c >= vertCount)
                            {
                                continue;
                            }
                            outTriangles.Add(baseIndex + a);
                            outTriangles.Add(baseIndex + c);
                            outTriangles.Add(baseIndex + b);
                        }
                    }
                    else
                    {
                        // Non-indexed triangle soup.
                        for (int i = 0; i + 2 < vertCount; i += 3)
                        {
                            outTriangles.Add(baseIndex + i);
                            outTriangles.Add(baseIndex + i + 2);
                            outTriangles.Add(baseIndex + i + 1);
                        }
                    }
                }
            }

            /// <summary>
            /// Multi-material walk: one GlbPart per triangle primitive,
            /// with the primitive's own material. <paramref name="skip"/>
            /// holds node names whose whole subtree is skipped.
            /// </summary>
            public void WalkNodeParts(int nodeIndex, Matrix4x4 parentMatrix,
                List<GlbPart> parts, HashSet<string> skip)
            {
                List<object> nodes = GetArray(root, "nodes");
                if (nodes == null || nodeIndex < 0 || nodeIndex >= nodes.Count)
                {
                    return;
                }
                Dictionary<string, object> node = nodes[nodeIndex] as Dictionary<string, object>;
                if (node == null)
                {
                    return;
                }
                string nodeName = null;
                object nameObj;
                if (node.TryGetValue("name", out nameObj))
                {
                    nodeName = nameObj as string;
                }
                if (!string.IsNullOrEmpty(nodeName) && skip != null && skip.Contains(nodeName))
                {
                    return;
                }
                Matrix4x4 local = NodeLocalMatrix(node);
                Matrix4x4 world = parentMatrix * local;
                int meshIndex = GetInt(node, "mesh", -1);
                if (meshIndex >= 0)
                {
                    ReadMeshParts(meshIndex, world, nodeName, parts);
                }
                List<object> children = GetArray(node, "children");
                if (children != null)
                {
                    for (int i = 0; i < children.Count; i++)
                    {
                        int child = MiniJson.ToInt(children[i], -1);
                        if (child >= 0)
                        {
                            WalkNodeParts(child, world, parts, skip);
                        }
                    }
                }
            }

            private void ReadMeshParts(int meshIndex, Matrix4x4 world, string nodeName,
                List<GlbPart> parts)
            {
                List<object> meshes = GetArray(root, "meshes");
                if (meshes == null || meshIndex < 0 || meshIndex >= meshes.Count)
                {
                    return;
                }
                Dictionary<string, object> mesh = meshes[meshIndex] as Dictionary<string, object>;
                if (mesh == null)
                {
                    return;
                }
                string meshName = null;
                object meshNameObj;
                if (mesh.TryGetValue("name", out meshNameObj))
                {
                    meshName = meshNameObj as string;
                }
                List<object> primitives = GetArray(mesh, "primitives");
                if (primitives == null)
                {
                    return;
                }
                Matrix4x4 normalMatrix = world.inverse.transpose;
                for (int pi = 0; pi < primitives.Count; pi++)
                {
                    Dictionary<string, object> prim = primitives[pi] as Dictionary<string, object>;
                    if (prim == null)
                    {
                        continue;
                    }
                    int mode = GetInt(prim, "mode", 4);
                    if (mode != 4)
                    {
                        Debug.LogWarning("[RuntimeGlbLoader] Skipping non-triangle primitive (mode " + mode + ").");
                        continue;
                    }
                    Dictionary<string, object> attrs = GetObject(prim, "attributes");
                    if (attrs == null)
                    {
                        continue;
                    }
                    int posAccessor = GetInt(attrs, "POSITION", -1);
                    if (posAccessor < 0)
                    {
                        continue;
                    }
                    int normAccessor = GetInt(attrs, "NORMAL", -1);
                    int uvAccessor = GetInt(attrs, "TEXCOORD_0", -1);
                    int indexAccessor = GetInt(prim, "indices", -1);
                    int material = GetInt(prim, "material", -1);

                    float[] positions = ReadAccessorFloats(posAccessor, 3);
                    if (positions == null || positions.Length == 0)
                    {
                        continue;
                    }
                    int vertCount = positions.Length / 3;
                    float[] normals = normAccessor >= 0 ? ReadAccessorFloats(normAccessor, 3) : null;
                    float[] uvs = uvAccessor >= 0 ? ReadAccessorFloats(uvAccessor, 2) : null;

                    Vector3[] verts = new Vector3[vertCount];
                    Vector3[] norms = new Vector3[vertCount];
                    Vector2[] uv2 = new Vector2[vertCount];
                    bool hasNormal = false;
                    for (int v = 0; v < vertCount; v++)
                    {
                        Vector3 p = new Vector3(positions[v * 3], positions[v * 3 + 1], positions[v * 3 + 2]);
                        p = world.MultiplyPoint3x4(p);
                        verts[v] = new Vector3(p.x, p.y, -p.z);
                        if (normals != null && v * 3 + 2 < normals.Length)
                        {
                            Vector3 n = new Vector3(normals[v * 3], normals[v * 3 + 1], normals[v * 3 + 2]);
                            n = normalMatrix.MultiplyVector(n);
                            n = new Vector3(n.x, n.y, -n.z);
                            norms[v] = n.sqrMagnitude > 0f ? n.normalized : Vector3.up;
                            hasNormal = true;
                        }
                        else
                        {
                            norms[v] = Vector3.up;
                        }
                        if (uvs != null && v * 2 + 1 < uvs.Length)
                        {
                            uv2[v] = new Vector2(uvs[v * 2], 1f - uvs[v * 2 + 1]);
                        }
                        else
                        {
                            uv2[v] = Vector2.zero;
                        }
                    }

                    int[] tris;
                    if (indexAccessor >= 0)
                    {
                        int[] indices = ReadAccessorIndices(indexAccessor);
                        if (indices == null)
                        {
                            continue;
                        }
                        List<int> triList = new List<int>(indices.Length);
                        for (int i = 0; i + 2 < indices.Length; i += 3)
                        {
                            int a = indices[i];
                            int b = indices[i + 1];
                            int c = indices[i + 2];
                            if (a < 0 || a >= vertCount || b < 0 || b >= vertCount || c < 0 || c >= vertCount)
                            {
                                continue;
                            }
                            triList.Add(a);
                            triList.Add(c);
                            triList.Add(b);
                        }
                        tris = triList.ToArray();
                    }
                    else
                    {
                        List<int> triList = new List<int>(vertCount);
                        for (int i = 0; i + 2 < vertCount; i += 3)
                        {
                            triList.Add(i);
                            triList.Add(i + 2);
                            triList.Add(i + 1);
                        }
                        tris = triList.ToArray();
                    }
                    if (tris.Length == 0)
                    {
                        continue;
                    }

                    Mesh meshObj = new Mesh();
                    meshObj.name = !string.IsNullOrEmpty(meshName) ? meshName : "GlbPart";
                    if (vertCount > 65535)
                    {
                        meshObj.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    }
                    meshObj.SetVertices(new List<Vector3>(verts));
                    meshObj.SetUVs(0, new List<Vector2>(uv2));
                    if (hasNormal)
                    {
                        meshObj.SetNormals(new List<Vector3>(norms));
                    }
                    else
                    {
                        meshObj.RecalculateNormals();
                    }
                    meshObj.SetTriangles(tris, 0);
                    meshObj.RecalculateBounds();

                    GlbPart part = new GlbPart();
                    part.Name = !string.IsNullOrEmpty(meshName)
                        ? meshName
                        : (!string.IsNullOrEmpty(nodeName) ? nodeName : "GlbPart");
                    part.Mesh = meshObj;
                    part.Material = material >= 0 ? ReadMaterial(material) : new GlbMaterial();
                    parts.Add(part);
                }
            }

            /// <summary>
            /// Resolves one glTF material to a GlbMaterial: the core
            /// pbrMetallicRoughness workflow, or
            /// KHR_materials_pbrSpecularGlossiness when present (it
            /// wins — Sketchfab files carry their colour data there
            /// and leave pbrMetallicRoughness empty). Emissive, normal
            /// map, alphaMode and doubleSided are top-level in both.
            /// </summary>
            public GlbMaterial ReadMaterial(int materialIndex)
            {
                GlbMaterial result = new GlbMaterial();
                List<object> materials = GetArray(root, "materials");
                if (materials == null || materialIndex < 0 || materialIndex >= materials.Count)
                {
                    return result;
                }
                Dictionary<string, object> mat = materials[materialIndex] as Dictionary<string, object>;
                if (mat == null)
                {
                    return result;
                }
                object nameObj;
                if (mat.TryGetValue("name", out nameObj))
                {
                    result.Name = nameObj as string;
                }
                object alphaObj;
                if (mat.TryGetValue("alphaMode", out alphaObj) && (alphaObj as string) == "BLEND")
                {
                    result.Transparent = true;
                }
                object dsObj;
                if (mat.TryGetValue("doubleSided", out dsObj) && dsObj is bool)
                {
                    result.DoubleSided = (bool)dsObj;
                }
                List<object> emissive = GetArray(mat, "emissiveFactor");
                if (emissive != null && emissive.Count >= 3)
                {
                    result.Emissive = new Color(MiniJson.ToFloat(emissive[0]),
                        MiniJson.ToFloat(emissive[1]), MiniJson.ToFloat(emissive[2]));
                }
                Dictionary<string, object> emissiveTex = GetObject(mat, "emissiveTexture");
                if (emissiveTex != null)
                {
                    result.EmissiveMap = LoadMaterialTexture(GetInt(emissiveTex, "index", -1), "Emissive");
                }
                Dictionary<string, object> normalTex = GetObject(mat, "normalTexture");
                if (normalTex != null)
                {
                    result.NormalMap = LoadMaterialTexture(GetInt(normalTex, "index", -1), "Normal");
                    result.NormalScale = GetFloat(normalTex, "scale", 1f);
                }
                Dictionary<string, object> ext = GetObject(mat, "extensions");
                Dictionary<string, object> specGloss = ext != null
                    ? GetObject(ext, "KHR_materials_pbrSpecularGlossiness")
                    : null;
                if (specGloss != null)
                {
                    List<object> diffuse = GetArray(specGloss, "diffuseFactor");
                    if (diffuse != null && diffuse.Count >= 3)
                    {
                        result.BaseColor = new Color(MiniJson.ToFloat(diffuse[0]),
                            MiniJson.ToFloat(diffuse[1]), MiniJson.ToFloat(diffuse[2]),
                            diffuse.Count >= 4 ? MiniJson.ToFloat(diffuse[3]) : 1f);
                    }
                    Dictionary<string, object> diffuseTex = GetObject(specGloss, "diffuseTexture");
                    if (diffuseTex != null)
                    {
                        result.BaseMap = LoadMaterialTexture(GetInt(diffuseTex, "index", -1), "Diffuse");
                    }
                    List<object> specular = GetArray(specGloss, "specularFactor");
                    float specLum = 0f;
                    if (specular != null && specular.Count >= 3)
                    {
                        specLum = 0.299f * MiniJson.ToFloat(specular[0])
                            + 0.587f * MiniJson.ToFloat(specular[1])
                            + 0.114f * MiniJson.ToFloat(specular[2]);
                    }
                    result.Smoothness = GetFloat(specGloss, "glossinessFactor", 0.5f);
                    float diffuseLum = 0.299f * result.BaseColor.r
                        + 0.587f * result.BaseColor.g + 0.114f * result.BaseColor.b;
                    result.Metallic = diffuseLum < 0.9f ? specLum : 0f;
                }
                else
                {
                    Dictionary<string, object> pbr = GetObject(mat, "pbrMetallicRoughness");
                    if (pbr != null)
                    {
                        List<object> factor = GetArray(pbr, "baseColorFactor");
                        if (factor != null && factor.Count >= 3)
                        {
                            result.BaseColor = new Color(MiniJson.ToFloat(factor[0]),
                                MiniJson.ToFloat(factor[1]), MiniJson.ToFloat(factor[2]),
                                factor.Count >= 4 ? MiniJson.ToFloat(factor[3]) : 1f);
                        }
                        Dictionary<string, object> texInfo = GetObject(pbr, "baseColorTexture");
                        if (texInfo != null)
                        {
                            result.BaseMap = LoadMaterialTexture(GetInt(texInfo, "index", -1), "BaseColor");
                        }
                        result.Metallic = GetFloat(pbr, "metallicFactor", 0f);
                        result.Smoothness = 1f - GetFloat(pbr, "roughnessFactor", 0.5f);
                    }
                }
                if (result.BaseColor.a < 1f)
                {
                    result.Transparent = true;
                }
                result.Alpha = result.BaseColor.a;
                return result;
            }

            private Texture2D LoadMaterialTexture(int textureIndex, string slot)
            {
                byte[] imageBytes = ReadTextureImage(textureIndex);
                if (imageBytes == null || imageBytes.Length == 0)
                {
                    return null;
                }
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(imageBytes))
                {
                    tex.name = "Glb" + slot;
                    return tex;
                }
                UnityEngine.Object.Destroy(tex);
                Debug.LogWarning("[RuntimeGlbLoader] Embedded " + slot + " texture failed to decode.");
                return null;
            }

            public float GetFloat(Dictionary<string, object> obj, string key, float defaultValue)
            {
                if (obj == null)
                {
                    return defaultValue;
                }
                object value;
                if (!obj.TryGetValue(key, out value))
                {
                    return defaultValue;
                }
                return MiniJson.ToFloat(value);
            }

            /// <summary>
            /// Reads an accessor as floats (VEC2/VEC3/VEC4 or SCALAR).
            /// Integer component types are de-normalized when the
            /// accessor is marked normalized (TEXCOORD_0 as ubyte /
            /// ushort). Returns null when the accessor is unusable
            /// (sparse accessors are not supported).
            /// </summary>
            private float[] ReadAccessorFloats(int accessorIndex, int expectedComponents)
            {
                List<object> accessors = GetArray(root, "accessors");
                if (accessors == null || accessorIndex < 0 || accessorIndex >= accessors.Count)
                {
                    return null;
                }
                Dictionary<string, object> acc = accessors[accessorIndex] as Dictionary<string, object>;
                if (acc == null)
                {
                    return null;
                }
                if (GetObject(acc, "sparse") != null)
                {
                    Debug.LogWarning("[RuntimeGlbLoader] Sparse accessor " + accessorIndex + " not supported; skipped.");
                    return null;
                }
                int count = GetInt(acc, "count", 0);
                if (count <= 0)
                {
                    return null;
                }
                string type = null;
                object typeObj;
                if (acc.TryGetValue("type", out typeObj))
                {
                    type = typeObj as string;
                }
                int components = TypeComponentCount(type);
                if (components != expectedComponents)
                {
                    return null;
                }
                int componentType = GetInt(acc, "componentType", CompFloat);
                bool normalized = false;
                object normObj;
                if (acc.TryGetValue("normalized", out normObj) && normObj is bool)
                {
                    normalized = (bool)normObj;
                }
                byte[] data = AccessorBytes(acc);
                if (data == null)
                {
                    return null;
                }
                float[] result = new float[count * components];
                int compSize = ComponentSize(componentType);
                if (compSize <= 0)
                {
                    return null;
                }
                for (int i = 0; i < count * components; i++)
                {
                    int bytePos = i * compSize;
                    if (bytePos + compSize > data.Length)
                    {
                        return null;
                    }
                    result[i] = ReadComponent(data, bytePos, componentType, normalized);
                }
                return result;
            }

            private int[] ReadAccessorIndices(int accessorIndex)
            {
                List<object> accessors = GetArray(root, "accessors");
                if (accessors == null || accessorIndex < 0 || accessorIndex >= accessors.Count)
                {
                    return null;
                }
                Dictionary<string, object> acc = accessors[accessorIndex] as Dictionary<string, object>;
                if (acc == null)
                {
                    return null;
                }
                if (GetObject(acc, "sparse") != null)
                {
                    Debug.LogWarning("[RuntimeGlbLoader] Sparse index accessor " + accessorIndex + " not supported; skipped.");
                    return null;
                }
                int count = GetInt(acc, "count", 0);
                if (count <= 0)
                {
                    return null;
                }
                int componentType = GetInt(acc, "componentType", CompUShort);
                byte[] data = AccessorBytes(acc);
                if (data == null)
                {
                    return null;
                }
                int compSize = ComponentSize(componentType);
                if (compSize <= 0)
                {
                    return null;
                }
                int[] result = new int[count];
                for (int i = 0; i < count; i++)
                {
                    int bytePos = i * compSize;
                    if (bytePos + compSize > data.Length)
                    {
                        return null;
                    }
                    result[i] = ReadComponentInt(data, bytePos, componentType);
                }
                return result;
            }

            /// <summary>
            /// Returns the accessor's bytes, honouring bufferView
            /// byteStride (interleaved attributes). The returned array
            /// is densely packed (stride removed).
            /// </summary>
            private byte[] AccessorBytes(Dictionary<string, object> acc)
            {
                int bufferViewIndex = GetInt(acc, "bufferView", -1);
                if (bufferViewIndex < 0)
                {
                    return null;
                }
                List<object> bufferViews = GetArray(root, "bufferViews");
                if (bufferViews == null || bufferViewIndex >= bufferViews.Count)
                {
                    return null;
                }
                Dictionary<string, object> bv = bufferViews[bufferViewIndex] as Dictionary<string, object>;
                if (bv == null)
                {
                    return null;
                }
                int bufferIndex = GetInt(bv, "buffer", 0);
                if (bufferIndex != 0)
                {
                    Debug.LogWarning("[RuntimeGlbLoader] Only the embedded BIN buffer (0) is supported.");
                    return null;
                }
                int bvOffset = GetInt(bv, "byteOffset", 0);
                int bvLength = GetInt(bv, "byteLength", 0);
                int accOffset = GetInt(acc, "byteOffset", 0);
                int count = GetInt(acc, "count", 0);
                string type = null;
                object typeObj;
                if (acc.TryGetValue("type", out typeObj))
                {
                    type = typeObj as string;
                }
                int components = TypeComponentCount(type);
                int componentType = GetInt(acc, "componentType", CompFloat);
                int compSize = ComponentSize(componentType);
                if (components <= 0 || compSize <= 0 || count <= 0 || bvLength <= 0)
                {
                    return null;
                }
                int elemSize = compSize * components;
                int stride = GetInt(bv, "byteStride", 0);
                if (stride <= 0)
                {
                    stride = elemSize;
                }
                if (stride < elemSize)
                {
                    return null;
                }
                int start = bvOffset + accOffset;
                if (start < 0 || start + (count - 1) * stride + elemSize > bin.Length)
                {
                    return null;
                }
                if (stride == elemSize)
                {
                    byte[] packed = new byte[count * elemSize];
                    Buffer.BlockCopy(bin, start, packed, 0, packed.Length);
                    return packed;
                }
                byte[] deinterleaved = new byte[count * elemSize];
                for (int i = 0; i < count; i++)
                {
                    Buffer.BlockCopy(bin, start + i * stride, deinterleaved, i * elemSize, elemSize);
                }
                return deinterleaved;
            }

            private static int TypeComponentCount(string type)
            {
                if (type == "SCALAR") return 1;
                if (type == "VEC2") return 2;
                if (type == "VEC3") return 3;
                if (type == "VEC4") return 4;
                if (type == "MAT2") return 4;
                if (type == "MAT3") return 9;
                if (type == "MAT4") return 16;
                return 0;
            }

            private static int ComponentSize(int componentType)
            {
                if (componentType == CompByte || componentType == CompUByte) return 1;
                if (componentType == CompShort || componentType == CompUShort) return 2;
                if (componentType == CompUInt || componentType == CompFloat) return 4;
                return 0;
            }

            private static float ReadComponent(byte[] data, int pos, int componentType, bool normalized)
            {
                switch (componentType)
                {
                    case CompFloat:
                        return BitConverter.ToSingle(data, pos);
                    case CompByte:
                        {
                            sbyte v = (sbyte)data[pos];
                            return normalized ? Mathf.Max(v / 127f, -1f) : v;
                        }
                    case CompUByte:
                        {
                            byte v = data[pos];
                            return normalized ? v / 255f : v;
                        }
                    case CompShort:
                        {
                            short v = BitConverter.ToInt16(data, pos);
                            return normalized ? Mathf.Max(v / 32767f, -1f) : v;
                        }
                    case CompUShort:
                        {
                            ushort v = BitConverter.ToUInt16(data, pos);
                            return normalized ? v / 65535f : v;
                        }
                    case CompUInt:
                        return BitConverter.ToUInt32(data, pos);
                    default:
                        return 0f;
                }
            }

            private static int ReadComponentInt(byte[] data, int pos, int componentType)
            {
                switch (componentType)
                {
                    case CompUByte: return data[pos];
                    case CompUShort: return BitConverter.ToUInt16(data, pos);
                    case CompUInt: return (int)BitConverter.ToUInt32(data, pos);
                    default: return -1;
                }
            }

            /// <summary>
            /// Reads the first material's base colour: factor and/or
            /// embedded/external texture. The texture is loaded with
            /// Texture2D.LoadImage (PNG/JPG bytes, whatever the source).
            /// </summary>
            public void ReadBaseColor(int materialIndex, GlbLoadResult result)
            {
                List<object> materials = GetArray(root, "materials");
                if (materials == null || materialIndex < 0 || materialIndex >= materials.Count)
                {
                    return;
                }
                Dictionary<string, object> mat = materials[materialIndex] as Dictionary<string, object>;
                if (mat == null)
                {
                    return;
                }
                Dictionary<string, object> pbr = GetObject(mat, "pbrMetallicRoughness");
                if (pbr == null)
                {
                    return;
                }
                List<object> factor = GetArray(pbr, "baseColorFactor");
                if (factor != null && factor.Count >= 3)
                {
                    result.BaseColorFactor = new Color(
                        MiniJson.ToFloat(factor[0]),
                        MiniJson.ToFloat(factor[1]),
                        MiniJson.ToFloat(factor[2]),
                        factor.Count >= 4 ? MiniJson.ToFloat(factor[3]) : 1f);
                    result.HasBaseColorFactor = true;
                }
                Dictionary<string, object> texInfo = GetObject(pbr, "baseColorTexture");
                if (texInfo == null)
                {
                    return;
                }
                int textureIndex = GetInt(texInfo, "index", -1);
                if (textureIndex < 0)
                {
                    return;
                }
                byte[] imageBytes = ReadTextureImage(textureIndex);
                if (imageBytes == null || imageBytes.Length == 0)
                {
                    return;
                }
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(imageBytes))
                {
                    tex.name = "GlbBaseColor";
                    result.BaseColorTexture = tex;
                }
                else
                {
                    UnityEngine.Object.Destroy(tex);
                    Debug.LogWarning("[RuntimeGlbLoader] Embedded base-colour texture failed to decode.");
                }
            }

            private byte[] ReadTextureImage(int textureIndex)
            {
                List<object> textures = GetArray(root, "textures");
                if (textures == null || textureIndex < 0 || textureIndex >= textures.Count)
                {
                    return null;
                }
                Dictionary<string, object> tex = textures[textureIndex] as Dictionary<string, object>;
                if (tex == null)
                {
                    return null;
                }
                int imageIndex = GetInt(tex, "source", -1);
                if (imageIndex < 0)
                {
                    return null;
                }
                List<object> images = GetArray(root, "images");
                if (images == null || imageIndex >= images.Count)
                {
                    return null;
                }
                Dictionary<string, object> image = images[imageIndex] as Dictionary<string, object>;
                if (image == null)
                {
                    return null;
                }
                int bufferViewIndex = GetInt(image, "bufferView", -1);
                if (bufferViewIndex >= 0)
                {
                    List<object> bufferViews = GetArray(root, "bufferViews");
                    if (bufferViews == null || bufferViewIndex >= bufferViews.Count)
                    {
                        return null;
                    }
                    Dictionary<string, object> bv = bufferViews[bufferViewIndex] as Dictionary<string, object>;
                    if (bv == null)
                    {
                        return null;
                    }
                    int bvOffset = GetInt(bv, "byteOffset", 0);
                    int bvLength = GetInt(bv, "byteLength", 0);
                    if (bvOffset < 0 || bvLength <= 0 || bvOffset + bvLength > bin.Length)
                    {
                        return null;
                    }
                    byte[] bytes = new byte[bvLength];
                    Buffer.BlockCopy(bin, bvOffset, bytes, 0, bvLength);
                    return bytes;
                }
                object uriObj;
                if (image.TryGetValue("uri", out uriObj))
                {
                    string uri = uriObj as string;
                    if (string.IsNullOrEmpty(uri))
                    {
                        return null;
                    }
                    if (uri.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                    {
                        int comma = uri.IndexOf(',');
                        if (comma < 0)
                        {
                            return null;
                        }
                        try
                        {
                            return Convert.FromBase64String(uri.Substring(comma + 1));
                        }
                        catch (Exception)
                        {
                            return null;
                        }
                    }
                    if (uri.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                        || uri.StartsWith("/", StringComparison.Ordinal)
                        || uri.IndexOf("..", StringComparison.Ordinal) >= 0
                        || Path.IsPathRooted(uri))
                    {
                        Debug.LogWarning("[RuntimeGlbLoader] Ignoring external texture URI '" + uri + "'.");
                        return null;
                    }
                    if (string.IsNullOrEmpty(folder))
                    {
                        return null;
                    }
                    try
                    {
                        string path = Path.Combine(folder, uri);
                        if (!File.Exists(path))
                        {
                            return null;
                        }
                        return File.ReadAllBytes(path);
                    }
                    catch (Exception)
                    {
                        return null;
                    }
                }
                return null;
            }
        }

        // ---------- minimal JSON parser ----------

        /// <summary>
        /// Minimal JSON parser for the glTF JSON chunk: objects,
        /// arrays, strings (with escapes), numbers (double), true /
        /// false / null. Throws FormatException on malformed input.
        /// </summary>
        private static class MiniJson
        {
            public static object Parse(string text)
            {
                Parser p = new Parser(text);
                p.SkipWhitespace();
                object value = p.ParseValue();
                p.SkipWhitespace();
                if (!p.AtEnd())
                {
                    throw new FormatException("Trailing data after JSON value.");
                }
                return value;
            }

            public static int ToInt(object value, int defaultValue)
            {
                if (value is double)
                {
                    return (int)(double)value;
                }
                if (value is int)
                {
                    return (int)value;
                }
                if (value is long)
                {
                    return (int)(long)value;
                }
                if (value is string)
                {
                    int parsed;
                    if (int.TryParse((string)value, NumberStyles.Integer,
                            CultureInfo.InvariantCulture, out parsed))
                    {
                        return parsed;
                    }
                }
                return defaultValue;
            }

            public static float ToFloat(object value)
            {
                if (value is double)
                {
                    return (float)(double)value;
                }
                if (value is int)
                {
                    return (int)value;
                }
                if (value is float)
                {
                    return (float)value;
                }
                if (value is long)
                {
                    return (long)value;
                }
                if (value is string)
                {
                    float parsed;
                    if (float.TryParse((string)value, NumberStyles.Float,
                            CultureInfo.InvariantCulture, out parsed))
                    {
                        return parsed;
                    }
                }
                return 0f;
            }

            private class Parser
            {
                private readonly string text;
                private int pos;

                public Parser(string text)
                {
                    this.text = text ?? string.Empty;
                    this.pos = 0;
                }

                public bool AtEnd()
                {
                    return pos >= text.Length;
                }

                public void SkipWhitespace()
                {
                    while (pos < text.Length)
                    {
                        char c = text[pos];
                        if (c == ' ' || c == '\t' || c == '\n' || c == '\r')
                        {
                            pos++;
                        }
                        else
                        {
                            break;
                        }
                    }
                }

                public object ParseValue()
                {
                    SkipWhitespace();
                    if (pos >= text.Length)
                    {
                        throw new FormatException("Unexpected end of JSON.");
                    }
                    char c = text[pos];
                    if (c == '{')
                    {
                        return ParseObject();
                    }
                    if (c == '[')
                    {
                        return ParseArray();
                    }
                    if (c == '"')
                    {
                        return ParseString();
                    }
                    if (c == 't' || c == 'f')
                    {
                        return ParseBool();
                    }
                    if (c == 'n')
                    {
                        ParseNull();
                        return null;
                    }
                    return ParseNumber();
                }

                private Dictionary<string, object> ParseObject()
                {
                    Dictionary<string, object> obj = new Dictionary<string, object>();
                    pos++; // '{'
                    SkipWhitespace();
                    if (pos < text.Length && text[pos] == '}')
                    {
                        pos++;
                        return obj;
                    }
                    while (true)
                    {
                        SkipWhitespace();
                        if (pos >= text.Length || text[pos] != '"')
                        {
                            throw new FormatException("Expected object key at " + pos + ".");
                        }
                        string key = ParseString();
                        SkipWhitespace();
                        if (pos >= text.Length || text[pos] != ':')
                        {
                            throw new FormatException("Expected ':' at " + pos + ".");
                        }
                        pos++;
                        object value = ParseValue();
                        obj[key] = value;
                        SkipWhitespace();
                        if (pos >= text.Length)
                        {
                            throw new FormatException("Unterminated object.");
                        }
                        if (text[pos] == '}')
                        {
                            pos++;
                            return obj;
                        }
                        if (text[pos] != ',')
                        {
                            throw new FormatException("Expected ',' or '}' at " + pos + ".");
                        }
                        pos++;
                    }
                }

                private List<object> ParseArray()
                {
                    List<object> list = new List<object>();
                    pos++; // '['
                    SkipWhitespace();
                    if (pos < text.Length && text[pos] == ']')
                    {
                        pos++;
                        return list;
                    }
                    while (true)
                    {
                        list.Add(ParseValue());
                        SkipWhitespace();
                        if (pos >= text.Length)
                        {
                            throw new FormatException("Unterminated array.");
                        }
                        if (text[pos] == ']')
                        {
                            pos++;
                            return list;
                        }
                        if (text[pos] != ',')
                        {
                            throw new FormatException("Expected ',' or ']' at " + pos + ".");
                        }
                        pos++;
                    }
                }

                private string ParseString()
                {
                    pos++; // '"'
                    System.Text.StringBuilder sb = new System.Text.StringBuilder();
                    while (pos < text.Length)
                    {
                        char c = text[pos++];
                        if (c == '"')
                        {
                            return sb.ToString();
                        }
                        if (c == '\\')
                        {
                            if (pos >= text.Length)
                            {
                                break;
                            }
                            char e = text[pos++];
                            switch (e)
                            {
                                case '"': sb.Append('"'); break;
                                case '\\': sb.Append('\\'); break;
                                case '/': sb.Append('/'); break;
                                case 'b': sb.Append('\b'); break;
                                case 'f': sb.Append('\f'); break;
                                case 'n': sb.Append('\n'); break;
                                case 'r': sb.Append('\r'); break;
                                case 't': sb.Append('\t'); break;
                                case 'u':
                                    if (pos + 4 <= text.Length)
                                    {
                                        int code;
                                        if (int.TryParse(text.Substring(pos, 4), NumberStyles.HexNumber,
                                                CultureInfo.InvariantCulture, out code))
                                        {
                                            sb.Append((char)code);
                                            pos += 4;
                                        }
                                    }
                                    break;
                                default:
                                    sb.Append(e);
                                    break;
                            }
                        }
                        else
                        {
                            sb.Append(c);
                        }
                    }
                    throw new FormatException("Unterminated string.");
                }

                private bool ParseBool()
                {
                    if (text.Substring(pos).StartsWith("true", StringComparison.Ordinal))
                    {
                        pos += 4;
                        return true;
                    }
                    if (text.Substring(pos).StartsWith("false", StringComparison.Ordinal))
                    {
                        pos += 5;
                        return false;
                    }
                    throw new FormatException("Invalid literal at " + pos + ".");
                }

                private void ParseNull()
                {
                    if (text.Substring(pos).StartsWith("null", StringComparison.Ordinal))
                    {
                        pos += 4;
                        return;
                    }
                    throw new FormatException("Invalid literal at " + pos + ".");
                }

                private double ParseNumber()
                {
                    int start = pos;
                    while (pos < text.Length)
                    {
                        char c = text[pos];
                        if ((c >= '0' && c <= '9') || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E')
                        {
                            pos++;
                        }
                        else
                        {
                            break;
                        }
                    }
                    if (pos == start)
                    {
                        throw new FormatException("Invalid number at " + pos + ".");
                    }
                    double value;
                    if (!double.TryParse(text.Substring(start, pos - start), NumberStyles.Float,
                            CultureInfo.InvariantCulture, out value))
                    {
                        throw new FormatException("Invalid number '" + text.Substring(start, pos - start) + "'.");
                    }
                    return value;
                }
            }
        }
    }
}
