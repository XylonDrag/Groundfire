using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Assembles a vehicle at runtime from primitives (DESIGN.md §0/§2).
    /// No vehicle prefabs: body/cabin from boxes, wheels from cylinders,
    /// flat-color URP Lit materials created in code
    /// (Shader.Find("Universal Render Pipeline/Lit") — never the Built-in
    /// "Standard" shader; retarget 2026-11-27, Unity 6 LTS + URP).
    /// Every vehicle stays well under the §13 limit of 40 meshes
    /// (v5: Duster 13, Bulwark 14, Mammoth 14, Raider 13, tracer +
    /// muzzle-flash quads excluded — those belong to VehicleWeapon and
    /// are created there).
    /// v5 theme: sleek alloy hulls, glass canopies, cyan neon trim,
    /// thruster bars and underglow (raiders: red neon). Same footprints
    /// and colliders as v4 — only materials and trim changed.
    /// No Rigidbody: the controller is transform-based (§2). One
    /// BoxCollider on the root is used by the controller's push-out
    /// collision. Android is the sole target — no desktop-only visuals.
    /// </summary>
    public static class VehicleBuilder
    {
        private static readonly Dictionary<string, Material> materialCache =
            new Dictionary<string, Material>();

        private static Material Mat(string key, Color color)
        {
            Material mat;
            if (materialCache.TryGetValue(key, out mat))
            {
                return mat;
            }

            // URP Lit (Unity 6 LTS + URP retarget, 2026-11-27). Never the
            // Built-in "Standard" shader. URP Lit uses _BaseColor (not
            // .color / _Color) and _Smoothness (not _Glossiness).
            // Pre-flight fix (P1-2): Shader.Find can return null in a
            // build if the shader was stripped (nothing references it).
            // Never pass null to new Material — it throws and kills the
            // vehicle spawn in GameManager.Start. Fall back to the
            // always-present error shader, and to null (renders pink,
            // does not throw) only if even that is missing.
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
                Debug.LogError("[VehicleBuilder] No usable shader found (URP Lit/Unlit missing — check Always Included Shaders).");
                return null;
            }
            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", 0.15f);
            mat.SetFloat("_Smoothness", 0.3f);
            materialCache[key] = mat;
            return mat;
        }

        // 2026-11-29 GRAPHICS PASS: no reflection probes exist at
        // runtime, so a high metallic reads almost BLACK (metal
        // reflects the environment, and there is none) — the Batmobile
        // at 0.9 rendered as a flat black silhouette until its
        // material was cut to 0.35 (see BatmobileMaterial). Painted
        // built-in bodies therefore use 0.35 metallic and get their
        // shine from the sun's specular on a smooth surface instead.
        // Do NOT raise any metallic here without a preview check.
        private static Material MatMetal(string key, Color color, float metallic, float smoothness)
        {
            Material mat;
            if (materialCache.TryGetValue(key, out mat))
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
                Debug.LogError("[VehicleBuilder] No usable shader found (URP Lit/Unlit missing — check Always Included Shaders).");
                return null;
            }
            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            materialCache[key] = mat;
            return mat;
        }

        /// <summary>v5: cached emissive strip material (cyan neon trim,
        /// underglow). _EMISSION is in the ShaderVariantCollection.</summary>
        private static Material MatGlow(string key, Color color)
        {
            return WorldMaterials.GetEmissive(color);
        }

        /// <summary>v5: fresh per-vehicle thruster material (NOT cached —
        /// VehicleController drives its _EmissionColor every frame for the
        /// boost/fly glow, and a shared material would light every
        /// vehicle at once).</summary>
        private static Material MatFreshGlow(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                return null;
            }
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color);
            return mat;
        }

        private static GameObject Part(GameObject parent, string name, PrimitiveType type,
            Vector3 localPos, Vector3 localScale, Material mat, Vector3 euler)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localEulerAngles = euler;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject Part(GameObject parent, string name, PrimitiveType type,
            Vector3 localPos, Vector3 localScale, Material mat)
        {
            return Part(parent, name, type, localPos, localScale, mat, Vector3.zero);
        }

        /// <summary>
        /// Wheel: a cylinder rotated so its axis lies along local X.
        /// localScale (2R, W/2, 2R) gives radius R and width W, because the
        /// stock cylinder has radius 0.5 and height 2.
        /// 2026-12-04 build #95 (Jesse): spinning wheels while driving —
        /// the wheel is a pivot (named WheelFL etc., identity rotation,
        /// positioned at the axle) with the cylinder as a "Tire" child,
        /// and a WheelInfo carrying the radius. WheelSpinner rotates the
        /// pivot about local X (the axle). Before #95 the cylinder itself
        /// was the named wheel (rotation (0,0,90°)); rotating that
        /// cylinder about X would spin it around the wrong axis (its
        /// local X is the parent's Y after the 90° Z rotation). The Tire
        /// keeps the collider the cylinder had (same shape/position), so
        /// collision behaviour is unchanged. Nothing outside this file
        /// references the wheel names, and the controller never touches
        /// them.
        /// </summary>
        private static void Wheel(GameObject parent, string name, Vector3 localPos,
            float radius, float width, Material tireMat)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent.transform, false);
            pivot.transform.localPosition = localPos;
            WheelInfo info = pivot.AddComponent<WheelInfo>();
            info.Radius = radius;
            Part(pivot, "Tire", PrimitiveType.Cylinder, Vector3.zero,
                new Vector3(radius * 2f, width * 0.5f, radius * 2f),
                tireMat, new Vector3(0f, 0f, 90f));
        }

        private static void Wheels(GameObject parent, float halfTrack, float y,
            float frontZ, float rearZ, float radius, float width, Material tireMat)
        {
            Wheel(parent, "WheelFL", new Vector3(-halfTrack, y, frontZ), radius, width, tireMat);
            Wheel(parent, "WheelFR", new Vector3(halfTrack, y, frontZ), radius, width, tireMat);
            Wheel(parent, "WheelRL", new Vector3(-halfTrack, y, rearZ), radius, width, tireMat);
            Wheel(parent, "WheelRR", new Vector3(halfTrack, y, rearZ), radius, width, tireMat);
        }

        /// <summary>
        /// 2026-11-29: underside FLIGHT exhaust — small blue emissive
        /// jets under the vehicle, visible ONLY while flying
        /// (VehicleController toggles the group on the IsFlying edge).
        /// The jets come from the vehicle's exhaustPorts hardpoints
        /// (HardpointSet.ExhaustPorts) — one jet per port, at the
        /// port's root-space position — NOT always four collider
        /// corners (Jesse, twice: "those four underside engine
        /// exhaust ports should be based on the actual geometry of
        /// the model itself" / "don't always use four underside
        /// exhaust for each model use however many makes sense for
        /// that model"). Built-ins carry measured per-vehicle ports
        /// (Hardpoints.ForVehicle); mod vehicles use mod.json
        /// exhaustPorts when present, else ports derived from the
        /// mesh's own underside (Hardpoints.DeriveExhaustFromMesh).
        /// Each jet is a short vertical cylinder, 0.2 m across x
        /// 0.12 m tall (stock cylinder is 1 m diameter x 2 m tall,
        /// axis along Y — no rotation, so the circular faces point
        /// down/up at the ground), in the same blue as the Batmobile
        /// rear exhaust (#3067C1 = 0.19, 0.40, 0.76, MatFreshGlow).
        /// The port y IS the jet centre (the port author already
        /// accounts for the floor: jet tops embed into the floor,
        /// 2026-11-30 (Jesse): REMOVED — the blue underside exhaust
        /// (four #3067C1 jets under the vehicle, visible while
        /// flying) rendered as a pale blue glow/flame under the
        /// player's vehicle (Batmobile on the beach, ships in
        /// flight). The signature stays so every call site keeps
        /// compiling; all of them are null-safe (AttachCommonComponents
        /// hands a null group to the controller, whose
        /// UpdateFlyExhaust early-returns on null; NpcAI null-checks
        /// before switching the group on). The rear turbine flame,
        /// boost flare, thruster glow and cyan underglow trim are
        /// untouched, and the Hardpoints exhaustPorts data is
        /// untouched — a future underside effect can reuse it.
        /// </summary>
        private static GameObject AddFlyExhaust(GameObject root, Vector3[] ports)
        {
            return null;
        }

        /// <summary>
        /// Rear turbine exhaust parts (see AddRearExhaustFlame).
        /// FlameBlues / FlameCores / AnchorZs are the per-nozzle
        /// lists (one plume per engine mount); the singular
        /// FlameBlue / FlameCore / AnchorZ are the FIRST plume, kept
        /// for the single-flame readers. BaseLength / CoreBaseLength
        /// are the settings-driven base lengths the controller
        /// animates from (outer plume / white-hot core). FlameMat is
        /// the transparent gradient outer-flame material (driven as
        /// FlameOuterGlow on the controller); BlueMat is the opaque
        /// nozzle-disc material (FlameBlueGlow); WhiteMat is the
        /// opaque white core disc + core flame material
        /// (FlameCoreGlow). GlowSpill stays null (removed 2026-11-30).
        /// </summary>
        public sealed class RearExhaustParts
        {
            public Transform FlameBlue;
            public Transform FlameCore;
            public System.Collections.Generic.List<Transform> FlameBlues;
            public System.Collections.Generic.List<Transform> FlameCores;
            public System.Collections.Generic.List<float> AnchorZs;
            public GameObject GlowSpill;
            public Material BlueMat;
            public Material WhiteMat;
            public Material FlameMat;
            public float AnchorZ;
            public float BaseLength;
            public float CoreBaseLength;
            public bool IsMainThruster;
        }

        private static Texture2D flameGradientTexture;

        /// <summary>GoF2 plume falloff: a 4x64 white gradient, alpha
        /// 1 at the nozzle (v=1) fading to 0 at the tip (v=0), eased
        /// (pow 1.5) so the plume holds its brightness near the nozzle
        /// and dissolves at the tail. Shared by every flame; the
        /// colour comes from the material's _BaseColor / _EmissionColor.
        /// </summary>
        private static Texture2D FlameGradientTexture()
        {
            if (flameGradientTexture != null)
            {
                return flameGradientTexture;
            }
            Texture2D tex = new Texture2D(4, 64, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 64; y++)
            {
                float v = (float)y / 63f;
                Color c = new Color(1f, 1f, 1f, Mathf.Pow(v, 1.5f));
                for (int x = 0; x < 4; x++)
                {
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            flameGradientTexture = tex;
            return tex;
        }

        private static readonly Dictionary<float, Mesh> flameMeshCache =
            new Dictionary<float, Mesh>();

        /// <summary>Open tapered tube for a flame plume (no caps —
        /// a capped cylinder leaves a visible tip disc). 16 radial
        /// segments, two rings: base (y=+1, radius 0.5, uv v=1, at the
        /// nozzle after the 90-degree X rotation) and tip (y=-1,
        /// radius 0.5 * tipFactor, uv v=0). Same 2 m local height as
        /// the stock cylinder, so the controller's SetFlameLength
        /// scale math is unchanged. Cached per tip factor; the core
        /// uses 0.05 (a near-point), the outer uses the shape's tip
        /// factor (Tapered 0.15 / Straight 1.0 / Needle 0.02 /
        /// Flared 1.4).</summary>
        private static Mesh FlameMesh(float tipFactor)
        {
            Mesh cached;
            if (flameMeshCache.TryGetValue(tipFactor, out cached) && cached != null)
            {
                return cached;
            }
            const int segments = 16;
            Vector3[] verts = new Vector3[(segments + 1) * 2];
            Vector2[] uvs = new Vector2[(segments + 1) * 2];
            Vector3[] normals = new Vector3[(segments + 1) * 2];
            int[] tris = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float a = (float)i / segments * Mathf.PI * 2f;
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                verts[i] = new Vector3(ca * 0.5f, 1f, sa * 0.5f);
                uvs[i] = new Vector2((float)i / segments, 1f);
                normals[i] = new Vector3(ca, 0f, sa);
                verts[segments + 1 + i] = new Vector3(ca * 0.5f * tipFactor, -1f, sa * 0.5f * tipFactor);
                uvs[segments + 1 + i] = new Vector2((float)i / segments, 0f);
                normals[segments + 1 + i] = new Vector3(ca, 0f, sa);
            }
            for (int i = 0; i < segments; i++)
            {
                int b0 = i;
                int b1 = i + 1;
                int t0 = segments + 1 + i;
                int t1 = segments + 1 + i + 1;
                int ti = i * 6;
                tris[ti] = b0;
                tris[ti + 1] = b1;
                tris[ti + 2] = t0;
                tris[ti + 3] = b1;
                tris[ti + 4] = t1;
                tris[ti + 5] = t0;
            }
            Mesh mesh = new Mesh();
            mesh.name = "FlameTube_" + tipFactor;
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.normals = normals;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            flameMeshCache[tipFactor] = mesh;
            return mesh;
        }

        /// <summary>Transparent GoF2 plume material: URP Lit with
        /// the gradient as _BaseMap, the flame colour as _BaseColor /
        /// _EmissionColor (2x bright), alpha blend, no depth write,
        /// double-sided (the far shell must render through the opaque
        /// white core inside it), render queue 3000. Fresh per
        /// vehicle — the controller drives its _EmissionColor every
        /// frame, and a shared material would light every vehicle
        /// at once.</summary>
        private static Material MatFlameGlow(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                return null;
            }
            Material mat = new Material(shader);
            mat.SetTexture("_BaseMap", FlameGradientTexture());
            mat.SetColor("_BaseColor", color);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 2f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            return mat;
        }

        /// <summary>
        /// 2026-12-03 (build #82 — Jesse: Firewall Runs): the
        /// exhaust flames' gradient material, for other systems
        /// that need a flame glow — the Firewall Runs wall is
        /// built from exactly this (same gradient texture, same
        /// transparent double-sided recipe), so the staged wall
        /// reads as fire from the same family as the exhausts.
        /// Fresh material per call (the caller owns it — the
        /// controller drives nothing on it, so sharing is safe
        /// here, but a fresh one keeps the exhausts' per-vehicle
        /// materials untouched).
        /// </summary>
        public static Material CreateFlameGlowMaterial(Color color)
        {
            return MatFlameGlow(color);
        }

        /// <summary>Mesh part (no primitive, no collider): a plain
        /// GameObject with a MeshFilter + MeshRenderer, used for the
        /// flame plumes (a primitive's collider would join the
        /// vehicle's compound collider at the rear). Flames never
        /// cast or receive shadows — they are a glow.</summary>
        private static GameObject PartMesh(GameObject parent, string name, Mesh mesh,
            Vector3 localPos, Vector3 localScale, Material mat, Vector3 euler)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localEulerAngles = euler;
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.mesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        /// <summary>
        /// Rear engine exhaust, GoF2 look (2026-12-01, Jesse: "the
        /// vehicle engines need to look like the gof2 engines" —
        /// Galaxy on Fire 2 HD: big bright glowing elongated
        /// red/pink flame plumes streaming from the engine nozzles,
        /// white-hot cores at the nozzles fading to pink). Replaces
        /// the 2026-11-29 splash look (short opaque blue-white
        /// turbine flame, 0.27 m base). EVERY vehicle gets one plume
        /// PER ENGINE MOUNT now (GoF2 ships have 2–9, GoF3 0–10,
        /// Space Commander 3–7); a single central flame was the old
        /// shape and read as one jet on multi-engine ships.
        ///
        /// Per nozzle, all rear-facing (cylinder axis on Z):
        ///   - NO housing bezel — REMOVED 2026-12-02 (Jesse: "get
        ///     rid of the black mesh"). The dark "ExhaustNozzle"
        ///     ring (1.35x the flame diameter, just behind the disc)
        ///     is gone; the exhaust is the glowing disc + white core
        ///     + flames only.
        ///   - glowing disc (the turbine face, in the exhaust colour)
        ///     + smaller white core disc proud of it (white-hot
        ///     centre, coloured ring).
        ///   - "FlameBlue": the outer plume — an open tapered tube
        ///     (no tip cap), the gradient texture fading it out
        ///     toward the tail, transparent, double-sided; base
        ///     length = the model's exhaust LENGTH (default 1.20 m),
        ///     radius = the model's exhaust RADIUS (or flameDiameter
        ///     / 2 when unset), taper = the model's exhaust SHAPE.
        ///   - "FlameCore": the white-hot core — an opaque tapered
        ///     tube to a near-point, 0.72x the outer length, 0.55x
        ///     the outer radius. Both built INACTIVE — the controller
        ///     shows them only while the engine works (moving /
        ///     flying / boosting), never parked in the hangar, never
        ///     while destroyed — and animates their length
        ///     (grow/flare on BOOST) from the anchor (the disc's rear
        ///     face + 0.02, so the flame fronts embed into the disc
        ///     with no z-fight).
        ///   - "ExhaustGlowSpill": REMOVED 2026-11-30 (Jesse) — the
        ///     flat additive blue quad on the road under the nozzle
        ///     read as a pale blue glow under the vehicle (and
        ///     hovered in mid-air under a flying one). GlowSpill
        ///     is null now; the flame itself is untouched.
        /// flameDiameter scales to the vehicle (Batmobile 0.45,
        /// Mammoth 0.50, Duster/DeLorean/Raider 0.40, Bulwark
        /// 0.45, mods from the collider width, clamped 0.30–0.50)
        /// and sizes the discs; the plume radius comes
        /// from the exhaust settings (default = flameDiameter / 2).
        /// The nozzle positions come from the vehicle's engineMounts
        /// hardpoint (Hardpoints.ForVehicle / ForMod — the source
        /// game's own engine positions where they exist, measured
        /// rear-nozzle positions otherwise), never a single rear
        /// centre. isMainThruster = true only for the Batmobile:
        /// its disc/core keep the names "Thruster"/"ThrusterCore"
        /// (the controller's Start() pulse finds them by name).
        /// The flame materials are ALWAYS fresh per vehicle now —
        /// the Batmobile's flame no longer shares the cyan bar
        /// materials (the bar stays cyan via ThrusterGlow; the flame
        /// is the model's exhaust colour). Returns the parts for the
        /// controller handoff (the controller is added by
        /// AttachCommonComponents, after the branches run).
        /// </summary>
        public static RearExhaustParts AddRearExhaustFlame(GameObject root,
            Vector3[] nozzlePositions, float flameDiameter,
            Material blueMat, Material whiteMat, bool isMainThruster,
            VehicleExhaustStore.VehicleExhaustSettings settings)
        {
            if (nozzlePositions == null || nozzlePositions.Length == 0)
            {
                return null;
            }
            if (settings == null)
            {
                settings = VehicleExhaustStore.DefaultSettings();
            }
            Color flameColor = settings.Color;
            if (blueMat == null)
            {
                blueMat = MatFreshGlow(flameColor);
            }
            if (whiteMat == null)
            {
                whiteMat = MatFreshGlow(Color.white);
            }
            Material flameMat = MatFlameGlow(flameColor);
            float outerLength = settings.Length;
            float coreLength = settings.Length * VehicleExhaustStore.CoreLengthRatio;
            float outerRadius = settings.Radius > 0f ? settings.Radius : flameDiameter * 0.5f;
            float coreRadius = outerRadius * VehicleExhaustStore.CoreRadiusRatio;
            Mesh outerMesh = FlameMesh(VehicleExhaustStore.TipFactor(settings.Shape));
            Mesh coreMesh = FlameMesh(0.05f);
            Vector3 eulerZ = new Vector3(90f, 0f, 0f);
            RearExhaustParts parts = new RearExhaustParts();
            parts.FlameBlues = new System.Collections.Generic.List<Transform>();
            parts.FlameCores = new System.Collections.Generic.List<Transform>();
            parts.AnchorZs = new System.Collections.Generic.List<float>();
            parts.GlowSpill = null;
            parts.BlueMat = blueMat;
            parts.WhiteMat = whiteMat;
            parts.FlameMat = flameMat;
            parts.BaseLength = outerLength;
            parts.CoreBaseLength = coreLength;
            parts.IsMainThruster = isMainThruster;
            for (int i = 0; i < nozzlePositions.Length; i++)
            {
                Vector3 nozzlePos = nozzlePositions[i];
                // 2026-12-02 (Jesse): the dark "ExhaustNozzle"
                // housing bezel is REMOVED — the exhaust is the
                // glowing disc + white core + flames only, no black
                // ring. The disc below sits at the mount point
                // (0.04 thick, half embedded in the hull), so it
                // stays flush with no nudge needed.
                // Turbine face (exhaust colour) + white-hot centre disc.
                string discName = isMainThruster ? "Thruster" : "ExhaustDisc";
                string coreName = isMainThruster ? "ThrusterCore" : "ExhaustCore";
                Part(root, discName, PrimitiveType.Cylinder, nozzlePos,
                    new Vector3(flameDiameter * 0.9f, 0.04f, flameDiameter * 0.9f),
                    blueMat, eulerZ);
                Part(root, coreName, PrimitiveType.Cylinder,
                    new Vector3(nozzlePos.x, nozzlePos.y, nozzlePos.z - 0.055f),
                    new Vector3(flameDiameter * 0.5f, 0.01f, flameDiameter * 0.5f),
                    whiteMat, eulerZ);
                // Flames, built INACTIVE (controller-owned visibility).
                float anchorZ = nozzlePos.z - 0.02f;
                GameObject flameBlue = PartMesh(root, "FlameBlue", outerMesh,
                    new Vector3(nozzlePos.x, nozzlePos.y,
                        anchorZ - outerLength * 0.5f),
                    new Vector3(outerRadius * 2f,
                        outerLength * 0.5f, outerRadius * 2f),
                    flameMat, eulerZ);
                GameObject flameCore = PartMesh(root, "FlameCore", coreMesh,
                    new Vector3(nozzlePos.x, nozzlePos.y,
                        anchorZ - coreLength * 0.5f),
                    new Vector3(coreRadius * 2f,
                        coreLength * 0.5f, coreRadius * 2f),
                    whiteMat, eulerZ);
                flameBlue.SetActive(false);
                flameCore.SetActive(false);
                parts.FlameBlues.Add(flameBlue.transform);
                parts.FlameCores.Add(flameCore.transform);
                parts.AnchorZs.Add(anchorZ);
            }
            // 2026-11-30 (Jesse): the glow pool is REMOVED with the
            // underside exhaust — the flat additive blue quad under
            // the nozzle (1.6 m across, local y 0.05) read as a pale
            // blue glow under the vehicle, and under a FLYING vehicle
            // it hovered in mid-air, where there is no road for it
            // to pool on (the "blue droplet" under ships). The rear
            // flame itself (FlameBlue / FlameCore, discs)
            // is untouched. GlowSpill stays null; the controller's
            // spill calls (SetGlowSpillActive / UpdateGlowSpillAlpha)
            // are null-safe, as are both handoff sites.
            parts.FlameBlue = parts.FlameBlues[0];
            parts.FlameCore = parts.FlameCores[0];
            parts.AnchorZ = parts.AnchorZs[0];
            return parts;
        }

        /// <summary>
        /// Shows the exhaust flames on a DISPLAY vehicle (hangar
        /// preview / Model Settings preview) at their built base
        /// length — the engine is "running" for the preview, so the
        /// GoF2 plumes are visible while the user inspects the model.
        /// The featured live vehicle stays flameless while parked
        /// (its engine is off — correct); parked bay fillers never
        /// call this. Finds every FlameBlue / FlameCore under the
        /// root by name (there is one pair per engine mount now).
        /// </summary>
        public static void ShowDisplayExhaust(GameObject root)
        {
            if (root == null)
            {
                return;
            }
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == "FlameBlue" || all[i].name == "FlameCore")
                {
                    all[i].gameObject.SetActive(true);
                }
            }
        }

        /// <summary>
        /// Builds a vehicle and returns its root GameObject, named after the
        /// vehicle ("Duster" / "Bulwark" / "Mammoth" / "DeLorean" /
        /// "Batmobile", or "Raider" for a raider). isRaider builds the raider/outlaw
        /// Humvee (build #434, SIpriv CC-BY-4.0; DESIGN.md §7 stats:
        /// top speed 30, HP 60, Light MG 6 dmg, red glow scheme).
        /// The returned root sits at the origin facing +Z; the caller
        /// (GameManager / RaiderSpawner) positions it. Player vehicles use
        /// base data here — the caller applies owned upgrades afterwards
        /// via VehicleController.SetData(data.WithUpgrades(save)).
        /// </summary>
        public static GameObject BuildVehicle(VehicleId id, bool isRaider)
        {
            return BuildVehicle(id, isRaider, false);
        }

        /// <summary>
        /// Full build. displayOnly (hangar parked ships) skips
        /// AttachCommonComponents — see BuildDisplayVehicle.
        /// </summary>
        public static GameObject BuildVehicle(VehicleId id, bool isRaider, bool displayOnly)
        {
            VehicleData data = isRaider ? VehicleData.RaiderData() : VehicleData.Get(id);
            GameObject root = new GameObject(isRaider ? "Raider" : id.ToString());
            // 2026-11-29 hardpoints: gun muzzles, missile rails,
            // turret slots and fly-exhaust ports for this vehicle
            // (measured per-vehicle defaults; see Hardpoints).
            HardpointSet hp = Hardpoints.ForVehicle(id);
            // 2026-12-01 Model Settings (Jesse): per-model hardpoint
            // overrides — FREE, PlayerPrefs, stored as BASE values
            // (see VehicleHardpointStore). The scale multiplier is
            // NOT applied to the vectors here: the mounts are root
            // children and the root scale (applied last, below)
            // scales them with the mesh. Multiplying them as well
            // would put the guns at scale^2 off the hull.
            hp = VehicleHardpointStore.GetEffective(VehicleHardpointStore.KeyFor(id), hp);
            // 2026-12-01 Model Settings (Jesse): per-model exhaust
            // settings — FREE, PlayerPrefs (see VehicleExhaustStore).
            // GoF2 defaults (yellow — Batwings red — tapered,
            // 1.20 m) when the model has no custom exhaust. Raiders
            // (built as Duster / Mammoth) read the same key as the
            // vehicle they stand in for.
            VehicleExhaustStore.VehicleExhaustSettings exhaustSettings =
                VehicleExhaustStore.GetEffective(VehicleExhaustStore.KeyFor(id),
                    VehicleExhaustStore.DefaultSettingsFor(id));

            Material tire = Mat("tire", new Color(0.08f, 0.08f, 0.08f));
            Material dark = Mat("dark", new Color(0.12f, 0.12f, 0.13f));
            // v5: sleek canopy glass (dark, glossy) shared by all vehicles.
            Material canopyGlass = MatMetal("canopyGlass", new Color(0.08f, 0.14f, 0.22f), 0.1f, 0.85f);
            // v5: neon trim (cached emissive). Cyan for player vehicles,
            // red for raiders.
            Material cyanGlow = MatGlow("cyanGlow", new Color(0.10f, 0.85f, 1.0f));
            Material redGlow = MatGlow("redGlow", new Color(0.9f, 0.1f, 0.1f));
            // v5: per-vehicle thruster material (fresh instance — the
            // controller drives its emission for the boost/fly glow).
            Material thrusterMat = null;
            // 2026-11-29 exhaust: the rear turbine flame (built
            // per branch below — every vehicle gets one now, splash
            // look) — handed to the controller after
            // AttachCommonComponents.
            RearExhaustParts rearExhaust = null;
            // 2026-11-29: underside flight-exhaust group (four blue
            // corner jets, flying-only) — built per branch below,
            // handed to the controller in AttachCommonComponents.
            GameObject flyExhaust = null;

            float frontZ;
            if (isRaider)
            {
                // Build #434 (Jesse): the red coded outlaw buggy
                // is replaced by the Low poly Humvee by SIpriv
                // (CC-BY-4.0, supplied by Jesse; credit + link
                // in CreditsUI). Nose +Z (hood/gun forward),
                // up +Y, centred at origin; OBJ bounds
                // 1068.02 x 980.69 x 1994.44, scale 0.00280780
                // makes it 5.6 m long x 3.00 m wide (mirrors)
                // x 2.75 m tall (antenna; roof ~2.19 m), child
                // offset +1.377 m puts the tyre contact patches
                // on y = 0. Red glow strips / underglow /
                // thruster bar / rear flame kept so outlaws
                // still read hostile at a glance.
                frontZ = 2.8f;
                Mesh humveeMesh = Resources.Load<Mesh>("RaiderHumvee/RaiderHumvee");
                if (humveeMesh != null)
                {
                    GameObject body = new GameObject("Body");
                    body.transform.SetParent(root.transform, false);
                    body.transform.localPosition = new Vector3(0f, 1.377f, 0f);
                    body.transform.localScale = new Vector3(0.00280780f, 0.00280780f, 0.00280780f);
                    MeshFilter filter = body.AddComponent<MeshFilter>();
                    filter.mesh = humveeMesh;
                    MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = DownloadedMaterial377("RaiderHumvee", "RaiderHumvee");
                }
                else
                {
                    Debug.LogError("[VehicleBuilder] RaiderHumvee mesh not found at Resources/RaiderHumvee — fallback body.");
                    Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 1.10f, 0f),
                        new Vector3(2.62f, 2.20f, 5.6f),
                        MatMetal("raiderHumveeFallback", new Color(0.35f, 0.33f, 0.22f), 0.35f, 0.5f));
                }
                // Red neon side strips + underglow (outlaw mark).
                Part(root, "GlowStripL", PrimitiveType.Cube, new Vector3(-1.32f, 0.75f, 0f),
                    new Vector3(0.06f, 0.1f, 4.6f), redGlow);
                Part(root, "GlowStripR", PrimitiveType.Cube, new Vector3(1.32f, 0.75f, 0f),
                    new Vector3(0.06f, 0.1f, 4.6f), redGlow);
                Part(root, "Underglow", PrimitiveType.Cube, new Vector3(0f, 0.42f, 0f),
                    new Vector3(2.0f, 0.06f, 4.6f), redGlow);
                thrusterMat = MatFreshGlow(new Color(0.9f, 0.1f, 0.1f));
                Part(root, "Thruster", PrimitiveType.Cube, new Vector3(0f, 0.9f, -2.82f),
                    new Vector3(2.2f, 0.18f, 0.15f), thrusterMat);
                rearExhaust = AddRearExhaustFlame(root,
                    new Vector3[] { new Vector3(0f, 0.9f, -2.85f) },
                    0.40f, null, null, false, exhaustSettings);
                AddCollider(root, new Vector3(0f, 1.10f, 0f), new Vector3(2.62f, 2.20f, 5.6f));
            }
            else if (id == VehicleId.Duster)
            {
                frontZ = 2.25f;
                // v5: silver-cyan alloy hull, glass canopy (replaces the
                // open seat + roll bars), cyan neon trim, thruster bar,
                // underglow. Same footprint and collider as before.
                Material body = MatMetal("dusterBody", new Color(0.72f, 0.78f, 0.85f), 0.35f, 0.65f);
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(2.0f, 0.5f, 4.2f), body);
                Part(root, "Nose", PrimitiveType.Cube, new Vector3(0f, 0.7f, 2.0f),
                    new Vector3(1.6f, 0.35f, 0.8f), body);
                Part(root, "Canopy", PrimitiveType.Cube, new Vector3(0f, 1.3f, -0.3f),
                    new Vector3(1.4f, 0.5f, 1.6f), canopyGlass);
                Part(root, "Bumper", PrimitiveType.Cube, new Vector3(0f, 0.55f, 2.25f),
                    new Vector3(2.0f, 0.25f, 0.25f), dark);
                Part(root, "Spoiler", PrimitiveType.Cube, new Vector3(0f, 1.35f, -2.0f),
                    new Vector3(1.8f, 0.08f, 0.5f), body);
                Part(root, "GlowStripL", PrimitiveType.Cube, new Vector3(-1.02f, 0.85f, 0f),
                    new Vector3(0.06f, 0.1f, 3.6f), cyanGlow);
                Part(root, "GlowStripR", PrimitiveType.Cube, new Vector3(1.02f, 0.85f, 0f),
                    new Vector3(0.06f, 0.1f, 3.6f), cyanGlow);
                Part(root, "Underglow", PrimitiveType.Cube, new Vector3(0f, 0.42f, 0f),
                    new Vector3(1.6f, 0.06f, 3.6f), cyanGlow);
                thrusterMat = MatFreshGlow(new Color(0.10f, 0.85f, 1.0f));
                Part(root, "Thruster", PrimitiveType.Cube, new Vector3(0f, 0.9f, -2.15f),
                    new Vector3(1.6f, 0.18f, 0.15f), thrusterMat);
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.40f, null, null, false, exhaustSettings);
                Wheels(root, 0.95f, 0.45f, 1.35f, -1.35f, 0.45f, 0.35f, tire);
                AddCollider(root, new Vector3(0f, 1.0f, 0f), new Vector3(2.1f, 1.7f, 4.5f));
            }
            else if (id == VehicleId.Bulwark)
            {
                frontZ = 3.15f;
                // v5: gunmetal hull, glass windshield, cyan neon trim on
                // the cargo bed, thruster bar, underglow.
                Material body = MatMetal("bulwarkBody", new Color(0.28f, 0.30f, 0.34f), 0.35f, 0.6f);
                Part(root, "CargoBed", PrimitiveType.Cube, new Vector3(0f, 1.0f, -1.2f),
                    new Vector3(2.2f, 0.9f, 3.0f), body);
                Part(root, "Cab", PrimitiveType.Cube, new Vector3(0f, 1.35f, 1.6f),
                    new Vector3(2.2f, 1.3f, 1.6f), body);
                Part(root, "Hood", PrimitiveType.Cube, new Vector3(0f, 0.95f, 2.6f),
                    new Vector3(2.0f, 0.6f, 1.0f), body);
                Part(root, "Windshield", PrimitiveType.Cube, new Vector3(0f, 1.7f, 2.35f),
                    new Vector3(2.0f, 0.7f, 0.1f), canopyGlass);
                Part(root, "Roof", PrimitiveType.Cube, new Vector3(0f, 2.05f, 1.6f),
                    new Vector3(2.2f, 0.12f, 1.6f), body);
                Part(root, "Bumper", PrimitiveType.Cube, new Vector3(0f, 0.6f, 3.15f),
                    new Vector3(2.3f, 0.3f, 0.3f), dark);
                Part(root, "Exhaust", PrimitiveType.Cylinder, new Vector3(1.0f, 1.6f, -2.6f),
                    new Vector3(0.3f, 0.9f, 0.3f), dark);
                Part(root, "GlowStripL", PrimitiveType.Cube, new Vector3(-1.12f, 1.15f, -1.2f),
                    new Vector3(0.06f, 0.1f, 2.8f), cyanGlow);
                Part(root, "GlowStripR", PrimitiveType.Cube, new Vector3(1.12f, 1.15f, -1.2f),
                    new Vector3(0.06f, 0.1f, 2.8f), cyanGlow);
                Part(root, "Underglow", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f),
                    new Vector3(1.8f, 0.06f, 5.0f), cyanGlow);
                thrusterMat = MatFreshGlow(new Color(0.10f, 0.85f, 1.0f));
                Part(root, "Thruster", PrimitiveType.Cube, new Vector3(0f, 0.9f, -2.75f),
                    new Vector3(1.8f, 0.18f, 0.15f), thrusterMat);
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.45f, null, null, false, exhaustSettings);
                Wheels(root, 1.05f, 0.55f, 1.8f, -1.8f, 0.55f, 0.4f, tire);
                AddCollider(root, new Vector3(0f, 1.1f, 0f), new Vector3(2.3f, 1.9f, 5.9f));
            }
            else if (id == VehicleId.DeLorean)
            {
                frontZ = 2.1f;
                // 2026-11-28: 1985 DeLorean DMC-12 Time Machine (BTTF 1).
                // Imported mesh: 376,069 verts / 461,595 tris (NOT decimated —
                // heavy for a phone; Jesse judges by phone test). Nose +Z,
                // up +Y, centred at origin; bounds X 891.06 x Y 578.72 x
                // Z 1994.44 in source units. Scale 0.00210585 makes it
                // 4.2 m long (1.876 m wide x 1.219 m high); child offset
                // +0.6093 m puts the lowest point (tyre contact patches,
                // -289.36 source units) on y = 0. No thruster bar on the
                // mesh — ThrusterGlow stays null (VehicleController is
                // null-safe there). No separate wheel objects in the
                // source mesh, so no WheelFL/FR/RL/RR children.
                Mesh deloreanMesh = Resources.Load<Mesh>("DeLorean/DeLorean");
                if (deloreanMesh != null)
                {
                    GameObject body = new GameObject("Body");
                    body.transform.SetParent(root.transform, false);
                    body.transform.localPosition = new Vector3(0f, 0.6093f, 0f);
                    body.transform.localScale = new Vector3(0.00210585f, 0.00210585f, 0.00210585f);
                    MeshFilter filter = body.AddComponent<MeshFilter>();
                    filter.mesh = deloreanMesh;
                    MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = DeLoreanMaterial();
                }
                else
                {
                    // Imported mesh missing (e.g. Resources import failed):
                    // fall back to a plain box body so the vehicle still
                    // spawns and drives instead of crashing the spawn.
                    Debug.LogError("[VehicleBuilder] DeLorean mesh not found at Resources/DeLorean/DeLorean — using fallback body.");
                    Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                        new Vector3(1.9f, 0.5f, 4.2f),
                        MatMetal("deloreanFallbackBody", new Color(0.72f, 0.78f, 0.85f), 0.35f, 0.5f));
                }
                // Footprint of the scaled mesh: 1.876 m wide x 4.2 m long,
                // 1.219 m tall; collider centre y 0.65 covers body + roof.
                AddCollider(root, new Vector3(0f, 0.65f, 0f), new Vector3(1.9f, 1.3f, 4.3f));
                // 2026-11-29 splash look: rear turbine flame — the
                // DeLorean has no thruster bar, so this IS its rear
                // exhaust now (nozzle at the rear centre, engine
                // hardpoint (0, 0.6, -2.1)).
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.40f, null, null, false, exhaustSettings);
            }
            else if (id == VehicleId.Batmobile)
            {
                frontZ = 2.845f;
                // 2026-11-29: 1989 Batmobile — the starter vehicle.
                // Imported mesh: 195,259 verts / 356,908 tris (NOT
                // decimated — heavy for a phone; Jesse judges by phone
                // test). Nose +Z, up +Y, centred at origin; bounds
                // X 800.96 x Y 469.33 x Z 1994.44 in source units.
                // Scale 0.002853 makes it 5.690 m long (2.285 m wide x
                // 1.339 m high — the car's real ~5.7 m length); child
                // offset +0.6695 m puts the lowest point (tyre contact
                // patches, -234.665 source units) on y = 0. No separate
                // wheel objects in the source mesh, so no
                // WheelFL/FR/RL/RR children.
                // 2026-11-29 fix2: BLUE engine exhaust as a DISC, in
                // Jesse's exact blue from his screenshot (#3067C1) —
                // a rear-facing disc on the round central turbine
                // housing at the rear centre, below where the fix1
                // bar was. The housing face was measured from the
                // Batmobile OBJ: rearmost z -2.677 m, y 0.18..0.52 m
                // (centre y 0.35 m), so the disc sits ON it: centre
                // (0, 0.35, -2.70), diameter 0.4 m, thickness 0.1 m,
                // protruding 0.07 m behind the housing face. Cylinder
                // rotated 90 deg about X so its circular faces point
                // along Z (rear-facing). MatFreshGlow #3067C1
                // (0.19, 0.40, 0.76). Passed to AttachCommonComponents
                // so VehicleController drives its brightness (bright
                // on boost, medium otherwise).
                Mesh batmobileMesh = Resources.Load<Mesh>("Batmobile/Batmobile");
                if (batmobileMesh != null)
                {
                    GameObject body = new GameObject("Body");
                    body.transform.SetParent(root.transform, false);
                    body.transform.localPosition = new Vector3(0f, 0.6695f, 0f);
                    body.transform.localScale = new Vector3(0.002853f, 0.002853f, 0.002853f);
                    MeshFilter filter = body.AddComponent<MeshFilter>();
                    filter.mesh = batmobileMesh;
                    MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = BatmobileMaterial();
                }
                else
                {
                    // Imported mesh missing (e.g. Resources import failed):
                    // fall back to a plain box body so the vehicle still
                    // spawns and drives instead of crashing the spawn.
                    Debug.LogError("[VehicleBuilder] Batmobile mesh not found at Resources/Batmobile/Batmobile — using fallback body.");
                    Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                        new Vector3(2.29f, 0.5f, 5.7f),
                        MatMetal("batmobileFallbackBody", new Color(0.05f, 0.05f, 0.06f), 0.35f, 0.5f));
                }
                // Footprint of the scaled mesh: 2.285 m wide x 5.690 m
                // long, 1.339 m tall; collider centre y 0.67 covers
                // body + roof.
                AddCollider(root, new Vector3(0f, 0.67f, 0f), new Vector3(2.29f, 1.34f, 5.7f));
                // 2026-12-01 GoF2 look: the Batmobile has no
                // thruster bar (its "Thruster" is the rear disc),
                // and its flame uses fresh materials now — so no
                // bar materials are created here any more.
                // 2026-11-29 splash look: the round rear turbine
                // nozzle on the central housing (rearmost z -2.677 m,
                // centre y 0.35 m, measured from the Batmobile OBJ)
                // — dark bezel + glowing blue disc + white-hot core
                // + bigger flames (0.45 m outer / 0.25 m core, up
                // from 0.30 / 0.15) + a glow pool on the road. The
                // disc keeps the name "Thruster" (and the core
                // "ThrusterCore") so the controller's Start() pulse
                // still finds them. The flame materials are fresh
                // now (2026-12-01 GoF2 look) — the flame no longer
                // shares the cyan bar materials; the bar stays cyan
                // via ThrusterGlow and the flame is the model's
                // exhaust colour at the settings length.
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.45f, null, null, true, exhaustSettings);
            }
            else if (id == VehicleId.Tumbler)
            {
                frontZ = 2.31f;
                // 2026-12-02 build #51: Dark Knight Tumbler Batmobile —
                // Sketchfab "Batmobile-The Dark Knight Tumbler" by
                // Gravity Jack (CC-BY-4.0). Imported mesh: 5,742 verts
                // / 10,118 tris (NOT decimated — light for a phone).
                // Nose +Z, up +Y, centred at origin; bounds
                // X 1225.25 x Y 710.34 x Z 1994.44 in source units.
                // Scale 0.00231643 makes it 4.62 m long (2.838 m wide
                // x 1.645 m high — the movie Tumbler's ~4.6 m length);
                // child offset +0.8227 m puts the lowest point (tyre
                // contact patches, -355.171 source units) on y = 0.
                // No separate wheel objects in the source mesh, so no
                // WheelFL/FR/RL/RR children. No thruster bar — the
                // rear jet nozzle is part of the mesh, and the rear
                // flame sits on it (engine mount (0, 0.75, -2.26),
                // measured from the OBJ). Exhaust is the yellow
                // default (DefaultColorFor: only the 1989 Batmobile
                // is blue, Batwings red) — isMainThruster stays false
                // (true is Batmobile-only: the disc is named
                // "ExhaustDisc"/"ExhaustCore" here).
                Mesh tumblerMesh = Resources.Load<Mesh>("Tumbler/Tumbler");
                if (tumblerMesh != null)
                {
                    GameObject body = new GameObject("Body");
                    body.transform.SetParent(root.transform, false);
                    body.transform.localPosition = new Vector3(0f, 0.8227f, 0f);
                    body.transform.localScale = new Vector3(0.00231643f, 0.00231643f, 0.00231643f);
                    MeshFilter filter = body.AddComponent<MeshFilter>();
                    filter.mesh = tumblerMesh;
                    MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = TumblerMaterial();
                }
                else
                {
                    // Imported mesh missing (e.g. Resources import failed):
                    // fall back to a plain box body so the vehicle still
                    // spawns and drives instead of crashing the spawn.
                    Debug.LogError("[VehicleBuilder] Tumbler mesh not found at Resources/Tumbler/Tumbler — using fallback body.");
                    Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                        new Vector3(2.84f, 0.5f, 4.62f),
                        MatMetal("tumblerFallbackBody", new Color(0.05f, 0.05f, 0.06f), 0.35f, 0.5f));
                }
                // Footprint of the scaled mesh: 2.838 m wide x 4.62 m
                // long, 1.645 m tall; collider centre y 0.82 covers
                // body + roof.
                AddCollider(root, new Vector3(0f, 0.82f, 0f), new Vector3(2.84f, 1.65f, 4.62f));
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.50f, null, null, false, exhaustSettings);
            }
            else if (id == VehicleId.RoboCopCar)
            {
                frontZ = 2.40f;
                // 2026-12-10 build #323: RoboCop Car — the 1986 Ford
                // Taurus police cruiser from RoboCop (1987). Imported
                // mesh: 52,439 verts / 79,957 tris (43 degenerate
                // dropped). Nose +Z, up +Y, centred at origin;
                // bounds X 882.85 x Y 873.11 x Z 1994.44 in source
                // units. Scale 0.00240668 makes it 4.80 m long
                // (2.125 m wide x 2.101 m high — the 1986 Taurus's
                // ~4.8 m length); child offset +1.0507 m puts the
                // lowest point (tyre contact patches, -436.55 source
                // units) on y = 0. No separate wheel objects in the
                // source mesh, so no WheelFL/FR/RL/RR children. No
                // thruster bar — the rear exhaust is part of the
                // mesh, and the rear flame sits on it (engine mount
                // (0, 0.30, -2.35), measured from the OBJ). Exhaust
                // is the yellow default (DefaultColorFor: only the
                // 1989 Batmobile is blue, Batwings red) — isMainThruster
                // stays false (true is Batmobile-only).
                Mesh roboCopMesh = Resources.Load<Mesh>("RoboCopCar/RoboCopCar");
                if (roboCopMesh != null)
                {
                    GameObject body = new GameObject("Body");
                    body.transform.SetParent(root.transform, false);
                    body.transform.localPosition = new Vector3(0f, 1.0507f, 0f);
                    body.transform.localScale = new Vector3(0.00240668f, 0.00240668f, 0.00240668f);
                    MeshFilter filter = body.AddComponent<MeshFilter>();
                    filter.mesh = roboCopMesh;
                    MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = RoboCopCarMaterial();
                }
                else
                {
                    // Imported mesh missing (e.g. Resources import failed):
                    // fall back to a plain box body so the vehicle still
                    // spawns and drives instead of crashing the spawn.
                    Debug.LogError("[VehicleBuilder] RoboCop Car mesh not found at Resources/RoboCopCar/RoboCopCar — using fallback body.");
                    Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 1.05f, 0f),
                        new Vector3(2.13f, 0.5f, 4.80f),
                        MatMetal("roboCopFallbackBody", new Color(0.05f, 0.05f, 0.06f), 0.35f, 0.5f));
                }
                // Footprint of the scaled mesh: 2.125 m wide x 4.80 m
                // long, 2.101 m tall; collider centre y 1.05 covers
                // body + roof + light bar.
                AddCollider(root, new Vector3(0f, 1.05f, 0f), new Vector3(2.13f, 2.10f, 4.80f));
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.50f, null, null, false, exhaustSettings);
            }
            else if (id == VehicleId.IronMan)
            {
                frontZ = 3.425f;
                // 2026-12-11 build #364: Iron Man — Jesse's red-arm
                // repaint conversion (2026-11-11), prone flying
                // pose, gold faceplate +Z, feet -Z. Imported mesh:
                // 164,455 verts / 142,841 tris. Nose +Z, up +Y,
                // centred at origin; bounds X 873.86 x Y 577.06 x
                // Z 1994.44 in source units. Scale 0.00343454 makes
                // it 6.85 m long — the minimum vehicle length
                // exactly (3.00 m wide x 1.98 m high); child offset
                // +0.991 m puts the lowest point (hands/underside,
                // -288.53 source units) on y = 0. No thruster bar —
                // the boot repulsors are part of the mesh, and the
                // rear flames sit on them (engine mounts
                // (+/-0.30, 0.40, -3.40), measured from the OBJ).
                // Exhaust is the yellow default (DefaultColorFor:
                // only the 1989 Batmobile is blue, Batwings red).
                Mesh ironManMesh = Resources.Load<Mesh>("IronMan/IronMan");
                if (ironManMesh != null)
                {
                    GameObject body = new GameObject("Body");
                    body.transform.SetParent(root.transform, false);
                    body.transform.localPosition = new Vector3(0f, 0.991f, 0f);
                    body.transform.localScale = new Vector3(0.00343454f, 0.00343454f, 0.00343454f);
                    MeshFilter filter = body.AddComponent<MeshFilter>();
                    filter.mesh = ironManMesh;
                    MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = IronManMaterial();
                }
                else
                {
                    // Imported mesh missing (e.g. Resources import failed):
                    // fall back to a plain box body so the vehicle still
                    // spawns and flies instead of crashing the spawn.
                    Debug.LogError("[VehicleBuilder] Iron Man mesh not found at Resources/IronMan/IronMan — using fallback body.");
                    Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.99f, 0f),
                        new Vector3(3.00f, 0.5f, 6.85f),
                        MatMetal("ironManFallbackBody", new Color(0.45f, 0.05f, 0.05f), 0.35f, 0.5f));
                }
                // Footprint of the scaled mesh: 3.00 m wide x 6.85 m
                // long, 1.98 m tall; collider centre y 0.99 covers
                // hands to back.
                AddCollider(root, new Vector3(0f, 0.99f, 0f), new Vector3(3.00f, 1.98f, 6.85f));
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.50f, null, null, false, exhaustSettings);
            }
            else if (id == VehicleId.Ornithopter)
            {
                frontZ = 6.0f;
                // 2026-12-13 build #382 (v374): Atreides
                // Ornithopter — Sketchfab by narchl (CC-BY-4.0).
                // Imported mesh: 88,314 verts / 43,953 tris (NOT
                // decimated — hi-poly rule; the 48 MB GLB was
                // 72 textures, baked to one 2048 atlas). Nose
                // +Z, up +Y, centred at origin; bounds X
                // 3959.71 (wingspan) x Y 597.69 x Z 1994.44 in
                // source units. Scale 0.00601671 makes it
                // 12.00 m long (23.82 m wingspan x 3.60 m
                // high); child offset +1.798 m puts the lowest
                // point (feet) on y = 0. No thruster bar — the
                // rear flames sit at the tail root (engine
                // mounts (+/-0.60, 2.20, -2.80), computed).
                // Exhaust is the yellow default. Collider is
                // BODY-only (2.20 m wide): a full-span collider
                // would block hangars/doors; wings pass through
                // (flagged for Jesse).
                Mesh ornithopterMesh = Resources.Load<Mesh>("Ornithopter/Ornithopter");
                if (ornithopterMesh != null)
                {
                    GameObject body = new GameObject("Body");
                    body.transform.SetParent(root.transform, false);
                    body.transform.localPosition = new Vector3(0f, 1.798f, 0f);
                    body.transform.localScale = new Vector3(0.00601671f, 0.00601671f, 0.00601671f);
                    MeshFilter filter = body.AddComponent<MeshFilter>();
                    filter.mesh = ornithopterMesh;
                    MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = OrnithopterMaterial();
                }
                else
                {
                    Debug.LogError("[VehicleBuilder] Ornithopter mesh not found at Resources/Ornithopter/Ornithopter — using fallback body.");
                    Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 1.80f, 0f),
                        new Vector3(2.20f, 1.20f, 12.00f),
                        MatMetal("ornithopterFallbackBody", new Color(0.25f, 0.28f, 0.18f), 0.35f, 0.5f));
                }
                AddCollider(root, new Vector3(0f, 1.80f, 0f), new Vector3(2.20f, 3.60f, 12.00f));
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.60f, null, null, false, exhaustSettings);
            }
            else if (id == VehicleId.Ecto1)
            {
                frontZ = 3.425f;
                // 2026-12-13 build #383 (v375): Ghostbusters
                // Ecto-1 — Sketchfab by -X-ScornGames
                // (CC-BY-4.0). Imported mesh: 81,893 verts /
                // 149,999 tris (decimated from the source's
                // 1,478,466 tris — excessive for a car; single
                // 4096 diffuse slimmed to 2048). Nose +Z, up
                // +Y, centred at origin; bounds X 907.91 x Y
                // 1094.00 x Z 1994.44 in source units. Scale
                // 0.00343454 makes it 6.85 m long (3.12 m wide
                // x 3.76 m high incl. roof dish — the source
                // model is stylised/chunky vs the real car);
                // child offset +1.879 m puts the lowest point
                // (tyres) on y = 0. Collider is BODY-height
                // only (2.44 m roof): a full-height collider
                // would let the roof dish block hangar doors;
                // the dish passes through (flagged for Jesse).
                Mesh ecto1Mesh = Resources.Load<Mesh>("Ecto1/Ecto1");
                if (ecto1Mesh != null)
                {
                    GameObject body = new GameObject("Body");
                    body.transform.SetParent(root.transform, false);
                    body.transform.localPosition = new Vector3(0f, 1.879f, 0f);
                    body.transform.localScale = new Vector3(0.00343454f, 0.00343454f, 0.00343454f);
                    MeshFilter filter = body.AddComponent<MeshFilter>();
                    filter.mesh = ecto1Mesh;
                    MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = Ecto1Material();
                }
                else
                {
                    Debug.LogError("[VehicleBuilder] Ecto1 mesh not found at Resources/Ecto1/Ecto1 — using fallback body.");
                    Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 1.22f, 0f),
                        new Vector3(3.12f, 2.44f, 6.85f),
                        MatMetal("ecto1FallbackBody", new Color(0.85f, 0.85f, 0.82f), 0.35f, 0.5f));
                }
                AddCollider(root, new Vector3(0f, 1.22f, 0f), new Vector3(3.12f, 2.44f, 6.85f));
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.50f, null, null, false, exhaustSettings);
            }
            else if (id == VehicleId.Cybertruck)
            {
                frontZ = 3.425f;
                // 2026-12-14 build #384 (v376): Cybertruck —
                // Sketchfab by sumitsvlv (CC-BY-4.0). Imported
                // mesh: 35,452 verts / 26,990 tris (not decimated
                // — already light; the source has NO textures, so
                // its 8 flat material base colours are baked into
                // a single 1024x512 diffuse atlas, light bars at
                // their emissive colour). Nose +Z (white front
                // light bar), up +Y, centred at origin; bounds
                // X 757.79 x Y 640.72 x Z 1994.44 in source units.
                // Scale 0.00343454 makes it 6.85 m long (2.60 m
                // wide x 2.20 m high); child offset +1.100 m puts
                // the lowest point (tyres) on y = 0. Source
                // normals kept, so the angular facets stay hard.
                Mesh cybertruckMesh = Resources.Load<Mesh>("Cybertruck/Cybertruck");
                if (cybertruckMesh != null)
                {
                    GameObject body = new GameObject("Body");
                    body.transform.SetParent(root.transform, false);
                    body.transform.localPosition = new Vector3(0f, 1.100f, 0f);
                    body.transform.localScale = new Vector3(0.00343454f, 0.00343454f, 0.00343454f);
                    MeshFilter filter = body.AddComponent<MeshFilter>();
                    filter.mesh = cybertruckMesh;
                    MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = CybertruckMaterial();
                }
                else
                {
                    Debug.LogError("[VehicleBuilder] Cybertruck mesh not found at Resources/Cybertruck/Cybertruck — using fallback body.");
                    Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 1.10f, 0f),
                        new Vector3(2.60f, 2.20f, 6.85f),
                        MatMetal("cybertruckFallbackBody", new Color(0.48f, 0.47f, 0.45f), 0.35f, 0.5f));
                }
                AddCollider(root, new Vector3(0f, 1.10f, 0f), new Vector3(2.60f, 2.20f, 6.85f));
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.50f, null, null, false, exhaustSettings);
            }
            else if (id == VehicleId.MysteryMachine)
            {
                frontZ = 3.425f;
                // 2026-12-14 build #385 (v377): Mystery Machine by zairiq-zairiq-123-pixar-cars-bfdi CC-BY-4.0.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "MysteryMachine", "MysteryMachine",
                    0.00343454f, 2.195f, 3.02f, 4.39f, 6.85f, exhaustSettings);
            }
            else if (id == VehicleId.JurassicJeep)
            {
                frontZ = 3.425f;
                // 2026-12-14 build #385 (v377): Jurassic Park Jeep by Zorg_Sinister CC-BY-4.0.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "JurassicJeep", "JurassicJeep",
                    0.00343454f, 1.850f, 3.28f, 3.70f, 6.85f, exhaustSettings);
            }
            else if (id == VehicleId.JurassicExplorer)
            {
                frontZ = 3.425f;
                // 2026-12-14 build #385 (v377): Jurassic Park Explorer by Zorg_Sinister CC-BY-4.0.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "JurassicExplorer", "JurassicExplorer",
                    0.00343454f, 1.405f, 3.06f, 2.81f, 6.85f, exhaustSettings);
            }
            else if (id == VehicleId.HummerH2Limo)
            {
                frontZ = 5.000f;
                // 2026-12-14 build #385 (v377): GMC Hummer H2 Limo by maregajavier CC-BY-4.0.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "HummerH2Limo", "HummerH2Limo",
                    0.00501393f, 0.995f, 2.18f, 1.99f, 10.00f, exhaustSettings);
            }
            else if (id == VehicleId.HummerH2)
            {
                frontZ = 3.425f;
                // 2026-12-14 build #385 (v377): 2002 Hummer H2 by zairiq-zairiq-123-pixar-cars-bfdi CC-BY-4.0.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "HummerH2", "HummerH2",
                    0.00343454f, 1.400f, 3.78f, 2.80f, 6.85f, exhaustSettings);
            }
            else if (id == VehicleId.CybertruckVariant)
            {
                frontZ = 3.425f;
                // 2026-12-14 build #385 (v377): Cybertruck Variant by sumitsvlv CC-BY-4.0.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "Cybertruck", "CybertruckVariant",
                    0.00343454f, 1.100f, 2.60f, 2.20f, 6.85f, exhaustSettings);
            }
            else if (id == VehicleId.GadgetMobile1)
            {
                frontZ = 3.425f;
                // 2026-12-14 build #386 (v378): Inspector Gadget Mobile 1 by Snowy1225 CC-BY-NC-ND-4.0.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "GadgetMobile1", "GadgetMobile1",
                    0.00343454f, 1.615f, 3.50f, 3.23f, 6.85f, exhaustSettings);
            }
            else if (id == VehicleId.GadgetMobile2)
            {
                frontZ = 3.425f;
                // 2026-12-14 build #386 (v378): Inspector Gadget Mobile 2 by Snowy1225 CC-BY-NC-ND-4.0.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "GadgetMobile2", "GadgetMobile2",
                    0.00343454f, 1.005f, 2.59f, 2.01f, 6.85f, exhaustSettings);
            }
            else if (id == VehicleId.AlienFighterID4)
            {
                frontZ = 7.500f;
                // 2026-12-14 build #387 (v379): Independence Day alien fighter supplied by Jesse; mesh rotated 180 Y build #388 (flew backwards).
                rearExhaust = BuildDownloadedVehicle377(root, hp, "AlienFighterID4", "AlienFighterID4",
                    0.00752090f, 2.495f, 14.27f, 4.99f, 15.00f, exhaustSettings);
            }
            else if (id == VehicleId.CityDestroyerID4)
            {
                frontZ = 3750.000f;
                // 2026-12-14 build #388 (v380): Independence Day City Destroyer supplied by Jesse, underside texture supplied by Jesse.
                // Build #389 (381, Jesse: "Make the scale of the City
                // destroyer 10x"): staged size x10 — 300.2 m wide x
                // 14.2 m tall x 300 m long (was 30.02 x 1.42 x 30).
                // Build #390 (382, Jesse: "Make city destroyer 5x
                // scale again"): x5 more — 1501 m wide x 71 m tall
                // x 1500 m long. Builder scale, ground offset,
                // collider dims and frontZ all x5; hardpoints x5
                // in Hardpoints.cs; base length 1500 in
                // VehicleScale.cs. Exhaust flame diameter 25.0 m
                // so the discs stay proportional to the hull.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "CityDestroyerID4", "CityDestroyerID4",
                    3.76044500f, 177.500f, 7505.00f, 355.00f, 7500.00f, exhaustSettings, 125.0f);
            }
            else if (id == VehicleId.DuneHarvester)
            {
                frontZ = 18.000f;
                // 2026-12-14 build #389 (v381): Dune harvester supplied by Jesse (no author in GLB metadata). Intake arm nose +Z, domed hull aft, mast over arm root.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "DuneHarvester", "DuneHarvester",
                    0.01805014f, 8.103f, 29.87f, 16.21f, 36.00f, exhaustSettings);
            }
            else if (id == VehicleId.N8FlyingCar)
            {
                frontZ = 3.425f;
                rearExhaust = BuildDownloadedVehicle377(root, hp, "N8FlyingCar", "N8FlyingCar", 0.00343454f, 0.650f, 2.96f, 1.30f, 6.85f, exhaustSettings);
            }
            else if (id == VehicleId.MenInBlackFlyingCar)
            {
                frontZ = 3.425f;
                // 2026-12-15 build #393 (v385): MIB flying car supplied by Jesse (no author in GLB metadata). Headlights nose +Z, twin blue jets aft.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "MenInBlackFlyingCar", "MenInBlackFlyingCar", 0.00343454f, 1.083f, 2.45f, 2.17f, 6.85f, exhaustSettings);
            }
            else if (id == VehicleId.ArmageddonShuttle)
            {
                frontZ = 15.000f;
                // 2026-12-15 build #394 (v386): Armageddon Shuttle supplied by Jesse (fixed file, no author in GLB metadata). Nose +Z, tail fin up, five engine bells aft (3 main + 2 OMS) — flame diameter 1.6 m for the 30 m hull.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "ArmageddonShuttle", "ArmageddonShuttle", 0.01504178f, 6.063f, 19.32f, 12.13f, 30.00f, exhaustSettings, 1.6f);
            }
            else if (id == VehicleId.EnterpriseNCC1701)
            {
                frontZ = 75.000f;
                // 2026-12-17 build #395 (v387): Enterprise retextured file supplied by Jesse (no author in GLB metadata). Saucer/bridge nose +Z, twin nacelles aft with orange bussards forward — exhaust at the dark aft caps, flame diameter 6 m for the 150 m hull.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "EnterpriseNCC1701", "EnterpriseNCC1701", 0.07520890f, 16.751f, 69.12f, 33.50f, 150.00f, exhaustSettings, 6.0f);
            }
            else if (id == VehicleId.TmntTurtleVan)
            {
                frontZ = 1.7125f;
                // 2026-12-17 build #400 (v392): TMNT Turtle Van by Tigerar1 (Sketchfab Free Standard). Turtle-shell nose +Z, roof cannons forward, twin exhaust pipes aft. Build #402 (Jesse, 2026-12-18: "Reduce the size of a Ninja Turtle van scale by 50%"): staged base halved 6.85 m -> 3.425 m (2.215 W x 2.53 H), builder scale / y offset / collider dims / frontZ / flame diameter (0.175 m) all halved; floor-exempt in VehicleScaleStore.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "TmntTurtleVan", "TmntTurtleVan", 0.00171727f, 1.265f, 2.215f, 2.53f, 3.425f, exhaustSettings, 0.175f);
            }
            else if (id == VehicleId.OptimusPrimeG1)
            {
                frontZ = 8.000f;
                // 2026-12-17 build #400 (v392): Optimus Prime G1 Truck and Trailer made by Jesse (no author in GLB metadata). Cab nose +Z, trailer aft as one vehicle, twin exhaust stacks behind cab — flame diameter 0.45 m at the stack tops.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "OptimusPrimeG1", "OptimusPrimeG1", 0.00802228f, 2.306f, 3.05f, 4.61f, 16.00f, exhaustSettings, 0.45f);
            }
            else if (id == VehicleId.OptimusPrimeMovie)
            {
                frontZ = 8.750f;
                // 2026-12-17 build #400 (v392): Optimus Prime Movie Truck and Trailer supplied by Jesse (no author in GLB metadata), credited Jesse. Cab nose +Z, trailer aft as one vehicle, twin exhaust stacks behind cab — flame diameter 0.45 m at the stack tops.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "OptimusPrimeMovie", "OptimusPrimeMovie", 0.00877437f, 1.732f, 2.57f, 3.46f, 17.50f, exhaustSettings, 0.45f);
            }
            else if (id == VehicleId.BumblebeeClassicCamaro)
            {
                frontZ = 3.425f;
                // 2026-12-17 build #400 (v392): Classic Bumblebee Camaro supplied by Jesse (no author in GLB metadata), credited Jesse. Nose +Z, twin exhaust pipes under the rear — flame diameter 0.25 m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "BumblebeeClassicCamaro", "BumblebeeClassicCamaro", 0.00343454f, 0.964f, 2.80f, 1.93f, 6.85f, exhaustSettings, 0.25f);
            }
            else if (id == VehicleId.BumblebeeModernCamaro)
            {
                frontZ = 3.425f;
                // 2026-12-17 build #400 (v392): Modern Bumblebee Camaro supplied by Jesse (no author in GLB metadata), credited Jesse. Nose +Z, dual exhaust tips at the rear — flame diameter 0.25 m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "BumblebeeModernCamaro", "BumblebeeModernCamaro", 0.00343454f, 1.004f, 3.06f, 2.01f, 6.85f, exhaustSettings, 0.25f);
            }
            else if (id == VehicleId.KnightRiderKitt)
            {
                frontZ = 3.425f;
                // 2026-12-17 build #401 (v393): Knight Rider KITT supplied by Jesse (no author in GLB metadata), credited Jesse; retextured to his reference (gloss black, red nose scanner, tan interior, black turbine wheels). Scanner nose +Z, twin exhaust pipes under the rear — flame diameter 0.25 m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "KnightRiderKitt", "KnightRiderKitt", 0.00343454f, 0.891f, 2.68f, 1.78f, 6.85f, exhaustSettings, 0.25f);
                // Build #402 (Jesse, 2026-12-18: retexture KITT
                // to his references, "be very accurate where
                // the red grill lights go"): eight emissive
                // red scanner segments in the nose slot
                // between the pop-up headlight covers, static
                // glow (no sweep asked), always on.
                AddKittScannerGlow(root);
            }
            else if (id == VehicleId.GreenHornetCar)
            {
                frontZ = 3.425f;
                // 2026-12-17 build #401 (v393): Green Hornet Car supplied by Jesse (no author in GLB metadata), credited Jesse; retextured to his reference (gloss black, chrome grille, green quad headlights + rockets, twin hood guns). Nose +Z, twin exhaust pipes under the rear — flame diameter 0.25 m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "GreenHornetCar", "GreenHornetCar", 0.00343454f, 1.053f, 3.01f, 2.11f, 6.85f, exhaustSettings, 0.25f);
                // Jesse: "make sure the headlights glow green in
                // the game" — emissive green lenses + green
                // spotlights, always on while the car exists
                // (hangar preview and driving/flying, day/night).
                AddGreenHornetHeadlightGlow(root);
            }
            else if (id == VehicleId.MadMaxInterceptor)
            {
                frontZ = 3.425f;
                // 2026-12-17 build #401 (v393): Mad Max Interceptor supplied by Jesse (no author in GLB metadata), credited Jesse; retextured to his reference (weathered matte black, hood blower, rust/dust lower body, black wheels, roof spoiler). Nose +Z, twin exhaust pipes under the rear — flame diameter 0.25 m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "MadMaxInterceptor", "MadMaxInterceptor", 0.00343454f, 1.061f, 3.02f, 2.12f, 6.85f, exhaustSettings, 0.25f);
            }
            else if (id == VehicleId.GeneralLee)
            {
                frontZ = 3.425f;
                // 2026-12-17 build #401 (v393): Dukes of Hazard supplied by Jesse (no author in GLB metadata), credited Jesse; retextured to his reference (bright orange, 01 both doors readable in scene space, chrome push bar, turbine wheels). Build #402 (Jesse, 2026-12-18): roof flag and GENERAL LEE roof text removed (plain orange roof) and renamed General Lee -> Dukes of Hazard; internal GeneralLee id/folder unchanged. Nose +Z, twin exhaust pipes under the rear — flame diameter 0.25 m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "GeneralLee", "GeneralLee", 0.00343454f, 0.924f, 2.63f, 1.85f, 6.85f, exhaustSettings, 0.25f);
            }
            else if (id == VehicleId.MuttCuttsVan)
            {
                frontZ = 3.425f;
                // 2026-12-17 build #401 (v393): Mutt Cutts Van supplied by Jesse (no author in GLB metadata), credited Jesse; retextured to his reference (shaggy tan carpet, black nose, red tongue, MUTT CUTTS sign readable both sides in scene space, front wheels straightened). Nose +Z, twin exhaust pipes under the rear — flame diameter 0.30 m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "MuttCuttsVan", "MuttCuttsVan", 0.00343454f, 1.651f, 3.63f, 3.30f, 6.85f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.LightningMcQueen)
            {
                frontZ = 3.425f;
                // 2026-12-17 build #401 (v393): Lightning McQueen supplied by Jesse (no author in GLB metadata), credited Jesse; retextured to his reference (bright red, Rust-eze hood/spoiler, 95 doors/roof readable both sides in scene space, lightning bolt, eyes, smile, Lightyear tyres red rims). Nose +Z, twin exhaust pipes under the rear — flame diameter 0.25 m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "LightningMcQueen", "LightningMcQueen", 0.00343454f, 1.106f, 3.42f, 2.21f, 6.85f, exhaustSettings, 0.25f);
            }
            else if (id == VehicleId.CloudCutter)
            {
                frontZ = 3.425f;
                // 2026-12-18 build #412: Cloud Cutter supplied by Jesse (no author in GLB metadata), credited Jesse; his Spectre flying-car design. Nose +Z (headlights), rear wing + taillight strip -Z, twin rear exhausts — flame diameter 0.35 m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "CloudCutter", "CloudCutter", 0.00343454f, 0.802f, 4.78f, 1.60f, 6.85f, exhaustSettings, 0.35f);
            }
            else if (id == VehicleId.OscarMayerWienermobile)
            {
                frontZ = 4.115f;
                // 2026-12-19 build #415: Oscar Mayer Wienermobile supplied by Jesse (no author in GLB metadata), credited Jesse; windows repainted smooth tinted glass with dark frames (his request). Nose +Z (windshield/cab), upturned wiener tail -Z, twin rear exhausts under the bun — flame diameter 0.30 m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "OscarMayerWienermobile", "OscarMayerWienermobile", 0.00412646f, 1.781f, 3.74f, 3.56f, 8.23f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.JamesBondLotusEsprit)
            {
                frontZ = 3.490f;
                // 2026-12-23 build #497 (v489): James Bond Lotus Esprit submarine car supplied by Jesse (GLB, no author in metadata), credited Jesse; mesh/texture rebuilt to his reference pictures (white wedge, black louvres, side fins, rear vertical fins, four prop tubes, PPW 306R plates). Nose +Z, exhaust at the prop tubes — flame diameter 0.30 m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "JamesBondLotusEsprit", "JamesBondLotusEsprit", 0.00373287f, 0.885f, 4.22f, 1.77f, 7.45f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.JamesBondLotusEspritOriginal)
            {
                frontZ = 3.718f;
                // 2026-12-23 build #498 (v490): Jesse's original James Bond car mesh and texture as supplied (GLB), credited to Jesse / Made by Jesse, plus propellers/prop tubes from the rebuilt Bond car and wheel-well covers; otherwise original. Nose +Z, exhaust at the prop tubes — flame diameter 0.30 m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "JamesBondLotusEspritOriginal", "JamesBondLotusEspritOriginal", 0.00373538f, 1.174f, 4.37f, 2.32f, 7.80f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.GreenRangerCar)
            {
                frontZ = 3.425f;
                // v581 (Jesse, 2026-12-27): Green Ranger Car supplied by Jesse (GLB, no author in metadata), credited Jesse; original mesh/texture as supplied. Nose +Z (dragon head / low hood), rear wings -Z, twin rear exhausts — flame diameter 0.30 m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "GreenRangerCar", "GreenRangerCar", 0.00343454f, 1.0026f, 2.9674f, 2.0053f, 6.85f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.RedRangerCar)
            {
                frontZ = 3.425f;
                // v581 (Jesse, 2026-12-27): Red Ranger Car supplied by Jesse (GLB, no author in metadata), credited Jesse; original mesh/texture as supplied. Nose +Z (lion head / low hood), rear spoiler -Z, twin rear exhausts — flame diameter 0.30 m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "RedRangerCar", "RedRangerCar", 0.00343454f, 0.8931f, 3.1451f, 1.7862f, 6.85f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.MurraysTruck)
            {
                frontZ = 4.25f;
                // v602 (Jesse, 2026-12-28): Murray's Truck supplied by Jesse (GLB, no author in metadata), credited Jesse; retextured Bradley's BIG BOY lettering both box sides to his reference. Idea by Sarah. Nose +Z, bounds 2.2683 W x 3.0575 H x 8.5 L m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "MurraysTruck", "MurraysTruck", 0.00426184f, 1.5287f, 4.05f, 3.0575f, 8.5f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.BillysBlueCamaro)
            {
                frontZ = 3.425f;
                // v603 (Jesse, 2026-12-28): Billy's Blue Camaro supplied by Jesse (GLB, no author in metadata), credited Jesse; windows fixed + readable plate to his reference. Idea by Sarah. Nose +Z, bounds 2.769 W x 1.857 H x 6.85 L m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "BillysBlueCamaro", "BillysBlueCamaro", 0.0034523f, 0.9285f, 2.769f, 1.857f, 6.85f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.BatmanForeverBatmobile)
            {
                frontZ = 3.425f;
                // v622 Jesse supplied, credited Jesse; clear bat symbol each wheel, top blue removed. Nose +Z, bounds 2.71 W x 1.88 H x 6.85 L m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "BatmanForeverBatmobile", "BatmanForeverBatmobile", 0.00343454f, 0.94f, 2.71f, 1.88f, 6.85f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.BatmanAndRobinBatmobile)
            {
                frontZ = 3.425f;
                // v623 Jesse supplied, credited Jesse. Nose +Z, bounds 2.84 W x 2.09 H x 6.85 L m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "BatmanAndRobinBatmobile", "BatmanAndRobinBatmobile", 0.00343454f, 1.045f, 2.84f, 2.09f, 6.85f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.TNABBatmobile)
            {
                frontZ = 3.425f;
                // v628 Jesse supplied, credited Jesse. Nose +Z, bounds 2.80 W x 1.49 H x 6.85 L m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "TNABBatmobile", "TNABBatmobile", 0.00343715f, 0.99f, 2.80f, 1.49f, 6.85f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.BatfleckBatmobile)
            {
                frontZ = 3.425f;
                // v627 Jesse supplied, credited Jesse. Nose +Z, bounds 3.77 W x 1.97 H x 6.85 L m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "BatfleckBatmobile", "BatfleckBatmobile", 0.00343620f, 0.99f, 3.77f, 1.97f, 6.85f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.BatmanAnimatedSeriesBatmobile)
            {
                frontZ = 3.425f;
                // v626 Jesse supplied, credited Jesse. Nose +Z, bounds 2.17 W x 1.18 H x 6.85 L m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "BatmanAnimatedSeriesBatmobile", "BatmanAnimatedSeriesBatmobile", 0.00343363f, 0.59f, 2.17f, 1.18f, 6.85f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.ArkhamKnightBatmobile)
            {
                frontZ = 3.425f;
                // v625 Jesse supplied, credited Jesse. Nose +Z, bounds 3.51 W x 2.16 H x 6.85 L m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "ArkhamKnightBatmobile", "ArkhamKnightBatmobile", 0.00344663f, 1.08f, 3.51f, 2.16f, 6.85f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.SurferBoyPizzaVan)
            {
                frontZ = 3.425f;
                // v601 (Jesse, 2026-12-28): Surfer Boy Pizza Van supplied by Jesse (GLB, no author in metadata), credited Jesse; retextured Surfer Boy Pizza lettering both sides, roof sign, front, telephone and plate to his reference. Idea by Sarah. Nose +Z, bounds 3.5925 W x 4.0775 H (incl. roof sign) x 6.85 L m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "SurferBoyPizzaVan", "SurferBoyPizzaVan", 0.00343454f, 2.0387f, 3.30f, 4.0775f, 6.85f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.JimHopperPoliceBlazer)
            {
                frontZ = 3.425f;
                // v600 (Jesse, 2026-12-28): Jim Hopper Police Blazer supplied by Jesse (GLB, no author in metadata), credited Jesse; retextured CHIEF / HAWKINS POLICE DEPT. both sides + blue driver / red passenger light bar to his reference. Idea by Sarah. Nose +Z, bounds 3.6175 W (mirrors) x 3.0936 H x 6.85 L m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "JimHopperPoliceBlazer", "JimHopperPoliceBlazer", 0.00343454f, 1.5468f, 3.00f, 3.0936f, 6.85f, exhaustSettings, 0.30f);
            }
            else if (id == VehicleId.XWingT65B)
            {
                frontZ = 6.250f;
                // 2026-12-20 build #445 (v437): Low Poly X-Wing (T-65B) by Blue-Six6 (@Blue-Six6), supplied by Jesse (no author/license in GLB metadata; CreditsUI). Nose +Z, cockpit up, S-foils in attack position with four wingtip laser cannons forward, four pink engine quads aft — flame diameter 0.70 m at the engine mounts (Hardpoints), never underside jets.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "XWingT65B", "XWingT65B", 0.00626741f, 2.047f, 10.59f, 4.09f, 12.50f, exhaustSettings, 0.70f);
            }
            else if (id == VehicleId.TieFighter)
            {
                frontZ = 3.600f;
                // 2026-12-20 build #445 (v437): HD TIE Fighter by Scheissgeist (as named by Jesse; no author/license in GLB metadata; CreditsUI). Nose +Z (front viewport, red chin-cannon tips), top hatch up, hex solar panels on X, twin ion engines aft on the ball — flame diameter 0.35 m at the engine mounts (Hardpoints). Hi-poly as supplied, not decimated.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "TieFighter", "TieFighter", 0.00361003f, 4.177f, 8.00f, 8.35f, 7.20f, exhaustSettings, 0.35f);
            }
            else if (id == VehicleId.VoidDragonBossShip)
            {
                frontZ = 225f;
                // Build #416: Void Dragon Boss Ship supplied by Jesse, credited Jesse. Nose/head +Z, forked tail -Z. Build #417 (Jesse): scale 5x — 206 W x 194.5 H x 450 L m.
                rearExhaust = BuildDownloadedVehicle377(root, hp, "VoidDragonBossShip", "VoidDragonBossShip", 0.225625f, 97.25f, 206f, 194.5f, 450f, exhaustSettings, 6.0f);
            }
            else if (id == VehicleId.Batpod)
            {
                frontZ = 1.20f;
                // 2026-12-02 build #53: Batpod — Sketchfab "Batpod -
                // Batman" by unleasharun (CC-BY-4.0). Imported mesh:
                // 150,723 verts / 295,516 tris (NOT decimated — the
                // standing hi-poly rule; the 55.5 MB OBJ is the cost
                // of the source's 295.5k-triangle Blender model).
                // Nose +Z, up +Y, centred at origin; bounds
                // X 545.37 x Y 528.15 x Z 1994.44 in source units.
                // Scale 0.00120334 makes it 2.4 m long (0.656 m wide
                // x 0.636 m high — the movie Batpod's ~2.4 m length);
                // child offset +0.3178 m puts the lowest point (tyre
                // contact patches, -264.075 source units) on y = 0.
                // Orientation verified from a fresh preview of the
                // final OBJ+PNG pair: front fork cannons + front
                // wheel at the +Z (red) end, rear wheel + engine at
                // the -Z (blue) end, wheels on the grid plane. No
                // separate wheel objects in the source mesh, so no
                // WheelFL/FR/RL/RR children. No thruster bar — the
                // rear flame sits on the engine's rear face (engine
                // mount (0, 0.30, -0.70), measured from the OBJ).
                // Exhaust is the yellow default (DefaultColorFor:
                // only the 1989 Batmobile is blue, Batwings red) —
                // isMainThruster stays false (true is Batmobile-only:
                // the disc is named "ExhaustDisc"/"ExhaustCore"
                // here). Flame 0.35 m — smaller than the Tumbler's
                // 0.50 m, sized to the bike.
                Mesh batpodMesh = Resources.Load<Mesh>("Batpod/Batpod");
                if (batpodMesh != null)
                {
                    GameObject body = new GameObject("Body");
                    body.transform.SetParent(root.transform, false);
                    body.transform.localPosition = new Vector3(0f, 0.3178f, 0f);
                    body.transform.localScale = new Vector3(0.00120334f, 0.00120334f, 0.00120334f);
                    MeshFilter filter = body.AddComponent<MeshFilter>();
                    filter.mesh = batpodMesh;
                    MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = BatpodMaterial();
                }
                else
                {
                    // Imported mesh missing (e.g. Resources import failed):
                    // fall back to a plain box body so the vehicle still
                    // spawns and drives instead of crashing the spawn.
                    Debug.LogError("[VehicleBuilder] Batpod mesh not found at Resources/Batpod/Batpod — using fallback body.");
                    Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.30f, 0f),
                        new Vector3(0.66f, 0.5f, 2.40f),
                        MatMetal("batpodFallbackBody", new Color(0.05f, 0.05f, 0.06f), 0.35f, 0.5f));
                }
                // Footprint of the scaled mesh: 0.656 m wide x 2.4 m
                // long, 0.636 m tall; collider centre y 0.32 covers
                // body + handlebars.
                AddCollider(root, new Vector3(0f, 0.32f, 0f), new Vector3(0.66f, 0.64f, 2.40f));
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.35f, null, null, false, exhaustSettings);
            }
            else if (id == VehicleId.TumblerRigged)
            {
                frontZ = 3.10f;
                // 2026-12-02 build #54: second Tumbler — Sketchfab
                // "The Tumbler - Textured and Rigged" by Light.k
                // (CC-BY-4.0). Imported mesh: 111,420 verts /
                // 202,326 tris (NOT decimated — the standing hi-poly
                // rule; the 35.0 MB OBJ is the cost of the source's
                // 202.5k-triangle Arkham Knight DLC model). Nose +Z,
                // up +Y, centred at origin; bounds X 1244.77 x Y
                // 642.98 x Z 1994.44 in source units. Scale
                // 0.00311314 makes it 6.209 m long (3.875 m wide x
                // 2.002 m high — the Arkham Knight Tumbler is bigger
                // than the Gravity Jack Tumbler, 4.62 m long); child
                // offset +1.0008 m puts the lowest point (tyre
                // contact patches, -321.490 source units) on y = 0.
                // The source is a SKINNED mesh (1 skin, 209 joints):
                // the converter applied the full glTF skinning
                // equation to the bind pose — the rig does NOT carry
                // over, the vehicle is a static pose like every
                // other built-in. Orientation verified from a fresh
                // preview of the final OBJ+PNG pair: front wheels +
                // low nose at the +Z (red) end, big rear tyres +
                // rear jet at the -Z (blue) end, wheels on the grid
                // plane. No separate wheel objects in the source
                // mesh, so no WheelFL/FR/RL/RR children. No thruster
                // bar — the rear flame sits on the engine's rear
                // face (engine mount (0, 1.03, -3.04), measured from
                // the OBJ). Exhaust is the yellow default
                // (DefaultColorFor: only the 1989 Batmobile is blue,
                // Batwings red) — isMainThruster stays false (true
                // is Batmobile-only: the disc is named
                // "ExhaustDisc"/"ExhaustCore" here). Flame 0.50 m —
                // same as the first Tumbler's, sized to the jet.
                Mesh tumblerRiggedMesh = Resources.Load<Mesh>("TumblerRigged/TumblerRigged");
                if (tumblerRiggedMesh != null)
                {
                    GameObject body = new GameObject("Body");
                    body.transform.SetParent(root.transform, false);
                    body.transform.localPosition = new Vector3(0f, 1.0008f, 0f);
                    body.transform.localScale = new Vector3(0.00311314f, 0.00311314f, 0.00311314f);
                    MeshFilter filter = body.AddComponent<MeshFilter>();
                    filter.mesh = tumblerRiggedMesh;
                    MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = TumblerRiggedMaterial();
                }
                else
                {
                    // Imported mesh missing (e.g. Resources import failed):
                    // fall back to a plain box body so the vehicle still
                    // spawns and drives instead of crashing the spawn.
                    Debug.LogError("[VehicleBuilder] TumblerRigged mesh not found at Resources/TumblerRigged/TumblerRigged — using fallback body.");
                    Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 1.00f, 0f),
                        new Vector3(3.88f, 0.5f, 6.21f),
                        MatMetal("tumblerRiggedFallbackBody", new Color(0.05f, 0.05f, 0.06f), 0.35f, 0.5f));
                }
                // Footprint of the scaled mesh: 3.875 m wide x 6.209 m
                // long, 2.002 m tall; collider centre y 1.00 covers
                // body + roof.
                AddCollider(root, new Vector3(0f, 1.00f, 0f), new Vector3(3.88f, 2.00f, 6.21f));
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.50f, null, null, false, exhaustSettings);
            }
            else if (id == VehicleId.TumblerTracks)
            {
                frontZ = 2.31f;
                // 2026-12-03 build #55: third Tumbler — Sketchfab
                // "Tumbler + Tank Tracks" by S.York-Designs (CC
                // Attribution). Imported mesh: 1,028,532 verts /
                // 2,059,106 tris (NOT decimated — the standing
                // hi-poly rule; the 222.2 MB OBJ is the cost of the
                // source's 2.1M-triangle Meshy AI model, and it
                // EXCEEDS GitHub's 100 MB hard per-file limit —
                // Jesse chose Git LFS, see the build #55 report).
                // Source file is the ZIP re-export Jesse uploaded
                // (tumbler__tank_tracks_model.glb, THREE.GLTFExporter
                // r170, 1 merged mesh) — proven the SAME model as
                // the Sketchfab original, triangle-for-triangle
                // (build55/compare_drive_vs_zip.py). Nose +Z, up +Y, centred
                // at origin; bounds X 1075.87 x Y 690.25 x Z 1994.44
                // in source units. Scale 0.00231643 makes it 4.62 m
                // long (2.492 m wide x 1.599 m tall — same length as
                // the first Tumbler and the Canon, same base Meshy
                // model, same 1.899 raw length); child offset
                // +0.7995 m puts the lowest point (track bottom run,
                // -345.123 source units) on y = 0. The tank tracks
                // are real geometry, not a texture: two full-length
                // track assemblies in the side bands (z +/-0.35..0.55
                // raw, spanning the full x -0.95..+0.95), bottom run
                // at y ~-0.33 raw, with road wheels and tread
                // visible; the track ends wrap around past the body
                // at both x ends. Orientation verified from a fresh
                // preview of the final OBJ+PNG pair: pointed nose at
                // the +Z (red) end, tracks on the grid plane, cabin
                // peak rear of centre, no holes. No separate wheel
                // objects in the source mesh, so no WheelFL/FR/RL/RR
                // children. No thruster bar — the rear flame sits on
                // the engine's rear face (engine mount (0, 0.75,
                // -1.97), measured from the OBJ). Exhaust is the
                // yellow default (DefaultColorFor: only the 1989
                // Batmobile is blue, Batwings red) — isMainThruster
                // stays false (true is Batmobile-only: the disc is
                // named "ExhaustDisc"/"ExhaustCore" here). Flame
                // 0.50 m — same as the first Tumbler's, sized to
                // the jet.
                Mesh tumblerTracksMesh = Resources.Load<Mesh>("TumblerTracks/TumblerTracks");
                if (tumblerTracksMesh != null)
                {
                    GameObject body = new GameObject("Body");
                    body.transform.SetParent(root.transform, false);
                    body.transform.localPosition = new Vector3(0f, 0.7995f, 0f);
                    body.transform.localScale = new Vector3(0.00231643f, 0.00231643f, 0.00231643f);
                    MeshFilter filter = body.AddComponent<MeshFilter>();
                    filter.mesh = tumblerTracksMesh;
                    MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = TumblerTracksMaterial();
                }
                else
                {
                    // Imported mesh missing (e.g. Resources import failed):
                    // fall back to a plain box body so the vehicle still
                    // spawns and drives instead of crashing the spawn.
                    Debug.LogError("[VehicleBuilder] TumblerTracks mesh not found at Resources/TumblerTracks/TumblerTracks — using fallback body.");
                    Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.80f, 0f),
                        new Vector3(2.49f, 0.5f, 4.62f),
                        MatMetal("tumblerTracksFallbackBody", new Color(0.05f, 0.05f, 0.06f), 0.35f, 0.5f));
                }
                // Footprint of the scaled mesh: 2.492 m wide x 4.62 m
                // long, 1.599 m tall; collider centre y 0.80 covers
                // body + roof (roof peak 1.599 m, inside the collider).
                AddCollider(root, new Vector3(0f, 0.80f, 0f), new Vector3(2.49f, 1.60f, 4.62f));
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.50f, null, null, false, exhaustSettings);
            }
            else if (id == VehicleId.TumblerCanon)
            {
                frontZ = 2.31f;
                // 2026-12-03 build #56: fourth Tumbler — Sketchfab
                // "Tumbler + Canon" by S.York-Designs (CC
                // Attribution). Imported mesh: 607,809 verts /
                // 1,216,898 tris (NOT decimated — the standing
                // hi-poly rule; the 134.3 MB OBJ is the cost of the
                // source's 1.2M-triangle Meshy AI model, and it
                // EXCEEDS GitHub's 100 MB hard per-file limit — the
                // landing decision (LFS vs decimation) is Jesse's,
                // see the build #56 report). Nose +Z, up +Y, centred
                // at origin; bounds X 1067.26 x Y 705.85 x Z 1994.44
                // in source units. Scale 0.00231643 makes it 4.62 m
                // long (2.472 m wide x 1.635 m tall — same length as
                // the first Tumbler); child offset +0.8175 m puts
                // the lowest point (tyre contact patches, -352.927
                // source units) on y = 0. The roof cannon is real
                // geometry, not a texture: a cylindrical barrel
                // (radius ~0.10 m) runs dead-centre along the roof
                // spine at y ~1.53 m, muzzle brake at the nose tip
                // (z = 2.31 m), big rear tyres at the -Z end.
                // Orientation verified from a fresh preview of the
                // final OBJ+PNG pair: barrel + muzzle brake pointing
                // at the +Z (red) marker, rear tyres at the -Z
                // (blue) end, wheels on the grid plane. No separate
                // wheel objects in the source mesh, so no
                // WheelFL/FR/RL/RR children. No thruster bar — the
                // rear flame sits on the engine's rear face (engine
                // mount (0, 0.75, -2.12), measured from the OBJ).
                // Exhaust is the yellow default (DefaultColorFor:
                // only the 1989 Batmobile is blue, Batwings red) —
                // isMainThruster stays false (true is Batmobile-only:
                // the disc is named "ExhaustDisc"/"ExhaustCore"
                // here). Flame 0.50 m — same as the first Tumbler's,
                // sized to the jet.
                Mesh tumblerCanonMesh = Resources.Load<Mesh>("TumblerCanon/TumblerCanon");
                if (tumblerCanonMesh != null)
                {
                    GameObject body = new GameObject("Body");
                    body.transform.SetParent(root.transform, false);
                    body.transform.localPosition = new Vector3(0f, 0.8175f, 0f);
                    body.transform.localScale = new Vector3(0.00231643f, 0.00231643f, 0.00231643f);
                    MeshFilter filter = body.AddComponent<MeshFilter>();
                    filter.mesh = tumblerCanonMesh;
                    MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = TumblerCanonMaterial();
                }
                else
                {
                    // Imported mesh missing (e.g. Resources import failed):
                    // fall back to a plain box body so the vehicle still
                    // spawns and drives instead of crashing the spawn.
                    Debug.LogError("[VehicleBuilder] TumblerCanon mesh not found at Resources/TumblerCanon/TumblerCanon — using fallback body.");
                    Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.82f, 0f),
                        new Vector3(2.47f, 0.5f, 4.62f),
                        MatMetal("tumblerCanonFallbackBody", new Color(0.05f, 0.05f, 0.06f), 0.35f, 0.5f));
                }
                // Footprint of the scaled mesh: 2.472 m wide x 4.62 m
                // long, 1.635 m tall; collider centre y 0.82 covers
                // body + roof (the cannon barrel top is the roof peak
                // at 1.64 m, inside the collider).
                AddCollider(root, new Vector3(0f, 0.82f, 0f), new Vector3(2.47f, 1.64f, 4.62f));
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.50f, null, null, false, exhaustSettings);
            }
            else if (Gof2ShipSpecs.IsImported(id))
            {
                // 2026-11-29 gof2ships: converted GoF2 stock ship (OBJ in
                // Resources/<Name>/, one mesh, one material). See
                // BuildGof2ShipVehicle. The rear turbine flame is built here
                // (splash look, Mammoth pattern — null mats, not a main
                // thruster); the fly-exhaust jets come from hp.ExhaustPorts
                // (the ship's real engine mounts) via the central
                // AddFlyExhaust call below. No thruster bar on GoF2 ships.
                frontZ = BuildGof2ShipVehicle(root, id);
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.45f, null, null, false, exhaustSettings);
            }
            else if (GarageVehicleSpecs.IsImported(id))
            {
                // 2026-11-29 garagevehicles: converted GLB vehicle
                // (OBJ + MTL + PNGs in Resources/<Name>/, one mesh with
                // one submesh per material group). See BuildImportedVehicle.
                frontZ = BuildImportedVehicle(root, id, hp.EngineMounts, exhaustSettings, out flyExhaust, out rearExhaust);
            }
            else if (Driveships2VehicleSpecs.IsImported(id))
            {
                // 2026-11-29 driveships2: Void Carrier V2 (AEM conversion,
                // OBJ + PNG in Resources/VoidCarrierV2/). See
                // BuildDriveships2Vehicle. The underside flight exhaust
                // comes from hp.ExhaustPorts via the common code below
                // (Hardpoints.ForVehicle has the VoidCarrierV2 case).
                frontZ = BuildDriveships2Vehicle(root, id, hp.EngineMounts, exhaustSettings, out rearExhaust);
            }
            else if (JesseShipSpecs.IsImported(id))
            {
                // 2026-12-01 Jesse ships: Jesse's own ships as built-ins
                // (enums 246..260 — the 12 website/pCloud mod vehicles +
                // the 3 Discord ships; OBJ + PNG in Resources/<Name>/).
                // See BuildJesseShipVehicle. The underside flight exhaust
                // comes from hp.ExhaustPorts via the common code below
                // (Hardpoints.ForVehicle has the JesseShip cases).
                frontZ = BuildJesseShipVehicle(root, id, hp.EngineMounts, exhaustSettings, out rearExhaust);
            }
            else if (CrashDrive2VehicleSpecs.IsImported(id))
            {
                // 2026-12-02 crashdrive2: Crash Drive 2 vehicle
                // (enums 261..295 — OBJ + _tex0 atlas PNG in
                // Resources/<Name>/, build #23). See
                // BuildCrashDrive2Vehicle. The rear turbine flame
                // is built here (splash look, Mammoth pattern —
                // null mats, not a main thruster); the fly-exhaust
                // jets come from hp.ExhaustPorts via the central
                // AddFlyExhaust call below. No thruster bar.
                frontZ = BuildCrashDrive2Vehicle(root, id);
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.45f, null, null, false, exhaustSettings);
            }
            else if (SpaceCommanderVehicleSpecs.IsImported(id))
            {
                // 2026-11-29 spacecommander: Space Commander War and Trade ship
                // (OBJ + MTL + PNG in Resources/<Name>/, one mesh, one submesh).
                // See BuildSpaceCommanderVehicle. The underside flight exhaust
                // comes from hp.ExhaustPorts via the common code below
                // (Hardpoints.ForVehicle has the SpaceCommander cases).
                frontZ = BuildSpaceCommanderVehicle(root, id, hp.EngineMounts, exhaustSettings, out rearExhaust);
            }
            else if (Gof3ShipSpecs.IsImported(id))
            {
                // 2026-11-29 driveships (GoF3): converted Galaxy on Fire 3
                // ships. The rear turbine flame is built here (splash look,
                // Mammoth pattern — null mats, not a main thruster); the
                // fly-exhaust jets come from hp.ExhaustPorts (the ship's real
                // _engine_ helpers at y 0.06) via the central AddFlyExhaust
                // call below. No thruster bar on GoF3 ships. Ships with no
                // engine helpers get no rear flame (HasEngines = false).
                frontZ = BuildGof3ShipVehicle(root, id);
                Gof3ShipSpec gof3Spec = Gof3ShipSpecs.Get(id);
                if (gof3Spec != null && gof3Spec.HasEngines)
                {
                    rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                        0.45f, null, null, false, exhaustSettings);
                }
            }
            else if (SubmarineSpecs.IsImported(id))
            {
                // 2026-11-29 submarine: Deep submarine (OBJ in
                // Resources/<enum>/, e.g. SubIno — one mesh, one
                // recovered deep.png atlas). See BuildSubmarineVehicle.
                // The rear turbine flame is built here (splash look,
                // Mammoth pattern — null mats, not a main thruster);
                // the fly-exhaust jets come from hp.ExhaustPorts via
                // the central AddFlyExhaust call below. No thruster bar.
                frontZ = BuildSubmarineVehicle(root, id);
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.45f, null, null, false, exhaustSettings);
            }
            else if (DieCastCatalog.IsDieCast(id))
            {
                // 2026-12-24 (Jesse): 250 original die-cast cars
                // (Resources/DieCast/car_NNN mesh + livery PNG,
                // swatch-strip UVs so one smooth metallic
                // material renders the whole car). Scaled to
                // the 6.85 m minimum length from mesh bounds.
                string dcPath = DieCastCatalog.ResourcePath(id);
                Mesh dcMesh = Resources.Load<Mesh>(dcPath);
                float dcScale = 1.3f;
                Vector3 dcSize = new Vector3(3.0f, 1.8f, 6.85f);
                frontZ = 3.42f;
                if (dcMesh != null)
                {
                    Bounds b = dcMesh.bounds;
                    if (b.size.z > 0.01f) dcScale = 6.85f / b.size.z;
                    dcSize = b.size * dcScale;
                    frontZ = b.max.z * dcScale;
                    GameObject body = new GameObject("Body");
                    body.transform.SetParent(root.transform, false);
                    body.transform.localPosition = new Vector3(
                        -b.center.x * dcScale, -b.min.y * dcScale, 0f);
                    body.transform.localScale = new Vector3(dcScale, dcScale, dcScale);
                    MeshFilter filter = body.AddComponent<MeshFilter>();
                    filter.mesh = dcMesh;
                    MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                    Material dcMat = DieCastMaterial(dcPath);
                    Material[] mats = new Material[Mathf.Max(1, dcMesh.subMeshCount)];
                    for (int mi = 0; mi < mats.Length; mi++) mats[mi] = dcMat;
                    renderer.sharedMaterials = mats;
                }
                else
                {
                    Debug.LogError("[VehicleBuilder] DieCast mesh not found at Resources/" + dcPath + " — fallback body.");
                    Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.9f, 0f),
                        dcSize, MatMetal("dieCastFallback", new Color(0.6f, 0.2f, 0.2f), 0.35f, 0.5f));
                }
                thrusterMat = MatFreshGlow(new Color(0.10f, 0.85f, 1.0f));
                Part(root, "Thruster", PrimitiveType.Cube, new Vector3(0f, 0.7f, -frontZ - 0.05f),
                    new Vector3(1.8f, 0.16f, 0.14f), thrusterMat);
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.40f, null, null, false, exhaustSettings);
                AddCollider(root, new Vector3(0f, dcSize.y * 0.5f, 0f), dcSize);
            }
            else // Mammoth
            {
                frontZ = 3.85f;
                // v5: graphite hull, dark cab, cyan neon trim on the
                // container, thruster bar, underglow.
                Material body = MatMetal("mammothBody", new Color(0.18f, 0.18f, 0.22f), 0.35f, 0.55f);
                Material cabMat = MatMetal("mammothCab", new Color(0.12f, 0.13f, 0.16f), 0.35f, 0.55f);
                Part(root, "Container", PrimitiveType.Cube, new Vector3(0f, 1.6f, -1.4f),
                    new Vector3(2.4f, 1.8f, 4.2f), body);
                Part(root, "Cab", PrimitiveType.Cube, new Vector3(0f, 1.6f, 2.2f),
                    new Vector3(2.4f, 1.8f, 2.0f), cabMat);
                Part(root, "Hood", PrimitiveType.Cube, new Vector3(0f, 1.0f, 3.4f),
                    new Vector3(2.2f, 0.7f, 0.8f), cabMat);
                Part(root, "Windshield", PrimitiveType.Cube, new Vector3(0f, 2.0f, 3.15f),
                    new Vector3(2.2f, 0.8f, 0.1f), canopyGlass);
                Part(root, "Bumper", PrimitiveType.Cube, new Vector3(0f, 0.65f, 3.85f),
                    new Vector3(2.5f, 0.35f, 0.35f), dark);
                Part(root, "SideTank", PrimitiveType.Cylinder, new Vector3(1.28f, 0.85f, 1.0f),
                    new Vector3(0.9f, 0.8f, 0.9f), dark, new Vector3(90f, 0f, 0f));
                Part(root, "Exhaust", PrimitiveType.Cylinder, new Vector3(1.1f, 2.0f, 3.0f),
                    new Vector3(0.3f, 0.9f, 0.3f), dark);
                Part(root, "GlowStripL", PrimitiveType.Cube, new Vector3(-1.22f, 1.7f, -1.4f),
                    new Vector3(0.06f, 0.1f, 4.0f), cyanGlow);
                Part(root, "GlowStripR", PrimitiveType.Cube, new Vector3(1.22f, 1.7f, -1.4f),
                    new Vector3(0.06f, 0.1f, 4.0f), cyanGlow);
                Part(root, "Underglow", PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f),
                    new Vector3(2.0f, 0.06f, 6.4f), cyanGlow);
                thrusterMat = MatFreshGlow(new Color(0.10f, 0.85f, 1.0f));
                Part(root, "Thruster", PrimitiveType.Cube, new Vector3(0f, 1.0f, -3.55f),
                    new Vector3(2.0f, 0.18f, 0.15f), thrusterMat);
                rearExhaust = AddRearExhaustFlame(root, hp.EngineMounts,
                    0.50f, null, null, false, exhaustSettings);
                Wheels(root, 1.15f, 0.7f, 2.2f, -2.2f, 0.7f, 0.5f, tire);
                AddCollider(root, new Vector3(0f, 1.3f, 0f), new Vector3(2.5f, 2.3f, 7.5f));
            }

            // 2026-11-29 hardpoints: the fly-exhaust jets come
            // from the vehicle's exhaustPorts (measured per-vehicle
            // defaults in Hardpoints.ForVehicle) — one jet per port,
            // never the old four-corner rule. Raiders never fly, so
            // their jets stay off — built here only so every vehicle
            // goes through the same path.
            flyExhaust = AddFlyExhaust(root, hp.ExhaustPorts);
            // 2026-12-04 build #95 (Jesse): spinning wheels while driving —
            // split the Body mesh's wheel components into their own
            // children (VehicleWheelSplitter) so WheelSpinner can rotate
            // them. Display models skip it (parked in the hangar, never
            // driven); drivable vehicles get it before
            // AttachCommonComponents adds the spinner. No-op for
            // vehicles without measured wheel data, and fail-safe: a
            // failed validation leaves the Body exactly as it was.
            if (!displayOnly)
            {
                VehicleWheelSplitter.Split(root, id);
            }
            // Display models (hangar parked ships) skip the gameplay
            // components entirely — see BuildDisplayVehicle. The
            // exhaust handoff below is null-safe without a controller.
            if (!displayOnly)
            {
                AttachCommonComponents(root, data, thrusterMat, frontZ, !isRaider, flyExhaust, hp);
            }
            else if (!isRaider)
            {
                // 2026-12-18 build #403: hangar preview/parked ships
                // show their fitted turrets attached at the mounts
                // (visual only — see DisplayTurretVisuals).
                DisplayTurretVisuals displayTurrets =
                    root.AddComponent<DisplayTurretVisuals>();
                displayTurrets.VehicleKey = WeaponLoadoutStore.KeyFor(id);
                displayTurrets.TurretMounts = hp != null ? hp.TurretMounts : null;
            }
            // 2026-11-29 rear-exhaust look: hand the turbine
            // flame (+ per-vehicle anchor) to the controller. Every vehicle has one now; the Batmobile
            // keeps its disc materials (shared with the flames),
            // every other vehicle hands its fresh flame materials
            // over for the 2x-bright splash drive.
            VehicleController exhaustController = root.GetComponent<VehicleController>();
            if (exhaustController != null)
            {
                if (rearExhaust != null)
                {
                    exhaustController.ThrusterFlameBlues = rearExhaust.FlameBlues;
                    exhaustController.ThrusterFlameCores = rearExhaust.FlameCores;
                    exhaustController.ThrusterFlameAnchorZs = rearExhaust.AnchorZs;
                    exhaustController.ThrusterGlowSpill = rearExhaust.GlowSpill;
                    exhaustController.FlameColor = exhaustSettings.Color;
                    exhaustController.FlameBaseLength = rearExhaust.BaseLength;
                    exhaustController.FlameCoreBaseLength = rearExhaust.CoreBaseLength;
                    exhaustController.FlameBlueGlow = rearExhaust.BlueMat;
                    exhaustController.FlameCoreGlow = rearExhaust.WhiteMat;
                    exhaustController.FlameOuterGlow = rearExhaust.FlameMat;
                }
            }
            if (id == VehicleId.Batmobile)
            {
                AddBatmobileTwinGuns(root);
            }
            // 2026-12-01 (Jesse): per-model scale (Model Settings) —
            // FREE, on top of the staged base size (SeaQuest 1.0x is
            // its current 27 m). Root scale, applied last so every
            // branch's children inherit it: mesh, collider (spec
            // dims are local — world size follows), hardpoint
            // mounts, exhaust, dive lights and GroundOffset all
            // scale together. Player, NPC, hangar display and
            // preview builds all pass through here.
            float modelScale = VehicleScaleStore.GetScale(id);
            if (!Mathf.Approximately(modelScale, 1f))
            {
                root.transform.localScale = new Vector3(modelScale, modelScale, modelScale);
            }
            return root;
        }

        /// <summary>
        /// 2026-11-30 (Jesse): hangar parked ships — a visual-only
        /// build of a vehicle for display in the hangar (GoF2 style:
        /// your other ships parked around the featured one). Same
        /// mesh/material path as BuildVehicle, but NO gameplay
        /// components: no VehicleHealth, VehicleController,
        /// VehicleWeapon, missiles, turrets or target lock. This
        /// matters — TargetLockSystem.Awake overwrites the static
        /// Instance and builds scene-level markers, so adding one
        /// to a display model would clobber the player vehicle's
        /// lock (and destroying it afterwards would null the
        /// Instance). Colliders are disabled (nothing in the hangar
        /// moves, and a static collider must never snag the featured
        /// vehicle on a switch); the exhaust flames stay off (they
        /// are built inactive — only a controller ever shows them).
        /// The caller parents/positions the returned root. It is
        /// never saved, never an NPC, never drivable.
        /// </summary>
        public static GameObject BuildDisplayVehicle(VehicleId id)
        {
            GameObject root = BuildVehicle(id, false, true);
            if (root == null)
            {
                return null;
            }
            root.name = "Display_" + id.ToString();
            foreach (Collider collider in root.GetComponentsInChildren<Collider>())
            {
                collider.enabled = false;
            }
            return root;
        }

        /// <summary>
        /// 2026-11-29 twin guns (Jesse): the 1989 movie car carries a
        /// machine gun on each front fender. The imported mesh has no
        /// gun barrels — it is symmetric (measured from the OBJ: the
        /// front-fender vertex bins mirror exactly left/right) — and
        /// the shared weapon muzzle is a single centre point, so the
        /// only in-game weapon visual was one centred flash/tracer.
        /// Add a visible barrel + mount on EACH front fender and a
        /// matching muzzle, and wire both to VehicleWeapon (Muzzle =
        /// right gun, Muzzle2 = left gun) so shots draw twin tracers
        /// and flashes. One raycast, one damage application — the
        /// second gun is visual only. Fender top measured from the
        /// OBJ: y 0.84 m at x +-0.55 m, z 1.4..1.9 m; barrels sit on
        /// the fenders at y 0.89 m, tips at z 2.12 m. Batmobile only.
        /// </summary>
        private static void AddBatmobileTwinGuns(GameObject root)
        {
            // Display models (hangar parked ships) have no weapon to
            // wire — the barrels are still built; only the muzzles
            // are skipped below.
            VehicleWeapon weapon = root.GetComponent<VehicleWeapon>();
            Material gunmetal = MatMetal("batmobileGun", new Color(0.08f, 0.08f, 0.09f), 0.45f, 0.5f);
            // Unity cylinder: 2 m tall (local Y), 1 m diameter.
            // Scale (d, len/2, d) with euler (90, 0, 0) turns the axis
            // onto Z (forward). Barrel 0.09 m dia x 0.8 m long; mount
            // 0.14 m dia x 0.25 m long, sunk into the fender.
            float gunX = 0.55f;
            float gunY = 0.89f;
            Vector3 barrelScale = new Vector3(0.09f, 0.40f, 0.09f);
            Vector3 baseScale = new Vector3(0.14f, 0.125f, 0.14f);
            Vector3 barrelEuler = new Vector3(90f, 0f, 0f);
            Part(root, "GunBarrelR", PrimitiveType.Cylinder, new Vector3(gunX, gunY, 1.70f), barrelScale, gunmetal, barrelEuler);
            Part(root, "GunBarrelL", PrimitiveType.Cylinder, new Vector3(-gunX, gunY, 1.70f), barrelScale, gunmetal, barrelEuler);
            Part(root, "GunBaseR", PrimitiveType.Cylinder, new Vector3(gunX, 0.875f, 1.38f), baseScale, gunmetal, barrelEuler);
            Part(root, "GunBaseL", PrimitiveType.Cylinder, new Vector3(-gunX, 0.875f, 1.38f), baseScale, gunmetal, barrelEuler);
            // Muzzles at the barrel tips; right = primary (keeps
            // FireShotAt behaviour), left = secondary (twin visuals).
            // No weapon on a display model — barrels only.
            if (weapon == null)
            {
                return;
            }
            GameObject muzzleR = new GameObject("MuzzleR");
            muzzleR.transform.SetParent(root.transform, false);
            muzzleR.transform.localPosition = new Vector3(gunX, gunY, 2.12f);
            GameObject muzzleL = new GameObject("MuzzleL");
            muzzleL.transform.SetParent(root.transform, false);
            muzzleL.transform.localPosition = new Vector3(-gunX, gunY, 2.12f);
            weapon.Muzzle = muzzleR.transform;
            weapon.Muzzle2 = muzzleL.transform;
            // The shared centre muzzle is unused on the Batmobile now.
            Transform centreMuzzle = root.transform.Find("Muzzle");
            if (centreMuzzle != null)
            {
                UnityEngine.Object.Destroy(centreMuzzle.gameObject);
            }
        }

        /// <summary>
        /// The tail shared by every vehicle build: health, controller,
        /// weapon and the muzzle children. Kept in one place so
        /// BuildVehicle and BuildModVehicle cannot drift apart.
        /// Hardpoints (2026-11-29): the gun fires from the PRIMARY
        /// mounts (Muzzle = first, Muzzle2 = second when there are
        /// two — the twin-barrel converge behaviour is unchanged:
        /// one raycast, one damage application, the second muzzle
        /// draws a second tracer + flash); the missile system gets
        /// the SECONDARY mounts as its launch rails; the player
        /// vehicle also gets the turret system on the TURRET mounts.
        /// A null hardpoint set (raiders built without one) falls
        /// back to the old single centre muzzle.
        /// </summary>
        private static void AttachCommonComponents(GameObject root, VehicleData data,
            Material thrusterMat, float frontZ, bool isPlayer, GameObject flyExhaust,
            HardpointSet hardpoints)
        {
            VehicleHealth health = root.AddComponent<VehicleHealth>();
            health.IsPlayer = isPlayer;

            VehicleController controller = root.AddComponent<VehicleController>();
            controller.IsPlayerVehicle = isPlayer;
            controller.SetData(data);
            // v5: the controller drives the thruster glow (boost/fly).
            // Null-safe: the DeLorean and mod meshes have no thruster bar.
            controller.ThrusterGlow = thrusterMat;
            // 2026-11-29: the controller toggles the underside flight
            // exhaust (flying-only). Null-safe: anything built without
            // it simply has no flight exhaust.
            controller.FlyExhaust = flyExhaust;

            VehicleWeapon weapon = root.AddComponent<VehicleWeapon>();
            weapon.IsPlayerControlled = isPlayer;
            // Gun muzzles from the primary hardpoints (Batmobile:
            // the twin-gun muzzles at ±0.55, 0.89, 2.12 — the
            // barrels are built by AddBatmobileTwinGuns after this
            // and overwrite both muzzles with the same positions).
            if (hardpoints != null && hardpoints.PrimaryMounts != null
                && hardpoints.PrimaryMounts.Length > 0)
            {
                GameObject muzzle = new GameObject("Muzzle");
                muzzle.transform.SetParent(root.transform, false);
                muzzle.transform.localPosition = hardpoints.PrimaryMounts[0];
                weapon.Muzzle = muzzle.transform;
                if (hardpoints.PrimaryMounts.Length > 1)
                {
                    GameObject muzzle2 = new GameObject("Muzzle2");
                    muzzle2.transform.SetParent(root.transform, false);
                    muzzle2.transform.localPosition = hardpoints.PrimaryMounts[1];
                    weapon.Muzzle2 = muzzle2.transform;
                }
            }
            else
            {
                GameObject muzzle = new GameObject("Muzzle");
                muzzle.transform.SetParent(root.transform, false);
                muzzle.transform.localPosition = new Vector3(0f, 1.3f, frontZ + 0.3f);
                weapon.Muzzle = muzzle.transform;
            }

            // 2026-11-29: lock-on missiles (secondary weapon) — the
            // PLAYER vehicle only. NPC/raider builds (isPlayer =
            // false) never get one; the system reads the player's
            // input and the NPC spawner, and only exists here.
            // Missiles launch from the SECONDARY mounts (falling back
            // to the gun muzzle when a vehicle has none).
            if (isPlayer)
            {
                VehicleMissileSystem missiles = root.AddComponent<VehicleMissileSystem>();
                if (hardpoints != null && hardpoints.SecondaryMounts != null
                    && hardpoints.SecondaryMounts.Length > 0)
                {
                    Transform[] rails = new Transform[hardpoints.SecondaryMounts.Length];
                    for (int i = 0; i < rails.Length; i++)
                    {
                        GameObject rail = new GameObject("SecondaryMount" + i);
                        rail.transform.SetParent(root.transform, false);
                        rail.transform.localPosition = hardpoints.SecondaryMounts[i];
                        rails[i] = rail.transform;
                    }
                    missiles.LaunchPoints = rails;
                }
                // 2026-11-29 turrets: auto-targeting turret system
                // on the vehicle's 2 turret mounts (always length 2;
                // the fitted/owned state comes from the loadout
                // store, so an empty slot builds no turret).
                VehicleTurretSystem turrets = root.AddComponent<VehicleTurretSystem>();
                turrets.TurretMounts = hardpoints != null && hardpoints.TurretMounts != null
                    ? hardpoints.TurretMounts
                    : new Vector3[0];
                // 2026-11-30 target lock + autopilot (Jesse): the
                // one player-held lock the missiles, turrets and gun
                // aim assist all read (LOCK / T cycles NPCs, AUTO /
                // Y cycles stations and engages the autopilot).
                // Player-only, like the missiles and turrets above.
                root.AddComponent<TargetLockSystem>();
            }

            // 2026-12-04 build #95 (Jesse): spinning wheels while
            // driving — add the spinner iff this vehicle has any
            // WheelInfo (procedural wheels carry one from Wheel();
            // imported / CD2 wheels get one from the Body split in
            // BuildVehicle). No WheelInfo (ships, hover vehicles,
            // mods, track vehicles) = no spinner, no behaviour change.
            WheelInfo[] wheelInfos = root.GetComponentsInChildren<WheelInfo>(true);
            if (wheelInfos != null && wheelInfos.Length > 0)
            {
                root.AddComponent<WheelSpinner>();
            }
        }

        public static GameObject BuildModVehicle(ModVehicleDef def)
        {
            return BuildModVehicle(def, false);
        }

        /// <summary>
        /// Builds a player mod vehicle from a ModVehicleDef (see Mods/).
        /// Mesh + textures are loaded from the mod folder on disk at
        /// build time (never from Resources). Returns null if the mesh
        /// cannot be loaded — the caller (GameManager) falls back to the
        /// built-in current vehicle in that case. displayOnly skips
        /// the gameplay components (see BuildDisplayModVehicle).
        /// </summary>
        public static GameObject BuildModVehicle(ModVehicleDef def, bool displayOnly)
        {
            if (def == null)
            {
                return null;
            }
            // 2026-11-30 (garage equipment): fitted GoF2 equipment applies
            // to mod vehicles too (shield / armour hull, compressor cargo,
            // thruster turn rate — see VehicleData.WithEquipment). Booster,
            // scanner and weapon-mod effects read the store live, as for
            // built-ins. BuildModVehicle runs only for the player spawn.
            VehicleData data = def.ToVehicleData()
                .WithEquipment(EquipmentLoadoutStore.KeyForMod(def.Id));
            GameObject root = new GameObject("Mod_" + def.Id);

            Mesh mesh = ModManager.LoadModMesh(def);
            if (mesh == null)
            {
                Debug.LogError("[VehicleBuilder] Mod vehicle '" + def.Id + "' has no loadable mesh; not building.");
                UnityEngine.Object.Destroy(root);
                return null;
            }
            GameObject body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, def.GroundOffset, 0f);
            body.transform.localScale = new Vector3(def.Scale, def.Scale, def.Scale);
            MeshFilter filter = body.AddComponent<MeshFilter>();
            filter.mesh = mesh;
            MeshRenderer renderer = body.AddComponent<MeshRenderer>();
            Material material = ModManager.LoadModMaterial(def);
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }
            else
            {
                renderer.sharedMaterial = MatMetal("modFallbackBody",
                    new Color(0.72f, 0.78f, 0.85f), 0.35f, 0.5f); // 2026-11-29 graphics pass: metallic 0.6 -> 0.35 (no probes)
            }

            float frontZ = def.FrontZ > 0f ? def.FrontZ : 2.1f;
            Vector3 colliderCenter = def.ColliderCenter;
            Vector3 colliderSize = def.ColliderSize;
            if (colliderSize.sqrMagnitude <= 0f)
            {
                colliderCenter = new Vector3(0f, 0.65f, 0f);
                colliderSize = new Vector3(1.9f, 1.3f, 4.3f);
            }
            AddCollider(root, colliderCenter, colliderSize);
            // 2026-11-29 hardpoints: mod.json fields when present,
            // else derivations — the fly jets come from the mesh's
            // own underside (DeriveExhaustFromMesh), never the
            // collider corners (the old rule put the Batwing's jets
            // outside its wings). The rear turbine flame sits at
            // the engineMounts hardpoint where present, else the
            // rear centre from the collider; its diameter scales
            // with the collider width (0.30–0.50 m).
            HardpointSet hp = Hardpoints.ForMod(def, mesh);
            // 2026-12-01 Model Settings (Jesse): per-model hardpoint
            // overrides for mod vehicles too — same store, keyed
            // "mod:<folder id>" (the stable mod identity). Stored
            // as BASE values; the root scale below scales them with
            // the model, same as for built-ins.
            hp = VehicleHardpointStore.GetEffective(VehicleHardpointStore.KeyForMod(def.Id), hp);
            Vector3[] exhaustPorts = hp.ExhaustPorts;
            if (exhaustPorts == null || exhaustPorts.Length == 0)
            {
                exhaustPorts = Hardpoints.DefaultExhaustFromCollider(colliderCenter, colliderSize);
            }
            GameObject flyExhaust = AddFlyExhaust(root, exhaustPorts);
            Vector3[] engineMounts = hp.EngineMounts != null && hp.EngineMounts.Length > 0
                ? hp.EngineMounts
                : new Vector3[] { new Vector3(0f, colliderCenter.y, -colliderSize.z * 0.5f - 0.05f) };
            float flameDiameter = Mathf.Clamp(colliderSize.x * 0.2f, 0.30f, 0.50f);
            // 2026-12-01 exhaust: the mod's own exhaust (mod.json)
            // is the fallback; the per-model store overrides it.
            VehicleExhaustStore.VehicleExhaustSettings modExhaustSettings =
                VehicleExhaustStore.GetEffective(VehicleExhaustStore.KeyForMod(def.Id),
                    VehicleExhaustStore.FromModDef(def));
            RearExhaustParts rearExhaust = AddRearExhaustFlame(root, engineMounts,
                flameDiameter, null, null, false, modExhaustSettings);
            // Mod vehicles have no thruster bar: ThrusterGlow stays null.
            // Display models skip the gameplay components entirely —
            // see BuildDisplayModVehicle. The exhaust flames are
            // built inactive and only a controller ever shows them,
            // so a display model never flames.
            if (displayOnly)
            {
                // 2026-12-18 build #403: mod preview/parked ships show
                // their fitted turrets attached (visual only).
                DisplayTurretVisuals displayTurrets =
                    root.AddComponent<DisplayTurretVisuals>();
                displayTurrets.VehicleKey = WeaponLoadoutStore.KeyForMod(def.Id);
                displayTurrets.TurretMounts = hp != null ? hp.TurretMounts : null;
            }
            if (!displayOnly)
            {
                AttachCommonComponents(root, data, null, frontZ, true, flyExhaust, hp);
                VehicleController exhaustController = root.GetComponent<VehicleController>();
                if (exhaustController != null && rearExhaust != null)
                {
                    exhaustController.ThrusterFlameBlues = rearExhaust.FlameBlues;
                    exhaustController.ThrusterFlameCores = rearExhaust.FlameCores;
                    exhaustController.ThrusterFlameAnchorZs = rearExhaust.AnchorZs;
                    exhaustController.ThrusterGlowSpill = rearExhaust.GlowSpill;
                    exhaustController.FlameColor = modExhaustSettings.Color;
                    exhaustController.FlameBaseLength = rearExhaust.BaseLength;
                    exhaustController.FlameCoreBaseLength = rearExhaust.CoreBaseLength;
                    exhaustController.FlameBlueGlow = rearExhaust.BlueMat;
                    exhaustController.FlameCoreGlow = rearExhaust.WhiteMat;
                    exhaustController.FlameOuterGlow = rearExhaust.FlameMat;
                }
            }
            // 2026-12-01 Model Settings (Jesse): per-model size
            // multiplier for mod vehicles — FREE, PlayerPrefs, on
            // top of the mod's own def.Scale (Body child): the root
            // scale covers mesh, collider, hardpoints, exhaust and
            // GroundOffset together, exactly like BuildVehicle.
            float userScale = VehicleScaleStore.GetScale(VehicleScaleStore.KeyForMod(def.Id));
            if (!Mathf.Approximately(userScale, 1f))
            {
                root.transform.localScale = new Vector3(userScale, userScale, userScale);
            }
            return root;
        }

        /// <summary>
        /// 2026-11-30 (Jesse): hangar preview — a visual-only build
        /// of a MOD vehicle for the try-before-you-buy hangar
        /// preview. Same rule as BuildDisplayVehicle: the
        /// mesh/material path runs, but NO gameplay components
        /// (AttachCommonComponents would add TargetLockSystem and
        /// clobber the player vehicle's lock) and the colliders are
        /// disabled. Never saved, never an NPC, never drivable.
        /// </summary>
        public static GameObject BuildDisplayModVehicle(ModVehicleDef def)
        {
            GameObject root = BuildModVehicle(def, true);
            if (root == null)
            {
                return null;
            }
            root.name = "Display_Mod_" + def.Id;
            foreach (Collider collider in root.GetComponentsInChildren<Collider>())
            {
                collider.enabled = false;
            }
            return root;
        }

        /// <summary>URP Lit shader lookup with the same fallback chain as
        /// Mat()/MatMetal() (Lit → Unlit → InternalErrorShader).</summary>
        /// <summary>
        /// Loads a vehicle texture by a spec path. Spec texture
        /// fields carry the file extension ("Betty_tex0.png",
        /// "Gof3Shared/ship_..._grgath.png"), but Resources.Load
        /// takes an extension-less path — with the extension it
        /// returns null, so the vehicle rendered flat (GoF2 Betty
        /// showed untextured grey, GoF3 ships lost every map).
        /// Strips a trailing extension when one is present; an
        /// already extension-less path (DeLorean, Batmobile,
        /// ground textures) passes through unchanged.
        /// </summary>
        private static Texture2D LoadVehicleTexture(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }
            string p = path;
            int dot = p.LastIndexOf('.');
            int slash = p.LastIndexOf('/');
            if (dot > slash)
            {
                p = p.Substring(0, dot);
            }
            return Resources.Load<Texture2D>(p);
        }

        internal static Shader FindLitShader()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                shader = Shader.Find("Hidden/InternalErrorShader");
            }
            return shader;
        }

        /// <summary>
        /// DeLorean material, built in code from the imported textures
        /// (Resources/DeLorean/): diffuse as Base Map, normal_specular
        /// as Normal Map, metallic + roughness composed at runtime into
        /// a MetallicGlossMap (R = metallic, A = 1 - roughness), ao as
        /// Occlusion Map. ORM is NOT used (metallic/roughness already
        /// carry the same data); edge/height are not URP Lit inputs.
        /// If the compose step fails, scalar _Metallic 0.9 /
        /// _Smoothness 0.6 are used instead — EXCEPT that DeLoreanMaterial
        /// now overrides that fallback to 0.35/0.45 when no
        /// MetallicGlossMap was composed (same proven fix as the
        /// Batmobile): the metallic map is imported non-readable, so
        /// the compose always fails for this car and 0.9 would render
        /// it as a black silhouette with no reflection probe. The
        /// override only fires when no map exists, so a readable
        /// metallic map still drives the material. The material is cached —
        /// the DeLorean is a single built-in vehicle, not per-instance.
        /// </summary>
        private static Material DeLoreanMaterial()
        {
            Material cached;
            if (materialCache.TryGetValue("deloreanBody", out cached))
            {
                return cached;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for the DeLorean material.");
                return null;
            }
            Texture2D diffuse = Resources.Load<Texture2D>("DeLorean/diffuse");
            Texture2D normal = Resources.Load<Texture2D>("DeLorean/normal_specular");
            Texture2D metallic = Resources.Load<Texture2D>("DeLorean/metallic");
            Texture2D roughness = Resources.Load<Texture2D>("DeLorean/roughness");
            Texture2D ao = Resources.Load<Texture2D>("DeLorean/ao");
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(
                diffuse, normal, metallic, roughness, ao, null, shader);
            if (mat == null)
            {
                return null;
            }
            // 2026-11-29 graphics pass: override the loader's 0.9/0.6
            // metallic fallback when no MetallicGlossMap was composed
            // (the metallic map is non-readable, so the compose fails
            // for this car) — satin stainless paint, matching the
            // Batmobile's proven 0.35/0.45. A readable metallic map
            // still drives the material untouched.
            if (mat.GetTexture("_MetallicGlossMap") == null)
            {
                mat.SetFloat("_Metallic", 0.35f);
                mat.SetFloat("_Smoothness", 0.45f);
            }
            materialCache["deloreanBody"] = mat;
            return mat;
        }

        /// <summary>
        /// Batmobile material, built in code from the single imported
        /// texture (Resources/Batmobile/): diffuse as Base Map only.
        /// There are NO normal / metallic / roughness / AO maps, so
        /// RuntimeTextureLoader.BuildVehicleMaterial falls through to
        /// its scalar fallback: _Metallic 0.9 / _Smoothness 0.6.
        /// 2026-11-29 texture fix (Jesse: "looks like it's missing
        /// it's textures" — fix2 phone test, 3 screenshots): that
        /// fallback is WRONG for this car and is the whole bug. The
        /// texture is 98.7% pure black (mean RGB 1.6,1.2,1.0; the
        /// only content is a 46-row strip at V 0.005-0.027 with
        /// grey/cream/red blocks, and all UVs live in that strip),
        /// so a metallic-0.9 material has almost no diffuse term
        /// (x0.1) and its specular reflects only the dark purple
        /// sunset sky — there is no reflection probe / envmap on the
        /// phone — so the car renders as a flat black silhouette
        /// (only the flat wheel hubs catch a warm sun glint, hence
        /// the bronze hubs in the screenshots). The texture IS in
        /// the APK and IS applied (proven in fix2's
        /// global-metadata.dat + the transcoded texture asset);
        /// nothing is missing, the material just hides it. The
        /// three.js preview viewer renders this same mesh+texture
        /// correctly with metalness 0.35 / roughness 0.55, so the
        /// fix matches it exactly: _Metallic 0.35 / _Smoothness
        /// 0.45. The diffuse term then dominates, the warm sun +
        /// trilight ambient shade the body, and the texture's
        /// grey/cream/red details show. The car stays black (it IS
        /// a black car on a black texture) but with visible form
        /// and detail, like the preview. A brighter / more detailed
        /// look would need the texture itself repainted (separate
        /// asset job — the UVs only use a 46-row strip of it).
        /// The material is cached — the Batmobile is a single
        /// built-in vehicle, not per-instance.
        /// </summary>
        private static Material BatmobileMaterial()
        {
            Material cached;
            if (materialCache.TryGetValue("batmobileBody", out cached))
            {
                return cached;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for the Batmobile material.");
                return null;
            }
            Texture2D diffuse = Resources.Load<Texture2D>("Batmobile/diffuse");
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(
                diffuse, null, null, null, null, null, shader);
            if (mat == null)
            {
                return null;
            }
            // 2026-11-29: override the loader's 0.9/0.6 metallic
            // fallback (see the doc comment above) — satin black
            // paint, matching the preview viewer's proven
            // metalness 0.35 / roughness 0.55.
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Smoothness", 0.45f);
            materialCache["batmobileBody"] = mat;
            return mat;
        }

        /// <summary>
        /// Tumbler material (2026-12-02 build #51), built in code
        /// from the single imported texture (Resources/Tumbler/):
        /// diffuse as Base Map only — same shape as
        /// BatmobileMaterial, same reason for the override: the
        /// runtime world has NO reflection probes, so the loader's
        /// metallic-0.9 fallback would read as a flat black
        /// silhouette. This texture actually carries panel detail
        /// (mean RGB 30.9/29.2/27.7, only 5.8% near-black — unlike
        /// the 1989 Batmobile's 98.7% pure-black texture), and the
        /// preview viewer renders this mesh+texture correctly at
        /// metalness 0.35 / roughness 0.55, so the fix matches it:
        /// _Metallic 0.35 / _Smoothness 0.45. The material is
        /// cached — the Tumbler is a single built-in vehicle.
        /// </summary>
        private static Material TumblerMaterial()
        {
            Material cached;
            if (materialCache.TryGetValue("tumblerBody", out cached))
            {
                return cached;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for the Tumbler material.");
                return null;
            }
            Texture2D diffuse = Resources.Load<Texture2D>("Tumbler/diffuse");
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(
                diffuse, null, null, null, null, null, shader);
            if (mat == null)
            {
                return null;
            }
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Smoothness", 0.45f);
            materialCache["tumblerBody"] = mat;
            return mat;
        }

        /// <summary>
        /// RoboCop Car material (2026-12-10 build #323), built in
        /// code from the single imported texture
        /// (Resources/RoboCopCar/): diffuse as Base Map only — same
        /// shape as TumblerMaterial, same reason for the override:
        /// the runtime world has NO reflection probes, so the
        /// loader's metallic-0.9 fallback would read as a flat black
        /// silhouette. This texture actually carries panel detail
        /// (2048x2048, mean RGB 43.1/45.7/45.7, only 1.2%
        /// near-black — unlike the 1989 Batmobile's 98.7% pure-black
        /// texture), and the preview viewer renders this mesh+texture
        /// correctly at metalness 0.35 / roughness 0.55, so the fix
        /// matches it: _Metallic 0.35 / _Smoothness 0.45. The
        /// material is cached — the RoboCop Car is a single built-in
        /// vehicle.
        /// </summary>
        private static Material RoboCopCarMaterial()
        {
            Material cached;
            if (materialCache.TryGetValue("roboCopCarBody", out cached))
            {
                return cached;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for the RoboCop Car material.");
                return null;
            }
            Texture2D diffuse = Resources.Load<Texture2D>("RoboCopCar/diffuse");
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(
                diffuse, null, null, null, null, null, shader);
            if (mat == null)
            {
                return null;
            }
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Smoothness", 0.45f);
            materialCache["roboCopCarBody"] = mat;
            return mat;
        }

        /// <summary>
        /// Iron Man material (2026-12-11 build #364), built in
        /// code from the single imported texture
        /// (Resources/IronMan/): diffuse as Base Map only — same
        /// shape as RoboCopCarMaterial, same reason for the
        /// override: the runtime world has NO reflection probes,
        /// so a high-metallic fallback would read as a flat dark
        /// silhouette. _Metallic 0.35 / _Smoothness 0.45 matches
        /// the RoboCop Car's preview-verified values; the
        /// 2048x2048 atlas carries the red/gold armour detail.
        /// The material is cached — Iron Man is a single
        /// built-in vehicle.
        /// </summary>
        private static Material IronManMaterial()
        {
            Material cached;
            if (materialCache.TryGetValue("ironManBody", out cached))
            {
                return cached;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for the Iron Man material.");
                return null;
            }
            Texture2D diffuse = Resources.Load<Texture2D>("IronMan/diffuse");
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(
                diffuse, null, null, null, null, null, shader);
            if (mat == null)
            {
                return null;
            }
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Smoothness", 0.45f);
            materialCache["ironManBody"] = mat;
            return mat;
        }

        /// <summary>
        /// Ornithopter material (2026-12-13 build #382),
        /// built in code from the single baked atlas
        /// (Resources/Ornithopter/): diffuse as Base Map
        /// only — same shape as IronManMaterial.
        /// _Metallic 0.35 / _Smoothness 0.45.
        /// </summary>
        private static Material OrnithopterMaterial()
        {
            Material cached;
            if (materialCache.TryGetValue("ornithopterBody", out cached))
            {
                return cached;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for the Ornithopter material.");
                return null;
            }
            Texture2D diffuse = Resources.Load<Texture2D>("Ornithopter/diffuse");
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(
                diffuse, null, null, null, null, null, shader);
            if (mat == null)
            {
                return null;
            }
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Smoothness", 0.45f);
            materialCache["ornithopterBody"] = mat;
            return mat;
        }

        /// <summary>
        /// Ecto-1 material (2026-12-13 build #383), built in
        /// code from the single diffuse texture
        /// (Resources/Ecto1/): diffuse as Base Map only — same
        /// shape as OrnithopterMaterial.
        /// _Metallic 0.35 / _Smoothness 0.45.
        /// </summary>
        private static Material Ecto1Material()
        {
            Material cached;
            if (materialCache.TryGetValue("ecto1Body", out cached))
            {
                return cached;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for the Ecto-1 material.");
                return null;
            }
            Texture2D diffuse = Resources.Load<Texture2D>("Ecto1/diffuse");
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(
                diffuse, null, null, null, null, null, shader);
            if (mat == null)
            {
                return null;
            }
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Smoothness", 0.45f);
            materialCache["ecto1Body"] = mat;
            return mat;
        }

        // 2026-12-14 build #385 (v377): shared builder/material for
        // six downloaded vehicles. Materials double-sided (all source
        // materials doubleSided; Cybertruck holes lesson) + alpha-clip
        // so JP logo/number/window decals don't show opaque rectangles.
        /// <summary>Build #402 (Jesse, 2026-12-18): KITT red
        /// scanner — eight emissive red segments centred in
        /// the nose slot between the pop-up headlight covers,
        /// just below the hood top edge and above the lower
        /// fog-light grilles (front reference), total width
        /// 0.85 m (~31% of the 2.68 m body), following the
        /// pointed nose curve (centre forward, ends back and
        /// yawed outward), tilted top-back with the nose
        /// slope. Static glow, no sweep animation; plus a
        /// small red point light so the nose reads at night.
        /// Seasonal texture modifiers repaint the body only;
        /// the scanner stays red.</summary>
        private static void AddKittScannerGlow(GameObject root)
        {
            Material lens = MatFreshGlow(new Color(1.0f, 0.08f, 0.10f));
            if (lens != null)
            {
                lens.SetColor("_EmissionColor", new Color(2.60f, 0.12f, 0.14f));
                for (int i = 0; i < 8; i++)
                {
                    float sx = (i - 3.5f) * 0.108f;
                    GameObject go = Part(root, "KittScannerGlow",
                        PrimitiveType.Cube,
                        new Vector3(sx,
                            0.700f - 0.015f * Mathf.Abs(sx) / 0.378f,
                            3.415f - 0.17f * Mathf.Abs(sx)),
                        new Vector3(0.096f, 0.062f, 0.025f), lens,
                        new Vector3(-22f, sx * 45f, 0f));
                    Collider collider = go.GetComponent<Collider>();
                    if (collider != null)
                    {
                        Object.Destroy(collider);
                    }
                    Renderer renderer = go.GetComponent<Renderer>();
                    renderer.shadowCastingMode =
                        UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
            }
            GameObject glowObject = new GameObject("KittScannerLight");
            glowObject.transform.SetParent(root.transform, false);
            glowObject.transform.localPosition = new Vector3(0f, 0.72f, 3.55f);
            Light glow = glowObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1.0f, 0.10f, 0.12f);
            glow.intensity = 6f;
            glow.range = 4f;
            glow.shadows = LightShadows.None;
            glow.enabled = true;
        }

        /// <summary>2026-12-17 build #401 (v393, Jesse):
        /// Green Hornet Car headlights glow green in game — four
        /// emissive green lens discs over the quad headlights
        /// (MatFreshGlow pattern, HDR emission) plus a mirrored
        /// pair of green spotlights shining forward (+Z nose,
        /// DiveLights pattern, no shadows). Always on: visible
        /// in the hangar preview and while driving/flying, day
        /// and night — not just the green texture tint.</summary>
        private static void AddGreenHornetHeadlightGlow(GameObject root)
        {
            // Build #402 (Jesse, 2026-12-18): headlight colour
            // is medium muted green #6A9D5D = rgb(106, 157, 93).
            // The #401 bright cyan-green (emission 0.20/2.40/0.80)
            // blew out cyan/white in game (screenshot
            // 1003618907_3_citl.jpg); lens base + spotlight use
            // the exact #6A9D5D hue and emission is that hue at
            // 1.35x, so the glow reads muted green, not cyan.
            Color hornetGreen = new Color(
                106f / 255f, 157f / 255f, 93f / 255f);
            Material lens = MatFreshGlow(hornetGreen);
            if (lens != null)
            {
                lens.SetColor("_EmissionColor", new Color(
                    106f / 255f * 1.35f, 157f / 255f * 1.35f,
                    93f / 255f * 1.35f));
                float[] lensX = { -1.17f, -0.80f, 0.80f, 1.17f };
                for (int i = 0; i < lensX.Length; i++)
                {
                    GameObject go = Part(root, "GreenHornetHeadlightGlow",
                        PrimitiveType.Sphere,
                        new Vector3(lensX[i], 1.12f, 3.40f),
                        new Vector3(0.34f, 0.34f, 0.12f), lens);
                    Collider collider = go.GetComponent<Collider>();
                    if (collider != null)
                    {
                        Object.Destroy(collider);
                    }
                    Renderer renderer = go.GetComponent<Renderer>();
                    renderer.shadowCastingMode =
                        UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
            }
            float[] spotX = { -0.98f, 0.98f };
            for (int i = 0; i < spotX.Length; i++)
            {
                GameObject spotObject = new GameObject("GreenHornetHeadlightSpot");
                spotObject.transform.SetParent(root.transform, false);
                spotObject.transform.localPosition =
                    new Vector3(spotX[i], 1.12f, 3.45f);
                Light spot = spotObject.AddComponent<Light>();
                spot.type = LightType.Spot;
                // #6A9D5D muted green (see lens note above);
                // intensity eased 900 -> 600 so the pool of
                // light stays muted, not blown pale.
                spot.color = new Color(
                    106f / 255f, 157f / 255f, 93f / 255f);
                spot.intensity = 600f;
                spot.range = 45f;
                spot.spotAngle = 42f;
                spot.innerSpotAngle = 24f;
                spot.shadows = LightShadows.None;
                spot.enabled = true;
            }
        }

        private static RearExhaustParts BuildDownloadedVehicle377(GameObject root, HardpointSet hp,
            string resource, string cacheKey, float scale, float yOffset,
            float width, float height, float length, VehicleExhaustStore.VehicleExhaustSettings exhaustSettings,
            float flameDiameter = 0.50f)
        {
            Mesh mesh = Resources.Load<Mesh>(resource + "/" + resource);
            if (mesh != null)
            {
                GameObject body = new GameObject("Body");
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, yOffset, 0f);
                body.transform.localScale = new Vector3(scale, scale, scale);
                MeshFilter filter = body.AddComponent<MeshFilter>();
                filter.mesh = mesh;
                MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = DownloadedMaterial377(resource, cacheKey);
            }
            else
            {
                Debug.LogError("[VehicleBuilder] " + cacheKey + " mesh not found at Resources/" + resource + " — fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, yOffset, 0f),
                    new Vector3(width, height, length),
                    MatMetal(cacheKey + "Fallback", new Color(0.45f, 0.45f, 0.45f), 0.35f, 0.5f));
            }
            AddCollider(root, new Vector3(0f, yOffset, 0f), new Vector3(width, height, length));
            return AddRearExhaustFlame(root, hp.EngineMounts, flameDiameter, null, null, false, exhaustSettings);
        }

        private static Material DieCastMaterial(string resource)
        {
            Material cached;
            if (materialCache.TryGetValue(resource + "DieCast", out cached)) return cached;
            Shader shader = FindLitShader();
            if (shader == null) return null;
            Texture2D diffuse = Resources.Load<Texture2D>(resource);
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(diffuse, null, null, null, null, null, shader);
            if (mat == null) return null;
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Smoothness", 0.55f);
            mat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            mat.SetFloat("_CullMode", (float)UnityEngine.Rendering.CullMode.Off);
            mat.doubleSidedGI = true;
            materialCache[resource + "DieCast"] = mat;
            return mat;
        }

        private static Material DownloadedMaterial377(string resource, string cacheKey)
        {
            Material cached;
            if (materialCache.TryGetValue(cacheKey + "Body377", out cached)) return cached;
            Shader shader = FindLitShader();
            if (shader == null) return null;
            Texture2D diffuse = Resources.Load<Texture2D>(resource + "/diffuse");
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(diffuse, null, null, null, null, null, shader);
            if (mat == null) return null;
            mat.SetFloat("_Metallic", 0.25f);
            mat.SetFloat("_Smoothness", 0.45f);
            mat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            mat.SetFloat("_CullMode", (float)UnityEngine.Rendering.CullMode.Off);
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.5f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.doubleSidedGI = true;
            materialCache[cacheKey + "Body377"] = mat;
            return mat;
        }

        /// <summary>
        /// Cybertruck material (2026-12-14 build #384), built in
        /// code from the single baked diffuse atlas
        /// (Resources/Cybertruck/): diffuse as Base Map only —
        /// same shape as Ecto1Material. The source GLB has no
        /// textures; its 8 flat material colours (grey body,
        /// black tyres/lower body, dark glass, white front /
        /// red rear light bars) are baked into the atlas.
        /// _Metallic 0.35 / _Smoothness 0.45 (no reflection
        /// probes in the runtime world — higher metallic would
        /// read near-black, same as the other hero vehicles).
        /// </summary>
        private static Material CybertruckMaterial()
        {
            Material cached;
            if (materialCache.TryGetValue("cybertruckBody", out cached))
            {
                return cached;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for the Cybertruck material.");
                return null;
            }
            Texture2D diffuse = Resources.Load<Texture2D>("Cybertruck/diffuse");
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(
                diffuse, null, null, null, null, null, shader);
            if (mat == null)
            {
                return null;
            }
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Smoothness", 0.45f);
            // v377: source GLB is inward-wound with every
            // material doubleSided — the OBJ winding/normals
            // are flipped outward, and the material stays
            // double-sided like the source so open-shell
            // panels never read as holes (Jesse v376).
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.SetFloat("_CullMode", 0f);
            mat.doubleSidedGI = true;
            materialCache["cybertruckBody"] = mat;
            return mat;
        }

        /// <summary>
        /// Batpod material (2026-12-02 build #53), built in code
        /// from the single imported texture (Resources/Batpod/):
        /// diffuse as Base Map only — same shape as
        /// TumblerMaterial, same reason for the override: the
        /// runtime world has NO reflection probes, so the loader's
        /// metallic-0.9 fallback would read as a flat black
        /// silhouette. This texture is a flat 36-colour palette
        /// (1024x1024, mean RGB 64.2/64.5/65.0, 30.1% near-black)
        /// — greyer than the Tumbler's panelled texture — and the
        /// preview viewer renders this mesh+texture correctly at
        /// metalness 0.35 / roughness 0.55, so the fix matches it:
        /// _Metallic 0.35 / _Smoothness 0.45. The material is
        /// cached — the Batpod is a single built-in vehicle.
        /// </summary>
        private static Material BatpodMaterial()
        {
            Material cached;
            if (materialCache.TryGetValue("batpodBody", out cached))
            {
                return cached;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for the Batpod material.");
                return null;
            }
            Texture2D diffuse = Resources.Load<Texture2D>("Batpod/diffuse");
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(
                diffuse, null, null, null, null, null, shader);
            if (mat == null)
            {
                return null;
            }
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Smoothness", 0.45f);
            materialCache["batpodBody"] = mat;
            return mat;
        }

        /// <summary>
        /// Second Tumbler material (2026-12-02 build #54), built in
        /// code from the single imported texture
        /// (Resources/TumblerRigged/): diffuse as Base Map only —
        /// same shape as TumblerMaterial, same reason for the
        /// override: the runtime world has NO reflection probes, so
        /// the loader's metallic-0.9 fallback would read as a flat
        /// black silhouette. This texture is the Body material's
        /// baseColor (2048x2048, mean RGB 33.7/32.9/33.1, 7.3%
        /// near-black) — the other 8 baseColor textures (tyres,
        /// wheels, interior, small/medium parts, undercarriage)
        /// were NOT staged, so every part samples this one texture
        /// with its own UVs; all nine are dark (means 13-48), so
        /// the error is bounded (dark parts stay dark). The Glass
        /// canopy (baseColorFactor 0.8 grey, alpha 0.47) renders as
        /// dark body texture instead of light grey glass — the same
        /// class of compromise as build #51's unstaged emissive.
        /// The 9 blue-dominant images in the GLB are NORMAL maps,
        /// not colour. The preview viewer renders this mesh+texture
        /// correctly at metalness 0.35 / roughness 0.55, so the fix
        /// matches it: _Metallic 0.35 / _Smoothness 0.45. The
        /// material is cached — the second Tumbler is a single
        /// built-in vehicle.
        /// </summary>
        private static Material TumblerRiggedMaterial()
        {
            Material cached;
            if (materialCache.TryGetValue("tumblerRiggedBody", out cached))
            {
                return cached;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for the second Tumbler material.");
                return null;
            }
            Texture2D diffuse = Resources.Load<Texture2D>("TumblerRigged/diffuse");
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(
                diffuse, null, null, null, null, null, shader);
            if (mat == null)
            {
                return null;
            }
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Smoothness", 0.45f);
            materialCache["tumblerRiggedBody"] = mat;
            return mat;
        }

        /// <summary>
        /// Tumbler + Canon material (2026-12-03 build #56), built in
        /// code from the single imported texture
        /// (Resources/TumblerCanon/): diffuse as Base Map only —
        /// same shape as TumblerMaterial, same reason for the
        /// override: the runtime world has NO reflection probes, so
        /// the loader's metallic-0.9 fallback would read as a flat
        /// black silhouette. This texture is the GLB's baseColor
        /// image 0 (2048x2048 JPEG converted to PNG, desert-camo
        /// tan, mean RGB 124.1/113.5/74.7) — the other two GLB
        /// images (metallicRoughness, normal) were NOT staged, one
        /// PNG deliverable like the first Tumbler. The preview
        /// viewer renders this mesh+texture correctly at metalness
        /// 0.35 / roughness 0.55, so the fix matches it:
        /// _Metallic 0.35 / _Smoothness 0.45. The material is
        /// cached — the Tumbler + Canon is a single built-in
        /// vehicle.
        /// </summary>
        private static Material TumblerCanonMaterial()
        {
            Material cached;
            if (materialCache.TryGetValue("tumblerCanonBody", out cached))
            {
                return cached;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for the Tumbler + Canon material.");
                return null;
            }
            Texture2D diffuse = Resources.Load<Texture2D>("TumblerCanon/diffuse");
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(
                diffuse, null, null, null, null, null, shader);
            if (mat == null)
            {
                return null;
            }
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Smoothness", 0.45f);
            materialCache["tumblerCanonBody"] = mat;
            return mat;
        }

        /// <summary>
        /// 2026-12-03 build #55: Tumbler + Tank Tracks material
        /// (Resources/TumblerTracks/): diffuse as Base Map only —
        /// same shape as TumblerMaterial, same reason for the
        /// override: the runtime world has NO reflection probes, so
        /// the loader's metallic-0.9 fallback would read as a flat
        /// black silhouette. This texture is the GLB's baseColor
        /// image 0 (2048x2048 JPEG converted to PNG, grey digital
        /// camo, mean RGB 57.9/58.2/60.0) — the other two GLB
        /// images (metallicRoughness, normal) were NOT staged, one
        /// PNG deliverable like the first Tumbler. The preview
        /// viewer renders this mesh+texture correctly at metalness
        /// 0.35 / roughness 0.55, so the fix matches it:
        /// _Metallic 0.35 / _Smoothness 0.45. The material is
        /// cached — the Tumbler + Tank Tracks is a single built-in
        /// vehicle.
        /// </summary>
        private static Material TumblerTracksMaterial()
        {
            Material cached;
            if (materialCache.TryGetValue("tumblerTracksBody", out cached))
            {
                return cached;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for the Tumbler + Tank Tracks material.");
                return null;
            }
            Texture2D diffuse = Resources.Load<Texture2D>("TumblerTracks/diffuse");
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(
                diffuse, null, null, null, null, null, shader);
            if (mat == null)
            {
                return null;
            }
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Smoothness", 0.45f);
            materialCache["tumblerTracksBody"] = mat;
            return mat;
        }

        /// <summary>
        /// 2026-11-29 driveships2: builds the Void Carrier V2 (converted
        /// AEM vehicle). The OBJ is centred at the origin, nose +Z, up +Y,
        /// in metres (converter: V5 flip, recentered, scaled to 6.5 m).
        /// The Body child sits at GroundOffset + HoverLift so the lowest
        /// point is at y = HoverLift (0). The mesh has one submesh (one
        /// material group) — the Material[] below MUST match that order
        /// (verify with the headless Editor import test: subMeshCount +
        /// per-submesh triangle counts vs the OBJ group counts). Returns
        /// frontZ (half the length). The underside flight exhaust is NOT
        /// built here — the common code below builds it from
        /// hp.ExhaustPorts (Hardpoints.ForVehicle has the VoidCarrierV2
        /// case). The rear turbine flame IS built here, at the stern
        /// engine mount, and returned via the out parameter. No thruster
        /// bar on imported vehicles (ThrusterGlow null, like the
        /// DeLorean).
        /// </summary>
        private static float BuildDriveships2Vehicle(GameObject root, VehicleId id, Vector3[] engineMounts, VehicleExhaustStore.VehicleExhaustSettings exhaustSettings, out RearExhaustParts rearExhaust)
        {
            rearExhaust = null;
            Driveships2VehicleSpec spec = Driveships2VehicleSpecs.Get(id);
            if (spec == null)
            {
                Debug.LogError("[VehicleBuilder] No driveships2 import spec for " + id + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(1.9f, 0.5f, 4.2f),
                    MatMetal("importFallbackBody", new Color(0.72f, 0.78f, 0.85f), 0.6f, 0.5f));
                AddCollider(root, new Vector3(0f, 1.0f, 0f), new Vector3(2.1f, 1.7f, 4.5f));
                return 2.25f;
            }
            Mesh mesh = Resources.Load<Mesh>(spec.ResourcePath + "/" + spec.ResourcePath);
            if (mesh != null)
            {
                GameObject body = new GameObject("Body");
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, spec.GroundOffset + spec.HoverLift, 0f);
                body.transform.localScale = Vector3.one;
                MeshFilter filter = body.AddComponent<MeshFilter>();
                filter.mesh = mesh;
                MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = BuildDriveships2Materials(id, spec);
            }
            else
            {
                Debug.LogError("[VehicleBuilder] Imported mesh not found at Resources/" + spec.ResourcePath + "/" + spec.ResourcePath + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(spec.Width, spec.Height * 0.5f, spec.Length),
                    MatMetal("importFallbackBody", new Color(0.72f, 0.78f, 0.85f), 0.6f, 0.5f));
            }
            Vector3 colliderCenter = new Vector3(0f, spec.GroundOffset + spec.HoverLift, 0f);
            Vector3 colliderSize = new Vector3(spec.Width, spec.Height, spec.Length);
            AddCollider(root, colliderCenter, colliderSize);
            // Rear turbine flame at the stern engine mount (measured:
            // body-local (0, -0.40, -3.25) + groundOffset 1.7751 —
            // the Hardpoints case carries the same mount; the caller
            // passes the EFFECTIVE mounts, so a user-moved engine
            // mount in Model Settings moves the flame with it).
            Vector3[] voidMounts = engineMounts != null && engineMounts.Length > 0
                ? engineMounts
                : new Vector3[] { new Vector3(0f, 1.38f, -3.25f) };
            rearExhaust = AddRearExhaustFlame(root, voidMounts,
                0.50f, null, null, false, exhaustSettings);
            return spec.FrontZ;
        }

        /// <summary>
        /// Builds the Material[] for one driveships2 vehicle, in the
        /// manifest's material order (== submesh order). URP Lit.
        /// Base colour + Base Map from the converter; Normal Map when
        /// present; the pre-composed MetallicGlossMap (R = metallic,
        /// A = smoothness) when present, otherwise the scalar metallic /
        /// smoothness. Emissive colour is the factor times
        /// emissiveStrength (HDR — not clamped), with the emissive
        /// texture as the Emission Map when present. Transparent
        /// materials use the VehicleWeapon transparent pattern.
        /// METALLIC CAP: the runtime world has NO reflection probes,
        /// so a high metallic reads almost BLACK (TownBuilder note;
        /// the Batmobile's 0.9 metallic reads as a flat black
        /// silhouette on the phone, 2026-11-29 — its fix overrides
        /// to 0.35 / 0.45 in fix3). Metallic is capped at 0.6 (the
        /// primitive vehicles' working range) and the shine comes
        /// from the sun's specular on a smooth surface instead.
        /// Materials are NOT cached: each vehicle instance gets its
        /// own set (the count is small — one vehicle at a time).
        /// </summary>
        private static Material[] BuildDriveships2Materials(VehicleId id, Driveships2VehicleSpec spec)
        {
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for driveships2 vehicle " + id + ".");
                return new Material[0];
            }
            Material[] mats = new Material[spec.Materials.Length];
            for (int i = 0; i < spec.Materials.Length; i++)
            {
                Driveships2VehicleMaterialSpec s = spec.Materials[i];
                Material mat = new Material(shader);
                mat.SetColor("_BaseColor", new Color(s.R, s.G, s.B, s.Alpha));
                if (!string.IsNullOrEmpty(s.BaseTexture))
                {
                    Texture2D diffuse = LoadVehicleTexture(spec.ResourcePath + "/" + s.BaseTexture);
                    if (diffuse != null)
                    {
                        mat.SetTexture("_BaseMap", diffuse);
                    }
                }
                if (!string.IsNullOrEmpty(s.NormalTexture))
                {
                    Texture2D normal = LoadVehicleTexture(spec.ResourcePath + "/" + s.NormalTexture);
                    if (normal != null)
                    {
                        mat.SetTexture("_BumpMap", normal);
                        mat.EnableKeyword("_NORMALMAP");
                    }
                }
                if (!string.IsNullOrEmpty(s.MetalGlossTexture))
                {
                    Texture2D metalGloss = LoadVehicleTexture(spec.ResourcePath + "/" + s.MetalGlossTexture);
                    if (metalGloss != null)
                    {
                        mat.SetTexture("_MetallicGlossMap", metalGloss);
                        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                        mat.SetFloat("_Metallic", 0.6f);
                        mat.SetFloat("_Smoothness", 1f);
                    }
                    else
                    {
                        mat.SetFloat("_Metallic", Mathf.Min(s.Metallic, 0.6f));
                        mat.SetFloat("_Smoothness", s.Smoothness);
                    }
                }
                else
                {
                    mat.SetFloat("_Metallic", Mathf.Min(s.Metallic, 0.6f));
                    mat.SetFloat("_Smoothness", s.Smoothness);
                }
                if (s.HasEmissive)
                {
                    Color emission = new Color(s.ER * s.EmissiveStrength, s.EG * s.EmissiveStrength, s.EB * s.EmissiveStrength);
                    mat.SetColor("_EmissionColor", emission);
                    if (!string.IsNullOrEmpty(s.EmissiveTexture))
                    {
                        Texture2D emissive = LoadVehicleTexture(spec.ResourcePath + "/" + s.EmissiveTexture);
                        if (emissive != null)
                        {
                            mat.SetTexture("_EmissionMap", emissive);
                        }
                    }
                    mat.EnableKeyword("_EMISSION");
                }
                if (s.Transparent)
                {
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 0f);
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                }
                mats[i] = mat;
            }
            return mats;
        }

        /// <summary>
        /// 2026-12-01 Jesse ships: builds one of Jesse's own ships
        /// (enums 246..260 — the 12 website/pCloud mod vehicles + the
        /// 3 Discord ships) as a built-in. Same shape as
        /// the Driveships2 builder: one OBJ + one diffuse PNG (+ one
        /// normal PNG, tex1_n) in Resources/&lt;ResourcePath&gt;/, one
        /// mesh, one material. The rear turbine flame is built here;
        /// the fly-exhaust jets come from hp.ExhaustPorts via the
        /// central AddFlyExhaust call below. No thruster bar.
        /// </summary>
        private static float BuildJesseShipVehicle(GameObject root, VehicleId id, Vector3[] engineMounts, VehicleExhaustStore.VehicleExhaustSettings exhaustSettings, out RearExhaustParts rearExhaust)
        {
            rearExhaust = null;
            JesseShipSpec spec = JesseShipSpecs.Get(id);
            if (spec == null)
            {
                Debug.LogError("[VehicleBuilder] No Jesse ship spec for " + id + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(1.9f, 0.5f, 4.2f),
                    MatMetal("importFallbackBody", new Color(0.72f, 0.78f, 0.85f), 0.6f, 0.5f));
                AddCollider(root, new Vector3(0f, 1.0f, 0f), new Vector3(2.1f, 1.7f, 4.5f));
                return 2.25f;
            }
            Mesh mesh = Resources.Load<Mesh>(spec.ResourcePath + "/" + spec.ResourcePath);
            if (mesh != null)
            {
                GameObject body = new GameObject("Body");
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, spec.GroundOffset + spec.HoverLift, 0f);
                body.transform.localScale = Vector3.one;
                MeshFilter filter = body.AddComponent<MeshFilter>();
                filter.mesh = mesh;
                MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = BuildJesseShipMaterials(id, spec);
            }
            else
            {
                Debug.LogError("[VehicleBuilder] Imported mesh not found at Resources/" + spec.ResourcePath + "/" + spec.ResourcePath + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(spec.Width, spec.Height * 0.5f, spec.Length),
                    MatMetal("importFallbackBody", new Color(0.72f, 0.78f, 0.85f), 0.6f, 0.5f));
            }
            Vector3 colliderCenter = new Vector3(0f, spec.GroundOffset + spec.HoverLift, 0f);
            Vector3 colliderSize = new Vector3(spec.Width, spec.Height, spec.Length);
            AddCollider(root, colliderCenter, colliderSize);
            // Rear turbine flame at the stern engine mounts (measured
            // from each ship's mesh; the Hardpoints case carries the
            // same mounts; the caller passes the EFFECTIVE mounts, so
            // a user-moved engine mount in Model Settings moves the
            // flame with it).
            Vector3[] shipMounts = engineMounts != null && engineMounts.Length > 0
                ? engineMounts
                : new Vector3[] { new Vector3(0f, 1.38f, -3.25f) };
            rearExhaust = AddRearExhaustFlame(root, shipMounts,
                0.50f, null, null, false, exhaustSettings);
            return spec.FrontZ;
        }

        /// <summary>
        /// Builds the Material[] for one Jesse ship, in the
        /// manifest's material order (== submesh order). URP Lit.
        /// Base colour + Base Map from the converter; Normal Map when
        /// present; the pre-composed MetallicGlossMap (R = metallic,
        /// A = smoothness) when present, otherwise the scalar metallic /
        /// smoothness. Emissive colour is the factor times
        /// emissiveStrength (HDR — not clamped), with the emissive
        /// texture as the Emission Map when present. Transparent
        /// materials use the VehicleWeapon transparent pattern.
        /// METALLIC CAP: the runtime world has NO reflection probes,
        /// so a high metallic reads almost BLACK (TownBuilder note;
        /// the Batmobile's 0.9 metallic reads as a flat black
        /// silhouette on the phone, 2026-11-29 — its fix overrides
        /// to 0.35 / 0.45 in fix3). Metallic is capped at 0.6 (the
        /// primitive vehicles' working range) and the shine comes
        /// from the sun's specular on a smooth surface instead.
        /// Materials are NOT cached: each vehicle instance gets its
        /// own set (the count is small — one vehicle at a time).
        /// </summary>
        private static Material[] BuildJesseShipMaterials(VehicleId id, JesseShipSpec spec)
        {
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for Jesse ship " + id + ".");
                return new Material[0];
            }
            Material[] mats = new Material[spec.Materials.Length];
            for (int i = 0; i < spec.Materials.Length; i++)
            {
                JesseShipMaterialSpec s = spec.Materials[i];
                Material mat = new Material(shader);
                mat.SetColor("_BaseColor", new Color(s.R, s.G, s.B, s.Alpha));
                if (!string.IsNullOrEmpty(s.BaseTexture))
                {
                    Texture2D diffuse = LoadVehicleTexture(spec.ResourcePath + "/" + s.BaseTexture);
                    if (diffuse != null)
                    {
                        mat.SetTexture("_BaseMap", diffuse);
                    }
                }
                if (!string.IsNullOrEmpty(s.NormalTexture))
                {
                    Texture2D normal = LoadVehicleTexture(spec.ResourcePath + "/" + s.NormalTexture);
                    if (normal != null)
                    {
                        mat.SetTexture("_BumpMap", normal);
                        mat.EnableKeyword("_NORMALMAP");
                    }
                }
                if (!string.IsNullOrEmpty(s.MetalGlossTexture))
                {
                    Texture2D metalGloss = LoadVehicleTexture(spec.ResourcePath + "/" + s.MetalGlossTexture);
                    if (metalGloss != null)
                    {
                        mat.SetTexture("_MetallicGlossMap", metalGloss);
                        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                        mat.SetFloat("_Metallic", 0.6f);
                        mat.SetFloat("_Smoothness", 1f);
                    }
                    else
                    {
                        mat.SetFloat("_Metallic", Mathf.Min(s.Metallic, 0.6f));
                        mat.SetFloat("_Smoothness", s.Smoothness);
                    }
                }
                else
                {
                    mat.SetFloat("_Metallic", Mathf.Min(s.Metallic, 0.6f));
                    mat.SetFloat("_Smoothness", s.Smoothness);
                }
                if (s.HasEmissive)
                {
                    Color emission = new Color(s.ER * s.EmissiveStrength, s.EG * s.EmissiveStrength, s.EB * s.EmissiveStrength);
                    mat.SetColor("_EmissionColor", emission);
                    if (!string.IsNullOrEmpty(s.EmissiveTexture))
                    {
                        Texture2D emissive = LoadVehicleTexture(spec.ResourcePath + "/" + s.EmissiveTexture);
                        if (emissive != null)
                        {
                            mat.SetTexture("_EmissionMap", emissive);
                        }
                    }
                    mat.EnableKeyword("_EMISSION");
                }
                if (s.Transparent)
                {
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 0f);
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                }
                mats[i] = mat;
            }
            return mats;
        }

        /// <summary>
        /// 2026-11-29 driveships (GoF3): builds one converted Galaxy on Fire 3
        /// ship. The OBJ is centred at the origin, nose +Z, up +Y, in metres
        /// (proportional scale: length = modelLength / 53.5 * 0.2 m). The Body
        /// child sits at GroundOffset + HoverLift so the lowest point is at
        /// y = HoverLift (0.15 for every ship — spaceships hover).
        /// 2026-12-01: the OBJ is multi-material (2-7 usemtl groups) and
        /// Unity's importer splits it into one Mesh sub-asset per material
        /// under a root GameObject prefab — there is no single Mesh named
        /// after the file, so this loads the prefab (not a Mesh) and assigns
        /// the spec materials to each part by the _N suffix in the part
        /// name (the spec material index). The underside flight exhaust is
        /// NOT built here — it comes from hp.ExhaustPorts
        /// (Gof3ShipSpecs.Hardpoints) via BuildVehicle's central
        /// AddFlyExhaust call. No thruster bar (ThrusterGlow null, like the
        /// DeLorean).
        /// </summary>
        private static float BuildGof3ShipVehicle(GameObject root, VehicleId id)
        {
            Gof3ShipSpec spec = Gof3ShipSpecs.Get(id);
            if (spec == null)
            {
                Debug.LogError("[VehicleBuilder] No GoF3 ship spec for " + id + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(1.9f, 0.5f, 4.2f),
                    MatMetal("gof3FallbackBody", new Color(0.55f, 0.55f, 0.58f), 0.5f, 0.5f));
                AddCollider(root, new Vector3(0f, 1.0f, 0f), new Vector3(2.1f, 1.7f, 4.5f));
                return 2.25f;
            }
            // 2026-12-01 (Jesse): GoF3 ships are the only multi-material
            // family (2-7 usemtl groups per OBJ) and Unity's importer
            // splits each one into a separate Mesh sub-asset per material
            // plus a root GameObject prefab — there is NO single Mesh
            // named after the file. The old Resources.Load<Mesh> returned
            // one small fragment mesh (the decals part, 96% transparent)
            // so the ship was effectively invisible in the hangar and the
            // world, with no fallback box (the load was not null). Load
            // the imported prefab instead and assign the spec materials
            // to each part by the _N suffix in the part name, which
            // encodes the spec material index. The prefab children are in
            // import order, NOT spec order — never assign by child order.
            // The parts sit under a GameObject named "Body" so the hangar
            // spin code (ResolveSpinBody) keeps working.
            GameObject prefab = Resources.Load<GameObject>(spec.ResourcePath + "/" + spec.ResourcePath);
            if (prefab != null)
            {
                GameObject body = new GameObject("Body");
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, spec.GroundOffset + spec.HoverLift, 0f);
                body.transform.localScale = Vector3.one;
                GameObject instance = Object.Instantiate(prefab, body.transform, false);
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;
                Material[] mats = BuildGof3ShipMaterials(id, spec);
                foreach (MeshRenderer partRenderer in instance.GetComponentsInChildren<MeshRenderer>())
                {
                    int matIndex = Gof3MaterialIndexFromName(partRenderer.gameObject.name);
                    if (matIndex < 0)
                    {
                        MeshFilter partFilter = partRenderer.GetComponent<MeshFilter>();
                        if (partFilter != null && partFilter.sharedMesh != null)
                        {
                            matIndex = Gof3MaterialIndexFromName(partFilter.sharedMesh.name);
                        }
                    }
                    if (matIndex >= 0 && matIndex < mats.Length)
                    {
                        partRenderer.sharedMaterials = new Material[] { mats[matIndex] };
                    }
                    else
                    {
                        Debug.LogWarning("[VehicleBuilder] GoF3 ship " + id + " part " + partRenderer.gameObject.name + " has no spec material index — leaving the imported material.");
                    }
                }
            }
            else
            {
                Debug.LogError("[VehicleBuilder] GoF3 ship prefab not found at Resources/" + spec.ResourcePath + "/" + spec.ResourcePath + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(spec.Width, spec.Height * 0.5f, spec.Length),
                    MatMetal("gof3FallbackBody", new Color(0.55f, 0.55f, 0.58f), 0.5f, 0.5f));
            }
            Vector3 colliderCenter = new Vector3(0f, spec.GroundOffset + spec.HoverLift, 0f);
            Vector3 colliderSize = new Vector3(spec.Width, spec.Height, spec.Length);
            AddCollider(root, colliderCenter, colliderSize);
            return spec.FrontZ;
        }

        /// <summary>
        /// 2026-12-01: the imported GoF3 prefab parts are named
        /// "<material>_<N>" where N is the spec material index (the
        /// converter numbers the usemtl groups 0..N in spec order, so
        /// the suffix survives the import). Returns the index, or -1
        /// when the name carries no trailing _N.
        /// </summary>
        private static int Gof3MaterialIndexFromName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return -1;
            }
            int underscore = name.LastIndexOf('_');
            if (underscore < 0 || underscore == name.Length - 1)
            {
                return -1;
            }
            int index;
            if (int.TryParse(name.Substring(underscore + 1), out index))
            {
                return index;
            }
            return -1;
        }

        /// <summary>
        /// Builds the Material[] for one converted GoF3 ship, in the
        /// manifest's material order (== submesh order). URP Lit.
        /// Base colour + Base Map from the converter; Normal Map when
        /// present; the converter's pre-composed MetallicGlossMap
        /// (R = metallic, A = smoothness) when present, otherwise the
        /// scalar metallic / smoothness. Emissive colour is the glTF
        /// factor times emissiveStrength (HDR — not clamped), with the
        /// emissive texture as the Emission Map when present (the
        /// factor is only a multiplier for the texture). Transparent
        /// materials use the VehicleWeapon transparent pattern.
        /// METALLIC CAP: the runtime world has NO reflection probes,
        /// so a high metallic reads almost BLACK (TownBuilder note;
        /// the Batmobile's 0.9 metallic reads as a flat black
        /// silhouette on the phone, 2026-11-29 — its fix overrides
        /// to 0.35 / 0.45 in fix3). Metallic is capped at 0.6 (the
        /// primitive vehicles' working range) and the shine comes
        /// from the sun's specular on a smooth surface instead.
        /// Lower to 0.35 if the phone test still reads too dark.
        /// Materials are NOT cached: each vehicle instance gets its
        /// own set (the count is small — one vehicle at a time).
        /// TEXTURES ARE SHARED: unlike the garagevehicles builder,
        /// the spec's texture fields hold FULL Resources paths
        /// ("Gof3Shared/<file>") into the deduplicated shared folder,
        /// and are loaded by that path directly.
        /// </summary>
        private static Material[] BuildGof3ShipMaterials(VehicleId id, Gof3ShipSpec spec)
        {
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for GoF3 ship " + id + ".");
                return new Material[0];
            }
            Material[] mats = new Material[spec.Materials.Length];
            for (int i = 0; i < spec.Materials.Length; i++)
            {
                Gof3ShipMaterialSpec s = spec.Materials[i];
                Material mat = new Material(shader);
                mat.SetColor("_BaseColor", new Color(s.R, s.G, s.B, s.Alpha));
                if (!string.IsNullOrEmpty(s.BaseTexturePath))
                {
                    Texture2D diffuse = LoadVehicleTexture(s.BaseTexturePath);
                    if (diffuse != null)
                    {
                        mat.SetTexture("_BaseMap", diffuse);
                    }
                }
                if (!string.IsNullOrEmpty(s.NormalTexturePath))
                {
                    Texture2D normal = LoadVehicleTexture(s.NormalTexturePath);
                    if (normal != null)
                    {
                        mat.SetTexture("_BumpMap", normal);
                        mat.EnableKeyword("_NORMALMAP");
                    }
                }
                if (!string.IsNullOrEmpty(s.MetalGlossTexturePath))
                {
                    Texture2D metalGloss = LoadVehicleTexture(s.MetalGlossTexturePath);
                    if (metalGloss != null)
                    {
                        mat.SetTexture("_MetallicGlossMap", metalGloss);
                        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                        mat.SetFloat("_Metallic", 0.6f);
                        mat.SetFloat("_Smoothness", 1f);
                    }
                    else
                    {
                        mat.SetFloat("_Metallic", Mathf.Min(s.Metallic, 0.6f));
                        mat.SetFloat("_Smoothness", s.Smoothness);
                    }
                }
                else
                {
                    mat.SetFloat("_Metallic", Mathf.Min(s.Metallic, 0.6f));
                    mat.SetFloat("_Smoothness", s.Smoothness);
                }
                if (s.HasEmissive)
                {
                    Color emission = new Color(s.ER * s.EmissiveStrength, s.EG * s.EmissiveStrength, s.EB * s.EmissiveStrength);
                    mat.SetColor("_EmissionColor", emission);
                    if (!string.IsNullOrEmpty(s.EmissiveTexturePath))
                    {
                        Texture2D emissive = LoadVehicleTexture(s.EmissiveTexturePath);
                        if (emissive != null)
                        {
                            mat.SetTexture("_EmissionMap", emissive);
                        }
                    }
                    mat.EnableKeyword("_EMISSION");
                }
                if (s.Transparent)
                {
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 0f);
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                }
                mats[i] = mat;
            }
            return mats;
        }
        /// <summary>
        /// 2026-11-29 submarine: builds one Deep submarine. The OBJ is
        /// centred at the origin, nose +Z, up +Y, in metres (5.0 m, 6.5 m
        /// for the SubAquarius flagship; M3G->OBJ via the submarine converter).
        /// The Body child sits at GroundOffset so the lowest point is at
        /// y = 0. The mesh is ONE mesh with ONE submesh (the M3G carries
        /// one material), so the Material[] is the spec's single material
        /// (the recovered deep.png atlas). Returns frontZ (half the
        /// length). The underside flight exhaust is NOT built here — it
        /// comes from hp.ExhaustPorts (Hardpoints.ForVehicle has the
        /// submarine cases) via BuildVehicle's central AddFlyExhaust call.
        /// No thruster bar (ThrusterGlow null, like the DeLorean).
        /// </summary>
        private static float BuildSubmarineVehicle(GameObject root, VehicleId id)
        {
            SubmarineSpec spec = SubmarineSpecs.Get(id);
            if (spec == null || !spec.HasModel)
            {
                Debug.LogError("[VehicleBuilder] No submarine model for " + id + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(1.9f, 0.5f, 4.2f),
                    MatMetal("subFallbackBody", new Color(0.35f, 0.45f, 0.55f), 0.5f, 0.5f));
                AddCollider(root, new Vector3(0f, 1.0f, 0f), new Vector3(2.1f, 1.7f, 4.5f));
                return 2.25f;
            }
            Mesh mesh = Resources.Load<Mesh>(spec.ResourcePath + "/" + spec.ResourcePath);
            if (mesh != null)
            {
                GameObject body = new GameObject("Body");
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, spec.GroundOffset, 0f);
                // 2026-12-08: the 20 new submarines are Arwing-scale
                // OBJs (1994.4448 nose-to-tail) — BodyScale brings
                // them to real metres (DeLorean / Crash Drive 2
                // pattern). Deep / SeaQuest OBJs are already in
                // metres (BodyScale 1.0f), so this is a no-op for them.
                body.transform.localScale = new Vector3(spec.BodyScale, spec.BodyScale, spec.BodyScale);
                MeshFilter filter = body.AddComponent<MeshFilter>();
                filter.mesh = mesh;
                MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = BuildSubmarineMaterials(id, spec, mesh.subMeshCount);
            }
            else
            {
                Debug.LogError("[VehicleBuilder] Submarine mesh not found at Resources/" + spec.ResourcePath + "/" + spec.ResourcePath + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(spec.Width, spec.Height * 0.5f, spec.Length),
                    MatMetal("subFallbackBody", new Color(0.35f, 0.45f, 0.55f), 0.5f, 0.5f));
            }
            float scale518 = Gof2ShipSpecs.CapitalScale(id);
            Vector3 colliderCenter = new Vector3(0f,
                spec.GroundOffset * scale518, 0f);
            Vector3 colliderSize = new Vector3(spec.Width * scale518,
                spec.Height * scale518, spec.Length * scale518);
            AddCollider(root, colliderCenter, colliderSize);
            return spec.FrontZ * scale518;
        }

        /// <summary>
        /// Builds the Material[] for one Deep submarine: exactly one material
        /// (the recovered deep.png atlas, white base so the atlas shows true;
        /// metallic 0 / smoothness 0.0 — build #128: the Deep originals have
        /// no specular; the game strips the file material at load
        /// (deep_ref/work/cls/ag.txt: setMaterial(null)), so the subs render
        /// diffuse-only. #108's shininess-128 gloss was wrong).
        /// Mirrors BuildGof2ShipMaterials.
        ///
        /// 2026-12-08: the 20 new submarines carry ONE atlas material
        /// in their spec but their OBJs have 1–23 usemtl groups, all
        /// UV-mapped into the one atlas — so the spec material is
        /// replicated to every submesh (the Crash Drive 2 pattern),
        /// instead of leaving the extra submeshes material-less.
        /// METALLIC CAP (the Magic School Bus / imported-vehicle
        /// precedent: the runtime world has no reflection probes, so
        /// a high metallic reads almost black — capped at 0.6 like
        /// every other imported-vehicle builder): the converter's
        /// 1.00 metallic default (Type209 / KSSIII, source lacks a
        /// metallicFactor) can never reach the game. The new specs
        /// already carry 0.35; the cap is the backstop.
        /// </summary>
        private static Material[] BuildSubmarineMaterials(VehicleId id, SubmarineSpec spec, int subMeshCount)
        {
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for submarine " + id + ".");
                return new Material[0];
            }
            int count = Mathf.Max(1, subMeshCount);
            Material[] mats = new Material[count];
            for (int i = 0; i < count; i++)
            {
                SubmarineMaterialSpec s = spec.Materials[Mathf.Min(i, spec.Materials.Length - 1)];
                Material mat = new Material(shader);
                mat.SetColor("_BaseColor", new Color(s.R, s.G, s.B));
                if (!string.IsNullOrEmpty(s.BaseTexture))
                {
                    Texture2D diffuse = LoadVehicleTexture(spec.ResourcePath + "/" + s.BaseTexture);
                    if (diffuse != null)
                    {
                        mat.SetTexture("_BaseMap", diffuse);
                    }
                }
                mat.SetFloat("_Metallic", Mathf.Min(s.Metallic, 0.6f));
                mat.SetFloat("_Smoothness", s.Smoothness);
                mats[i] = mat;
            }
            return mats;
        }

        private static void AddCollider(GameObject root, Vector3 center, Vector3 size)
        {
            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }
        /// <summary>
        /// 2026-11-29 spacecommander: builds one Space Commander War and Trade
        /// ship. The OBJ is centred at the origin, nose +Z, up +Y, in metres
        /// (converter: mirror-X, winding reversed, UV v flipped, scaled to the
        /// class target length). The Body child sits at GroundOffset +
        /// HoverLift so the lowest point is at y = HoverLift (0.15 for all
        /// ships — they hover). The mesh has one submesh (one material
        /// group) — the Material[] below MUST match that order (verify with
        /// the headless Editor import test: subMeshCount + per-submesh
        /// triangle counts vs the OBJ group counts). Returns frontZ (half
        /// the length). The underside flight exhaust is NOT built here —
        /// the common code below builds it from hp.ExhaustPorts
        /// (Hardpoints.ForVehicle has the SpaceCommander cases, one jet per
        /// engine mount — never the four-corner rule). The rear turbine
        /// flame IS built here, at the stern engine mount (spec.EngineMount,
        /// measured from the ship's _OnMission/_Engines + _Booster mounts,
        /// or the stern-centre default where the prefab has no engine GOs),
        /// and returned via the out parameter. No thruster bar on imported
        /// vehicles (ThrusterGlow null, like the DeLorean).
        /// </summary>
        private static float BuildSpaceCommanderVehicle(GameObject root, VehicleId id, Vector3[] engineMounts, VehicleExhaustStore.VehicleExhaustSettings exhaustSettings, out RearExhaustParts rearExhaust)
        {
            rearExhaust = null;
            SpaceCommanderVehicleSpec spec = SpaceCommanderVehicleSpecs.Get(id);
            if (spec == null)
            {
                Debug.LogError("[VehicleBuilder] No spacecommander import spec for " + id + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(1.9f, 0.5f, 4.2f),
                    MatMetal("importFallbackBody", new Color(0.72f, 0.78f, 0.85f), 0.6f, 0.5f));
                AddCollider(root, new Vector3(0f, 1.0f, 0f), new Vector3(2.1f, 1.7f, 4.5f));
                return 2.25f;
            }
            Mesh mesh = Resources.Load<Mesh>(spec.ResourcePath + "/" + spec.ResourcePath);
            if (mesh != null)
            {
                GameObject body = new GameObject("Body");
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, spec.GroundOffset + spec.HoverLift, 0f);
                body.transform.localScale = Vector3.one;
                MeshFilter filter = body.AddComponent<MeshFilter>();
                filter.mesh = mesh;
                MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = BuildSpaceCommanderMaterials(id, spec);
            }
            else
            {
                Debug.LogError("[VehicleBuilder] Imported mesh not found at Resources/" + spec.ResourcePath + "/" + spec.ResourcePath + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(spec.Width, spec.Height * 0.5f, spec.Length),
                    MatMetal("importFallbackBody", new Color(0.72f, 0.78f, 0.85f), 0.6f, 0.5f));
            }
            Vector3 colliderCenter = new Vector3(0f, spec.GroundOffset + spec.HoverLift, 0f);
            Vector3 colliderSize = new Vector3(spec.Width, spec.Height, spec.Length);
            AddCollider(root, colliderCenter, colliderSize);
            // Rear turbine flame: one plume per measured engine mount
            // (the Hardpoints cases — 3-8 per ship), not the single
            // mean spec.EngineMount. The caller passes the EFFECTIVE
            // mounts, so a user-moved engine mount in Model Settings
            // moves the flame with it.
            Vector3[] scMounts = engineMounts != null && engineMounts.Length > 0
                ? engineMounts
                : new Vector3[] { spec.EngineMount };
            rearExhaust = AddRearExhaustFlame(root, scMounts,
                0.50f, null, null, false, exhaustSettings);
            return spec.FrontZ;
        }

        /// <summary>
        /// Builds the Material[] for one spacecommander vehicle, in the
        /// manifest's material order (== submesh order). URP Lit.
        /// Base colour + Base Map from the converter; Normal Map when
        /// present; the pre-composed MetallicGlossMap (R = metallic,
        /// A = smoothness) when present, otherwise the scalar metallic /
        /// smoothness. Emissive colour is the factor times
        /// emissiveStrength (HDR — not clamped), with the emissive
        /// texture as the Emission Map when present. Transparent
        /// materials use the VehicleWeapon transparent pattern.
        /// METALLIC CAP: the runtime world has NO reflection probes,
        /// so a high metallic reads almost BLACK (TownBuilder note;
        /// the Batmobile's 0.9 metallic reads as a flat black
        /// silhouette on the phone, 2026-11-29 — its fix overrides
        /// to 0.35 / 0.45 in fix3). Metallic is capped at 0.6 (the
        /// primitive vehicles' working range) and the shine comes
        /// from the sun's specular on a smooth surface instead.
        /// Materials are NOT cached: each vehicle instance gets its
        /// own set (the count is small — one vehicle at a time).
        /// </summary>
        private static Material[] BuildSpaceCommanderMaterials(VehicleId id, SpaceCommanderVehicleSpec spec)
        {
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for spacecommander vehicle " + id + ".");
                return new Material[0];
            }
            Material[] mats = new Material[spec.Materials.Length];
            for (int i = 0; i < spec.Materials.Length; i++)
            {
                SpaceCommanderVehicleMaterialSpec s = spec.Materials[i];
                Material mat = new Material(shader);
                mat.SetColor("_BaseColor", new Color(s.R, s.G, s.B, s.Alpha));
                if (!string.IsNullOrEmpty(s.BaseTexture))
                {
                    Texture2D diffuse = LoadVehicleTexture(spec.ResourcePath + "/" + s.BaseTexture);
                    if (diffuse != null)
                    {
                        mat.SetTexture("_BaseMap", diffuse);
                    }
                }
                if (!string.IsNullOrEmpty(s.NormalTexture))
                {
                    Texture2D normal = LoadVehicleTexture(spec.ResourcePath + "/" + s.NormalTexture);
                    if (normal != null)
                    {
                        mat.SetTexture("_BumpMap", normal);
                        mat.EnableKeyword("_NORMALMAP");
                    }
                }
                if (!string.IsNullOrEmpty(s.MetalGlossTexture))
                {
                    Texture2D metalGloss = LoadVehicleTexture(spec.ResourcePath + "/" + s.MetalGlossTexture);
                    if (metalGloss != null)
                    {
                        mat.SetTexture("_MetallicGlossMap", metalGloss);
                        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                        mat.SetFloat("_Metallic", 0.6f);
                        mat.SetFloat("_Smoothness", 1f);
                    }
                    else
                    {
                        mat.SetFloat("_Metallic", Mathf.Min(s.Metallic, 0.6f));
                        mat.SetFloat("_Smoothness", s.Smoothness);
                    }
                }
                else
                {
                    mat.SetFloat("_Metallic", Mathf.Min(s.Metallic, 0.6f));
                    mat.SetFloat("_Smoothness", s.Smoothness);
                }
                if (s.HasEmissive)
                {
                    Color emission = new Color(s.ER * s.EmissiveStrength, s.EG * s.EmissiveStrength, s.EB * s.EmissiveStrength);
                    mat.SetColor("_EmissionColor", emission);
                    if (!string.IsNullOrEmpty(s.EmissiveTexture))
                    {
                        Texture2D emissive = LoadVehicleTexture(spec.ResourcePath + "/" + s.EmissiveTexture);
                        if (emissive != null)
                        {
                            mat.SetTexture("_EmissionMap", emissive);
                        }
                    }
                    mat.EnableKeyword("_EMISSION");
                }
                if (s.Transparent)
                {
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 0f);
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                }
                mats[i] = mat;
            }
            return mats;
        }
        /// <summary>
        /// 2026-11-29 garagevehicles: builds one converted GLB vehicle.
        /// The OBJ is centred at the origin, nose +Z, up +Y, in metres
        /// (converter: mirror-X, winding reversed, UV v flipped). The
        /// Body child sits at GroundOffset + HoverLift so the lowest
        /// point is at y = HoverLift (0 for ground cars, 0.15 for
        /// hovercars). The mesh has one submesh per material group, in
        /// the manifest's material order — the Material[] below MUST
        /// match that order (verify with the headless Editor import
        /// test: subMeshCount + per-submesh triangle counts vs the OBJ
        /// group counts). Returns frontZ (half the length). The
        /// underside flight exhaust is built here and returned via the
        /// out parameter so BuildVehicle hands it to
        /// AttachCommonComponents. No thruster bar on imported
        /// vehicles (ThrusterGlow null, like the DeLorean) — the
        /// cyberpunk hovercar's orange thruster material is an
        /// emissive body material, NOT a ThrusterGlow (the controller
        /// would recolour it cyan).
        /// Exhaust: when the spec carries ExhaustPorts (derived from
        /// the model's OWN underside — both Magic School Buses so
        /// far, 2026-11-29), they are used through the CURRENT
        /// ports-form AddFlyExhaust. Otherwise the four-corner
        /// fallback below runs, also in ports form (translated
        /// 2026-11-29 from the old 6-arg call — same four jets,
        /// jet y = max(floorY-0.07, 0.06), as the old form built;
        /// the 2x CS1501 staleness is fixed).
        /// </summary>
        private static float BuildImportedVehicle(GameObject root, VehicleId id, Vector3[] engineMounts, VehicleExhaustStore.VehicleExhaustSettings exhaustSettings, out GameObject flyExhaust, out RearExhaustParts rearExhaust)
        {
            flyExhaust = null;
            rearExhaust = null;
            GarageVehicleSpec spec = GarageVehicleSpecs.Get(id);
            if (spec == null)
            {
                Debug.LogError("[VehicleBuilder] No import spec for " + id + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(1.9f, 0.5f, 4.2f),
                    MatMetal("importFallbackBody", new Color(0.72f, 0.78f, 0.85f), 0.6f, 0.5f));
                AddCollider(root, new Vector3(0f, 1.0f, 0f), new Vector3(2.1f, 1.7f, 4.5f));
                // 2026-11-29 staleness fix: old 6-arg call
                // (0.60, 1.35, -1.35, floor 0.39) translated — jet
                // y = max(0.39-0.07, 0.06) = 0.32, the same four
                // jets the old form built.
                flyExhaust = AddFlyExhaust(root, new Vector3[]
                {
                    new Vector3(-0.60f, 0.32f, 1.35f),
                    new Vector3(0.60f, 0.32f, 1.35f),
                    new Vector3(-0.60f, 0.32f, -1.35f),
                    new Vector3(0.60f, 0.32f, -1.35f),
                });
                // 2026-12-01: the no-spec fallback body gets a rear
                // flame too (rear centre of its 4.5 m chassis).
                rearExhaust = AddRearExhaustFlame(root,
                    new Vector3[] { new Vector3(0f, 1.0f, -2.25f) },
                    0.40f, null, null, false, exhaustSettings);
                return 2.25f;
            }
            Mesh mesh = Resources.Load<Mesh>(spec.ResourcePath + "/" + spec.ResourcePath);
            if (mesh != null)
            {
                GameObject body = new GameObject("Body");
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, spec.GroundOffset + spec.HoverLift, 0f);
                body.transform.localScale = Vector3.one;
                MeshFilter filter = body.AddComponent<MeshFilter>();
                filter.mesh = mesh;
                MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                Material[] importedMats = BuildImportedMaterials(id, spec);
                // Build #524 (Jesse: purple Flying Car body missing /
                // black in hangar + field, turrets and exhaust only):
                // the FlyingCar OBJ groups are material_0 (body,
                // 25,065 tris) then glass_1 (339 tris). If the Unity
                // OBJ importer ever orders submeshes differently
                // (e.g. by material name, glass first), the body
                // would wear the transparent glass material and read
                // invisible. Guard by size: the large submesh must
                // get the opaque body material, the small one the
                // glass — swap when the imported order is reversed.
                if (id == VehicleId.FlyingCar && importedMats.Length >= 2
                    && mesh.subMeshCount >= 2
                    && mesh.GetIndexCount(0) < mesh.GetIndexCount(1))
                {
                    Material swap = importedMats[0];
                    importedMats[0] = importedMats[1];
                    importedMats[1] = swap;
                }
                // Build #526 (Jesse: "Flying purple car
                // solid not transparent"): force EVERY
                // FlyingCar submesh material fully opaque —
                // opaque surface, no alpha clip, ZWrite on,
                // geometry queue, base alpha 1 — whatever
                // the spec, submesh order or shader defaults
                // say. Body and glass both solid. (Cloak
                // fade still clones materials while STEALTH
                // is actually running; that is the cloak,
                // not the car.)
                if (id == VehicleId.FlyingCar)
                {
                    for (int m = 0; m < importedMats.Length; m++)
                    {
                        Material solid = importedMats[m];
                        if (solid == null) continue;
                        if (solid.HasProperty("_BaseColor"))
                        {
                            Color baseColor =
                                solid.GetColor("_BaseColor");
                            baseColor.a = 1f;
                            solid.SetColor("_BaseColor", baseColor);
                        }
                        if (solid.HasProperty("_Surface"))
                            solid.SetFloat("_Surface", 0f);
                        if (solid.HasProperty("_AlphaClip"))
                            solid.SetFloat("_AlphaClip", 0f);
                        if (solid.HasProperty("_SrcBlend"))
                            solid.SetInt("_SrcBlend",
                                (int)UnityEngine.Rendering.BlendMode.One);
                        if (solid.HasProperty("_DstBlend"))
                            solid.SetInt("_DstBlend",
                                (int)UnityEngine.Rendering.BlendMode.Zero);
                        if (solid.HasProperty("_ZWrite"))
                            solid.SetInt("_ZWrite", 1);
                        solid.DisableKeyword(
                            "_SURFACE_TYPE_TRANSPARENT");
                        solid.DisableKeyword("_ALPHATEST_ON");
                        solid.renderQueue = (int)
                            UnityEngine.Rendering.RenderQueue.Geometry;
                        // Build #539 (v531, Jesse: Vex's car
                        // STILL not rendering properly on the
                        // updated APK): belt-and-braces on top
                        // of #524/#526. (1) Cull OFF via
                        // SetFloat as well as SetInt — URP Lit
                        // declares _Cull as a Float property,
                        // so the SetInt-only double-sided flag
                        // in BuildImportedMaterials may never
                        // have taken, leaving back faces culled
                        // and the body holed/invisible from
                        // most angles. (2) Metallic near zero /
                        // moderate smoothness so the magenta
                        // paint cannot read black in a world
                        // with no reflection probes. (3) If the
                        // diffuse texture ever fails to load,
                        // fall back to solid purple instead of
                        // white/black.
                        solid.SetFloat("_Cull", 0f);
                        solid.SetInt("_Cull",
                            (int)UnityEngine.Rendering.CullMode.Off);
                        solid.SetFloat("_CullMode", 0f);
                        solid.doubleSidedGI = true;
                        if (solid.HasProperty("_Metallic"))
                            solid.SetFloat("_Metallic", 0.05f);
                        if (solid.HasProperty("_Smoothness"))
                            solid.SetFloat("_Smoothness", 0.45f);
                        if (solid.HasProperty("_BaseMap")
                            && solid.GetTexture("_BaseMap") == null
                            && solid.HasProperty("_BaseColor"))
                        {
                            solid.SetColor("_BaseColor",
                                new Color(0.55f, 0.15f, 0.85f, 1f));
                        }
                    }
                }
                renderer.sharedMaterials = importedMats;
                renderer.enabled = true;
                renderer.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.On;
            }
            else
            {
                Debug.LogError("[VehicleBuilder] Imported mesh not found at Resources/" + spec.ResourcePath + "/" + spec.ResourcePath + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(spec.Width, spec.Height * 0.5f, spec.Length),
                    MatMetal("importFallbackBody", new Color(0.72f, 0.78f, 0.85f), 0.6f, 0.5f));
            }
            Vector3 colliderCenter = new Vector3(0f, spec.GroundOffset + spec.HoverLift, 0f);
            Vector3 colliderSize = new Vector3(spec.Width, spec.Height, spec.Length);
            AddCollider(root, colliderCenter, colliderSize);
            float floorY = spec.HoverLift;
            if (spec.ExhaustPorts != null && spec.ExhaustPorts.Length > 0)
            {
                // 2026-11-29 MagicSchoolBus: jets from the model's OWN
                // underside (spec.ExhaustPorts, root space) — current
                // ports-form AddFlyExhaust. The bus's lowest structure
                // is its rear ventral keel, so all four jets sit under
                // the keel at the rear; there are NO front jets (the
                // front underside has no low surface).
                flyExhaust = AddFlyExhaust(root, spec.ExhaustPorts);
            }
            else
            {
                // 2026-11-29 staleness fix: old 6-arg four-corner
                // call translated to the ports form — same four
                // jets (jet y = max(floorY-0.07, 0.06), as the old
                // form computed it; HoverLift 0 -> 0.06, 0.15 -> 0.08).
                float exhaustY = Mathf.Max(floorY - 0.07f, 0.06f);
                float halfW = spec.Width * 0.5f - 0.15f;
                float halfL = spec.Length * 0.5f - 0.4f;
                flyExhaust = AddFlyExhaust(root, new Vector3[]
                {
                    new Vector3(-halfW, exhaustY, halfL),
                    new Vector3(halfW, exhaustY, halfL),
                    new Vector3(-halfW, exhaustY, -halfL),
                    new Vector3(halfW, exhaustY, -halfL),
                });
            }
            // 2026-12-01: GoF1 ships, GLB garage cars, buses,
            // Zephyr / VolNoor and the moon vehicles had NO rear
            // flame until now — one plume per effective engine mount
            // (the default case derives it from the model's own spec).
            Vector3[] importedMounts = engineMounts != null && engineMounts.Length > 0
                ? engineMounts
                : new Vector3[] { new Vector3(0f, spec.GroundOffset, -spec.FrontZ) };
            float importedDiameter = Mathf.Clamp(spec.Width * 0.2f, 0.30f, 0.50f);
            rearExhaust = AddRearExhaustFlame(root, importedMounts,
                importedDiameter, null, null, false, exhaustSettings);
            return spec.FrontZ;
        }

        /// <summary>
        /// Builds the Material[] for one converted vehicle, in the
        /// manifest's material order (== submesh order). URP Lit.
        /// Base colour + Base Map from the converter; Normal Map when
        /// present; the converter's pre-composed MetallicGlossMap
        /// (R = metallic, A = smoothness) when present, otherwise the
        /// scalar metallic / smoothness. Emissive colour is the glTF
        /// factor times emissiveStrength (HDR — not clamped), with the
        /// emissive texture as the Emission Map when present (the
        /// factor is only a multiplier for the texture). Transparent
        /// materials use the VehicleWeapon transparent pattern.
        /// METALLIC CAP: the runtime world has NO reflection probes,
        /// so a high metallic reads almost BLACK (TownBuilder note;
        /// the Batmobile's 0.9 metallic reads as a flat black
        /// silhouette on the phone, 2026-11-29 — its fix overrides
        /// to 0.35 / 0.45 in fix3). Metallic is capped at 0.6 (the
        /// primitive vehicles' working range) and the shine comes
        /// from the sun's specular on a smooth surface instead.
        /// Lower to 0.35 if the phone test still reads too dark.
        /// Materials are NOT cached: each vehicle instance gets its
        /// own set (the count is small — one vehicle at a time).
        /// </summary>
        private static Material[] BuildImportedMaterials(VehicleId id, GarageVehicleSpec spec)
        {
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for imported vehicle " + id + ".");
                return new Material[0];
            }
            Material[] mats = new Material[spec.Materials.Length];
            for (int i = 0; i < spec.Materials.Length; i++)
            {
                GarageVehicleMaterialSpec s = spec.Materials[i];
                Material mat = new Material(shader);
                mat.SetColor("_BaseColor", new Color(s.R, s.G, s.B, s.Alpha));
                if (!string.IsNullOrEmpty(s.BaseTexture))
                {
                    Texture2D diffuse = LoadVehicleTexture(spec.ResourcePath + "/" + s.BaseTexture);
                    if (diffuse != null)
                    {
                        mat.SetTexture("_BaseMap", diffuse);
                    }
                }
                if (!string.IsNullOrEmpty(s.NormalTexture))
                {
                    Texture2D normal = LoadVehicleTexture(spec.ResourcePath + "/" + s.NormalTexture);
                    if (normal != null)
                    {
                        mat.SetTexture("_BumpMap", normal);
                        mat.EnableKeyword("_NORMALMAP");
                    }
                }
                if (!string.IsNullOrEmpty(s.MetalGlossTexture))
                {
                    Texture2D metalGloss = LoadVehicleTexture(spec.ResourcePath + "/" + s.MetalGlossTexture);
                    if (metalGloss != null)
                    {
                        mat.SetTexture("_MetallicGlossMap", metalGloss);
                        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                        mat.SetFloat("_Metallic", 0.6f);
                        mat.SetFloat("_Smoothness", 1f);
                    }
                    else
                    {
                        mat.SetFloat("_Metallic", Mathf.Min(s.Metallic, 0.6f));
                        mat.SetFloat("_Smoothness", s.Smoothness);
                    }
                }
                else
                {
                    mat.SetFloat("_Metallic", Mathf.Min(s.Metallic, 0.6f));
                    mat.SetFloat("_Smoothness", s.Smoothness);
                }
                if (s.HasEmissive)
                {
                    Color emission = new Color(s.ER * s.EmissiveStrength, s.EG * s.EmissiveStrength, s.EB * s.EmissiveStrength);
                    mat.SetColor("_EmissionColor", emission);
                    if (!string.IsNullOrEmpty(s.EmissiveTexture))
                    {
                        Texture2D emissive = LoadVehicleTexture(spec.ResourcePath + "/" + s.EmissiveTexture);
                        if (emissive != null)
                        {
                            mat.SetTexture("_EmissionMap", emissive);
                        }
                    }
                    mat.EnableKeyword("_EMISSION");
                }
                if (s.Transparent)
                {
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 0f);
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                }
                if (s.DoubleSided)
                {
                    // 2026-12-03 build #63: the glTF source material is
                    // doubleSided (manifest) — URP Lit defaults to Cull
                    // Back, which made the Whaler's source-side inverted
                    // faces (1,285 in Material_0) read as holes in the
                    // roof/body. Same pattern as DiveLights / PropPlacer.
                    mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
                    // URP Lit declares _Cull as Float — set it
                    // as a float too, or double-sided may not
                    // take (build #539, Vex's Flying Car).
                    mat.SetFloat("_Cull", 0f);
                    mat.SetFloat("_CullMode", 0f);
                    mat.doubleSidedGI = true;
                }
                mats[i] = mat;
            }
            return mats;
        }
        /// <summary>
        /// 2026-11-29 gof2ships: builds one converted GoF2 stock ship.
        /// The OBJ is centred at the origin, nose +Z, up +Y, in metres
        /// (largest horizontal axis 6.0 m; AEM->OBJ via the Model Converter
        /// v4.4.20's parseAEMRaw, positions unchanged, UVs unchanged). The
        /// Body child sits at GroundOffset so the lowest point is at y = 0.
        /// The mesh is ONE mesh with ONE submesh (the AEM carries one material),
        /// so the Material[] is the spec's single material. Ships with no
        /// model yet (HasModel=false — 20 ships) get the fallback body so the
        /// garage row still works. Returns frontZ (half the length). The
        /// underside flight exhaust is NOT built here — it comes from
        /// hp.ExhaustPorts (Gof2ShipSpecs.Hardpoints) via BuildVehicle's
        /// central AddFlyExhaust call. No thruster bar (ThrusterGlow null,
        /// like the DeLorean).
        /// </summary>
        /// <summary>
        /// 2026-12-02 crashdrive2: one Crash Drive 2 vehicle (enums
        /// 261..295). OBJ + single _tex0 atlas PNG in
        /// Resources/&lt;Name&gt;/ (build #23). The OBJ is Arwing-scale
        /// (1994.4448 nose-to-tail, centred at origin, nose +Z) like
        /// the DeLorean/Batmobile sources, so the Body child is scaled
        /// by spec.BodyScale to real metres (DeLorean pattern) and
        /// sits at spec.GroundOffset so the lowest point is at y = 0.
        /// The atlas material is assigned to EVERY submesh (the OBJ
        /// has 2-3 usemtl groups, all UV-mapped into the one atlas).
        /// Collider from the spec's real-metre dims.
        /// </summary>
        private static float BuildCrashDrive2Vehicle(GameObject root, VehicleId id)
        {
            CrashDrive2VehicleSpec spec = CrashDrive2VehicleSpecs.Get(id);
            if (spec == null)
            {
                Debug.LogError("[VehicleBuilder] No Crash Drive 2 spec for " + id + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(1.9f, 0.5f, 4.2f),
                    MatMetal("cd2FallbackBody", new Color(0.55f, 0.55f, 0.58f), 0.5f, 0.5f));
                AddCollider(root, new Vector3(0f, 1.0f, 0f), new Vector3(2.1f, 1.7f, 4.5f));
                return 2.25f;
            }
            Mesh mesh = Resources.Load<Mesh>(spec.ResourcePath + "/" + spec.ResourcePath);
            if (mesh != null)
            {
                GameObject body = new GameObject("Body");
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, spec.GroundOffset, 0f);
                body.transform.localScale = new Vector3(spec.BodyScale, spec.BodyScale, spec.BodyScale);
                MeshFilter filter = body.AddComponent<MeshFilter>();
                filter.mesh = mesh;
                MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = BuildCrashDrive2Materials(id, spec, mesh.subMeshCount);
            }
            else
            {
                Debug.LogError("[VehicleBuilder] Crash Drive 2 mesh not found at Resources/" + spec.ResourcePath + "/" + spec.ResourcePath + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(spec.Width, spec.Height * 0.5f, spec.Length),
                    MatMetal("cd2FallbackBody", new Color(0.55f, 0.55f, 0.58f), 0.5f, 0.5f));
            }
            Vector3 colliderCenter = new Vector3(0f, spec.Height * 0.5f, 0f);
            Vector3 colliderSize = new Vector3(spec.Width, spec.Height, spec.Length);
            AddCollider(root, colliderCenter, colliderSize);
            return spec.FrontZ;
        }

        /// <summary>
        /// Builds the Material[] for one Crash Drive 2 vehicle: one
        /// URP Lit material from the single _tex0 atlas PNG (white
        /// base colour, Base Map = the atlas), replicated to every
        /// submesh — the OBJ's 2-3 usemtl groups are all UV-mapped
        /// into the one atlas. Metallic 0.5 / smoothness 0.5, inside
        /// the 0.6 metallic cap (no reflection probes in the runtime
        /// world). Materials are NOT cached: each vehicle instance
        /// gets its own set (the count is small — one vehicle at a time).
        /// </summary>
        private static Material[] BuildCrashDrive2Materials(VehicleId id, CrashDrive2VehicleSpec spec, int subMeshCount)
        {
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for Crash Drive 2 vehicle " + id + ".");
                return new Material[0];
            }
            int count = Mathf.Max(1, subMeshCount);
            Material[] mats = new Material[count];
            for (int i = 0; i < count; i++)
            {
                Material mat = new Material(shader);
                mat.SetColor("_BaseColor", Color.white);
                if (!string.IsNullOrEmpty(spec.BaseTexture))
                {
                    Texture2D diffuse = LoadVehicleTexture(spec.ResourcePath + "/" + spec.BaseTexture);
                    if (diffuse != null)
                    {
                        mat.SetTexture("_BaseMap", diffuse);
                    }
                }
                mat.SetFloat("_Metallic", 0.5f);
                mat.SetFloat("_Smoothness", 0.5f);
                mats[i] = mat;
            }
            return mats;
        }

        private static float BuildGof2ShipVehicle(GameObject root, VehicleId id)
        {
            Gof2ShipSpec spec = Gof2ShipSpecs.Get(id);
            if (spec == null || !spec.HasModel)
            {
                Debug.LogError("[VehicleBuilder] No GoF2 ship model for " + id + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(1.9f, 0.5f, 4.2f),
                    MatMetal("gof2FallbackBody", new Color(0.55f, 0.55f, 0.58f), 0.5f, 0.5f));
                AddCollider(root, new Vector3(0f, 1.0f, 0f), new Vector3(2.1f, 1.7f, 4.5f));
                return 2.25f;
            }
            Mesh mesh = Resources.Load<Mesh>(spec.ResourcePath + "/" + spec.ResourcePath);
            if (mesh != null)
            {
                GameObject body = new GameObject("Body");
                body.transform.SetParent(root.transform, false);
                float capitalScale = Gof2ShipSpecs.CapitalScale(id);
                body.transform.localPosition = new Vector3(0f,
                    spec.GroundOffset * capitalScale, 0f);
                body.transform.localScale = new Vector3(capitalScale,
                    capitalScale, capitalScale);
                MeshFilter filter = body.AddComponent<MeshFilter>();
                filter.mesh = mesh;
                MeshRenderer renderer = body.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = BuildGof2ShipMaterials(id, spec);
            }
            else
            {
                Debug.LogError("[VehicleBuilder] GoF2 ship mesh not found at Resources/" + spec.ResourcePath + "/" + spec.ResourcePath + " — using fallback body.");
                Part(root, "Chassis", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(spec.Width, spec.Height * 0.5f, spec.Length),
                    MatMetal("gof2FallbackBody", new Color(0.55f, 0.55f, 0.58f), 0.5f, 0.5f));
            }
            float scale518 = Gof2ShipSpecs.CapitalScale(id);
            Vector3 colliderCenter = new Vector3(0f,
                spec.GroundOffset * scale518, 0f);
            Vector3 colliderSize = new Vector3(spec.Width * scale518,
                spec.Height * scale518, spec.Length * scale518);
            AddCollider(root, colliderCenter, colliderSize);
            return spec.FrontZ * scale518;
        }

        /// <summary>
        /// Builds the Material[] for one GoF2 ship: exactly one material (the AEM
        /// carries one). URP Lit. The 4 ships with a real GoF2 diffuse .aei get
        /// it as the Base Map over a white base colour; the other 55 get their
        /// solid faction colour. Metallic 0.5 / smoothness 0.5 — inside the 0.6
        /// metallic cap (the runtime world has NO reflection probes, so a high
        /// metallic reads almost BLACK; the Batmobile's 0.9 reads as a flat black
        /// silhouette on the phone). Materials are NOT cached: each vehicle
        /// instance gets its own set (the count is small — one vehicle at a time).
        /// </summary>
        private static Material[] BuildGof2ShipMaterials(VehicleId id, Gof2ShipSpec spec)
        {
            Shader shader = FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[VehicleBuilder] No usable shader found for GoF2 ship " + id + ".");
                return new Material[0];
            }
            Material[] mats = new Material[spec.Materials.Length];
            for (int i = 0; i < spec.Materials.Length; i++)
            {
                Gof2ShipMaterialSpec s = spec.Materials[i];
                Material mat = new Material(shader);
                mat.SetColor("_BaseColor", new Color(s.R, s.G, s.B));
                if (!string.IsNullOrEmpty(s.BaseTexture))
                {
                    Texture2D diffuse = LoadVehicleTexture(spec.ResourcePath + "/" + s.BaseTexture);
                    if (diffuse != null)
                    {
                        mat.SetTexture("_BaseMap", diffuse);
                    }
                }
                mat.SetFloat("_Metallic", s.Metallic);
                mat.SetFloat("_Smoothness", s.Smoothness);
                mats[i] = mat;
            }
            return mats;
        }
    }
}
