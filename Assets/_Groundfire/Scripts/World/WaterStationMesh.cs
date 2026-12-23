// Groundfire — procedural underwater station + hangar mesh
// (build #496 / v488, Jesse: Earth water station needs a better
// mesh, not flat, plus a nice underwater hangar outside and in).
//
// Original procedural geometry drawn in code by Jewel — no
// downloaded model. One shared builder serves BOTH station
// builders so every water/deep station in every world wears the
// same improved mesh (Jesse's every-world rule):
//   * OceanBuilder.BuildWaterStation — the main (south) water
//     station of every ocean world, Earth included.
//   * OceanStations.BuildStation — the fourteen side/deep
//     stations of every ocean world.
// The habitat dome + relay mast (existing credited CC0 models)
// stay where they were; this file replaces the flat 40x40 slab,
// flat walkway and two neon strips with a pressure-hull dock:
// a square deck whose underside tapers through superellipse
// rings into a round keel hull, accent/light hull bands,
// portholes, pipe rings, stabiliser pods, side tanks, an
// enclosed pressure-tube walkway to the dome, deck dock rings /
// guide stripes / chevrons, four-sided perimeter neon and
// bollard lights.
//
// Docking contract (unchanged, deliberately):
//   * Deck top stays the full 40x40 m square at padY —
//     TryDeckHeight, DiveFloorY and the GarageZone (radius 15,
//     created by the callers) are untouched.
//   * Nothing above deck level inside the dock square except
//     flush deck markings (<= 0.1 m) and the pre-existing mast;
//     bollards sit on the deck edge line, the walkway tube
//     starts west of the pad edge. The centre is clear.
//   * No colliders — the old slab had none either; landing is
//     analytic (deck height), so collision behaviour is
//     byte-identical.
//   * Cost: 7 combined meshes per station (one per material
//     role), a few thousand triangles, no per-frame work.
//
// Interior: BuildUnderwaterHangarInterior dresses the shared
// hangar shell (HangarView) for the Underwater environment
// only — pressure viewport with fish silhouettes on the back
// wall, vault ribs, hanging work lights, oxygen tanks,
// consoles, crates, pipes and a doorway arch — all hugging
// the walls/ceiling/floor edges so the featured vehicle, the
// four parked bays and the clamped camera box stay clear.
// Materials are themed per world (WorldTheme.ThemeColor +
// NeonBlueFor/WarmWindowFor, the same recipe as the rest of
// the station), so Vossk wears green, Void pink, and so on.
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public static class WaterStationMesh
    {
        // Material roles, one combined mesh each. Child objects
        // are named "<prefix>_<role>" so ApplyInteriorTheme can
        // re-theme the once-built interior per world.
        private static readonly string[] Roles =
        {
            "Dark", "Light", "Accent", "Emissive", "Warm", "Glass", "Deep",
        };

        private static Material MaterialFor(string role, WorldId world)
        {
            switch (role)
            {
                case "Light":
                    return WorldMaterials.Get(
                        WorldTheme.ThemeColor(new Color(0.55f, 0.62f, 0.66f), world), 0.45f, 0.6f);
                case "Accent":
                    return WorldMaterials.Get(
                        WorldTheme.ThemeColor(new Color(0.05f, 0.45f, 0.55f), world), 0.35f, 0.65f);
                case "Emissive":
                    return WorldMaterials.NeonBlueFor(world);
                case "Warm":
                    return WorldMaterials.WarmWindowFor(world);
                case "Glass":
                    {
                        Color c = WorldTheme.ThemeColor(new Color(0.10f, 0.55f, 0.75f), world);
                        c.a = 0.40f;
                        return WorldMaterials.GetTransparentUnlit(c);
                    }
                case "Deep":
                    return WorldMaterials.GetEmissive(
                        WorldTheme.ThemeColor(new Color(0.02f, 0.20f, 0.38f), world));
                default: // Dark
                    return WorldMaterials.Get(
                        WorldTheme.ThemeColor(new Color(0.16f, 0.20f, 0.24f), world), 0.55f, 0.55f);
            }
        }

        private sealed class Builders
        {
            public readonly Dictionary<string, MeshBuilder> ByRole =
                new Dictionary<string, MeshBuilder>();

            public MeshBuilder this[string role]
            {
                get
                {
                    MeshBuilder b;
                    if (!ByRole.TryGetValue(role, out b))
                    {
                        b = new MeshBuilder();
                        ByRole[role] = b;
                    }
                    return b;
                }
            }

            public void Emit(Transform parent, string prefix, WorldId world,
                bool castShadows)
            {
                for (int i = 0; i < Roles.Length; i++)
                {
                    MeshBuilder b;
                    if (!ByRole.TryGetValue(Roles[i], out b) || b.IsEmpty)
                    {
                        continue;
                    }
                    GameObject go = new GameObject(prefix + "_" + Roles[i]);
                    go.transform.SetParent(parent, false);
                    MeshFilter filter = go.AddComponent<MeshFilter>();
                    filter.sharedMesh = b.ToMesh(prefix + "_" + Roles[i]);
                    MeshRenderer renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = MaterialFor(Roles[i], world);
                    if (!castShadows)
                    {
                        renderer.shadowCastingMode =
                            UnityEngine.Rendering.ShadowCastingMode.Off;
                        renderer.receiveShadows = false;
                    }
                }
            }
        }

        /// <summary>Re-themes a once-built interior (children
        /// named "*_&lt;role&gt;") for the current world.</summary>
        public static void ApplyInteriorTheme(Transform root, WorldId world)
        {
            if (root == null)
            {
                return;
            }
            MeshRenderer[] renderers =
                root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                string name = renderers[i].gameObject.name;
                for (int r = 0; r < Roles.Length; r++)
                {
                    if (name.EndsWith("_" + Roles[r]))
                    {
                        renderers[i].sharedMaterial =
                            MaterialFor(Roles[r], world);
                        break;
                    }
                }
            }
        }

        // --------------------------------------------------------------
        // Exterior: pressure-hull dock. padCentre is the deck centre,
        // deck top at padCentre.y, deck square 40x40 m (unchanged).
        // --------------------------------------------------------------
        public static void BuildExterior(Transform parent, string prefix,
            Vector3 padCentre, WorldId world)
        {
            Builders b = new Builders();
            Vector3 o = padCentre;

            // Hull: square deck tapering to a round keel.
            // (y, half-size, superellipse exponent: high = square)
            float[,] profile =
            {
                { 0.0f, 20.0f, 14f },
                { -0.7f, 20.0f, 12f },
                { -1.6f, 19.2f, 8f },
                { -3.0f, 17.6f, 5f },
                { -4.6f, 16.2f, 3.2f },
                { -6.4f, 14.6f, 2.4f },
                { -8.4f, 12.2f, 2.1f },
                { -10.4f, 9.2f, 2f },
                { -12.2f, 5.8f, 2f },
                { -13.6f, 2.2f, 2f },
                { -14.2f, 0.05f, 2f },
            };
            b["Dark"].Lathe(o, profile, 48, true);
            // Painted bands hugging the hull (slightly proud).
            b["Light"].LatheBand(o, -1.55f, 19.28f, 8f, -2.15f, 18.68f, 6.4f, 48);
            b["Accent"].LatheBand(o, -4.55f, 16.30f, 3.3f, -5.25f, 15.78f, 2.9f, 48);
            b["Accent"].LatheBand(o, -8.35f, 12.30f, 2.1f, -8.95f, 11.58f, 2.05f, 48);

            // Deck markings (flush, <= 0.1 m proud).
            b["Dark"].Annulus(o + new Vector3(0f, 0.04f, 0f),
                Vector3.right, Vector3.forward, 0f, 3.0f, 36);
            b["Emissive"].Annulus(o + new Vector3(0f, 0.06f, 0f),
                Vector3.right, Vector3.forward, 3.0f, 3.4f, 36);
            b["Emissive"].Annulus(o + new Vector3(0f, 0.05f, 0f),
                Vector3.right, Vector3.forward, 7.8f, 8.45f, 48);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                b["Accent"].Box(o + dir * 10.9f + new Vector3(0f, 0.04f, 0f),
                    new Vector3(4.4f, 0.08f, 0.55f),
                    Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
                // Dashed outer guide ring.
                b["Emissive"].AnnulusArc(o + new Vector3(0f, 0.05f, 0f),
                    12.9f, 13.25f, a + 0.10f, a + Mathf.PI / 4f - 0.10f, 8);
            }
            foreach (float sx in new float[] { -1f, 1f })
            {
                foreach (float sz in new float[] { -1f, 1f })
                {
                    b["Warm"].Box(o + new Vector3(sx * 16f, 0.04f, sz * 16f),
                        new Vector3(3.2f, 0.08f, 0.6f),
                        Quaternion.Euler(0f, sx * sz * 45f, 0f));
                }
            }
            // Perimeter neon, all four sides (was two strips).
            b["Emissive"].Box(o + new Vector3(0f, 0.18f, -19.55f),
                new Vector3(36.5f, 0.32f, 0.28f), Quaternion.identity);
            b["Emissive"].Box(o + new Vector3(0f, 0.18f, 19.55f),
                new Vector3(36.5f, 0.32f, 0.28f), Quaternion.identity);
            b["Emissive"].Box(o + new Vector3(-19.55f, 0.18f, 0f),
                new Vector3(0.28f, 0.32f, 36.5f), Quaternion.identity);
            b["Emissive"].Box(o + new Vector3(19.55f, 0.18f, 0f),
                new Vector3(0.28f, 0.32f, 36.5f), Quaternion.identity);

            // Bollard lights on the edge line (corners + midpoints).
            Vector2[] bollards =
            {
                new Vector2(-18.6f, -18.6f), new Vector2(18.6f, -18.6f),
                new Vector2(-18.6f, 18.6f), new Vector2(18.6f, 18.6f),
                new Vector2(0f, -18.6f), new Vector2(0f, 18.6f),
                new Vector2(-18.6f, 0f), new Vector2(18.6f, 0f),
            };
            for (int i = 0; i < bollards.Length; i++)
            {
                Vector3 p = o + new Vector3(bollards[i].x, 0f, bollards[i].y);
                b["Light"].Cylinder(p, p + new Vector3(0f, 0.9f, 0f),
                    0.30f, 0.24f, 10, true);
                b["Emissive"].Sphere(p + new Vector3(0f, 1.05f, 0f),
                    new Vector3(0.34f, 0.34f, 0.34f), 10, 7);
            }

            // Portholes around the upper hull, placed on the
            // superellipse surface (a plain circle would bury
            // the diagonal ones inside the hull).
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2f / 16f;
                Vector3 surf = MeshBuilder.SuperellipsePoint(o, -3.4f, 17.0f, 4.4f, a);
                Vector3 dir = new Vector3(surf.x - o.x, 0f, surf.z - o.z).normalized;
                b["Warm"].Sphere(surf + dir * 0.12f,
                    new Vector3(0.46f, 0.46f, 0.46f), 10, 7);
            }
            // Pipe rings following the hull's superellipse section.
            b["Light"].SuperellipseRing(o, -6.6f, 14.62f, 2.35f, 0.36f, 48, 8);
            b["Accent"].SuperellipseRing(o, -10.2f, 9.62f, 2.0f, 0.30f, 40, 8);

            // Diagonal struts, stabiliser pods, side tanks, keel.
            foreach (float sx in new float[] { -1f, 1f })
            {
                foreach (float sz in new float[] { -1f, 1f })
                {
                    b["Light"].Beam(
                        o + new Vector3(sx * 12.5f, -4.2f, sz * 12.5f),
                        o + new Vector3(sx * 18.2f, -1.1f, sz * 18.2f),
                        0.75f, 0.75f);
                    Vector3 pod = o + new Vector3(sx * 8.6f, -9.5f, sz * 8.6f);
                    b["Accent"].Sphere(pod, new Vector3(2.3f, 1.7f, 2.3f), 14, 9);
                    b["Emissive"].Torus(pod, Vector3.right, Vector3.forward,
                        2.35f, 0.20f, 24, 7);
                    b["Dark"].Cylinder(pod + new Vector3(0f, -1.2f, 0f),
                        pod + new Vector3(0f, -2.7f, 0f), 0.95f, 0.60f, 12, true);
                }
                // Horizontal side tank (east/west), proud of the hull.
                Vector3 tank = o + new Vector3(sx * 15.4f, -6.2f, 0f);
                b["Accent"].Cylinder(tank + new Vector3(0f, 0f, -5f),
                    tank + new Vector3(0f, 0f, 5f), 1.85f, 1.85f, 16, false);
                b["Accent"].Sphere(tank + new Vector3(0f, 0f, -5f),
                    new Vector3(1.85f, 1.85f, 1.85f), 14, 9);
                b["Accent"].Sphere(tank + new Vector3(0f, 0f, 5f),
                    new Vector3(1.85f, 1.85f, 1.85f), 14, 9);
                foreach (float tz in new float[] { -3.2f, 0f, 3.2f })
                {
                    b["Light"].Torus(tank + new Vector3(0f, 0f, tz),
                        Vector3.right, Vector3.up, 1.92f, 0.16f, 20, 7);
                }
            }
            b["Light"].Sphere(o + new Vector3(0f, -13.7f, 0f),
                new Vector3(2.7f, 1.9f, 2.7f), 16, 10);
            b["Emissive"].Sphere(o + new Vector3(0f, -15.35f, 0f),
                new Vector3(0.55f, 0.55f, 0.55f), 10, 7);
            // Sonar dish on the south hull.
            Vector3 dishBase = o + new Vector3(0f, -4.8f, 15.6f);
            b["Light"].Beam(dishBase, dishBase + new Vector3(0f, -0.4f, 1.6f),
                0.35f, 0.35f);
            b["Light"].Cylinder(dishBase + new Vector3(0f, -0.4f, 1.5f),
                dishBase + new Vector3(0f, -0.75f, 2.9f), 0.25f, 1.55f, 16, false);
            b["Emissive"].Sphere(dishBase + new Vector3(0f, -0.7f, 2.75f),
                new Vector3(0.30f, 0.30f, 0.30f), 10, 7);

            // Enclosed pressure-tube walkway to the dome (west).
            // Dome centre is padCentre + (-35, 0, 0), as before.
            Vector3 tubeA = o + new Vector3(-31.5f, 1.5f, 0f);
            Vector3 tubeB = o + new Vector3(-19.2f, 1.5f, 0f);
            b["Light"].Cylinder(tubeA, tubeB, 1.55f, 1.55f, 18, false);
            foreach (float tx in new float[] { -29f, -26f, -23f, -20.2f })
            {
                b["Accent"].Torus(o + new Vector3(tx, 1.5f, 0f),
                    Vector3.forward, Vector3.up, 1.63f, 0.17f, 22, 7);
            }
            for (int i = 0; i < 5; i++)
            {
                float tx = -29.5f + i * 2.1f;
                b["Warm"].Sphere(o + new Vector3(tx, 1.75f, 1.42f),
                    new Vector3(0.30f, 0.30f, 0.30f), 10, 7);
                b["Warm"].Sphere(o + new Vector3(tx, 1.75f, -1.42f),
                    new Vector3(0.30f, 0.30f, 0.30f), 10, 7);
            }
            foreach (float tx in new float[] { -28f, -24f })
            {
                foreach (float sz in new float[] { -1f, 1f })
                {
                    b["Dark"].Beam(o + new Vector3(tx, 0.3f, sz * 1.1f),
                        o + new Vector3(tx, -3.6f, sz * 3.2f), 0.45f, 0.45f);
                }
            }
            // Entrance arch at the pad's west edge.
            b["Accent"].Torus(o + new Vector3(-19.4f, 1.5f, 0f),
                Vector3.forward, Vector3.up, 1.95f, 0.28f, 24, 8);

            b.Emit(parent, prefix, world, true);
        }

        // --------------------------------------------------------------
        // Interior dressing for the shared hangar shell, local space:
        // floor y=0, vehicle at origin facing +Z, back wall z=+15.3,
        // doorway z=-17, vault ceiling y = 10.08 - 0.06 x^2.
        // Everything hugs walls/ceiling/floor edges: parked bays at
        // (+/-8, z 6.5 / -7) and the camera box (x +/-11, z +/-13)
        // stay clear.
        // --------------------------------------------------------------
        public static Transform BuildUnderwaterHangarInterior(Transform parent)
        {
            Builders b = new Builders();

            // Floor dock ring + guide stripes + edge glow.
            b["Emissive"].Annulus(new Vector3(0f, 0.05f, 0f),
                Vector3.right, Vector3.forward, 5.6f, 6.3f, 44);
            b["Accent"].Annulus(new Vector3(0f, 0.04f, 0f),
                Vector3.right, Vector3.forward, 6.3f, 6.6f, 44);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f + Mathf.PI / 8f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                b["Accent"].Box(dir * 8.1f + new Vector3(0f, 0.04f, 0f),
                    new Vector3(2.6f, 0.08f, 0.45f),
                    Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
            }
            foreach (float sx in new float[] { -1f, 1f })
            {
                b["Emissive"].Box(new Vector3(sx * 11.4f, 0.06f, 0f),
                    new Vector3(0.28f, 0.10f, 24f), Quaternion.identity);
            }
            b["Emissive"].Box(new Vector3(0f, 0.06f, 13.9f),
                new Vector3(22f, 0.10f, 0.28f), Quaternion.identity);

            // Back-wall pressure viewport: deep-water disc, fish
            // silhouettes + bubbles, glass, ring, mullions, rivets.
            Vector3 win = new Vector3(0f, 4.4f, 14.85f);
            b["Deep"].Annulus(win, Vector3.right, Vector3.up, 0f, 3.15f, 40);
            Vector3[] fish =
            {
                new Vector3(-1.5f, 0.7f, 0f), new Vector3(0.9f, -0.5f, 0f),
                new Vector3(1.7f, 1.1f, 0f), new Vector3(-0.6f, -1.4f, 0f),
            };
            for (int i = 0; i < fish.Length; i++)
            {
                Vector3 f = win + fish[i] + new Vector3(0f, 0f, -0.06f);
                float flip = i % 2 == 0 ? 1f : -1f;
                b["Dark"].Sphere(f, new Vector3(0.55f, 0.20f, 0.06f), 10, 6);
                b["Dark"].Box(f + new Vector3(-flip * 0.62f, 0f, 0f),
                    new Vector3(0.34f, 0.42f, 0.05f),
                    Quaternion.Euler(0f, 0f, flip * 35f));
            }
            for (int i = 0; i < 7; i++)
            {
                b["Emissive"].Sphere(win + new Vector3(
                    -2.2f + i * 0.72f, -2.0f + (i % 3) * 0.85f, -0.08f),
                    new Vector3(0.09f, 0.09f, 0.09f), 8, 6);
            }
            b["Glass"].Annulus(win + new Vector3(0f, 0f, -0.22f),
                Vector3.right, Vector3.up, 0f, 3.15f, 40);
            b["Accent"].Torus(win + new Vector3(0f, 0f, -0.18f),
                Vector3.right, Vector3.up, 3.28f, 0.30f, 40, 9);
            b["Dark"].Box(win + new Vector3(0f, 0f, -0.24f),
                new Vector3(0.22f, 6.3f, 0.16f), Quaternion.identity);
            b["Dark"].Box(win + new Vector3(0f, 0f, -0.24f),
                new Vector3(6.3f, 0.22f, 0.16f), Quaternion.identity);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                b["Emissive"].Sphere(win + new Vector3(
                    Mathf.Cos(a) * 3.28f, Mathf.Sin(a) * 3.28f, -0.48f),
                    new Vector3(0.10f, 0.10f, 0.10f), 8, 6);
            }

            // Back-wall side panels with screens, pipes, crates,
            // barrels, oxygen tanks, consoles.
            foreach (float sx in new float[] { -1f, 1f })
            {
                b["Accent"].Box(new Vector3(sx * 6.4f, 4.5f, 15.02f),
                    new Vector3(3.0f, 2.5f, 0.18f), Quaternion.identity);
                b["Emissive"].Box(new Vector3(sx * 6.4f, 4.85f, 14.90f),
                    new Vector3(2.3f, 1.15f, 0.10f), Quaternion.identity);
                b["Warm"].Box(new Vector3(sx * 6.4f, 3.75f, 14.90f),
                    new Vector3(2.3f, 0.42f, 0.10f), Quaternion.identity);
                // Oxygen tank pair in the back corners.
                foreach (float tx in new float[] { 10.0f, 10.85f })
                {
                    Vector3 tank = new Vector3(sx * tx, 0f, 13.55f);
                    b["Accent"].Cylinder(tank, tank + new Vector3(0f, 2.5f, 0f),
                        0.44f, 0.44f, 12, false);
                    b["Accent"].Sphere(tank + new Vector3(0f, 2.5f, 0f),
                        new Vector3(0.44f, 0.44f, 0.44f), 12, 8);
                    b["Light"].Torus(tank + new Vector3(0f, 1.55f, 0f),
                        Vector3.right, Vector3.forward, 0.50f, 0.08f, 16, 6);
                }
                // Console against the side wall, clear of the bays.
                Vector3 con = new Vector3(sx * 10.7f, 0f, 11.2f);
                b["Dark"].Box(con + new Vector3(0f, 0.55f, 0f),
                    new Vector3(1.5f, 1.1f, 0.85f),
                    Quaternion.Euler(0f, -sx * 18f, 0f));
                b["Emissive"].Box(con + new Vector3(-sx * 0.10f, 1.28f, -0.05f),
                    new Vector3(1.25f, 0.72f, 0.10f),
                    Quaternion.Euler(-28f, -sx * 18f, 0f));
                // Crates + barrel along the back wall.
                b["Accent"].Box(new Vector3(sx * 6.2f, 0.55f, 14.25f),
                    new Vector3(1.5f, 1.1f, 1.1f), Quaternion.Euler(0f, sx * 8f, 0f));
                b["Dark"].Box(new Vector3(sx * 6.35f, 1.55f, 14.3f),
                    new Vector3(1.1f, 0.9f, 0.95f), Quaternion.Euler(0f, -sx * 12f, 0f));
                b["Light"].Cylinder(new Vector3(sx * 8.35f, 0f, 14.35f),
                    new Vector3(sx * 8.35f, 1.25f, 14.35f), 0.42f, 0.42f, 12, true);
                // Vertical pipe + valve wheel.
                b["Light"].Cylinder(new Vector3(sx * 9.1f, 0f, 14.9f),
                    new Vector3(sx * 9.1f, 4.6f, 14.9f), 0.20f, 0.20f, 10, false);
                b["Warm"].Torus(new Vector3(sx * 9.1f, 2.1f, 14.55f),
                    Vector3.right, Vector3.up, 0.42f, 0.09f, 16, 6);
            }
            b["Light"].Cylinder(new Vector3(-4.5f, 8.35f, 14.9f),
                new Vector3(4.5f, 8.35f, 14.9f), 0.20f, 0.20f, 10, false);
            b["Light"].Cylinder(new Vector3(-9.1f, 1.0f, 14.9f),
                new Vector3(9.1f, 1.0f, 14.9f), 0.16f, 0.16f, 10, false);

            // Vault ribs + emissive trim, following the ceiling
            // parabola 0.28 m below it (camera keeps 1.0 m below).
            foreach (float rz in new float[] { -11f, -4f, 3f, 10f })
            {
                VaultArc(b["Dark"], rz, 0.30f, 0.38f);
                VaultArc(b["Emissive"], rz + 0.34f, 0.34f, 0.12f);
            }
            // Doorway pressure arch (bigger rib at the opening).
            VaultArc(b["Accent"], -16.55f, 0.18f, 0.55f);
            VaultArc(b["Emissive"], -16.20f, 0.24f, 0.16f);
            foreach (float sx in new float[] { -1f, 1f })
            {
                b["Accent"].Box(new Vector3(sx * 9.6f, 2.2f, -16.55f),
                    new Vector3(0.65f, 4.4f, 0.65f), Quaternion.identity);
                b["Emissive"].Sphere(new Vector3(sx * 9.6f, 4.65f, -16.55f),
                    new Vector3(0.30f, 0.30f, 0.30f), 10, 7);
            }

            // Hanging work lights (clear of the camera vault line).
            foreach (float sx in new float[] { -1f, 1f })
            {
                foreach (float lz in new float[] { -4f, 4f })
                {
                    float ceilY = 10.08f - 0.06f * 72.25f; // x = 8.5
                    b["Dark"].Cylinder(new Vector3(sx * 8.5f, ceilY - 0.2f, lz),
                        new Vector3(sx * 8.5f, 5.5f, lz), 0.05f, 0.05f, 6, false);
                    b["Dark"].Cylinder(new Vector3(sx * 8.5f, 5.5f, lz),
                        new Vector3(sx * 8.5f, 5.12f, lz), 0.16f, 0.58f, 12, false);
                    b["Warm"].Sphere(new Vector3(sx * 8.5f, 5.05f, lz),
                        new Vector3(0.30f, 0.30f, 0.30f), 10, 7);
                }
            }

            GameObject root = new GameObject("UnderwaterHangarInterior");
            root.transform.SetParent(parent, false);
            b.Emit(root.transform, "UWInterior", WorldId.Terran, false);
            root.SetActive(false);
            return root.transform;
        }

        private static void VaultArc(MeshBuilder b, float z,
            float dropBelowCeiling, float thickness)
        {
            Vector3 prev = VaultPoint(-9.5f, z, dropBelowCeiling);
            for (float x = -8f; x <= 9.51f; x += 1.5f)
            {
                Vector3 p = VaultPoint(Mathf.Min(x, 9.5f), z, dropBelowCeiling);
                b.Beam(prev, p, thickness, thickness);
                prev = p;
            }
        }

        private static Vector3 VaultPoint(float x, float z, float drop)
        {
            return new Vector3(x, 10.08f - 0.06f * x * x - drop, z);
        }

        // --------------------------------------------------------------
        // Small explicit mesh builder: flat/smooth primitives with
        // known winding, combined per material role. No reliance on
        // Unity primitive sizes.
        // --------------------------------------------------------------
        private sealed class MeshBuilder
        {
            private readonly List<Vector3> verts = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<int> tris = new List<int>();

            public bool IsEmpty { get { return tris.Count == 0; } }

            public Mesh ToMesh(string name)
            {
                Mesh mesh = new Mesh();
                mesh.name = name;
                if (verts.Count > 65535)
                {
                    mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                }
                mesh.SetVertices(verts);
                mesh.SetNormals(normals);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
                return mesh;
            }

            private int AddVert(Vector3 p, Vector3 n)
            {
                verts.Add(p);
                normals.Add(n.normalized);
                return verts.Count - 1;
            }

            private void Tri(int a, int b, int c)
            {
                tris.Add(a);
                tris.Add(b);
                tris.Add(c);
            }

            // Flat quad a-b-c-d (counter-clockwise seen from outside).
            private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f)
                {
                    return;
                }
                n.Normalize();
                int ia = AddVert(a, n);
                int ib = AddVert(b, n);
                int ic = AddVert(c, n);
                int id = AddVert(d, n);
                Tri(ia, ib, ic);
                Tri(ia, ic, id);
            }

            public void Box(Vector3 centre, Vector3 size, Quaternion rot)
            {
                Vector3 hx = rot * new Vector3(size.x * 0.5f, 0f, 0f);
                Vector3 hy = rot * new Vector3(0f, size.y * 0.5f, 0f);
                Vector3 hz = rot * new Vector3(0f, 0f, size.z * 0.5f);
                // +Y / -Y
                Quad(centre - hx + hy - hz, centre - hx + hy + hz,
                    centre + hx + hy + hz, centre + hx + hy - hz);
                Quad(centre - hx - hy + hz, centre - hx - hy - hz,
                    centre + hx - hy - hz, centre + hx - hy + hz);
                // +X / -X
                Quad(centre + hx - hy - hz, centre + hx + hy - hz,
                    centre + hx + hy + hz, centre + hx - hy + hz);
                Quad(centre - hx - hy + hz, centre - hx + hy + hz,
                    centre - hx + hy - hz, centre - hx - hy - hz);
                // +Z / -Z
                Quad(centre - hx - hy + hz, centre + hx - hy + hz,
                    centre + hx + hy + hz, centre - hx + hy + hz);
                Quad(centre + hx - hy - hz, centre - hx - hy - hz,
                    centre - hx + hy - hz, centre + hx + hy - hz);
            }

            // Box spanning p0..p1 (PropMeshUtil.BeamMatrix basis).
            public void Beam(Vector3 p0, Vector3 p1, float width, float thickness)
            {
                Vector3 chord = p1 - p0;
                float len = chord.magnitude;
                if (len < 0.001f)
                {
                    return;
                }
                Vector3 x = chord / len;
                Vector3 z = Vector3.Cross(x, Vector3.up);
                if (z.sqrMagnitude < 0.0001f)
                {
                    z = Vector3.right;
                }
                z.Normalize();
                Vector3 y = Vector3.Cross(z, x);
                Matrix4x4 m = new Matrix4x4();
                m.SetColumn(0, x);
                m.SetColumn(1, y);
                m.SetColumn(2, z);
                m.SetColumn(3, Vector4.zero);
                Box((p0 + p1) * 0.5f, new Vector3(len, width, thickness),
                    m.rotation);
            }

            public void Cylinder(Vector3 p0, Vector3 p1,
                float r0, float r1, int segments, bool capped)
            {
                Vector3 axis = p1 - p0;
                float len = axis.magnitude;
                if (len < 0.001f)
                {
                    return;
                }
                axis /= len;
                Vector3 u = Vector3.Cross(axis, Vector3.up);
                if (u.sqrMagnitude < 0.0001f)
                {
                    u = Vector3.right;
                }
                u.Normalize();
                Vector3 v = Vector3.Cross(axis, u);
                int[] ring0 = new int[segments];
                int[] ring1 = new int[segments];
                for (int i = 0; i < segments; i++)
                {
                    float a = i * Mathf.PI * 2f / segments;
                    Vector3 dir = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    ring0[i] = AddVert(p0 + dir * r0, dir);
                    ring1[i] = AddVert(p1 + dir * r1, dir);
                }
                for (int i = 0; i < segments; i++)
                {
                    int j = (i + 1) % segments;
                    Tri(ring0[i], ring1[j], ring1[i]);
                    Tri(ring0[i], ring0[j], ring1[j]);
                }
                if (capped)
                {
                    int c0 = AddVert(p0, -axis);
                    int c1 = AddVert(p1, axis);
                    for (int i = 0; i < segments; i++)
                    {
                        int j = (i + 1) % segments;
                        Tri(c0, ring0[j], ring0[i]);
                        Tri(c1, ring1[i], ring1[j]);
                    }
                }
            }

            public void Sphere(Vector3 centre, Vector3 radii,
                int segments, int rings)
            {
                int[,] grid = new int[rings + 1, segments];
                for (int r = 0; r <= rings; r++)
                {
                    float phi = r * Mathf.PI / rings;
                    for (int s = 0; s < segments; s++)
                    {
                        float theta = s * Mathf.PI * 2f / segments;
                        Vector3 dir = new Vector3(
                            Mathf.Sin(phi) * Mathf.Cos(theta),
                            Mathf.Cos(phi),
                            Mathf.Sin(phi) * Mathf.Sin(theta));
                        grid[r, s] = AddVert(centre + Vector3.Scale(dir, radii), dir);
                    }
                }
                for (int r = 0; r < rings; r++)
                {
                    for (int s = 0; s < segments; s++)
                    {
                        int s2 = (s + 1) % segments;
                        Tri(grid[r, s], grid[r, s2], grid[r + 1, s2]);
                        Tri(grid[r, s], grid[r + 1, s2], grid[r + 1, s]);
                    }
                }
            }

            // Torus in the u/v plane (axis = u x v).
            public void Torus(Vector3 centre, Vector3 u, Vector3 v,
                float ringRadius, float tubeRadius, int segments, int tubeSegments)
            {
                int[,] grid = new int[segments, tubeSegments];
                for (int s = 0; s < segments; s++)
                {
                    float a = s * Mathf.PI * 2f / segments;
                    Vector3 ringDir = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    Vector3 axis = Vector3.Cross(u, v).normalized;
                    for (int t = 0; t < tubeSegments; t++)
                    {
                        float bAng = t * Mathf.PI * 2f / tubeSegments;
                        Vector3 n = ringDir * Mathf.Cos(bAng) + axis * Mathf.Sin(bAng);
                        grid[s, t] = AddVert(
                            centre + ringDir * ringRadius + n * tubeRadius, n);
                    }
                }
                for (int s = 0; s < segments; s++)
                {
                    int s2 = (s + 1) % segments;
                    for (int t = 0; t < tubeSegments; t++)
                    {
                        int t2 = (t + 1) % tubeSegments;
                        Tri(grid[s, t], grid[s2, t], grid[s2, t2]);
                        Tri(grid[s, t], grid[s2, t2], grid[s, t2]);
                    }
                }
            }

            // Flat annulus/disc in the u/v plane, double-sided so it
            // reads from either side (deck markings, window glass).
            public void Annulus(Vector3 centre, Vector3 u, Vector3 v,
                float rInner, float rOuter, int segments)
            {
                Vector3 n = Vector3.Cross(u, v).normalized;
                int[] inner = new int[segments];
                int[] outer = new int[segments];
                for (int i = 0; i < segments; i++)
                {
                    float a = i * Mathf.PI * 2f / segments;
                    Vector3 dir = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    inner[i] = AddVert(centre + dir * rInner, n);
                    outer[i] = AddVert(centre + dir * rOuter, n);
                }
                for (int i = 0; i < segments; i++)
                {
                    int j = (i + 1) % segments;
                    if (rInner < 0.001f)
                    {
                        Tri(inner[i], outer[j], outer[i]);
                        Tri(inner[i], outer[i], outer[j]);
                    }
                    else
                    {
                        Tri(inner[i], outer[i], outer[j]);
                        Tri(inner[i], outer[j], inner[j]);
                        Tri(inner[i], outer[j], outer[i]);
                        Tri(inner[i], inner[j], outer[j]);
                    }
                }
            }

            // Flat annulus arc on the XZ plane (deck guide dashes).
            public void AnnulusArc(Vector3 centre,
                float rInner, float rOuter, float a0, float a1, int segments)
            {
                int[] inner = new int[segments + 1];
                int[] outer = new int[segments + 1];
                for (int i = 0; i <= segments; i++)
                {
                    float a = a0 + (a1 - a0) * i / segments;
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    inner[i] = AddVert(centre + dir * rInner, Vector3.up);
                    outer[i] = AddVert(centre + dir * rOuter, Vector3.up);
                }
                for (int i = 0; i < segments; i++)
                {
                    Tri(inner[i], outer[i], outer[i + 1]);
                    Tri(inner[i], outer[i + 1], inner[i + 1]);
                    Tri(inner[i], outer[i + 1], outer[i]);
                    Tri(inner[i], inner[i + 1], outer[i + 1]);
                }
            }

            internal static Vector3 SuperellipsePoint(Vector3 origin,
                float y, float half, float exponent, float angle)
            {
                float c = Mathf.Cos(angle);
                float s = Mathf.Sin(angle);
                float p = 2f / exponent;
                float x = half * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), p);
                float z = half * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), p);
                return origin + new Vector3(x, y, z);
            }

            // Lathe through (y, half, exponent) profile rows, with a
            // flat top cap fan when capTop (the deck surface).
            public void Lathe(Vector3 origin, float[,] profile,
                int segments, bool capTop)
            {
                int rows = profile.GetLength(0);
                int[,] grid = new int[rows, segments];
                for (int r = 0; r < rows; r++)
                {
                    float y = profile[r, 0];
                    float half = profile[r, 1];
                    float exp = profile[r, 2];
                    // Profile slope for the normal tilt.
                    int rPrev = Mathf.Max(r - 1, 0);
                    int rNext = Mathf.Min(r + 1, rows - 1);
                    float dy = profile[rNext, 0] - profile[rPrev, 0];
                    float dHalf = profile[rNext, 1] - profile[rPrev, 1];
                    float slope = Mathf.Abs(dy) > 0.001f ? dHalf / dy : 0f;
                    for (int s = 0; s < segments; s++)
                    {
                        float a = s * Mathf.PI * 2f / segments;
                        Vector3 p = SuperellipsePoint(origin, y, half, exp, a);
                        Vector3 radial = new Vector3(p.x - origin.x, 0f, p.z - origin.z);
                        if (radial.sqrMagnitude < 0.0001f)
                        {
                            radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        }
                        radial.Normalize();
                        Vector3 n = radial - Vector3.up * slope;
                        grid[r, s] = AddVert(p, n);
                    }
                }
                for (int r = 0; r < rows - 1; r++)
                {
                    for (int s = 0; s < segments; s++)
                    {
                        int s2 = (s + 1) % segments;
                        Tri(grid[r, s], grid[r + 1, s2], grid[r + 1, s]);
                        Tri(grid[r, s], grid[r, s2], grid[r + 1, s2]);
                    }
                }
                if (capTop)
                {
                    int centre = AddVert(
                        origin + new Vector3(0f, profile[0, 0], 0f), Vector3.up);
                    for (int s = 0; s < segments; s++)
                    {
                        int s2 = (s + 1) % segments;
                        Tri(centre, grid[0, s2], grid[0, s]);
                    }
                }
            }

            // Tube ring whose centreline follows a superellipse
            // section of the hull (pipe rings).
            public void SuperellipseRing(Vector3 origin, float y,
                float half, float exponent, float tubeRadius,
                int segments, int tubeSegments)
            {
                int[,] grid = new int[segments, tubeSegments];
                for (int sIdx = 0; sIdx < segments; sIdx++)
                {
                    float a = sIdx * Mathf.PI * 2f / segments;
                    Vector3 centre = SuperellipsePoint(origin, y, half, exponent, a);
                    Vector3 radial = new Vector3(
                        centre.x - origin.x, 0f, centre.z - origin.z).normalized;
                    for (int t = 0; t < tubeSegments; t++)
                    {
                        float bAng = t * Mathf.PI * 2f / tubeSegments;
                        Vector3 n = radial * Mathf.Cos(bAng)
                            + Vector3.up * Mathf.Sin(bAng);
                        grid[sIdx, t] = AddVert(centre + n * tubeRadius, n);
                    }
                }
                for (int sIdx = 0; sIdx < segments; sIdx++)
                {
                    int s2 = (sIdx + 1) % segments;
                    for (int t = 0; t < tubeSegments; t++)
                    {
                        int t2 = (t + 1) % tubeSegments;
                        Tri(grid[sIdx, t], grid[s2, t2], grid[s2, t]);
                        Tri(grid[sIdx, t], grid[sIdx, t2], grid[s2, t2]);
                    }
                }
            }

            // Open two-row lathe band (painted hull stripe).
            public void LatheBand(Vector3 origin,
                float y0, float half0, float exp0,
                float y1, float half1, float exp1, int segments)
            {
                float[,] profile = { { y0, half0, exp0 }, { y1, half1, exp1 } };
                Lathe(origin, profile, segments, false);
            }
        }
    }
}
