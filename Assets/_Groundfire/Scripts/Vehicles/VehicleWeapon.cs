using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Groundfire
{
    /// <summary>
    /// Mounted hitscan gun (DESIGN.md §2). Aims at the camera-centre
    /// crosshair point, range = the fitted primary's OWN range from
    /// its source game (2026-12-05, Jesse, build #127: "depending
    /// on what weapons are equipped, have the range of fire that
    /// the user can do for each weapon based on their original
    /// ranges in the games that they came from") — GoF2 primaries
    /// 1100–5000 m, GoF1 / Deep their own ranges, see
    /// WeaponCatalogue; with no primary fitted the stock gun, the
    /// GoF2 starter Nirai Impulse EX 1 (2700 m). The old 500 m /
    /// 1500 m laser player caps (2026-11-30) are gone — the player
    /// fires at the weapon's original range. No damage falloff
    /// within range, tracer LineRenderer fading in 0.08 s,
    /// muzzle-flash quad.
    /// Twin guns (2026-11-29, Batmobile only): when VehicleBuilder
    /// sets Muzzle2, each shot ALSO draws a tracer + flash from the
    /// second muzzle — one raycast, one damage application; the second
    /// gun is visual only. Every other vehicle leaves Muzzle2 null.
    /// VOLLEY (2026-12-07, Jesse, build #232: "Allow the user to
    /// equip multiples of every primary and secondary weapon"): the
    /// player fires EVERY fitted primary — one shot per fitted
    /// weapon per trigger pull, each with its own damage / range /
    /// projectiles / beam behaviour and its own fire-rate cooldown,
    /// each drawing its own tracer + flash from the pool below.
    /// The stock gun (no primary fitted) and NPCs keep the old
    /// single shot. GoF2 ships fire ONE primary — a 10-gun volley
    /// is NOT original-game behaviour; Jesse ordered it anyway,
    /// so this deliberately overrides the build #127 fidelity rule
    /// for the player's gun. There is no energy cost either way:
    /// primaries never cost energy in Groundfire (no energy pool,
    /// no per-shot drain — WeaponDef.Gof2Load is audit-only data),
    /// so a 10-gun volley costs exactly what one gun costs:
    /// nothing. The consequence is damage, not energy — ten guns
    /// deal ten guns' damage per trigger pull.
    /// BEAM weapons (2026-12-05, Jesse, build #127): the M6 series
    /// are continuous beam lasers in GoF2 (wiki Category:Primary
    /// Weapons — "the M6 series of continuous beam lasers"), so a
    /// beam shot's tracer stays up for the weapon's loading time
    /// (WeaponDef.IsBeam, CurrentIsBeam) instead of the 0.08 s bolt
    /// flicker. Every other primary fires pulsed bolts.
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
    /// inside the gun's range (CurrentRange — the fitted primary's
    /// own range since build #127) —
    /// with GoF2 ranges the lock now genuinely helps the gun
    /// (2026-11-30, Jesse: all ranges to GoF2 defaults). Turrets
    /// ignore the lock (nearest hostile only); missiles fire at it
    /// out to the fitted secondary's range.
    /// </summary>
    public class VehicleWeapon : MonoBehaviour
    {
        // 2026-11-30 (Jesse): ALL ranges to Galaxy on Fire 2
        // defaults — the 3 m gun range is gone. The gun's range is
        // the FITTED primary's range from its own source game
        // (GoF2 wiki values, 1100–5000 m; GoF1 / Deep their own
        // ranges — see WeaponCatalogue); with no primary fitted
        // it is the GoF2 starter gun, Nirai Impulse EX 1 (2700 m).
        // Falloff starts at the range, so damage is full within
        // range.
        // 2026-12-05 (Jesse, build #127): the PLAYER's primary
        // fires at the fitted weapon's ORIGINAL range — the 500 m
        // player cap and the 1500 m laser cap from 2026-11-30 are
        // REMOVED (PlayerPrimaryRangeCap / PlayerLaserRangeCap
        // deleted). NPCs return DefaultRange uncapped here; their
        // fire is gated at 20 m in their AI instead (NpcAI /
        // RaiderAI WeaponRange 20 m, Jesse's decision — NOT part
        // of this change, untouched). Turrets and missiles were
        // never capped and already use their own weapon's range.
        public const float DefaultRange = 2700f;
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
        /// changes them together. Build #232: this stays SLOT 0 —
        /// the volley deals each weapon's own damage per shot, but
        /// the scalers above still read the first fitted primary
        /// only (changing them to the volley total would re-scale
        /// every NPC and the mining damage with it — out of scope).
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
        /// own rate. See CurrentDamage. Build #232: SLOT 0 only —
        /// the stock / NPC single shot uses this; the volley gives
        /// each fitted primary its own cooldown from its own rate.</summary>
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
                        return rate * EquipmentEffects.GunFireRateMultiplier() * MobileControls.EnergyWeaponRateMultiplier;
                    }
                }
                VehicleData data = controller != null ? controller.Data : null;
                rate = data != null && data.WeaponFireRate > 0f ? data.WeaponFireRate : 8f;
                return IsPlayerControlled
                    ? rate * EquipmentEffects.GunFireRateMultiplier() * MobileControls.EnergyWeaponRateMultiplier
                    : rate;
            }
        }

        /// <summary>Projectiles per shot — the fitted primary's GoF1
        /// twin-shot count (Mercury / Onyx / Omega / Xenon / Vulcan
        /// fire 2 projectiles/shot in GoF1, see WeaponDef.
        /// ProjectilesPerShot) when one is fitted, else 1. NPCs
        /// always fire 1 (their VehicleData carries no such field).
        /// A twin volley costs one trigger pull at the weapon's
        /// fire rate and applies damage per projectile. Build #232:
        /// SLOT 0 only — the volley reads each weapon's own
        /// ProjectilesPerShot in its own shot.</summary>
        public int CurrentProjectilesPerShot
        {
            get
            {
                if (IsPlayerControlled)
                {
                    WeaponDef fitted = WeaponLoadoutStore.FittedPrimary(
                        WeaponLoadoutStore.KeyForCurrentVehicle());
                    if (fitted != null && fitted.ProjectilesPerShot > 1)
                    {
                        return fitted.ProjectilesPerShot;
                    }
                }
                return 1;
            }
        }

        /// <summary>True when the fitted primary is a continuous
        /// BEAM weapon (M6 series, WeaponDef.IsBeam) — the shot's
        /// tracer stays up for the weapon's loading time instead
        /// of fading in 0.08 s. Player only; NPCs always fire
        /// pulsed bolts (their VehicleData carries no beam flag).
        /// Build #232: SLOT 0 only — the volley reads each
        /// weapon's own IsBeam in its own shot.</summary>
        public bool CurrentIsBeam
        {
            get
            {
                if (IsPlayerControlled)
                {
                    WeaponDef fitted = WeaponLoadoutStore.FittedPrimary(
                        WeaponLoadoutStore.KeyForCurrentVehicle());
                    if (fitted != null && fitted.IsBeam)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>Live gun range — the fitted primary's range
        /// from its own source game when one is fitted (player
        /// only), else the GoF2 starter gun's range (2700 m, Nirai
        /// Impulse EX 1). Since build #127 (Jesse 2026-12-05) the
        /// player fires at the weapon's ORIGINAL range — no cap:
        /// a Raccoon reaches 3900 m, an Icarus Heavy AS 5000 m,
        /// a GoF1 Mercury 2917 m. NPCs return DefaultRange
        /// uncapped here; their fire is gated at 20 m in their AI
        /// instead (untouched). The raycast, the aim assist and
        /// the falloff all read this. See CurrentDamage. Build
        /// #232: the LONGEST fitted primary's range — the aim
        /// assist and the mining arc use the volley's reach, while
        /// each shot still raycasts at its own weapon's range.
        /// One fitted weapon = that weapon's range, as before.</summary>
        public float CurrentRange
        {
            get
            {
                if (IsPlayerControlled)
                {
                    float best = 0f;
                    List<string> ids = WeaponLoadoutStore.FittedPrimaries(
                        WeaponLoadoutStore.KeyForCurrentVehicle());
                    for (int i = 0; i < ids.Count; i++)
                    {
                        WeaponDef def = WeaponCatalogue.Find(ids[i]);
                        if (def != null && def.Range > best)
                        {
                            best = def.Range;
                        }
                    }
                    if (best > 0f)
                    {
                        return best;
                    }
                    return DefaultRange;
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
        // Build #232: one tracer + flash pair per volley shot — 2
        // per primary slot (first projectile + twin second /
        // Batmobile second muzzle), so a 10-gun volley draws 10
        // tracers at once instead of sharing one line. NPCs and the
        // stock gun use pair 0/1, as before. Each pool entry has
        // its own fade timer, so a beam's long hold and a bolt's
        // 0.08 s flicker do not share a clock.
        // Build #416: pool covers the largest volley drawn at
        // once; slots past it reuse pairs (modulo in ShowTracer).
        private const int TracerPoolSize = 64;
        private LineRenderer[] tracerPool;
        private Material[] tracerPoolMats;
        // Build #455 (Jesse): additive glow line behind every
        // core tracer, shaped/coloured per weapon by
        // WeaponShotStyles -- original-style beams, not one
        // solid amber line for everything.
        private LineRenderer[] glowPool;
        private Material[] glowPoolMats;
        private float[] tracerPoolTimers;
        // Build #462: burst-train travel state per pool pair
        // (re-Apply with phase while the shot is up).
        private Vector3[] tracerFrom;
        private Vector3[] tracerTo;
        private ShotStyle[] tracerStyles;
        private float[] tracerHoldTotals;
        private GameObject[] flashPool;
        private Material[] flashPoolMats;
        private float[] flashPoolTimers;
        // Build #232: one cooldown per fitted primary slot — each
        // weapon fires at its own GoF2 fire rate. The shared
        // cooldownTimer below is kept for the NPC / stock single
        // shot only.
        private readonly float[] primarySlotCooldowns =
            new float[WeaponLoadoutStore.MaxPrimarySlots]; // storage max
        // Build #417 (Jesse): three beams at a time — at most
        // this many continuous-beam (M6 IsBeam) primaries are
        // up at once. beamTracerTimers tracks each pool
        // pair's beam hold; beamSlotCursor rotates which
        // fitted beam weapons get the three slots so extras
        // cycle in instead of starving. Pulsed bolts are not
        // beams and are unchanged.
        public const int MaxBeamWeaponsAtOnce = 3;
        private readonly float[] beamTracerTimers =
            new float[TracerPoolSize];
        private int beamSlotCursor;
        private float cooldownTimer;
        private readonly RaycastHit[] hitBuffer = new RaycastHit[8];

        private void Awake()
        {
            controller = GetComponent<VehicleController>();
            ownHealth = GetComponent<VehicleHealth>();
            tracerPool = new LineRenderer[TracerPoolSize];
            tracerPoolMats = new Material[TracerPoolSize];
            glowPool = new LineRenderer[TracerPoolSize];
            glowPoolMats = new Material[TracerPoolSize];
            tracerPoolTimers = new float[TracerPoolSize];
            tracerFrom = new Vector3[TracerPoolSize];
            tracerTo = new Vector3[TracerPoolSize];
            tracerStyles = new ShotStyle[TracerPoolSize];
            tracerHoldTotals = new float[TracerPoolSize];
            flashPool = new GameObject[TracerPoolSize];
            flashPoolMats = new Material[TracerPoolSize];
            flashPoolTimers = new float[TracerPoolSize];
            for (int i = 0; i < TracerPoolSize; i++)
            {
                BuildTracerSet("Tracer" + i, out tracerPool[i], out tracerPoolMats[i]);
                BuildGlowSet("TracerGlow" + i, out glowPool[i], out glowPoolMats[i]);
                flashPool[i] = BuildFlashSet("MuzzleFlash" + i,
                    out flashPoolMats[i]);
            }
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
            mat.SetTexture("_BaseMap", WeaponShotStyles.SoftTexture());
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

        private void BuildGlowSet(string name, out LineRenderer lr,
            out Material mat)
        {
            GameObject glowObj = new GameObject(name);
            glowObj.transform.SetParent(transform, false);
            lr = glowObj.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.3f;
            lr.endWidth = 0.3f;
            lr.useWorldSpace = true;
            lr.enabled = false;
            mat = CreateUnlitMaterial(new Color(1f, 0.85f, 0.3f, 1f), true);
            lr.material = mat;
        }

        private GameObject BuildFlashSet(string name, out Material mat)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(transform, false);
            quad.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
            MeshRenderer renderer = quad.GetComponent<MeshRenderer>();
            mat = CreateUnlitMaterial(new Color(1f, 0.8f, 0.3f, 1f), true);
            renderer.sharedMaterial = mat;
            // The quad is a visual only — it must never block raycasts
            // or take part in collision push-out.
            Collider flashCollider = quad.GetComponent<Collider>();
            if (flashCollider != null)
            {
                Destroy(flashCollider);
            }
            quad.SetActive(false);
            return quad;
        }

        // Laser shots never linger (Jesse 2026-12-25): if
        // this weapon is disabled mid-shot (dock, vehicle
        // switch, cloak, death), Update stops ticking the
        // pool timers and the last shot would freeze on
        // screen in space — clear every tracer/flash here.
        private void OnDisable()
        {
            if (tracerPool == null)
            {
                return;
            }
            for (int i = 0; i < TracerPoolSize; i++)
            {
                tracerPoolTimers[i] = 0f;
                beamTracerTimers[i] = 0f;
                flashPoolTimers[i] = 0f;
                if (tracerPool[i] != null)
                {
                    tracerPool[i].enabled = false;
                }
                if (glowPool[i] != null)
                {
                    glowPool[i].enabled = false;
                }
                if (flashPool[i] != null)
                {
                    flashPool[i].SetActive(false);
                }
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (cooldownTimer > 0f)
            {
                cooldownTimer -= dt;
            }
            // Build #232: per-slot cooldowns tick down with the
            // shared one (read only on the player path).
            for (int s = 0; s < primarySlotCooldowns.Length; s++)
            {
                if (primarySlotCooldowns[s] > 0f)
                {
                    primarySlotCooldowns[s] -= dt;
                }
            }
            // Build #232: each tracer / flash pair fades on its own
            // timer — a beam holds full alpha until its last 0.08 s
            // (the Update fade divides by TracerLifetime), a bolt
            // flickers for 0.08 s. Pairs share nothing any more.
            for (int i = 0; i < TracerPoolSize; i++)
            {
                if (beamTracerTimers[i] > 0f)
                {
                    beamTracerTimers[i] -= dt;
                }
                if (tracerPoolTimers[i] > 0f)
                {
                    tracerPoolTimers[i] -= dt;
                    // Build #462: slide the burst train along
                    // its path while it is up.
                    if (tracerStyles[i].BurstCount > 0
                        && tracerHoldTotals[i] > 0f
                        && tracerPoolTimers[i] > 0f)
                    {
                        float phase = 1f - tracerPoolTimers[i]
                            / tracerHoldTotals[i];
                        WeaponShotStyles.Apply(tracerPool[i],
                            glowPool[i], tracerFrom[i],
                            tracerTo[i], tracerStyles[i], phase);
                    }
                    float alpha = Mathf.Clamp01(tracerPoolTimers[i] / TracerLifetime);
                    SetTracerAlpha(tracerPoolMats[i], alpha);
                    SetTracerAlpha(glowPoolMats[i], alpha);
                    if (tracerPoolTimers[i] <= 0f)
                    {
                        tracerPool[i].enabled = false;
                        glowPool[i].enabled = false;
                    }
                }
                if (flashPoolTimers[i] > 0f)
                {
                    flashPoolTimers[i] -= dt;
                    // The flash faces the camera while it is up.
                    if (Camera.main != null && flashPool[i].activeSelf)
                    {
                        flashPool[i].transform.LookAt(Camera.main.transform.position);
                    }
                    if (flashPoolTimers[i] <= 0f)
                    {
                        flashPool[i].SetActive(false);
                    }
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
        /// gun's range (CurrentRange — the fitted primary's own
        /// range since build #127). Build #206 (2026-12-07, Jesse:
        /// two separate auto-target toggles): with AUTO TARGET —
        /// DESTINATION on, the assist bends onto a gate or station
        /// lock too (whatever the TARGET readout shows); with AUTO
        /// TARGET — MINING ASTEROIDS on and no lock assist applied,
        /// it bends onto the nearest intact rock in the crosshairs
        /// (same 15°, rocks being drilled skipped, #190). The NPC
        /// lock assist itself is baseline — both toggles OFF is
        /// exactly today's behaviour.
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
            bool aimAssisted = false;
            if (!MobileControls.ManualAimOn && targetLock != null)
            {
                // NPC lock — baseline, today's behaviour (both
                // toggles OFF): the ray bends onto the locked NPC
                // when it is within 15° of the crosshair AND inside
                // the gun's range. This branch is NOT gated by the
                // destination toggle — it predates it.
                if (targetLock.HasNpcLock)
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
                            aimAssisted = true;
                        }
                    }
                }
                // Build #206 (Jesse): AUTO TARGET — DESTINATION.
                // With the toggle ON, the aim assist bends onto a
                // gate or station lock too — whatever the TARGET
                // readout shows — under the same 15° / range /
                // forward-hemisphere gates as the NPC lock. With it
                // OFF, a gate / station lock never bends the shot
                // (the NPC lock above still does — that is today's
                // behaviour, not the toggle's).
                if (!aimAssisted && AutoTargetSettings.Destination)
                {
                    Vector3 lockPosition = Vector3.zero;
                    bool hasLockPosition = false;
                    if (targetLock.HasGateLock)
                    {
                        lockPosition = targetLock.LockedGatePosition;
                        hasLockPosition = true;
                    }
                    else if (targetLock.HasStationLock)
                    {
                        lockPosition = targetLock.StationTargetPosition;
                        hasLockPosition = true;
                    }
                    if (hasLockPosition)
                    {
                        Vector3 toTarget = lockPosition - ray.origin;
                        float dist = toTarget.magnitude;
                        if (dist > 0.001f && dist <= CurrentRange
                            && Vector3.Angle(dir, toTarget / dist) <= AimAssistMaxAngle
                            && Vector3.Dot(toTarget, transform.forward) > 0f)
                        {
                            dir = toTarget / dist;
                            aimAssisted = true;
                        }
                    }
                }
            }
            // 2026-12-09 (build #308): Kaamo pirate outpost aim
            // assist — baseline, no toggle (an outpost is a
            // hostile, like a locked NPC). With no lock assist
            // applied, the ray bends onto the nearest live outpost
            // in the crosshairs (same 15° / range / forward-
            // hemisphere gates as the NPC lock), so a primary shot
            // lands on an outpost without pixel-perfect aim. It
            // runs before the asteroid bend: combat beats mining
            // when both are in the crosshairs. The raycast below
            // then hits the outpost's BoxCollider and damages its
            // VehicleHealth (GetComponentInParent, line ~811).
            if (!MobileControls.ManualAimOn && !aimAssisted)
            {
                KaamoPirateOutpost outpost = KaamoPirateOutposts.NearestLiveOutpostInArc(
                    ray.origin, ray.direction, CurrentRange, AimAssistMaxAngle);
                if (outpost != null)
                {
                    Vector3 toOutpost = outpost.transform.position - ray.origin;
                    if (toOutpost.sqrMagnitude > 0.001f
                        && Vector3.Dot(toOutpost, transform.forward) > 0f)
                    {
                        dir = toOutpost.normalized;
                        aimAssisted = true;
                    }
                }
            }
            // Build #496 (Jesse, v488 piece 2): fish aim
            // assist — with no lock / outpost assist applied,
            // underwater, bend the ray onto the nearest
            // catchable fish within 5 degrees of the
            // crosshair (tighter than the 15-degree lock cone:
            // fish are plentiful, and a wide bend would steal
            // shots meant for NPCs; manual aim skips it, the
            // crosshair is the authority). The raycast below
            // still occludes: a fish behind terrain / an NPC
            // is not hit through them (FireProjectiles caps
            // the fish test at the collider hit distance).
            if (!MobileControls.ManualAimOn && !aimAssisted)
            {
                Vector3 fishCentre;
                if (OceanFishing.NearestFishInArc(ray.origin,
                        ray.direction, 5f, out fishCentre))
                {
                    Vector3 toFish = fishCentre - ray.origin;
                    if (toFish.sqrMagnitude > 0.001f
                        && Vector3.Dot(toFish,
                            transform.forward) > 0f)
                    {
                        dir = toFish.normalized;
                        aimAssisted = true;
                    }
                }
            }
            // Build #206 (Jesse): AUTO TARGET — MINING ASTEROIDS.
            // With no lock assist applied, bend the ray onto the
            // nearest intact rock in the crosshairs (same 15° as
            // the lock assist — one definition of "in the
            // crosshairs") so a mining shot lands without
            // pixel-perfect aim. Rocks being drilled are skipped
            // (#190). Manual aim skips it too — the dragged
            // crosshair is the authority, same as the lock assist.
            if (!MobileControls.ManualAimOn && !aimAssisted && AutoTargetSettings.Mining)
            {
                Asteroid rock = AutoTargetSettings.NearestAsteroidInArc(
                    ray.origin, ray.direction, CurrentRange,
                    AimAssistMaxAngle, float.MaxValue);
                if (rock != null)
                {
                    Vector3 toRock = rock.transform.position - ray.origin;
                    if (toRock.sqrMagnitude > 0.001f)
                    {
                        dir = toRock.normalized;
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

        /// <summary>
        /// The shot dispatcher (build #232): NPCs — and the player
        /// with no primary fitted (stock gun) — take the old single
        /// shot on the shared cooldown. The player with fitted
        /// primaries fires the VOLLEY: every fitted primary whose
        /// own cooldown has expired fires one shot, each with its
        /// own damage / range / projectiles / beam behaviour and its
        /// own fire sound, each drawing its own tracer pair
        /// (slot * 2). A weapon still cooling down sits this pull
        /// out and fires on a later pull at its own rate — holding
        /// FIRE keeps every weapon firing as fast as it can.
        /// </summary>
        private void Shoot(Vector3 rayOrigin, Vector3 rayDir)
        {
            // Build #417 (Jesse): no relevant beams functional
            // inside the hangar — the player's guns (beam
            // primaries included) never fire while docked,
            // whatever path asked. NPCs outside still fire.
            if (IsPlayerControlled && GarageUI.GarageOpen)
            {
                return;
            }
            if (!IsPlayerControlled)
            {
                ShootSingle(rayOrigin, rayDir, 0);
                return;
            }
            List<string> fittedIds = WeaponLoadoutStore.FittedPrimaries(
                WeaponLoadoutStore.KeyForCurrentVehicle());
            if (fittedIds.Count == 0)
            {
                ShootSingle(rayOrigin, rayDir, 0);
                return;
            }
            bool anyFired = false;
            // Build #417 (Jesse): three beams at a time. Count
            // beam tracers still up; beam weapons beyond the
            // budget hold fire (cooldown untouched) and the
            // rotating start slot lets them cycle in on later
            // pulls. Non-beam primaries fire as before.
            int beamBudget = MaxBeamWeaponsAtOnce;
            for (int i = 0; i < beamTracerTimers.Length; i++)
            {
                if (beamTracerTimers[i] > 0f)
                {
                    beamBudget--;
                }
            }
            int slotCount = System.Math.Min(fittedIds.Count,
                primarySlotCooldowns.Length);
            int startSlot = slotCount > 0
                ? beamSlotCursor % slotCount : 0;
            for (int n = 0; n < slotCount; n++)
            {
                int slot = (startSlot + n) % slotCount;
                if (primarySlotCooldowns[slot] > 0f)
                {
                    continue;
                }
                WeaponDef def = WeaponCatalogue.Find(fittedIds[slot]);
                if (def == null)
                {
                    continue;
                }
                if (def.IsBeam && beamBudget <= 0)
                {
                    continue;
                }
                float rate = def.FireRate * EquipmentEffects.GunFireRateMultiplier() * MobileControls.EnergyWeaponRateMultiplier;
                primarySlotCooldowns[slot] = rate > 0f ? 1f / rate : 1f;
                ShootWeaponShot(def, rayOrigin, rayDir, slot * 2);
                if (def.IsBeam)
                {
                    beamBudget--;
                    beamSlotCursor = slot + 1;
                }
                anyFired = true;
            }
            if (anyFired)
            {
                AudioManager.NotifyPlayerFired();
            }
        }

        /// <summary>
        /// Single shot — the pre-#232 path, unchanged: one raycast
        /// volley (plus twin projectiles / Batmobile second muzzle)
        /// from the slot-0 fitted primary, or the stock gun when
        /// none is fitted, on the shared cooldown. NPCs and the
        /// stock gun still use this. tracerBase is the pool pair
        /// (0 for the single shot).
        /// </summary>
        private void ShootSingle(Vector3 rayOrigin, Vector3 rayDir, int tracerBase)
        {
            if (cooldownTimer > 0f)
            {
                return;
            }
            float damage = CurrentDamage;
            float fireRate = CurrentFireRate;
            cooldownTimer = fireRate > 0f ? 1f / fireRate : 1f;

            // 2026-12-05 (Jesse, build #127): a continuous BEAM
            // (M6 series, WeaponDef.IsBeam) stays up for the
            // weapon's loading time — one tracer hold per shot, not
            // the 0.08 s bolt flicker. Pulsed bolts keep 0.08 s.
            float holdTime = CurrentIsBeam && fireRate > 0f
                ? 1f / fireRate : TracerLifetime;

            // v6: weapon fire SFX — player shots full volume (and hold
            // the battle music up), raider shots quiet and distant.
            // 2026-11-30 (Jesse): the real clip for the fitted
            // primary's class (AudioManager.PlayPrimaryFire) — the
            // stock gun / an NPC plays the generic GoF2 blaster.
            if (IsPlayerControlled)
            {
                AudioManager.PlayPrimaryFire(FittedPrimaryDef(), 1f,
                    MobileControls.AutoFireOn);
                AudioManager.NotifyPlayerFired();
            }
            else
            {
                // Build #416 (Jesse): enemy fire audible —
                // distance-attenuated GoF2/GoF1/GoF3/Deep clip
                // by this vehicle's origin (was a flat 0.18
                // generic blaster nobody could hear).
                AudioManager.PlayEnemyFire(
                    controller != null && controller.Data != null
                        ? controller.Data.Id : VehicleId.Duster,
                    transform.position);
            }

            WeaponDef singleDef = IsPlayerControlled
                ? FittedPrimaryDef() : null;
            if (singleDef != null && singleDef.IsScatterGun)
            {
                FireScatterShot(singleDef, rayOrigin, rayDir, damage,
                    holdTime, tracerBase);
                return;
            }
            FireProjectiles(rayOrigin, rayDir, damage, CurrentRange,
                CurrentProjectilesPerShot, holdTime, tracerBase,
                singleDef);
        }

        /// <summary>
        /// One fitted primary's shot in the #232 volley: its own
        /// damage / range / projectiles / beam hold, its own fire
        /// sound, its own tracer pair (tracerBase = slot * 2).
        /// The caller owns the per-slot cooldown; the battle-music
        /// hold is notified once per volley in Shoot, not per shot.
        /// </summary>
        private void ShootWeaponShot(WeaponDef def, Vector3 rayOrigin,
            Vector3 rayDir, int tracerBase)
        {
            float damage = def.Damage * EquipmentEffects.GunDamageMultiplier();
            float fireRate = def.FireRate * EquipmentEffects.GunFireRateMultiplier() * MobileControls.EnergyWeaponRateMultiplier;
            float holdTime = def.IsBeam && fireRate > 0f
                ? 1f / fireRate : TracerLifetime;
            AudioManager.PlayPrimaryFire(def, 1f,
                MobileControls.AutoFireOn);
            if (def.IsScatterGun)
            {
                FireScatterShot(def, rayOrigin, rayDir, damage,
                    holdTime, tracerBase);
                return;
            }
            FireProjectiles(rayOrigin, rayDir, damage, def.Range,
                Mathf.Max(1, def.ProjectilesPerShot), holdTime, tracerBase,
                def);
        }

        /// <summary>
        /// Build #452 (Jesse): GroundFire scatter gun — one
        /// trigger pull shoots up to 8 RANDOM enemies at once.
        /// Candidates: live hostile NPCs (NpcSpawner.
        /// GetAllLiveNpcs, IsHostile, not wingmen) and live
        /// raiders, inside the weapon's range and the vehicle's
        /// forward hemisphere (primaries never shoot backward).
        /// The pool is shuffled and the first 8 are hit, each
        /// taking the tier's full Damage (equipment multiplier
        /// already applied by the caller), each drawing its own
        /// tracer from the muzzle. Fewer than 8 enemies in
        /// range: all of them are hit. No enemies: the shot
        /// still fires straight ahead (one tracer, no damage),
        /// so the pull is never a silent no-op.
        /// </summary>
        private void FireScatterShot(WeaponDef def, Vector3 rayOrigin,
            Vector3 rayDir, float damage, float holdTime, int tracerBase)
        {
            Vector3 muzzlePos = Muzzle != null
                ? Muzzle.position : transform.position;
            List<VehicleHealth> pool = new List<VehicleHealth>();
            List<Vector3> points = new List<Vector3>();
            float range = def.Range;
            List<NpcAI> npcs = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                NpcAI npc = npcs[i];
                if (npc == null || !npc.IsHostile || npc.IsWingman)
                {
                    continue;
                }
                AddScatterCandidate(npc.transform, range, pool, points);
            }
            if (RaiderSpawner.Instance != null)
            {
                List<RaiderAI> raiders =
                    RaiderSpawner.Instance.GetLiveRaiders();
                for (int i = 0; i < raiders.Count; i++)
                {
                    if (raiders[i] != null)
                    {
                        AddScatterCandidate(raiders[i].transform,
                            range, pool, points);
                    }
                }
            }
            // Shuffle: random enemies, not the nearest 8.
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                VehicleHealth hv = pool[i]; pool[i] = pool[j]; pool[j] = hv;
                Vector3 pv = points[i]; points[i] = points[j]; points[j] = pv;
            }
            ShotStyle scatterStyle = WeaponShotStyles.For(def);
            // Build #496 (Jesse): a catchable fish in the
            // crosshair is one of the scatter gun's 8 hits
            // (deliberate aim, unlike the random NPC pool);
            // EMP/Ion scatter does not harm fish.
            float fishDistance = 0f;
            Vector3 fishPoint = Vector3.zero;
            bool fishHit = !def.IsEmpIon
                && OceanFishing.TryApplyShot(rayOrigin, rayDir,
                    range, damage, IsPlayerControlled,
                    out fishDistance, out fishPoint);
            int hits = System.Math.Min(fishHit ? 7 : 8,
                pool.Count);
            if (hits == 0 && !fishHit)
            {
                ShowTracer(tracerBase, muzzlePos,
                    rayOrigin + rayDir * range, holdTime, scatterStyle);
                ShowMuzzleFlash(tracerBase, muzzlePos, scatterStyle);
                return;
            }
            int tracer = 0;
            if (fishHit)
            {
                ShowTracer(tracerBase, muzzlePos, fishPoint,
                    holdTime, scatterStyle);
                ShowMuzzleFlash(tracerBase, muzzlePos,
                    scatterStyle);
                tracer = 1;
            }
            for (int i = 0; i < hits; i++)
            {
                if (IsPlayerControlled)
                {
                    pool[i].ApplyDamageFromPlayer(damage);
                }
                else
                {
                    pool[i].ApplyDamage(damage);
                }
                ShowTracer(tracerBase + tracer + i, muzzlePos,
                    points[i], holdTime, scatterStyle);
                if (tracer + i == 0)
                {
                    ShowMuzzleFlash(tracerBase, muzzlePos, scatterStyle);
                }
            }
        }

        private void AddScatterCandidate(Transform enemy, float range,
            List<VehicleHealth> pool, List<Vector3> points)
        {
            Vector3 aim = enemy.position + Vector3.up * 1.2f;
            Vector3 to = aim - transform.position;
            if (to.sqrMagnitude > range * range
                || Vector3.Dot(to, transform.forward) <= 0f)
            {
                return;
            }
            VehicleHealth health =
                enemy.GetComponent<VehicleHealth>();
            if (health == null || health == ownHealth
                || health.Health <= 0f || pool.Contains(health))
            {
                return;
            }
            pool.Add(health);
            points.Add(aim);
        }

        /// <summary>
        /// The raycast volley shared by the single shot and the
        /// per-weapon shot: one raycast per projectile (GoF1 twin
        /// primaries fire 2), each applying the damage; the first
        /// projectile draws through tracerBase, the second (twin
        /// shot, or the Batmobile's second muzzle) through
        /// tracerBase + 1. Range, falloff, damage and projectiles
        /// are the caller's — per weapon in the #232 volley, slot
        /// 0's in the single shot.
        /// </summary>
        private void FireProjectiles(Vector3 rayOrigin, Vector3 rayDir,
            float damage, float range, int projectiles, float holdTime,
            int tracerBase, WeaponDef def = null)
        {
            Vector3 muzzlePos = Muzzle != null ? Muzzle.position : transform.position;
            // 2026-12-05 (Jesse, build #127): twin-shot primaries
            // (GoF1 Mercury / Onyx / Omega / Xenon / Vulcan) fire
            // two parallel raycasts per trigger pull — one per
            // projectile, each applying the weapon's damage. The
            // second shot runs beside the first (0.6 m lateral, or
            // the Batmobile's second muzzle when one is set) and
            // draws through the second tracer/flash set, so the
            // Muzzle2 visual block below is skipped for twin shots.
            Vector3 lateral = transform.right * 0.6f;
            Vector3 firstEndPoint = rayOrigin + rayDir * range;
            for (int shot = 0; shot < projectiles; shot++)
            {
                Vector3 shotOrigin = shot == 0 ? rayOrigin : rayOrigin + lateral;
                Vector3 shotMuzzle = muzzlePos;
                if (shot > 0)
                {
                    shotMuzzle = Muzzle2 != null ? Muzzle2.position : muzzlePos + lateral;
                }
                Vector3 endPoint = shotOrigin + rayDir * range;
                int count = Physics.RaycastNonAlloc(shotOrigin, rayDir, hitBuffer, range);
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

                // (The old falloff expression read nearest >
                // range, unreachable inside the raycast's own
                // range; a fish hit with no collider behind
                // it must not take falloff damage either.)
                float applied = damage;
                // Build #496 (Jesse, v488 piece 2): fish have
                // no colliders, so the shot tests them
                // analytically (OceanFishing.TryApplyShot),
                // capped at the collider hit distance — a fish
                // in front of the collider takes the shot, a
                // fish behind terrain / an NPC is occluded.
                // EMP/Ion primaries do not harm fish (their
                // damage is shield/armour-only on vehicles).
                float fishDistance = 0f;
                Vector3 fishPoint = Vector3.zero;
                bool fishHit = (def == null || !def.IsEmpIon)
                    && OceanFishing.TryApplyShot(shotOrigin,
                        rayDir, found ? nearest : range,
                        applied, IsPlayerControlled,
                        out fishDistance, out fishPoint);
                if (fishHit)
                {
                    endPoint = fishPoint;
                }
                else if (found)
                {
                    endPoint = nearestHit.point;
                    VehicleHealth victim = nearestHit.collider.GetComponentInParent<VehicleHealth>();
                    if (victim != null && victim != ownHealth)
                    {
                        // Build #415 (Jesse): EMP/Ion primaries
                        // disable for 30 s with sparks; damage
                        // drains shield/armour pools only.
                        if (def != null && def.IsEmpIon
                            && IsPlayerControlled)
                        {
                            victim.ApplyEmpIonDamage(applied);
                            EquipmentSystems.ApplyEmpDisable(
                                victim.gameObject);
                        }
                        else
                        {
                            if (IsPlayerControlled)
                            {
                                victim.ApplyDamageFromPlayer(
                                    applied);
                            }
                            else
                            {
                                victim.ApplyDamage(applied);
                            }
                        }
                    }
                    // 2026-12-02 (Jesse): asteroids are shootable — a
                    // rock in the way takes the shot instead of whatever
                    // is behind it (GoF2: any weapon breaks asteroids;
                    // NPC shots use this same path, so they break rocks
                    // too). Missiles cannot target rocks: they only chase
                    // a locked NPC. Turrets engage rocks too, when AUTO
                    // TARGET — MINING ASTEROIDS is on (build #206).
                    Asteroid asteroid = nearestHit.collider.GetComponentInParent<Asteroid>();
                    if (asteroid != null)
                    {
                        asteroid.ApplyDamage(applied, IsPlayerControlled);
                    }
                }

                ShotStyle shotStyle = def != null
                    ? WeaponShotStyles.For(def)
                    : (IsPlayerControlled
                        ? WeaponShotStyles.Stock
                        : WeaponShotStyles.Enemy);
                if (shot == 0)
                {
                    firstEndPoint = endPoint;
                    ShowTracer(tracerBase, muzzlePos, endPoint, holdTime,
                        shotStyle);
                    ShowMuzzleFlash(tracerBase, muzzlePos, shotStyle);
                }
                else
                {
                    ShowTracer(tracerBase + 1, shotMuzzle, endPoint,
                        holdTime, shotStyle);
                    ShowMuzzleFlash(tracerBase + 1, shotMuzzle, shotStyle);
                }
            }
            // Twin guns (Batmobile only): the same shot also draws a
            // tracer + flash from the second muzzle. Same endpoint, same
            // damage — the raycast above already applied the one hit.
            // Skipped for twin-shot primaries: the second projectile
            // already drew through the second tracer/flash set.
            if (Muzzle2 != null && projectiles <= 1)
            {
                Vector3 muzzle2Pos = Muzzle2.position;
                ShotStyle twinStyle = def != null
                    ? WeaponShotStyles.For(def)
                    : (IsPlayerControlled
                        ? WeaponShotStyles.Stock
                        : WeaponShotStyles.Enemy);
                ShowTracer(tracerBase + 1, muzzle2Pos, firstEndPoint,
                    holdTime, twinStyle);
                ShowMuzzleFlash(tracerBase + 1, muzzle2Pos, twinStyle);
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

        /// <summary>Draw one tracer from the pool (build #232):
        /// poolIndex is the volley slot's pair (slot * 2 for the
        /// first projectile, + 1 for the twin second / Batmobile
        /// second muzzle). holdTime is the tracer's life — 0.08 s
        /// for a pulsed bolt, the weapon's loading time for a beam.</summary>
        private void ShowTracer(int poolIndex, Vector3 from, Vector3 to,
            float holdTime, ShotStyle style)
        {
            poolIndex %= TracerPoolSize;
            LineRenderer tr = tracerPool[poolIndex];
            Material mat = tracerPoolMats[poolIndex];
            if (mat != null)
            {
                mat.SetColor("_BaseColor", style.Core);
            }
            Material glowMat = glowPoolMats[poolIndex];
            if (glowMat != null)
            {
                glowMat.SetColor("_BaseColor", style.Glow);
            }
            // Build #455: segmented original-style shot (bolt /
            // beam / spheres / rings / thermo wave / EMP arc /
            // tracer streak / pellets) with glow, never a flat
            // solid line.
            // Build #462: a burst shot stays up for its
            // travel time so the train crosses the gap;
            // beams keep their loading-time hold.
            float effectiveHold = style.BurstCount > 0
                ? Mathf.Max(holdTime, style.TravelSec) : holdTime;
            tracerFrom[poolIndex] = from;
            tracerTo[poolIndex] = to;
            tracerStyles[poolIndex] = style;
            tracerHoldTotals[poolIndex] = effectiveHold;
            WeaponShotStyles.Apply(tr, glowPool[poolIndex], from, to,
                style, 0f);
            tracerPoolTimers[poolIndex] = effectiveHold;
            // Build #417: only a continuous beam counts
            // against the three-beams budget (build #462:
            // burst travel holds are not beams).
            beamTracerTimers[poolIndex] =
                style.Kind == ShotVisualKind.Beam
                    && effectiveHold > TracerLifetime
                    ? effectiveHold : 0f;
        }

        /// <summary>Flash one muzzle quad from the pool (build
        /// #232): same poolIndex as the tracer it belongs to.</summary>
        private void ShowMuzzleFlash(int poolIndex, Vector3 muzzlePos,
            ShotStyle style)
        {
            poolIndex %= TracerPoolSize;
            GameObject quad = flashPool[poolIndex];
            if (flashPoolMats[poolIndex] != null)
            {
                flashPoolMats[poolIndex].SetColor("_BaseColor",
                    style.Glow);
            }
            quad.transform.position = muzzlePos;
            // Build #461: this weapon's own muzzle-flash size.
            float fs = 0.6f * Mathf.Max(0.3f, style.Flash);
            quad.transform.localScale = new Vector3(fs, fs, fs);
            quad.SetActive(true);
            flashPoolTimers[poolIndex] = FlashLifetime;
        }
    }
}
