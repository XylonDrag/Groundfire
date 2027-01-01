// RaiderAI.cs — Groundfire (Android-only vertical slice)
// Enemy AI for a raider vehicle built by VehicleBuilder (isRaider = true).
// State machine: Patrol -> Chase -> Attack -> Flee -> Dead.
// Android scope (DESIGN.md, scope change 2026-11-27): this script reads NO
// input (AI only), contains NO platform checks, NO desktop key hints and
// NO #if UNITY_ANDROID / #if UNITY_EDITOR branches. Touch controls are the
// primary input path and live entirely in MobileControls + InputProvider;
// the AI is input-agnostic by design.
//
// Weapon note: VehicleWeapon (DESIGN.md section 2) is a player weapon — it
// aims at the camera-forward crosshair point and fires from
// InputProvider.Fire, and section 10 defines NO AI fire method for it.
// It therefore does NOT support AI use as specified, so this script uses
// a small AI fire path with the SAME hitscan parameters (GoF2 range
// 2700 m — the stock Light MG / GoF2 starter gun Nirai Impulse EX 1,
// VehicleWeapon.DefaultRange; damage falloff x0.6 beyond the range —
// falloff never binds, since the raycast stops at the range — Light
// MG 3 dmg, 8 shots/s during a burst; Vex uses Mammoth Cannon
// numbers, 20 dmg, ~1.2 shots/s). 2026-11-30 (Jesse,
// "Yes 400-600"): NPC fire at the player is capped at 100 m —
// 500 m (the midpoint of 400–600 m) was still beyond visual
// range on a phone (Jesse: "still getting shot at from long
// range"), and the 250 m tightening was still too far (Jesse
// 2026-11-30 23:00: "The attack range from hostile npcs is
// still too far"). 2026-12-02 (Jesse): the 100 m cap was still
// too far — "Change the 100 meter shots to 10 meters. From the
// NPCs." The fire chain was capped at 10 m, then the same day
// (Jesse): "change the primary shooting range of the NPCs to
// 20 meters." The fire chain (AttackRange, WeaponRange,
// FalloffDistance) is all 20 m and AttackExitRange is 22 m
// (20 + 10% hysteresis); acquire (DetectionRange 2700 m) and
// the chase-persistence gate (ChaseLoseRange 2970 m) are NOT
// capped, so a raider still approaches from far and arrives
// visibly before the first shot lands. DesiredMin/DesiredMax are NOT
// weapon ranges — they are the close-quarters dogfight band held while
// strafing (GoF2 publishes no equivalent), so they stay 25 m / 40 m:
// the raider opens fire at 20 m and closes to the band while firing.
// If W2 later adds a VehicleWeapon.FireAt(Vector3) method, the fire call
// in FireOnce() is the single place to switch over to it.
//
// Health note: section 10 defines VehicleController.Health (via
// VehicleHealth) but NO API to set a raider's max HP, and the raider
// needs the NPC hull hierarchy (NpcAI.HullForNpcVehicle — the Duster
// and the Mammoth have no source-game hull, so both land on the 3000
// fallback). RaiderAI therefore owns the raider's tracked HP and
// syncs damage dealt through the controller by polling the delta of
// VehicleController.Health each frame. Direct damage must use ONE
// path only: either the player's weapon calls
// VehicleController.ApplyDamage on the raider (polled here) OR it
// calls RaiderAI.ApplyDamage directly — never both for the same
// hit, or the damage is counted twice. See DEVIATIONS.md.
// 2026-11-30 (Jesse): raiders carry shield + armour pools at the
// NPC fractions of max hull (NpcAI.NpcShieldFraction /
// NpcAI.NpcArmourFraction), so damage drains shield -> armour ->
// hull exactly like the player. Both damage paths share the pools
// on the VehicleHealth component: controller hits drain them inside
// ApplyDamage, direct hits drain them in RaiderAI.ApplyDamage
// before the overflow reaches the hull (build #43: the overflow
// goes through health.ApplyDamageToHull and is mirrored into the
// tracked HP in the same call — the old code subtracted it from
// currentHealth only, so the health bars, which read
// health.Health, never moved from defender hits).

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public enum RaiderState
    {
        Patrol,
        Chase,
        Attack,
        Flee,
        Dead
    }

    public class RaiderAI : MonoBehaviour
    {
        // Raider config (DESIGN.md section 7).
        private const float NormalTopSpeed = 30f;
        private const float NormalTurnRateRad = 1.6f;
        private const float NormalDamagePerShot = 3f; // 2026-11-30 (Jesse): halved from 6
        private const float NormalShotInterval = 0.125f; // 8 shots/s
        private const float PatrolSpeed = 15f;
        private const float VexTopSpeed = 22f; // Mammoth table top speed
        private const float VexTurnRateRad = 0.9f; // Mammoth table turn rate
        private const float VexDamagePerShot = 20f; // Mammoth Cannon, 2026-11-30 (Jesse): halved from 40
        private const float VexShotInterval = 0.8f; // ~1.2 shots/s

        // 2026-11-30 (Jesse, "Yes 400-600"): NPC FIRE AT THE
        // PLAYER is capped at 100 m — 500 m (the midpoint of
        // 400–600 m) was still beyond visual range on a phone, so
        // a raider firing from 300–500 m was invisible (Jesse:
        // "still getting shot at from long range"); the 250 m
        // tightening was still too far (Jesse 2026-11-30 23:00:
        // "The attack range from hostile npcs is still too far").
        // 2026-12-02 (Jesse): the 100 m cap was still too far —
        // "Change the 100 meter shots to 10 meters. From the
        // NPCs." The chain was capped at 10 m, then the same day
        // (Jesse): "change the primary shooting range of the NPCs
        // to 20 meters." Fire decision (AttackRange), raycast
        // (WeaponRange) and falloff (FalloffDistance) are all 20 m;
        // AttackExitRange is 22 m (20 + 10% hysteresis) — the
        // range at which a raider drops back to Chase, never a
        // firing range.
        // ChaseLoseRange DELIBERATELY stays 2970 m: it is the
        // chase-persistence gate in UpdateChase, not a firing
        // range — capping it at 550 m would make a raider that
        // acquires at DetectionRange (2700 m) drop the chase on
        // the next frame and never approach. DetectionRange stays
        // 2700 m so raiders still approach from far and arrive
        // visibly before the first shot lands.
        //
        // 2026-12-02 (build #48, Jesse — NPCs clustered on the
        // player): ground raiders strafed the same 25–40 m ring in
        // lockstep (all strafeDirection +1, strafeTimer 0, flipping
        // every 2.5 s together) and chased the player's exact
        // position, so a group piled onto one point. Separation
        // (NpcAI.SeparationOffset — one implementation shared by
        // both populations, 25 m) now steers every raider around
        // other NPCs/raiders, and the strafe phase is randomised
        // per raider on entering Attack. Fire range, damage and
        // the 3-hit rule are untouched.
        private const float DetectionRange = 2700f;
        private const float ChaseLoseRange = 2970f;
        private const float AttackRange = 20f;
        private const float AttackExitRange = 22f;
        // HostileAggression416 (Jesse 2026-12-19): outlaw/
        // pirate band inside weapon range (was 25-40 m —
        // minimum beyond the 20 m range).
        private const float DesiredMinRange = 9f;
        private const float DesiredMaxRange = 16f;
        private const float FleeHealthFraction = 0.2f;
        private const float FleeDuration = 5f;
        private const float DespawnDistance = 300f;
        private const float BurstOnTime = 0.5f;
        private const float BurstOffTime = 0.5f; // HostileAggression416: was 1.0
        private const float WeaponRange = 20f;
        private const float FalloffDistance = 20f; // Dead falloff
        // (2026-11-30, player-fire cap): with a 20 m raycast the
        // falloff can never trigger — set to 20 m so the number
        // agrees with the rest of the chain, not left at 2700 m.
        private const float FalloffMultiplier = 0.6f;
        // 2026-12-01 (Jesse): raiders do NOT auto-lock the player.
        // Shots are aimed at the player's predicted position (lead
        // by shot travel time = distance / ProjectileSpeed) inside
        // an error cone, and the hit is resolved when the shot would
        // arrive — so a player driving straight is hit and a player
        // who jinks is missed. At 20 m the travel time is 0.07 s,
        // so the lead on a 48 m/s target is 3.2 m.
        private const float ProjectileSpeed = 300f; // m/s, nominal shot speed for the lead
        private const float MaxAimErrorDeg = 1.5f; // half-angle error cone on every shot

        /// <summary>One shot in flight: the line is fixed at fire
        /// time and the hit is resolved when the shot would arrive
        /// (arriveTime), so the lead is real — the player must still
        /// be on the line then. Resolved by ResolvePendingShots()
        /// from Update().</summary>
        private struct PendingShot
        {
            public Vector3 origin;
            public Vector3 direction;
            public float arriveTime;
            public float range;
        }
        private readonly List<PendingShot> pendingShots = new List<PendingShot>();
        private const float StrafeFlipInterval = 2.5f;
        private const float WaypointRadius = 40f;
        private const float WaypointReachDistance = 6f;
        private const float WorldHalfSize = 980f;
        private const float GroundSampleStep = 1f;

        // Build #413 (Jesse 2026-12-18): the bounty paid for
        // destroying an outlaw — shown in the toast on every
        // kill (see Die). Amount unchanged.
        private const int KillRewardCredits = 150;
        private const float ScrapDropChance = 0.25f;
        private const int ScrapDropMin = 2;
        private const int ScrapDropMax = 4; // Random.Range int max is exclusive
        private const int ScrapFallbackCredits = 20;

        [SerializeField] private float topSpeed = NormalTopSpeed;
        [SerializeField] private float turnRateDeg = NormalTurnRateRad * Mathf.Rad2Deg;
        [SerializeField] private float damagePerShot = NormalDamagePerShot;
        [SerializeField] private float shotInterval = NormalShotInterval;

        private VehicleController vehicleController;
        private VehicleController playerController;
        private VehicleHealth health;
        private Transform playerTransform;
        private Transform muzzleTransform;
        private LineRenderer tracer;
        private Material tracerMaterial;
        private Renderer muzzleFlashRenderer;
        private GameObject muzzleFlashObject;

        private Vector3 spawnPoint;
        private Vector3[] patrolWaypoints = new Vector3[4];
        private int currentWaypointIndex;
        private Vector3 groundNormal = Vector3.up;

        private float headingDeg;
        private float currentSpeed;
        private float currentHealth = NpcAI.FallbackHull;
        private float lastControllerHealth = -1f;
        private float burstTimer;
        private float shotTimer;
        private float strafeTimer;
        private float strafeDirection = 1f;
        // Build #449 (Jesse): ground raider drive-by passes —
        // past/around the user in strategic passes, like NpcAI
        // ground hostiles, instead of the strafe ring.
        private enum PassPhase { Approach, Pass, Break, Reposition }
        private bool passActive;
        private PassPhase passPhase;
        private Vector3 passDirection;
        private Vector3 passPerp;
        private float passLateral;
        private Vector3 repositionPoint;
        private float lastPassSide;
        private const float PassLateralMin = 7f;
        private const float PassLateralMax = 13f;
        private const float PassOvershoot = 55f;
        private const float PassBreakAlong = 28f;
        private const float PassBreakDistance = 75f;
        private const float RepositionMin = 50f;
        private const float RepositionMax = 80f;
        private const float RepositionReach = 16f;
        private const float PassFireConeDeg = 40f;
        private float loseSightTimer;
        private float fleeTimer;
        private float reacquireTimer;
        private float tracerTimer;
        private float flashTimer;
        // Build #462: burst-train travel state.
        private Vector3 tracerFrom;
        private Vector3 tracerTo;
        private ShotStyle tracerStyle;
        private float tracerHold;
        private bool hasFled;
        private bool isDead;
        private bool isSetup;

        // Reused per-frame state — no allocations in Update (mobile budget).
        private RaycastHit losHit;
        private RaycastHit shotHit;

        public RaiderState CurrentState { get; private set; }

        // Build #415: EMP/Ion disable timer + carried cargo.
        private float empDisableTimer;
        public float EmpDisabledRemaining
        {
            get { return empDisableTimer; }
        }
        public void ApplyEmpDisable(float seconds)
        {
            bool wasDisabled = empDisableTimer > 0f;
            empDisableTimer = Mathf.Max(empDisableTimer, seconds);
            // Build #466 (Jesse): a disabled raider drops its
            // carried cargo for the tractor beam, same as a
            // destroyed one — once per raider.
            if (!wasDisabled && empDisableTimer > 0f)
            {
                DropCarriedCargo();
            }
        }
        private NpcCargoDrop.CargoLoad carriedCargo;
        private bool cargoRolled;
        private bool cargoDropped;

        /// <summary>Build #466: float the carried cargo at
        /// this raider's position for the tractor beam.
        /// Called on death (Die) and on EMP/Ion disable
        /// (ApplyEmpDisable); the first call wins.</summary>
        private void DropCarriedCargo()
        {
            if (cargoDropped)
            {
                return;
            }
            cargoDropped = true;
            if (!cargoRolled)
            {
                carriedCargo = NpcCargoDrop.RollCargo();
                cargoRolled = true;
            }
            NpcCargoDrop.SpawnAt(transform.position, carriedCargo);
        }
        public float CurrentHealth { get { return currentHealth; } }
        public float MaxHealth { get; private set; }
        public bool IsVex { get; private set; }
        public int SpawnPointIndex { get; private set; }

        /// <summary>
        /// 2026-11-30 (item 8): which faction this ground raider
        /// flies for — Pirates by default (Vex's Rustjackals are the
        /// Dustlands Pirate chapter, see FactionData). RaiderSpawner
        /// never sets it (it builds Dusters with no faction call),
        /// so the default stands unless a later spawner overrides it
        /// via SetFaction. Used for the kill-standing rule in Die()
        /// and as the defend target's identity for allied NPCs.
        /// </summary>
        public FactionId Faction { get; private set; }

        public void SetFaction(FactionId faction)
        {
            Faction = faction;
        }

        private void Awake()
        {
            vehicleController = GetComponent<VehicleController>();
            WorldData.OnOriginShifted += OnOriginShifted407;
            health = GetComponent<VehicleHealth>();
            MaxHealth = NpcAI.FallbackHull;
            SpawnPointIndex = -1;
            Faction = FactionId.Pirates;
            CurrentState = RaiderState.Patrol;
            FindMuzzle();
            BuildTracer();
            BuildMuzzleFlash();
            // 2026-12-01 (Jesse): health bars under the raider —
            // same as NpcAI; Unregister in OnDestroy.
            NpcHealthBars.Register(this);
        }

        // Build #407 / v399 (Jesse: floating-origin relayout):
        // cached render positions ride the origin shift.
        private void OnOriginShifted407(float deltaX)
        {
            spawnPoint.x += deltaX;
            if (patrolWaypoints != null)
            {
                for (int i = 0; i < patrolWaypoints.Length; i++)
                {
                    patrolWaypoints[i].x += deltaX;
                }
            }
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
            NpcHealthBars.Unregister(this);
        }

        private void Start()
        {
            if (!isSetup)
            {
                Setup(transform.position, -1, false, NpcAI.FallbackHull);
            }

            headingDeg = transform.eulerAngles.y;
            AcquirePlayer();
            if (vehicleController != null)
            {
                lastControllerHealth = vehicleController.Health;
            }
        }

        /// <summary>
        /// Called by RaiderSpawner right after VehicleBuilder.BuildVehicle.
        /// Must be called before the first Update runs (Start guards this).
        /// </summary>
        public void Setup(Vector3 spawn, int spawnPointIndex, bool isVex, float maxHealth)
        {
            spawnPoint = spawn;
            SpawnPointIndex = spawnPointIndex;
            IsVex = isVex;
            MaxHealth = maxHealth > 0f ? maxHealth : NpcAI.FallbackHull;
            currentHealth = MaxHealth;
            isSetup = true;

            if (isVex)
            {
                topSpeed = VexTopSpeed;
                turnRateDeg = VexTurnRateRad * Mathf.Rad2Deg;
                damagePerShot = VexDamagePerShot;
                shotInterval = VexShotInterval;
            }
            else
            {
                topSpeed = NormalTopSpeed;
                turnRateDeg = NormalTurnRateRad * Mathf.Rad2Deg;
                damagePerShot = NormalDamagePerShot;
                shotInterval = NormalShotInterval;
            }

            GeneratePatrolWaypoints();
            headingDeg = transform.eulerAngles.y;
            CurrentState = RaiderState.Patrol;

            // W6 integration fix — Vex HP + double-drive (both found in
            // the integration review, both would break story mission 6):
            // 1) VehicleBuilder always builds raiders on RaiderData
            // (max HP 60), so Vex's tracked HP could never be reached:
            // VehicleHealth hit 0 after 60 damage, set Destroyed, and
            // ignored all further damage while RaiderAI still tracked
            // HP — Vex became immobile and unkillable. Sync the
            // health component AND the controller data to this raider's
            // real max HP (the NPC hull hierarchy — 3000 fallback for
            // the Duster and the Mammoth, both with no source-game
            // hull). 2) RaiderAI moves the transform directly
            // (MoveInDirection) while VehicleController.Update would
            // ALSO drive it from the player's InputProvider input —
            // disable the controller so the AI is the only driver.
            // Health / ApplyDamage still work while the component is
            // disabled (they are plain methods), and a disabled
            // controller's Start never runs, so nothing can clobber
            // the max HP set here.
            if (vehicleController != null)
            {
                VehicleData baseData = vehicleController.Data ?? VehicleData.RaiderData();
                VehicleData tuned = new VehicleData(baseData.Id, baseData.DisplayName,
                    baseData.Price, topSpeed, baseData.Accel,
                    turnRateDeg * Mathf.Deg2Rad, MaxHealth, baseData.CargoCapacity,
                    baseData.WeaponName, baseData.WeaponDamage, baseData.WeaponFireRate);
                vehicleController.SetData(tuned);
                if (health == null)
                {
                    health = vehicleController.GetComponent<VehicleHealth>();
                }
                if (health != null)
                {
                    health.SetMaxHealth(MaxHealth, true);
                    // NPC pools (2026-11-30, Jesse): shield + armour
                    // at the NPC fractions of max hull — same as
                    // NpcAI. Set AFTER SetMaxHealth (which re-syncs
                    // pools from the controller data — 0 for raiders).
                    health.SetPools(MaxHealth * NpcAI.NpcShieldFraction,
                        MaxHealth * NpcAI.NpcArmourFraction, true);
                }
                // Build #43 (2026-12-02, Jesse): raiders are built
                // with BuildVehicle(id, true), so the controller, the
                // health component and the weapon all arrive flagged
                // as the player — unlike NpcAI.Setup and the police
                // build, which clear them. A raider flagged IsPlayer
                // makes VehicleHealth call GameManager.RespawnPlayer()
                // when its hull hits 0, applies the player's hull
                // regen to it, and plays its gunfire at full player
                // volume (plus the fly/boost edge tracking in
                // AudioManager). Raiders are NPCs: clear all three,
                // same as NpcAI.Setup. (VehicleHealth's own doc says
                // IsPlayer is "True for the player vehicle; false for
                // raiders.")
                vehicleController.IsPlayerVehicle = false;
                if (health != null)
                {
                    health.IsPlayer = false;
                }
                VehicleWeapon weapon = GetComponent<VehicleWeapon>();
                if (weapon != null)
                {
                    weapon.IsPlayerControlled = false;
                }
                vehicleController.enabled = false;
            }
        }

        // 2026-12-06 (build #191 — Jesse: NPCs visible in every
        // dark place): dark-glow state. RaiderAI is NOT an NpcAI
        // (separate MonoBehaviour), so this mirrors NpcAI's block
        // — same helper, same toggle. Raiders are Terran-only
        // (RaiderSpawner is a single global singleton, Terran
        // spawn), so the toggle follows the Terran day/night cycle.
        private Material[] darkGlowMaterials;
        private bool darkGlowOn;
        private float darkGlowTimer;
        // Jesse 2026-12-25: throttle for the hostile-
        // stays-visible-while-player-stealthed guard.
        private float hostileVisibleTimer;
        // Jesse 2026-12-28: cloak search -- a hostile that was
        // chasing/attacking when the player cloaked stays in
        // the area and makes random search drive-bys around the last-known position instead of
        // dropping to its Wander loop, whose patrol waypoints far away -- driving
        // off to them is what made raiders appear to
        // disappear the moment the player cloaked. No firing while searching
        // (UpdateFiring's cloak gate is unchanged); the search
        // radius widens the longer the cloak holds.
        private bool cloakSearchActive;
        private Vector3 cloakSearchCentre;
        private Vector3 cloakSearchTarget;
        private float cloakSearchTimer;
        private float cloakSearchElapsed;

        /// <summary>
        /// 2026-12-06 (build #191): apply the dark glow for this
        /// raider's world — clones the textured hull materials
        /// and sets the initial state from the darkness rule
        /// (a planet raider glows only in the night segment).
        /// Call once, right after Setup.
        /// </summary>
        public void ApplyDarkGlow(WorldId world)
        {
            darkGlowOn = NpcDarkGlow.IsDark(world, false, false, false);
            darkGlowMaterials = NpcDarkGlow.CloneGlowMaterials(gameObject, world, darkGlowOn);
            darkGlowTimer = UnityEngine.Random.Range(0f, 1f);
        }

        /// <summary>
        /// 2026-12-06 (build #191): ~1 Hz staggered toggle — a
        /// raider's glow follows the day/night cycle (on at night,
        /// off by day). Staggered by a random phase per raider so
        /// the population never flips on one frame.
        /// </summary>
        private void UpdateDarkGlowTick(float dt)
        {
            if (darkGlowMaterials == null || darkGlowMaterials.Length == 0)
            {
                return;
            }
            darkGlowTimer -= dt;
            if (darkGlowTimer > 0f)
            {
                return;
            }
            darkGlowTimer = 1f;
            bool dark = NpcDarkGlow.IsDark(WorldId.Terran, false, false, false);
            if (dark != darkGlowOn)
            {
                darkGlowOn = dark;
                NpcDarkGlow.SetGlow(darkGlowMaterials, dark);
            }
        }

        /// <summary>
        /// Direct damage path (defender hits only — the player's own
        /// weapons go through VehicleController.ApplyDamage and are
        /// polled in SyncHealthFromController). Use this OR
        /// VehicleController.ApplyDamage on the raider for a given hit
        /// — never both (see header note). Drains the shield, then
        /// the armour pool, exactly like ApplyDamage does — only the
        /// overflow reaches the hull, and it goes through
        /// health.ApplyDamageToHull (build #43: the old code put the
        /// overflow on this class's own currentHealth, so the health
        /// bars — which read health.Health — never moved from
        /// defender hits and the two stores diverged). currentHealth
        /// is re-mirrored from health.Health in the same call (and
        /// lastControllerHealth re-seated, so the Update poll never
        /// double-counts it), so thresholds still fire
        /// synchronously, as before.
        /// </summary>
        public void ApplyDamage(float amount)
        {
            if (isDead || amount <= 0f)
            {
                return;
            }

            float overflow = amount;
            if (health != null)
            {
                overflow = health.DrainShieldPool(overflow);
                overflow = health.DrainArmourPool(overflow);
            }
            // Build #43 (2026-12-02, Jesse): VehicleHealth is the
            // single source of truth for NPC health — the bars read
            // health.Health, and every player-weapon hit already
            // lands there through health.ApplyDamage. The overflow
            // goes through ApplyDamageToHull (same drain order, same
            // amounts as before; OnHit/OnDamaged have no subscribers
            // on a raider's health, and the IsPlayer branch in
            // DamageHull cannot fire now that Setup clears the flag),
            // then currentHealth is re-mirrored from the shared
            // store in the same call. health == null keeps the old
            // direct subtraction as a fallback.
            if (health != null)
            {
                if (overflow > 0f)
                {
                    health.ApplyDamageToHull(overflow);
                }
                currentHealth = health.Health;
                lastControllerHealth = health.Health;
            }
            else
            {
                currentHealth -= overflow;
            }
            CheckHealthThresholds();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            // Laser shots never linger (Jesse 2026-12-25):
            // decay the tracer/flash before every early
            // return below (dead wreck, EMP, boss), so a
            // previous shot cannot freeze on screen in
            // space while its shooter is in one of those
            // states.
            if (dt > 0f)
            {
                DecayEffects(dt);
            }
            if (isDead || dt <= 0f)
            {
                return;
            }
            EnsureVisibleWhilePlayerCloaked(dt);
            // Build #415: EMP/Ion disabled — frozen, no fire.
            if (empDisableTimer > 0f)
            {
                empDisableTimer -= dt;
                ResolvePendingShots();
                HangarView.KeepOutsideHangar(transform, false);
                return;
            }
            // Build #415: equipped faction Signature (incl.
            // Void in Void space/planet) — do not attack.
            if (EquipmentEffects.SignatureSuppresses(Faction)
                && (CurrentState == RaiderState.Chase
                    || CurrentState == RaiderState.Attack))
            {
                CurrentState = RaiderState.Patrol;
            }

            if (playerTransform == null)
            {
                reacquireTimer -= dt;
                if (reacquireTimer <= 0f)
                {
                    reacquireTimer = 1f;
                    AcquirePlayer();
                }
            }

            SyncHealthFromController();
            if (isDead)
            {
                return;
            }
            UpdateDarkGlowTick(dt);

            ResolvePendingShots();

            float playerDistance = playerTransform != null
                ? FlatDistance(transform.position, playerTransform.position)
                : float.MaxValue;

            switch (CurrentState)
            {
                case RaiderState.Patrol:
                    UpdatePatrol(dt, playerDistance);
                    break;
                case RaiderState.Chase:
                    UpdateChase(dt, playerDistance);
                    break;
                case RaiderState.Attack:
                    UpdateAttack(dt, playerDistance);
                    break;
                case RaiderState.Flee:
                    UpdateFlee(dt, playerDistance);
                    break;
            }

            // Build #416 (Jesse): never inside the hangar while
            // the user is docked — outside only.
            HangarView.KeepOutsideHangar(transform, false);
        }

        // Jesse 2026-12-25: hostile NPCs (raiders are always
        // hostile) stay visible when the player goes into
        // stealth -- they must not go invisible. Cloak still
        // breaks their chase/attack (they drop to Patrol and
        // stop firing, as before); only their visibility is
        // protected: while the player is cloaked, the
        // raider's renderers are forced back on (tracers
        // excluded -- their own decay owns
        // LineRenderer.enabled). Throttled to 4x/s.
        private void EnsureVisibleWhilePlayerCloaked(float dt)
        {
            if (isDead || playerController == null
                || !playerController.IsCloaked)
            {
                return;
            }
            hostileVisibleTimer -= dt;
            if (hostileVisibleTimer > 0f)
            {
                return;
            }
            hostileVisibleTimer = 0.25f;
            Renderer[] renderers =
                GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r != null && !(r is LineRenderer)
                    && !r.enabled)
                {
                    r.enabled = true;
                }
            }
        }

        private void UpdatePatrol(float dt, float playerDistance)
        {
            // Jesse 2026-12-28: cloak search (see the
            // cloakSearch fields) -- a raider stays in the area
            // and makes random search drive-bys around the
            // player's last-known position while cloaked; it
            // does not drive off to its patrol waypoints and
            // does not attack. Uncloaking clears the search
            // and the aggro check below re-engages as before.
            if (playerController != null
                && playerController.IsCloaked
                && playerTransform != null)
            {
                UpdateCloakSearch(dt);
                return;
            }
            cloakSearchActive = false;
            // 2026-12-01 (Jesse): stealth cloak — a cloaked player
            // cannot be acquired: stay patrolling while the player
            // is invisible (same as the NpcAI chase/attack gates).
            // Enemy pursuit (Jesse 2026-12-25): raiders aggro
            // from any distance / environment, not only inside
            // DetectionRange.
            if (playerTransform != null
                && !EquipmentEffects.SignatureSuppresses(Faction)
                && (playerController == null || !playerController.IsCloaked))
            {
                CurrentState = RaiderState.Chase;
                return;
            }

            Vector3 waypoint = patrolWaypoints[currentWaypointIndex];
            if (FlatDistance(transform.position, waypoint) <= WaypointReachDistance)
            {
                currentWaypointIndex = (currentWaypointIndex + 1) % patrolWaypoints.Length;
                waypoint = patrolWaypoints[currentWaypointIndex];
            }

            Vector3 toWaypoint = waypoint - transform.position;
            toWaypoint.y = 0f;
            // 2026-12-02 (build #48): separation + yield — two
            // raiders meeting at a shared patrol waypoint steer
            // around each other instead of driving through the
            // same point.
            float speedFactor;
            Vector3 dir = NpcAI.SeparateGroundMove(transform.position, this,
                toWaypoint.normalized, toWaypoint.normalized, out speedFactor);
            MoveInDirection(dir, PatrolSpeed * speedFactor, dt, true);
        }

        // Jesse 2026-12-28: cloak search movement -- random
        // drive-by lanes past the last-known position (the
        // centre is fixed when the search begins; the raider
        // does not track the cloaked player), widening the
        // longer the cloak holds. No firing while searching.
        private void UpdateCloakSearch(float dt)
        {
            passActive = false;
            if (!cloakSearchActive)
            {
                cloakSearchActive = true;
                cloakSearchCentre = playerTransform.position;
                cloakSearchElapsed = 0f;
                PickCloakSearchTarget();
            }
            cloakSearchElapsed += dt;
            cloakSearchTimer -= dt;
            if (cloakSearchTimer <= 0f
                || FlatDistance(transform.position,
                    cloakSearchTarget) < 14f)
            {
                PickCloakSearchTarget();
            }
            Vector3 flatToTarget = cloakSearchTarget
                - transform.position;
            flatToTarget.y = 0f;
            if (flatToTarget.sqrMagnitude < 0.01f)
            {
                return;
            }
            float speedFactor;
            Vector3 dir = NpcAI.SeparateGroundMove(
                transform.position, this,
                flatToTarget.normalized, flatToTarget.normalized,
                out speedFactor);
            MoveInDirection(dir, topSpeed * 0.85f * speedFactor,
                dt, true);
        }

        private void PickCloakSearchTarget()
        {
            float radius = Mathf.Lerp(45f, 110f,
                Mathf.Clamp01(cloakSearchElapsed / 25f));
            float angle = UnityEngine.Random.Range(0f,
                Mathf.PI * 2f);
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f,
                Mathf.Sin(angle));
            Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
            float lane = UnityEngine.Random.Range(-35f, 35f);
            Vector3 target = cloakSearchCentre
                + dir * UnityEngine.Random.Range(
                    radius * 0.6f, radius)
                + perp * lane;
            target.y = cloakSearchCentre.y;
            cloakSearchTarget = target;
            float legDistance = FlatDistance(transform.position,
                target);
            float legSpeed = Mathf.Max(topSpeed * 0.85f, 1f);
            cloakSearchTimer = Mathf.Clamp(
                legDistance / legSpeed + 3f, 5f, 20f);
        }

        private void UpdateChase(float dt, float playerDistance)
        {
            if (playerTransform == null)
            {
                CurrentState = RaiderState.Patrol;
                return;
            }

            // 2026-12-01 (Jesse): stealth cloak — a cloaked player
            // cannot be chased: drop back to the patrol loop. When
            // the cloak ends, the patrol aggro check re-engages if
            // the player is still in range. No standing change.
            if (playerController != null && playerController.IsCloaked)
            {
                CurrentState = RaiderState.Patrol;
                return;
            }

            // Enemy pursuit (Jesse 2026-12-25): no chase-lose
            // range -- a raider never drops the chase for
            // distance, sky, space or sea.

            if (playerDistance <= AttackRange && HasLineOfSight())
            {
                CurrentState = RaiderState.Attack;
                burstTimer = 0f;
                shotTimer = 0f;
                BeginPass();
                // Ground raiders keep the shared strafe side (+1)
                // and the shared flip timing on purpose (2026-12-02,
                // build #48 — see NpcAI.UpdateChase): desynced flips
                // would make the group cross head-on through the
                // same ring. Spreading comes from separation + yield.
                return;
            }

            Vector3 toPlayer = playerTransform.position - transform.position;
            toPlayer.y = 0f;
            // 2026-12-02 (build #48): separation + yield — a raider
            // steers around other NPCs/raiders instead of converging
            // on the player's exact position with the rest of the
            // pack.
            float speedFactor;
            if (playerDistance < DesiredMinRange)
            {
                // Too close: back off instead of ramming the player.
                Vector3 dir = NpcAI.SeparateGroundMove(transform.position, this,
                    -toPlayer.normalized, toPlayer.normalized, out speedFactor);
                MoveInDirection(dir, topSpeed * 0.5f * speedFactor, dt, true);
            }
            else
            {
                Vector3 dir = NpcAI.SeparateGroundMove(transform.position, this,
                    toPlayer.normalized, toPlayer.normalized, out speedFactor);
                MoveInDirection(dir, topSpeed * speedFactor, dt, true);
            }
        }

        private void UpdateAttack(float dt, float playerDistance)
        {
            if (playerTransform == null)
            {
                CurrentState = RaiderState.Patrol;
                return;
            }

            // 2026-12-01 (Jesse): stealth cloak — a cloaked player
            // cannot be attacked: drop back to the patrol loop (same
            // as the Chase gate above). No standing change.
            if (playerController != null && playerController.IsCloaked)
            {
                CurrentState = RaiderState.Patrol;
                return;
            }

            // Build #449 (Jesse): drive-by passes past/around
            // the user. Committed run — no 22 m exit mid-pass.
            bool hasSight = HasLineOfSight();
            if (hasSight)
            {
                loseSightTimer = 0f;
            }
            else
            {
                loseSightTimer += dt;
            }
            if (!passActive)
            {
                if (playerDistance > AttackExitRange || loseSightTimer > 1f)
                {
                    CurrentState = RaiderState.Chase;
                    return;
                }
                BeginPass();
            }

            Vector3 playerPos = playerTransform.position;
            Vector3 flatToPlayer = new Vector3(
                playerPos.x - transform.position.x, 0f,
                playerPos.z - transform.position.z);
            float flatDist = flatToPlayer.magnitude;

            Vector3 aim;
            switch (passPhase)
            {
                case PassPhase.Break:
                    aim = PassAimPoint(PassBreakDistance, 0f);
                    if (flatDist > PassBreakDistance * 0.8f
                        || FlatDistance(transform.position, aim) < 18f)
                    {
                        PickRepositionPoint();
                        passPhase = PassPhase.Reposition;
                        aim = repositionPoint;
                    }
                    break;
                case PassPhase.Reposition:
                    aim = repositionPoint;
                    if (FlatDistance(transform.position, aim) < RepositionReach)
                    {
                        BeginPass();
                        aim = PassAimPoint(PassOvershoot, passLateral);
                    }
                    break;
                default:
                    aim = PassAimPoint(PassOvershoot, passLateral);
                    if (passPhase == PassPhase.Approach && flatDist <= 70f)
                    {
                        passPhase = PassPhase.Pass;
                    }
                    if (passPhase == PassPhase.Pass && flatDist > 0.01f)
                    {
                        float along = Vector3.Dot(
                            new Vector3(transform.position.x - playerPos.x, 0f,
                                transform.position.z - playerPos.z),
                            passDirection);
                        if (along > PassBreakAlong)
                        {
                            passPhase = PassPhase.Break;
                            aim = PassAimPoint(PassBreakDistance, 0f);
                        }
                    }
                    break;
            }

            Vector3 toAim = aim - transform.position;
            toAim.y = 0f;
            if (toAim.sqrMagnitude > 0.01f)
            {
                float speedFactor;
                Vector3 moveDir = NpcAI.SeparateGroundMove(
                    transform.position, this, toAim.normalized,
                    flatDist > 0.01f ? flatToPlayer / flatDist
                        : toAim.normalized, out speedFactor);
                MoveInDirection(moveDir, topSpeed * speedFactor, dt, true);
            }

            bool canFire = false;
            if ((passPhase == PassPhase.Approach || passPhase == PassPhase.Pass)
                && hasSight && playerDistance <= WeaponRange
                && flatDist > 0.01f)
            {
                float angle = Vector3.Angle(ForwardFromHeading(),
                    flatToPlayer / flatDist);
                canFire = angle <= PassFireConeDeg;
            }
            UpdateFiring(dt, canFire);
        }

        private void BeginPass()
        {
            passActive = false;
            if (playerTransform == null)
            {
                return;
            }
            Vector3 toPlayerFlat = new Vector3(
                playerTransform.position.x - transform.position.x, 0f,
                playerTransform.position.z - transform.position.z);
            if (toPlayerFlat.sqrMagnitude < 0.01f)
            {
                toPlayerFlat = ForwardFromHeading();
            }
            toPlayerFlat.Normalize();
            passDirection = toPlayerFlat;
            passPerp = new Vector3(toPlayerFlat.z, 0f, -toPlayerFlat.x);
            float side = lastPassSide == 0f
                ? (UnityEngine.Random.value < 0.5f ? 1f : -1f)
                : -lastPassSide;
            lastPassSide = side;
            passLateral = UnityEngine.Random.Range(PassLateralMin, PassLateralMax)
                * side;
            passPhase = PassPhase.Approach;
            passActive = true;
        }

        private Vector3 PassAimPoint(float overshoot, float lateral)
        {
            Vector3 playerPos = playerTransform.position;
            Vector3 aim = playerPos + passPerp * lateral
                + passDirection * overshoot;
            aim.x = Mathf.Clamp(aim.x, -WorldHalfSize, WorldHalfSize);
            aim.z = Mathf.Clamp(aim.z, -WorldHalfSize, WorldHalfSize);
            aim.y = playerPos.y;
            return aim;
        }

        private void PickRepositionPoint()
        {
            Vector3 playerPos = playerTransform.position;
            float bearing = Mathf.Atan2(
                transform.position.x - playerPos.x,
                transform.position.z - playerPos.z)
                + UnityEngine.Random.Range(2.0f, 4.2f)
                * (lastPassSide >= 0f ? 1f : -1f);
            float distance = UnityEngine.Random.Range(
                RepositionMin, RepositionMax);
            Vector3 point = playerPos + new Vector3(
                Mathf.Sin(bearing), 0f, Mathf.Cos(bearing)) * distance;
            point.x = Mathf.Clamp(point.x, -WorldHalfSize, WorldHalfSize);
            point.z = Mathf.Clamp(point.z, -WorldHalfSize, WorldHalfSize);
            point.y = playerPos.y;
            repositionPoint = point;
        }

        private void UpdateFlee(float dt, float playerDistance)
        {
            fleeTimer -= dt;

            // Enemy pursuit (Jesse 2026-12-25): a fleeing raider
            // no longer despawns at distance -- it flees once,
            // then comes back after the player.

            if (fleeTimer <= 0f)
            {
                // Flee only once per raider: HP stays below 20% after this,
                // so re-entering Flee immediately would loop forever.
                hasFled = true;
                // 2026-12-01 (Jesse): stealth cloak — a fleeing
                // raider never re-engages a cloaked player; it
                // patrols instead.
                CurrentState = playerTransform != null
                    && (playerController == null || !playerController.IsCloaked)
                    ? RaiderState.Chase
                    : RaiderState.Patrol;
                return;
            }

            if (playerTransform != null)
            {
                Vector3 away = transform.position - playerTransform.position;
                away.y = 0f;
                // Build #453: fleeing maneuvers around other
                // vehicles / structures too.
                float fleeSpeedFactor;
                Vector3 fleeDir = NpcAI.SeparateGroundMove(
                    transform.position, this, away.normalized,
                    away.normalized, out fleeSpeedFactor);
                MoveInDirection(fleeDir,
                    topSpeed * fleeSpeedFactor, dt, true);
            }
        }

        private void UpdateFiring(float dt, bool hasSight)
        {
            burstTimer += dt;
            float cycle = BurstOnTime + BurstOffTime;
            if (burstTimer >= cycle)
            {
                burstTimer -= cycle;
            }

            bool burstOn = burstTimer < BurstOnTime;
            if (!burstOn || !hasSight)
            {
                return;
            }

            shotTimer -= dt;
            if (shotTimer <= 0f)
            {
                shotTimer = shotInterval;
                FireOnce();
            }
        }

        private void FireOnce()
        {
            // 2026-11-30 (item 6): no firing while the garage is
            // open — the player is not attackable in the hangar.
            // The sibling VehicleHealth.ApplyDamage gate covers any
            // shot already in flight; normal behaviour resumes the
            // moment the garage closes.
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                return;
            }

            // 2026-12-01 (Jesse): no firing while the main menu is
            // showing — the world stays live behind the menu; raiders
            // must not shoot the parked player while the player is
            // on the menu.
            if (MainMenuUI.IsCreated && MainMenuUI.Instance.IsShowing)
            {
                return;
            }

            if (playerTransform == null || playerController == null)
            {
                return;
            }

            // 2026-12-01 (Jesse): stealth cloak — no firing at an
            // invisible player. Raiders / Vex only ever shoot the
            // player, so there is no defend branch to spare here
            // (unlike NpcAI). Shots already in flight resolve as
            // normal — same as the garage gate above.
            if (playerController.IsCloaked)
            {
                return;
            }

            Vector3 muzzlePos = MuzzlePosition();
            Vector3 aimPoint = playerTransform.position + Vector3.up * 1f;
            // 2026-12-01 (Jesse): no auto-lock — lead the player by
            // the shot travel time (distance / projectile speed) and
            // fire inside an error cone, so the miss distance scales
            // with range. A player driving straight is where the lead
            // says; a player who turns or brakes is not.
            float distance = Vector3.Distance(muzzlePos, aimPoint);
            float travelTime = distance / ProjectileSpeed;
            Vector3 leadPoint = aimPoint + playerController.Velocity * travelTime;
            Vector3 direction = AimedDirection(muzzlePos, leadPoint, MaxAimErrorDeg);

            Vector3 endPoint;
            bool hitSomething = Physics.Raycast(muzzlePos, direction, out shotHit, WeaponRange);
            if (hitSomething)
            {
                endPoint = shotHit.point;
            }
            else
            {
                endPoint = muzzlePos + direction * WeaponRange;
            }

            ShowTracer(muzzlePos, endPoint);
            ShowMuzzleFlash();
            // Build #416 (Jesse): raider fire was silent.
            AudioManager.PlayEnemyFire(VehicleId.Duster, muzzlePos);

            // 2026-12-01 (Jesse): no auto-lock — the shot is in
            // flight. Its hit is resolved when it would arrive
            // (ResolvePendingShots), against where the player is
            // THEN, so a player driving straight is hit and a player
            // who jinks is not. Blocked by terrain, a building, or
            // another raider short of the player: the shot dies at
            // the muzzle. A ray that hits nothing is a clear line —
            // the shot still flies.
            if (hitSomething && shotHit.collider != null && !IsPlayerHit(shotHit.transform))
            {
                return;
            }
            float distanceToPlayer = Vector3.Distance(muzzlePos, aimPoint);
            pendingShots.Add(new PendingShot
            {
                origin = muzzlePos,
                direction = direction,
                arriveTime = Time.time + distanceToPlayer / ProjectileSpeed,
                range = WeaponRange
            });
        }

        /// <summary>Aim direction from a muzzle at a lead point,
        /// perturbed by a random offset inside an error cone of
        /// maxErrorDeg half-angle (uniform in the disc, so the miss
        /// distance scales with range). The offset is perpendicular
        /// to the aim line, never along it.</summary>
        private static Vector3 AimedDirection(Vector3 muzzle, Vector3 leadPoint, float maxErrorDeg)
        {
            Vector3 toAim = leadPoint - muzzle;
            float distance = toAim.magnitude;
            if (distance < 0.01f)
            {
                return Vector3.forward;
            }
            Vector3 dir = toAim / distance;
            float errRadius = distance * Mathf.Tan(maxErrorDeg * Mathf.Deg2Rad);
            Vector3 perp = Vector3.Cross(dir, UnityEngine.Random.onUnitSphere);
            if (perp.sqrMagnitude < 0.001f)
            {
                perp = Vector3.Cross(dir, Vector3.up);
            }
            perp.Normalize();
            Vector3 perp2 = Vector3.Cross(dir, perp);
            float r = errRadius * Mathf.Sqrt(UnityEngine.Random.value);
            float theta = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 offset = (perp * Mathf.Cos(theta) + perp2 * Mathf.Sin(theta)) * r;
            return (toAim + offset).normalized;
        }

        /// <summary>Resolves shots in flight (2026-12-01, Jesse):
        /// each pending shot raycasts its fixed line when it would
        /// arrive. A player still on the line takes the same damage
        /// a direct hit used to deal (damagePerShot, same falloff);
        /// a player who turned, braked, or strafed off the line is
        /// missed. Called from Update() every frame. In-flight shots
        /// need no extra garage gate — VehicleHealth.ApplyDamage
        /// already early-returns for the player while the garage is
        /// open (12-item batch #6).</summary>
        private void ResolvePendingShots()
        {
            if (pendingShots.Count == 0)
            {
                return;
            }
            float now = Time.time;
            for (int i = pendingShots.Count - 1; i >= 0; i--)
            {
                PendingShot shot = pendingShots[i];
                if (now < shot.arriveTime)
                {
                    continue;
                }
                pendingShots.RemoveAt(i);
                if (playerController == null || playerTransform == null)
                {
                    continue;
                }
                RaycastHit hit;
                if (!Physics.Raycast(shot.origin, shot.direction, out hit, shot.range))
                {
                    continue;
                }
                if (hit.collider == null || !IsPlayerHit(hit.transform))
                {
                    continue;
                }
                float damage = damagePerShot;
                if (hit.distance > FalloffDistance)
                {
                    damage *= FalloffMultiplier;
                }
                playerController.ApplyDamage(damage);
                HUD hud = HUD.Instance;
                if (hud != null)
                {
                    hud.DamageFlash();
                }
            }
        }

        private bool HasLineOfSight()
        {
            if (playerTransform == null)
            {
                return false;
            }

            Vector3 eye = transform.position + Vector3.up * 2f;
            Vector3 target = playerTransform.position + Vector3.up * 1f;
            Vector3 toTarget = target - eye;
            float distance = toTarget.magnitude;
            if (distance < 0.01f)
            {
                return true;
            }

            if (!Physics.Raycast(eye, toTarget / distance, out losHit, distance))
            {
                return true;
            }

            // Our own vehicle is not cover.
            if (losHit.transform == transform || losHit.transform.IsChildOf(transform))
            {
                return true;
            }

            return IsPlayerHit(losHit.transform);
        }

        private bool IsPlayerHit(Transform hitTransform)
        {
            if (playerTransform == null || hitTransform == null)
            {
                return false;
            }

            return hitTransform == playerTransform || hitTransform.IsChildOf(playerTransform);
        }

        // Damage arriving through VehicleController.ApplyDamage (the
        // section 10 path) is observed here as a drop in Health, so the
        // raider's tracked HP follows it without needing a setter API.
        private void SyncHealthFromController()
        {
            if (vehicleController == null)
            {
                return;
            }

            float controllerHealth = vehicleController.Health;
            if (lastControllerHealth <= 0f)
            {
                lastControllerHealth = controllerHealth;
                return;
            }

            float delta = lastControllerHealth - controllerHealth;
            if (delta > 0.01f)
            {
                lastControllerHealth = controllerHealth;
                currentHealth -= delta;
                CheckHealthThresholds();
            }
            else if (controllerHealth > lastControllerHealth)
            {
                lastControllerHealth = controllerHealth;
            }
        }

        private void CheckHealthThresholds()
        {
            if (isDead)
            {
                return;
            }

            if (currentHealth <= 0f)
            {
                Die();
                return;
            }

            if (!hasFled && CurrentState != RaiderState.Flee
                && currentHealth < MaxHealth * FleeHealthFraction)
            {
                CurrentState = RaiderState.Flee;
                fleeTimer = FleeDuration;
            }
        }

        private void Die()
        {
            if (isDead)
            {
                return;
            }

            isDead = true;
            CurrentState = RaiderState.Dead;
            // The wreck burns on after Die (DestructionFX
            // defers the Destroy) — its last laser shot
            // must not hang on screen with it.
            ClearShotEffects();

            // Build #416 (Jesse): realistic destruction — fire,
            // secondary explosions, big final explosion, then
            // gone (Destroy deferred to DestructionFX). Colliders
            // off so the burning wreck cannot block or be shot.
            Collider[] wreckColliders =
                GetComponentsInChildren<Collider>();
            for (int i = 0; i < wreckColliders.Length; i++)
            {
                wreckColliders[i].enabled = false;
            }
            DestructionFX.Play(transform, false,
                () => Destroy(gameObject));

            // v663 (Jesse): bounty only if the user
            // themselves destroyed the hostile — a wingman /
            // defender / environment killing blow pays no
            // credits, no scrap and no bounty-mission credit.
            bool killedByPlayer = health != null
                && health.KilledByPlayer;
            MissionManager missionManager = MissionManager.Instance;
            if (killedByPlayer && missionManager != null)
            {
                // 2026-12-08 (build #296 — per-world missions):
                // the kill position gates which world's bounties
                // this counts toward (see OnRaiderKilled).
                missionManager.OnRaiderKilled(transform.position);
            }

            GameManager gameManager = GameManager.Instance;
            if (killedByPlayer && gameManager != null)
            {
                gameManager.AddCredits(KillRewardCredits);
            }

            string scrapNote = killedByPlayer
                ? GrantScrapDrop() : string.Empty;

            // Build #409 (Jesse 2026-12-18): carried cargo drop,
            // same rule as NpcAI.Die (NpcCargoDrop). Build
            // #466: a raider already disabled by EMP/Ion
            // dropped its cargo then — once only.
            DropCarriedCargo();

            // Build #413 (Jesse 2026-12-18): credits for
            // destroying a hostile outlaw continue, and every
            // kill displays the bounty received, amount
            // included. The scrap-salvage note rides the same
            // toast (it used to show first and be replaced
            // unseen by the kill toast).
            HUD hud = HUD.Instance;
            if (killedByPlayer && hud != null)
            {
                hud.ShowMessage(
                    "BOUNTY RECEIVED +" + KillRewardCredits
                    + " cr \u2014 outlaw destroyed" + scrapNote,
                    scrapNote.Length > 0 ? 4f : 3f);
            }

            RaiderSpawner spawner = RaiderSpawner.Instance;
            if (spawner != null)
            {
                spawner.OnRaiderDestroyed(this);
            }

            // 2026-11-30 (item 8): destroying a hostile ground
            // raider lowers standing with its faction (-2) and
            // raises it with that faction's enemies
            // (FactionData.EnemiesOf) — Midorian +2, the existing
            // frontier-defence reward (FactionStanding), every other
            // enemy +1. Same rule as NpcSpawner's hostile-raider
            // kill; Vex counts too (Pirates). No standing change on
            // a flee-despawn (Die is the kill path only).
            FactionStanding.ApplyKillStanding(Faction, true);

            // Build #416: no Destroy here — DestructionFX
            // destroys the wreck at its final explosion.
        }

        // Build #413: returns a note for the bounty toast
        // (empty when no salvage) instead of showing its own
        // toast, which the kill toast always replaced unseen.
        // Salvage itself is unchanged.
        private string GrantScrapDrop()
        {
            if (UnityEngine.Random.value >= ScrapDropChance)
            {
                return string.Empty;
            }

            int qty = UnityEngine.Random.Range(ScrapDropMin, ScrapDropMax + 1);
            EconomyManager economy = EconomyManager.Instance;
            GameManager gameManager = GameManager.Instance;

            // AddCargo returns void (section 10), so capacity is pre-checked
            // here via CargoUsed / CargoCapacity.
            // Build #470: exact fit counts; trust the actual
            // added amount before claiming the salvage.
            if (economy != null && economy.CanFitIndivisible(qty, 0)
                && economy.AddCargo(CommodityId.Scrap, qty) == qty)
            {
                return " + salvaged " + qty + " Scrap Metal";
            }
            if (gameManager != null)
            {
                gameManager.AddCredits(ScrapFallbackCredits);
                // Build #469: salvage may simply be heavier
                // than the free space — say the numbers.
                int free = economy != null ? Mathf.Max(0,
                    economy.CargoCapacity - economy.CargoUsed)
                    : 0;
                return " + salvaged +" + ScrapFallbackCredits
                    + " cr (" + qty + " t Scrap Metal, only "
                    + free + " t free)";
            }
            return string.Empty;
        }

        private void Despawn()
        {
            RaiderSpawner spawner = RaiderSpawner.Instance;
            if (spawner != null)
            {
                spawner.OnRaiderDespawned(this);
            }

            Destroy(gameObject);
        }

        private void MoveInDirection(Vector3 flatDirection, float targetSpeed, float dt, bool faceMovement)
        {
            if (flatDirection.sqrMagnitude < 0.001f)
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, 20f * dt);
            }
            else
            {
                Vector3 direction = flatDirection.normalized;
                currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, 20f * dt);
                Vector3 position = transform.position;
                position += direction * currentSpeed * dt;
                position.x = Mathf.Clamp(position.x, -WorldHalfSize, WorldHalfSize);
                position.z = Mathf.Clamp(position.z, -WorldHalfSize, WorldHalfSize);
                // Build #453: hard no-through backstop (see
                // NpcAI.GuardGroundStep).
                position = NpcAI.GuardGroundStep(this,
                    transform.position, position);
                transform.position = position;

                if (faceMovement)
                {
                    TurnHeadingTowards(YawOf(direction), dt);
                }
            }

            ApplyGroundFollow(dt);
        }

        private void TurnHeadingTowards(float targetYawDeg, float dt)
        {
            headingDeg = Mathf.MoveTowardsAngle(headingDeg, targetYawDeg, turnRateDeg * dt);
        }

        // Same transform-based ground follow as the player controller:
        // sample TerrainGenerator.SampleHeight, smooth pitch/roll from the
        // terrain normal (finite differences), never snappy.
        private void ApplyGroundFollow(float dt)
        {
            Vector3 position = transform.position;
            float height;
            Vector3 normal;
            SampleGround(position.x, position.z, out height, out normal);
            groundNormal = normal;
            position.y = height;
            transform.position = position;

            Quaternion targetRotation = Quaternion.LookRotation(ForwardFromHeading(), groundNormal);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, targetRotation, Mathf.Clamp01(5f * dt));
        }

        private void SampleGround(float x, float z, out float height, out Vector3 normal)
        {
            height = TerrainGenerator.SampleHeight(x, z);
            float step = GroundSampleStep;
            float heightRight = TerrainGenerator.SampleHeight(x + step, z);
            float heightLeft = TerrainGenerator.SampleHeight(x - step, z);
            float heightForward = TerrainGenerator.SampleHeight(x, z + step);
            float heightBack = TerrainGenerator.SampleHeight(x, z - step);
            float slopeX = (heightRight - heightLeft) / (2f * step);
            float slopeZ = (heightForward - heightBack) / (2f * step);
            normal = new Vector3(-slopeX, 1f, -slopeZ).normalized;
        }

        private Vector3 ForwardFromHeading()
        {
            float radians = headingDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
        }

        private static float YawOf(Vector3 flatDirection)
        {
            return Mathf.Atan2(flatDirection.x, flatDirection.z) * Mathf.Rad2Deg;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private void GeneratePatrolWaypoints()
        {
            for (int i = 0; i < patrolWaypoints.Length; i++)
            {
                float angle = (i * 90f + UnityEngine.Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                Vector3 waypoint = spawnPoint + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * WaypointRadius;
                waypoint.x = Mathf.Clamp(waypoint.x, -WorldHalfSize, WorldHalfSize);
                waypoint.z = Mathf.Clamp(waypoint.z, -WorldHalfSize, WorldHalfSize);
                waypoint.y = TerrainGenerator.SampleHeight(waypoint.x, waypoint.z);
                patrolWaypoints[i] = waypoint;
            }

            currentWaypointIndex = 0;
        }

        private void AcquirePlayer()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null && gameManager.PlayerVehicle != null)
            {
                playerController = gameManager.PlayerVehicle;
                playerTransform = playerController.transform;
            }
            else
            {
                playerController = null;
                playerTransform = null;
            }
        }

        private void FindMuzzle()
        {
            // VehicleBuilder's muzzle child name is not fixed in section 10;
            // try the likely names, otherwise fall back to a computed offset.
            Transform muzzle = transform.Find("Muzzle");
            if (muzzle == null)
            {
                muzzle = transform.Find("MuzzlePoint");
            }

            if (muzzle == null)
            {
                muzzle = transform.Find("Gun");
            }

            muzzleTransform = muzzle;
        }

        private Vector3 MuzzlePosition()
        {
            if (muzzleTransform != null)
            {
                return muzzleTransform.position;
            }

            return transform.position + transform.forward * 2.2f + Vector3.up * 1.2f;
        }

        // URP effect materials (retarget 2026-11-27: Unity 6 LTS + URP).
        // Effect shaders are URP/Unlit first (flat, unlit, cheapest on
        // mobile), URP/Lit as fallback. NEVER a Built-in shader — the old
        // "Unlit/Color" / "Standard" lookups were removed in the retarget.
        internal static Shader FindEffectShader()
        {
            Shader effectShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (effectShader == null)
            {
                effectShader = Shader.Find("Universal Render Pipeline/Lit");
            }

            return effectShader;
        }

        // URP shaders carry their colour in _BaseColor, not _Color
        // (Material.color only touches _Color). Set whichever the shader has.
        internal static void SetFlatColor(Material material, Color color)
        {
            if (material == null)
            {
                return;
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
        }

        private void BuildTracer()
        {
            GameObject tracerObject = new GameObject("RaiderTracer");
            tracerObject.transform.SetParent(transform, false);
            tracer = tracerObject.AddComponent<LineRenderer>();
            tracer.positionCount = 2;
            tracer.startWidth = 0.08f;
            tracer.endWidth = 0.08f;
            tracer.useWorldSpace = true;
            tracer.enabled = false;

            Shader tracerShader = FindEffectShader();
            if (tracerShader != null)
            {
                tracerMaterial = new Material(tracerShader);
                SetFlatColor(tracerMaterial, new Color(1f, 0.75f, 0.2f));
                tracer.material = tracerMaterial;
            }
        }

        private void BuildMuzzleFlash()
        {
            muzzleFlashObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
            muzzleFlashObject.name = "MuzzleFlash";
            Collider flashCollider = muzzleFlashObject.GetComponent<Collider>();
            if (flashCollider != null)
            {
                Destroy(flashCollider);
            }

            muzzleFlashObject.transform.SetParent(
                muzzleTransform != null ? muzzleTransform : transform, false);
            if (muzzleTransform != null)
            {
                muzzleFlashObject.transform.localPosition = Vector3.zero;
            }
            else
            {
                muzzleFlashObject.transform.localPosition = new Vector3(0f, 1.2f, 2.2f);
            }

            muzzleFlashObject.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
            muzzleFlashRenderer = muzzleFlashObject.GetComponent<Renderer>();

            Shader flashShader = FindEffectShader();
            if (flashShader != null && muzzleFlashRenderer != null)
            {
                Material flashMaterial = new Material(flashShader);
                SetFlatColor(flashMaterial, new Color(1f, 0.85f, 0.3f));
                muzzleFlashRenderer.material = flashMaterial;
            }

            muzzleFlashObject.SetActive(false);
        }

        private void ShowTracer(Vector3 from, Vector3 to)
        {
            if (tracer == null)
            {
                return;
            }

            // Build #462 (Jesse): short consecutive bursts,
            // not one long solid amber line.
            ShotStyle style = WeaponShotStyles.Enemy;
            tracerFrom = from;
            tracerTo = to;
            tracerStyle = style;
            tracerHold = Mathf.Max(0.08f, style.TravelSec);
            if (tracerMaterial != null)
            {
                SetFlatColor(tracerMaterial, style.Core);
                if (tracerMaterial.HasProperty("_BaseMap"))
                {
                    tracerMaterial.SetTexture("_BaseMap",
                        WeaponShotStyles.SoftTexture());
                }
            }
            WeaponShotStyles.Apply(tracer, null, from, to, style,
                0f);
            tracerTimer = tracerHold;
        }

        private void ShowMuzzleFlash()
        {
            if (muzzleFlashObject == null)
            {
                return;
            }

            muzzleFlashObject.SetActive(true);
            flashTimer = 0.05f;
        }

        // Laser shots never linger (Jesse 2026-12-25): a
        // previous shot must not stay on screen in space.
        // ClearShotEffects kills the tracer + muzzle flash
        // outright (death / disable); DecayEffects runs
        // before every early return in Update so the timers
        // can never freeze with a line still drawn.
        private void ClearShotEffects()
        {
            tracerTimer = 0f;
            flashTimer = 0f;
            if (tracer != null)
            {
                tracer.enabled = false;
            }
            if (muzzleFlashObject != null)
            {
                muzzleFlashObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            ClearShotEffects();
        }

        private void DecayEffects(float dt)
        {
            if (tracerTimer > 0f)
            {
                tracerTimer -= dt;
                // Build #462: slide the burst train.
                if (tracerStyle.BurstCount > 0
                    && tracerHold > 0f && tracerTimer > 0f
                    && tracer != null)
                {
                    WeaponShotStyles.Apply(tracer, null,
                        tracerFrom, tracerTo, tracerStyle,
                        1f - tracerTimer / tracerHold);
                }
                if (tracerTimer <= 0f && tracer != null)
                {
                    tracer.enabled = false;
                }
            }

            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                if (flashTimer <= 0f && muzzleFlashObject != null)
                {
                    muzzleFlashObject.SetActive(false);
                }
            }
        }
    }

    // Code-driven explosion burst + light flash (DESIGN.md sections 7, 13).
    // One expanding sphere + one transient Point Light, self-destructing
    // after 0.9 s. No Particle System assets. The light is a short-lived
    // effect, not a scene light — it exists only for the flash duration.
    internal sealed class RaiderExplosionFX : MonoBehaviour
    {
        private const float Duration = 0.9f;

        private Transform sphereTransform;
        private Light flashLight;
        private float elapsed;

        public static void Spawn(Vector3 position)
        {
            GameObject explosionObject = new GameObject("RaiderExplosion");
            explosionObject.transform.position = position;
            explosionObject.AddComponent<RaiderExplosionFX>();
        }

        private void Start()
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Blast";
            Collider sphereCollider = sphere.GetComponent<Collider>();
            if (sphereCollider != null)
            {
                Destroy(sphereCollider);
            }

            sphere.transform.SetParent(transform, false);
            sphere.transform.localPosition = Vector3.zero;
            sphere.transform.localScale = Vector3.one * 1.5f;
            sphereTransform = sphere.transform;

            Shader sphereShader = RaiderAI.FindEffectShader();
            if (sphereShader != null)
            {
                Renderer sphereRenderer = sphere.GetComponent<Renderer>();
                if (sphereRenderer != null)
                {
                    Material sphereMaterial = new Material(sphereShader);
                    RaiderAI.SetFlatColor(sphereMaterial, new Color(1f, 0.55f, 0.1f));
                    sphereRenderer.material = sphereMaterial;
                }
            }

            flashLight = gameObject.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = new Color(1f, 0.6f, 0.2f);
            flashLight.range = 25f;
            flashLight.intensity = 8f;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Duration);

            if (sphereTransform != null)
            {
                sphereTransform.localScale = Vector3.one * (1.5f + t * 8f);
            }

            if (flashLight != null)
            {
                flashLight.intensity = 8f * (1f - t);
            }

            if (elapsed >= Duration)
            {
                Destroy(gameObject);
            }
        }
    }
}
