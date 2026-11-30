using System;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// AEI texture importer (Groundfire mod system, 2026-11-28).
    /// C# port of the Model Converter v4.4.20 AEI reader (parseAEI +
    /// decodeETC1, converter_extraction.md §2). Texture only.
    ///
    /// Format (all multi-byte values little-endian):
    ///   0..7   magic "AEimage\0" (8 bytes)
    ///   8      format id: 3 = RGBA, 1 = RGBA UI (decoded identically),
    ///          64 = ETC1, 66 = ETC1 mipmapped; 129/194 = cubemap
    ///          (rejected — no decode exists); anything else rejected
    ///   9      u16 pixel width W (1..8192)
    ///   11     u16 pixel height H (1..8192)
    ///   13     u16 texture count numTex (>= 1)
    ///   15..   numTex * 8 bytes of texture boxes — SKIPPED, never
    ///          interpreted (the converter never reads them either;
    ///          the "(x,y,w,h)" reading is comment-only)
    ///   dataOff = 15 + numTex*8: pixel data.
    ///
    /// RGBA: W*H*4 raw bytes, R,G,B,A per pixel, row-major, row 0 =
    /// top row (PNG order). Unity Texture2D is bottom-origin, so the
    /// rows are flipped vertically on load.
    ///
    /// ETC1: u32 imgLen (all levels concatenated), then the levels;
    /// only the base level is decoded (mipmaps ignored, as in the
    /// converter). Base level is ceil(W/4)*ceil(H/4)*8 bytes. ETC1 has
    /// no alpha — decoded alpha is always 255. The decode below is the
    /// converter's decodeETC1 verbatim, including the big-endian index
    /// words and the RGB (not BGR) base-colour order.
    ///
    /// The normal-specular packing (alpha = specular, §2.7) is data,
    /// not transparency: the material is opaque, so nothing
    /// premultiplies it. (No runtime alphaIsTransparency property
    /// exists on Texture2D — that is a TextureImporter setting.)
    ///
    /// GLB/glTF is OUT of scope: Unity 6 has no built-in glTF import.
    /// </summary>
    public static class AeiImporter
    {
        // ETC1 modifier tables (§2.5), each entry [small, large].
        private static readonly int[][] Etc1Tables = new int[][]
        {
            new int[] { 2, 8 },
            new int[] { 5, 17 },
            new int[] { 9, 29 },
            new int[] { 13, 42 },
            new int[] { 18, 60 },
            new int[] { 24, 80 },
            new int[] { 33, 106 },
            new int[] { 47, 183 },
        };

        /// <summary>
        /// Decodes an AEI file into a Texture2D (RGBA32, no mipmaps).
        /// Throws ArgumentException on a bad magic, unknown format id,
        /// cubemap formats, impossible dimensions or truncated data —
        /// the converter throws on these too.
        /// </summary>
        public static Texture2D LoadAei(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 23)
            {
                throw new ArgumentException("File too small for an AEI texture (under 23 bytes).");
            }
            string magic = ReadMagic(bytes, 0, 8);
            if (magic != "AEimage\0")
            {
                throw new ArgumentException("Not an AEI texture (bad magic).");
            }
            int formatId = bytes[8];
            int formatBase;
            if (formatId == 3 || formatId == 1)
            {
                formatBase = formatId;
            }
            else if (formatId == 64)
            {
                formatBase = 64;
            }
            else if ((formatId & 2) != 0 && (formatId & 0xFD) == 64)
            {
                formatBase = 64;
            }
            else if (formatId == 129 || formatId == 194)
            {
                throw new ArgumentException("This AEI is a cubemap, not a flat texture — cubemaps are not supported.");
            }
            else
            {
                throw new ArgumentException("Unknown AEI format id " + formatId
                    + " (known: 3 = RGBA, 1 = RGBA UI, 64/66 = ETC1).");
            }

            int width = ReadU16(bytes, 9);
            int height = ReadU16(bytes, 11);
            int numTex = ReadU16(bytes, 13);
            if (width == 0 || height == 0 || width > 8192 || height > 8192)
            {
                throw new ArgumentException("AEI size is impossible (" + width + "x" + height + ").");
            }
            if (numTex < 1)
            {
                throw new ArgumentException("AEI has no texture boxes.");
            }
            int dataOff = 15 + numTex * 8;

            byte[] rgba;
            if (formatBase == 3 || formatBase == 1)
            {
                if (bytes.Length < dataOff + width * height * 4)
                {
                    throw new ArgumentException("AEI RGBA data is truncated.");
                }
                rgba = new byte[width * height * 4];
                Array.Copy(bytes, dataOff, rgba, 0, rgba.Length);
            }
            else
            {
                if (bytes.Length < dataOff + 4)
                {
                    throw new ArgumentException("AEI ETC1 data is truncated (no image length).");
                }
                int imgLen = ReadU32(bytes, dataOff);
                if (bytes.Length < dataOff + 4 + imgLen)
                {
                    throw new ArgumentException("AEI ETC1 data is truncated.");
                }
                int blocksX = (width + 3) / 4;
                int blocksY = (height + 3) / 4;
                int baseLen = blocksX * blocksY * 8;
                if (baseLen > imgLen)
                {
                    throw new ArgumentException("AEI ETC1 base level is truncated.");
                }
                byte[] etcData = new byte[baseLen];
                Array.Copy(bytes, dataOff + 4, etcData, 0, baseLen);
                rgba = DecodeEtc1(etcData, width, height);
            }

            // AEI row 0 is the TOP row; Unity textures are bottom-origin.
            FlipRowsVertical(rgba, width, height);

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.name = "AeiTexture";
            tex.LoadRawTextureData(rgba);
            tex.Apply(false, false);
            return tex;
        }

        /// <summary>
        /// ETC1 decode (converter decodeETC1, §2.5). Standard ETC1,
        /// 8 bytes per 4x4 block, blocks row-major. Output is W*H*4
        /// RGBA bytes, alpha 255, row-major, top row first.
        /// </summary>
        public static byte[] DecodeEtc1(byte[] data, int width, int height)
        {
            byte[] output = new byte[width * height * 4];
            int blocksX = (width + 3) / 4;
            int blocksY = (height + 3) / 4;
            for (int by = 0; by < blocksY; by++)
            {
                for (int bx = 0; bx < blocksX; bx++)
                {
                    int o = (by * blocksX + bx) * 8;
                    if (o + 8 > data.Length)
                    {
                        continue;
                    }
                    int b0 = data[o];
                    int b1 = data[o + 1];
                    int b2 = data[o + 2];
                    int b3 = data[o + 3];
                    int table1 = (b3 >> 5) & 7;
                    int table2 = (b3 >> 2) & 7;
                    int diff = (b3 >> 1) & 1;
                    int flip = b3 & 1;

                    // Base colours, RGB order: byte 0 = red, byte 2 = blue.
                    int[] c1 = new int[3];
                    int[] c2 = new int[3];
                    int[] baseBytes = new int[] { b0, b1, b2 };
                    if (diff == 1)
                    {
                        for (int c = 0; c < 3; c++)
                        {
                            int base1 = (baseBytes[c] >> 3) & 31;
                            int d = Signed3(baseBytes[c] & 7);
                            int base2 = Clamp(base1 + d, 0, 31);
                            c1[c] = Expand5(base1);
                            c2[c] = Expand5(base2);
                        }
                    }
                    else
                    {
                        for (int c = 0; c < 3; c++)
                        {
                            c1[c] = Expand4((baseBytes[c] >> 4) & 15);
                            c2[c] = Expand4(baseBytes[c] & 15);
                        }
                    }

                    // Index words are BIG-endian within the block.
                    int msb = (data[o + 4] << 8) | data[o + 5];
                    int lsb = (data[o + 6] << 8) | data[o + 7];
                    for (int x = 0; x < 4; x++)
                    {
                        for (int y = 0; y < 4; y++)
                        {
                            int px = bx * 4 + x;
                            int py = by * 4 + y;
                            if (px >= width || py >= height)
                            {
                                continue;
                            }
                            int pos = x * 4 + y;
                            int mi = (msb >> pos) & 1;
                            int li = (lsb >> pos) & 1;
                            bool isSub1 = flip == 0 ? x < 2 : y < 2;
                            int[] table = Etc1Tables[isSub1 ? table1 : table2];
                            int mag = li != 0 ? table[1] : table[0];
                            int mod = mi != 0 ? -mag : mag;
                            int[] baseCol = isSub1 ? c1 : c2;
                            int outOff = (py * width + px) * 4;
                            output[outOff] = (byte)Clamp(baseCol[0] + mod, 0, 255);
                            output[outOff + 1] = (byte)Clamp(baseCol[1] + mod, 0, 255);
                            output[outOff + 2] = (byte)Clamp(baseCol[2] + mod, 0, 255);
                            output[outOff + 3] = 255;
                        }
                    }
                }
            }
            return output;
        }

        private static void FlipRowsVertical(byte[] rgba, int width, int height)
        {
            int rowBytes = width * 4;
            byte[] row = new byte[rowBytes];
            for (int y = 0; y < height / 2; y++)
            {
                int top = y * rowBytes;
                int bottom = (height - 1 - y) * rowBytes;
                Array.Copy(rgba, top, row, 0, rowBytes);
                Array.Copy(rgba, bottom, rgba, top, rowBytes);
                Array.Copy(row, 0, rgba, bottom, rowBytes);
            }
        }

        private static int Signed3(int v)
        {
            return v >= 4 ? v - 8 : v;
        }

        private static int Expand5(int v)
        {
            return (v << 3) | (v >> 2);
        }

        private static int Expand4(int v)
        {
            return (v << 4) | v;
        }

        private static int Clamp(int v, int min, int max)
        {
            if (v < min)
            {
                return min;
            }
            if (v > max)
            {
                return max;
            }
            return v;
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

        private static int ReadU32(byte[] bytes, int offset)
        {
            return bytes[offset] | (bytes[offset + 1] << 8)
                | (bytes[offset + 2] << 16) | (bytes[offset + 3] << 24);
        }
    }
}
