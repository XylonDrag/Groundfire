using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Groundfire
{
    /// <summary>
    /// Christmas hangar modifier (2026-12-17, Jesse, build #396 /
    /// v388): ten stackable, toggleable decorations for ANY vehicle
    /// or ship — gingerbread trim, Christmas lights, wreath, Santa
    /// hat, reindeer antlers + red nose, snow, candy-cane paint /
    /// stripes, presents, a Christmas tree and sleigh bells.
    ///
    /// Everything is procedural (primitives + two generated meshes,
    /// cone and torus, + a low-poly icosphere): no downloaded
    /// models, no art assets, nothing to credit beyond the
    /// procedural note in CreditsUI. Decorations are built as one
    /// child ("ChristmasDecorations") of the vehicle root, sized
    /// from the hull's local bounds, so they spin in the hangar,
    /// fly/drive/dive with the vehicle in the world, and read at
    /// any scale: the design length is the hull's longest side
    /// clamped to 5–120 m, so a 6.85 m car gets car-sized trim, the
    /// 150 m Enterprise gets ship-sized trim, and the 7,500 m City
    /// Destroyer gets a capped 120 m set anchored to its real
    /// front/top instead of a 900 m Santa hat.
    ///
    /// Saved per vehicle in PlayerPrefs, the exhaust-store pattern
    /// (VehicleExhaustStore): one additive key per model,
    /// "Groundfire.Christmas.&lt;VehicleId&gt;" for built-ins and
    /// "Groundfire.Christmas.mod:&lt;folder id&gt;" for mods (the
    /// folder name is the stable mod identity). The value is a
    /// bitmask of ChristmasDecoration; a missing key means all off,
    /// so old saves load unchanged, and turning everything off
    /// deletes the key. Distinct (hull, colours) variants are
    /// distinct VehicleIds / mod folders, so each keeps its own
    /// set. NPCs and wingmen are never decorated — only the
    /// player's equipped vehicle, the hangar featured/preview
    /// vehicle and the Model Settings preview build call Apply.
    ///
    /// Cost: shared cached materials and meshes, no colliders, no
    /// shadow casting, no real lights (emissive bulbs only, four
    /// twinkle materials animated by one component), snow is 36
    /// pooled flakes moved by the same component — no per-frame
    /// allocations. Sleigh bells jingle from a synthesized clip
    /// only while the equipped vehicle is actually moving, never
    /// in the garage and never on the main menu.
    /// </summary>
    [Flags]
    public enum ChristmasDecoration
    {
        None = 0,
        Gingerbread = 1 << 0,
        Lights = 1 << 1,
        Wreath = 1 << 2,
        SantaHat = 1 << 3,
        Reindeer = 1 << 4,
        Snow = 1 << 5,
        CandyCane = 1 << 6,
        Presents = 1 << 7,
        Tree = 1 << 8,
        SleighBells = 1 << 9,
        All = (1 << 10) - 1,
    }

    public static class ChristmasStore
    {
        private const string KeyPrefix = "Groundfire.Christmas.";

        /// <summary>The ten toggles in UI order.</summary>
        public static readonly ChristmasDecoration[] All =
        {
            ChristmasDecoration.Gingerbread,
            ChristmasDecoration.Lights,
            ChristmasDecoration.Wreath,
            ChristmasDecoration.SantaHat,
            ChristmasDecoration.Reindeer,
            ChristmasDecoration.Snow,
            ChristmasDecoration.CandyCane,
            ChristmasDecoration.Presents,
            ChristmasDecoration.Tree,
            ChristmasDecoration.SleighBells,
        };

        public static string Name(ChristmasDecoration decoration)
        {
            switch (decoration)
            {
                case ChristmasDecoration.Gingerbread: return "Gingerbread trim";
                case ChristmasDecoration.Lights: return "Christmas lights";
                case ChristmasDecoration.Wreath: return "Wreath";
                case ChristmasDecoration.SantaHat: return "Santa hat";
                case ChristmasDecoration.Reindeer: return "Reindeer antlers + red nose";
                case ChristmasDecoration.Snow: return "Snow";
                case ChristmasDecoration.CandyCane: return "Candy-cane paint / stripes";
                case ChristmasDecoration.Presents: return "Presents";
                case ChristmasDecoration.Tree: return "Christmas tree";
                case ChristmasDecoration.SleighBells: return "Sleigh bells";
                default: return decoration.ToString();
            }
        }

        public static string Description(ChristmasDecoration decoration)
        {
            switch (decoration)
            {
                case ChristmasDecoration.Gingerbread:
                    return "Brown gingerbread panels, white icing and gumdrops along the hull";
                case ChristmasDecoration.Lights:
                    return "Strings of coloured twinkling bulbs along both sides and the front";
                case ChristmasDecoration.Wreath:
                    return "Green wreath with red berries and a bow on the front";
                case ChristmasDecoration.SantaHat:
                    return "Red Santa hat with white brim and pompom on top";
                case ChristmasDecoration.Reindeer:
                    return "Brown antlers up front and a glowing red nose";
                case ChristmasDecoration.Snow:
                    return "Snow caps on top and snow falling around the vehicle";
                case ChristmasDecoration.CandyCane:
                    return "Red-and-white candy stripes across the top, candy canes up front";
                case ChristmasDecoration.Presents:
                    return "Wrapped present boxes with ribbons on the rear deck";
                case ChristmasDecoration.Tree:
                    return "Decorated Christmas tree with a gold star on the rear deck";
                case ChristmasDecoration.SleighBells:
                    return "Gold bells that jingle while you fly or drive";
                default: return string.Empty;
            }
        }

        public static string KeyFor(VehicleId id)
        {
            return KeyPrefix + id.ToString();
        }

        public static string KeyForMod(string modId)
        {
            return KeyPrefix + "mod:" + modId;
        }

        public static string KeyForCurrentVehicle()
        {
            if (!string.IsNullOrEmpty(ModManager.SelectedModId))
            {
                return KeyForMod(ModManager.SelectedModId);
            }
            GameManager gm = GameManager.Instance;
            return KeyFor(gm != null ? gm.CurrentVehicle : VehicleId.Batmobile);
        }

        /// <summary>Saved set for a key; missing/garbage = all off
        /// (old saves and never-decorated vehicles).</summary>
        public static ChristmasDecoration Get(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return ChristmasDecoration.None;
            }
            int mask = PlayerPrefs.GetInt(key, 0);
            return (ChristmasDecoration)(mask & (int)ChristmasDecoration.All);
        }

        public static void Set(string key, ChristmasDecoration value)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }
            int mask = (int)value & (int)ChristmasDecoration.All;
            if (mask == 0)
            {
                PlayerPrefs.DeleteKey(key);
            }
            else
            {
                PlayerPrefs.SetInt(key, mask);
            }
            PlayerPrefs.Save();
        }

        /// <summary>Flips one toggle, saves, returns the new set.</summary>
        public static ChristmasDecoration Toggle(string key,
            ChristmasDecoration decoration)
        {
            ChristmasDecoration next = Get(key) ^ decoration;
            Set(key, next);
            return next;
        }
    }

    public static class ChristmasDecorations
    {
        public const string RootName = "ChristmasDecorations";

        // Design-length clamp (metres, world): below 5 m a vehicle
        // still gets readable trim; above 120 m the set stops
        // growing (Enterprise 150 m and City Destroyer 7,500 m both
        // wear the 120 m set, anchored to their real front/top).
        private const float MinDesignLength = 5f;
        private const float MaxDesignLength = 120f;

        private static readonly Dictionary<string, Material> materialCache =
            new Dictionary<string, Material>();
        private static Mesh coneMesh;
        private static Mesh torusMesh;
        private static Mesh ballMesh;

        /// <summary>Rebuilds the decoration child on a vehicle root
        /// for the given set (None removes it). Safe to call on the
        /// live player vehicle, a hangar preview build or a Model
        /// Settings display build; call AFTER paint so the paint
        /// system never recolours the decorations (VehiclePaint
        /// also skips "christmas" parts by name).</summary>
        public static void Apply(GameObject vehicleRoot,
            ChristmasDecoration decorations)
        {
            if (vehicleRoot == null)
            {
                return;
            }
            Remove(vehicleRoot);
            decorations &= ChristmasDecoration.All;
            if (decorations == ChristmasDecoration.None)
            {
                return;
            }

            Bounds bounds = LocalBounds(vehicleRoot.transform);
            Vector3 lossy = vehicleRoot.transform.lossyScale;
            float rootScale = Mathf.Max(0.001f,
                (Mathf.Abs(lossy.x) + Mathf.Abs(lossy.y) + Mathf.Abs(lossy.z)) / 3f);
            float worldLength = Mathf.Max(
                bounds.size.x * Mathf.Abs(lossy.x),
                Mathf.Max(bounds.size.y * Mathf.Abs(lossy.y),
                    bounds.size.z * Mathf.Abs(lossy.z)));
            // u: one design unit in root-local metres.
            float u = Mathf.Clamp(worldLength, MinDesignLength, MaxDesignLength)
                / rootScale;

            GameObject root = new GameObject(RootName);
            root.transform.SetParent(vehicleRoot.transform, false);
            ChristmasAnimator animator = root.AddComponent<ChristmasAnimator>();

            Frame f = new Frame(bounds, u);
            if ((decorations & ChristmasDecoration.Gingerbread) != 0)
            {
                BuildGingerbread(root.transform, f);
            }
            if ((decorations & ChristmasDecoration.CandyCane) != 0)
            {
                BuildCandyCane(root.transform, f);
            }
            if ((decorations & ChristmasDecoration.Snow) != 0)
            {
                BuildSnow(root.transform, f, animator);
            }
            if ((decorations & ChristmasDecoration.Lights) != 0)
            {
                BuildLights(root.transform, f, animator);
            }
            if ((decorations & ChristmasDecoration.Wreath) != 0)
            {
                BuildWreath(root.transform, f);
            }
            if ((decorations & ChristmasDecoration.Reindeer) != 0)
            {
                BuildReindeer(root.transform, f);
            }
            if ((decorations & ChristmasDecoration.SantaHat) != 0)
            {
                BuildSantaHat(root.transform, f);
            }
            if ((decorations & ChristmasDecoration.Presents) != 0)
            {
                BuildPresents(root.transform, f);
            }
            if ((decorations & ChristmasDecoration.Tree) != 0)
            {
                BuildTree(root.transform, f);
            }
            if ((decorations & ChristmasDecoration.SleighBells) != 0)
            {
                BuildBells(root.transform, f, animator);
            }
        }

        /// <summary>Applies the saved set for a store key.</summary>
        public static void ApplySaved(GameObject vehicleRoot, string key)
        {
            Apply(vehicleRoot, ChristmasStore.Get(key));
        }

        /// <summary>Applies the equipped vehicle's saved set to the
        /// live player vehicle (spawn path, after paint).</summary>
        public static void ApplyToPlayerVehicle()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return;
            }
            ApplySaved(gm.PlayerVehicle.gameObject,
                ChristmasStore.KeyForCurrentVehicle());
        }

        public static void Remove(GameObject vehicleRoot)
        {
            if (vehicleRoot == null)
            {
                return;
            }
            Transform existing = vehicleRoot.transform.Find(RootName);
            if (existing != null)
            {
                // DestroyImmediate so a toggle-off-then-on in the
                // same frame never stacks two sets.
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }
        }

        // ----------------------------------------------------------
        // Frame: hull bounds + design unit, shared by the builders.
        // Nose is +Z, up is +Y (the builder convention everywhere).
        // ----------------------------------------------------------
        private struct Frame
        {
            public Bounds B;
            public float U;
            public float Cx { get { return B.center.x; } }
            public float Top { get { return B.max.y; } }
            public float Front { get { return B.max.z; } }
            public float Rear { get { return B.min.z; } }
            public float MidY { get { return B.center.y; } }
            // Half extents capped by the design unit, so side trim
            // on a 7,500 m disc sits near the centre set instead of
            // kilometres away at the rim.
            public float HalfW { get { return Mathf.Min(B.extents.x, 0.55f * U); } }
            public float HalfL { get { return Mathf.Min(B.extents.z, 0.55f * U); } }

            public Frame(Bounds bounds, float u)
            {
                B = bounds;
                U = u;
            }
        }

        /// <summary>Local AABB of the hull mesh renderers (exact
        /// mesh corners through each renderer's transform, the
        /// HangarView.MeasureBoundsRadius pattern), excluding
        /// flames/exhaust, particles, lines and any previous
        /// Christmas set.</summary>
        private static Bounds LocalBounds(Transform vehicle)
        {
            Bounds local = new Bounds(new Vector3(0f, 1f, 0f),
                new Vector3(2f, 2f, 5f));
            bool any = false;
            Renderer[] renderers = vehicle.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || r is ParticleSystemRenderer
                    || r is TrailRenderer || r is LineRenderer)
                {
                    continue;
                }
                string n = r.gameObject.name;
                if (n.StartsWith("Christmas", StringComparison.Ordinal)
                    || n.IndexOf("Flame", StringComparison.OrdinalIgnoreCase) >= 0
                    || n.IndexOf("Exhaust", StringComparison.OrdinalIgnoreCase) >= 0
                    || r.GetComponent<TextMesh>() != null)
                {
                    continue;
                }
                MeshFilter mf = r.GetComponent<MeshFilter>();
                Bounds wb = mf != null && mf.sharedMesh != null
                    ? mf.sharedMesh.bounds : r.bounds;
                bool meshLocal = mf != null && mf.sharedMesh != null;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = new Vector3(
                        (c & 1) == 0 ? wb.min.x : wb.max.x,
                        (c & 2) == 0 ? wb.min.y : wb.max.y,
                        (c & 4) == 0 ? wb.min.z : wb.max.z);
                    Vector3 wp = meshLocal
                        ? r.transform.TransformPoint(corner) : corner;
                    Vector3 lp = vehicle.InverseTransformPoint(wp);
                    if (!any)
                    {
                        local = new Bounds(lp, Vector3.zero);
                        any = true;
                    }
                    else
                    {
                        local.Encapsulate(lp);
                    }
                }
            }
            return local;
        }

        // ----------------------------------------------------------
        // Part helpers. Every part is named Christmas_* (paint and
        // bounds skip them), has no collider and casts no shadow.
        // ----------------------------------------------------------
        private static GameObject Part(Transform parent, string name,
            PrimitiveType type, Vector3 pos, Vector3 scale, Material mat,
            Vector3 euler)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localEulerAngles = euler;
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                UnityEngine.Object.DestroyImmediate(collider);
            }
            Renderer renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        private static GameObject Part(Transform parent, string name,
            PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            return Part(parent, name, type, pos, scale, mat, Vector3.zero);
        }

        private static GameObject MeshPart(Transform parent, string name,
            Mesh mesh, Vector3 pos, Vector3 scale, Material mat, Vector3 euler)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localEulerAngles = euler;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        private static GameObject Ball(Transform parent, string name,
            Vector3 pos, float diameter, Material mat)
        {
            return MeshPart(parent, name, BallMesh(), pos,
                new Vector3(diameter, diameter, diameter), mat, Vector3.zero);
        }

        /// <summary>Cylinder between two local points (antler beams,
        /// tree trunk is a plain Part; this is for angled pieces).</summary>
        private static void Beam(Transform parent, string name,
            Vector3 from, Vector3 to, float diameter, Material mat)
        {
            Vector3 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.0001f)
            {
                return;
            }
            GameObject go = Part(parent, name, PrimitiveType.Cylinder,
                (from + to) * 0.5f,
                new Vector3(diameter, length * 0.5f, diameter), mat);
            go.transform.localRotation =
                Quaternion.FromToRotation(Vector3.up, delta / length);
        }

        private static Material Mat(Color color)
        {
            return Mat(color, 0f);
        }

        private static Material Mat(Color color, float emission)
        {
            string key = color.r.ToString("F2") + "," + color.g.ToString("F2")
                + "," + color.b.ToString("F2") + "," + emission.ToString("F2");
            Material mat;
            if (materialCache.TryGetValue(key, out mat) && mat != null)
            {
                return mat;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                shader = Shader.Find("Hidden/InternalErrorShader");
            }
            if (shader == null)
            {
                return null;
            }
            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", 0.05f);
            mat.SetFloat("_Smoothness", 0.45f);
            if (emission > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * emission);
            }
            materialCache[key] = mat;
            return mat;
        }

        // Palette (shared, cached).
        private static Material GingerbreadMat { get { return Mat(new Color(0.55f, 0.32f, 0.14f)); } }
        private static Material IcingMat { get { return Mat(new Color(0.98f, 0.96f, 0.92f)); } }
        private static Material RedMat { get { return Mat(new Color(0.82f, 0.08f, 0.10f)); } }
        private static Material WhiteMat { get { return Mat(new Color(0.96f, 0.96f, 0.97f)); } }
        private static Material GreenMat { get { return Mat(new Color(0.08f, 0.42f, 0.16f)); } }
        private static Material DarkGreenMat { get { return Mat(new Color(0.05f, 0.30f, 0.12f)); } }
        private static Material BrownMat { get { return Mat(new Color(0.36f, 0.22f, 0.11f)); } }
        private static Material GoldMat { get { return Mat(new Color(0.95f, 0.72f, 0.18f), 0.55f); } }
        private static Material SnowMat { get { return Mat(new Color(0.97f, 0.98f, 1f)); } }

        // ----------------------------------------------------------
        // The ten builders.
        // ----------------------------------------------------------
        private static void BuildGingerbread(Transform root, Frame f)
        {
            float u = f.U;
            float panelLen = Mathf.Min(f.B.size.z * 0.72f, 0.95f * u);
            float panelH = Mathf.Clamp(f.B.size.y * 0.34f, 0.10f * u, 0.30f * u);
            float y = f.B.min.y + panelH * 0.62f;
            Material[] gumdrops =
            {
                Mat(new Color(0.90f, 0.15f, 0.25f), 0.35f),
                Mat(new Color(0.15f, 0.75f, 0.30f), 0.35f),
                Mat(new Color(0.20f, 0.45f, 0.95f), 0.35f),
                Mat(new Color(0.98f, 0.80f, 0.15f), 0.35f),
            };
            for (int side = -1; side <= 1; side += 2)
            {
                float x = f.Cx + side * (f.HalfW + 0.012f * u);
                Part(root, "Christmas_GingerbreadPanel", PrimitiveType.Cube,
                    new Vector3(x, y, f.B.center.z),
                    new Vector3(0.025f * u, panelH, panelLen), GingerbreadMat);
                // Icing rails top and bottom of the panel.
                Part(root, "Christmas_GingerbreadIcing", PrimitiveType.Cube,
                    new Vector3(x + side * 0.008f * u, y + panelH * 0.5f, f.B.center.z),
                    new Vector3(0.03f * u, 0.035f * u, panelLen), IcingMat);
                Part(root, "Christmas_GingerbreadIcing", PrimitiveType.Cube,
                    new Vector3(x + side * 0.008f * u, y - panelH * 0.5f, f.B.center.z),
                    new Vector3(0.03f * u, 0.035f * u, panelLen), IcingMat);
                // Icing dots + gumdrops along the panel.
                int dots = 9;
                for (int i = 0; i < dots; i++)
                {
                    float t = dots == 1 ? 0.5f : i / (float)(dots - 1);
                    float z = f.B.center.z + (t - 0.5f) * panelLen * 0.92f;
                    Ball(root, "Christmas_GingerbreadDot",
                        new Vector3(x + side * 0.022f * u, y, z),
                        0.045f * u, IcingMat);
                    Ball(root, "Christmas_GingerbreadGumdrop",
                        new Vector3(x + side * 0.022f * u,
                            y + panelH * 0.28f * (i % 2 == 0 ? 1f : -1f), z),
                        0.05f * u, gumdrops[i % gumdrops.Length]);
                }
            }
            // Front gingerbread panel under the nose.
            Part(root, "Christmas_GingerbreadFront", PrimitiveType.Cube,
                new Vector3(f.Cx, y, f.Front + 0.012f * u),
                new Vector3(Mathf.Min(f.B.size.x * 0.7f, 0.8f * u), panelH, 0.025f * u),
                GingerbreadMat);
        }

        private static void BuildLights(Transform root, Frame f,
            ChristmasAnimator animator)
        {
            float u = f.U;
            Color[] bulbColors =
            {
                new Color(1f, 0.16f, 0.16f),
                new Color(1f, 0.72f, 0.12f),
                new Color(0.18f, 0.90f, 0.32f),
                new Color(0.22f, 0.50f, 1f),
            };
            Material[] bulbMats = new Material[bulbColors.Length];
            for (int i = 0; i < bulbColors.Length; i++)
            {
                bulbMats[i] = Mat(bulbColors[i], 1.6f);
                // Per-vehicle clones so the twinkle never pulses
                // another vehicle's bulbs (or the gumdrops).
                bulbMats[i] = new Material(bulbMats[i]);
                animator.TrackMaterial(bulbMats[i], bulbColors[i]);
            }
            Material wireMat = Mat(new Color(0.05f, 0.16f, 0.08f));
            int bulbIndex = 0;

            // Two side strings with a gentle sag, front to rear.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = f.Cx + side * (f.HalfW + 0.03f * u);
                int count = 11;
                Vector3[] points = new Vector3[count];
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)(count - 1);
                    float z = f.B.center.z + (0.5f - t) * 2f * f.HalfL * 0.92f;
                    float sag = Mathf.Sin(t * Mathf.PI * 3f) * 0.02f * u;
                    float y = f.Top - 0.05f * u - Mathf.Abs(sag);
                    points[i] = new Vector3(x, y, z);
                    Ball(root, "Christmas_LightBulb",
                        points[i] + new Vector3(0f, -0.035f * u, 0f),
                        0.055f * u, bulbMats[bulbIndex++ % bulbMats.Length]);
                }
                Wire(root, points, 0.012f * u, wireMat);
            }
            // Front arc across the nose.
            {
                int count = 9;
                Vector3[] points = new Vector3[count];
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)(count - 1);
                    float x = f.Cx + (t - 0.5f) * 2f * f.HalfW * 0.92f;
                    float y = f.Top - 0.04f * u
                        - Mathf.Sin(t * Mathf.PI) * 0.05f * u;
                    points[i] = new Vector3(x, y, f.Front + 0.03f * u);
                    Ball(root, "Christmas_LightBulb",
                        points[i] + new Vector3(0f, -0.035f * u, 0f),
                        0.055f * u, bulbMats[bulbIndex++ % bulbMats.Length]);
                }
                Wire(root, points, 0.012f * u, wireMat);
            }
        }

        private static void Wire(Transform root, Vector3[] points,
            float width, Material mat)
        {
            GameObject go = new GameObject("Christmas_LightWire");
            go.transform.SetParent(root, false);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = points.Length;
            line.SetPositions(points);
            line.startWidth = width;
            line.endWidth = width;
            line.sharedMaterial = mat;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
        }

        private static void BuildWreath(Transform root, Frame f)
        {
            float u = f.U;
            float radius = Mathf.Min(0.16f * u, Mathf.Max(0.10f * u, f.HalfW * 0.55f));
            Vector3 centre = new Vector3(f.Cx,
                f.MidY + f.B.size.y * 0.08f, f.Front + 0.045f * u);
            MeshPart(root, "Christmas_Wreath", TorusMesh(), centre,
                new Vector3(radius, radius, radius), DarkGreenMat, Vector3.zero);
            // Berries around the ring.
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                Ball(root, "Christmas_WreathBerry",
                    centre + new Vector3(Mathf.Cos(a) * radius,
                        Mathf.Sin(a) * radius, 0.035f * u),
                    0.045f * u, Mat(new Color(0.85f, 0.10f, 0.14f), 0.3f));
            }
            // Bow at the bottom: two flattened cones + a knot.
            Vector3 bow = centre + new Vector3(0f, -radius - 0.02f * u, 0.03f * u);
            MeshPart(root, "Christmas_WreathBow", ConeMesh(),
                bow + new Vector3(-0.055f * u, 0f, 0f),
                new Vector3(0.11f * u, 0.13f * u, 0.04f * u), RedMat,
                new Vector3(0f, 0f, 115f));
            MeshPart(root, "Christmas_WreathBow", ConeMesh(),
                bow + new Vector3(0.055f * u, 0f, 0f),
                new Vector3(0.11f * u, 0.13f * u, 0.04f * u), RedMat,
                new Vector3(0f, 0f, -115f));
            Ball(root, "Christmas_WreathBowKnot", bow, 0.055f * u, RedMat);
        }

        private static void BuildSantaHat(Transform root, Frame f)
        {
            float u = f.U;
            float radius = Mathf.Clamp(f.HalfW * 0.42f, 0.10f * u, 0.20f * u);
            float height = radius * 2.1f;
            Vector3 basePos = new Vector3(f.Cx, f.Top + 0.01f * u,
                f.B.center.z + f.HalfL * 0.25f);
            // White brim disc, red cone leaning back, pompom.
            Part(root, "Christmas_SantaHatBrim", PrimitiveType.Cylinder,
                basePos + new Vector3(0f, 0.025f * u, 0f),
                new Vector3(radius * 2.15f, 0.028f * u, radius * 2.15f), WhiteMat);
            GameObject cone = MeshPart(root, "Christmas_SantaHat", ConeMesh(),
                basePos + new Vector3(0f, height * 0.5f, -height * 0.10f),
                new Vector3(radius * 2f, height, radius * 2f), RedMat,
                new Vector3(-16f, 0f, 0f));
            Vector3 tip = cone.transform.localPosition
                + new Vector3(0f, height * 0.48f, -height * 0.14f);
            Ball(root, "Christmas_SantaHatPompom", tip, radius * 0.55f, WhiteMat);
        }

        private static void BuildReindeer(Transform root, Frame f)
        {
            float u = f.U;
            float spread = Mathf.Clamp(f.HalfW * 0.55f, 0.12f * u, 0.26f * u);
            float baseY = f.Top - 0.02f * u;
            float baseZ = f.Front - f.HalfL * 0.18f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 rootPos = new Vector3(f.Cx + side * spread, baseY, baseZ);
                Vector3 mid = rootPos + new Vector3(side * 0.10f * u, 0.16f * u, -0.03f * u);
                Vector3 tip = mid + new Vector3(side * 0.07f * u, 0.15f * u, -0.05f * u);
                Beam(root, "Christmas_Antler", rootPos, mid, 0.035f * u, BrownMat);
                Beam(root, "Christmas_Antler", mid, tip, 0.028f * u, BrownMat);
                // Three tines per antler.
                Beam(root, "Christmas_AntlerTine",
                    Vector3.Lerp(rootPos, mid, 0.45f),
                    Vector3.Lerp(rootPos, mid, 0.45f)
                        + new Vector3(side * 0.02f * u, 0.11f * u, 0.06f * u),
                    0.022f * u, BrownMat);
                Beam(root, "Christmas_AntlerTine", mid,
                    mid + new Vector3(side * 0.08f * u, 0.09f * u, 0.05f * u),
                    0.022f * u, BrownMat);
                Beam(root, "Christmas_AntlerTine",
                    Vector3.Lerp(mid, tip, 0.55f),
                    Vector3.Lerp(mid, tip, 0.55f)
                        + new Vector3(-side * 0.01f * u, 0.10f * u, 0.04f * u),
                    0.020f * u, BrownMat);
            }
            // Glowing red nose on the very front.
            Ball(root, "Christmas_RedNose",
                new Vector3(f.Cx, f.MidY + f.B.size.y * 0.10f, f.Front + 0.05f * u),
                Mathf.Clamp(0.11f * u, 0.07f * u, 0.16f * u),
                Mat(new Color(1f, 0.08f, 0.10f), 1.8f));
        }

        private static void BuildSnow(Transform root, Frame f,
            ChristmasAnimator animator)
        {
            float u = f.U;
            // Snow caps: flattened white domes along the top.
            float capW = Mathf.Min(f.B.size.x * 0.62f, 0.85f * u);
            for (int i = 0; i < 3; i++)
            {
                float t = i / 2f;
                float z = f.B.center.z + (t - 0.5f) * 2f * f.HalfL * 0.66f;
                MeshPart(root, "Christmas_SnowCap", BallMesh(),
                    new Vector3(f.Cx, f.Top + 0.008f * u, z),
                    new Vector3(capW, 0.07f * u, 0.34f * u), SnowMat,
                    Vector3.zero);
            }
            // Falling snow: pooled flakes in a box around the hull,
            // moved and wrapped by the animator (no particles, no
            // per-frame allocation, readable at every scale).
            int flakes = 36;
            Transform[] flakeTransforms = new Transform[flakes];
            float[] speeds = new float[flakes];
            System.Random rng = new System.Random(1225);
            float boxX = Mathf.Max(f.HalfW, 0.30f * u);
            float boxZ = Mathf.Max(f.HalfL, 0.35f * u);
            float topY = f.Top + 0.55f * u;
            float bottomY = f.B.min.y;
            for (int i = 0; i < flakes; i++)
            {
                Vector3 pos = new Vector3(
                    f.Cx + (float)(rng.NextDouble() * 2.0 - 1.0) * boxX,
                    bottomY + (float)rng.NextDouble() * (topY - bottomY),
                    f.B.center.z + (float)(rng.NextDouble() * 2.0 - 1.0) * boxZ);
                GameObject flake = Ball(root, "Christmas_Snowflake", pos,
                    0.028f * u, SnowMat);
                flakeTransforms[i] = flake.transform;
                speeds[i] = (0.10f + (float)rng.NextDouble() * 0.10f) * u;
            }
            animator.SetSnow(flakeTransforms, speeds, topY, bottomY, 0.03f * u);
        }

        private static void BuildCandyCane(Transform root, Frame f)
        {
            float u = f.U;
            // Diagonal red/white stripes across the top deck — the
            // candy-cane paint, as overlay bands so the saved paint
            // underneath is never touched and toggling off restores
            // the vehicle exactly.
            float stripeLen = Mathf.Min(f.B.size.x * 0.96f, 1.0f * u);
            int stripes = 7;
            for (int i = 0; i < stripes; i++)
            {
                float t = stripes == 1 ? 0.5f : i / (float)(stripes - 1);
                float z = f.B.center.z + (t - 0.5f) * 2f * f.HalfL * 0.80f;
                Part(root, "Christmas_CandyStripe", PrimitiveType.Cube,
                    new Vector3(f.Cx, f.Top + 0.012f * u, z),
                    new Vector3(stripeLen, 0.022f * u, 0.085f * u),
                    i % 2 == 0 ? RedMat : WhiteMat,
                    new Vector3(0f, 24f, 0f));
            }
            // Two candy canes standing at the front corners.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = f.Cx + side * Mathf.Clamp(f.HalfW * 0.8f, 0.14f * u, 0.42f * u);
                float z = f.Front - 0.04f * u;
                float baseY = f.MidY;
                float caneH = 0.42f * u;
                Part(root, "Christmas_CandyCane", PrimitiveType.Cylinder,
                    new Vector3(x, baseY + caneH * 0.5f, z),
                    new Vector3(0.045f * u, caneH * 0.5f, 0.045f * u), WhiteMat);
                for (int ring = 0; ring < 4; ring++)
                {
                    Part(root, "Christmas_CandyCaneRing", PrimitiveType.Cylinder,
                        new Vector3(x, baseY + caneH * (0.14f + ring * 0.22f), z),
                        new Vector3(0.052f * u, 0.030f * u, 0.052f * u), RedMat,
                        new Vector3(0f, 0f, 18f));
                }
                // Hook: half-torus look from a full small torus
                // sunk into the pole top, curving inward.
                MeshPart(root, "Christmas_CandyCaneHook", TorusMesh(),
                    new Vector3(x - side * 0.055f * u, baseY + caneH, z),
                    new Vector3(0.055f * u, 0.055f * u, 0.055f * u), RedMat,
                    Vector3.zero);
            }
        }

        private static void BuildPresents(Transform root, Frame f)
        {
            float u = f.U;
            Color[] wraps =
            {
                new Color(0.80f, 0.10f, 0.16f),
                new Color(0.10f, 0.55f, 0.28f),
                new Color(0.16f, 0.32f, 0.85f),
                new Color(0.62f, 0.20f, 0.75f),
            };
            // Rear deck cluster, offset to one side so the tree
            // (other side) and presents stack without colliding.
            float deckY = f.Top;
            float rearZ = f.B.center.z - f.HalfL * 0.62f;
            Vector3[] offsets =
            {
                new Vector3(-0.20f * u, 0f, 0f),
                new Vector3(-0.05f * u, 0f, -0.10f * u),
                new Vector3(-0.13f * u, 0f, 0.11f * u),
                new Vector3(-0.20f * u, 0.13f * u, 0f),
            };
            float[] sizes = { 0.16f * u, 0.12f * u, 0.10f * u, 0.09f * u };
            for (int i = 0; i < offsets.Length; i++)
            {
                float s = sizes[i];
                Vector3 pos = new Vector3(f.Cx + offsets[i].x,
                    deckY + offsets[i].y + s * 0.5f, rearZ + offsets[i].z);
                float yaw = i * 17f - 12f;
                Part(root, "Christmas_Present", PrimitiveType.Cube, pos,
                    new Vector3(s, s, s), Mat(wraps[i % wraps.Length]),
                    new Vector3(0f, yaw, 0f));
                // Ribbon cross + bow.
                Part(root, "Christmas_PresentRibbon", PrimitiveType.Cube, pos,
                    new Vector3(s * 1.02f, s * 1.02f, s * 0.24f), GoldMat,
                    new Vector3(0f, yaw, 0f));
                Part(root, "Christmas_PresentRibbon", PrimitiveType.Cube, pos,
                    new Vector3(s * 0.24f, s * 1.02f, s * 1.02f), GoldMat,
                    new Vector3(0f, yaw, 0f));
                Ball(root, "Christmas_PresentBow",
                    pos + new Vector3(0f, s * 0.58f, 0f), s * 0.34f, GoldMat);
            }
        }

        private static void BuildTree(Transform root, Frame f)
        {
            float u = f.U;
            float treeH = 0.52f * u;
            float baseY = f.Top;
            Vector3 basePos = new Vector3(f.Cx + 0.20f * u, baseY,
                f.B.center.z - f.HalfL * 0.60f);
            Part(root, "Christmas_TreeTrunk", PrimitiveType.Cylinder,
                basePos + new Vector3(0f, 0.05f * u, 0f),
                new Vector3(0.06f * u, 0.05f * u, 0.06f * u), BrownMat);
            float[] coneR = { 0.20f * u, 0.155f * u, 0.105f * u };
            float[] coneY = { 0.20f * u, 0.34f * u, 0.46f * u };
            for (int i = 0; i < 3; i++)
            {
                MeshPart(root, "Christmas_Tree", ConeMesh(),
                    basePos + new Vector3(0f, coneY[i], 0f),
                    new Vector3(coneR[i] * 2f, 0.30f * u, coneR[i] * 2f),
                    i % 2 == 0 ? GreenMat : DarkGreenMat, Vector3.zero);
                // Garland ring on each tier.
                MeshPart(root, "Christmas_TreeGarland", TorusMesh(),
                    basePos + new Vector3(0f, coneY[i] - 0.10f * u, 0f),
                    new Vector3(coneR[i] * 0.92f, coneR[i] * 0.92f, coneR[i] * 0.92f),
                    GoldMat, new Vector3(90f, 0f, 0f));
            }
            // Ornaments.
            Color[] ornamentColors =
            {
                new Color(0.90f, 0.12f, 0.18f),
                new Color(0.98f, 0.78f, 0.15f),
                new Color(0.25f, 0.50f, 1f),
                new Color(0.95f, 0.45f, 0.85f),
            };
            System.Random rng = new System.Random(2512);
            for (int i = 0; i < 14; i++)
            {
                float t = (float)rng.NextDouble();
                float y = 0.12f * u + t * (treeH - 0.16f * u);
                float radiusAtY = Mathf.Lerp(0.19f * u, 0.04f * u, t);
                float a = (float)(rng.NextDouble() * Math.PI * 2.0);
                Ball(root, "Christmas_TreeOrnament",
                    basePos + new Vector3(Mathf.Cos(a) * radiusAtY, y,
                        Mathf.Sin(a) * radiusAtY),
                    0.038f * u,
                    Mat(ornamentColors[i % ornamentColors.Length], 0.7f));
            }
            // Gold star: two crossed flattened boxes + glow ball.
            Vector3 star = basePos + new Vector3(0f, treeH + 0.07f * u, 0f);
            Part(root, "Christmas_TreeStar", PrimitiveType.Cube, star,
                new Vector3(0.035f * u, 0.16f * u, 0.035f * u), GoldMat);
            Part(root, "Christmas_TreeStar", PrimitiveType.Cube, star,
                new Vector3(0.16f * u, 0.035f * u, 0.035f * u), GoldMat);
            Part(root, "Christmas_TreeStar", PrimitiveType.Cube, star,
                new Vector3(0.035f * u, 0.035f * u, 0.16f * u), GoldMat);
            Ball(root, "Christmas_TreeStarCore", star, 0.06f * u, GoldMat);
        }

        private static void BuildBells(Transform root, Frame f,
            ChristmasAnimator animator)
        {
            float u = f.U;
            // Gold bells strung along both lower sides + front.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = f.Cx + side * (f.HalfW + 0.025f * u);
                for (int i = 0; i < 3; i++)
                {
                    float z = f.B.center.z + (i - 1) * f.HalfL * 0.55f;
                    Bell(root, new Vector3(x, f.B.min.y + f.B.size.y * 0.30f, z), u);
                }
            }
            Bell(root, new Vector3(f.Cx - 0.10f * u,
                f.B.min.y + f.B.size.y * 0.30f, f.Front + 0.03f * u), u);
            Bell(root, new Vector3(f.Cx + 0.10f * u,
                f.B.min.y + f.B.size.y * 0.30f, f.Front + 0.03f * u), u);
            animator.EnableBells();
        }

        private static void Bell(Transform root, Vector3 pos, float u)
        {
            Ball(root, "Christmas_SleighBell", pos, 0.075f * u, GoldMat);
            Part(root, "Christmas_SleighBellBand", PrimitiveType.Cube,
                pos + new Vector3(0f, -0.018f * u, 0f),
                new Vector3(0.078f * u, 0.016f * u, 0.078f * u), BrownMat);
            Ball(root, "Christmas_SleighBellTop",
                pos + new Vector3(0f, 0.045f * u, 0f), 0.032f * u, RedMat);
        }

        // ----------------------------------------------------------
        // Generated meshes (shared, built once).
        // ----------------------------------------------------------
        private static Mesh ConeMesh()
        {
            if (coneMesh != null)
            {
                return coneMesh;
            }
            // Unit cone: radius 0.5, height 1, centred, apex +Y.
            int segments = 18;
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            verts.Add(new Vector3(0f, 0.5f, 0f));   // 0 apex
            verts.Add(new Vector3(0f, -0.5f, 0f));  // 1 base centre
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, -0.5f,
                    Mathf.Sin(a) * 0.5f));
            }
            for (int i = 0; i < segments; i++)
            {
                int a = 2 + i;
                int b = 2 + (i + 1) % segments;
                tris.Add(0); tris.Add(b); tris.Add(a);
                tris.Add(1); tris.Add(a); tris.Add(b);
            }
            coneMesh = new Mesh();
            coneMesh.name = "ChristmasCone";
            coneMesh.SetVertices(verts);
            coneMesh.SetTriangles(tris, 0);
            coneMesh.RecalculateNormals();
            coneMesh.RecalculateBounds();
            return coneMesh;
        }

        private static Mesh TorusMesh()
        {
            if (torusMesh != null)
            {
                return torusMesh;
            }
            // Unit torus in the XY plane (facing +Z): major radius
            // 1, tube 0.30 — scale by the wanted ring radius.
            int major = 24;
            int minor = 10;
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            for (int i = 0; i <= major; i++)
            {
                float a = i / (float)major * Mathf.PI * 2f;
                Vector3 centre = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int j = 0; j <= minor; j++)
                {
                    float b = j / (float)minor * Mathf.PI * 2f;
                    Vector3 offset = new Vector3(
                        Mathf.Cos(a) * Mathf.Cos(b),
                        Mathf.Sin(a) * Mathf.Cos(b),
                        Mathf.Sin(b)) * 0.30f;
                    verts.Add(centre + offset);
                }
            }
            for (int i = 0; i < major; i++)
            {
                for (int j = 0; j < minor; j++)
                {
                    int a = i * (minor + 1) + j;
                    int b = a + minor + 1;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(b); tris.Add(b + 1); tris.Add(a + 1);
                }
            }
            torusMesh = new Mesh();
            torusMesh.name = "ChristmasTorus";
            torusMesh.SetVertices(verts);
            torusMesh.SetTriangles(tris, 0);
            torusMesh.RecalculateNormals();
            torusMesh.RecalculateBounds();
            return torusMesh;
        }

        private static Mesh BallMesh()
        {
            if (ballMesh != null)
            {
                return ballMesh;
            }
            // Icosphere (subdivided once, flat normals): unit
            // diameter, ~80 faces — bulbs, berries, flakes.
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            Vector3[] baseVerts =
            {
                new Vector3(-1f, t, 0f), new Vector3(1f, t, 0f),
                new Vector3(-1f, -t, 0f), new Vector3(1f, -t, 0f),
                new Vector3(0f, -1f, t), new Vector3(0f, 1f, t),
                new Vector3(0f, -1f, -t), new Vector3(0f, 1f, -t),
                new Vector3(t, 0f, -1f), new Vector3(t, 0f, 1f),
                new Vector3(-t, 0f, -1f), new Vector3(-t, 0f, 1f),
            };
            int[] faces =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 a = baseVerts[faces[i]].normalized * 0.5f;
                Vector3 b = baseVerts[faces[i + 1]].normalized * 0.5f;
                Vector3 c = baseVerts[faces[i + 2]].normalized * 0.5f;
                Vector3 ab = ((a + b) * 0.5f).normalized * 0.5f;
                Vector3 bc = ((b + c) * 0.5f).normalized * 0.5f;
                Vector3 ca = ((c + a) * 0.5f).normalized * 0.5f;
                int start = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                verts.Add(ab); verts.Add(bc); verts.Add(ca);
                tris.Add(start); tris.Add(start + 3); tris.Add(start + 5);
                tris.Add(start + 3); tris.Add(start + 1); tris.Add(start + 4);
                tris.Add(start + 5); tris.Add(start + 4); tris.Add(start + 2);
                tris.Add(start + 3); tris.Add(start + 4); tris.Add(start + 5);
            }
            ballMesh = new Mesh();
            ballMesh.name = "ChristmasBall";
            ballMesh.SetVertices(verts);
            ballMesh.SetTriangles(tris, 0);
            ballMesh.RecalculateNormals();
            ballMesh.RecalculateBounds();
            return ballMesh;
        }
    }

    /// <summary>
    /// One component per decorated vehicle: twinkles the light
    /// bulbs (four materials), drifts the pooled snowflakes, and
    /// jingles the sleigh bells while the equipped vehicle moves.
    /// No per-frame allocations; idle cost is a few float ops when
    /// only static decorations are on.
    /// </summary>
    public class ChristmasAnimator : MonoBehaviour
    {
        private readonly List<Material> twinkleMaterials = new List<Material>();
        private readonly List<Color> twinkleColors = new List<Color>();
        private Transform[] snowflakes;
        private float[] snowSpeeds;
        private float snowTopY;
        private float snowBottomY;
        private float snowDrift;
        private bool bellsEnabled;
        private AudioSource bellSource;
        private float nextJingleTime;
        private int jingleStep;
        private VehicleController controller;
        private bool controllerSearched;

        private static AudioClip jingleClip;

        public void TrackMaterial(Material material, Color baseColor)
        {
            twinkleMaterials.Add(material);
            twinkleColors.Add(baseColor);
        }

        public void SetSnow(Transform[] flakes, float[] speeds,
            float topY, float bottomY, float drift)
        {
            snowflakes = flakes;
            snowSpeeds = speeds;
            snowTopY = topY;
            snowBottomY = bottomY;
            snowDrift = drift;
        }

        public void EnableBells()
        {
            bellsEnabled = true;
            bellSource = gameObject.AddComponent<AudioSource>();
            bellSource.loop = false;
            bellSource.playOnAwake = false;
            bellSource.spatialBlend = 0f;
            bellSource.volume = 1f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }
            // Bulb twinkle: each colour pulses out of phase.
            for (int i = 0; i < twinkleMaterials.Count; i++)
            {
                float pulse = 1.35f + 0.65f * Mathf.Sin(
                    Time.time * 3.1f + i * 1.7f);
                twinkleMaterials[i].SetColor("_EmissionColor",
                    twinkleColors[i] * pulse);
            }
            // Snowfall: fall + gentle sideways drift, wrap to top.
            if (snowflakes != null)
            {
                float drift = Mathf.Sin(Time.time * 0.9f) * snowDrift * dt;
                for (int i = 0; i < snowflakes.Length; i++)
                {
                    Transform flake = snowflakes[i];
                    if (flake == null)
                    {
                        continue;
                    }
                    Vector3 pos = flake.localPosition;
                    pos.y -= snowSpeeds[i] * dt;
                    pos.x += drift * (0.5f + (i % 5) * 0.18f);
                    if (pos.y < snowBottomY)
                    {
                        pos.y = snowTopY;
                    }
                    flake.localPosition = pos;
                }
            }
            if (bellsEnabled)
            {
                UpdateBells();
            }
        }

        /// <summary>Jingle while actually moving (flying, driving
        /// or diving): faster = more frequent, capped volume,
        /// silent in the garage, on the main menu, when paused,
        /// and on preview/display builds (no controller).</summary>
        private void UpdateBells()
        {
            if (!controllerSearched)
            {
                controllerSearched = true;
                controller = GetComponentInParent<VehicleController>();
            }
            if (controller == null || bellSource == null
                || GarageUI.GarageOpen
                || (MainMenuUI.IsCreated && MainMenuUI.Instance.IsShowing)
                || AudioManager.SfxMuted)
            {
                return;
            }
            float speed = Mathf.Abs(controller.Speed);
            if (speed < 2.5f || Time.time < nextJingleTime)
            {
                return;
            }
            // ~2.2 jingles/sec at a crawl to ~5/sec at speed.
            float interval = Mathf.Clamp(9f / (speed + 6f), 0.20f, 0.45f);
            nextJingleTime = Time.time + interval;
            float volume = Mathf.Clamp(0.10f + speed * 0.004f, 0.10f, 0.30f)
                * AudioManager.SfxVolume;
            bellSource.pitch = 0.94f + (jingleStep++ % 4) * 0.045f;
            bellSource.PlayOneShot(JingleClip(), volume);
        }

        /// <summary>Synthesized sleigh-bell jingle (the AudioManager
        /// EnsureSfx pattern): three short high partials with a fast
        /// decay, 0.28 s, built once and shared.</summary>
        private static AudioClip JingleClip()
        {
            if (jingleClip != null)
            {
                return jingleClip;
            }
            int sampleRate = 22050;
            int samples = (int)(sampleRate * 0.28f);
            float[] data = new float[samples];
            float[] freqs = { 5232f, 6592f, 7840f, 10464f };
            float[] gains = { 0.50f, 0.34f, 0.24f, 0.14f };
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = Mathf.Exp(-t * 22f)
                    * (0.65f + 0.35f * Mathf.Exp(-Mathf.Abs(t - 0.07f) * 60f));
                float value = 0f;
                for (int p = 0; p < freqs.Length; p++)
                {
                    value += gains[p] * Mathf.Sin(
                        2f * Mathf.PI * freqs[p] * t + p * 1.3f);
                }
                data[i] = value * envelope * 0.55f;
            }
            jingleClip = AudioClip.Create("GroundfireSleighBells",
                samples, 1, sampleRate, false);
            jingleClip.SetData(data, 0);
            return jingleClip;
        }

        private void OnDestroy()
        {
            // Per-vehicle twinkle clones die with the set; shared
            // cached materials and the shared jingle clip stay.
            for (int i = 0; i < twinkleMaterials.Count; i++)
            {
                if (twinkleMaterials[i] != null)
                {
                    Destroy(twinkleMaterials[i]);
                }
            }
            twinkleMaterials.Clear();
            twinkleColors.Clear();
        }
    }
}
