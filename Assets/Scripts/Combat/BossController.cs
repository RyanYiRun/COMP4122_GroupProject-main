using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// Boss skill AI built from the art we have: a charge for close range and a telegraphed
    /// jump slam for long range. Each skill runs wind-up -> action -> recovery, and the slam
    /// paints a red warning disc on the landing spot before the boss leaves the ground.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossController : MonoBehaviour
    {
        private const float SkillCooldown = 1.6f;
        private const float ChargeWindup = 0.5f;
        private const float ChargeDuration = 0.35f;
        private const float ChargeRecovery = 0.8f;
        private const float ChargeSpeed = 16f;
        private const float ChargeDamage = 12f;
        private const float SlamWindup = 0.7f;
        private const float JumpDuration = 0.5f;
        private const float SlamRecovery = 0.9f;
        private const float SlamRadius = 2.6f;
        private const float RingExpandDuration = 0.4f;
        private const float SlamDamage = 10f;
        private const float HitRadius = 0.9f;
        private const float HalfPlayfieldX = 8.6f;
        private const float HalfPlayfieldY = 4.4f;

        private enum State
        {
            Ready,
            ChargeWindup,
            Charging,
            ChargeRecover,
            SlamWindup,
            Jumping,
            SlamRecover
        }

        private Enemy enemy;
        private PlayerHealth playerHealth;
        private Transform player;
        private Transform warningRoot;
        private Transform ringRoot;
        private SpriteRenderer ringRenderer;

        private State state = State.Ready;
        private float stateTimer;
        private float cooldown;
        private bool nextIsCharge;
        private Vector2 chargeDirection;
        private Vector2 slamTarget;
        private Vector2 jumpStart;
        private float ringRadius;
        private bool ringHit;
        private bool chargeHit;
        private float restScale = 1.8f;

        /// <summary>Called by the enemy each time it spawns as the boss.</summary>
        public void Begin(Enemy owner)
        {
            enemy = owner;
            playerHealth = owner.PlayerTarget;
            player = owner.ChaseTarget;
            restScale = Mathf.Max(0.1f, owner.Stats.visualScale);

            EnsureVisuals();
            transform.localScale = new Vector3(restScale, restScale, 1f);

            state = State.Ready;
            cooldown = 1.2f;
            stateTimer = 0f;
            nextIsCharge = true;
            HideVisuals();
        }

        /// <summary>Stops any skill and restores the chase, called when the boss is released.</summary>
        public void Stop()
        {
            state = State.Ready;
            HideVisuals();
            if (enemy != null)
            {
                enemy.ChasePaused = false;
                transform.localScale = new Vector3(restScale, restScale, 1f);
            }
        }

        private void EnsureVisuals()
        {
            if (warningRoot == null)
            {
                GameObject warning = new GameObject("[Boss Slam Warning]");
                SpriteRenderer warningRenderer = warning.AddComponent<SpriteRenderer>();
                warningRenderer.sprite = BulletSpriteFactory.CreateDisc(new Color(1f, 0.16f, 0.16f, 0.55f));
                warningRenderer.sortingOrder = 3;
                warningRoot = warning.transform;
            }

            if (ringRoot == null)
            {
                GameObject ring = new GameObject("[Boss Slam Ring]");
                ringRenderer = ring.AddComponent<SpriteRenderer>();
                ringRenderer.sprite = BulletSpriteFactory.CreateRing(new Color(1f, 0.6f, 0.2f, 0.9f));
                ringRenderer.sortingOrder = 30;
                ringRoot = ring.transform;
            }
        }

        private void HideVisuals()
        {
            if (warningRoot != null)
            {
                warningRoot.gameObject.SetActive(false);
            }

            if (ringRoot != null)
            {
                ringRoot.gameObject.SetActive(false);
            }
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

            stateTimer += dt;
            switch (state)
            {
                case State.Ready:
                    cooldown -= dt;
                    if (cooldown <= 0f)
                    {
                        ChooseSkill();
                    }
                    break;

                case State.ChargeWindup:
                    // Flash between red and the rest colour to telegraph the lunge.
                    float pulse = Mathf.PingPong(stateTimer * 8f, 1f);
                    SetBodyColor(Color.Lerp(Color.white, new Color(1f, 0.35f, 0.35f), pulse));
                    if (stateTimer >= ChargeWindup)
                    {
                        state = State.Charging;
                        stateTimer = 0f;
                        chargeHit = false;
                        SetBodyColor(new Color(1f, 0.45f, 0.45f));
                    }
                    break;

                case State.Charging:
                    transform.position += (Vector3)(chargeDirection * (ChargeSpeed * dt));
                    PushCrowdAside(dt);
                    if (!chargeHit && Vector2.Distance(transform.position, player.position) <= HitRadius)
                    {
                        chargeHit = true;
                        playerHealth.TakeDamage(ChargeDamage);
                    }

                    if (stateTimer >= ChargeDuration)
                    {
                        state = State.ChargeRecover;
                        stateTimer = 0f;
                        transform.localScale = new Vector3(restScale, restScale, 1f);
                        enemy.ChasePaused = false;
                    }
                    break;

                case State.ChargeRecover:
                    if (stateTimer >= ChargeRecovery)
                    {
                        FinishSkill();
                    }
                    break;

                case State.SlamWindup:
                    // The warning pulses so the landing spot is unmistakable.
                    float warningScale = SlamRadius * 2f * (0.92f + 0.08f * Mathf.PingPong(stateTimer * 6f, 1f));
                    warningRoot.localScale = new Vector3(warningScale, warningScale, 1f);
                    if (stateTimer >= SlamWindup)
                    {
                        state = State.Jumping;
                        stateTimer = 0f;
                        jumpStart = transform.position;
                    }
                    break;

                case State.Jumping:
                    float t = Mathf.Clamp01(stateTimer / JumpDuration);
                    Vector2 ground = Vector2.Lerp(jumpStart, slamTarget, t);
                    float hop = Mathf.Sin(t * Mathf.PI) * 1.4f;
                    transform.position = ground + (Vector2.up * hop);

                    if (stateTimer >= JumpDuration)
                    {
                        transform.position = slamTarget;
                        transform.localScale = new Vector3(restScale, restScale, 1f);
                        warningRoot.gameObject.SetActive(false);
                        ringRoot.gameObject.SetActive(true);
                        ringRoot.position = slamTarget;
                        ringRadius = 0.4f;
                        ringHit = false;
                        ringRenderer.color = new Color(1f, 0.6f, 0.2f, 0.9f);
                        GameAudio.Play(GameAudio.Sfx.Slam);
                        state = State.SlamRecover;
                        stateTimer = 0f;
                    }
                    break;

                case State.SlamRecover:
                    float expand = (SlamRadius - 0.4f) / RingExpandDuration;
                    ringRadius = Mathf.Min(SlamRadius, ringRadius + (expand * dt));
                    ringRoot.localScale = new Vector3(ringRadius * 2f, ringRadius * 2f, 1f);

                    if (!ringHit)
                    {
                        float distance = Vector2.Distance(player.position, slamTarget);
                        if (Mathf.Abs(distance - ringRadius) <= 0.55f)
                        {
                            ringHit = true;
                            playerHealth.TakeDamage(SlamDamage);
                        }
                    }

                    if (stateTimer >= SlamRecovery)
                    {
                        ringRoot.gameObject.SetActive(false);
                        enemy.ChasePaused = false;
                        FinishSkill();
                    }
                    break;
            }
        }

        private void ChooseSkill()
        {
            // The arena is small, so the boss simply alternates the two skills instead of
            // picking by distance.
            if (nextIsCharge)
            {
                StartCharge();
            }
            else
            {
                StartSlam();
            }

            nextIsCharge = !nextIsCharge;
        }

        /// <summary>Shoves regular enemies out of the charge path so the boss is never blocked by the crowd.</summary>
        private void PushCrowdAside(float dt)
        {
            Vector2 bossPosition = transform.position;
            var active = Enemy.Active;
            for (int i = 0; i < active.Count; i++)
            {
                Enemy other = active[i];
                if (other == null || !other.IsAlive || other.IsBoss)
                {
                    continue;
                }

                Vector2 delta = (Vector2)other.transform.position - bossPosition;
                float minDistance = 1.1f + other.BodyRadius;
                float sqr = delta.sqrMagnitude;
                if (sqr >= minDistance * minDistance)
                {
                    continue;
                }

                Vector2 direction = sqr > 0.000001f ? delta.normalized : (Vector2)chargeDirection;
                float overlap = minDistance - Mathf.Sqrt(sqr);
                other.transform.position = (Vector2)other.transform.position + (direction * (overlap * 8f * dt));
            }
        }

        private void StartCharge()
        {
            state = State.ChargeWindup;
            stateTimer = 0f;
            enemy.ChasePaused = true;
            chargeDirection = ((Vector2)player.position - (Vector2)transform.position).normalized;
            GameAudio.Play(GameAudio.Sfx.Charge);
            transform.localScale = new Vector3(restScale * 1.12f, restScale * 0.9f, 1f);
        }

        private void StartSlam()
        {
            state = State.SlamWindup;
            stateTimer = 0f;
            enemy.ChasePaused = true;

            Vector2 target = player.position;
            target.x = Mathf.Clamp(target.x, -HalfPlayfieldX, HalfPlayfieldX);
            target.y = Mathf.Clamp(target.y, -HalfPlayfieldY, HalfPlayfieldY);
            slamTarget = target;

            warningRoot.position = slamTarget;
            warningRoot.localScale = new Vector3(SlamRadius * 2f, SlamRadius * 2f, 1f);
            warningRoot.gameObject.SetActive(true);
        }

        private void FinishSkill()
        {
            state = State.Ready;
            stateTimer = 0f;
            cooldown = SkillCooldown;
            HideVisuals();
        }

        private void SetBodyColor(Color color)
        {
            SpriteRenderer body = GetComponent<SpriteRenderer>();
            if (body != null)
            {
                body.color = color;
            }
        }
    }
}
