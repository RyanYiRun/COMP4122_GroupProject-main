using System;
using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// Player health, damage, healing and death. Publishes plain C# events; the HUD
    /// snapshot is assembled by <see cref="RunHudSource"/> so this stays independent of
    /// the coin and wave systems.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerHealth : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField, Min(1f)] private float maximumHealth = 100f;

        [SerializeField, Tooltip("Short window after a hit during which further contact damage is ignored.")]
        [Min(0f)] private float invulnerabilityDuration = 0.5f;

        /// <summary>Raised with (current, maximum) after every health change.</summary>
        public event Action<float, float> HealthChanged;

        /// <summary>Raised once when health reaches zero.</summary>
        public event Action Died;

        public float CurrentHealth { get; private set; }

        public float MaximumHealth => maximumHealth;

        public bool IsDead => CurrentHealth <= 0f;

        /// <summary>Multiplies incoming damage; set by B's stat system (armour items, evolutions).</summary>
        public float DamageTakenMultiplier { get; set; } = 1f;

        private float invulnerableUntil;

        /// <summary>
        /// Changes maximum health. Raising it also raises current health by the same amount;
        /// lowering it clamps current health. Never kills the player.
        /// </summary>
        public void SetMaximumHealth(float value)
        {
            if (IsDead)
            {
                return;
            }

            float newMaximum = Mathf.Max(1f, value);
            float gain = Mathf.Max(0f, newMaximum - maximumHealth);
            maximumHealth = newMaximum;
            CurrentHealth = Mathf.Clamp(CurrentHealth + gain, 1f, maximumHealth);
            HealthChanged?.Invoke(CurrentHealth, maximumHealth);
        }

        private void Awake()
        {
            maximumHealth = Mathf.Max(1f, maximumHealth);
            CurrentHealth = maximumHealth;
        }

        /// <summary>Applies damage; ignored while dead, invulnerable, or for non-positive amounts.</summary>
        public void TakeDamage(float amount)
        {
            if (amount <= 0f || IsDead || Time.time < invulnerableUntil)
            {
                return;
            }

            GameAudio.Play(GameAudio.Sfx.PlayerHurt);
            invulnerableUntil = Time.time + invulnerabilityDuration;
            CurrentHealth = Mathf.Max(0f, CurrentHealth - (amount * Mathf.Max(0f, DamageTakenMultiplier)));
            HealthChanged?.Invoke(CurrentHealth, maximumHealth);

            if (CurrentHealth <= 0f)
            {
                Died?.Invoke();
            }
        }

        /// <summary>Restores health; used by the shop's healing offers.</summary>
        public void Heal(float amount)
        {
            if (amount <= 0f || IsDead)
            {
                return;
            }

            CurrentHealth = Mathf.Min(maximumHealth, CurrentHealth + amount);
            HealthChanged?.Invoke(CurrentHealth, maximumHealth);
        }
    }
}