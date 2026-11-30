using System;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// AEM mesh importer (Groundfire mod system, 2026-11-28).
    /// C# port of the Model Converter v4.4.20 AEM reader (parseAEMRaw,
    /// converter_extraction.md §1). Mesh only — an AEM carries geometry
    /// and nothing else: no material names, no group names, no texture
    /// reference. All sections are merged into one Unity Mesh.
    ///
    /// Format (all multi-byte values little-endian):
    ///   0..8   magic "V4AEMesh\0" or "V5AEMesh\0" (9 bytes)
    ///   9      flags: UV 0x02, normal 0x04, aux 0x08 (bits 0x01/0x10
    ///          are never tested by the converter — ignored here too)
    ///   10     section count (writer only — never read)
    ///   11     reserved 0
    ///   12..   sections. Each section: 12-byte pivot (skipped, never
    ///          read), u16 index count ic (non-zero, % 3 == 0), ic u16
    ///          indices, u16 vertex count vc (non-zero), then vertex
    ///          data as separate per-attribute blocks in order:
    ///          positions (vc*3 f32), UVs if hasUv (vc*2 f32),
    ///          normals if hasNrm (vc*3 f32), aux if hasAux (vc*4 f32,
    ///          skipped unread). A 56-byte writer-only trailer follows
    ///          the vertex data and is never read.
    ///
    /// First section is at fixed offsets; later sections are found by
    /// the converter's heuristic scan (findSec, §1.4): a section is
    /// recognised only if it looks like a triangle soup (vc == ic,
    /// indices exactly 0,1,2,...,V-1, vertex-count sentinel == V).
    /// Indexed stock sections (vc != ic) are NOT found by that scan —
    /// this is a property of the converter's reader, reproduced here
    /// verbatim, not a game-format guarantee.
    ///
    /// V5 files are flipped 180° about Y on load (negate X and Z of
    /// positions and normals; UVs and index order unchanged) so what
    /// you see matches what the game shows. V4 is NOT flipped.
    ///
    /// UV convention: AEM UVs are v = 0 at the bottom, same as Unity —
    /// used as read, no flip. (The converter flips to glTF convention
    /// internally; Unity does not need that.)
    ///
    /// GLB/glTF is OUT of scope: Unity 6 has no built-in glTF import.
    /// </summary>
    public static class AemImporter
    {
        private class Section
        {
            public Vector3[] positions;
            public Vector2[] uvs;
            public Vector3[] normals;
            public ushort[] indices;
            public int end;
        }

        /// <summary>
        /// Loads an AEM mesh. Throws ArgumentException on a bad magic,
        /// too-small file, non-triangular index count, empty section or
        /// truncated data — the converter throws on these too, so a
        /// partial mesh is never returned.
        /// </summary>
        public static Mesh LoadAem(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 26)
            {
                throw new ArgumentException("File too small for an AEM mesh (under 26 bytes).");
            }
            string magic = ReadMagic(bytes, 0, 9);
            bool isV5;
            if (magic == "V5AEMesh\0")
            {
                isV5 = true;
            }
            else if (magic == "V4AEMesh\0")
            {
                isV5 = false;
            }
            else
            {
                throw new ArgumentException("Not an AEM mesh (bad magic).");
            }

            byte flags = bytes[9];
            bool hasUv = (flags & 0x02) != 0;
            bool hasNrm = (flags & 0x04) != 0;
            bool hasAux = (flags & 0x08) != 0;
            int perVert = 12 + (hasUv ? 8 : 0) + (hasNrm ? 12 : 0) + (hasAux ? 16 : 0);

            int ic0 = ReadU16(bytes, 24);
            if (ic0 == 0 || ic0 % 3 != 0)
            {
                throw new ArgumentException("AEM index count is not a whole number of triangles.");
            }
            int vc0 = ReadU16(bytes, 26 + ic0 * 2);
            if (vc0 == 0)
            {
                throw new ArgumentException("AEM first section is empty.");
            }
            List<Section> sections = new List<Section>();
            sections.Add(ReadSection(bytes, 26, ic0, vc0, hasUv, hasNrm, hasAux, perVert));
            int scan = sections[0].end;

            while (true)
            {
                int s = FindSection(bytes, scan);
                if (s < 0)
                {
                    break;
                }
                int v = ReadU16(bytes, s);
                sections.Add(ReadSection(bytes, s + 2, v, v, hasUv, hasNrm, hasAux, perVert));
                scan = sections[sections.Count - 1].end;
            }
            if (bytes.Length - scan > 56)
            {
                // More than one section trailer's worth of bytes is
                // unaccounted for: a final 56-byte writer trailer is
                // normal and is NOT warned about.
                Debug.LogWarning("[AemImporter] " + (bytes.Length - scan)
                    + " trailing bytes after the last recognised section (indexed stock sections are not found by the soup scan).");
            }

            if (isV5)
            {
                foreach (Section section in sections)
                {
                    for (int i = 0; i < section.positions.Length; i++)
                    {
                        Vector3 p = section.positions[i];
                        section.positions[i] = new Vector3(-p.x, p.y, -p.z);
                    }
                    for (int i = 0; i < section.normals.Length; i++)
                    {
                        Vector3 n = section.normals[i];
                        section.normals[i] = new Vector3(-n.x, n.y, -n.z);
                    }
                }
            }

            // Merge all sections into one mesh.
            int totalVerts = 0;
            int totalTris = 0;
            foreach (Section section in sections)
            {
                totalVerts += section.positions.Length;
                totalTris += section.indices.Length;
            }
            Vector3[] positions = new Vector3[totalVerts];
            Vector2[] uvs = new Vector2[totalVerts];
            Vector3[] normals = new Vector3[totalVerts];
            int[] triangles = new int[totalTris];
            int vBase = 0;
            int tBase = 0;
            foreach (Section section in sections)
            {
                Array.Copy(section.positions, 0, positions, vBase, section.positions.Length);
                Array.Copy(section.uvs, 0, uvs, vBase, section.uvs.Length);
                Array.Copy(section.normals, 0, normals, vBase, section.normals.Length);
                for (int i = 0; i < section.indices.Length; i++)
                {
                    triangles[tBase + i] = vBase + section.indices[i];
                }
                vBase += section.positions.Length;
                tBase += section.indices.Length;
            }

            Mesh mesh = new Mesh();
            mesh.name = "AemMesh";
            if (totalVerts > 65535)
            {
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }
            mesh.SetVertices(new List<Vector3>(positions));
            mesh.SetUVs(0, new List<Vector2>(uvs));
            mesh.SetNormals(new List<Vector3>(normals));
            mesh.SetTriangles(new List<int>(triangles), 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Section ReadSection(byte[] bytes, int idxOff, int ic, int vc,
            bool hasUv, bool hasNrm, bool hasAux, int perVert)
        {
            int vOff = idxOff + ic * 2 + 2;
            if (bytes.Length < vOff + vc * perVert)
            {
                throw new ArgumentException("AEM section data is truncated.");
            }
            Section section = new Section();
            section.indices = new ushort[ic];
            for (int i = 0; i < ic; i++)
            {
                section.indices[i] = ReadU16(bytes, idxOff + i * 2);
            }
            section.positions = new Vector3[vc];
            section.uvs = new Vector2[vc];
            section.normals = new Vector3[vc];
            int f = 0;
            for (int v = 0; v < vc; v++)
            {
                section.positions[v] = new Vector3(
                    ReadF32(bytes, vOff + (f++) * 4),
                    ReadF32(bytes, vOff + (f++) * 4),
                    ReadF32(bytes, vOff + (f++) * 4));
            }
            if (hasUv)
            {
                for (int v = 0; v < vc; v++)
                {
                    section.uvs[v] = new Vector2(
                        ReadF32(bytes, vOff + (f++) * 4),
                        ReadF32(bytes, vOff + (f++) * 4));
                }
            }
            if (hasNrm)
            {
                for (int v = 0; v < vc; v++)
                {
                    section.normals[v] = new Vector3(
                        ReadF32(bytes, vOff + (f++) * 4),
                        ReadF32(bytes, vOff + (f++) * 4),
                        ReadF32(bytes, vOff + (f++) * 4));
                }
            }
            if (hasAux)
            {
                f += vc * 4;
            }
            section.end = vOff + vc * perVert;
            return section;
        }

        /// <summary>
        /// The converter's findSec heuristic, verbatim: 2-byte steps,
        /// soup-style sections only (vc == ic, sequential indices,
        /// vertex-count sentinel == V). The V*32 bound assumes a full
        /// UV+normal vertex; see converter_extraction.md §1.4.
        /// </summary>
        private static int FindSection(byte[] bytes, int from)
        {
            for (int s = from; s + 2 <= bytes.Length; s += 2)
            {
                int v = ReadU16(bytes, s);
                if (v == 0 || v % 3 != 0)
                {
                    continue;
                }
                int io = s + 2;
                int vo = io + (v + 1) * 2;
                if (vo + v * 32 > bytes.Length)
                {
                    continue;
                }
                if (ReadU16(bytes, io) != 0 || ReadU16(bytes, io + 2) != 1)
                {
                    continue;
                }
                bool sequential = true;
                int checkUpTo = Math.Min(7, v);
                for (int i = 2; i <= checkUpTo; i++)
                {
                    if (ReadU16(bytes, io + i * 2) != i)
                    {
                        sequential = false;
                        break;
                    }
                }
                if (!sequential)
                {
                    continue;
                }
                if (ReadU16(bytes, io + v * 2) != v)
                {
                    continue;
                }
                return s;
            }
            return -1;
        }

        private static string ReadMagic(byte[] bytes, int offset, int length)
        {
            char[] chars = new char[length];
            for (int i = 0; i < length; i++)
            {
                chars[i] = (char)bytes[offset + i];
            }
            return new string(chars);
        }

        private static ushort ReadU16(byte[] bytes, int offset)
        {
            return (ushort)(bytes[offset] | (bytes[offset + 1] << 8));
        }

        private static float ReadF32(byte[] bytes, int offset)
        {
            return BitConverter.ToSingle(bytes, offset);
        }
    }
}
