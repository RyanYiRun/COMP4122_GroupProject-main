using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// Fires a pooled projectile at the closest enemy in range. One instance per weapon;
    /// the evolution layer can add more or retune these fields later.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AutoWeapon : MonoBehaviour
    {
        [Header("Targeting")]
        [SerializeField, Min(0.1f)] private float range = 9f;
        [SerializeField, Min(0.05f)] private float fireInterval = 0.3f;

        [Header("Projectile")]
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField, Min(0.1f)] private float projectileSpeed = 15f;
        [SerializeField, Min(0f)] private float damage = 6f;
        [SerializeField, Min(0f)] private float knockback = 4f;
        [SerializeField, Min(0.05f)] private float projectileLifetime = 1.2f;
        [SerializeField, Min(1)] private int projectilePrewarm = 64;
        [SerializeField, Min(1)] private int projectileCapacity = 128;

        [Header("Volley")]
        [SerializeField, Min(1)] private int projectilesPerShot = 1;
        [SerializeField, Min(0f)] private float spreadDegrees = 12f;

        private ComponentPool<Projectile> projectiles;
        private float cooldown;
        private bool aimAtBossNext;

        // Tunables exposed for B's stat system (shop items and evolutions).
        public float Damage { get => damage; set => damage = Mathf.Max(0f, value); }

        public float FireInterval { get => fireInterval; set => fireInterval = Mathf.Max(0.05f, value); }

        public float Range { get => range; set => range = Mathf.Max(0.1f, value); }

        public float Knockback { get => knockback; set => knockback = Mathf.Max(0f, value); }

        public float ProjectileSpeed { get => projectileSpeed; set => projectileSpeed = Mathf.Max(0.1f, value); }

        /// <summary>Projectiles per shot, fanned out by spreadDegrees around the aim direction.</summary>
        public int ProjectilesPerShot { get => projectilesPerShot; set => projectilesPerShot = Mathf.Max(1, value); }

        private void Awake()
        {
            if (projectilePrefab == null)
            {
                Debug.LogError("AutoWeapon requires a projectile prefab.", this);
                enabled = false;
                return;
            }

            GameObject container = new GameObject("Projectiles");
            projectiles = new ComponentPool<Projectile>(projectilePrefab, container.transform, projectilePrewarm, projectileCapacity);
            cooldown = 0f;
        }

        private void Update()
        {
            cooldown -= Time.deltaTime;
            if (cooldown > 0f)
            {
                return;
            }

            // Every other volley goes to the boss and pierces minions, so a swarm cannot shield it.
            Enemy boss = aimAtBossNext ? Enemy.FindBoss(transform.position, range) : null;
            Enemy nearest = boss != null ? boss : Enemy.FindNearest(transform.position, range);
            if (nearest == null)
            {
                return;
            }

            aimAtBossNext = !aimAtBossNext;
            Vector2 origin = transform.position;
            Vector2 aim = ((Vector2)nearest.transform.position - origin).normalized;
            float firstAngle = -0.5f * (projectilesPerShot - 1) * spreadDegrees;

            for (int i = 0; i < projectilesPerShot; i++)
            {
                Projectile projectile = projectiles.Get();
                if (projectile == null)
                {
                    break;
                }

                projectile.Bind(projectiles.Release);
                Vector2 direction = Quaternion.Euler(0f, 0f, firstAngle + (i * spreadDegrees)) * aim;
                projectile.Fire(origin, direction, projectileSpeed, damage, knockback, projectileLifetime, boss);
            }

            cooldown = fireInterval;
        }
    }
}
