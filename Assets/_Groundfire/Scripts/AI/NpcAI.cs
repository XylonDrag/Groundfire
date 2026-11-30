// NpcAI.cs — Groundfire (Android-only vertical slice)
// Neutral NPC vehicle AI + police NPC variant.
//
// NEUTRAL NPC (Jesse, 2026-11-29): roams the world — ground NPCs drive
// the road triangle loop, air NPCs orbit a town at 12–25 m. Neutral by
// default: it never attacks, never damages the player, and keeps
// wandering. Each hit FROM THE PLAYER increments a counter (exact
// per-shot count via VehicleHealth.OnDamaged — the player weapon is
// the only thing that can damage an NPC: raiders and hostile NPCs only
// ever damage the player, see FireOnce). Hits 1–2: flinch only (swerve
// + slowdown); the NPC CANNOT die from them (health is floored at 1 HP
// while the count is below 3). Hit 3: the NPC turns HOSTILE — it
// chases the player and shoots back, and stays hostile until destroyed.
// No bounty / wanted / reward: destroying an NPC pays nothing in
// credits or scrap and advances no mission. Faction standing
// (2026-11-29) is the one exception — a small standing shift with
// the NPC's faction (see FactionStanding), reputation only.
//
// POLICE NPC (Jesse, 2026-11-29): the DeLorean police car (hover
// mode). Spawns HOSTILE (no 3-hit rule), flies, chases and shoots
// back, tougher than a regular NPC, with a flashing red/blue light
// bar. Police are dispatched by NpcSpawner when the player destroys a
// NEUTRAL NPC; destroying an already-hostile NPC is self-defence and
// calls no police. While the player drives the police car, police
// NPCs do NOT attack (Jesse, 2026-11-29): the destroy trigger is
// suppressed and police already present stand down — see
// NpcSpawner.PlayerIsDrivingPoliceCar. Regular provoked NPCs still
// attack in that case; the exemption is police-only.
//
// Android scope: this script reads NO input, contains NO platform
// checks, NO desktop key hints and NO #if UNITY_ANDROID / #if
// UNITY_EDITOR branches. Touch controls live in MobileControls +
// InputProvider; the AI is input-agnostic by design. Movement is
// transform-based like RaiderAI (no Rigidbody, no physics dependence).
// The VehicleController is disabled in Setup so the AI is the only
// driver; Health / ApplyDamage still work while it is disabled.

using System;
using UnityEngine;

namespace Groundfire
{
    public enum NpcState
    {
        Wander,
        Chase,
        Attack,
        StandDown,
        Dead
    }

    public class NpcAI : MonoBehaviour
    {
        // 3-hit rule (Jesse): hits from the player to turn hostile.
        public const int HitsToProvoke = 3;
        // Kill window after provoking, in hits from the player's
        // CURRENT weapon (recomputed when the NPC turns hostile).
        public const int HitsToKillAfterProvoke = 5;
        // NPC max HP at spawn, in hits from the player's weapon at
        // spawn time: 3 to provoke + 5 to kill.
        public const int SpawnHealthInHits = HitsToProvoke + HitsToKillAfterProvoke;
        // Police max HP at spawn, in hits from the player's weapon.
        public const int PoliceHealthInHits = 20;
        // Hostile NPC damage: fraction of the player's max HP per shot.
        // Batmobile 10000 HP -> 200/shot; Duster 100 HP -> 2/shot. At
        // 4 shots/s in 0.5 s bursts every 1.5 s that is ~2.7% of max HP
        // per second of sustained attack — a real threat, not lethal.
        public const float HostileDamageFraction = 0.02f;
        // Police damage: double the regular hostile NPC (4%/shot).
        public const float PoliceDamageFraction = 0.04f;

        // 2026-11-30 (Jesse): ALL ranges to Galaxy on Fire 2
        // defaults — the 3 m firing range is gone. GoF2 enemies lock
        // on and open fire at ~3 km (the GoF2 lock-on range — the
        // wiki's combat-opening range and the same range the
        // player's target lock uses), so Attack / Weapon / Falloff
        // are 3000 m, with a 10% exit hysteresis (3300 m, the same
        // pattern as the target lock's break range). DesiredMin /
        // DesiredMax are NOT weapon ranges — they are the
        // close-quarters dogfight band the NPC holds while strafing
        // (GoF2 publishes no equivalent), so they stay 3 m / 40 m:
        // the NPC opens fire at 3000 m and closes to the band while
        // firing. Detection/chase untouched.
        private const float AttackRange = 3000f;
        private const float AttackExitRange = 3300f;
        private const float DesiredMinRange = 3f;
        private const float DesiredMaxRange = 40f;
        private const float WeaponRange = 3000f;
        private const float FalloffDistance = 3000f;
        private const float FalloffMultiplier = 0.6f;
        private const float BurstOnTime = 0.5f;
        private const float BurstOffTime = 1.0f;
        private const float ShotInterval = 0.25f; // 4 shots/s in a burst
        private const float StrafeFlipInterval = 2.5f;
        private const float WaypointReachDistance = 8f;
        private const float WorldHalfSize = 980f;
        private const float GroundSampleStep = 1f;
        private const float MarkerBobAmplitude = 0.15f;
        private const float LightFlashInterval = 0.125f; // 4 Hz alternating

        private VehicleController vehicleController;
        private VehicleHealth health;
        private VehicleController playerController;
        private Transform playerTransform;
        private Transform muzzleTransform;
        private LineRenderer tracer;
        private Material tracerMaterial;
        private Color tracerColor = new Color(1f, 0.75f, 0.2f);
        private Renderer muzzleFlashRenderer;
        private GameObject muzzleFlashObject;

        // Neutral marker: cyan sphere while neutral, red + pulsing while
        // hostile. The marker has no collider (it must never block the
        // player's raycast or the controller's push-out).
        private GameObject markerObject;
        private Renderer markerRenderer;
        private Material markerMaterial;
        private float markerHeight = 2.5f;
        private float markerBaseScale = 1f;

        // Police light bar: red + blue lenses alternating at 4 Hz.
        private Renderer redLensRenderer;
        private Material redLensMaterial;
        private Renderer blueLensRenderer;
        private Material blueLensMaterial;
        private float lightTimer;
        private bool lightsRedOn = true;

        private Vector3 spawnPoint;
        private float topSpeed = 30f;
        private float turnRateDeg = 90f;
        private float cruiseSpeed = 13f;
        private float chaseSpeed = 25f;
        private float damagePerShot = 2f;
        private float currentHealth;
        private float maxHealth;

        // Ground wander: the road triangle loop (RoadBuilder.LoopPoints
        // is a closed triangle: corners 0, 1, 2, then back to 0).
        private int loopIndex;
        private int loopDirection = 1;
        // Air wander: orbit around a centre point.
        private Vector3 orbitCentre;
        private float orbitRadius = 80f;
        private float orbitAltitude = 18f;
        private float orbitAngle;
        private float orbitDirection = 1f;

        private float headingDeg;
        private float currentSpeed;
        private float groundAltitude;
        private Vector3 groundNormal = Vector3.up;
        private float flinchTimer;
        private float burstTimer;
        private float shotTimer;
        private float strafeTimer;
        private float strafeDirection = 1f;
        private float loseSightTimer;
        private float reacquireTimer;
        private float tracerTimer;
        private float flashTimer;
        private float policeCheckTimer;
        private float standDownBobPhase;
        private Vector3 standDownPosition;
        private int playerHitCount;
        private bool wasHostile;
        private bool isDead;
        private bool isSetup;

        // Seconds continuously spent farther than DespawnDistance()
        // from the player; the spawner reads this for its despawn rules.
        public float FarTimer { get; private set; }

        public NpcState CurrentState { get; private set; }
        public bool IsFlyer { get; private set; }
        public bool IsPolice { get; private set; }
        public bool IsHostile { get { return wasHostile || IsPolice; } }
        public int PlayerHitCount { get { return playerHitCount; } }
        public float CurrentHealth { get { return currentHealth; } }
        public float MaxHealth { get { return maxHealth; } }
        public VehicleId Vehicle { get; private set; }

        /// <summary>
        /// 2026-11-29 (factions): which GoF faction this NPC flies
        /// for. Neutral traffic is one of the 4 major factions
        /// (assigned by NpcSpawner); police are Midorian marshals;
        /// hostile raiders are Pirates / Voids / Black Guard. Default
        /// (enum 0) is Terran Federation — the Start() fallback path
        /// never leaves it unset.
        /// </summary>
        public FactionId Faction { get; private set; }

        /// <summary>
        /// True for a hostile-from-spawn raider (Pirate / Void /
        /// Black Guard). Raiders skip the 3-hit rule like police and
        /// never call the police when destroyed.
        /// </summary>
        public bool IsRaider { get; private set; }

        private void Awake()
        {
            vehicleController = GetComponent<VehicleController>();
            health = GetComponent<VehicleHealth>();
            CurrentState = NpcState.Wander;
            FindMuzzle();
            BuildTracer();
            BuildMuzzleFlash();
        }

        private void Start()
        {
            if (!isSetup)
            {
                Setup(transform.position, false, false, VehicleId.Duster,
                    SpawnHealthInHits * 10f, HostileDamageFraction * 100f);
            }

            headingDeg = transform.eulerAngles.y;
            AcquirePlayer();
        }

        /// <summary>
        /// 2026-11-29 (factions): called by the spawner right after
        /// Setup. Records the faction and dresses the NPC in its
        /// colors — neutral marker in the faction color, tracer in the
        /// faction color (so a provoked NPC fires faction-colored
        /// shots). Police keep their red marker and pale blue-white
        /// tracer; only the faction identity is recorded for them.
        /// </summary>
        public void SetFaction(FactionId faction)
        {
            Faction = faction;
            if (IsPolice)
            {
                return;
            }
            if (markerMaterial != null && !wasHostile)
            {
                RaiderAI.SetFlatColor(markerMaterial,
                    FactionData.FactionMarkerColor(faction));
            }
            tracerColor = FactionData.FactionTracerColor(faction);
            if (tracerMaterial != null)
            {
                RaiderAI.SetFlatColor(tracerMaterial, tracerColor);
            }
        }

        /// <summary>
        /// 2026-11-29 (factions): makes this NPC hostile from spawn —
        /// a Pirate / Void / Black Guard raider. Skips the 3-hit rule
        /// like police (OnDamaged returns early once wasHostile is
        /// set) and never calls the police when destroyed (Die only
        /// calls OnNeutralNpcDestroyed while still neutral).
        /// </summary>
        public void StartHostile()
        {
            wasHostile = true;
            IsRaider = true;
            CurrentState = NpcState.Chase;
            burstTimer = 0f;
            shotTimer = 0f;
            SetMarkerHostile();
        }

        /// <summary>
        /// Called by NpcSpawner right after VehicleBuilder.BuildVehicle
        /// (or the police build). Must be called before the first Update
        /// runs (Start guards this). maxHealth / damagePerShot are
        /// computed by the spawner from the player's weapon and max HP.
        /// </summary>
        public void Setup(Vector3 spawn, bool isFlyer, bool isPolice,
            VehicleId vehicle, float maxHealthValue, float damagePerShotValue)
        {
            spawnPoint = spawn;
            IsFlyer = isFlyer;
            IsPolice = isPolice;
            Vehicle = vehicle;
            maxHealth = Mathf.Max(1f, maxHealthValue);
            currentHealth = maxHealth;
            damagePerShot = Mathf.Max(0.1f, damagePerShotValue);
            isSetup = true;

            VehicleData data = vehicleController != null && vehicleController.Data != null
                ? vehicleController.Data
                : VehicleData.Get(vehicle);
            topSpeed = data.TopSpeed;
            turnRateDeg = data.TurnRate * Mathf.Rad2Deg;
            cruiseSpeed = topSpeed * 0.45f;
            chaseSpeed = topSpeed * 0.85f;

            if (isFlyer)
            {
                SetupOrbit();
            }
            else
            {
                SetupRoadLoop();
            }

            BuildMarker();
            if (isPolice)
            {
                BuildLightBar();
                tracerColor = new Color(0.6f, 0.8f, 1f);
                if (tracerMaterial != null)
                {
                    RaiderAI.SetFlatColor(tracerMaterial, tracerColor);
                }
                CurrentState = NpcState.Chase;
                wasHostile = true;
            }
            else
            {
                CurrentState = NpcState.Wander;
            }

            // The builder attaches the controller / health / weapon as
            // a PLAYER vehicle (isPlayer = true): an NPC must not read
            // the player's joystick, must not fire on FIRE, and must
            // not respawn the player on death. Disable the controller
            // so the AI is the only driver — Health / ApplyDamage still
            // work while it is disabled (same pattern as RaiderAI).
            if (vehicleController != null)
            {
                VehicleData tuned = new VehicleData(data.Id, data.DisplayName,
                    data.Price, topSpeed, data.Accel,
                    turnRateDeg * Mathf.Deg2Rad, maxHealth, data.CargoCapacity,
                    data.WeaponName, data.WeaponDamage, data.WeaponFireRate);
                vehicleController.SetData(tuned);
                vehicleController.IsPlayerVehicle = false;
                vehicleController.enabled = false;
                // Flyers show the blue underside jets (the disabled
                // controller never toggles them itself).
                if (isFlyer && vehicleController.FlyExhaust != null)
                {
                    vehicleController.FlyExhaust.SetActive(true);
                }
            }
            if (health != null)
            {
                health.IsPlayer = false;
                health.SetMaxHealth(maxHealth, true);
                health.OnDamaged += OnDamaged;
                health.OnDestroyed += OnDestroyed;
            }
            VehicleWeapon weapon = GetComponent<VehicleWeapon>();
            if (weapon != null)
            {
                weapon.IsPlayerControlled = false;
            }

            headingDeg = transform.eulerAngles.y;
            AcquirePlayer();
        }

        /// <summary>
        /// Exact per-shot hit counter. Fires inside
        /// VehicleHealth.ApplyDamage, before its death check — so the
        /// health floor below (hits 1–2 can never kill) and the
        /// hostile-turn heal both land before Destroyed is set. The
        /// player weapon is the only damage source for an NPC, so every
        /// event here IS a player hit — including a shot that was aimed
        /// at something behind the NPC (you shot them: it counts).
        /// </summary>
        private void OnDamaged(float amount)
        {
            if (isDead)
            {
                return;
            }

            // Police and pre-hostile raiders arrive hostile: hits only damage them.
            if (IsPolice || wasHostile)
            {
                SyncHealth();
                return;
            }

            playerHitCount++;

            if (playerHitCount >= HitsToProvoke && !wasHostile)
            {
                BecomeHostile();
                return;
            }

            if (playerHitCount < HitsToProvoke)
            {
                Flinch();
                // Survive the provoking hits by design: even a Mammoth
                // cannon (40 dmg) switched to after spawn cannot kill
                // the NPC before its 3rd hit.
                if (health != null && health.Health < 1f)
                {
                    health.Heal(1f - health.Health);
                }
            }

            SyncHealth();
        }

        private void OnDestroyed()
        {
            Die();
        }

        private void SyncHealth()
        {
            if (health != null)
            {
                currentHealth = health.Health;
            }
        }

        private void BecomeHostile()
        {
            wasHostile = true;
            CurrentState = NpcState.Chase;
            burstTimer = 0f;
            shotTimer = 0f;

            // Guarantee the kill window against the player's CURRENT
            // weapon (not just the spawn-time one): at least 5 more
            // hits to destroy from here, even if the player switched
            // to a bigger gun after the NPC spawned.
            float needed = HitsToKillAfterProvoke * CurrentPlayerWeaponDamage();
            if (health != null)
            {
                if (health.MaxHealth < needed)
                {
                    health.SetMaxHealth(needed, false);
                    maxHealth = health.MaxHealth;
                }
                if (health.Health < needed)
                {
                    health.Heal(needed - health.Health);
                }
                currentHealth = health.Health;
            }

            SetMarkerHostile();

            HUD hud = HUD.Instance;
            if (hud != null)
            {
                string name = vehicleController != null && vehicleController.Data != null
                    ? vehicleController.Data.DisplayName
                    : Vehicle.ToString();
                hud.ShowMessage("HOSTILE — " + FactionData.FactionShortName(Faction) + " " + name + " provoked!", 3f);
            }
        }

        private void Flinch()
        {
            // Visible reaction, not hostility: a swerve + brief slowdown.
            headingDeg += UnityEngine.Random.Range(-15f, 15f);
            flinchTimer = 0.5f;
        }

        private float CurrentPlayerWeaponDamage()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.PlayerVehicle != null && gm.PlayerVehicle.Data != null)
            {
                return Mathf.Max(1f, gm.PlayerVehicle.Data.WeaponDamage);
            }
            return 10f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (isDead || dt <= 0f)
            {
                return;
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

            SyncHealth();
            UpdateFarTimer(dt);
            DecayEffects(dt);
            UpdateMarker(dt);
            if (IsPolice)
            {
                UpdateLights(dt);
                UpdatePoliceStandDown(dt);
            }

            if (flinchTimer > 0f)
            {
                flinchTimer -= dt;
            }

            float playerDistance = playerTransform != null
                ? FlatDistance(transform.position, playerTransform.position)
                : float.MaxValue;

            switch (CurrentState)
            {
                case NpcState.Wander:
                    if (IsFlyer)
                    {
                        UpdateOrbit(dt);
                    }
                    else
                    {
                        UpdateRoadLoop(dt);
                    }
                    break;
                case NpcState.Chase:
                    UpdateChase(dt, playerDistance);
                    break;
                case NpcState.Attack:
                    UpdateAttack(dt, playerDistance);
                    break;
                case NpcState.StandDown:
                    UpdateStandDown(dt);
                    break;
            }
        }

        private void UpdateFarTimer(float dt)
        {
            float distance = playerTransform != null
                ? FlatDistance(transform.position, playerTransform.position)
                : 0f;
            if (distance > DespawnDistance())
            {
                FarTimer += dt;
            }
            else
            {
                FarTimer = 0f;
            }
        }

        /// <summary>Distance beyond which the spawner may despawn this NPC.</summary>
        public float DespawnDistance()
        {
            return IsPolice ? NpcSpawner.PoliceDespawnDistance : 300f;
        }

        private void UpdatePoliceStandDown(float dt)
        {
            if (!IsPolice)
            {
                return;
            }

            policeCheckTimer -= dt;
            if (policeCheckTimer > 0f)
            {
                return;
            }
            policeCheckTimer = 0.5f;

            // Jesse (2026-11-29): while the player drives the police
            // car, police NPCs do not attack — they stand down. The
            // moment the player switches away, normal rules resume.
            bool stoodDown = NpcSpawner.PlayerIsDrivingPoliceCar();
            if (stoodDown && (CurrentState == NpcState.Chase || CurrentState == NpcState.Attack))
            {
                CurrentState = NpcState.StandDown;
                standDownPosition = transform.position;
                standDownBobPhase = 0f;
            }
            else if (!stoodDown && CurrentState == NpcState.StandDown)
            {
                CurrentState = NpcState.Chase;
            }
        }

        private void UpdateStandDown(float dt)
        {
            // Hold position, gentle hover bob. No chase, no fire.
            standDownBobPhase += dt;
            Vector3 pos = standDownPosition;
            pos.y += Mathf.Sin(standDownBobPhase * 2f) * 0.3f;
            pos.x = Mathf.Clamp(pos.x, -WorldHalfSize, WorldHalfSize);
            pos.z = Mathf.Clamp(pos.z, -WorldHalfSize, WorldHalfSize);
            transform.position = pos;
        }

        private void SetupRoadLoop()
        {
            // Start at the nearest triangle corner, random direction.
            Vector3 pos = transform.position;
            float best = float.MaxValue;
            loopIndex = 0;
            for (int i = 0; i < 3; i++)
            {
                Vector2 corner = RoadBuilder.LoopPoints[i];
                float dx = pos.x - corner.x;
                float dz = pos.z - corner.y;
                float d = dx * dx + dz * dz;
                if (d < best)
                {
                    best = d;
                    loopIndex = i;
                }
            }
            loopDirection = UnityEngine.Random.value < 0.5f ? 1 : -1;
        }

        private void UpdateRoadLoop(float dt)
        {
            Vector2 corner = RoadBuilder.LoopPoints[loopIndex];
            Vector3 waypoint = new Vector3(corner.x, 0f, corner.y);
            // Stay on the road: pull the waypoint to the centreline.
            waypoint.y = TerrainGenerator.SampleHeight(waypoint.x, waypoint.z);
            if (FlatDistance(transform.position, waypoint) <= WaypointReachDistance)
            {
                loopIndex = (loopIndex + loopDirection + 3) % 3;
                waypoint = new Vector3(
                    RoadBuilder.LoopPoints[loopIndex].x, 0f,
                    RoadBuilder.LoopPoints[loopIndex].y);
                waypoint.y = TerrainGenerator.SampleHeight(waypoint.x, waypoint.z);
            }

            Vector3 toWaypoint = waypoint - transform.position;
            toWaypoint.y = 0f;
            float speed = flinchTimer > 0f ? cruiseSpeed * 0.5f : cruiseSpeed;
            MoveInDirection(toWaypoint, speed, dt, true);
        }

        private void SetupOrbit()
        {
            orbitCentre = transform.position;
            orbitCentre.y = TerrainGenerator.SampleHeight(orbitCentre.x, orbitCentre.z);
            orbitRadius = UnityEngine.Random.Range(60f, 100f);
            orbitAltitude = UnityEngine.Random.Range(12f, 25f);
            orbitAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            orbitDirection = UnityEngine.Random.value < 0.5f ? 1f : -1f;
            groundAltitude = orbitAltitude;
        }

        private void UpdateOrbit(float dt)
        {
            float speed = flinchTimer > 0f ? cruiseSpeed * 0.5f : cruiseSpeed;
            float angularSpeed = speed / orbitRadius;
            orbitAngle += orbitDirection * angularSpeed * dt;

            Vector3 centre = orbitCentre;
            Vector3 pos = centre + new Vector3(
                Mathf.Cos(orbitAngle) * orbitRadius, 0f,
                Mathf.Sin(orbitAngle) * orbitRadius);
            pos.y = TerrainGenerator.SampleHeight(pos.x, pos.z) + groundAltitude;
            transform.position = pos;

            // Face along the tangent, banked into the turn.
            Vector3 tangent = new Vector3(
                -Mathf.Sin(orbitAngle), 0f, Mathf.Cos(orbitAngle)) * orbitDirection;
            float yaw = YawOf(tangent);
            headingDeg = yaw;
            float bank = 15f * orbitDirection;
            transform.rotation = Quaternion.Euler(0f, yaw, bank);
        }

        private void UpdateChase(float dt, float playerDistance)
        {
            if (playerTransform == null)
            {
                CurrentState = NpcState.Wander;
                return;
            }

            if (playerDistance <= AttackRange && HasLineOfSight())
            {
                CurrentState = NpcState.Attack;
                burstTimer = 0f;
                shotTimer = 0f;
                return;
            }

            Vector3 toPlayer = playerTransform.position - transform.position;
            if (IsFlyer)
            {
                MoveAirTowards(toPlayer, chaseSpeed, dt, true);
            }
            else
            {
                toPlayer.y = 0f;
                if (playerDistance < DesiredMinRange)
                {
                    MoveInDirection(-toPlayer, chaseSpeed * 0.5f, dt, true);
                }
                else
                {
                    MoveInDirection(toPlayer, chaseSpeed, dt, true);
                }
            }
        }

        private void UpdateAttack(float dt, float playerDistance)
        {
            if (playerTransform == null)
            {
                CurrentState = NpcState.Wander;
                return;
            }

            Vector3 toPlayer = playerTransform.position - transform.position;
            float targetYaw = YawOf(new Vector3(toPlayer.x, 0f, toPlayer.z));
            TurnHeadingTowards(targetYaw, dt);

            bool hasSight = HasLineOfSight();
            if (hasSight)
            {
                loseSightTimer = 0f;
            }
            else
            {
                loseSightTimer += dt;
            }

            // Hostile NPCs never give up and never flee: they stay
            // hostile until destroyed (the spawner despawns one only
            // after it has been far away for a long time).
            if (playerDistance > AttackExitRange || loseSightTimer > 1f)
            {
                CurrentState = NpcState.Chase;
                return;
            }

            strafeTimer += dt;
            if (strafeTimer >= StrafeFlipInterval)
            {
                strafeTimer = 0f;
                strafeDirection = -strafeDirection;
            }

            Vector3 flatToPlayer = new Vector3(toPlayer.x, 0f, toPlayer.z);
            Vector3 strafeDir = new Vector3(flatToPlayer.z, 0f, -flatToPlayer.x).normalized * strafeDirection;
            float radial = 0f;
            if (playerDistance < DesiredMinRange)
            {
                radial = -1f;
            }
            else if (playerDistance > DesiredMaxRange)
            {
                radial = 1f;
            }

            Vector3 moveDir = strafeDir + flatToPlayer.normalized * radial * 0.6f;
            if (IsFlyer)
            {
                // Hold altitude just above the player while strafing.
                float targetAlt = playerTransform.position.y + 6f;
                Vector3 target = transform.position + moveDir.normalized * chaseSpeed * 0.6f * dt;
                target.y = Mathf.Lerp(transform.position.y, targetAlt, Mathf.Clamp01(2f * dt));
                transform.position = target;
            }
            else
            {
                MoveInDirection(moveDir, chaseSpeed * 0.6f, dt, false);
            }

            UpdateFiring(dt, hasSight);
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
                shotTimer = ShotInterval;
                FireOnce();
            }
        }

        private void FireOnce()
        {
            if (playerTransform == null || playerController == null)
            {
                return;
            }

            Vector3 muzzlePos = MuzzlePosition();
            Vector3 aimPoint = playerTransform.position + Vector3.up * 1f;
            Vector3 spread = new Vector3(
                UnityEngine.Random.Range(-0.5f, 0.5f),
                UnityEngine.Random.Range(-0.3f, 0.3f),
                UnityEngine.Random.Range(-0.5f, 0.5f));
            Vector3 direction = (aimPoint + spread - muzzlePos).normalized;

            RaycastHit shotHit;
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

            if (!hitSomething || shotHit.collider == null)
            {
                return;
            }

            // Blocked by terrain, a building, or another NPC: no damage.
            // NPCs never damage each other — only the player takes
            // damage from NPC fire, so a stray shot can never provoke
            // (or kill) another NPC by mistake.
            if (!IsPlayerHit(shotHit.transform))
            {
                return;
            }

            float damage = damagePerShot;
            if (shotHit.distance > FalloffDistance)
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

            RaycastHit losHit;
            if (!Physics.Raycast(eye, toTarget / distance, out losHit, distance))
            {
                return true;
            }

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

        private void Die()
        {
            if (isDead)
            {
                return;
            }

            isDead = true;
            CurrentState = NpcState.Dead;

            RaiderExplosionFX.Spawn(transform.position + Vector3.up * 1f);
            AudioManager.PlayExplosion();

            // No credits, no scrap, no mission credit, no toast about
            // the kill: Jesse asked for no rewards for killing NPCs.
            NpcSpawner spawner = NpcSpawner.Instance;
            if (spawner != null)
            {
                // A NEUTRAL NPC destroyed by the player calls the
                // police (an already-hostile one does not: that was
                // self-defence). The spawner applies the police-car
                // exemption and the one-response-at-a-time rule.
                if (!IsPolice && !wasHostile)
                {
                    spawner.OnNeutralNpcDestroyed(this);
                }
                spawner.OnNpcDestroyed(this);
            }

            Destroy(gameObject);
        }

        /// <summary>
        /// Called by the spawner when this NPC is too far from the
        /// player to matter. No explosion, no police trigger, no
        /// rewards — the spawner respawns a fresh neutral NPC later.
        /// </summary>
        public void Despawn()
        {
            if (isDead)
            {
                return;
            }

            isDead = true;
            NpcSpawner spawner = NpcSpawner.Instance;
            if (spawner != null)
            {
                spawner.OnNpcDespawned(this);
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
                transform.position = position;

                if (faceMovement)
                {
                    TurnHeadingTowards(YawOf(direction), dt);
                }
            }

            ApplyGroundFollow(dt);
        }

        // Flyers steer in the air: yaw toward the target, hold altitude
        // toward the target's height + 6 m, level hull.
        private void MoveAirTowards(Vector3 toTarget, float targetSpeed, float dt, bool faceMovement)
        {
            Vector3 flat = new Vector3(toTarget.x, 0f, toTarget.z);
            float flatDist = flat.magnitude;
            if (flatDist > 0.01f)
            {
                Vector3 direction = flat / flatDist;
                currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, 20f * dt);
                Vector3 position = transform.position;
                position += direction * currentSpeed * dt;
                position.x = Mathf.Clamp(position.x, -WorldHalfSize, WorldHalfSize);
                position.z = Mathf.Clamp(position.z, -WorldHalfSize, WorldHalfSize);
                transform.position = position;

                if (faceMovement)
                {
                    TurnHeadingTowards(YawOf(direction), dt);
                }
            }

            float targetAlt = playerTransform != null
                ? playerTransform.position.y + 6f
                : TerrainGenerator.SampleHeight(transform.position.x, transform.position.z) + groundAltitude;
            Vector3 pos = transform.position;
            pos.y = Mathf.Lerp(pos.y, targetAlt, Mathf.Clamp01(2f * dt));
            transform.position = pos;

            Quaternion targetRotation = Quaternion.Euler(0f, headingDeg, 0f);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, targetRotation, Mathf.Clamp01(5f * dt));
        }

        private void TurnHeadingTowards(float targetYawDeg, float dt)
        {
            headingDeg = Mathf.MoveTowardsAngle(headingDeg, targetYawDeg, turnRateDeg * dt);
        }

        // Same transform-based ground follow as the player controller and
        // RaiderAI: sample TerrainGenerator.SampleHeight, smooth
        // pitch/roll from the terrain normal, never snappy.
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
            Transform muzzle = transform.Find("Muzzle");
            if (muzzle == null)
            {
                muzzle = transform.Find("MuzzlePoint");
            }
            if (muzzle == null)
            {
                muzzle = transform.Find("MuzzleR");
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

        private void BuildMarker()
        {
            // Height: just above the roofline, from the root collider.
            BoxCollider box = GetComponent<BoxCollider>();
            if (box != null)
            {
                markerHeight = box.center.y + box.size.y * 0.5f + 1.2f;
            }

            markerObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            markerObject.name = "NpcMarker";
            Collider markerCollider = markerObject.GetComponent<Collider>();
            if (markerCollider != null)
            {
                Destroy(markerCollider);
            }

            markerObject.transform.SetParent(transform, false);
            markerObject.transform.localPosition = new Vector3(0f, markerHeight, 0f);
            markerObject.transform.localScale = new Vector3(0.64f, 0.64f, 0.64f);
            markerBaseScale = 1f;
            markerRenderer = markerObject.GetComponent<Renderer>();

            Shader markerShader = RaiderAI.FindEffectShader();
            if (markerShader != null && markerRenderer != null)
            {
                markerMaterial = new Material(markerShader);
                RaiderAI.SetFlatColor(markerMaterial, new Color(0.1f, 0.85f, 1f));
                markerRenderer.material = markerMaterial;
            }
        }

        private void SetMarkerHostile()
        {
            if (markerMaterial != null)
            {
                RaiderAI.SetFlatColor(markerMaterial, new Color(1f, 0.15f, 0.1f));
            }
        }

        private void UpdateMarker(float dt)
        {
            if (markerObject == null)
            {
                return;
            }

            // Gentle bob; hostile markers also pulse so they are
            // unmissable at a glance.
            float bob = Mathf.Sin(Time.time * 2f) * MarkerBobAmplitude;
            markerObject.transform.localPosition = new Vector3(0f, markerHeight + bob, 0f);
            float pulse = IsHostile
                ? 1f + 0.25f * Mathf.Sin(Time.time * 6f)
                : 1f;
            markerObject.transform.localScale = Vector3.one * 0.64f * markerBaseScale * pulse;
        }

        private void BuildLightBar()
        {
            // Roofline from the root collider; the bar sits on the roof.
            BoxCollider box = GetComponent<BoxCollider>();
            float roofY = box != null
                ? box.center.y + box.size.y * 0.5f
                : 1.2f;

            Shader lightShader = RaiderAI.FindEffectShader();
            if (lightShader == null)
            {
                return;
            }

            GameObject bar = new GameObject("LightBar");
            bar.transform.SetParent(transform, false);
            bar.transform.localPosition = new Vector3(0f, roofY + 0.06f, 0.2f);

            GameObject baseBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseBox.name = "LightBarBase";
            Collider baseCollider = baseBox.GetComponent<Collider>();
            if (baseCollider != null)
            {
                Destroy(baseCollider);
            }
            baseBox.transform.SetParent(bar.transform, false);
            baseBox.transform.localPosition = Vector3.zero;
            baseBox.transform.localScale = new Vector3(0.9f, 0.1f, 0.3f);
            Renderer baseRenderer = baseBox.GetComponent<Renderer>();
            if (baseRenderer != null)
            {
                Material baseMaterial = new Material(lightShader);
                RaiderAI.SetFlatColor(baseMaterial, new Color(0.05f, 0.05f, 0.06f));
                baseRenderer.material = baseMaterial;
            }

            redLensRenderer = BuildLens(bar, "LightRed", -0.22f, lightShader);
            blueLensRenderer = BuildLens(bar, "LightBlue", 0.22f, lightShader);
            if (redLensRenderer != null)
            {
                redLensMaterial = redLensRenderer.material;
            }
            if (blueLensRenderer != null)
            {
                blueLensMaterial = blueLensRenderer.material;
            }
        }

        private Renderer BuildLens(GameObject parent, string name, float x, Shader shader)
        {
            GameObject lens = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lens.name = name;
            Collider lensCollider = lens.GetComponent<Collider>();
            if (lensCollider != null)
            {
                Destroy(lensCollider);
            }
            lens.transform.SetParent(parent.transform, false);
            lens.transform.localPosition = new Vector3(x, 0.02f, 0f);
            lens.transform.localScale = new Vector3(0.38f, 0.12f, 0.32f);
            Renderer lensRenderer = lens.GetComponent<Renderer>();
            if (lensRenderer != null)
            {
                Material lensMaterial = new Material(shader);
                RaiderAI.SetFlatColor(lensMaterial, new Color(0.25f, 0.02f, 0.02f));
                lensRenderer.material = lensMaterial;
            }
            return lensRenderer;
        }

        private void UpdateLights(float dt)
        {
            if (redLensMaterial == null || blueLensMaterial == null)
            {
                return;
            }

            lightTimer += dt;
            if (lightTimer >= LightFlashInterval)
            {
                lightTimer -= LightFlashInterval;
                lightsRedOn = !lightsRedOn;
            }

            RaiderAI.SetFlatColor(redLensMaterial,
                lightsRedOn ? new Color(1f, 0.1f, 0.1f) : new Color(0.25f, 0.02f, 0.02f));
            RaiderAI.SetFlatColor(blueLensMaterial,
                lightsRedOn ? new Color(0.02f, 0.05f, 0.25f) : new Color(0.15f, 0.35f, 1f));
        }

        private void BuildTracer()
        {
            GameObject tracerObject = new GameObject("NpcTracer");
            tracerObject.transform.SetParent(transform, false);
            tracer = tracerObject.AddComponent<LineRenderer>();
            tracer.positionCount = 2;
            tracer.startWidth = 0.08f;
            tracer.endWidth = 0.08f;
            tracer.useWorldSpace = true;
            tracer.enabled = false;

            Shader tracerShader = RaiderAI.FindEffectShader();
            if (tracerShader != null)
            {
                tracerMaterial = new Material(tracerShader);
                RaiderAI.SetFlatColor(tracerMaterial, tracerColor);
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

            Shader flashShader = RaiderAI.FindEffectShader();
            if (flashShader != null && muzzleFlashRenderer != null)
            {
                Material flashMaterial = new Material(flashShader);
                RaiderAI.SetFlatColor(flashMaterial, new Color(1f, 0.85f, 0.3f));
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

            tracer.SetPosition(0, from);
            tracer.SetPosition(1, to);
            tracer.enabled = true;
            tracerTimer = 0.08f;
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

        private void DecayEffects(float dt)
        {
            if (tracerTimer > 0f)
            {
                tracerTimer -= dt;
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
}
