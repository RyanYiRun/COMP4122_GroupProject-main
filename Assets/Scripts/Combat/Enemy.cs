using System;
using System.Collections.Generic;
using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// Plain C# tuning data for one enemy archetype. Deliberately not a
    /// ScriptableObject so three people can merge without asset conflicts.
    /// </summary>
    [Serializable]
    public sealed class EnemyStats
    {
        [Tooltip("Stable id used by waves, drops and saves.")]
        public string id = "slime";

        [Min(1f)] public float maxHealth = 12f;

        [Min(0f)] public float moveSpeed = 2.4f;

        [Min(0f)] public float contactDamage = 5f;

        [Tooltip("Distance at which the enemy can hit the player. No colliders are involved.")]
        [Min(0.05f)] public float contactRange = 0.75f;

        [Min(0.05f)] public float attackInterval = 0.8f;

        [Range(0f, 1f)] public float knockbackResistance;

        [Min(0f)] public float knockbackDamping = 14f;

        [Min(0)] public int coinReward = 1;

        [Min(0.1f)] public float bodyRadius = 0.3f;

        [Min(0.1f)] public float visualScale = 0.6f;

        public Color tint = new Color(0.91f, 0.36f, 0.36f, 1f);

        [Min(1)] public int minWave = 1;

        [Min(0.01f)] public float spawnWeight = 1f;
    }

    /// <summary>
    /// A pooled enemy. Chases the player through Transform movement and hits through a
    /// squared-distance check, so it needs no Rigidbody2D or Collider2D.
    ///
    /// Lifecycle: the owner (wave director) calls Spawn when reusing an instance and
    /// Despawn / releases it through the pool when it dies. The GameObject is never destroyed here.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Enemy : MonoBehaviour
    {
        private const float StoppedVelocityThreshold = 0.0001f;

        private static readonly List<Enemy> ActiveEnemies = new List<Enemy>(512);

        /// <summary>Every alive enemy. Used for weapon targeting and projectile hit checks.</summary>
        public static IReadOnlyList<Enemy> Active => ActiveEnemies;

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Color hitFlashColor = Color.white;
        [SerializeField, Min(0f)] private float hitFlashDuration = 0.08f;

        [Header("Defaults")]
        [Tooltip("Used whenever Spawn is called without stats.")]
        [SerializeField] private EnemyStats defaultStats = new EnemyStats();

        [Header("Playfield")]
        [SerializeField, Tooltip("Half extents of the playable area; matches the camera (orthographic size 5.4 at 16:9).")]
        private Vector2 playfieldHalfExtents = new Vector2(9.6f, 5.4f);

        [SerializeField, Min(0f)] private float bodyRadius = 0.3f;

        private Transform cachedTransform;
        private Transform target;
        private PlayerHealth playerHealth;
        private EnemyStats activeStats;
        private Vector2 position;
        private Vector2 knockbackVelocity;
        private float currentHealth;
        private float nextAttackTime;
        private float flashUntil;
        private Color baseColor;
        private bool spawned;
        private bool dead;

        /// <summary>Raised once when health reaches zero. The owner releases the instance back to its pool.</summary>
        public event Action<Enemy> Died;

        public EnemyStats Stats => activeStats != null ? activeStats : defaultStats;

        public float CurrentHealth => currentHealth;

        public bool IsAlive => spawned && !dead;

        public float BodyRadius => activeStats != null ? activeStats.bodyRadius : bodyRadius;

        private void Awake()
        {
            cachedTransform = transform;

            if (bodyRenderer == null)
            {
                bodyRenderer = GetComponent<SpriteRenderer>();
            }

            if (bodyRenderer != null)
            {
                baseColor = bodyRenderer.color;
            }
        }

        private void OnDisable()
        {
            ActiveEnemies.Remove(this);
        }

        /// <summary>Initialises a pooled instance at the given world position.</summary>
        public void Spawn(Vector2 worldPosition, EnemyStats stats, Transform chaseTarget, PlayerHealth chaseHealth, float healthScale = 1f)
        {
            gameObject.SetActive(true);
            cachedTransform = transform;

            activeStats = stats != null ? stats : defaultStats;
            currentHealth = activeStats.maxHealth * Mathf.Max(0.1f, healthScale);
            target = chaseTarget;
            playerHealth = chaseHealth;
            knockbackVelocity = Vector2.zero;
            nextAttackTime = 0f;
            flashUntil = 0f;
            dead = false;
            spawned = true;
            position = ClampToPlayfield(worldPosition);
            cachedTransform.position = position;

            float scale = activeStats.visualScale;
            transform.localScale = new Vector3(scale, scale, 1f);

            if (bodyRenderer != null)
            {
                baseColor = activeStats.tint;
                bodyRenderer.color = baseColor;
            }

            if (!ActiveEnemies.Contains(this))
            {
                ActiveEnemies.Add(this);
            }
        }

        /// <summary>Returns the instance to its owner. Never destroys the GameObject.</summary>
        public void Despawn()
        {
            if (!spawned)
            {
                return;
            }

            spawned = false;
            dead = true;
            target = null;
            playerHealth = null;
            knockbackVelocity = Vector2.zero;
            ActiveEnemies.Remove(this);
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!spawned || dead)
            {
                return;
            }

            float dt = Time.deltaTime;
            position = cachedTransform.position;

            if (target != null)
            {
                Vector2 toTarget = (Vector2)target.position - position;
                float contactRange = activeStats.contactRange;

                if (toTarget.sqrMagnitude > contactRange * contactRange)
                {
                    position += toTarget.normalized * (activeStats.moveSpeed * dt);
                }
                else if (playerHealth != null && Time.time >= nextAttackTime)
                {
                    nextAttackTime = Time.time + activeStats.attackInterval;
                    playerHealth.TakeDamage(activeStats.contactDamage);
                }
            }

            if (knockbackVelocity.sqrMagnitude > StoppedVelocityThreshold)
            {
                position += knockbackVelocity * dt;
                knockbackVelocity = Vector2.MoveTowards(
                    knockbackVelocity,
                    Vector2.zero,
                    activeStats.knockbackDamping * dt);
            }

            position = ClampToPlayfield(position);
            cachedTransform.position = position;

            if (bodyRenderer != null && flashUntil > 0f)
            {
                if (Time.time < flashUntil)
                {
                    bodyRenderer.color = hitFlashColor;
                }
                else
                {
                    bodyRenderer.color = baseColor;
                    flashUntil = 0f;
                }
            }
        }

        /// <summary>Applies damage and knockback. The impulse is a velocity change in world units per second.</summary>
        public void TakeDamage(float amount, Vector2 knockbackImpulse)
        {
            if (!spawned || dead || amount <= 0f)
            {
                return;
            }

            currentHealth -= amount;

            if (bodyRenderer != null)
            {
                bodyRenderer.color = hitFlashColor;
                flashUntil = Time.time + hitFlashDuration;
            }

            if (currentHealth > 0f)
            {
                float resistance = Mathf.Clamp01(activeStats.knockbackResistance);
                knockbackVelocity += knockbackImpulse * (1f - resistance);
                return;
            }

            currentHealth = 0f;
            Die();
        }

        private void Die()
        {
            if (dead)
            {
                return;
            }

            dead = true;
            ActiveEnemies.Remove(this);

            Action<Enemy> handler = Died;
            if (handler != null)
            {
                handler(this);
                return;
            }

            Despawn();
        }

        private Vector2 ClampToPlayfield(Vector2 candidate)
        {
            if (activeStats == null)
            {
                activeStats = defaultStats;
            }

            float halfX = Mathf.Max(0f, playfieldHalfExtents.x - BodyRadius);
            float halfY = Mathf.Max(0f, playfieldHalfExtents.y - BodyRadius);
            candidate.x = Mathf.Clamp(candidate.x, -halfX, halfX);
            candidate.y = Mathf.Clamp(candidate.y, -halfY, halfY);
            return candidate;
        }

        /// <summary>Finds the closest alive enemy to a point within range.</summary>
        public static Enemy FindNearest(Vector2 point, float maxRange)
        {
            Enemy best = null;
            float bestSqr = maxRange * maxRange;

            for (int i = ActiveEnemies.Count - 1; i >= 0; i--)
            {
                Enemy enemy = ActiveEnemies[i];
                if (enemy == null || !enemy.IsAlive)
                {
                    continue;
                }

                float sqr = ((Vector2)enemy.cachedTransform.position - point).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = enemy;
                }
            }

            return best;
        }
    }
}