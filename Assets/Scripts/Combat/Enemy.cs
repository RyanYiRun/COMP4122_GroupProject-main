using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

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

        [Min(1f)] public float maxHealth = 3f;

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

        [Tooltip("Per-archetype walk frames. When set they replace the shared Animator cycle, so each enemy type keeps its own creature and its own animation.")]
        public Sprite[] walkFrames;

        [Tooltip("Seconds per walk frame for this archetype.")]
        public float frameSeconds = 0.09f;

        [Tooltip("How many of this type spawn together on one spawn tick.")]
        [Min(1)] public int spawnCount = 1;

        [Tooltip("Elites with this set periodically wind up and charge the player.")]
        public bool charges;

        [Tooltip("Pose shown while a charge winds up (elite pill bug curls into a ball).")]
        public Sprite telegraphSprite;

        [Tooltip("Sequence played while a charge winds up, stepped evenly across the wind-up.")]
        public Sprite[] telegraphFrames;

        [Tooltip("Squash and stretch while walking; 0.09 is the default, heavies read better higher.")]
        [Range(0f, 0.3f)] public float walkBounce = 0.09f;

        [Tooltip("Ranged elites walk the player down while shooting instead of only touching.")]
        public bool ranged;

        [Tooltip("Seconds between shots for a ranged archetype.")]
        public float shotInterval = 2f;

        [Tooltip("Enemy bullet speed in world units per second.")]
        public float shotSpeed = 4.5f;

        [Tooltip("Damage per enemy bullet.")]
        public float shotDamage = 4f;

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
        [SerializeField] private Sprite[] bossWalkFrames;
        [SerializeField] private Color hitFlashColor = Color.white;
        // The boss is drawn untinted (white), so a white flash would not show on it.
        [SerializeField] private Color bossHitFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
        [SerializeField, Min(0f)] private float hitFlashDuration = 0.08f;

        [Header("Defaults")]
        [Tooltip("Used whenever Spawn is called without stats.")]
        [SerializeField] private EnemyStats defaultStats = new EnemyStats();

        [Header("Playfield")]
        [SerializeField, Tooltip("Half extents of the playable area; matches the camera (orthographic size 5.4 at 16:9).")]
        private Vector2 playfieldHalfExtents = new Vector2(9.6f, 5.4f);

        [SerializeField, Min(0f)] private float bodyRadius = 0.3f;

        private Transform cachedTransform;
        private Animator cachedAnimator;
        private static readonly int IsMovingParameter = Animator.StringToHash("IsMoving");
        private const float BossAnimationFrameDuration = 0.125f;
        private Sprite defaultSprite;
        private GameObject bossHealthBarRoot;
        private Image bossHealthBarFill;
        private Color bossHealthBarColor = Color.white;
        private float maxHealth;
        private float bossAnimationTimer;
        private int bossFrameIndex;
        private bool isBoss;
        private bool useFrameCycle;
        private float walkTimer;
        private int walkFrameIndex;
        private Transform target;
        private PlayerHealth playerHealth;
        private EnemyStats activeStats;
        private Vector2 position;
        private Vector2 knockbackVelocity;
        private float currentHealth;
        private float nextAttackTime;
        private float nextShotTime;
        private float flashUntil;
        private Color baseColor;
        private bool spawned;
        private bool dead;

        /// <summary>Raised once when health reaches zero. The owner releases the instance back to its pool.</summary>
        public event Action<Enemy> Died;

        public EnemyStats Stats => activeStats != null ? activeStats : defaultStats;

        public float CurrentHealth => currentHealth;

        public bool IsAlive => spawned && !dead;

        /// <summary>True while this instance runs the boss stats; the boss keeps a rest pose.</summary>
        public bool IsBoss => isBoss;

        /// <summary>Set by <see cref="BossController"/> while a skill runs, so the boss does not chase.</summary>
        public bool ChasePaused { get; set; }

        public Transform ChaseTarget => target;

        public PlayerHealth PlayerTarget => playerHealth;

        /// <summary>Pins the body sprite while a skill plays; null restores the walk animation.</summary>
        public Sprite SpriteOverride { get; set; }

        public float BodyRadius => activeStats != null ? activeStats.bodyRadius : bodyRadius;

        private void Awake()
        {
            cachedTransform = transform;
            cachedAnimator = GetComponent<Animator>();

            // Added in code so the prefab rebuild tool keeps producing animated enemies.
            if (!TryGetComponent(out CharacterBob bob))
            {
                bob = gameObject.AddComponent<CharacterBob>();
            }

            bob.Bind(this);

            if (bodyRenderer == null)
            {
                bodyRenderer = GetComponent<SpriteRenderer>();
            }

            if (bodyRenderer != null)
            {
                baseColor = bodyRenderer.color;
                defaultSprite = bodyRenderer.sprite;
            }

            Transform healthBar = transform.Find("Boss Health Bar");
            if (healthBar != null)
            {
                bossHealthBarRoot = healthBar.gameObject;
                Transform fill = healthBar.Find("Fill");
                if (fill != null)
                {
                    bossHealthBarFill = fill.GetComponent<Image>();
                    if (bossHealthBarFill != null)
                    {
                        bossHealthBarColor = bossHealthBarFill.color;
                    }
                }

                bossHealthBarRoot.SetActive(false);
            }
        }

        private void OnDisable()
        {
            ActiveEnemies.Remove(this);

            // The slam warning and ring are separate root objects, so they must be hidden here
            // too: a boss that dies mid-skill is deactivated without going through Despawn.
            if (TryGetComponent(out BossController bossBrain))
            {
                bossBrain.Stop();
            }

            if (TryGetComponent(out ChargeSkill charge))
            {
                charge.Stop();
            }
        }

        /// <summary>Initialises a pooled instance at the given world position.</summary>
        public void Spawn(Vector2 worldPosition, EnemyStats stats, Transform chaseTarget, PlayerHealth chaseHealth, float healthScale = 1f)
        {
            gameObject.SetActive(true);
            cachedTransform = transform;

            activeStats = stats != null ? stats : defaultStats;
            maxHealth = activeStats.maxHealth * Mathf.Max(0.1f, healthScale);
            currentHealth = maxHealth;
            target = chaseTarget;
            playerHealth = chaseHealth;
            knockbackVelocity = Vector2.zero;
            nextAttackTime = 0f;
            nextShotTime = Time.time + Mathf.Max(0.2f, activeStats.shotInterval);
            flashUntil = 0f;
            dead = false;
            spawned = true;
            isBoss = activeStats.id == "boss";
            // Per-type walk frames replace the shared Animator cycle so each archetype keeps
            // its own creature while still animating.
            useFrameCycle = !isBoss && activeStats.walkFrames != null && activeStats.walkFrames.Length > 0;
            walkTimer = 0f;
            walkFrameIndex = 0;
            bossAnimationTimer = 0f;
            bossFrameIndex = 0;
            position = ClampToPlayfield(worldPosition);
            cachedTransform.position = position;

            float scale = activeStats.visualScale;
            cachedTransform.localScale = new Vector3(scale, scale, 1f);

            // The boss runs its own skill AI: charge up close, telegraphed jump slam far away.
            if (!TryGetComponent(out BossController bossBrain))
            {
                bossBrain = gameObject.AddComponent<BossController>();
            }

            bossBrain.enabled = isBoss;
            if (isBoss)
            {
                bossBrain.Begin(this);
            }

            // Charging elites get their own lightweight lunge skill.
            if (!TryGetComponent(out ChargeSkill charge))
            {
                charge = gameObject.AddComponent<ChargeSkill>();
            }

            charge.enabled = activeStats.charges;
            if (activeStats.charges)
            {
                charge.Begin(this);
            }

            // Heavier creatures get a stronger walk wobble.
            if (TryGetComponent(out CharacterBob bob))
            {
                bob.MoveBounce = activeStats.walkBounce;
            }

            if (cachedAnimator != null)
            {
                bool animatorWasDisabled = !cachedAnimator.enabled;
                cachedAnimator.enabled = !isBoss && !useFrameCycle;
                if (!isBoss && !useFrameCycle)
                {
                    if (animatorWasDisabled)
                    {
                        cachedAnimator.Rebind();
                    }

                    cachedAnimator.SetBool(IsMovingParameter, false);
                }
            }

            if (bodyRenderer != null)
            {
                baseColor = isBoss ? Color.white : activeStats.tint;
                bodyRenderer.color = baseColor;
                bodyRenderer.flipX = false;

                if (isBoss)
                {
                    if (bossWalkFrames != null && bossWalkFrames.Length > 0)
                    {
                        bodyRenderer.sprite = bossWalkFrames[0];
                    }
                    else
                    {
                        Debug.LogError("Boss enemy requires boss walk sprites.", this);
                    }
                }
                else if (useFrameCycle)
                {
                    bodyRenderer.sprite = activeStats.walkFrames[0];
                }
                else if (defaultSprite != null)
                {
                    bodyRenderer.sprite = defaultSprite;
                }
            }

            if (bossHealthBarRoot != null)
            {
                bossHealthBarRoot.SetActive(isBoss);
            }

            UpdateBossHealthBar();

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
            if (TryGetComponent(out BossController bossBrain))
            {
                bossBrain.Stop();
                bossBrain.enabled = false;
            }

            isBoss = false;
            useFrameCycle = false;
            target = null;
            playerHealth = null;
            knockbackVelocity = Vector2.zero;
            ActiveEnemies.Remove(this);

            if (bossHealthBarRoot != null)
            {
                bossHealthBarRoot.SetActive(false);
            }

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
            Vector2 frameStartPosition = position;

            if (target != null && !ChasePaused)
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

            if (activeStats.ranged && playerHealth != null && !playerHealth.IsDead && Time.time >= nextShotTime)
            {
                nextShotTime = Time.time + Mathf.Max(0.2f, activeStats.shotInterval);
                Vector2 shotDirection = (Vector2)playerHealth.transform.position - position;
                if (shotDirection.sqrMagnitude > 0.001f)
                {
                    EnemyBulletPool.Fire(position, shotDirection.normalized, activeStats.shotSpeed,
                        activeStats.shotDamage, 6f, playerHealth);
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

            Vector2 frameMovement = position - frameStartPosition;
            bool isMoving = frameMovement.sqrMagnitude > 0.000001f;
            if (bodyRenderer != null && Mathf.Abs(frameMovement.x) > 0.000001f)
            {
                bodyRenderer.flipX = frameMovement.x < 0f;
            }

            if (isBoss)
            {
                UpdateBossAnimation(isMoving);
            }
            else if (useFrameCycle)
            {
                UpdateWalkFrames(isMoving);
            }
            else if (cachedAnimator != null && cachedAnimator.enabled)
            {
                cachedAnimator.SetBool(IsMovingParameter, isMoving);
            }

            if (bodyRenderer != null && flashUntil > 0f)
            {
                if (Time.time < flashUntil)
                {
                    bodyRenderer.color = isBoss ? bossHitFlashColor : hitFlashColor;
                }
                else
                {
                    bodyRenderer.color = baseColor;
                    flashUntil = 0f;
                    if (bossHealthBarFill != null)
                    {
                        bossHealthBarFill.color = bossHealthBarColor;
                    }
                }
            }
        }

        private void UpdateBossAnimation(bool isMoving)
        {
            if (bodyRenderer == null || bossWalkFrames == null || bossWalkFrames.Length == 0)
            {
                return;
            }

            if (!isMoving)
            {
                bossAnimationTimer = 0f;
                bossFrameIndex = 0;
                bodyRenderer.sprite = bossWalkFrames[0];
                return;
            }

            bossAnimationTimer += Time.deltaTime;
            while (bossAnimationTimer >= BossAnimationFrameDuration)
            {
                bossAnimationTimer -= BossAnimationFrameDuration;
                bossFrameIndex = (bossFrameIndex + 1) % bossWalkFrames.Length;
            }

            bodyRenderer.sprite = bossWalkFrames[bossFrameIndex];
        }

        /// <summary>Walks the archetype's own frames, so each enemy type has its own creature and motion.</summary>
        private void UpdateWalkFrames(bool isMoving)
        {
            Sprite[] frames = activeStats != null ? activeStats.walkFrames : null;
            if (bodyRenderer == null || frames == null || frames.Length == 0)
            {
                return;
            }

            // Skills can pin a pose (the elite curls up before it charges).
            if (SpriteOverride != null)
            {
                bodyRenderer.sprite = SpriteOverride;
                return;
            }

            if (!isMoving)
            {
                walkTimer = 0f;
                walkFrameIndex = 0;
                bodyRenderer.sprite = frames[0];
                return;
            }

            walkTimer += Time.deltaTime;
            float step = Mathf.Max(0.02f, activeStats.frameSeconds);
            while (walkTimer >= step)
            {
                walkTimer -= step;
                walkFrameIndex = (walkFrameIndex + 1) % frames.Length;
            }

            bodyRenderer.sprite = frames[walkFrameIndex];
        }

        private void UpdateBossHealthBar()
        {
            if (bossHealthBarFill != null)
            {
                bossHealthBarFill.fillAmount = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
            }
        }



        /// <summary>Applies damage and knockback. The impulse is a velocity change in world units per second.</summary>
        public void TakeDamage(float amount, Vector2 knockbackImpulse)
        {
            if (!spawned || dead || amount <= 0f)
            {
                return;
            }

            GameAudio.Play(GameAudio.Sfx.Hit);

            currentHealth -= amount;
            UpdateBossHealthBar();

            if (bodyRenderer != null)
            {
                bodyRenderer.color = isBoss ? bossHitFlashColor : hitFlashColor;
                flashUntil = Time.time + hitFlashDuration;

                // The bar barely moves per hit at boss health levels, so flash it white too.
                if (isBoss && bossHealthBarFill != null)
                {
                    bossHealthBarFill.color = Color.white;
                }
            }

            if (currentHealth > 0f)
            {
                float resistance = Mathf.Clamp01(activeStats.knockbackResistance);
                knockbackVelocity += knockbackImpulse * (1f - resistance);
                return;
            }

            currentHealth = 0f;
            UpdateBossHealthBar();
            Die();
        }

        private void Die()
        {
            if (dead)
            {
                return;
            }

            dead = true;
            GameAudio.Play(GameAudio.Sfx.EnemyDie);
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
        /// <summary>Returns a living boss within range, or null.</summary>
        public static Enemy FindBoss(Vector2 point, float maxRange)
        {
            for (int i = 0; i < ActiveEnemies.Count; i++)
            {
                Enemy enemy = ActiveEnemies[i];
                if (enemy != null && enemy.isBoss && enemy.IsAlive &&
                    ((Vector2)enemy.cachedTransform.position - point).sqrMagnitude <= maxRange * maxRange)
                {
                    return enemy;
                }
            }

            return null;
        }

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
