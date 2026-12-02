using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// The elite beetle's attack: a short flash-and-squash wind-up, then a fast lunge at the
    /// player. Regular enemies are shoved out of the way and the player is hit on contact.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChargeSkill : MonoBehaviour
    {
        private const float Interval = 1.5f;
        private const float CooldownJitter = 0.8f;
        private const float FirstCooldown = 0.5f;
        private const float Windup = 0.8f;
        private const float DashDuration = 0.45f;
        private const float DashSpeed = 16f;
        private const float Damage = 10f;
        private const float Recover = 0.8f;
        private const float TriggerRange = 7.5f;
        private const float HitRadius = 0.9f;

        private enum State
        {
            Ready,
            Windup,
            Dashing,
            Recover
        }

        private State state = State.Ready;
        private Enemy enemy;
        private PlayerHealth playerHealth;
        private Transform player;
        private SpriteRenderer body;
        private float timer;
        private float cooldown;
        private Vector2 direction;
        private bool hit;
        private float restScale = 1f;

        /// <summary>Called by the enemy when it spawns with a charging archetype.</summary>
        public void Begin(Enemy owner)
        {
            enemy = owner;
            playerHealth = owner.PlayerTarget;
            player = owner.ChaseTarget;
            body = GetComponent<SpriteRenderer>();
            restScale = Mathf.Max(0.1f, owner.Stats.visualScale);

            state = State.Ready;
            timer = 0f;
            cooldown = FirstCooldown;
            if (body != null)
            {
                body.color = Color.white;
            }

            transform.localScale = new Vector3(restScale, restScale, 1f);
        }

        /// <summary>Restores the chase and clears the telegraph, called when the enemy is released.</summary>
        public void Stop()
        {
            state = State.Ready;
            if (body != null)
            {
                body.color = Color.white;
            }

            if (enemy != null)
            {
                enemy.ChasePaused = false;
                enemy.SpriteOverride = null;
            }

            transform.localScale = new Vector3(restScale, restScale, 1f);
        }

        private void Update()
        {
            if (enemy == null || !enemy.IsAlive || player == null || playerHealth == null || playerHealth.IsDead)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            timer += dt;
            switch (state)
            {
                case State.Ready:
                    cooldown -= dt;
                    if (cooldown <= 0f && Vector2.Distance(transform.position, player.position) <= TriggerRange)
                    {
                        StartWindup();
                    }
                    break;

                case State.Windup:
                    if (body != null)
                    {
                        body.color = Color.Lerp(Color.white, new Color(1f, 0.5f, 0.35f), Mathf.PingPong(timer * 8f, 1f));
                    }

                    // Step through the curl poses so the ball forms smoothly instead of popping.
                    Sprite[] sequence = enemy.Stats != null ? enemy.Stats.telegraphFrames : null;
                    if (sequence != null && sequence.Length > 0)
                    {
                        float step = Windup / sequence.Length;
                        int index = Mathf.Clamp(Mathf.FloorToInt(timer / step), 0, sequence.Length - 1);
                        enemy.SpriteOverride = sequence[index];
                    }
                    else if (enemy.Stats != null && enemy.Stats.telegraphSprite != null)
                    {
                        enemy.SpriteOverride = enemy.Stats.telegraphSprite;
                    }

                    if (timer >= Windup)
                    {
                        state = State.Dashing;
                        timer = 0f;
                        hit = false;
                        enemy.SpriteOverride = null;
                        if (body != null)
                        {
                            body.color = new Color(1f, 0.6f, 0.4f);
                        }
                    }
                    break;

                case State.Dashing:
                    transform.position += (Vector3)(direction * (DashSpeed * dt));
                    PushCrowdAside(dt);
                    if (!hit && Vector2.Distance(transform.position, player.position) <= HitRadius)
                    {
                        hit = true;
                        playerHealth.TakeDamage(Damage);
                    }

                    if (timer >= DashDuration)
                    {
                        state = State.Recover;
                        timer = 0f;
                        if (body != null)
                        {
                            body.color = Color.white;
                        }

                        transform.localScale = new Vector3(restScale, restScale, 1f);
                    }
                    break;

                case State.Recover:
                    if (timer >= Recover)
                    {
                        state = State.Ready;
                        timer = 0f;
                        cooldown = NextCooldown();
                        enemy.ChasePaused = false;
                    }
                    break;
            }
        }

        // A little jitter desynchronises a group of elites, so three of them rarely lunge at
        // the same instant and the pressure keeps coming instead of arriving in one burst.
        private static float NextCooldown()
        {
            return Interval + Random.Range(0f, CooldownJitter);
        }

        private void StartWindup()
        {
            state = State.Windup;
            timer = 0f;
            enemy.ChasePaused = true;
            direction = ((Vector2)player.position - (Vector2)transform.position).normalized;
            GameAudio.Play(GameAudio.Sfx.Charge);
            transform.localScale = new Vector3(restScale * 1.12f, restScale * 0.88f, 1f);

            // The pill bug curls into a ball while it winds up.
            Sprite telegraph = enemy.Stats != null ? enemy.Stats.telegraphSprite : null;
            if (telegraph != null)
            {
                enemy.SpriteOverride = telegraph;
            }
        }

        private void PushCrowdAside(float dt)
        {
            Vector2 self = transform.position;
            var active = Enemy.Active;
            for (int i = 0; i < active.Count; i++)
            {
                Enemy other = active[i];
                if (other == null || !other.IsAlive || other == enemy || other.IsBoss)
                {
                    continue;
                }

                Vector2 delta = (Vector2)other.transform.position - self;
                float minDistance = 0.9f + other.BodyRadius;
                float sqr = delta.sqrMagnitude;
                if (sqr >= minDistance * minDistance)
                {
                    continue;
                }

                Vector2 push = sqr > 0.000001f ? delta.normalized : (Vector2)direction;
                float overlap = minDistance - Mathf.Sqrt(sqr);
                other.transform.position = (Vector2)other.transform.position + (push * (overlap * 8f * dt));
            }
        }
    }
}
