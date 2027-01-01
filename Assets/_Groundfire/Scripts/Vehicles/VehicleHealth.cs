using System;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Vehicle hit points (DESIGN.md §2/§7). HP = armor: max comes from
    /// VehicleData.MaxHealth (base + Armor upgrades, baked in by
    /// VehicleData.WithUpgrades before SetData).
    /// Player destruction calls GameManager.RespawnPlayer(); raider
    /// destruction fires OnDestroyed for RaiderAI to run the explosion,
    /// credit reward and loot drop. After destruction further damage is
    /// ignored until RestoreFull / SetMaxHealth re-arms the vehicle —
    /// this also guards against a destroy/respawn loop if the respawn
    /// path rebuilds or moves the vehicle.
    ///
    /// 2026-11-30 (cluster C, item 10): shields take damage before
    /// hulls. ALL combat damage enters through ApplyDamage (player
    /// guns, missiles, turrets, NPC/raider/police fire, crush overflow
    /// — every call site funnels here, directly or via
    /// VehicleController.ApplyDamage), and it drains in one order:
    /// shield pool -&gt; armour pool -&gt; hull. The pools live here, sized
    /// from VehicleData.ShieldPoolMax / ArmourPoolMax (fitted shield /
    /// armour capacity x10, set by VehicleData.WithEquipment); they
    /// refill on RestoreFull / SetMaxHealth(restoreFull) and via
    /// RestorePools (garage repair). NPCs never call WithEquipment —
    /// their pools are sized by the NPC itself (NpcAI / RaiderAI set
    /// them from the NPC hull fractions, NpcAI.NpcShieldFraction /
    /// NpcAI.NpcArmourFraction — a Groundfire adaptation, GoF2
    /// publishes no NPC shield/armour values).
    /// CrushDepth owns the depth band and ticks, but the pools are
    /// this component's — CrushDepth drains them through
    /// DrainShieldPool / DrainArmourPool and sends only the overflow
    /// to hull via ApplyDamageToHull (crush is directional: pressure
    /// chews armour, radiation chews shield, empty pool overflows to
    /// hull — the shield is NOT also drained by a pressure tick).
    /// No shield regeneration here — only the Deep Clamshell/Corona
    /// regen in CrushDepth (Deep rules); see the report for the
    /// follow-up note.
    ///
    /// 2026-11-30 (cluster C, item 6): the player vehicle takes no
    /// damage while the garage is open (ApplyDamage and
    /// ApplyDamageToHull both early-return when IsPlayer and
    /// GarageUI.Instance.IsOpen). This is the layer that covers
    /// shots already in flight and every damage source that reaches
    /// the player; NPC firing is suppressed separately.
    /// </summary>
    public class VehicleHealth : MonoBehaviour
    {
        /// <summary>True for the player vehicle; false for raiders.</summary>
        public bool IsPlayer { get; set; }

        public float Health { get; private set; }
        public float MaxHealth { get; private set; }
        public bool Destroyed { get; private set; }

        // v663 (Jesse 2026-12-31): bounty only when the USER
        // themselves destroys the hostile. Player damage
        // routes call ApplyDamageFromPlayer /
        // ApplyCollisionDamageFromPlayer, which raise
        // playerDamageDepth around the hit; when the hull
        // reaches 0 inside that scope, KilledByPlayer is
        // set and the Die bounty paths pay. Wingman /
        // defender / environment killing blows leave it
        // false and pay no bounty. Reset on re-arm.
        public bool KilledByPlayer { get; private set; }
        private static int playerDamageDepth;

        public void ApplyDamageFromPlayer(float amount)
        {
            playerDamageDepth++;
            try { ApplyDamage(amount); }
            finally { playerDamageDepth--; }
        }

        public void ApplyCollisionDamageFromPlayer(
            float amount)
        {
            playerDamageDepth++;
            try { ApplyCollisionDamage(amount); }
            finally { playerDamageDepth--; }
        }

        /// <summary>
        /// Shield pool (item 10): current / max. Max comes from the
        /// fitted shield via VehicleData.ShieldPoolMax; 0 when no
        /// shield is fitted (all NPCs).
        /// </summary>
        /// <summary>Build #415: self-destruct bypasses the
        /// Emergency System bubble (intentional death).</summary>
        public bool BypassEmergencySystem { get; set; }

        public float ShieldPool { get; private set; }
        public float ShieldPoolMax { get; private set; }

        /// <summary>
        /// Armour pool (item 10): current / max. Max comes from the
        /// fitted armour via VehicleData.ArmourPoolMax; 0 when no
        /// armour is fitted (all NPCs).
        /// </summary>
        public float ArmourPool { get; private set; }
        public float ArmourPoolMax { get; private set; }
        // v496: pools follow the ACTIVE slot set live, so
        // landing/driving (Ground) or flying (Sky) shows that
        // set's fitted shield/armour instead of the spawn set.
        private SlotEnvironment poolEnv;
        private bool poolEnvReady;
        private readonly float[] shieldFracByEnv = { 1f, 1f, 1f, 1f };
        private readonly float[] armourFracByEnv = { 1f, 1f, 1f, 1f };
        private float poolRefreshTimer;
        // Build #506 (perf): skip pool recompute unless the
        // loadout version / set / vehicle actually changed.
        private int poolLoadoutVersion = -1;
        private string poolVehicleKey;

        /// <summary>Fired once, when HP first reaches 0.</summary>
        public event Action OnDestroyed;

        /// <summary>
        /// Fired on every damaging hit to the HULL (amount = hull
        /// damage dealt — damage fully absorbed by the shield/armour
        /// pools does not fire this). Only NpcAI subscribes, to its
        /// own health.
        /// </summary>
        public event Action<float> OnDamaged;

        /// <summary>
        /// Fired on EVERY damaging hit that passes the guards —
        /// including hits fully absorbed by the shield/armour pools,
        /// which never reach the hull and so never fire OnDamaged.
        /// NpcAI counts its 3-hit provoke rule from this, so a neutral
        /// NPC still flinches and turns hostile on the 3rd hit even
        /// while its pools absorb the shots. Amount is the hull damage
        /// for hits that reach the hull, the full hit amount for
        /// fully-absorbed hits (NpcAI only counts hits, it never reads
        /// the amount). Fired after the hull subtraction but before
        /// the death check for hull-damaging hits (so the subscriber's
        /// floor-heal / hostile-turn heal lands before Destroyed is
        /// set), and directly for fully-absorbed hits. Only NpcAI
        /// subscribes, to its own health.
        /// </summary>
        public event Action<float> OnHit;

        private void Awake()
        {
            MaxHealth = 100f;
            Health = MaxHealth;
            Destroyed = false;
            ShieldPool = 0f;
            ShieldPoolMax = 0f;
            ArmourPool = 0f;
            ArmourPoolMax = 0f;
        }

        /// <summary>
        /// Deep ReBuddy Pro (equipment.txt 43, 2026-12-02): +5 hull
        /// HP/s while fitted. Player only — the accessor reads the
        /// current (player) vehicle's fitted loadout, so NPCs never
        /// regen. Skipped while destroyed or docked (same garage
        /// guard as damage), and clamped to MaxHealth; no effect at
        /// full hull. The rate is a Groundfire choice — Deep never
        /// established one (5 HP/s is slow against 5,000+ HP hulls
        /// and below Deep's crush-tick damage, so it cannot tank the
        /// depth band).
        /// </summary>
        private void Update()
        {
            if (!IsPlayer || Destroyed)
            {
                return;
            }
            poolRefreshTimer -= Time.deltaTime;
            if (poolRefreshTimer <= 0f)
            {
                poolRefreshTimer = 0.25f;
                RefreshPoolsForActiveSet();
            }
            // Build #417 (Jesse, Ginoya video): hull regen
            // pauses while supernova radiation is damaging
            // the ship, like the repair bot / Phoenix recharge
            // in EquipmentSystems — otherwise it out-heals the
            // 2 HP/s drain and the hull never visibly drops.
            if (EquipmentSystems.SupernovaRadiationDamagingNow())
            {
                return;
            }
            float regen = EquipmentEffects.HullRegenPerSec();
            if (regen <= 0f || Health >= MaxHealth)
            {
                return;
            }
            if (IsDamageBlockedInGarage())
            {
                return;
            }
            Health = Mathf.Min(MaxHealth, Health + regen * Time.deltaTime);
        }

        /// <summary>
        /// Sets a new max HP, keeping the current HP at the same fraction
        /// of the new max (so an Armor upgrade neither heals nor wounds).
        /// Pool maxima are re-read from the sibling VehicleController's
        /// Data at the same time (same fraction rule) — SetData assigns
        /// Data before calling this, so the pools always match the
        /// live loadout; NPC data carries 0 pools.
        /// </summary>
        public void SetMaxHealth(float maxHealth)
        {
            SetMaxHealth(maxHealth, false);
        }

        public void SetMaxHealth(float maxHealth, bool restoreFull)
        {
            float fraction = MaxHealth > 0.001f
                ? Mathf.Clamp01(Health / MaxHealth)
                : 1f;
            MaxHealth = Mathf.Max(1f, maxHealth);
            if (restoreFull)
            {
                Health = MaxHealth;
                Destroyed = false;
                KilledByPlayer = false;
            }
            else
            {
                Health = MaxHealth * fraction;
                Destroyed = Health <= 0f;
            }
            SyncPoolsFromController(restoreFull);
        }

        /// <summary>
        /// (Re)sizes the shield/armour pools, keeping the current pool
        /// at the same fraction of the new max (like SetMaxHealth does
        /// for hull) unless restoreFull refills them. CrushDepth calls
        /// this on a refit so a fit/unequip neither heals nor wounds
        /// the pools; SetMaxHealth calls it on every spawn/upgrade.
        /// </summary>
        public void SetPools(float shieldMax, float armourMax, bool restoreFull)
        {
            float shieldFrac = ShieldPoolMax > 0.001f
                ? Mathf.Clamp01(ShieldPool / ShieldPoolMax)
                : 1f;
            float armourFrac = ArmourPoolMax > 0.001f
                ? Mathf.Clamp01(ArmourPool / ArmourPoolMax)
                : 1f;
            ShieldPoolMax = Mathf.Max(0f, shieldMax);
            ArmourPoolMax = Mathf.Max(0f, armourMax);
            if (restoreFull)
            {
                ShieldPool = ShieldPoolMax;
                ArmourPool = ArmourPoolMax;
            }
            else
            {
                ShieldPool = ShieldPoolMax * shieldFrac;
                ArmourPool = ArmourPoolMax * armourFrac;
            }
        }

        /// <summary>Both pools back to full (garage repair, respawn).</summary>
        public void RestorePools()
        {
            ShieldPool = ShieldPoolMax;
            ArmourPool = ArmourPoolMax;
            for (int i = 0; i < 4; i++) { shieldFracByEnv[i] = 1f; armourFracByEnv[i] = 1f; }
        }

        public void RestoreFull()
        {
            Health = MaxHealth;
            Destroyed = false;
            KilledByPlayer = false;
            RestorePools();
        }

        public void Heal(float amount)
        {
            if (Destroyed || amount <= 0f)
            {
                return;
            }
            Health = Mathf.Min(MaxHealth, Health + amount);
        }

        /// <summary>
        /// Adds to the shield pool, clamped to its max (Deep
        /// Clamshell/Corona regen in CrushDepth). No-op with no
        /// shield fitted.
        /// </summary>
        /// <summary>Adds to the armour pool, clamped to its
        /// max (Ketar repair bot / Nirai beam, build #415).</summary>
        public void AddArmour(float amount)
        {
            if (ArmourPoolMax <= 0f || amount <= 0f || Destroyed)
            {
                return;
            }
            ArmourPool = Mathf.Min(ArmourPoolMax,
                ArmourPool + amount);
        }

        /// <summary>EMP / Ion hit (build #415, Jesse): drains
        /// the shield and armour pools only — EMP damage does
        /// not eat the hull — and fires OnHit so provoke rules
        /// see the hit. The 30 s disable is applied by the
        /// weapon path (EquipmentSystems).</summary>
        public void ApplyEmpIonDamage(float amount)
        {
            if (Destroyed || amount <= 0f
                || IsDamageBlockedInGarage())
            {
                return;
            }
            float overflow = DrainShieldPool(amount);
            DrainArmourPool(overflow);
            if (OnHit != null)
            {
                OnHit(amount);
            }
        }

        public void AddShield(float amount)
        {
            if (ShieldPoolMax <= 0f || amount <= 0f)
            {
                return;
            }
            ShieldPool = Mathf.Min(ShieldPoolMax, ShieldPool + amount);
        }

        /// <summary>
        /// Drains `amount` from the shield pool; returns the overflow
        /// that did not fit in the pool (0 when fully absorbed).
        /// CrushDepth's radiation ticks use this directly.
        /// </summary>
        public float DrainShieldPool(float amount)
        {
            if (amount <= 0f)
            {
                return 0f;
            }
            if (ShieldPool >= amount)
            {
                ShieldPool -= amount;
                return 0f;
            }
            float overflow = amount - ShieldPool;
            ShieldPool = 0f;
            return overflow;
        }

        /// <summary>
        /// Drains `amount` from the armour pool; returns the overflow
        /// that did not fit in the pool (0 when fully absorbed).
        /// CrushDepth's pressure ticks use this directly.
        /// </summary>
        public float DrainArmourPool(float amount)
        {
            if (amount <= 0f)
            {
                return 0f;
            }
            if (ArmourPool >= amount)
            {
                ArmourPool -= amount;
                return 0f;
            }
            float overflow = amount - ArmourPool;
            ArmourPool = 0f;
            return overflow;
        }

        /// <summary>
        /// The one combat-damage entry point (item 10): damage drains
        /// shield first, then armour, then hull. Fully absorbed hits
        /// deal no hull damage and fire no OnDamaged. Blocked entirely
        /// while the player is in the garage (item 6).
        /// NOTE (build #45): collision damage does NOT come through
        /// here — it has its own silent entry, ApplyCollisionDamage
        /// (no OnHit / OnDamaged, so a bump never counts toward the
        /// 3-hit provoke rule), and the anti-collision shield scales
        /// it at the player intake, VehicleController.
        /// ApplyPlayerCollisionDamage — not here. Weapon damage, NPC
        /// fire and crush all funnel through this method and are
        /// never reduced by that shield.
        /// </summary>
        public void ApplyDamage(float amount)
        {
            if (IsPlayer && EquipmentSystems.EmergencyBubbleActive)
            {
                return;
            }
            if (Destroyed || amount <= 0f)
            {
                return;
            }
            if (IsDamageBlockedInGarage())
            {
                return;
            }
            float overflow = DrainShieldPool(amount);
            overflow = DrainArmourPool(overflow);
            if (overflow > 0f)
            {
                DamageHull(overflow);
            }
            else if (OnHit != null)
            {
                // Fully absorbed by the pools: no hull damage, no
                // OnDamaged — but OnHit still fires so the 3-hit
                // provoke count sees the shot.
                OnHit(amount);
            }
        }

        /// <summary>
        /// Hull-only damage, bypassing the pools. CrushDepth uses this
        /// for the overflow AFTER it has already drained the
        /// directional pool (pressure -&gt; armour, radiation -&gt; shield),
        /// so the overflow must not re-enter the shields-first path.
        /// Still gated in the garage (item 6).
        /// </summary>
        public void ApplyDamageToHull(float amount)
        {
            if (IsPlayer && EquipmentSystems.EmergencyBubbleActive)
            {
                return;
            }
            if (Destroyed || amount <= 0f)
            {
                return;
            }
            if (IsDamageBlockedInGarage())
            {
                return;
            }
            DamageHull(amount);
        }

        /// <summary>
        /// Collision damage (build #44, Jesse 2026-12-02: "colliding
        /// with other ships should cause damage to the user and the
        /// other ships. A little at a time."). Drains shield -&gt;
        /// armour -&gt; hull in the same order as ApplyDamage, and
        /// the garage block still applies — but it fires NEITHER
        /// OnHit NOR OnDamaged: a bump is not a weapon hit, so it
        /// must not count toward NpcAI's 3-hit provoke rule and must
        /// not turn a neutral NPC hostile (OnHit is the only
        /// subscriber — NpcAI — and nobody subscribes to OnDamaged).
        /// OnDestroyed still fires on death, so a ram-kill of an
        /// already-hostile NPC / raider follows the exact same death
        /// paths as a weapon kill (bounty, standing, police rules —
        /// see NpcAI.Die / RaiderAI.Die). The 1 HP floor for
        /// unprovoked neutrals is NOT enforced here — it lives in
        /// the caller (VehicleController), which is the only place
        /// that knows the NPC's provoke state; this method on its
        /// own can kill, exactly like ApplyDamage can.
        /// </summary>
        public void ApplyCollisionDamage(float amount)
        {
            if (IsPlayer && EquipmentSystems.EmergencyBubbleActive)
            {
                return;
            }
            if (Destroyed || amount <= 0f)
            {
                return;
            }
            if (IsDamageBlockedInGarage())
            {
                return;
            }
            float overflow = DrainShieldPool(amount);
            overflow = DrainArmourPool(overflow);
            if (overflow > 0f)
            {
                DamageHullSilent(overflow);
            }
        }

        /// <summary>
        /// Mirror of DamageHull for the collision path: same hull
        /// subtraction and death handling (Destroyed, OnDestroyed,
        /// player respawn via GameManager.RespawnPlayer), but fires
        /// neither OnHit nor OnDamaged.
        /// </summary>
        private void DamageHullSilent(float amount)
        {
            if (Destroyed || amount <= 0f)
            {
                return;
            }
            if (TryEmergencySave(amount))
            {
                return;
            }
            Health -= amount;
            if (Health <= 0f)
            {
                Health = 0f;
                Destroyed = true;
                KilledByPlayer = playerDamageDepth > 0;
                if (OnDestroyed != null)
                {
                    OnDestroyed();
                }
                // Player destruction: load the dock autosave (§7) —
                // same as DamageHull, so a hull at 0 from ramming
                // follows the normal death path.
                if (IsPlayer && GameManager.Instance != null)
                {
                    GameManager.Instance.RespawnPlayer();
                }
            }
        }

        /// <summary>
        /// Item 6: no damage to the player vehicle while the garage
        /// is open — covers shots already in flight and every damage
        /// source that reaches the player. NPCs (IsPlayer false) are
        /// never gated. Normal behaviour resumes the moment the
        /// garage closes (IsOpen reads the live GarageOpen flag).
        /// </summary>
        private bool IsDamageBlockedInGarage()
        {
            return IsPlayer
                && GarageUI.Instance != null
                && GarageUI.Instance.IsOpen;
        }

        private void RefreshPoolsForActiveSet()
        {
            SlotEnvironment env = SlotEnvironments.Current;
            string key = EquipmentLoadoutStore.KeyForCurrentVehicle();
            int version = EquipmentLoadoutStore.Version;
            if (poolEnvReady && env == poolEnv
                && version == poolLoadoutVersion
                && key == poolVehicleKey)
            {
                return;
            }
            poolLoadoutVersion = version;
            poolVehicleKey = key;
            EquipmentEffects.Effects effects =
                EquipmentEffects.ForVehicle(key, env);
            float shieldMax = effects.ShieldPoolMax;
            float armourMax = effects.ArmourPoolMax;
            if (poolEnvReady && env == poolEnv
                && Mathf.Approximately(shieldMax, ShieldPoolMax)
                && Mathf.Approximately(armourMax, ArmourPoolMax))
            {
                return;
            }
            if (poolEnvReady && env != poolEnv)
            {
                shieldFracByEnv[(int)poolEnv] = ShieldPoolMax > 0.001f ? Mathf.Clamp01(ShieldPool / ShieldPoolMax) : 1f;
                armourFracByEnv[(int)poolEnv] = ArmourPoolMax > 0.001f ? Mathf.Clamp01(ArmourPool / ArmourPoolMax) : 1f;
                ShieldPoolMax = shieldMax;
                ArmourPoolMax = armourMax;
                ShieldPool = shieldMax * shieldFracByEnv[(int)env];
                ArmourPool = armourMax * armourFracByEnv[(int)env];
            }
            else
            {
                SetPools(shieldMax, armourMax, false);
            }
            poolEnv = env;
            poolEnvReady = true;
        }

        private void SyncPoolsFromController(bool restoreFull)
        {
            VehicleController controller = GetComponent<VehicleController>();
            float shieldMax = 0f;
            float armourMax = 0f;
            if (controller != null && controller.Data != null)
            {
                shieldMax = controller.Data.ShieldPoolMax;
                armourMax = controller.Data.ArmourPoolMax;
            }
            SetPools(shieldMax, armourMax, restoreFull);
        }

        /// <summary>Build #415: a lethal hit on the player
        /// triggers a fitted Emergency System — blue bubble,
        /// hull floored at 1, no death (see EquipmentSystems).
        /// Self-destruct bypasses it.</summary>
        private bool TryEmergencySave(float amount)
        {
            if (!IsPlayer || BypassEmergencySystem
                || Health - amount > 0f)
            {
                return false;
            }
            if (!EquipmentSystems.TryTriggerEmergencyBubble())
            {
                return false;
            }
            Health = Mathf.Max(1f, Health);
            return true;
        }

        private void DamageHull(float amount)
        {
            if (Destroyed || amount <= 0f)
            {
                return;
            }
            if (TryEmergencySave(amount))
            {
                if (OnHit != null)
                {
                    OnHit(amount);
                }
                return;
            }
            Health -= amount;
            if (OnHit != null)
            {
                OnHit(amount);
            }
            if (OnDamaged != null)
            {
                OnDamaged(amount);
            }
            if (Health <= 0f)
            {
                Health = 0f;
                Destroyed = true;
                KilledByPlayer = playerDamageDepth > 0;
                if (OnDestroyed != null)
                {
                    OnDestroyed();
                }
                // Player destruction: load the dock autosave (§7).
                // GameManager.RespawnPlayer owns the death path — it
                // loads the autosave, or respawns at the nearest garage
                // when there is no autosave yet (see DEVIATIONS.md: it
                // must re-arm this component (RestoreFull) or rebuild
                // the vehicle, or the vehicle would stay destroyed.
                if (IsPlayer && GameManager.Instance != null)
                {
                    GameManager.Instance.RespawnPlayer();
                }
            }
        }
    }
}
