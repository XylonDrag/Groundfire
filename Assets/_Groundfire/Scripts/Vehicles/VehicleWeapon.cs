using UnityEngine;
using UnityEngine.Rendering;

namespace Groundfire
{
    /// <summary>
    /// Mounted hitscan gun (DESIGN.md §2). Aims at the camera-centre
    /// crosshair point, range = the fitted primary's GoF2 range
    /// (1100–5000 m, see WeaponCatalogue) for NPCs; the PLAYER's
    /// range is capped at 500 m (PlayerPrimaryRangeCap, 2026-11-30
    /// Jesse), except LASER primaries at 1500 m
    /// (PlayerLaserRangeCap; WeaponDef.IsLaser). No damage falloff
    /// within range, tracer LineRenderer fading in 0.08 s,
    /// muzzle-flash quad.
    /// Twin guns (2026-11-29, Batmobile only): when VehicleBuilder
    /// sets Muzzle2, each shot ALSO draws a tracer + flash from the
    /// second muzzle — one raycast, one damage application; the second
    /// gun is visual only. Every other vehicle leaves Muzzle2 null.
    /// Fire input comes ONLY from InputProvider.Fire — on Android that is
    /// the touch FIRE button (primary path); mouse/F is editor-only and
    /// lives inside InputProvider, never here. RaiderAI fires through
    /// FireShotAt(targetPoint); both paths share the cooldown from the
    /// weapon fire-rate in VehicleData.
    /// Tracer + flash materials are URP Unlit
    /// ("Universal Render Pipeline/Unlit", transparent surface) — never
    /// a Built-in particle/additive shader (URP retarget, 2026-11-27).
    /// (2026-11-30) AIM ASSIST: with a player-held NPC lock
    /// (TargetLockSystem, LOCK / T), a player shot bends toward the
    /// locked target when it is within 15° of the crosshair AND
    /// inside the gun's range (CurrentRange — 500 m player cap,
    /// 1500 m for laser primaries) —
    /// with GoF2 ranges the lock now genuinely helps the gun
    /// (2026-11-30, Jesse: all ranges to GoF2 defaults). Turrets
    /// ignore the lock (nearest hostile only); missiles fire at it
    /// out to the fitted secondary's range.
    /// </summary>
    public class VehicleWeapon : MonoBehaviour
    {
        // 2026-11-30 (Jesse): ALL ranges to Galaxy on Fire 2
        // defaults — the 3 m gun range is gone. The gun's range is
        // the FITTED primary's GoF2 range (wiki values, 1100–5000 m;
        // see WeaponCatalogue); with no primary fitted it is the
        // GoF2 starter gun, Nirai Impulse EX 1 (2700 m). Falloff
        // starts at the range, so damage is full within range.
        // 2026-11-30 (Jesse): the PLAYER's primary is capped at
        // 500 m — min(fitted GoF2 range, cap) — so a player shot
        // can never damage anything past 500 m. Exception, same
        // day (Jesse): LASER primaries cap at 1500 m instead
        // (PlayerLaserRangeCap; WeaponDef.IsLaser, from the source
        // games' own laser classes). NPC primaries are capped
        // separately in their AI (NpcAI/RaiderAI WeaponRange
        // 500 m); turrets and missiles are NOT capped.
        public const float DefaultRange = 2700f;
        public const float PlayerPrimaryRangeCap = 500f;
        public const float PlayerLaserRangeCap = 1500f;
        // 2026-11-30: aim-assist cone — a locked target within this
        // angle of the crosshair bends the shot onto it (range is
        // NOT extended; see the class doc).
        public const float AimAssistMaxAngle = 15f;
        public const float FalloffFactor = 0.6f;
        public const float TracerLifetime = 0.08f;
        public const float FlashLifetime = 0.05f;

        /// <summary>Muzzle point, assigned by VehicleBuilder.</summary>
        public Transform Muzzle { get; set; }

        /// <summary>
        /// Optional second muzzle (Batmobile twin guns, 2026-11-29):
        /// when set, each shot ALSO draws a tracer + muzzle flash from
        /// this point. Damage is unchanged — one raycast, one hit; the
        /// second gun is visual only. Null for every other vehicle.
        /// </summary>
        public Transform Muzzle2 { get; set; }

        /// <summary>
        /// True for the player vehicle: Update fires on InputProvider.Fire.
        /// False for raiders: only FireShotAt (called by RaiderAI) fires.
        /// </summary>
        public bool IsPlayerControlled { get; set; }

        /// <summary>
        /// 2026-11-29 garage weapons: the gun's live damage — the
        /// FITTED primary's GoF2 damage when the player has one
        /// fitted (WeaponLoadoutStore, per current vehicle), else
        /// the vehicle's own VehicleData weapon. Raiders/NPCs
        /// always use their own data (their IsPlayerControlled is
        /// false, so the player's loadout never leaks into them).
        /// The missile system (4x gun damage) and the NPC health
        /// scaling (8x gun damage) both read this, so a fitted gun
        /// changes them together.
        /// </summary>
        public float CurrentDamage
        {
            get
            {
                float damage;
                if (IsPlayerControlled)
                {
                    WeaponDef fitted = WeaponLoadoutStore.FittedPrimary(
                        WeaponLoadoutStore.KeyForCurrentVehicle());
                    if (fitted != null)
                    {
                        damage = fitted.Damage;
                        // 2026-11-30 (garage equipment): a fitted weapon
                        // mod trades gun damage for fire rate (or the
                        // reverse) — Nirai Overdrive / Overcharge.
                        return damage * EquipmentEffects.GunDamageMultiplier();
                    }
                }
                VehicleData data = controller != null ? controller.Data : null;
                damage = data != null ? data.WeaponDamage : 8f;
                return IsPlayerControlled
                    ? damage * EquipmentEffects.GunDamageMultiplier()
                    : damage;
            }
        }

        /// <summary>Live fire rate — fitted primary's GoF2 rate
        /// when one is fitted (player only), else the vehicle's
        /// own rate. See CurrentDamage.</summary>
        public float CurrentFireRate
        {
            get
            {
                float rate;
                if (IsPlayerControlled)
                {
                    WeaponDef fitted = WeaponLoadoutStore.FittedPrimary(
                        WeaponLoadoutStore.KeyForCurrentVehicle());
                    if (fitted != null)
                    {
                        rate = fitted.FireRate;
                        // 2026-11-30 (garage equipment): a fitted weapon
                        // mod trades fire rate for gun damage (or the
                        // reverse) — Nirai Overdrive / Overcharge.
                        return rate * EquipmentEffects.GunFireRateMultiplier();
                    }
                }
                VehicleData data = controller != null ? controller.Data : null;
                rate = data != null && data.WeaponFireRate > 0f ? data.WeaponFireRate : 8f;
                return IsPlayerControlled
                    ? rate * EquipmentEffects.GunFireRateMultiplier()
                    : rate;
            }
        }

        /// <summary>Live gun range — fitted primary's GoF2 range
        /// when one is fitted (player only), else the GoF2 starter
        /// gun's range (2700 m, Nirai Impulse EX 1) — but the
        /// PLAYER's range is capped: 500 m for most primaries
        /// (PlayerPrimaryRangeCap), 1500 m for LASER primaries
        /// (PlayerLaserRangeCap; WeaponDef.IsLaser), so no player
        /// shot can land past its cap. NPCs return DefaultRange
        /// uncapped here; their fire is gated at 500 m in their AI
        /// instead. The raycast, the aim assist and the falloff all
        /// read this. See CurrentDamage.</summary>
        public float CurrentRange
        {
            get
            {
                if (IsPlayerControlled)
                {
                    WeaponDef fitted = WeaponLoadoutStore.FittedPrimary(
                        WeaponLoadoutStore.KeyForCurrentVehicle());
                    if (fitted != null)
                    {
                        float cap = fitted.IsLaser
                            ? PlayerLaserRangeCap : PlayerPrimaryRangeCap;
                        return Mathf.Min(fitted.Range, cap);
                    }
                    // No primary fitted: the stock gun is the Nirai
                    // Impulse EX 1 (gof2_000) — itself a GoF2 laser
                    // (items_42 fid 2 = 0) — so it takes the laser
                    // cap. Read from the catalogue so the class
                    // stays single-sourced; fall back to the 500 m
                    // cap if the entry is ever missing.
                    WeaponDef stock = WeaponCatalogue.Find("gof2_000");
                    float stockCap = stock != null && stock.IsLaser
                        ? PlayerLaserRangeCap : PlayerPrimaryRangeCap;
                    return Mathf.Min(DefaultRange, stockCap);
                }
                return DefaultRange;
            }
        }

        /// <summary>The fitted primary WeaponDef for the fire sound
        /// (2026-11-30, Jesse): same lookup as CurrentDamage —
        /// the player's fitted primary, else null (stock gun / NPC),
        /// which AudioManager plays as the generic GoF2 blaster.</summary>
        private WeaponDef FittedPrimaryDef()
        {
            if (!IsPlayerControlled)
            {
                return null;
            }
            return WeaponLoadoutStore.FittedPrimary(
                WeaponLoadoutStore.KeyForCurrentVehicle());
        }

        private VehicleController controller;
        private VehicleHealth ownHealth;
        private LineRenderer tracer;
        private Material tracerMaterial;
        private LineRenderer tracer2;
        private Material tracerMaterial2;
        private MeshRenderer flashRenderer;
        private GameObject flashQuad;
        private MeshRenderer flashRenderer2;
        private GameObject flashQuad2;
        private float cooldownTimer;
        private float tracerTimer;
        private float flashTimer;
        private readonly RaycastHit[] hitBuffer = new RaycastHit[8];

        private void Awake()
        {
            controller = GetComponent<VehicleController>();
            ownHealth = GetComponent<VehicleHealth>();
            BuildTracer();
            BuildTracer2();
            BuildMuzzleFlash();
            BuildMuzzleFlash2();
        }

        private void Start()
        {
            // Builder assigns Muzzle right after AddComponent, before
            // Start runs. Only create a fallback muzzle if none was set.
            if (Muzzle == null)
            {
                GameObject muzzle = new GameObject("Muzzle");
                muzzle.transform.SetParent(transform, false);
                muzzle.transform.localPosition = new Vector3(0f, 1.3f, 2.5f);
                Muzzle = muzzle.transform;
            }
        }

        /// <summary>
        /// URP Unlit material with a transparent surface so _BaseColor
        /// alpha actually fades (an opaque URP Unlit material ignores
        /// alpha). Additive when requested (muzzle flash), normal alpha
        /// blend otherwise (tracer fade).
        /// </summary>
        private static Material CreateUnlitMaterial(Color color, bool additive)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (shader == null)
            {
                // W6 integration fix: new Material(null) throws, which
                // would kill the weapon (and the vehicle) in Awake. A
                // null material here just means no tracer/flash visuals.
                Debug.LogWarning("[VehicleWeapon] No URP shader found; tracer/flash disabled.");
                return null;
            }
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f);
            if (additive)
            {
                mat.SetFloat("_Blend", 2f);
                mat.SetInt("_SrcBlend", (int)BlendMode.One);
                mat.SetInt("_DstBlend", (int)BlendMode.One);
            }
            else
            {
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            }
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            return mat;
        }

        private void BuildTracer()
        {
            BuildTracerSet("Tracer", out tracer, out tracerMaterial);
        }

        private void BuildTracer2()
        {
            BuildTracerSet("Tracer2", out tracer2, out tracerMaterial2);
        }

        private void BuildTracerSet(string name, out LineRenderer lr, out Material mat)
        {
            GameObject tracerObj = new GameObject(name);
            tracerObj.transform.SetParent(transform, false);
            lr = tracerObj.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.05f;
            lr.endWidth = 0.05f;
            lr.useWorldSpace = true;
            lr.enabled = false;
            mat = CreateUnlitMaterial(new Color(1f, 0.85f, 0.3f, 1f), false);
            lr.material = mat;
        }

        private void BuildMuzzleFlash()
        {
            BuildFlashSet("MuzzleFlash", out flashQuad, out flashRenderer);
        }

        private void BuildMuzzleFlash2()
        {
            BuildFlashSet("MuzzleFlash2", out flashQuad2, out flashRenderer2);
        }

        private void BuildFlashSet(string name, out GameObject quad, out MeshRenderer renderer)
        {
            quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(transform, false);
            quad.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
            renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial =
                CreateUnlitMaterial(new Color(1f, 0.8f, 0.3f, 1f), true);
            // The quad is a visual only — it must never block raycasts
            // or take part in collision push-out.
            Collider flashCollider = quad.GetComponent<Collider>();
            if (flashCollider != null)
            {
                Destroy(flashCollider);
            }
            quad.SetActive(false);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (cooldownTimer > 0f)
            {
                cooldownTimer -= dt;
            }
            if (tracerTimer > 0f)
            {
                tracerTimer -= dt;
                // Both tracers fire together and share one lifetime.
                float alpha = Mathf.Clamp01(tracerTimer / TracerLifetime);
                SetTracerAlpha(tracerMaterial, alpha);
                SetTracerAlpha(tracerMaterial2, alpha);
                if (tracerTimer <= 0f)
                {
                    tracer.enabled = false;
                    tracer2.enabled = false;
                }
            }
            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                // Both flashes fire together and share one lifetime.
                if (Camera.main != null)
                {
                    if (flashQuad.activeSelf)
                    {
                        flashQuad.transform.LookAt(Camera.main.transform.position);
                    }
                    if (flashQuad2.activeSelf)
                    {
                        flashQuad2.transform.LookAt(Camera.main.transform.position);
                    }
                }
                if (flashTimer <= 0f)
                {
                    flashQuad.SetActive(false);
                    flashQuad2.SetActive(false);
                }
            }

            // 2026-12-01 (Jesse): no shooting from inside the hangar.
            // The touch FIRE button is covered by the garage canvas,
            // but keyboard/mouse fire (editor) reaches here, so gate
            // it like the NPCs' fire (12-item batch #6).
            bool garageOpen = GarageUI.Instance != null && GarageUI.Instance.IsOpen;
            if (IsPlayerControlled && InputProvider.Fire && !DialogueUI.IsDialogueOpen && !garageOpen)
            {
                FireShot();
            }
        }

        /// <summary>
        /// Player shot: raycast from the camera-centre crosshair (§2).
        /// Respects the fire-rate cooldown; no-ops while cooling down.
        /// 2026-12-01 (Jesse): manual aim — with the TARGET toggle
        /// on, the ray goes through the dragged crosshair instead
        /// (MobileControls.ManualAimViewport) and the lock
        /// aim-assist below is skipped.
        /// 2026-11-30 aim assist: with a player-held NPC lock
        /// (TargetLockSystem), the ray bends onto the locked target
        /// when it is within 15° of the crosshair AND inside the
        /// gun's range (CurrentRange — 500 m player cap, 1500 m
        /// for laser primaries).
        /// 2026-11-30 (Jesse): primaries ALWAYS shoot in front of
        /// the vehicle, never behind it. The camera can point
        /// backward — free-look orbits it around the vehicle and
        /// cockpit look swings ±120° — so a crosshair shot could
        /// leave backward. The assist only bends within 15° of the
        /// crosshair, so it cannot itself send a shot backward, but
        /// the camera can: the assist is gated to targets in the
        /// vehicle's forward hemisphere, and the final direction is
        /// clamped to straight-ahead vehicle forward when it would
        /// otherwise leave backward.
        /// </summary>
        public void FireShot()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }
            // 2026-12-01 (Jesse): manual aim (TARGET toggle) — the
            // ray goes through the dragged crosshair instead of
            // screen centre, and the lock aim-assist is skipped:
            // the crosshair is the authority while manual aim is
            // on. The ray needs no hit — it fires along the ray
            // through the crosshair even when it hits nothing in
            // range — and the never-shoot-backward clamp below
            // still applies.
            Ray ray;
            if (MobileControls.ManualAimOn)
            {
                Vector2 aimViewport = MobileControls.ManualAimViewport;
                ray = cam.ViewportPointToRay(new Vector3(aimViewport.x, aimViewport.y, 0f));
            }
            else
            {
                ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            }
            Vector3 dir = ray.direction;
            TargetLockSystem targetLock = TargetLockSystem.Instance;
            if (!MobileControls.ManualAimOn && targetLock != null && targetLock.HasNpcLock)
            {
                NpcAI locked = targetLock.LockedNpc;
                if (locked != null)
                {
                    Vector3 aimPoint = locked.transform.position + Vector3.up * 1.2f;
                    Vector3 toTarget = aimPoint - ray.origin;
                    float dist = toTarget.magnitude;
                    if (dist > 0.001f && dist <= CurrentRange
                        && Vector3.Angle(dir, toTarget / dist) <= AimAssistMaxAngle
                        && Vector3.Dot(toTarget, transform.forward) > 0f)
                    {
                        dir = toTarget / dist;
                    }
                }
            }
            // 2026-11-30 (Jesse): never shoot backward — if the
            // camera is looking behind the vehicle (free-look /
            // cockpit look), fire straight ahead along the
            // vehicle's forward instead.
            if (Vector3.Dot(dir, transform.forward) <= 0f)
            {
                dir = transform.forward;
            }
            Shoot(ray.origin, dir);
        }

        /// <summary>
        /// RaiderAI shot: raycast from the muzzle toward a target point.
        /// Respects the same fire-rate cooldown as FireShot.
        /// </summary>
        public void FireShotAt(Vector3 targetPoint)
        {
            Vector3 origin = Muzzle != null ? Muzzle.position : transform.position;
            Vector3 dir = targetPoint - origin;
            if (dir.sqrMagnitude < 0.001f)
            {
                return;
            }
            Shoot(origin, dir.normalized);
        }

        private void Shoot(Vector3 rayOrigin, Vector3 rayDir)
        {
            if (cooldownTimer > 0f)
            {
                return;
            }
            float damage = CurrentDamage;
            float fireRate = CurrentFireRate;
            cooldownTimer = 1f / fireRate;

            // v6: weapon fire SFX — player shots full volume (and hold
            // the battle music up), raider shots quiet and distant.
            // 2026-11-30 (Jesse): the real clip for the fitted
            // primary's class (AudioManager.PlayPrimaryFire) — the
            // stock gun / an NPC plays the generic GoF2 blaster.
            if (IsPlayerControlled)
            {
                AudioManager.PlayPrimaryFire(FittedPrimaryDef(), 1f);
                AudioManager.NotifyPlayerFired();
            }
            else
            {
                AudioManager.PlayPrimaryFire(null, 0.18f);
            }

            Vector3 muzzlePos = Muzzle != null ? Muzzle.position : transform.position;
            Vector3 endPoint = rayOrigin + rayDir * CurrentRange;
            int count = Physics.RaycastNonAlloc(rayOrigin, rayDir, hitBuffer, CurrentRange);
            float nearest = float.MaxValue;
            RaycastHit nearestHit = default(RaycastHit);
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hitBuffer[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }
                if (hit.distance < nearest)
                {
                    nearest = hit.distance;
                    nearestHit = hit;
                    found = true;
                }
            }

            if (found)
            {
                endPoint = nearestHit.point;
                float applied = nearest > CurrentRange ? damage * FalloffFactor : damage;
                VehicleHealth victim = nearestHit.collider.GetComponentInParent<VehicleHealth>();
                if (victim != null && victim != ownHealth)
                {
                    victim.ApplyDamage(applied);
                }
                // 2026-12-02 (Jesse): asteroids are shootable — a
                // rock in the way takes the shot instead of whatever
                // is behind it (GoF2: any weapon breaks asteroids;
                // NPC shots use this same path, so they break rocks
                // too). Missiles cannot target rocks: they only chase
                // a locked NPC, and turrets only engage hostiles.
                Asteroid asteroid = nearestHit.collider.GetComponentInParent<Asteroid>();
                if (asteroid != null)
                {
                    asteroid.ApplyDamage(applied, IsPlayerControlled);
                }
            }

            ShowTracer(muzzlePos, endPoint);
            ShowMuzzleFlash(muzzlePos);
            // Twin guns (Batmobile only): the same shot also draws a
            // tracer + flash from the second muzzle. Same endpoint, same
            // damage — the raycast above already applied the one hit.
            if (Muzzle2 != null)
            {
                Vector3 muzzle2Pos = Muzzle2.position;
                ShowTracer(tracer2, tracerMaterial2, muzzle2Pos, endPoint);
                ShowMuzzleFlash(flashQuad2, muzzle2Pos);
            }
        }

        private void SetTracerAlpha(Material mat, float alpha)
        {
            if (mat != null)
            {
                Color c = mat.GetColor("_BaseColor");
                c.a = alpha;
                mat.SetColor("_BaseColor", c);
            }
        }

        private void ShowTracer(Vector3 from, Vector3 to)
        {
            ShowTracer(tracer, tracerMaterial, from, to);
        }

        private void ShowTracer(LineRenderer tr, Material mat, Vector3 from, Vector3 to)
        {
            tr.SetPosition(0, from);
            tr.SetPosition(1, to);
            if (mat != null)
            {
                Color c = mat.GetColor("_BaseColor");
                c.a = 1f;
                mat.SetColor("_BaseColor", c);
            }
            tr.enabled = true;
            tracerTimer = TracerLifetime;
        }

        private void ShowMuzzleFlash(Vector3 muzzlePos)
        {
            ShowMuzzleFlash(flashQuad, muzzlePos);
        }

        private void ShowMuzzleFlash(GameObject quad, Vector3 muzzlePos)
        {
            quad.transform.position = muzzlePos;
            quad.SetActive(true);
            flashTimer = FlashLifetime;
        }
    }
}
