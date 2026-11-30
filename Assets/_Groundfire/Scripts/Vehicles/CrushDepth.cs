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

        private float shieldPoolMax;
        private float shieldPool;
        private float armourPoolMax;
        private float armourPool;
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

        /// <summary>Pool HP missing across both pools, rounded, for
        /// the Repair tab's cost. 0 when the component is not up yet
        /// or the current vehicle has no depth gear.</summary>
        public static int PoolMissingHpForCurrentVehicle()
        {
            CrushDepth self = Instance;
            if (self == null)
            {
                return 0;
            }
            float missing = (self.shieldPoolMax - self.shieldPool)
                + (self.armourPoolMax - self.armourPool);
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
            CrushDepth self = Instance;
            if (self == null)
            {
                return false;
            }
            shieldCur = self.shieldPool;
            shieldMax = self.shieldPoolMax;
            armourCur = self.armourPool;
            armourMax = self.armourPoolMax;
            return shieldMax > 0f || armourMax > 0f;
        }

        /// <summary>Garage repair: both pools back to full. No-op
        /// when the component is not up yet.</summary>
        public static void RestorePoolsForCurrentVehicle()
        {
            CrushDepth self = Instance;
            if (self == null)
            {
                return;
            }
            self.shieldPool = self.shieldPoolMax;
            self.armourPool = self.armourPoolMax;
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
            TickShieldRegen();

            // Diving only — never on land, in the air, in space, in
            // a garage, or while the vehicle is destroyed. The garage
            // gate is a safety net at the water station (1,000 m,
            // inside the bare band, so no crush damage applies there
            // anyway).
            if (!player.IsDiving || GarageUI.GarageOpen || player.Health <= 0f)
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
                ApplyTick(player, state, depth);
            }
            WriteHudLine(state, depth, false);
        }

        private void TickShieldRegen()
        {
            if (shieldPoolMax <= 0f || shieldPool >= shieldPoolMax)
            {
                return;
            }
            float interval = ShieldRegenIntervalSeconds(shieldDef);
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
            shieldPool = Mathf.Min(shieldPoolMax,
                shieldPool + shieldPoolMax * ShieldRegenFrac);
        }

        private void ApplyTick(VehicleController player, AlarmState state, float depth)
        {
            float maxHull = (player.Data != null && player.Data.MaxHealth > 0f)
                ? player.Data.MaxHealth : 100f;
            float total = maxHull + shieldPoolMax + armourPoolMax;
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

            float overflow;
            if (state == AlarmState.Pressure)
            {
                overflow = ApplyToPool(ref armourPool, damage);
            }
            else
            {
                overflow = ApplyToPool(ref shieldPool, damage);
            }
            if (overflow > 0f)
            {
                player.ApplyDamage(overflow);
            }
            // No attacker owns crush damage, so flash here (NPC hits
            // flash from the attacker's side instead).
            if (HUD.IsCreated)
            {
                HUD.Instance.DamageFlash();
            }
        }

        private static float ApplyToPool(ref float pool, float damage)
        {
            if (pool >= damage)
            {
                pool -= damage;
                return 0f;
            }
            float overflow = damage - pool;
            pool = 0f;
            return overflow;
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

        /// <summary>
        /// (Re)reads the fitted shield/armour for the player vehicle
        /// and sizes the band + pools. Full rebuild (new vehicle
        /// object): pools start full. Fraction rebuild (refit on the
        /// same vehicle): pool fractions are kept, so fitting gear
        /// neither heals nor wounds the pools. A fitted item with no
        /// depth stat (GoF2/GoF1 gear, EffectValue2 = 0) gives a pool
        /// but no depth extension — only Deep gear extends the band.
        /// </summary>
        private void Rebuild(VehicleController player, bool full)
        {
            attachedVehicle = player.transform;
            vehicleKey = EquipmentLoadoutStore.KeyForCurrentVehicle();
            loadoutVersion = EquipmentLoadoutStore.Version;

            EquipmentDef shield = FittedShield();
            EquipmentDef armour = FittedArmour();
            shieldDef = shield;

            float oldShieldFrac = shieldPoolMax > 0f
                ? Mathf.Clamp01(shieldPool / shieldPoolMax) : 1f;
            float oldArmourFrac = armourPoolMax > 0f
                ? Mathf.Clamp01(armourPool / armourPoolMax) : 1f;

            shieldPoolMax = shield != null ? shield.EffectValue * 10f : 0f;
            armourPoolMax = armour != null ? armour.EffectValue * 10f : 0f;
            shieldPool = full ? shieldPoolMax : shieldPoolMax * oldShieldFrac;
            armourPool = full ? armourPoolMax : armourPoolMax * oldArmourFrac;

            minDepth = (shield != null && shield.EffectValue2 > 0f)
                ? MapDeepDepth(shield.EffectValue2) : BareMinDepth;
            maxDepth = (armour != null && armour.EffectValue2 > 0f)
                ? MapDeepDepth(armour.EffectValue2) : BareMaxDepth;

            regenTimer = 0f;
            ResetAlarm();
        }
    }
}
