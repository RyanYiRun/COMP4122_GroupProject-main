using System;
using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// A pooled projectile. Moves in a straight line and resolves hits through squared
    /// distance checks against <see cref="Enemy.Active"/>; no colliders or Rigidbodies.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Projectile : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float hitRadius = 0.18f;
        [SerializeField, Tooltip("Optional; when empty the renderer is found on this object and gets the round bullet look.")]
        private SpriteRenderer bodyRenderer;

        private static Sprite sharedBulletSprite;

        private Action<Projectile> releaseToPool;
        private Transform cachedTransform;
        private Vector2 velocity;
        private float damage;
        private float knockback;
        private float lifetimeRemaining;
        private bool activeProjectile;
        private Enemy onlyTarget;

        public bool IsActive => activeProjectile;

        private void Awake()
        {
            cachedTransform = transform;
            if (bodyRenderer == null)
            {
                bodyRenderer = GetComponent<SpriteRenderer>();
            }

            if (bodyRenderer != null)
            {
                // Round yellow shot with a black rim, drawn in code so the player and enemy
                // bullets stay visually consistent.
                if (sharedBulletSprite == null)
                {
                    sharedBulletSprite = BulletSpriteFactory.CreateCircle(new Color(1f, 0.86f, 0.2f));
                }

                bodyRenderer.sprite = sharedBulletSprite;
            }
        }

        public void Bind(Action<Projectile> release)
        {
            releaseToPool = release;
        }

        /// <summary>With <paramref name="target"/> set, the shot passes through every other enemy.</summary>
        public void Fire(Vector2 origin, Vector2 direction, float speed, float projectileDamage, float knockbackImpulse, float lifetime, Enemy target = null)
        {
            GameAudio.Play(GameAudio.Sfx.Shoot);
            onlyTarget = target;
            cachedTransform.position = origin;
            // Point the bolt along its travel so the stretched sprite reads as a shot.
            cachedTransform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            velocity = direction * speed;
            damage = projectileDamage;
            knockback = knockbackImpulse;
            lifetimeRemaining = lifetime;
            activeProjectile = true;
        }

        private void Update()
        {
            if (!activeProjectile)
            {
                return;
            }

            float dt = Time.deltaTime;
            Vector2 position = (Vector2)cachedTransform.position + (velocity * dt);
            cachedTransform.position = position;
            lifetimeRemaining -= dt;

            Enemy hit = FindHit(position);
            if (hit != null)
            {
                hit.TakeDamage(damage, velocity.normalized * knockback);
                Stop();
                return;
            }

            if (lifetimeRemaining <= 0f)
            {
                Stop();
            }
        }

        private void Stop()
        {
            activeProjectile = false;
            releaseToPool?.Invoke(this);
        }

        private Enemy FindHit(Vector2 position)
        {
            Enemy best = null;
            float bestSqr = float.MaxValue;
            var active = Enemy.Active;

            for (int i = 0; i < active.Count; i++)
            {
                Enemy enemy = active[i];
                if (enemy == null || !enemy.IsAlive || (onlyTarget != null && onlyTarget.IsAlive && enemy != onlyTarget))
                {
                    continue;
                }

                float combinedRadius = hitRadius + enemy.BodyRadius;
                float radiusSqr = combinedRadius * combinedRadius;
                float sqr = ((Vector2)enemy.transform.position - position).sqrMagnitude;
                if (sqr <= radiusSqr && sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = enemy;
                }
            }

            return best;
        }
    }
}
