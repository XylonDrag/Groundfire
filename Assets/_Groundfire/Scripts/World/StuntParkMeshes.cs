// 2026-12-07 (build #221, Jesse — all-new driving and flying
// stunts for the Terran stunt area): procedural mesh builders
// for the stunt park. Every stunt is real geometry with a
// matching analytic surface (StuntArea.cs) — a mesh you cannot
// traverse is decoration, not a stunt, so each builder's output
// matches the surface StuntArea registers for the same stunt.
//
// Materials are plain URP Lit colours (asphalt dark grey roads
// with bright accents) — no textures, no downloads, so no new
// credits entries are needed. Colours are cached per (name)
// in a static dictionary; the meshes are built once at
// StuntArea build time.
//
// Builders:
//   SweepVerticalLoop — a road swept around a vertical circle
//     (loop-the-loop, half-loop).
//   SweepHorizontalArc — a road swept along a horizontal arc
//     (banked turn, helix), with banking and climb.
//   ExtrudeProfile — a 2D profile extruded across a width
//     (jump ramps, half-pipe walls, kicker).
//   FlatBox — a flat deck box (spiral exit deck).
//   FlatQuad — a single flat quad (arena floor).
//   Cone — a slalom cone (non-solid marker).
//   Torus — a flying ring / gap marker (same shape as
//     JumpGateSystem's torus).
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public static class StuntParkMeshes
    {
        private static readonly Dictionary<string, Material> s_materials =
            new Dictionary<string, Material>();

        public static Material GetMaterial(string name, Color color,
            float metallic = 0f, float smoothness = 0.5f)
        {
            Material mat;
            if (s_materials.TryGetValue(name, out mat) && mat != null)
            {
                return mat;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }
            mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_Metallic"))
            {
                mat.SetFloat("_Metallic", metallic);
            }
            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", smoothness);
            }
            s_materials[name] = mat;
            return mat;
        }

        // --- palette (asphalt roads, bright accents) ---
        public static readonly Color Asphalt = new Color(0.13f, 0.13f, 0.15f);
        public static readonly Color AsphaltLight = new Color(0.20f, 0.20f, 0.22f);
        public static readonly Color LoopOrange = new Color(1.00f, 0.45f, 0.05f);
        public static readonly Color LoopYellow = new Color(1.00f, 0.80f, 0.10f);
        public static readonly Color RampBlue = new Color(0.10f, 0.45f, 1.00f);
        public static readonly Color RampRed = new Color(0.90f, 0.15f, 0.10f);
        public static readonly Color PipeGreen = new Color(0.10f, 0.75f, 0.30f);
        public static readonly Color ConeOrange = new Color(1.00f, 0.40f, 0.05f);
        public static readonly Color HelixPurple = new Color(0.55f, 0.25f, 0.90f);
        public static readonly Color DeckGrey = new Color(0.35f, 0.35f, 0.38f);
        public static readonly Color FloorAsphalt = new Color(0.16f, 0.16f, 0.17f);
        public static readonly Color RingCyan = new Color(0.10f, 0.85f, 1.00f);
        public static readonly Color GapGold = new Color(1.00f, 0.80f, 0.15f);

        // --- SweepVerticalLoop ---
        // A road swept around a VERTICAL circle (local YZ plane)
        // — the loop-the-loop and the half-loop. centreX is the
        // road centreline's local X (the circle plane is x =
        // centreX); centreY/centreZ are the circle centre's
        // local Y/Z; radius is the centreline radius; width is
        // the road width (across, local X); thick is the slab
        // thickness (radial). Angle t: 0 = bottom (entry, y =
        // centreY - radius), 90 = far side, 180 = top,
        // 270 = near side, 360 = bottom again. The car drives
        // on the INNER side of the tube (facing the circle
        // centre) — the slab spans radial 0 (outer) to thick
        // (inner, the driving surface).
        public static Mesh SweepVerticalLoop(float centreX, float centreY,
            float centreZ, float radius, float width, float thick,
            float startAngle, float endAngle, int segments)
        {
            float sweep = endAngle - startAngle;
            int steps = Mathf.Max(2, segments);
            // Cross-section corners (across, radial): the slab's
            // 4 corners — (-w/2, 0), (w/2, 0), (w/2, -thick),
            // (-w/2, -thick). Radial is measured from the driving
            // surface outward (away from the circle centre): the
            // driving surface (corners 0-1) sits exactly on the
            // analytic circle (radius R, the LoopHeight circle),
            // and the slab extends outward from it — so the mesh
            // and the analytic surface agree to the centimetre.
            float[] across = new float[]
                { -width * 0.5f, width * 0.5f, width * 0.5f, -width * 0.5f };
            float[] radial = new float[] { 0f, 0f, -thick, -thick };
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            for (int i = 0; i <= steps; i++)
            {
                float t = Mathf.Deg2Rad * (startAngle + sweep * i / steps);
                float cos = Mathf.Cos(t);
                float sin = Mathf.Sin(t);
                // Centreline point; inward = (0, cos, -sin).
                for (int c = 0; c < 4; c++)
                {
                    Vector3 p = new Vector3(
                        centreX + across[c],
                        centreY - radius * cos + radial[c] * cos,
                        centreZ + radius * sin - radial[c] * sin);
                    verts.Add(p);
                }
            }
            for (int i = 0; i < steps; i++)
            {
                for (int s = 0; s < 4; s++)
                {
                    int s2 = (s + 1) % 4;
                    int a0 = i * 4 + s;
                    int a1 = i * 4 + s2;
                    int b0 = (i + 1) * 4 + s;
                    int b1 = (i + 1) * 4 + s2;
                    tris.Add(a0); tris.Add(b0); tris.Add(b1);
                    tris.Add(a0); tris.Add(b1); tris.Add(a1);
                }
            }
            Mesh mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // --- SweepHorizontalArc ---
        // A road swept along a HORIZONTAL circle arc (local XZ
        // plane) — the banked turn and the helix. centre: arc
        // centre in local (x, z); radius: centreline radius;
        // width: road width (radial, across the arc); thick:
        // slab thickness (vertical); startAngle/endAngle:
        // degrees, atan2 in (x, z), swept start -> end; yBase:
        // height of the centreline at angle 0; yPerDegree:
        // height added per degree of sweep (the helix climb);
        // bankDegrees: section tilt, outer edge higher by
        // tan(bank) * radial offset (20 deg for the banked
        // turn, ~0 for the helix). segments: subdivisions.
        public static Mesh SweepHorizontalArc(Vector2 centre, float radius,
            float width, float thick, float startAngle, float endAngle,
            float yBase, float yPerDegree, float bankDegrees, int segments)
        {
            float sweep = endAngle - startAngle;
            int steps = Mathf.Max(2, segments);
            float bank = Mathf.Tan(Mathf.Deg2Rad * bankDegrees);
            // Cross-section corners (radial, up): inner-bottom,
            // outer-bottom, outer-top, inner-top. The top surface
            // is banked: up = radial * bank.
            float[] radial = new float[]
                { -width * 0.5f, width * 0.5f, width * 0.5f, -width * 0.5f };
            float[] up = new float[] { 0f, 0f, thick, thick };
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            for (int i = 0; i <= steps; i++)
            {
                float ang = startAngle + sweep * i / steps;
                float a = Mathf.Deg2Rad * ang;
                float y = yBase + yPerDegree * (ang - startAngle);
                float cos = Mathf.Cos(a);
                float sin = Mathf.Sin(a);
                for (int c = 0; c < 4; c++)
                {
                    float r = radial[c];
                    // Top corners ride the bank; bottom corners
                    // are the slab's underside (flat).
                    float h = up[c] > 0f ? r * bank + up[c] : 0f;
                    Vector3 p = new Vector3(
                        centre.x + (radius + r) * cos,
                        y + h,
                        centre.y + (radius + r) * sin);
                    verts.Add(p);
                }
            }
            for (int i = 0; i < steps; i++)
            {
                for (int s = 0; s < 4; s++)
                {
                    int s2 = (s + 1) % 4;
                    int a0 = i * 4 + s;
                    int a1 = i * 4 + s2;
                    int b0 = (i + 1) * 4 + s;
                    int b1 = (i + 1) * 4 + s2;
                    tris.Add(a0); tris.Add(b0); tris.Add(b1);
                    tris.Add(a0); tris.Add(b1); tris.Add(a1);
                }
            }
            Mesh mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // --- ExtrudeProfile ---
        // Extrudes a 2D profile (localZ along, localY height)
        // across a width (localX -width/2 .. +width/2). The
        // profile is a list of (z, y) points, ascending. The
        // mesh is the top surface + sides + ends, so the ramp
        // reads as a solid from every angle.
        public static Mesh ExtrudeProfile(Vector2[] profile, float width)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            int n = profile.Length;
            // Top surface: two vertices per profile point (left
            // and right edge).
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(-width * 0.5f, profile[i].y, profile[i].x));
                verts.Add(new Vector3(width * 0.5f, profile[i].y, profile[i].x));
            }
            for (int i = 0; i < n - 1; i++)
            {
                int a0 = i * 2;
                int a1 = i * 2 + 1;
                int b0 = (i + 1) * 2;
                int b1 = (i + 1) * 2 + 1;
                tris.Add(a0); tris.Add(b0); tris.Add(b1);
                tris.Add(a0); tris.Add(b1); tris.Add(a1);
            }
            // Left and right sides (down to y = 0).
            int sideBase = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(-width * 0.5f, profile[i].y, profile[i].x));
                verts.Add(new Vector3(-width * 0.5f, 0f, profile[i].x));
                verts.Add(new Vector3(width * 0.5f, profile[i].y, profile[i].x));
                verts.Add(new Vector3(width * 0.5f, 0f, profile[i].x));
            }
            for (int i = 0; i < n - 1; i++)
            {
                int l0 = sideBase + i * 4;
                int l1 = sideBase + (i + 1) * 4;
                tris.Add(l0); tris.Add(l1); tris.Add(l1 + 1);
                tris.Add(l0); tris.Add(l1 + 1); tris.Add(l0 + 1);
                int r0 = sideBase + i * 4 + 2;
                int r1 = sideBase + (i + 1) * 4 + 2;
                tris.Add(r0); tris.Add(r0 + 1); tris.Add(r1 + 1);
                tris.Add(r0); tris.Add(r1 + 1); tris.Add(r1);
            }
            // End caps (start and end faces, down to y = 0).
            int capBase = verts.Count;
            verts.Add(new Vector3(-width * 0.5f, profile[0].y, profile[0].x));
            verts.Add(new Vector3(width * 0.5f, profile[0].y, profile[0].x));
            verts.Add(new Vector3(width * 0.5f, 0f, profile[0].x));
            verts.Add(new Vector3(-width * 0.5f, 0f, profile[0].x));
            tris.Add(capBase); tris.Add(capBase + 1); tris.Add(capBase + 2);
            tris.Add(capBase); tris.Add(capBase + 2); tris.Add(capBase + 3);
            int cap2 = verts.Count;
            verts.Add(new Vector3(-width * 0.5f, profile[n - 1].y, profile[n - 1].x));
            verts.Add(new Vector3(width * 0.5f, profile[n - 1].y, profile[n - 1].x));
            verts.Add(new Vector3(width * 0.5f, 0f, profile[n - 1].x));
            verts.Add(new Vector3(-width * 0.5f, 0f, profile[n - 1].x));
            tris.Add(cap2); tris.Add(cap2 + 2); tris.Add(cap2 + 1);
            tris.Add(cap2); tris.Add(cap2 + 3); tris.Add(cap2 + 2);
            Mesh mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // --- FlatBox ---
        // A flat box (deck / platform) centred at the origin,
        // size (sx, thick, sz), top at y = 0.
        public static Mesh FlatBox(float sx, float thick, float sz)
        {
            Mesh mesh = new Mesh();
            float hx = sx * 0.5f;
            float hz = sz * 0.5f;
            Vector3[] v = new Vector3[]
            {
                new Vector3(-hx, 0f, -hz), new Vector3(hx, 0f, -hz),
                new Vector3(hx, 0f, hz), new Vector3(-hx, 0f, hz),
                new Vector3(-hx, -thick, -hz), new Vector3(hx, -thick, -hz),
                new Vector3(hx, -thick, hz), new Vector3(-hx, -thick, hz),
            };
            int[] t = new int[]
            {
                0, 1, 2, 0, 2, 3,       // top
                4, 6, 5, 4, 7, 6,       // bottom
                0, 4, 5, 0, 5, 1,       // -z side
                1, 5, 6, 1, 6, 2,       // +x side
                2, 6, 7, 2, 7, 3,       // +z side
                3, 7, 4, 3, 4, 0,       // -x side
            };
            mesh.vertices = v;
            mesh.triangles = t;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // --- FlatQuad ---
        // A single flat quad (arena floor), centred at the
        // origin, size (sx, sz), facing up at y = 0.
        public static Mesh FlatQuad(float sx, float sz)
        {
            Mesh mesh = new Mesh();
            float hx = sx * 0.5f;
            float hz = sz * 0.5f;
            mesh.vertices = new Vector3[]
            {
                new Vector3(-hx, 0f, -hz), new Vector3(hx, 0f, -hz),
                new Vector3(hx, 0f, hz), new Vector3(-hx, 0f, hz),
            };
            mesh.triangles = new int[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // --- Cone ---
        // A slalom cone: radius r, height h, 12 segments,
        // centred at the origin, base at y = 0.
        public static Mesh Cone(float r, float h, int segments = 12)
        {
            Mesh mesh = new Mesh();
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            verts.Add(new Vector3(0f, h, 0f));
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Deg2Rad * 360f * i / segments;
                verts.Add(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            }
            for (int i = 0; i < segments; i++)
            {
                tris.Add(0); tris.Add(1 + i + 1); tris.Add(1 + i);
            }
            int baseCentre = verts.Count;
            verts.Add(new Vector3(0f, 0f, 0f));
            for (int i = 0; i < segments; i++)
            {
                tris.Add(baseCentre); tris.Add(1 + i); tris.Add(1 + i + 1);
            }
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // --- Torus ---
        // A torus around the local Y axis, centreline radius
        // major, tube radius minor. Same shape as
        // JumpGateSystem.BuildTorusMesh (the flying rings and
        // gap markers reuse that look). majorSegments around,
        // minorSegments around the tube.
        public static Mesh Torus(float major, float minor,
            int majorSegments = 28, int minorSegments = 10)
        {
            Mesh mesh = new Mesh();
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            for (int i = 0; i <= majorSegments; i++)
            {
                float a = Mathf.Deg2Rad * 360f * i / majorSegments;
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                for (int j = 0; j <= minorSegments; j++)
                {
                    float b = Mathf.Deg2Rad * 360f * j / minorSegments;
                    float cb = Mathf.Cos(b);
                    float sb = Mathf.Sin(b);
                    float r = major + minor * cb;
                    verts.Add(new Vector3(r * ca, minor * sb, r * sa));
                }
            }
            int ring = minorSegments + 1;
            for (int i = 0; i < majorSegments; i++)
            {
                for (int j = 0; j < minorSegments; j++)
                {
                    int a0 = i * ring + j;
                    int a1 = i * ring + j + 1;
                    int b0 = (i + 1) * ring + j;
                    int b1 = (i + 1) * ring + j + 1;
                    tris.Add(a0); tris.Add(b0); tris.Add(b1);
                    tris.Add(a0); tris.Add(b1); tris.Add(a1);
                }
            }
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
