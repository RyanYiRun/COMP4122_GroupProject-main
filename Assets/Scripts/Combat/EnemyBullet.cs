using System;
using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// A pooled enemy projectile: slow, red with a black rim, damages the player on contact
    /// through the same squared-distance check the rest of the project uses.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyBullet : MonoBehaviour
    {
        private Action<EnemyBullet> releaseToPool;
        private Transform cachedTransform;
        private SpriteRenderer bodyRenderer;
        private Vector2 velocity;
        private float damage;
        private float lifetimeRemaining;
        private PlayerHealth target;
        private bool activeBullet;

        public bool IsActive => activeBullet;

        private void Awake()
        {
            cachedTransform = transform;
            bodyRenderer = GetComponent<SpriteRenderer>();
        }

        public void Bind(Action<EnemyBullet> release)
        {
            releaseToPool = release;
        }

        public void Fire(Vector2 origin, Vector2 direction, float speed, float projectileDamage, float lifetime, PlayerHealth player)
        {
            if (bodyRenderer != null && bodyRenderer.sprite == null)
            {
                bodyRenderer.sprite = BulletSpriteFactory.CreateCircle(new Color(0.9f, 0.16f, 0.18f));
            }

            cachedTransform.position = origin;
            velocity = direction.normalized * speed;
            damage = projectileDamage;
            lifetimeRemaining = lifetime;
            target = player;
            activeBullet = true;
        }

        private void Update()
        {
            if (!activeBullet)
            {
                return;
            }

            float dt = Time.deltaTime;
            Vector2 position = (Vector2)cachedTransform.position + (velocity * dt);
            cachedTransform.position = position;
            lifetimeRemaining -= dt;

            if (target != null && !target.IsDead)
            {
                // The player body is about 0.4 units across; add it to the bullet radius.
                const float hitRadius = 0.42f;
                if (((Vector2)target.transform.position - position).sqrMagnitude <= hitRadius * hitRadius)
                {
                    target.TakeDamage(damage);
                    Stop();
                    return;
                }
            }

            if (lifetimeRemaining <= 0f)
            {
                Stop();
            }
        }

        private void Stop()
        {
            activeBullet = false;
            releaseToPool?.Invoke(this);
        }
    }
}
