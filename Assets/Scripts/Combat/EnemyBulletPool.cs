using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// Fixed-size pool of <see cref="EnemyBullet"/> instances, created once by the wave director
    /// so ranged enemies never have to instantiate anything during play.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyBulletPool : MonoBehaviour
    {
        private const int Prewarm = 16;
        private const int Capacity = 64;

        /// <summary>The pool for the current scene, or null when no combat rig is running.</summary>
        public static EnemyBulletPool Instance { get; private set; }

        private ComponentPool<EnemyBullet> bullets;

        /// <summary>Fires one bullet when a pool exists; silently ignored otherwise.</summary>
        public static void Fire(Vector2 origin, Vector2 direction, float speed, float damage, float lifetime, PlayerHealth target)
        {
            EnemyBulletPool pool = Instance;
            if (pool != null)
            {
                pool.FireInternal(origin, direction, speed, damage, lifetime, target);
            }
        }

        /// <summary>Creates a pool under the given parent and returns it.</summary>
        public static EnemyBulletPool Create(Transform parent)
        {
            GameObject root = new GameObject("[Enemy Bullets]");
            root.transform.SetParent(parent, false);
            return root.AddComponent<EnemyBulletPool>();
        }

        private void Awake()
        {
            Instance = this;
            Build();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Build()
        {
            GameObject template = new GameObject("Enemy Bullet Template");
            template.transform.SetParent(transform, false);
            SpriteRenderer renderer = template.AddComponent<SpriteRenderer>();
            renderer.sprite = BulletSpriteFactory.CreateCircle(new Color(0.9f, 0.16f, 0.18f));
            renderer.sortingOrder = 45;
            template.transform.localScale = new Vector3(0.22f, 0.22f, 1f);
            EnemyBullet bullet = template.AddComponent<EnemyBullet>();
            template.SetActive(false);

            bullets = new ComponentPool<EnemyBullet>(bullet, transform, Prewarm, Capacity);
        }

        private void FireInternal(Vector2 origin, Vector2 direction, float speed, float damage, float lifetime, PlayerHealth target)
        {
            EnemyBullet bullet = bullets.Get();
            if (bullet == null)
            {
                return;
            }

            bullet.Bind(bullets.Release);
            bullet.Fire(origin, direction, speed, damage, lifetime, target);
        }
    }
}
