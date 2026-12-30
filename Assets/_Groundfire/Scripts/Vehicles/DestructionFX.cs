// DestructionFX.cs — Groundfire build #416 (Jesse 2026-12-19).
// Realistic vehicle destruction: the vehicle catches fire (flame
// puffs over the hull, smoke, embers, flickering light), a bunch of
// secondary explosions go off at random hull points, then one big
// final explosion — fireball, shockwave shell, tumbling debris,
// lingering smoke — and only then does the vehicle disappear.
// Code-driven primitives with shared materials + property blocks;
// no particle-system assets (same house style as RaiderExplosionFX,
// which this replaces on the vehicle death paths; outpost buildings
// still use that one).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    internal sealed class DestructionFX : MonoBehaviour
    {
        // Timeline (fractions of the burn) and pool sizes. The
        // verifier mirrors these numbers.
        internal const float Secondary1 = 0.22f;
        internal const float Secondary2 = 0.45f;
        internal const float Secondary3 = 0.68f;
        internal const float Secondary4 = 0.86f;
        internal const float LingerSeconds = 1.6f;
        internal const int FlameCount = 30;
        internal const int SmokeCount = 20;
        internal const int EmberCount = 36;
        internal const int DebrisCount = 22;
        internal const int FinalSmokeCount = 14;

        private sealed class Puff
        {
            public Transform T;
            public Renderer R;
            public MaterialPropertyBlock Block;
            public Vector3 Vel;
            public float Age;
            public float Life;
            public float BaseScale;
            public float Seed;
        }

        private sealed class Flash
        {
            public Transform T;
            public Renderer R;
            public MaterialPropertyBlock Block;
            public float Age;
            public float Life;
            public float MaxScale;
            public bool Flat;
        }

        private sealed class Chunk
        {
            public Transform T;
            public Vector3 Vel;
            public Vector3 Spin;
        }

        private Transform target;
        private Vector3 centreOffset;
        private Vector3 extents;
        private float size;
        private float burnSeconds;
        private Action onVanish;
        private float elapsed;
        private bool vanished;
        private int nextSecondary;
        private Light fireLight;
        private float lightPulse;
        private Material flameMat;
        private Material smokeMat;
        private Material emberMat;
        private Material debrisMat;
        private readonly List<Puff> flames = new List<Puff>();
        private readonly List<Puff> smokes = new List<Puff>();
        private readonly List<Puff> embers = new List<Puff>();
        private readonly List<Flash> flashes = new List<Flash>();
        private readonly List<Chunk> debris = new List<Chunk>();
        // v631 perf (Jesse video 2026-12-30): every death
        // built ~86 transparent spheres + a point light +
        // 4 fresh materials; a dozen simultaneous deaths =
        // 1,000+ overdrawing spheres. Materials and a
        // low-poly sphere mesh are now shared, puff counts
        // scale down as concurrent explosions rise, lights
        // are capped, and flash shells are size-capped.
        private static int activeFx;
        private static Material sharedFlame, sharedSmoke,
            sharedEmber, sharedDebris;
        private static Mesh lowSphere;
        private int flameN = FlameCount, smokeN = SmokeCount,
            emberN = EmberCount, debrisN = DebrisCount;
        private bool allowLight = true;
        private float cullCheckAt;
        private bool renderersOn = true;
        private static readonly float[] SecondaryTimes =
            { Secondary1, Secondary2, Secondary3, Secondary4 };

        /// <summary>Play the destruction sequence on a vehicle.
        /// The vehicle must stay alive/visible until onVanish fires
        /// at the final explosion (destroy it or hide it there).
        /// Returns the burn length in seconds.</summary>
        public static float Play(Transform vehicle, bool isPlayer,
            Action onVanish)
        {
            if (vehicle == null)
            {
                if (onVanish != null) onVanish();
                return 0f;
            }
            Bounds bounds = VehicleBounds(vehicle);
            float size = Mathf.Clamp(
                Mathf.Max(bounds.size.x,
                    Mathf.Max(bounds.size.y, bounds.size.z)),
                4f, 95f);
            float burn = Mathf.Clamp(1.45f + size * 0.015f, 1.6f, 2.8f);
            if (isPlayer)
            {
                burn = Mathf.Max(burn, 2.0f);
            }
            GameObject root = new GameObject("DestructionFX");
            root.transform.position = bounds.center;
            DestructionFX fx = root.AddComponent<DestructionFX>();
            fx.target = vehicle;
            fx.centreOffset = bounds.center - vehicle.position;
            fx.extents = Vector3.Max(bounds.extents,
                new Vector3(1.2f, 0.7f, 1.8f));
            fx.size = size;
            fx.burnSeconds = burn;
            fx.onVanish = onVanish;
            int concurrent = activeFx;
            if (concurrent >= 10)
            {
                fx.flameN = 6; fx.smokeN = 4;
                fx.emberN = 8; fx.debrisN = 6;
                fx.allowLight = false;
            }
            else if (concurrent >= 6)
            {
                fx.flameN = 14; fx.smokeN = 9;
                fx.emberN = 16; fx.debrisN = 10;
                fx.allowLight = false;
            }
            else if (concurrent >= 3)
            {
                fx.flameN = 20; fx.smokeN = 13;
                fx.emberN = 24; fx.debrisN = 14;
            }
            fx.Build();
            return burn;
        }

        private static Bounds VehicleBounds(Transform vehicle)
        {
            Renderer[] renderers =
                vehicle.GetComponentsInChildren<Renderer>();
            bool have = false;
            Bounds bounds = new Bounds(vehicle.position, Vector3.one);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || !renderers[i].enabled)
                {
                    continue;
                }
                // Skip freak bounds (trails, huge helper quads):
                // a vehicle part is never 300 m across.
                if (renderers[i].bounds.size.magnitude > 300f)
                {
                    continue;
                }
                if (!have)
                {
                    bounds = renderers[i].bounds;
                    have = true;
                }
                else
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
            }
            return bounds;
        }

        private void Build()
        {
            activeFx++;
            if (sharedFlame == null)
            {
                sharedFlame = MakeMaterial(true);
                sharedSmoke = MakeMaterial(false);
                sharedEmber = MakeMaterial(true);
                sharedDebris = MakeMaterial(false);
            }
            flameMat = sharedFlame;
            smokeMat = sharedSmoke;
            emberMat = sharedEmber;
            debrisMat = sharedDebris;

            for (int i = 0; i < flameN; i++)
            {
                flames.Add(MakePuff(PrimitiveType.Sphere, flameMat));
                RespawnFlame(flames[i], true);
            }
            for (int i = 0; i < smokeN; i++)
            {
                smokes.Add(MakePuff(PrimitiveType.Sphere, smokeMat));
                RespawnSmoke(smokes[i], true);
            }
            for (int i = 0; i < emberN; i++)
            {
                embers.Add(MakePuff(PrimitiveType.Sphere, emberMat));
                RespawnEmber(embers[i], Vector3.zero, 0.45f, true);
            }

            if (allowLight)
            {
            fireLight = gameObject.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1f, 0.55f, 0.18f);
            fireLight.range = Mathf.Max(18f, size * 2.2f);
            fireLight.intensity = 5f;
            }

            // Ignition: the killing hit blows a first fireball out
            // of the hull, then the fire takes hold.
            SpawnFlash(Vector3.zero, size * 0.62f, 0.32f, false,
                new Color(1f, 0.72f, 0.30f));
            lightPulse = 1f;
            AudioManager.PlayExplosion(0.55f);
        }

        private Material MakeMaterial(bool additive)
        {
            Shader shader = RaiderAI.FindEffectShader();
            if (shader == null)
            {
                return null;
            }
            Material mat = new Material(shader);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend",
                (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)(additive
                ? UnityEngine.Rendering.BlendMode.One
                : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull",
                (int)UnityEngine.Rendering.CullMode.Off);
            mat.renderQueue =
                (int)UnityEngine.Rendering.RenderQueue.Transparent + 10;
            return mat;
        }

        private static Mesh LowSphere()
        {
            if (lowSphere != null) return lowSphere;
            // Icosphere (subdiv 1, 80 tris) vs Unity sphere
            // (~1,000 tris): puffs are soft transparent
            // blobs, facets are invisible at their alpha.
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            Vector3[] v =
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0),
                new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t),
                new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1),
                new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < v.Length; i++)
                v[i] = v[i].normalized * 0.5f;
            int[] f =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            List<Vector3> verts = new List<Vector3>(v);
            List<int> tris = new List<int>();
            Dictionary<long, int> mid =
                new Dictionary<long, int>();
            System.Func<int, int, int> midpoint = (a, b) =>
            {
                long key = a < b
                    ? ((long)a << 32) | (uint)b
                    : ((long)b << 32) | (uint)a;
                int idx;
                if (mid.TryGetValue(key, out idx)) return idx;
                Vector3 m = ((verts[a] + verts[b]) * 0.5f)
                    .normalized * 0.5f;
                idx = verts.Count;
                verts.Add(m);
                mid[key] = idx;
                return idx;
            };
            for (int i = 0; i < f.Length; i += 3)
            {
                int a = f[i], b = f[i + 1], c = f[i + 2];
                int ab = midpoint(a, b), bc = midpoint(b, c),
                    ca = midpoint(c, a);
                tris.AddRange(new[]
                    { a, ab, ca, b, bc, ab, c, ca, bc,
                      ab, bc, ca });
            }
            lowSphere = new Mesh();
            lowSphere.vertices = verts.ToArray();
            lowSphere.triangles = tris.ToArray();
            lowSphere.RecalculateNormals();
            lowSphere.RecalculateBounds();
            return lowSphere;
        }

        private Puff MakePuff(PrimitiveType type, Material mat)
        {
            GameObject go;
            if (type == PrimitiveType.Sphere)
            {
                go = new GameObject("Puff");
                go.AddComponent<MeshFilter>().sharedMesh =
                    LowSphere();
                go.AddComponent<MeshRenderer>();
            }
            else
            {
                go = GameObject.CreatePrimitive(type);
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                {
                    Destroy(col);
                }
            }
            go.transform.SetParent(transform, false);
            Renderer r = go.GetComponent<Renderer>();
            if (mat != null)
            {
                r.sharedMaterial = mat;
            }
            r.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return new Puff
            {
                T = go.transform,
                R = r,
                Block = new MaterialPropertyBlock(),
                Seed = UnityEngine.Random.value * 100f,
            };
        }

        private Vector3 HullPoint(float spread)
        {
            // Random point in the hull ellipsoid (local to the FX
            // root, which tracks the wreck centre).
            Vector3 p = UnityEngine.Random.insideUnitSphere;
            return new Vector3(p.x * extents.x, p.y * extents.y,
                p.z * extents.z) * spread;
        }

        private void RespawnFlame(Puff p, bool randomAge)
        {
            p.T.localPosition = HullPoint(0.85f)
                + Vector3.up * extents.y * 0.25f;
            p.Vel = new Vector3(
                UnityEngine.Random.Range(-0.4f, 0.4f),
                UnityEngine.Random.Range(1.6f, 3.2f),
                UnityEngine.Random.Range(-0.4f, 0.4f))
                * Mathf.Max(0.55f, size * 0.06f);
            p.Life = UnityEngine.Random.Range(0.35f, 0.7f);
            p.Age = randomAge
                ? UnityEngine.Random.value * p.Life : 0f;
            p.BaseScale = size * UnityEngine.Random.Range(0.16f, 0.30f);
        }

        private void RespawnSmoke(Puff p, bool randomAge)
        {
            p.T.localPosition = HullPoint(0.6f)
                + Vector3.up * extents.y * 0.6f;
            p.Vel = new Vector3(
                UnityEngine.Random.Range(-0.7f, 0.7f),
                UnityEngine.Random.Range(2.2f, 4.2f),
                UnityEngine.Random.Range(-0.7f, 0.7f))
                * Mathf.Max(0.55f, size * 0.06f);
            p.Life = UnityEngine.Random.Range(1.2f, 2.2f);
            p.Age = randomAge
                ? UnityEngine.Random.value * p.Life : 0f;
            p.BaseScale = size * UnityEngine.Random.Range(0.22f, 0.40f);
        }

        private void RespawnEmber(Puff p, Vector3 origin,
            float power, bool randomAge)
        {
            p.T.localPosition = origin + HullPoint(0.7f);
            Vector3 dir = UnityEngine.Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 0.9f + 0.25f;
            p.Vel = dir.normalized * size
                * UnityEngine.Random.Range(0.35f, 0.8f) * power;
            p.Life = UnityEngine.Random.Range(0.5f, 1.1f);
            p.Age = randomAge
                ? UnityEngine.Random.value * p.Life : 0f;
            p.BaseScale = Mathf.Max(0.09f, size * 0.016f);
        }

        private void SpawnFlash(Vector3 localPos, float maxScale,
            float life, bool flat, Color colour)
        {
            GameObject go = new GameObject("Flash");
            go.AddComponent<MeshFilter>().sharedMesh =
                LowSphere();
            go.AddComponent<MeshRenderer>();
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            Renderer r = go.GetComponent<Renderer>();
            if (flameMat != null)
            {
                r.sharedMaterial = flameMat;
            }
            r.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            Flash f = new Flash
            {
                T = go.transform,
                R = r,
                Block = new MaterialPropertyBlock(),
                Age = 0f,
                Life = life,
                MaxScale = maxScale,
                Flat = flat,
            };
            f.Block.SetColor("_BaseColor", colour);
            f.Block.SetColor("_Color", colour);
            r.SetPropertyBlock(f.Block);
            flashes.Add(f);
        }

        private void SecondaryExplosion()
        {
            Vector3 at = HullPoint(0.8f);
            SpawnFlash(at, size * UnityEngine.Random.Range(0.5f, 0.85f),
                0.30f, false, new Color(1f, 0.66f, 0.24f));
            for (int i = 0; i < embers.Count; i += 3)
            {
                RespawnEmber(embers[i], at, 1f, false);
            }
            lightPulse = 1f;
            AudioManager.PlayExplosion(0.38f);
        }

        private void FinalExplosion()
        {
            vanished = true;
            // The big one: fireball ~3x the vehicle length, a
            // flattened shockwave shell racing out, debris chunks
            // tumbling away, and a smoke burst that lingers after
            // the vehicle itself is gone.
            SpawnFlash(Vector3.zero,
                Mathf.Min(size * 3.0f, 90f), 0.55f, false,
                new Color(1f, 0.80f, 0.42f));
            SpawnFlash(Vector3.zero, size * 1.7f, 0.38f, false,
                new Color(1f, 0.58f, 0.16f));
            SpawnFlash(Vector3.zero,
                Mathf.Min(size * 4.2f, 120f), 0.70f, true,
                new Color(1f, 0.62f, 0.28f, 0.55f));
            for (int i = 0; i < embers.Count; i++)
            {
                RespawnEmber(embers[i], Vector3.zero, 1.9f, false);
            }
            for (int i = 0; i < FinalSmokeCount
                && i < smokes.Count; i++)
            {
                RespawnSmoke(smokes[i], false);
                smokes[i].Vel *= 1.7f;
                smokes[i].BaseScale *= 1.6f;
            }
            for (int i = 0; i < debrisN; i++)
            {
                Puff p = MakePuff(PrimitiveType.Cube, debrisMat);
                p.T.localPosition = HullPoint(0.7f);
                float s = size * UnityEngine.Random.Range(0.05f, 0.14f);
                p.T.localScale = new Vector3(s,
                    s * UnityEngine.Random.Range(0.4f, 1f),
                    s * UnityEngine.Random.Range(0.6f, 1.6f));
                Color c = UnityEngine.Random.value < 0.35f
                    ? new Color(0.85f, 0.38f, 0.10f, 1f)
                    : new Color(0.16f, 0.14f, 0.13f, 1f);
                p.Block.SetColor("_BaseColor", c);
                p.Block.SetColor("_Color", c);
                p.R.SetPropertyBlock(p.Block);
                Vector3 dir = UnityEngine.Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.8f + 0.3f;
                debris.Add(new Chunk
                {
                    T = p.T,
                    Vel = dir.normalized * size
                        * UnityEngine.Random.Range(0.45f, 1.05f),
                    Spin = new Vector3(
                        UnityEngine.Random.Range(-260f, 260f),
                        UnityEngine.Random.Range(-260f, 260f),
                        UnityEngine.Random.Range(-260f, 260f)),
                });
            }
            lightPulse = 2.2f;
            AudioManager.PlayExplosion(1.0f);
            if (onVanish != null)
            {
                Action cb = onVanish;
                onVanish = null;
                cb();
            }
        }

        private void SetPuffColour(Puff p, Color c)
        {
            p.Block.SetColor("_BaseColor", c);
            p.Block.SetColor("_Color", c);
            p.R.SetPropertyBlock(p.Block);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }
            elapsed += dt;

            // Track the wreck while it burns (it may coast or
            // tumble); after the final explosion the FX stays at
            // the blast point and the smoke/debris linger there.
            if (!vanished && target != null)
            {
                transform.position = target.position + centreOffset;
            }

            // Far explosions: hide puffs entirely (timeline
            // and onVanish still run).
            if (Time.time >= cullCheckAt)
            {
                cullCheckAt = Time.time + 0.25f;
                Camera cam = Camera.main;
                bool on = cam == null
                    || (cam.transform.position - transform.position)
                        .sqrMagnitude < 700f * 700f;
                if (on != renderersOn)
                {
                    renderersOn = on;
                    Renderer[] rs =
                        GetComponentsInChildren<Renderer>();
                    for (int i = 0; i < rs.Length; i++)
                        rs[i].enabled = on;
                    if (fireLight != null)
                        fireLight.enabled = on;
                }
            }
            float burnT = Mathf.Clamp01(elapsed / burnSeconds);
            if (!vanished)
            {
                while (nextSecondary < SecondaryTimes.Length
                    && burnT >= SecondaryTimes[nextSecondary])
                {
                    nextSecondary++;
                    SecondaryExplosion();
                }
                if (elapsed >= burnSeconds)
                {
                    FinalExplosion();
                }
            }

            // Fire grows as the burn goes on, dies with the wreck.
            float intensity = vanished ? 0f
                : Mathf.Lerp(0.55f, 1.45f, burnT);
            for (int i = 0; i < flames.Count; i++)
            {
                Puff p = flames[i];
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    if (vanished)
                    {
                        p.T.localScale = Vector3.zero;
                        continue;
                    }
                    RespawnFlame(p, false);
                }
                float t = p.Age / p.Life;
                p.T.localPosition += p.Vel * dt;
                float flicker = 0.82f + 0.30f * Mathf.Sin(
                    elapsed * 31f + p.Seed);
                float s = p.BaseScale * intensity * flicker
                    * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
                p.T.localScale = Vector3.one * Mathf.Max(0.001f, s);
                // White-yellow core cooling to deep red.
                Color c = t < 0.35f
                    ? Color.Lerp(new Color(1f, 0.92f, 0.62f),
                        new Color(1f, 0.55f, 0.12f), t / 0.35f)
                    : Color.Lerp(new Color(1f, 0.55f, 0.12f),
                        new Color(0.55f, 0.10f, 0.02f),
                        (t - 0.35f) / 0.65f);
                c.a = 0.55f * (1f - t) * Mathf.Min(1f, intensity);
                SetPuffColour(p, c);
            }

            for (int i = 0; i < smokes.Count; i++)
            {
                Puff p = smokes[i];
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    if (vanished)
                    {
                        p.T.localScale = Vector3.zero;
                        continue;
                    }
                    RespawnSmoke(p, false);
                }
                float t = p.Age / p.Life;
                p.T.localPosition += p.Vel * dt;
                p.Vel *= 1f - 0.55f * dt;
                float s = p.BaseScale * (0.55f + 1.5f * t);
                p.T.localScale = Vector3.one * s;
                float grey = Mathf.Lerp(0.30f, 0.10f, t);
                SetPuffColour(p, new Color(grey, grey * 0.96f,
                    grey * 0.92f,
                    0.34f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t))));
            }

            for (int i = 0; i < embers.Count; i++)
            {
                Puff p = embers[i];
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    if (vanished)
                    {
                        p.T.localScale = Vector3.zero;
                        continue;
                    }
                    RespawnEmber(p, Vector3.zero, 0.5f, false);
                }
                float t = p.Age / p.Life;
                p.Vel += Vector3.down * 5.5f * dt;
                p.T.localPosition += p.Vel * dt;
                p.T.localScale = Vector3.one * p.BaseScale
                    * (1f - 0.6f * t);
                SetPuffColour(p, new Color(1f,
                    Mathf.Lerp(0.75f, 0.25f, t), 0.08f,
                    0.9f * (1f - t)));
            }

            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                Flash f = flashes[i];
                f.Age += dt;
                float t = f.Age / f.Life;
                if (t >= 1f)
                {
                    Destroy(f.T.gameObject);
                    flashes.RemoveAt(i);
                    continue;
                }
                float ease = 1f - (1f - t) * (1f - t);
                float s = Mathf.Max(0.01f, f.MaxScale * ease);
                f.T.localScale = f.Flat
                    ? new Vector3(s, s * 0.16f, s)
                    : Vector3.one * s;
                Color c = f.Block.GetColor("_BaseColor");
                c.a = 0.75f * (1f - t) * (1f - t);
                f.Block.SetColor("_BaseColor", c);
                f.Block.SetColor("_Color", c);
                f.R.SetPropertyBlock(f.Block);
            }

            for (int i = 0; i < debris.Count; i++)
            {
                Chunk ch = debris[i];
                ch.Vel += Vector3.down * 6.5f * dt;
                ch.Vel *= 1f - 0.35f * dt;
                ch.T.localPosition += ch.Vel * dt;
                ch.T.Rotate(ch.Spin * dt, Space.Self);
            }

            if (fireLight != null)
            {
                lightPulse = Mathf.Max(0f, lightPulse - dt * 3.2f);
                float flicker = 0.75f + 0.45f * Mathf.PerlinNoise(
                    elapsed * 9f, 0.37f);
                float baseI = vanished
                    ? Mathf.Max(0f, 6f - (elapsed - burnSeconds) * 7f)
                    : (3.5f + 5f * burnT) * flicker;
                fireLight.intensity = baseI + lightPulse * 14f;
            }

            if (elapsed >= burnSeconds + LingerSeconds)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            // Materials/mesh are shared statics now — never
            // destroyed per explosion.
            activeFx = Mathf.Max(0, activeFx - 1);
        }
    }
}
