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

        [Header("Manual aim")]
        [Tooltip("Shown while the left mouse button aims; the Player Settings default cursor is used otherwise.")]
        [SerializeField] private Texture2D aimCursor;
        [SerializeField] private Vector2 aimCursorHotspot;

        [Header("Volley")]
        [SerializeField, Min(1)] private int projectilesPerShot = 1;
        [SerializeField, Min(0f)] private float spreadDegrees = 12f;

        private ComponentPool<Projectile> projectiles;
        private float cooldown;
        private bool aimAtBossNext;
        private bool aimCursorShown;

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

        private void OnDisable()
        {
            // The weapon is disabled when paused and between fights, so menus get the normal cursor back.
            ShowAimCursor(false);
        }

        private void ShowAimCursor(bool show)
        {
            if (show == aimCursorShown)
            {
                return;
            }

            aimCursorShown = show;
            Cursor.SetCursor(show ? aimCursor : null, show ? aimCursorHotspot : Vector2.zero, CursorMode.Auto);
        }

        private void Update()
        {
            ShowAimCursor(Input.GetMouseButton(0));
            cooldown -= Time.deltaTime;
            if (cooldown > 0f)
            {
                return;
            }

            Vector2 origin = transform.position;
            Enemy boss = null;
            if (!TryGetManualAim(origin, out Vector2 aim))
            {
                // Every other volley goes to the boss and pierces minions, so a swarm cannot shield it.
                boss = aimAtBossNext ? Enemy.FindBoss(origin, range) : null;
                Enemy nearest = boss != null ? boss : Enemy.FindNearest(origin, range);
                if (nearest == null)
                {
                    return;
                }

                aimAtBossNext = !aimAtBossNext;
                aim = ((Vector2)nearest.transform.position - origin).normalized;
            }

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

        /// <summary>Holding the left mouse button aims at the cursor instead of the nearest enemy.</summary>
        private static bool TryGetManualAim(Vector2 origin, out Vector2 aim)
        {
            aim = Vector2.zero;
            Camera view = Camera.main;
            if (!Input.GetMouseButton(0) || view == null)
            {
                return false;
            }

            Vector2 offset = (Vector2)view.ScreenToWorldPoint(Input.mousePosition) - origin;
            if (offset.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            aim = offset.normalized;
            return true;
        }
    }
}
