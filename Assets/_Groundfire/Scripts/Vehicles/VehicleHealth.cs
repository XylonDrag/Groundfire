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
    /// </summary>
    public class VehicleHealth : MonoBehaviour
    {
        /// <summary>True for the player vehicle; false for raiders.</summary>
        public bool IsPlayer { get; set; }

        public float Health { get; private set; }
        public float MaxHealth { get; private set; }
        public bool Destroyed { get; private set; }

        /// <summary>Fired once, when HP first reaches 0.</summary>
        public event Action OnDestroyed;

        /// <summary>Fired on every damaging hit (amount = damage dealt).</summary>
        public event Action<float> OnDamaged;

        private void Awake()
        {
            MaxHealth = 100f;
            Health = MaxHealth;
            Destroyed = false;
        }

        /// <summary>
        /// Sets a new max HP, keeping the current HP at the same fraction
        /// of the new max (so an Armor upgrade neither heals nor wounds).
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
            }
            else
            {
                Health = MaxHealth * fraction;
                Destroyed = Health <= 0f;
            }
        }

        public void RestoreFull()
        {
            Health = MaxHealth;
            Destroyed = false;
        }

        public void Heal(float amount)
        {
            if (Destroyed || amount <= 0f)
            {
                return;
            }
            Health = Mathf.Min(MaxHealth, Health + amount);
        }

        public void ApplyDamage(float amount)
        {
            if (Destroyed || amount <= 0f)
            {
                return;
            }
            Health -= amount;
            if (OnDamaged != null)
            {
                OnDamaged(amount);
            }
            if (Health <= 0f)
            {
                Health = 0f;
                Destroyed = true;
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
