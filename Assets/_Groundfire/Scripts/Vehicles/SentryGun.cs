using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Groundfire
{
    /// <summary>
    /// Deployed sentry gun (2026-12-05, Jesse, build #127): the GoF2
    /// T'Suum secondary deploys a stationary gun that auto-fires at
    /// nearby hostiles — it is NOT a missile. Spawned by
    /// VehicleMissileSystem behind the player's ship, clear of the
    /// hull. Fires the fitted T'Suum's own damage at its own fire
    /// rate (14 dmg at 4/s, items_42 fid 9 / fid 11) at the nearest
    /// hostile/police NPC or ground raider within the def's GoF2
    /// range, for SentryLifetime seconds, then self-destructs.
    /// Same target rules as the turrets (hostile / police only; the
    /// player's lock is ignored). Does not fire while the garage is
    /// open or a dialogue is open (same gate as the turrets). A
    /// transient world object — it is not saved; on load it is gone,
    /// like a missile or a mine.
    /// DURATION: GoF2 publishes no sentry duration in items_42, so
    /// 60 s is a Groundfire choice (the same scale as the mine
    /// lifetimes, 40–60 s) — flagged here, not a GoF2 stat.
    /// Visuals are built in code (box body + barrel + tracer),
    /// URP Unlit/flat materials — no new assets.
    /// </summary>
    public class SentryGun : MonoBehaviour
    {
        /// <summary>How long a deployed sentry gun lasts (see the
        /// class doc — a Groundfire choice, not a GoF2 stat).</summary>
        public const float SentryLifetime = 60f;

        private const float TracerLifetime = 0.08f;

        private WeaponDef def;
        private float lifetime;
        private float cooldownTimer;
        private float tracerTimer;
        // Build #462: burst-train travel state.
        private Vector3 tracerFrom;
        private Vector3 tracerTo;
        private ShotStyle tracerStyle;
        private float tracerHold;
        private Transform barrelTip;
        private LineRenderer tracer;
        private Material tracerMaterial;
        private LineRenderer glowTracer;
        private Material glowMaterial;

        /// <summary>Deploys the sentry with the fitted secondary's
        /// stats. Call right after creating the GameObject; the
        /// sentry takes its position from its own transform (set by
        /// the caller before Deploy).</summary>
        public void Deploy(WeaponDef sentryDef)
        {
            def = sentryDef;
            lifetime = SentryLifetime;
            BuildVisuals();
            BuildTracer();
        }

        private void BuildVisuals()
        {
            Shader shader = RaiderAI.FindEffectShader();

            // Body: dark box, 0.8 m across.
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = new Vector3(0.8f, 0.5f, 0.8f);
            DestroyCollider(body);
            ShotStyle sentryStyle = WeaponShotStyles.For(def);
            SetPartMaterial(body, shader, Color.Lerp(
                new Color(0.2f, 0.2f, 0.22f), sentryStyle.Glow, 0.35f));

            // Barrel: cylinder along Z (primitive axis is Y, so
            // rotate 90 deg about X), 0.12 m dia x 1.2 m long.
            GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel.name = "Barrel";
            barrel.transform.SetParent(transform, false);
            barrel.transform.localPosition = new Vector3(0f, 0.1f, 0.6f);
            barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            barrel.transform.localScale = new Vector3(0.12f, 1.2f, 0.12f);
            DestroyCollider(barrel);
            SetPartMaterial(barrel, shader, sentryStyle.Core);

            // Barrel tip: the tracer starts here.
            GameObject tip = new GameObject("BarrelTip");
            tip.transform.SetParent(transform, false);
            tip.transform.localPosition = new Vector3(0f, 0.1f, 1.25f);
            barrelTip = tip.transform;
        }

        private void BuildTracer()
        {
            GameObject tracerObj = new GameObject("Tracer");
            tracerObj.transform.SetParent(transform, false);
            tracer = tracerObj.AddComponent<LineRenderer>();
            tracer.positionCount = 2;
            tracer.startWidth = 0.05f;
            tracer.endWidth = 0.05f;
            tracer.useWorldSpace = true;
            tracer.enabled = false;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (shader != null)
            {
                Material mat = new Material(shader);
                mat.SetColor("_BaseColor", new Color(1f, 0.85f, 0.3f, 1f));
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
                tracer.material = mat;
                tracerMaterial = mat;
                GameObject glowObj = new GameObject("TracerGlow");
                glowObj.transform.SetParent(transform, false);
                glowTracer = glowObj.AddComponent<LineRenderer>();
                glowTracer.positionCount = 2;
                glowTracer.useWorldSpace = true;
                glowTracer.enabled = false;
                Material gmat = new Material(shader);
                gmat.SetColor("_BaseColor", Color.white);
                gmat.SetFloat("_Surface", 1f);
                gmat.SetFloat("_Blend", 2f);
                gmat.SetInt("_SrcBlend", (int)BlendMode.One);
                gmat.SetInt("_DstBlend", (int)BlendMode.One);
                gmat.SetInt("_ZWrite", 0);
                gmat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                gmat.renderQueue = (int)RenderQueue.Transparent;
                glowTracer.material = gmat;
                glowMaterial = gmat;
            }
        }

        private static void DestroyCollider(GameObject go)
        {
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }
        }

        private static void SetPartMaterial(GameObject go, Shader shader, Color color)
        {
            if (shader == null)
            {
                return;
            }
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer == null)
            {
                return;
            }
            Material material = new Material(shader);
            RaiderAI.SetFlatColor(material, color);
            renderer.material = material;
        }

        // Laser shots never linger (Jesse 2026-12-25):
        // disabling mid-shot would freeze the sentry
        // tracer on screen in space.
        private void OnDisable()
        {
            tracerTimer = 0f;
            if (tracer != null)
            {
                tracer.enabled = false;
            }
            if (glowTracer != null)
            {
                glowTracer.enabled = false;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            lifetime -= dt;
            if (lifetime <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            if (cooldownTimer > 0f)
            {
                cooldownTimer -= dt;
            }
            if (tracerTimer > 0f)
            {
                tracerTimer -= dt;
                if (tracerStyle.BurstCount > 0
                    && tracerHold > 0f && tracerTimer > 0f
                    && tracer != null)
                {
                    WeaponShotStyles.Apply(tracer, glowTracer,
                        tracerFrom, tracerTo, tracerStyle,
                        1f - tracerTimer / tracerHold);
                }
                if (tracerMaterial != null)
                {
                    Color c = tracerMaterial.GetColor("_BaseColor");
                    c.a = Mathf.Clamp01(tracerTimer / TracerLifetime);
                    tracerMaterial.SetColor("_BaseColor", c);
                }
                if (tracerTimer <= 0f && tracer != null)
                {
                    tracer.enabled = false;
                    if (glowTracer != null) glowTracer.enabled = false;
                }
            }
            if (def == null)
            {
                return;
            }
            // Same gate as the turrets: no firing from inside the
            // hangar or during a dialogue.
            bool garageOpen = GarageUI.Instance != null && GarageUI.Instance.IsOpen;
            if (garageOpen || DialogueUI.IsDialogueOpen)
            {
                return;
            }
            if (cooldownTimer > 0f)
            {
                return;
            }
            Transform target = AcquireTarget();
            if (target != null)
            {
                Fire(target);
            }
        }

        /// <summary>Nearest live hostile in range (hostile/police
        /// NPCs and ground raiders — the turret scan, same rules).</summary>
        private Transform AcquireTarget()
        {
            Transform best = null;
            float bestDist = float.MaxValue;
            float range = def.Range > 0f ? def.Range : 1900f;
            List<NpcAI> npcs = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                NpcAI npc = npcs[i];
                if (npc == null || npc.CurrentState == NpcState.Dead)
                {
                    continue;
                }
                if (!npc.IsHostile && !npc.IsPolice)
                {
                    continue;
                }
                VehicleHealth health = npc.GetComponent<VehicleHealth>();
                if (health != null && health.Destroyed)
                {
                    continue;
                }
                float dist = Vector3.Distance(transform.position, npc.transform.position);
                if (dist > range || dist >= bestDist)
                {
                    continue;
                }
                best = npc.transform;
                bestDist = dist;
            }
            RaiderSpawner raiderSpawner = RaiderSpawner.Instance;
            if (raiderSpawner != null)
            {
                List<RaiderAI> raiders = raiderSpawner.GetLiveRaiders();
                for (int i = 0; i < raiders.Count; i++)
                {
                    RaiderAI raider = raiders[i];
                    if (raider == null || raider.CurrentState == RaiderState.Dead)
                    {
                        continue;
                    }
                    VehicleHealth health = raider.GetComponent<VehicleHealth>();
                    if (health != null && health.Destroyed)
                    {
                        continue;
                    }
                    float dist = Vector3.Distance(transform.position, raider.transform.position);
                    if (dist > range || dist >= bestDist)
                    {
                        continue;
                    }
                    best = raider.transform;
                    bestDist = dist;
                }
            }
            return best;
        }

        private void Fire(Transform target)
        {
            cooldownTimer = def.FireRate > 0f ? 1f / def.FireRate : 1f;
            VehicleHealth victim = target.GetComponent<VehicleHealth>();
            if (victim == null)
            {
                return;
            }
            // Face the target, then hit it directly (the turret's
            // own pattern: ApplyDamage + a tracer to the aim point).
            Vector3 aimPoint = target.position + Vector3.up * 1.2f;
            Vector3 toTarget = aimPoint - transform.position;
            if (toTarget.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
            }
            victim.ApplyDamageFromPlayer(def.Damage);
            Vector3 muzzlePos = barrelTip != null ? barrelTip.position : transform.position;
            if (tracer != null)
            {
                // Build #461: the sentry weapon's own shot
                // graphic, not the old solid amber line.
                ShotStyle style = WeaponShotStyles.For(def);
                if (tracerMaterial != null)
                {
                    tracerMaterial.SetColor("_BaseColor", style.Core);
                }
                if (glowMaterial != null)
                {
                    glowMaterial.SetColor("_BaseColor", style.Glow);
                }
                // Build #462: sentry bursts like a turret gun.
                tracerFrom = muzzlePos;
                tracerTo = aimPoint;
                tracerStyle = style;
                tracerHold = style.BurstCount > 0
                    ? Mathf.Max(TracerLifetime, style.TravelSec)
                    : TracerLifetime;
                WeaponShotStyles.Apply(tracer, glowTracer,
                    muzzlePos, aimPoint, style, 0f);
                tracerTimer = tracerHold;
            }
            AudioManager.PlayTurretFire(def, 0.15f, true);
        }
    }
}
