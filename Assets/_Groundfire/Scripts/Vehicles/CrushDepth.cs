using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// 2026-11-30 (Jesse): Deep Odyssey crush-depth / hull protection,
    /// the way Deep does it — per Jesse's two calls: (1) depth gear is
    /// per-vehicle fitted (the armour/shield on the vehicle you are
    /// driving); (2) crush damage chews through the shield/armour pools
    /// first, and only overflows to hull when a pool is empty.
    ///
    /// DEEP MECHANIC (~/workspace/deep_ref/DEEP_OCEAN_DESIGN.md §0.2,
    /// class bd/bc/cm): a ship has a safe depth band [minDepth,
    /// maxDepth] set entirely by its fitted shield (shallow limit) and
    /// armour (deep limit). Bare ship: 22,000–23,000 m. Outside the
    /// band: alarm + warning icon immediately, 5-second grace, then
    /// damage ticks every 250 ms — deep side to the armour pool,
    /// shallow side to the shield pool, empty pool overflows to hull.
    /// Re-entering the band resets everything instantly.
    ///
    /// DEPTH MAPPING — Deep raw depths onto Groundfire metres-below-
    /// surface. Deep's scale is ABSOLUTE (surface 15,000 m, floor
    /// 30,000 m, a 15,000 m water column); Groundfire's ocean is 0 m
    /// at the surface to 30,000 m at the floor (a 30,000 m column).
    /// No single linear map keeps all four properties (surface safe
    /// for a bare ship; water station reachable with no deep gear;
    /// full ocean with Corona + Repulsor; shield tiers meaningful),
    /// because for the surface to be safe for a bare ship the bare
    /// shallow limit must sit at/below the surface, and then every
    /// shield's (better) shallow limit is below the surface too — the
    /// shield depth stat becomes inert. The least-bad map, chosen
    /// here, anchors the two gameplay-critical points and stretches
    /// between them:
    ///   GroundfireDepth = (DeepRaw - 22000) * 3.75, clamped [0, 30000]
    ///   22000 = Deep's bare-ship shallow limit -> Groundfire surface 0
    ///   3.75  = 30000 / 8000: Deep's span from the bare-min (22000) to
    ///           the floor (30000) stretched across Groundfire's column.
    /// Consequences, stated plainly:
    ///   Bare band:            [0, 3,750] m — the surface is safe for
    ///                         a bare ship, and the first 3.75 km are open.
    ///   Ballistic / Crust / Bunker / Repulsor max: 11,250 / 18,000 /
    ///                         24,000 / 30,000 m.
    ///   Water station (1,000 m): inside the bare band — reachable
    ///                         with no deep gear. The trench floor
    ///                         (30,000 m) is what needs Repulsor AMR.
    ///   Corona + Repulsor:    [0, 30,000] — the full ocean.
    ///   Shields: every Deep shield min-depth maps to <= 0 and clamps
    ///     to the surface, so the RADIATION side never triggers in
    ///     Groundfire — the shield's min-depth stat is inert here
    ///     (shields still matter: pool capacity, and the max hull they
    ///     already grant through the equipment system). The radiation
    ///     path is built and correct; it fires only if this mapping
    ///     ever changes. The rejected alternative (proportional x2 map
    ///     of Deep's whole column) puts the bare band at 14,000–
    ///     16,000 m, so a new player entering the water at the beach
    ///     takes radiation damage for the whole 14 km descent — the
    ///     ocean would be closed to new and low-HP vehicles, and the
    ///     cheapest shield (Veto, 10,426 cr) is unaffordable at the
    ///     500 cr start.
    ///
    /// DAMAGE — Deep's structure, scaled to Groundfire's HP. Deep's
    /// ticks are flat HP (2 + 1 per 2,000 m past the limit, per 250 ms)
    /// against Deep ships of 75–220 HP; Groundfire vehicles are
    /// 320–10,000 HP, so the flat numbers would be toothless (a
    /// 10,000-HP Batmobile would take 10+ minutes to die). The tick
    /// is therefore a fraction of the vehicle's TOTAL effective HP
    /// (max hull + shield pool max + armour pool max), preserving
    /// Deep's lethality profile (~1 minute of exposure to die at the
    /// base rate, faster the further past your limit you go):
    ///   per tick (250 ms): total * (0.5% + 0.25% per full 2,000 m
    ///   past your fitted limit). Deep's "2" ~ 0.5% of a Deep total
    ///   (~300 HP); Deep's "+1 per 2,000 m" ~ +0.25%.
    ///
    /// POOLS — sized from the fitted items' capacities, x10 like the
    /// equipment system's hull wiring (a Veto pool is 1,000 HP, a
    /// Corona pool 3,100, a Repulsor pool 2,700). Any fitted shield /
    /// armour gives a pool, including GoF2/GoF1 gear — but only Deep
    /// gear carries a depth stat (EffectValue2), so only Deep gear
    /// extends the safe band; GoF2/GoF1 gear gives a bigger crush
    /// buffer and no extra depth. Pools are NOT persisted in saves:
    /// they refill to full whenever the player vehicle (re)spawns,
    /// matching hull HP (also full on load/spawn). Shield regen is
    /// Deep-only: Clamshell +1% of pool max per 1,150 ms, Corona +1%
    /// per 650 ms (Deep's regen amount was not established — 1% per
    /// interval is the stated interpretation); Veto/Cell and all
    /// GoF2/GoF1 shields do not auto-regen. Armour pools never regen;
    /// they restore on garage repair (and on respawn/load).
    ///
    /// 2026-11-30 (cluster C, item 10): the pools live in
    /// VehicleHealth now, not here — combat damage (guns, missiles,
    /// turrets, NPC fire) drains the SAME shield/armour pools through
    /// VehicleHealth.ApplyDamage (shield -&gt; armour -&gt; hull), and
    /// this class drains them for crush ticks through
    /// VehicleHealth.DrainShieldPool / DrainArmourPool, sending only
    /// the overflow to hull via ApplyDamageToHull. The Repair-tab
    /// statics below keep their signatures and delegate to the
    /// player's VehicleHealth, so GarageUI needs no change.
    ///
    /// SCOPE: diving only — never on land, in the air, in space, in
    /// a garage (GarageUI.GarageOpen suppresses ticks as a safety
    /// net — the water station sits at 1,000 m, inside the bare
    /// band, so no crush damage applies there anyway), or while the
    /// vehicle is destroyed. NPCs are never affected (player vehicle
    /// only). Crush death goes through the normal death path
    /// (VehicleHealth -> RespawnPlayer -> autosave).
    ///
    /// Self-contained like DiveLights: reads only public state and
    /// bootstraps via RuntimeInitializeOnLoadMethod — no scene edit,
    /// no hookup needed anywhere else except the two small Repair-tab
    /// edits in GarageUI.cs (pool status + pool restore).
    /// </summary>
    public class CrushDepth : MonoBehaviour
    {
        // --- Deep -> Groundfire depth mapping (see header) ---
        private const float BareMinAnchorRaw = 22000f; // Deep bare min -> surface 0
        private const float MapScale = 3.75f;          // 30000 / (30000 - 22000)
        private const float MaxOceanDepth = 30000f;

        // Bare-ship limits, derived through the map so the derivation
        // is visible (MapDeepDepth(22000) = 0, MapDeepDepth(23000) = 3750).
        private static readonly float BareMinDepth = MapDeepDepth(22000f);
        private static readonly float BareMaxDepth = MapDeepDepth(23000f);

        // --- Deep timing (exact) ---
        private const float GraceSeconds = 5f;    // Deep: 5,000 ms grace
        private const float TickInterval = 0.25f; // Deep: damage every 250 ms

        // --- Damage, as a fraction of total effective HP per tick ---
        private const float TickBaseFrac = 0.005f;        // 0.5% per tick
        private const float TickExcessFracPerStep = 0.0025f; // +0.25% per 2,000 m
        private const float ExcessStepMetres = 2000f;

        // --- Shield regen (Deep intervals, exact; amount is the
        // stated 1%-of-pool-max interpretation — see header) ---
        private const float ShieldRegenFrac = 0.01f;
        private const float ClamshellRegenInterval = 1.15f; // Deep: 1,150 ms
        private const float CoronaRegenInterval = 0.65f;    // Deep: 650 ms

        private static CrushDepth instance;
        public static CrushDepth Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<CrushDepth>();
                }
                return instance;
            }
        }

        private enum AlarmState { InBand, Pressure, Radiation }

        private Transform attachedVehicle;
        private string vehicleKey;
        private int loadoutVersion = -1;
        private EquipmentDef shieldDef; // cached at Rebuild (regen reads it per-frame)

        // Pool state lives in the player's VehicleHealth (item 10) —
        // read/written through HealthOf(player); this class keeps only
        // the depth band (minDepth/maxDepth) itself.
        private float minDepth;
        private float maxDepth;

        private AlarmState alarm = AlarmState.InBand;
        private float graceTimer;
        private float tickTimer;
        private float regenTimer;

        /// <summary>
        /// Zero-edit hookup: creates the one persistent CrushDepth
        /// object after the first scene loads. Idempotent — a second
        /// call (domain reload, scene re-entry) finds the existing
        /// component and does nothing.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindFirstObjectByType<CrushDepth>() != null)
            {
                return;
            }

            GameObject go = new GameObject("CrushDepth");
            DontDestroyOnLoad(go);
            go.AddComponent<CrushDepth>();
        }

        // ---------- static API for the Repair tab (GarageUI) ----------
        // 2026-11-30 (item 10): these delegate to the player's
        // VehicleHealth, which owns the pools now. Signatures
        // unchanged, so GarageUI needs no edit.

        /// <summary>The player's VehicleHealth, or null when there is
        /// no live player vehicle yet.</summary>
        private static VehicleHealth PlayerHealthNow()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                return null;
            }
            return gameManager.PlayerVehicle.GetComponent<VehicleHealth>();
        }

        private static VehicleHealth HealthOf(VehicleController player)
        {
            return player != null
                ? player.GetComponent<VehicleHealth>()
                : null;
        }

        /// <summary>Pool HP missing across both pools, rounded, for
        /// the Repair tab's cost. 0 when there is no player vehicle
        /// or the current vehicle has no depth gear.</summary>
        public static int PoolMissingHpForCurrentVehicle()
        {
            VehicleHealth health = PlayerHealthNow();
            if (health == null)
            {
                return 0;
            }
            float missing = (health.ShieldPoolMax - health.ShieldPool)
                + (health.ArmourPoolMax - health.ArmourPool);
            return Mathf.Max(0, Mathf.RoundToInt(missing));
        }

        /// <summary>Pool state for the Repair tab's status line.
        /// Returns false when the current vehicle has no depth gear
        /// fitted (no shield and no armour).</summary>
        public static bool PoolStatusForCurrentVehicle(out float shieldCur,
            out float shieldMax, out float armourCur, out float armourMax)
        {
            shieldCur = 0f;
            shieldMax = 0f;
            armourCur = 0f;
            armourMax = 0f;
            VehicleHealth health = PlayerHealthNow();
            if (health == null)
            {
                return false;
            }
            shieldCur = health.ShieldPool;
            shieldMax = health.ShieldPoolMax;
            armourCur = health.ArmourPool;
            armourMax = health.ArmourPoolMax;
            return shieldMax > 0f || armourMax > 0f;
        }

        /// <summary>Garage repair: both pools back to full. No-op
        /// when there is no player vehicle yet.</summary>
        public static void RestorePoolsForCurrentVehicle()
        {
            VehicleHealth health = PlayerHealthNow();
            if (health == null)
            {
                return;
            }
            health.RestorePools();
        }

        // ---------- mapping ----------

        /// <summary>Deep raw depth (m) -> Groundfire metres below the
        /// surface. See the header for why this anchor and scale.</summary>
        private static float MapDeepDepth(float deepRawMetres)
        {
            return Mathf.Clamp(
                (deepRawMetres - BareMinAnchorRaw) * MapScale,
                0f, MaxOceanDepth);
        }

        /// <summary>Shield auto-regen interval in seconds for a fitted
        /// shield def; 0 = no auto-regen. Deep: Veto/Cell none,
        /// Clamshell 1,150 ms (slow), Corona 650 ms (fast). The
        /// interval is not stored on EquipmentDef (it lives in the
        /// report), so it is matched by id here.</summary>
        private static float ShieldRegenIntervalSeconds(EquipmentDef def)
        {
            if (def == null)
            {
                return 0f;
            }
            if (def.Id == "deep_020")
            {
                return ClamshellRegenInterval;
            }
            if (def.Id == "deep_021")
            {
                return CoronaRegenInterval;
            }
            return 0f;
        }

        private void Update()
        {
            GameManager gameManager = GameManager.Instance;
            VehicleController player = gameManager != null
                ? gameManager.PlayerVehicle : null;

            if (player == null)
            {
                ResetAlarm();
                return;
            }

            // New vehicle object (swap / load / respawn): full pools.
            if (player.transform != attachedVehicle)
            {
                Rebuild(player, true);
            }
            // Same vehicle, loadout changed (fit / unequip in the
            // garage): keep pool fractions, like SetMaxHealth does.
            else if (EquipmentLoadoutStore.Version != loadoutVersion)
            {
                Rebuild(player, false);
            }

            // Shield auto-regen runs whenever the vehicle is alive,
            // diving or not (Deep: regen is passive).
            VehicleHealth playerHealth = HealthOf(player);
            TickShieldRegen(playerHealth);

            // Diving only — never on land, in the air, in space, in
            // a garage, or while the vehicle is destroyed. The garage
            // gate is a safety net at the water station (1,000 m,
            // inside the bare band, so no crush damage applies there
            // anyway).
            // 2026-12-03 (build #60 — Jesse: water effects in
            // space): the header promises "never in space" — the
            // gate now says so too. A stale IsDiving in space used
            // to keep the pressure alarm + crush ticks (and the red
            // DamageFlash) firing 30 km under the moon.
            if (!player.IsDiving || JumpGateSystem.IsInSpace || GarageUI.GarageOpen || player.Health <= 0f)
            {
                ResetAlarm();
                return;
            }

            float depth = Mathf.Max(0f, player.DiveDepth);
            AlarmState state;
            if (depth < minDepth)
            {
                state = AlarmState.Radiation;
            }
            else if (depth > maxDepth)
            {
                state = AlarmState.Pressure;
            }
            else
            {
                state = AlarmState.InBand;
            }

            if (state == AlarmState.InBand)
            {
                ResetAlarm();
                return;
            }

            if (state != alarm)
            {
                alarm = state;
                graceTimer = 0f;
                tickTimer = 0f;
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(
                        state == AlarmState.Pressure
                            ? "Warning: beyond safe depth — PRESSURE! Ascend!"
                            : "Warning: too shallow — RADIATION! Dive!",
                        3f);
                }
            }

            // Grace first (Deep: 5 s, no damage), then 250 ms ticks.
            if (graceTimer < GraceSeconds)
            {
                graceTimer += Time.deltaTime;
                WriteHudLine(state, depth, true);
                return;
            }

            tickTimer += Time.deltaTime;
            if (tickTimer >= TickInterval)
            {
                tickTimer -= TickInterval;
                ApplyTick(player, playerHealth, state, depth);
            }
            WriteHudLine(state, depth, false);
        }

        private void TickShieldRegen(VehicleHealth health)
        {
            if (health == null || health.ShieldPoolMax <= 0f
                || health.ShieldPool >= health.ShieldPoolMax)
            {
                return;
            }
            // 2026-12-25: Space Commander energy routing —
            // SHIELD routing doubles the recharge rate.
            float interval = ShieldRegenIntervalSeconds(shieldDef)
                / MobileControls.EnergyShieldRegenMultiplier;
            if (interval <= 0f)
            {
                return;
            }
            regenTimer += Time.deltaTime;
            if (regenTimer < interval)
            {
                return;
            }
            regenTimer -= interval;
            health.AddShield(health.ShieldPoolMax * ShieldRegenFrac);
        }

        private void ApplyTick(VehicleController player, VehicleHealth health,
            AlarmState state, float depth)
        {
            if (health == null)
            {
                return;
            }
            // Total effective HP: the floored max hull (item 4 — this
            // reads VehicleHealth.MaxHealth, set from the chained
            // Data, so the 5,000 floor scales crush damage too) plus
            // the two pool maxima.
            float total = health.MaxHealth
                + health.ShieldPoolMax + health.ArmourPoolMax;
            if (total <= 0f)
            {
                return;
            }
            float excess = state == AlarmState.Pressure
                ? depth - maxDepth
                : minDepth - depth;
            float steps = Mathf.Floor(Mathf.Max(0f, excess) / ExcessStepMetres);
            float damage = total * (TickBaseFrac + TickExcessFracPerStep * steps);
            if (damage <= 0f)
            {
                return;
            }

            // Directional pools (item 10): pressure chews the armour
            // pool, radiation chews the shield pool; the overflow goes
            // straight to hull via ApplyDamageToHull so it does NOT
            // re-enter the shields-first combat path and drain the
            // other pool.
            float overflow;
            if (state == AlarmState.Pressure)
            {
                overflow = health.DrainArmourPool(damage);
            }
            else
            {
                overflow = health.DrainShieldPool(damage);
            }
            if (overflow > 0f)
            {
                health.ApplyDamageToHull(overflow);
            }
            // No attacker owns crush damage, so flash here (NPC hits
            // flash from the attacker's side instead).
            if (HUD.IsCreated)
            {
                HUD.Instance.DamageFlash();
            }
        }

        private void WriteHudLine(AlarmState state, float depth, bool inGrace)
        {
            if (!HUD.IsCreated)
            {
                return;
            }
            float excess = state == AlarmState.Pressure
                ? depth - maxDepth
                : minDepth - depth;
            string label = state == AlarmState.Pressure ? "PRESSURE" : "RADIATION";
            string action = state == AlarmState.Pressure ? "ASCEND!" : "DIVE!";
            string status;
            if (inGrace)
            {
                int secondsLeft = Mathf.Max(0, Mathf.CeilToInt(GraceSeconds - graceTimer));
                status = label + " — damage in " + secondsLeft + " s — " + action;
            }
            else
            {
                status = label + "! " + Mathf.RoundToInt(excess)
                    + " m past safe depth — " + action;
            }
            HUD.Instance.SetCrushStatus(status, state == AlarmState.Pressure);
        }

        private void ResetAlarm()
        {
            alarm = AlarmState.InBand;
            graceTimer = 0f;
            tickTimer = 0f;
            if (HUD.IsCreated)
            {
                HUD.Instance.SetCrushStatus(null, true);
            }
        }

        /// <summary>Build #468 (Jesse): the CURRENT vehicle's safe
        /// depth band [min, max] in metres below the surface,
        /// computed fresh from the fitted shield/armour (the same
        /// derivation Rebuild caches), so the underwater autopilot
        /// never dives past what the vehicle as currently fitted
        /// can handle. Bare vehicle: [0, 3750].</summary>
        public static void SafeDepthBandForCurrentVehicle(
            out float minDepth, out float maxDepth)
        {
            minDepth = BareMinDepth;
            maxDepth = BareMaxDepth;
            string key = EquipmentLoadoutStore.KeyForCurrentVehicle();
            if (string.IsNullOrEmpty(key))
            {
                return;
            }
            System.Collections.Generic.List<EquipmentDef> shields =
                EquipmentLoadoutStore.FittedOfCategory(
                    key, EquipmentCategory.Shield);
            if (shields != null && shields.Count > 0
                && shields[0] != null && shields[0].EffectValue2 > 0f)
            {
                minDepth = MapDeepDepth(shields[0].EffectValue2);
            }
            System.Collections.Generic.List<EquipmentDef> armours =
                EquipmentLoadoutStore.FittedOfCategory(
                    key, EquipmentCategory.Armour);
            if (armours != null && armours.Count > 0
                && armours[0] != null && armours[0].EffectValue2 > 0f)
            {
                maxDepth = MapDeepDepth(armours[0].EffectValue2);
            }
        }

        private EquipmentDef FittedShield()
        {
            if (string.IsNullOrEmpty(vehicleKey))
            {
                return null;
            }
            System.Collections.Generic.List<EquipmentDef> fitted =
                EquipmentLoadoutStore.FittedOfCategory(vehicleKey, EquipmentCategory.Shield);
            return fitted != null && fitted.Count > 0 ? fitted[0] : null;
        }

        private EquipmentDef FittedArmour()
        {
            if (string.IsNullOrEmpty(vehicleKey))
            {
                return null;
            }
            System.Collections.Generic.List<EquipmentDef> fitted =
                EquipmentLoadoutStore.FittedOfCategory(vehicleKey, EquipmentCategory.Armour);
            return fitted != null && fitted.Count > 0 ? fitted[0] : null;
        }

        /// (Re)reads the fitted shield/armour for the player vehicle
        /// and sizes the band + pools. Full rebuild (new vehicle
        /// object): pools start full. Fraction rebuild (refit on the
        /// same vehicle): pool fractions are kept, so fitting gear
        /// neither heals nor wounds the pools. A fitted item with no
        /// depth stat (GoF2/GoF1 gear, EffectValue2 = 0) gives a pool
        /// but no depth extension — only Deep gear extends the band.
        /// Pool maxima are pushed into the player's VehicleHealth
        /// (item 10 — it owns the pools); the band itself stays here.
        /// </summary>
        private void Rebuild(VehicleController player, bool full)
        {
            attachedVehicle = player.transform;
            vehicleKey = EquipmentLoadoutStore.KeyForCurrentVehicle();
            loadoutVersion = EquipmentLoadoutStore.Version;

            EquipmentDef shield = FittedShield();
            EquipmentDef armour = FittedArmour();
            shieldDef = shield;

            // Build #493 (Jesse): pools sum EVERY fitted
            // Shield/Armour-kind item in the ACTIVE set —
            // the same criterion VehicleData.WithEquipment
            // uses. The old code read only the generic
            // Shield/Armour categories, so this rebuild
            // (spawn / refit / environment change) zeroed
            // the pools of the environment gear (Trail /
            // Storm / Starshield / Bubble shields, Sand /
            // Void / Pressure plating) and their HUD bars
            // vanished in Ground / Sky / Space /
            // Underwater / mine (Ground set). The depth
            // band below still reads the generic Deep
            // shield/armour defs only.
            float shieldMax = 0f;
            float armourMax = 0f;
            System.Collections.Generic.List<string> fittedIds =
                EquipmentLoadoutStore.FittedIds(vehicleKey);
            for (int i = 0; i < fittedIds.Count; i++)
            {
                EquipmentDef def =
                    EquipmentCatalogue.Find(fittedIds[i]);
                if (def == null)
                {
                    continue;
                }
                if (def.Kind == EquipmentEffectKind.Shield)
                {
                    shieldMax += def.EffectValue * 10f;
                }
                else if (def.Kind == EquipmentEffectKind.Armour)
                {
                    armourMax += def.EffectValue * 10f;
                }
            }
            VehicleHealth health = HealthOf(player);
            if (health != null)
            {
                health.SetPools(shieldMax, armourMax, full);
            }

            minDepth = (shield != null && shield.EffectValue2 > 0f)
                ? MapDeepDepth(shield.EffectValue2) : BareMinDepth;
            maxDepth = (armour != null && armour.EffectValue2 > 0f)
                ? MapDeepDepth(armour.EffectValue2) : BareMaxDepth;

            regenTimer = 0f;
            ResetAlarm();
        }
    }
}
