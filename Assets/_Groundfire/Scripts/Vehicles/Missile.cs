using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Homing lock-on missile (2026-11-29, Jesse: secondary weapon
    /// against NPCs). Spawned by VehicleMissileSystem at the locked
    /// target. Flies in 3D (ground and air targets, player driving or
    /// flying), steers toward the locked NPC with a limited turn rate,
    /// and detonates on a proximity fuse. Damage is applied through
    /// VehicleHealth.ApplyDamage, so the NPC rules see it exactly like
    /// a gun hit: a missile on a NEUTRAL NPC counts as 1 of the 3
    /// provoking hits (floored at 1 HP for hits 1–2, hostile on the
    /// 3rd), and on a HOSTILE NPC it deals full damage. The missile
    /// has NO collider and never raycasts — it only ever damages its
    /// locked target, so it cannot hit the player, other NPCs, or
    /// anything behind the target.
    /// Visuals are built in code (cylinder body + nose + rear flame +
    /// TrailRenderer smoke), URP Unlit/flat materials via
    /// RaiderAI.FindEffectShader — no new assets.
    /// </summary>
    public class Missile : MonoBehaviour
    {
        // 2026-11-30 (Jesse): ALL ranges to Galaxy on Fire 2
        // defaults. The missile flies at the fitted secondary's
        // GoF2 speed and lifetime (VehicleMissileSystem passes
        // them in Launch); the defaults below are the Edo stock
        // missile — 2000 km/h (555.6 m/s) and 6 s life — so a bare
        // Launch still flies a GoF2 missile. The 150 deg/s turn
        // rate is unchanged (GoF2 publishes no turn rate): at GoF2
        // speeds the turn radius is wide (~212 m at 555 m/s), so
        // the missile flies big arcs onto its target instead of
        // snapping around. 2026-11-30 (Jesse): it never arcs onto
        // a target BEHIND the player — VehicleMissileSystem launches
        // dumb-fire (null target, straight ahead) when the locked
        // target is behind the vehicle's forward hemisphere, so a
        // homing missile only ever chases a target in front.
        public const float DefaultSpeed = 555.6f;
        public const float DefaultTurnRateDeg = 150f;
        public const float DefaultProximityFuse = 2f;
        public const float DefaultLifetime = 6f;
        private const float ExplosionDuration = 0.4f;

        private NpcAI target;
        private VehicleHealth targetHealth;
        private float damage;
        private float speed = DefaultSpeed;
        private float turnRateRad = DefaultTurnRateDeg * Mathf.Deg2Rad;
        private float fuse = DefaultProximityFuse;
        private float lifetime = DefaultLifetime;
        private Vector3 direction = Vector3.forward;
        private GameObject visuals;
        private TrailRenderer trail;
        private GameObject explosionSphere;
        private Material explosionMaterial;
        private bool exploded;
        private float explosionTimer;

        /// <summary>
        /// Arms the missile: target to chase, damage to deal on a
        /// proximity detonation, and the GoF2 flight values for the
        /// fitted secondary (speed in m/s, lifetime in s — the
        /// VehicleMissileSystem passes them; the Edo defaults apply
        /// when omitted). Call right after creating the GameObject;
        /// the missile takes its launch direction from its own
        /// transform (set by the caller before Launch).
        /// </summary>
        public void Launch(NpcAI lockedTarget, float damageAmount,
            float speedValue = DefaultSpeed, float lifetimeValue = DefaultLifetime)
        {
            target = lockedTarget;
            targetHealth = lockedTarget != null
                ? lockedTarget.GetComponent<VehicleHealth>()
                : null;
            damage = Mathf.Max(0f, damageAmount);
            speed = speedValue > 0f ? speedValue : DefaultSpeed;
            lifetime = lifetimeValue > 0f ? lifetimeValue : DefaultLifetime;
            direction = transform.forward;
            BuildVisuals();
        }

        private void BuildVisuals()
        {
            visuals = new GameObject("Visuals");
            visuals.transform.SetParent(transform, false);
            visuals.transform.localPosition = Vector3.zero;
            visuals.transform.localRotation = Quaternion.identity;

            Shader shader = RaiderAI.FindEffectShader();

            // Body: cylinder along Z (primitive axis is Y, so rotate
            // 90 deg about X), 0.18 m dia x 1.1 m long, dark grey.
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body";
            body.transform.SetParent(visuals.transform, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            body.transform.localScale = new Vector3(0.18f, 1.1f, 0.18f);
            DestroyCollider(body);
            SetPartMaterial(body, shader, new Color(0.25f, 0.25f, 0.28f));

            // Nose: squashed sphere at the front, dark red.
            GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            nose.name = "Nose";
            nose.transform.SetParent(visuals.transform, false);
            nose.transform.localPosition = new Vector3(0f, 0f, 0.7f);
            nose.transform.localScale = new Vector3(0.18f, 0.18f, 0.5f);
            DestroyCollider(nose);
            SetPartMaterial(nose, shader, new Color(0.8f, 0.1f, 0.1f));

            // Rear flame: orange sphere at the tail.
            GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "Flame";
            flame.transform.SetParent(visuals.transform, false);
            flame.transform.localPosition = new Vector3(0f, 0f, -0.7f);
            flame.transform.localScale = new Vector3(0.22f, 0.22f, 0.4f);
            DestroyCollider(flame);
            SetPartMaterial(flame, shader, new Color(1f, 0.55f, 0.1f));

            // Smoke trail: fades out 0.7 s after the missile passes.
            trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.7f;
            trail.startWidth = 0.35f;
            trail.endWidth = 0.05f;
            trail.emitting = true;
            if (shader != null)
            {
                Material trailMaterial = new Material(shader);
                RaiderAI.SetFlatColor(trailMaterial, new Color(0.7f, 0.7f, 0.7f));
                trail.material = trailMaterial;
            }

            // Explosion flash: hidden until detonation, then grows
            // and is destroyed with the missile.
            explosionSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            explosionSphere.name = "Explosion";
            explosionSphere.transform.SetParent(transform, false);
            explosionSphere.transform.localPosition = Vector3.zero;
            explosionSphere.transform.localScale = Vector3.one * 0.5f;
            DestroyCollider(explosionSphere);
            if (shader != null)
            {
                explosionMaterial = new Material(shader);
                RaiderAI.SetFlatColor(explosionMaterial, new Color(1f, 0.55f, 0.1f));
                explosionSphere.GetComponent<Renderer>().material = explosionMaterial;
            }
            explosionSphere.SetActive(false);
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

        private bool HasLiveTarget
        {
            get
            {
                return target != null && targetHealth != null
                    && !targetHealth.Destroyed
                    && target.CurrentState != NpcState.Dead;
            }
        }

        /// <summary>
        /// True while this missile is steering toward a live target
        /// (2026-11-30, Jesse: bubbles like Deep Odyssey — only
        /// homing torpedoes leave bubble trails, so OceanBubbles
        /// needs to know which missiles home). Same condition as
        /// the private HasLiveTarget.
        /// </summary>
        public bool IsHoming
        {
            get { return HasLiveTarget; }
        }

        /// <summary>
        /// Current velocity vector (direction x speed), for the
        /// torpedo bubble trail (Deep: the bubbles trail behind
        /// the torpedo along its velocity).
        /// </summary>
        public Vector3 Velocity
        {
            get { return direction * speed; }
        }

        private Vector3 AimPoint()
        {
            // Vehicle root sits at ground level; aim at the body
            // centre so ground and air targets are both hittable.
            return target.transform.position + Vector3.up * 1.2f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (exploded)
            {
                explosionTimer -= dt;
                float frac = 1f - Mathf.Clamp01(explosionTimer / ExplosionDuration);
                if (explosionSphere != null)
                {
                    explosionSphere.transform.localScale =
                        Vector3.one * (0.5f + frac * 3.5f);
                }
                if (explosionTimer <= 0f)
                {
                    Destroy(gameObject);
                }
                return;
            }

            lifetime -= dt;
            if (lifetime <= 0f)
            {
                // Ran out of fuel with no hit: fizzle, no damage.
                Destroy(gameObject);
                return;
            }

            if (HasLiveTarget)
            {
                Vector3 aim = AimPoint();
                Vector3 desired = aim - transform.position;
                if (desired.sqrMagnitude > 0.001f)
                {
                    direction = Vector3.RotateTowards(direction,
                        desired.normalized, turnRateRad * dt, 0f).normalized;
                    transform.rotation = Quaternion.LookRotation(direction);
                }
                // Proximity fuse: detonate on arrival, before the
                // move step. At GoF2 speeds the missile covers up
                // to ~21 m per frame (1250 m/s), so the fuse check
                // must include one frame of travel or the missile
                // tunnels straight past the target — it detonates
                // when it will reach within fuse distance this
                // frame. Damage is applied to the locked target
                // directly on detonation, so firing a few metres
                // early changes nothing.
                if (Vector3.Distance(transform.position, aim) <= fuse + speed * dt)
                {
                    Detonate();
                    return;
                }
            }

            transform.position += direction * speed * dt;
        }

        private void Detonate()
        {
            exploded = true;
            explosionTimer = ExplosionDuration;
            if (visuals != null)
            {
                visuals.SetActive(false);
            }
            if (trail != null)
            {
                trail.emitting = false;
                trail.Clear();
            }
            if (explosionSphere != null)
            {
                explosionSphere.SetActive(true);
            }
            // Damage goes through ApplyDamage, so the NPC hit counter,
            // the 3-hit hostile turn, the 1 HP floor on provoking hits
            // and the police trigger all see this exactly like a gun
            // hit — only the locked target is ever damaged.
            if (HasLiveTarget)
            {
                targetHealth.ApplyDamage(damage);
            }
            AudioManager.PlayExplosion();
        }
    }
}
