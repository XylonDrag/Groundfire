// Groundfire — ocean bubbles, Deep Odyssey-style (2026-11-30, Jesse:
// "Add bubbles in the ocean exactly how deep Odyssey does it").
//
// Deep's bubble behaviour, all quoted from the decompiled Godot
// remake of Deep 3D Submarine Odyssey in ~/workspace/deep_bubbles/
// (gdre_tools output; the J2ME original's in-game bubbles are not
// visible in the extracted JAR — its bubble_0..5.png sprites are
// loading-screen only). Sources, per system:
//
//   Shader — assets/native/presentation/bubble.gdshader: unshaded,
//     blend_mix, depth_draw_never, cull_disabled, fog_disabled.
//     Billboarded quad, diameter = INSTANCE_CUSTOM.x with an 8 px
//     floor; rim at r = 0.76, glint at (-0.32, -0.42), mist (1-r)^2;
//     ALBEDO = tint * mix((0.55,0.73,0.8), (0.92,1,1), rim+glint);
//     ALPHA = (rim*0.7 + glint*0.8 + mist*0.09) * visibility * tint.a
//     * (1 - smoothstep(0.92, 1, r)). Ported verbatim to
//     Assets/_Groundfire/Shaders/Bubble.shader, EXCEPT fog: Deep
//     disables fog (its fog is long-range volumetric, density
//     0.00024, length 850); Groundfire's underwater fog is 0-55 m,
//     so the bubbles take scene fog or they would glow through it.
//   NPC trail — decompiled_all/bubble_trail.gd + npc.gd:158-162 +
//     combat_effects.gd:183-186: pool 20 per NPC, one bubble per
//     120 ms, life 1800 ms, rise rand 400-900 cm/s (4-9 m/s),
//     spawned at the NPC origin minus forward x 5.12 m (heading
//     magnitude 4096 fixed; offset 4096*4096/32768 = 512 cm),
//     visual rng seed 811, diameter = remaining/1800 * 1.4 m,
//     opacity = remaining/1800, tint 8bbbc8, culled past 400 m,
//     visibility fades 240-400 m, with a birth fade-in
//     (smoothstep(0, 0.12, 1 - opacity)).
//   Player wake — combat_effects.gd:96-136: two stern outlets at
//     centre +/- 0.36*width, -0.08*height, stern + 0.5 m; spawn
//     interval lerps 0.24 s (idle) to 0.035 s (full throttle);
//     two bubbles per interval (one per side); golden-angle
//     scatter, phase = serial * 2.399963, radius 0.22 m; size
//     0.16-0.38 m; velocity = backward * (3 + power*4) +
//     scatter * 0.85 + up * 0.9; life 2.4 s; diameter grows
//     *(1 + age*1.8); opacity = smoothstep(0, 0.02, age) *
//     (1-age)^1.4 * lerp(0.28, 0.8, power), faded in 4-12 m and
//     out 240-400 m; tint c4e3e9; cleared while docked; spawn
//     timer capped at interval*8.
//   Ambient cloud — decompiled_all/abyss.gd:88-109 +
//     particulate.gdshader: 720 instances in a +/-45 m box around
//     the camera, 1 in 3 are bubbles (240; the rest are marine
//     snow, NOT built here — Groundfire has no snow system),
//     bubble size 0.16-0.48 m, seed rng 902602, rise
//     0.75-1.25 m/s, x/z sinusoidal drift, 90 m wrap cell around
//     the eye (world-anchored, via eye_phase), fade in 3-8 m,
//     out 26-42 m, 9 px floor. (The headlight cone boost is
//     skipped: Groundfire's dive lights are a spot + fill, not
//     the remake's twin headlight cones.)
//   Torpedo trail — combat_effects.gd:171-174: homing weapons
//     only, 14 bubbles per frame at -velocity*j/5 + a spiral side
//     (sin(j*2.4 + elapsed_ms*0.002), cos(j*1.7), 0) * j*0.035,
//     scale 0.12 + j*0.014, opacity 0.36 - j*0.023.
//
// Groundfire mappings (interpretations, marked [GF] in code):
//   * "Throttle" is the dive speed-slider fraction
//     (InputProvider.SpeedSliderFraction; 0.4 default while diving)
//     — Deep's throttle is the speed setting, not the actual speed.
//   * Deep's stern is +Z in its model frame; Groundfire vehicles
//     are nose +Z, so the wake outlets sit at local -Z (stern) and
//     the backward velocity is -transform.forward.
//   * Deep's torpedoes fly ~15-25 m/s, so -velocity*j/5 spans
//     ~30-65 m; Groundfire missiles fly 555-1250 m/s, which would
//     put the 14th bubble kilometres behind. The spacing is capped
//     so the trail never spans more than 40 m (Deep's order of
//     magnitude), keeping the 14-bubble count, scales, opacities
//     and spiral exactly.
//   * The ambient cloud only exists while the camera is underwater
//     (Deep's whole game is underwater; Groundfire's is not).
//   * Trail bubbles are only for the 15 submersibles circling the
//     underwater station pad — Deep's trails are for NPC vessels,
//     and the subs are Groundfire's only underwater vessels.
//     Fish/sharks/whales get none, exactly as Deep's creatures do.
//   * All bubble kinds render through the one Bubble shader, so
//     the ambient bubbles use its rim/glint coefficients (0.7/0.8/
//     0.09) rather than the particulate shader's (0.6/0.7/0.018),
//     and the unified pixel floor is 8 px (Deep's ambient floor
//     is 9 px). Visually the same hollow-rim look.
//
// Rendering: one combined dynamic mesh (max 1024 quads — Deep's
// pool size), CPU-billboarded each frame, drawn with the Bubble
// shader. No per-frame allocation after warmup (reused lists;
// the torpedo scan allocates one small array per frame while
// diving, when missiles exist).
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public class OceanBubbles : MonoBehaviour
    {
        // ---- Deep constants (proven; see header) ----
        private const int MaxQuads = 1024;               // Deep pool size
        private const int TrailPoolPerSub = 20;          // bubble_trail.gd
        private const float TrailIntervalMs = 120f;      // 120 ms
        private const float TrailLifeMs = 1800f;         // 1800 ms
        private const float TrailExhaustOffset = 5.12f;  // npc.gd:161
        private const float TrailMaxDiameter = 1.4f;     // combat_effects:186
        private const float WakeLife = 2.4f;             // combat_effects:101
        private const int AmbientBubbleCount = 240;      // 720 / 3, abyss.gd:96-101
        private const float AmbientCell = 90f;           // particulate wrap cell
        private const int TorpedoBubbles = 14;           // combat_effects:172
        private const float TorpedoMaxSpan = 40f;        // [GF] see header
        private const float CullDistance = 400f;         // combat_effects:92
        private const float CullDistanceSq = CullDistance * CullDistance;

        private static readonly Color TrailTint = new Color(0.545f, 0.733f, 0.784f); // 8bbbc8
        private static readonly Color WakeTint = new Color(0.769f, 0.890f, 0.914f);  // c4e3e9
        private static readonly Color AmbientTint = new Color(0.76f, 0.91f, 0.94f); // particulate ALBEDO (bubble)

        // Fallback vehicle bounds when the player vehicle has no
        // BoxCollider — same numbers as DiveLights' fallback.
        private static readonly Vector3 FallbackCentre = new Vector3(0f, 0.65f, 0f);
        private static readonly Vector3 FallbackSize = new Vector3(1.9f, 1.3f, 4.3f);

        private struct WakeBubble
        {
            public Vector3 position;
            public Vector3 velocity;
            public float age;
            public float power;
            public float size;
        }

        private struct TrailBubble
        {
            public float lifeMs; // 0 = free slot
            public Vector3 position;
            public float rise;   // m/s
        }

        private class TrailState
        {
            public float timerMs;
            public readonly TrailBubble[] pool = new TrailBubble[TrailPoolPerSub];
            public readonly System.Random rng;

            public TrailState(int seed)
            {
                rng = new System.Random(seed);
            }
        }

        private struct AmbientBubble
        {
            public Vector3 basePosition; // in the +/-45 m box
            public float seed;           // 0..1 (Deep: INSTANCE_CUSTOM.x)
            public float size;           // diameter 0.16-0.48 m
        }

        /// <summary>
        /// Zero-edit hookup: creates the one persistent OceanBubbles
        /// object after the first scene loads. Idempotent — a second
        /// call (domain reload, scene re-entry) finds the existing
        /// component and does nothing. Same pattern as DiveLights.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindFirstObjectByType<OceanBubbles>() != null)
            {
                return;
            }

            GameObject go = new GameObject("OceanBubbles");
            DontDestroyOnLoad(go);
            go.AddComponent<OceanBubbles>();
        }

        private Mesh bubbleMesh;
        private Camera mainCamera;
        private float elapsed;       // seconds, for the torpedo spiral (Deep: region.elapsed_ms)
        private float ambientClock;  // Deep: ambient_clock (runs always, so re-entering water doesn't jump the cloud)
        private float pixelWorldAt1m; // world size of 1 px at 1 m from the camera
        private Vector3 camRight;
        private Vector3 camUp;

        private readonly List<Vector3> verts = new List<Vector3>(MaxQuads * 4);
        private readonly List<Vector2> uvs = new List<Vector2>(MaxQuads * 4);
        private readonly List<Color> colors = new List<Color>(MaxQuads * 4);
        private int quadCount;

        private readonly List<WakeBubble> wake = new List<WakeBubble>();
        private float wakeTimer;
        private int wakeSerial;
        private readonly Vector3[] wakePrevious = new Vector3[2];
        private bool wakeHasPrevious;

        private readonly List<TrailState> trailStates = new List<TrailState>();
        private AmbientBubble[] ambient;

        private void Awake()
        {
            InitAmbient();

            bubbleMesh = new Mesh();
            bubbleMesh.name = "OceanBubbles";
            bubbleMesh.MarkDynamic();
            // Triangle buffer for MaxQuads quads, built once; the
            // vertex buffers are always filled to exactly MaxQuads
            // quads (degenerate padding), so the counts match.
            int[] tris = new int[MaxQuads * 6];
            for (int q = 0; q < MaxQuads; q++)
            {
                int v = q * 4;
                int t = q * 6;
                tris[t + 0] = v + 0; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v + 2; tris[t + 4] = v + 1; tris[t + 5] = v + 3;
            }
            bubbleMesh.SetTriangles(tris, 0);
            bubbleMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);

            Shader shader = Shader.Find("Groundfire/Bubble");
            if (shader == null)
            {
                Debug.LogError("[OceanBubbles] Groundfire/Bubble shader not found — bubbles disabled.");
                enabled = false;
                return;
            }
            Material mat = new Material(shader);
            mat.renderQueue = 3001; // just after Transparent, so the water surface never hides the bubbles
            MeshFilter filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = bubbleMesh;
            MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void InitAmbient()
        {
            // Deep abyss.gd:96-103: 720 instances, bubble = i % 3 == 0,
            // radius 0.16-0.48 (bubbles) / 0.025-0.065 (motes), seed
            // rng 902602. Run the full loop in Deep's draw order and
            // keep only the 240 bubbles (Groundfire has no marine
            // snow system).
            System.Random rng = new System.Random(902602);
            List<AmbientBubble> list = new List<AmbientBubble>(AmbientBubbleCount);
            for (int i = 0; i < 720; i++)
            {
                bool isBubble = i % 3 == 0;
                float size = isBubble
                    ? 0.16f + (float)rng.NextDouble() * 0.32f
                    : 0.025f + (float)rng.NextDouble() * 0.04f;
                Vector3 basePos = new Vector3(
                    (float)rng.NextDouble() * 90f - 45f,
                    (float)rng.NextDouble() * 90f - 45f,
                    (float)rng.NextDouble() * 90f - 45f);
                float seed = (float)rng.NextDouble();
                if (isBubble)
                {
                    list.Add(new AmbientBubble { basePosition = basePos, seed = seed, size = size });
                }
            }
            ambient = list.ToArray();
        }

        private void Update()
        {
            if (bubbleMesh == null)
            {
                return;
            }
            elapsed += Time.deltaTime;
            ambientClock += Time.deltaTime;

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
            if (mainCamera == null)
            {
                return;
            }

            // Per-frame camera basis (billboarding) + pixel floor.
            Transform camT = mainCamera.transform;
            camRight = camT.right;
            camUp = camT.up;
            float fovRad = mainCamera.fieldOfView * Mathf.Deg2Rad;
            pixelWorldAt1m = 2f * Mathf.Tan(fovRad * 0.5f) / Mathf.Max(1, Screen.height);

            GameManager gameManager = GameManager.Instance;
            VehicleController player = gameManager != null ? gameManager.PlayerVehicle : null;
            bool diving = player != null && player.IsDiving;
            // 2026-11-30 mine (underground world): the camera is
            // below -1 m down here too, but it is NOT underwater —
            // no ambient bubbles in the mine.
            bool cameraUnderwater = camT.position.y < OceanBuilder.WaterY
                && !MineGateway.IsUnderground;

            quadCount = 0;
            verts.Clear();
            uvs.Clear();
            colors.Clear();

            UpdateWake(player, diving && !GarageUI.GarageOpen);
            UpdateTrails(camT.position);
            if (cameraUnderwater)
            {
                UpdateAmbient(camT.position);
            }
            if (diving)
            {
                UpdateTorpedoTrails(camT.position);
            }

            // Pad the rest of the pool with degenerate quads (zero
            // area, alpha 0) so the vertex count always matches the
            // fixed triangle buffer.
            Vector3 padPos = camT.position;
            Color clear = new Color(0f, 0f, 0f, 0f);
            while (quadCount < MaxQuads)
            {
                for (int k = 0; k < 4; k++)
                {
                    verts.Add(padPos);
                    uvs.Add(Vector2.zero);
                    colors.Add(clear);
                }
                quadCount++;
            }

            bubbleMesh.SetVertices(verts);
            bubbleMesh.SetUVs(0, uvs);
            bubbleMesh.SetColors(colors);
            // The mesh is built in world space around the camera; a
            // huge bounds box keeps frustum culling from ever
            // dropping it (the per-bubble distance culls above do
            // the real work).
            bubbleMesh.bounds = new Bounds(camT.position, Vector3.one * 1000f);
        }

        /// <summary>Appends one camera-facing quad (Deep's bubble sprite).</summary>
        private void Emit(Vector3 centre, float diameter, Color tint, float alpha)
        {
            if (quadCount >= MaxQuads || alpha <= 0.001f)
            {
                return;
            }
            Vector3 camPos = mainCamera.transform.position;
            float dist = Vector3.Distance(centre, camPos);
            // Deep bubble.gdshader: diameter = max(diameter, pixel * 8).
            float d = Mathf.Max(diameter, pixelWorldAt1m * dist * 8f) * 0.5f;
            Vector3 r = camRight * d;
            Vector3 u = camUp * d;
            verts.Add(centre - r - u);
            verts.Add(centre + r - u);
            verts.Add(centre - r + u);
            verts.Add(centre + r + u);
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(0f, 1f));
            uvs.Add(new Vector2(1f, 1f));
            Color c = tint;
            c.a = alpha;
            colors.Add(c);
            colors.Add(c);
            colors.Add(c);
            colors.Add(c);
            quadCount++;
        }

        private void UpdateWake(VehicleController player, bool active)
        {
            float dt = Time.deltaTime;
            // Age + integrate first (Deep ages before the docked check).
            for (int i = wake.Count - 1; i >= 0; i--)
            {
                WakeBubble b = wake[i];
                b.age += dt;
                b.position += b.velocity * dt;
                if (b.age >= WakeLife)
                {
                    wake.RemoveAt(i);
                    continue;
                }
                wake[i] = b;
            }
            if (!active || player == null)
            {
                // Deep: cleared while docked (session.docked); here
                // also when not diving.
                wake.Clear();
                wakeTimer = 0f;
                wakeSerial = 0;
                wakeHasPrevious = false;
                return;
            }

            // Outlets from the vehicle collider bounds (Deep:
            // model.solid_bounds()).
            Transform vt = player.transform;
            Vector3 centre;
            Vector3 size;
            BoxCollider box = player.GetComponent<BoxCollider>();
            if (box != null)
            {
                centre = box.center;
                size = box.size;
            }
            else
            {
                centre = FallbackCentre;
                size = FallbackSize;
            }
            Vector3[] outlets = new Vector3[2];
            for (int side = 0; side < 2; side++)
            {
                int s = side == 0 ? -1 : 1;
                // Deep: centre + (+/-0.36*size.x, -0.08*size.y, 0);
                // local.z = bounds.end.z + 0.5.
                // [GF] Groundfire nose is +Z, so the stern is -Z.
                Vector3 local = centre + new Vector3(size.x * 0.36f * s, -size.y * 0.08f, 0f);
                local.z = centre.z - size.z * 0.5f - 0.5f;
                outlets[side] = vt.TransformPoint(local);
            }
            if (!wakeHasPrevious)
            {
                wakePrevious[0] = outlets[0];
                wakePrevious[1] = outlets[1];
                wakeHasPrevious = true;
            }

            // [GF] "Throttle" is the dive speed-slider fraction
            // (Deep: throttle 0-100).
            float power = Mathf.Clamp01(InputProvider.SpeedSliderFraction);
            float interval = Mathf.Lerp(0.24f, 0.035f, power);
            wakeTimer = Mathf.Min(wakeTimer + dt, interval * 8f);
            while (wakeTimer >= interval)
            {
                wakeTimer -= interval;
                for (int side = 0; side < 2; side++)
                {
                    float t = Mathf.Clamp01(1f - wakeTimer / Mathf.Max(dt, 0.0001f));
                    Vector3 at = Vector3.Lerp(wakePrevious[side], outlets[side], t);
                    float phase = wakeSerial * 2.399963f;
                    Vector3 scatter = vt.right * Mathf.Cos(phase) + vt.up * Mathf.Sin(phase);
                    float bubbleSize = 0.16f + 0.22f * (Mathf.Sin(phase * 1.7f) * 0.5f + 0.5f);
                    // [GF] backward is -forward (Deep's frame has the stern at +Z).
                    Vector3 velocity = -vt.forward * (3f + power * 4f) + scatter * 0.85f + Vector3.up * 0.9f;
                    wake.Add(new WakeBubble
                    {
                        position = at + scatter * 0.22f,
                        velocity = velocity,
                        age = 0f,
                        power = power,
                        size = bubbleSize
                    });
                    wakeSerial++;
                }
            }
            wakePrevious[0] = outlets[0];
            wakePrevious[1] = outlets[1];

            Vector3 camPos = mainCamera.transform.position;
            foreach (WakeBubble b in wake)
            {
                float ageF = b.age / WakeLife;
                float opacity = Mathf.SmoothStep(0f, 0.02f, ageF)
                    * Mathf.Pow(1f - ageF, 1.4f)
                    * Mathf.Lerp(0.28f, 0.8f, b.power);
                float dist = Vector3.Distance(b.position, camPos);
                opacity *= Mathf.SmoothStep(4f, 12f, dist)
                    * (1f - Mathf.SmoothStep(240f, 400f, dist));
                if (opacity <= 0.001f)
                {
                    continue;
                }
                Emit(b.position, b.size * (1f + ageF * 1.8f), WakeTint, opacity);
            }
        }

        private void UpdateTrails(Vector3 camPos)
        {
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
            // subs are the camera's world's subs — Vossk subs get
            // bubbles in the Vossk ocean, Terran subs in the Terran
            // one. The camera's x routes the world (the two oceans
            // are 20 km apart, so this is unambiguous).
            IReadOnlyList<Transform> subs = CreatureSpawner.SubmersibleTransformsFor(
                WorldData.WorldForX(camPos.x));
            if (subs == null)
            {
                trailStates.Clear();
                return;
            }
            // One trail state per sub (Deep: one bubble_trail per NPC,
            // visual rng seed 811). Rebuild if the sub count changed.
            while (trailStates.Count < subs.Count)
            {
                trailStates.Add(new TrailState(811 + trailStates.Count));
            }
            while (trailStates.Count > subs.Count)
            {
                trailStates.RemoveAt(trailStates.Count - 1);
            }

            float dt = Time.deltaTime;
            for (int s = 0; s < subs.Count; s++)
            {
                Transform sub = subs[s];
                if (sub == null)
                {
                    continue;
                }
                TrailState state = trailStates[s];
                for (int i = 0; i < TrailPoolPerSub; i++)
                {
                    if (state.pool[i].lifeMs > 0f)
                    {
                        state.pool[i].lifeMs = Mathf.Max(0f, state.pool[i].lifeMs - dt * 1000f);
                        Vector3 p = state.pool[i].position;
                        // Deep: position[1] -= rise*delta_ms/1000 in
                        // fixed coords = +Y in Unity (rises).
                        p.y += state.pool[i].rise * dt;
                        state.pool[i].position = p;
                    }
                }
                state.timerMs += dt * 1000f;
                if (state.timerMs >= TrailIntervalMs)
                {
                    state.timerMs %= TrailIntervalMs;
                    int slot = -1;
                    for (int i = 0; i < TrailPoolPerSub; i++)
                    {
                        if (state.pool[i].lifeMs <= 0f)
                        {
                            slot = i;
                            break;
                        }
                    }
                    if (slot >= 0)
                    {
                        Vector3 origin = sub.position - sub.forward * TrailExhaustOffset;
                        state.pool[slot].lifeMs = TrailLifeMs;
                        state.pool[slot].position = origin;
                        state.pool[slot].rise = 4f + (float)state.rng.NextDouble() * 5f; // 400-900 cm/s
                    }
                }
                for (int i = 0; i < TrailPoolPerSub; i++)
                {
                    float remaining = state.pool[i].lifeMs;
                    if (remaining <= 0f)
                    {
                        continue;
                    }
                    Vector3 at = state.pool[i].position;
                    float distSq = (at - camPos).sqrMagnitude;
                    if (distSq > CullDistanceSq)
                    {
                        continue;
                    }
                    float dist = Mathf.Sqrt(distSq);
                    float fraction = remaining / TrailLifeMs;
                    float opacity = fraction;
                    // Deep bubble(): visibility = (1 - smoothstep(240,
                    // 400, d)) * smoothstep(0, 0.12, 1 - opacity);
                    // shader visibility = opacity * visibility.
                    float visibility = (1f - Mathf.SmoothStep(240f, 400f, dist))
                        * Mathf.SmoothStep(0f, 0.12f, 1f - opacity);
                    Emit(at, fraction * TrailMaxDiameter, TrailTint, opacity * visibility);
                }
            }
        }

        private void UpdateAmbient(Vector3 camPos)
        {
            // Deep particulate.gdshader vertex(), bubble branch:
            // rise 0.75 + seed*0.5 m/s, x drift
            // sin(drift*0.35 + seed*30) * (0.35 + 0.2), z drift
            // sin(drift*0.21 + seed*17) * 0.3, 90 m wrap cell around
            // the eye (world-anchored via eye_phase), shine =
            // 0.85 * (1 - smoothstep(26, 42, d)) * smoothstep(3, 8, d).
            float t = ambientClock;
            Vector3 eyePhase = new Vector3(
                Fposmod(camPos.x, AmbientCell),
                Fposmod(camPos.y, AmbientCell),
                Fposmod(camPos.z, AmbientCell));
            for (int i = 0; i < ambient.Length; i++)
            {
                AmbientBubble b = ambient[i];
                Vector3 relative = b.basePosition - camPos;
                relative.y += t * (0.75f + b.seed * 0.5f);
                relative.x += Mathf.Sin(t * 0.35f + b.seed * 30f) * 0.55f;
                relative.z += Mathf.Sin(t * 0.21f + b.seed * 17f) * 0.3f;
                Vector3 centre = camPos + new Vector3(
                    WrapCell(relative.x - eyePhase.x),
                    WrapCell(relative.y - eyePhase.y),
                    WrapCell(relative.z - eyePhase.z));
                float dist = Vector3.Distance(centre, camPos);
                float shine = 0.85f
                    * (1f - Mathf.SmoothStep(26f, 42f, dist))
                    * Mathf.SmoothStep(3f, 8f, dist);
                if (shine <= 0.001f)
                {
                    continue;
                }
                Emit(centre, b.size, AmbientTint, shine);
            }
        }

        private void UpdateTorpedoTrails(Vector3 camPos)
        {
            Missile[] missiles = Object.FindObjectsByType<Missile>(FindObjectsSortMode.None);
            foreach (Missile m in missiles)
            {
                // Deep: homing weapons only.
                if (m == null || !m.IsHoming)
                {
                    continue;
                }
                Vector3 at = m.transform.position;
                if (at.y >= OceanBuilder.WaterY)
                {
                    continue;
                }
                Vector3 velocity = m.Velocity;
                float speed = velocity.magnitude;
                // [GF] Deep: at - velocity*j/5 (torpedoes ~15-25 m/s
                // -> 3-5 m spacing). Groundfire missiles fly
                // 555-1250 m/s; cap the spacing so the 14-bubble
                // trail spans at most 40 m (Deep's order of
                // magnitude).
                float spacing = Mathf.Min(speed * 0.2f, TorpedoMaxSpan / (TorpedoBubbles - 1));
                Vector3 dir = speed > 0.01f ? velocity / speed : Vector3.forward;
                float elapsedMs = elapsed * 1000f;
                for (int j = 0; j < TorpedoBubbles; j++)
                {
                    Vector3 side = new Vector3(
                        Mathf.Sin(j * 2.4f + elapsedMs * 0.002f),
                        Mathf.Cos(j * 1.7f),
                        0f) * j * 0.035f;
                    Vector3 pos = at - dir * spacing * j + side;
                    float distSq = (pos - camPos).sqrMagnitude;
                    if (distSq > CullDistanceSq)
                    {
                        continue;
                    }
                    float dist = Mathf.Sqrt(distSq);
                    float opacity = 0.36f - j * 0.023f;
                    float visibility = (1f - Mathf.SmoothStep(240f, 400f, dist))
                        * Mathf.SmoothStep(0f, 0.12f, 1f - opacity);
                    Emit(pos, 0.12f + j * 0.014f, TrailTint, opacity * visibility);
                }
            }
        }

        // Godot fposmod (always >= 0).
        private static float Fposmod(float v, float m)
        {
            float r = v % m;
            if (r < 0f)
            {
                r += m;
            }
            return r;
        }

        // One axis of Deep's wrap: mod(v - eye_phase + 45, 90) - 45.
        private static float WrapCell(float v)
        {
            float m = (v + AmbientCell * 0.5f) % AmbientCell;
            if (m < 0f)
            {
                m += AmbientCell;
            }
            return m - AmbientCell * 0.5f;
        }
    }
}
