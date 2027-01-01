using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Groundfire
{
    /// <summary>
    /// Secondary-weapon projectile (2026-11-29, Jesse: secondary weapon
    /// against NPCs). Spawned by VehicleMissileSystem. Flies in 3D
    /// (ground and air targets, player driving or flying), steers toward
    /// the locked NPC with a limited turn rate, and detonates on a
    /// proximity fuse. Damage is applied through
    /// VehicleHealth.ApplyDamage, so the NPC rules see it exactly like
    /// a gun hit: a missile on a NEUTRAL NPC counts as 1 of the 3
    /// provoking hits (floored at 1 HP for hits 1–2, hostile on the
    /// 3rd), and on a HOSTILE NPC it deals full damage. The missile
    /// has NO collider and never raycasts — a plain homing missile
    /// only ever damages its locked target, so it cannot hit the
    /// player, other NPCs, or anything behind the target.
    /// Visuals are built in code (cylinder body + nose + rear flame +
    /// TrailRenderer smoke), URP Unlit/flat materials via
    /// RaiderAI.FindEffectShader — no new assets.
    /// (2026-12-05, build #127): behaviour modes, exactly as GoF2
    /// does them — Homing (guided missiles), DumbFire (rockets,
    /// EMP grenades, AMR nukes, Ion Lambdas, Fireworks, Berger SGs:
    /// straight flight, no lock, detonates on proximity to ANY npc),
    /// Mine (dropped behind the ship, persists, detonates on
    /// proximity) — plus area damage: a weapon with a GoF2 blast
    /// radius (WeaponDef.BlastRadius, items_42 fid 14 / 2) damages
    /// every live NPC in the radius, not just the locked target.
    /// The player's own ship is never damaged by their own blast
    /// (GoF2: mines "do not cause any damage to your ship").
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

        // 2026-12-05 (Jesse, build #127): mine behaviour — a mine
        // sits where it was dropped, arms after MineArmDelay, then
        // detonates when any NPC comes within MineTriggerRadius (a
        // Groundfire-scale choice: NPCs close to 20 m to fire, so
        // the mine must trigger just outside their firing range;
        // the BLAST radius itself is the GoF2 magnitude, see
        // WeaponDef.BlastRadius).
        public const float MineArmDelay = 1f;
        public const float MineTriggerRadius = 30f;

        private SecondaryBehaviour behaviour = SecondaryBehaviour.Homing;
        private bool empIon; // build #415: EMP/Ion secondary
        private bool ionLambda; // build #416: gas-mining Lambda
        // Build #416 (Jesse): Liberator user-guided missile +
        // remote detonation (Liberator and Ion Lambda share
        // the DETONATE button; neither auto-detonates).
        private bool liberator;
        private Vector3 guidedUp = Vector3.up;
        private static Missile remoteActive;
        private static Missile guidedActive;

        /// <summary>True while a Liberator is being flown by
        /// the user (camera + stick on the missile, ship
        /// defensive).</summary>
        public static bool GuidingLiberator
        {
            get { return guidedActive != null && !guidedActive.exploded; }
        }

        /// <summary>The Liberator the camera should follow,
        /// or null.</summary>
        public static Missile GuidedMissile
        {
            get { return GuidingLiberator ? guidedActive : null; }
        }

        /// <summary>True while a remote-detonatable missile
        /// (Liberator or Ion Lambda) is in flight — the
        /// DETONATE button shows.</summary>
        public static bool RemoteDetonateAvailable
        {
            get { return remoteActive != null && !remoteActive.exploded; }
        }

        /// <summary>DETONATE button: blow the remote missile
        /// now (Liberator blast, or Lambda ionization in
        /// the gas).</summary>
        public static void DetonateRemote()
        {
            if (RemoteDetonateAvailable)
            {
                remoteActive.Detonate();
            }
        }

        /// <summary>Flight direction (camera follow).</summary>
        public Vector3 FlightDirection
        {
            get { return direction; }
        }

        /// <summary>Missile up (camera follow roll).</summary>
        public Vector3 FlightUp
        {
            get { return guidedUp; }
        }
        private float blastRadius;
        private float armTimer;
        private float explosionMaxScale = 4f;

        private NpcAI target;
        // 2026-12-09 (build #308): a GameObject target — a Kaamo
        // pirate outpost, which has no NpcAI. Only one of target /
        // targetTransform is ever set; targetHealth is the
        // target's VehicleHealth either way.
        private Transform targetTransform;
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
        // Build #461 (Jesse): this secondary's own firing
        // graphic — body/nose/flame/trail/fins/explosion
        // colours and proportions from its ShotStyle
        // signature. Default = the old shared look.
        private ShotStyle shotStyle = WeaponShotStyles.Enemy;
        private bool hasShotStyle;
        private bool exploded;
        private float explosionTimer;
        // Build #462 (Jesse): Shock Blast original GoF2
        // effect -- an expanding shockwave shell + rings
        // centred on the ship, not a generic opaque sphere.
        // EMP/Ion detonations get smaller electric rings.
        // Durations/radii/tints Jewel's calls (visual only;
        // damage instant and unchanged).
        private LineRenderer[] shockRings;
        private Material[] shockRingMats;
        private float explosionDurationCurrent = ExplosionDuration;
        private bool shockwave;

        /// <summary>
        /// Arms the missile: target to chase, damage to deal on a
        /// proximity detonation, and the GoF2 flight values for the
        /// fitted secondary (speed in m/s, lifetime in s — the
        /// VehicleMissileSystem passes them; the Edo defaults apply
        /// when omitted). Call right after creating the GameObject;
        /// the missile takes its launch direction from its own
        /// transform (set by the caller before Launch).
        /// behaviour: Homing steers onto the target; DumbFire flies
        /// straight (a null target) and detonates on proximity to
        /// ANY npc. blastRadius: GoF2 blast radius in metres (0 =
        /// single-target — only the locked target takes damage).</summary>
        public void Launch(NpcAI lockedTarget, float damageAmount,
            float speedValue = DefaultSpeed, float lifetimeValue = DefaultLifetime,
            SecondaryBehaviour behaviourValue = SecondaryBehaviour.Homing,
            float blastRadiusValue = 0f, bool empIonValue = false,
            bool ionLambdaValue = false, bool liberatorValue = false,
            ShotStyle? styleValue = null)
        {
            if (styleValue.HasValue)
            {
                shotStyle = styleValue.Value;
                hasShotStyle = true;
            }
            empIon = empIonValue;
            ionLambda = ionLambdaValue;
            liberator = liberatorValue;
            if (liberator || ionLambda)
            {
                remoteActive = this;
            }
            if (liberator)
            {
                guidedActive = this;
                guidedUp = transform.up;
            }
            target = lockedTarget;
            targetTransform = null;
            targetHealth = lockedTarget != null
                ? lockedTarget.GetComponent<VehicleHealth>()
                : null;
            damage = Mathf.Max(0f, damageAmount);
            speed = speedValue > 0f ? speedValue : DefaultSpeed;
            lifetime = lifetimeValue > 0f ? lifetimeValue : DefaultLifetime;
            behaviour = behaviourValue;
            blastRadius = Mathf.Max(0f, blastRadiusValue);
            direction = transform.forward;
            BuildVisuals();
        }

        /// <summary>
        /// 2026-12-09 (build #308): GameObject-target launch — a
        /// Kaamo pirate outpost, which has a VehicleHealth but no
        /// NpcAI. The missile steers onto the object's centre and
        /// damages its VehicleHealth on detonation, exactly like
        /// the NpcAI launch above. The outpost's health bar, death
        /// explosion and destroyed flag all come from that same
        /// VehicleHealth.</summary>
        public void Launch(GameObject targetObject, float damageAmount,
            float speedValue = DefaultSpeed, float lifetimeValue = DefaultLifetime,
            SecondaryBehaviour behaviourValue = SecondaryBehaviour.Homing,
            float blastRadiusValue = 0f, bool empIonValue = false,
            bool ionLambdaValue = false, bool liberatorValue = false,
            ShotStyle? styleValue = null)
        {
            if (styleValue.HasValue)
            {
                shotStyle = styleValue.Value;
                hasShotStyle = true;
            }
            empIon = empIonValue;
            ionLambda = ionLambdaValue;
            liberator = liberatorValue;
            if (liberator || ionLambda)
            {
                remoteActive = this;
            }
            if (liberator)
            {
                guidedActive = this;
                guidedUp = transform.up;
            }
            target = null;
            targetTransform = targetObject != null ? targetObject.transform : null;
            targetHealth = targetObject != null
                ? targetObject.GetComponent<VehicleHealth>()
                : null;
            damage = Mathf.Max(0f, damageAmount);
            speed = speedValue > 0f ? speedValue : DefaultSpeed;
            lifetime = lifetimeValue > 0f ? lifetimeValue : DefaultLifetime;
            behaviour = behaviourValue;
            blastRadius = Mathf.Max(0f, blastRadiusValue);
            direction = transform.forward;
            BuildVisuals();
        }

        /// <summary>
        /// Arms a mine (build #127): deployed behind the ship, it
        /// sits where dropped — no flight, no steering, no trail —
        /// arms after MineArmDelay and detonates when any NPC comes
        /// within MineTriggerRadius, damaging everything in the
        /// GoF2 blast radius. Lifetime is the GoF2 mine lifetime
        /// (40/50/60 s from items_42 fid 12); when it runs out the
        /// mine fizzles with no damage.</summary>
        public void LaunchAsMine(float damageAmount, float lifetimeValue,
            float blastRadiusValue, bool empIonValue = false,
            ShotStyle? styleValue = null)
        {
            if (styleValue.HasValue)
            {
                shotStyle = styleValue.Value;
                hasShotStyle = true;
            }
            empIon = empIonValue;
            target = null;
            targetTransform = null;
            targetHealth = null;
            damage = Mathf.Max(0f, damageAmount);
            speed = 0f;
            lifetime = lifetimeValue > 0f ? lifetimeValue : 40f;
            behaviour = SecondaryBehaviour.Mine;
            blastRadius = Mathf.Max(0f, blastRadiusValue);
            armTimer = MineArmDelay;
            direction = transform.forward;
            BuildMineVisuals();
        }

        private void BuildVisuals()
        {
            visuals = new GameObject("Visuals");
            visuals.transform.SetParent(transform, false);
            visuals.transform.localPosition = Vector3.zero;
            visuals.transform.localRotation = Quaternion.identity;

            Shader shader = RaiderAI.FindEffectShader();

            // Build #416 (Jesse): the Liberator flies its
            // ACTUAL Galaxy on Fire 2 mesh + texture
            // (Resources/Liberator, v_guided_missile from the
            // FHD OBB, credited in CreditsUI). Primitive body
            // below is only the fallback if the asset is
            // missing. Flame + trail are shared.
            bool liberatorMesh = liberator
                && BuildLiberatorMesh(shader);
            if (!liberatorMesh)
            {

            // Body: cylinder along Z (primitive axis is Y, so rotate
            // 90 deg about X), 0.18 m dia x 1.1 m long, dark grey.
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body";
            body.transform.SetParent(visuals.transform, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            float bodyLen = hasShotStyle
                ? 0.85f + (Mathf.Abs(shotStyle.Seed) % 50) / 100f
                : 1.1f;
            float bodyDia = hasShotStyle
                ? 0.14f + (Mathf.Abs(shotStyle.Seed >> 6) % 12) / 100f
                : 0.18f;
            body.transform.localScale =
                new Vector3(bodyDia, bodyLen, bodyDia);
            DestroyCollider(body);
            SetPartMaterial(body, shader, hasShotStyle
                ? Color.Lerp(new Color(0.25f, 0.25f, 0.28f),
                    shotStyle.Glow, 0.35f)
                : new Color(0.25f, 0.25f, 0.28f));
            if (hasShotStyle)
            {
                // Unique fins (3-6) + warhead bands for this
                // secondary (build #461).
                int fins = 3 + Mathf.Abs(shotStyle.Seed >> 11) % 4;
                for (int i = 0; i < fins; i++)
                {
                    float a = i * 6.2832f / fins + shotStyle.Phase;
                    GameObject fin = GameObject.CreatePrimitive(
                        PrimitiveType.Cube);
                    fin.name = "Fin" + i;
                    fin.transform.SetParent(visuals.transform, false);
                    fin.transform.localPosition = new Vector3(
                        Mathf.Cos(a) * bodyDia * 0.9f,
                        Mathf.Sin(a) * bodyDia * 0.9f, -bodyLen * 0.72f);
                    fin.transform.localRotation =
                        Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    fin.transform.localScale =
                        new Vector3(bodyDia * 1.5f, 0.03f, bodyLen * 0.42f);
                    DestroyCollider(fin);
                    SetPartMaterial(fin, shader, shotStyle.Glow);
                }
                int bands = 1 + Mathf.Abs(shotStyle.Seed >> 17) % 3;
                for (int i = 0; i < bands; i++)
                {
                    GameObject band = GameObject.CreatePrimitive(
                        PrimitiveType.Cylinder);
                    band.name = "Band" + i;
                    band.transform.SetParent(visuals.transform, false);
                    band.transform.localPosition = new Vector3(0f, 0f,
                        -bodyLen * 0.3f + i * bodyLen * 0.45f);
                    band.transform.localRotation =
                        Quaternion.Euler(90f, 0f, 0f);
                    band.transform.localScale = new Vector3(
                        bodyDia * 1.12f, 0.05f, bodyDia * 1.12f);
                    DestroyCollider(band);
                    SetPartMaterial(band, shader, shotStyle.Core);
                }
            }

            // Nose: squashed sphere at the front, dark red.
            GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            nose.name = "Nose";
            nose.transform.SetParent(visuals.transform, false);
            nose.transform.localPosition = new Vector3(0f, 0f, 0.7f);
            nose.transform.localScale = new Vector3(0.18f, 0.18f, 0.5f);
            DestroyCollider(nose);
            SetPartMaterial(nose, shader, hasShotStyle
                ? shotStyle.Core : new Color(0.8f, 0.1f, 0.1f));
            }

            // Rear flame: orange sphere at the tail.
            GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "Flame";
            flame.transform.SetParent(visuals.transform, false);
            flame.transform.localPosition = new Vector3(0f, 0f,
                liberator ? -1.85f : -0.7f);
            float flameScale = hasShotStyle
                ? Mathf.Max(0.4f, shotStyle.Flash) : 1f;
            flame.transform.localScale = liberator
                ? new Vector3(0.55f, 0.55f, 0.9f) * flameScale
                : new Vector3(0.22f, 0.22f, 0.4f) * flameScale;
            DestroyCollider(flame);
            SetPartMaterial(flame, shader, hasShotStyle
                ? shotStyle.Glow : new Color(1f, 0.55f, 0.1f));

            // Smoke trail: fades out 0.7 s after the missile passes.
            trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = hasShotStyle
                ? 0.35f + shotStyle.Taper * 0.55f : 0.7f;
            trail.startWidth = hasShotStyle
                ? 0.16f + shotStyle.GlowWidth * 0.55f : 0.35f;
            trail.endWidth = hasShotStyle
                ? 0.02f + shotStyle.Width * 0.25f : 0.05f;
            trail.emitting = true;
            if (shader != null)
            {
                Material trailMaterial = new Material(shader);
                RaiderAI.SetFlatColor(trailMaterial, hasShotStyle
                    ? Color.Lerp(new Color(0.7f, 0.7f, 0.7f),
                        shotStyle.Glow, 0.65f)
                    : new Color(0.7f, 0.7f, 0.7f));
                trail.material = trailMaterial;
            }

            // Explosion flash: hidden until detonation, then grows
            // and is destroyed with the missile.
            BuildExplosionSphere();
        }

        /// <summary>Build #416: actual GoF2 Liberator mesh
        /// (Resources/Liberator/Liberator.obj, 3.5 m, nose
        /// +Z) with its diffuse texture. False = asset
        /// missing, caller falls back to primitives.</summary>
        private bool BuildLiberatorMesh(Shader shader)
        {
            Mesh mesh = Resources.Load<Mesh>("Liberator/Liberator");
            if (mesh == null)
            {
                return false;
            }
            GameObject body = new GameObject("LiberatorMesh");
            body.transform.SetParent(visuals.transform, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = body.AddComponent<MeshRenderer>();
            if (shader != null)
            {
                Material material = new Material(shader);
                Texture2D tex = Resources.Load<Texture2D>(
                    "Liberator/diffuse");
                if (tex != null)
                {
                    material.mainTexture = tex;
                }
                renderer.material = material;
            }
            return true;
        }

        /// <summary>
        /// Mine visuals (build #127): a dark spiked sphere with a
        /// blinking red light — no body, no flame, no smoke trail:
        /// a mine sits where it was dropped, it does not fly.
        /// The explosion flash is the same sphere as a missile's
        /// (built below), grown to the blast scale on detonation.</summary>
        private void BuildMineVisuals()
        {
            visuals = new GameObject("Visuals");
            visuals.transform.SetParent(transform, false);
            visuals.transform.localPosition = Vector3.zero;
            visuals.transform.localRotation = Quaternion.identity;

            Shader shader = RaiderAI.FindEffectShader();

            // Body: dark sphere, 0.5 m across.
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Body";
            body.transform.SetParent(visuals.transform, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
            DestroyCollider(body);
            SetPartMaterial(body, shader, hasShotStyle
                ? Color.Lerp(new Color(0.15f, 0.15f, 0.17f),
                    shotStyle.Glow, 0.4f)
                : new Color(0.15f, 0.15f, 0.17f));
            if (hasShotStyle)
            {
                // Unique mine spikes (6-13) in its own colour.
                int spikes = 6 + Mathf.Abs(shotStyle.Seed >> 9) % 8;
                for (int i = 0; i < spikes; i++)
                {
                    float a = i * 6.2832f / spikes + shotStyle.Phase;
                    float b = (i % 3 - 1) * 0.7f;
                    GameObject spike = GameObject.CreatePrimitive(
                        PrimitiveType.Cube);
                    spike.name = "Spike" + i;
                    spike.transform.SetParent(visuals.transform, false);
                    Vector3 dirv = new Vector3(
                        Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b),
                        Mathf.Sin(a) * Mathf.Cos(b));
                    spike.transform.localPosition = dirv * 0.30f;
                    spike.transform.localRotation =
                        Quaternion.LookRotation(dirv);
                    spike.transform.localScale =
                        new Vector3(0.05f, 0.05f, 0.34f);
                    DestroyCollider(spike);
                    SetPartMaterial(spike, shader, shotStyle.Core);
                }
            }

            // Warning light: small red sphere on top.
            GameObject light = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            light.name = "Light";
            light.transform.SetParent(visuals.transform, false);
            light.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            light.transform.localScale = new Vector3(0.14f, 0.14f, 0.14f);
            DestroyCollider(light);
            SetPartMaterial(light, shader, hasShotStyle
                ? shotStyle.Glow : new Color(1f, 0.1f, 0.1f));

            // Explosion flash: hidden until detonation, then grows
            // and is destroyed with the mine.
            BuildExplosionSphere();
        }

        /// <summary>
        /// The shared explosion flash (build #127): a sphere that
        /// sits hidden until detonation, then grows to the blast
        /// scale and is destroyed with the projectile. Used by
        /// missiles, mines and the Shock Blast.</summary>
        private void BuildExplosionSphere()
        {
            Shader shader = RaiderAI.FindEffectShader();
            explosionSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            explosionSphere.name = "Explosion";
            explosionSphere.transform.SetParent(transform, false);
            explosionSphere.transform.localPosition = Vector3.zero;
            explosionSphere.transform.localScale = Vector3.one * 0.5f;
            DestroyCollider(explosionSphere);
            if (shader != null)
            {
                explosionMaterial = new Material(shader);
                // Build #462: translucent additive shell that
                // fades as it expands, not a solid ball.
                explosionMaterial.SetFloat("_Surface", 1f);
                explosionMaterial.SetFloat("_Blend", 2f);
                explosionMaterial.SetInt("_SrcBlend",
                    (int)BlendMode.One);
                explosionMaterial.SetInt("_DstBlend",
                    (int)BlendMode.One);
                explosionMaterial.SetInt("_ZWrite", 0);
                explosionMaterial.EnableKeyword(
                    "_SURFACE_TYPE_TRANSPARENT");
                explosionMaterial.renderQueue =
                    (int)RenderQueue.Transparent;
                RaiderAI.SetFlatColor(explosionMaterial, hasShotStyle
                    ? shotStyle.Glow : new Color(1f, 0.55f, 0.1f));
                explosionSphere.GetComponent<Renderer>().material = explosionMaterial;
            }
            explosionSphere.SetActive(false);
        }

        /// <summary>
        /// Shock Blast (build #127): no projectile — the shockwave
        /// detonates in place, centred on the ship. This object IS
        /// the flash: it is created already detonating, damages
        /// everything in the GoF2 blast radius at once, grows the
        /// flash to the blast scale, and destroys itself after the
        /// 0.4 s flash. The knockback GoF2 applies (ships flung
        /// 3–4 km) is NOT done — Groundfire has no knockback
        /// system; the damage is the part that lands.</summary>
        public void LaunchShockBlast(float damageAmount, float blastRadiusValue,
            ShotStyle? styleValue = null)
        {
            if (styleValue.HasValue)
            {
                shotStyle = styleValue.Value;
                hasShotStyle = true;
            }
            damage = Mathf.Max(0f, damageAmount);
            blastRadius = Mathf.Max(0f, blastRadiusValue);
            behaviour = SecondaryBehaviour.ShockBlast;
            // Build #462: shockwave visual expands well past
            // the ship over 0.9 s (Jewel's call); the GoF2
            // blast damage radius itself is unchanged.
            explosionMaxScale = 90f;
            explosionDurationCurrent = 0.9f;
            shockwave = true;
            exploded = true;
            explosionTimer = explosionDurationCurrent;
            BuildExplosionSphere();
            BuildShockRings();
            if (explosionSphere != null)
            {
                explosionSphere.SetActive(true);
            }
            DamageAllInRadius(blastRadius);
            if (ionLambda)
            {
                EquipmentSystems.IonLambdaDetonatedAt(
                    transform.position);
            }
            AudioManager.PlayExplosion();
        }

        /// <summary>Build #462: three orthogonal expanding
        /// rings (the shockwave front) in this weapon's own
        /// signature colour. Shock Blast rings reach the
        /// full shell radius; EMP/Ion rings stay small.</summary>
        private void BuildShockRings()
        {
            Shader shader = RaiderAI.FindEffectShader();
            if (shader == null)
            {
                return;
            }
            shockRings = new LineRenderer[3];
            shockRingMats = new Material[3];
            Color ringColor = hasShotStyle ? shotStyle.Glow
                : new Color(0.35f, 0.85f, 1f);
            for (int r = 0; r < 3; r++)
            {
                GameObject ringObj = new GameObject(
                    "ShockRing" + r);
                ringObj.transform.SetParent(transform, false);
                LineRenderer lr =
                    ringObj.AddComponent<LineRenderer>();
                lr.positionCount = 49;
                lr.useWorldSpace = false;
                lr.loop = true;
                lr.numCapVertices = 2;
                Material mat = new Material(shader);
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 2f);
                mat.SetInt("_SrcBlend", (int)BlendMode.One);
                mat.SetInt("_DstBlend", (int)BlendMode.One);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap",
                        WeaponShotStyles.SoftTexture());
                }
                RaiderAI.SetFlatColor(mat, ringColor);
                lr.material = mat;
                shockRings[r] = lr;
                shockRingMats[r] = mat;
            }
            UpdateShockRings(0f);
        }

        private void UpdateShockRings(float frac)
        {
            if (shockRings == null)
            {
                return;
            }
            for (int r = 0; r < shockRings.Length; r++)
            {
                if (shockRings[r] == null)
                {
                    continue;
                }
                // Staggered fronts, ease-out expansion.
                float f = Mathf.Clamp01(frac * 1.25f - r * 0.12f);
                float radius = Mathf.Max(0.01f,
                    explosionMaxScale * 0.5f
                    * (1f - (1f - f) * (1f - f)));
                float width = (shockwave ? 1.6f : 0.5f)
                    * (1f - f * 0.7f);
                shockRings[r].widthMultiplier = width;
                for (int i = 0; i < 49; i++)
                {
                    float a = i / 48f * Mathf.PI * 2f;
                    float c = Mathf.Cos(a) * radius;
                    float s = Mathf.Sin(a) * radius;
                    Vector3 p = r == 0 ? new Vector3(c, s, 0f)
                        : r == 1 ? new Vector3(c, 0f, s)
                        : new Vector3(0f, c, s);
                    shockRings[r].SetPosition(i, p);
                }
                if (shockRingMats[r] != null)
                {
                    Color col = shockRingMats[r]
                        .GetColor("_BaseColor");
                    col.a = (1f - frac) * 0.95f;
                    shockRingMats[r].SetColor("_BaseColor", col);
                }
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

        private bool HasLiveTarget
        {
            get
            {
                if (targetHealth == null || targetHealth.Destroyed)
                {
                    return false;
                }
                if (target != null)
                {
                    return target.CurrentState != NpcState.Dead;
                }
                // 2026-12-09 (build #308): GameObject target (a
                // Kaamo pirate outpost) — alive while its
                // transform and health both exist.
                return targetTransform != null;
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
            // NPC: vehicle root sits at ground level; aim at the
            // body centre so ground and air targets are both
            // hittable. Outpost (GameObject target): aim at its
            // centre — it is a 25 m structure, so the centre is
            // the middle of the hull.
            if (target != null)
            {
                return target.transform.position + Vector3.up * 1.2f;
            }
            if (targetTransform != null)
            {
                return targetTransform.position;
            }
            return transform.position + transform.forward;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (exploded)
            {
                explosionTimer -= dt;
                float frac = 1f - Mathf.Clamp01(explosionTimer
                    / explosionDurationCurrent);
                if (explosionSphere != null)
                {
                    // Blast weapons grow to their blast scale
                    // (capped at 60 m on screen; Shock Blast
                    // shell 90 m, build #462); a plain missile
                    // keeps the old 0.5 -> 4 m flash. The shell
                    // fades out as it expands.
                    float ease = 1f - (1f - frac) * (1f - frac);
                    explosionSphere.transform.localScale =
                        Vector3.one * explosionMaxScale
                        * (0.125f + ease * 0.875f);
                    if (explosionMaterial != null
                        && explosionMaterial.HasProperty(
                            "_BaseColor"))
                    {
                        Color col = explosionMaterial
                            .GetColor("_BaseColor");
                        col.a = (1f - frac)
                            * (shockwave ? 0.45f : 0.85f);
                        explosionMaterial.SetColor(
                            "_BaseColor", col);
                    }
                }
                UpdateShockRings(frac);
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
                // Build #416: a Liberator/Lambda fizzle clears
                // the remote/guided state — camera and control
                // return to the ship.
                ClearRemoteState();
                Destroy(gameObject);
                return;
            }

            // Build #416 (Jesse): Liberator — the user flies
            // it. Stick steer = yaw, stick throttle = pitch
            // (up = climb), GoF2-style; no homing, no
            // proximity fuse, never auto-detonates — the
            // DETONATE button (or fuel-out fizzle) ends it.
            // Turn rates are Jewel's calls (GoF2 publishes
            // none): 100 deg/s yaw, 80 deg/s pitch at full
            // stick, so it can be flown onto a target.
            if (liberator)
            {
                float yaw = InputProvider.Steer * 100f * dt;
                float pitch = -InputProvider.Throttle * 80f * dt;
                Vector3 right = Vector3.Cross(guidedUp, direction)
                    .normalized;
                Quaternion turn = Quaternion.AngleAxis(yaw, guidedUp)
                    * Quaternion.AngleAxis(pitch, right);
                direction = (turn * direction).normalized;
                guidedUp = (turn * guidedUp).normalized;
                guidedUp = Vector3.Cross(direction,
                    Vector3.Cross(guidedUp, direction)).normalized;
                transform.rotation = Quaternion.LookRotation(
                    direction, guidedUp);
                transform.position += direction * speed * dt;
                return;
            }

            // 2026-12-05 (Jesse, build #127): a mine sits where it
            // was dropped — no flight, no steering. It arms after
            // MineArmDelay, then detonates when any NPC comes
            // within MineTriggerRadius.
            if (behaviour == SecondaryBehaviour.Mine)
            {
                if (armTimer > 0f)
                {
                    armTimer -= dt;
                    return;
                }
                if (AnyNpcWithin(MineTriggerRadius))
                {
                    Detonate();
                    return;
                }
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

            // 2026-12-05 (Jesse, build #127): a dumb-fire rocket
            // has no locked target to fuse on — it detonates when
            // ANY npc comes within fuse distance of its path
            // (same one-frame-of-travel rule as the homing fuse).
            // Build #416 (Jesse): Ion Lambdas never
            // auto-detonate — not on NPC proximity either;
            // the DETONATE button in the gas is the only
            // trigger. Other dumb-fire rockets unchanged.
            if (behaviour == SecondaryBehaviour.DumbFire
                && !ionLambda
                && AnyNpcWithin(fuse + speed * dt))
            {
                Detonate();
                return;
            }

            // Build #416 (Jesse, revised): Ion Lambdas do
            // NOT auto-detonate in the gas any more — the
            // user presses DETONATE while it is inside the
            // cloud (same button as the Liberator), and
            // Detonate() ionizes the gas for the PE turret.

            transform.position += direction * speed * dt;
        }

        /// <summary>True when any live NPC (NpcSpawner's NPCs or a
        /// ground raider) sits within radius metres of this
        /// projectile — the mine trigger and the dumb-fire fuse.
        /// Same two populations as the turret scan. Build #496
        /// (Jesse): a catchable fish within radius also counts,
        /// so a dumb-fire rocket / mine can be set off by a
        /// fish (EMP/Ion secondaries excepted — they do not
        /// harm fish, so a fish never triggers one).</summary>
        private bool AnyNpcWithin(float radius)
        {
            if (!empIon && OceanFishing.AnyFishWithin(
                    transform.position, radius))
            {
                return true;
            }
            Vector3 centre = transform.position;
            float radiusSq = radius * radius;
            List<NpcAI> npcs = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                NpcAI npc = npcs[i];
                if (npc == null || npc.CurrentState == NpcState.Dead)
                {
                    continue;
                }
                VehicleHealth health = npc.GetComponent<VehicleHealth>();
                if (health != null && health.Destroyed)
                {
                    continue;
                }
                if ((npc.transform.position - centre).sqrMagnitude <= radiusSq)
                {
                    return true;
                }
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
                    if ((raider.transform.position - centre).sqrMagnitude <= radiusSq)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>Area damage (build #127): every live NPC in the
        /// blast radius takes the weapon's damage through
        /// ApplyDamage — the same hit-counter / hostile-turn /
        /// police rules as a gun hit. The player's own ship is
        /// never in either list, so their own blast cannot hurt
        /// them (GoF2: mines "do not cause any damage to your
        /// ship").</summary>
        private void DamageAllInRadius(float radius)
        {
            Vector3 centre = transform.position;
            float radiusSq = radius * radius;
            List<NpcAI> npcs = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                NpcAI npc = npcs[i];
                if (npc == null || npc.CurrentState == NpcState.Dead)
                {
                    continue;
                }
                VehicleHealth health = npc.GetComponent<VehicleHealth>();
                if (health == null || health.Destroyed)
                {
                    continue;
                }
                if ((npc.transform.position - centre).sqrMagnitude > radiusSq)
                {
                    continue;
                }
                ApplyHit(health);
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
                    if (health == null || health.Destroyed)
                    {
                        continue;
                    }
                    if ((raider.transform.position - centre).sqrMagnitude > radiusSq)
                    {
                        continue;
                    }
                    ApplyHit(health);
                }
            }
            // Build #496 (Jesse, v488 piece 2): a blast that
            // catches catchable fish damages / kills them too
            // (pieces drop, tractor-beamed in) — shock blast,
            // mine, dumb-fire and guided blasts all funnel
            // through here. EMP/Ion blasts do not harm fish.
            if (!empIon)
            {
                OceanFishing.ApplyBlastDamage(centre, radius,
                    damage);
            }
            // 2026-12-09 (build #308): a blast that catches a
            // live Kaamo pirate outpost damages it too — a mine,
            // shock blast or blast missile detonating next to an
            // outpost is a hit on it, same as on an NPC.
            List<KaamoPirateOutpost> outposts = KaamoPirateOutposts.LiveOutposts;
            if (outposts != null)
            {
                for (int i = 0; i < outposts.Count; i++)
                {
                    KaamoPirateOutpost outpost = outposts[i];
                    if (outpost == null)
                    {
                        continue;
                    }
                    VehicleHealth health = outpost.GetComponent<VehicleHealth>();
                    if (health == null || health.Destroyed)
                    {
                        continue;
                    }
                    if ((outpost.transform.position - centre).sqrMagnitude > radiusSq)
                    {
                        continue;
                    }
                    ApplyHit(health);
                }
            }
        }

        /// <summary>Build #415: EMP/Ion secondaries disable
        /// every vehicle they hit for 30 s with sparks; damage
        /// drains shield/armour pools only.</summary>
        private void ApplyHit(VehicleHealth health)
        {
            if (health == null)
            {
                return;
            }
            if (empIon)
            {
                health.ApplyEmpIonDamage(damage);
                EquipmentSystems.ApplyEmpDisable(health.gameObject);
            }
            else
            {
                health.ApplyDamageFromPlayer(damage);
            }
        }

        private void ClearRemoteState()
        {
            if (remoteActive == this)
            {
                remoteActive = null;
            }
            if (guidedActive == this)
            {
                guidedActive = null;
            }
        }

        private void OnDestroy()
        {
            ClearRemoteState();
        }

        private void Detonate()
        {
            exploded = true;
            // Build #416: detonation ends guidance — camera
            // and control return to the ship.
            ClearRemoteState();
            // Build #462: EMP/Ion detonations ring out
            // electrically (GoF2 EMP effect family); other
            // blasts keep the fading shell.
            shockwave = empIon || ionLambda;
            explosionDurationCurrent = shockwave ? 0.6f
                : ExplosionDuration;
            explosionTimer = explosionDurationCurrent;
            // Blast weapons flash to their blast scale (capped at
            // 60 m on screen); a plain missile keeps the 4 m flash.
            explosionMaxScale = blastRadius > 0f ? Mathf.Min(blastRadius, 60f) : 4f;
            if (shockwave)
            {
                BuildShockRings();
            }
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
            // hit. A blast weapon damages every live NPC in its
            // radius; a plain missile damages only the locked target.
            if (blastRadius > 0f)
            {
                DamageAllInRadius(blastRadius);
                // 2026-12-09 (build #308): a blast weapon's locked
                // target is damaged by DamageAllInRadius only when
                // it is an NPC — a locked outpost is in neither NPC
                // list, so it takes its damage here (once, only
                // when the detonation is inside its blast radius).
                if (target == null && HasLiveTarget
                    && Vector3.Distance(targetTransform.position, transform.position) <= blastRadius)
                {
                    ApplyHit(targetHealth);
                }
            }
            else if (HasLiveTarget)
            {
                ApplyHit(targetHealth);
            }
            // Build #416 (Jesse): an Ion Lambda detonation in
            // a plasma cloud ionizes the gas for PE-turret
            // mining — every detonation path (cloud fuse,
            // NPC proximity) funnels through here.
            if (ionLambda)
            {
                EquipmentSystems.IonLambdaDetonatedAt(
                    transform.position);
            }
            AudioManager.PlayExplosion();
        }
    }
}
