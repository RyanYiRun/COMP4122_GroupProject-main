using System.Collections.Generic;
using COMP4122.Combat;
using UnityEngine;

namespace COMP4122.Flow
{
    /// <summary>
    /// The run's stat sheet. Base values are read once from A's components; every shop item,
    /// event and evolution adds modifiers, and Apply pushes the totals back to combat.
    /// </summary>
    public sealed class PlayerStats
    {
        private readonly Dictionary<StatId, float> baseValues = new Dictionary<StatId, float>();
        private readonly List<StatModifier> modifiers = new List<StatModifier>();

        public void SetBase(StatId stat, float value)
        {
            baseValues[stat] = value;
        }

        public void AddModifiers(IEnumerable<StatModifier> mods)
        {
            if (mods != null)
            {
                modifiers.AddRange(mods);
            }
        }

        public float Get(StatId stat)
        {
            baseValues.TryGetValue(stat, out float total);
            float multiplier = 1f;
            for (int i = 0; i < modifiers.Count; i++)
            {
                StatModifier mod = modifiers[i];
                if (mod.Stat != stat)
                {
                    continue;
                }

                if (mod.Op == ModifierOp.Add)
                {
                    total += mod.Value;
                }
                else
                {
                    multiplier *= mod.Value;
                }
            }

            return total * multiplier;
        }

        public void CaptureBase(AutoWeapon weapon, PlayerController controller, PlayerHealth health)
        {
            if (weapon != null)
            {
                SetBase(StatId.Damage, weapon.Damage);
                SetBase(StatId.FireInterval, weapon.FireInterval);
                SetBase(StatId.Range, weapon.Range);
                SetBase(StatId.Knockback, weapon.Knockback);
                SetBase(StatId.ProjectileSpeed, weapon.ProjectileSpeed);
                SetBase(StatId.ProjectilesPerShot, weapon.ProjectilesPerShot);
            }

            if (controller != null)
            {
                SetBase(StatId.MoveSpeed, controller.MoveSpeed);
            }

            if (health != null)
            {
                SetBase(StatId.MaxHealth, health.MaximumHealth);
            }

            SetBase(StatId.DamageTaken, 1f);
        }

        public void Apply(AutoWeapon weapon, PlayerController controller, PlayerHealth health)
        {
            if (weapon != null)
            {
                weapon.Damage = Get(StatId.Damage);
                weapon.FireInterval = Get(StatId.FireInterval);
                weapon.Range = Get(StatId.Range);
                weapon.Knockback = Get(StatId.Knockback);
                weapon.ProjectileSpeed = Get(StatId.ProjectileSpeed);
                weapon.ProjectilesPerShot = Mathf.RoundToInt(Get(StatId.ProjectilesPerShot));
            }

            if (controller != null)
            {
                controller.MoveSpeed = Get(StatId.MoveSpeed);
            }

            if (health != null)
            {
                health.DamageTakenMultiplier = Get(StatId.DamageTaken);
                float maxHealth = Get(StatId.MaxHealth);
                if (!Mathf.Approximately(maxHealth, health.MaximumHealth))
                {
                    health.SetMaximumHealth(maxHealth);
                }
            }
        }
    }
}
