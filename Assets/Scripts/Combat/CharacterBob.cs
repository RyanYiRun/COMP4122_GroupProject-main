using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// Tutorial-style squash and stretch (Brotato lesson 1, "Player animation"): the body
    /// breathes while standing and bounces while moving. It is driven by the transform delta
    /// instead of the Animator, so the sprite clips keep owning which frame is drawn and the
    /// same component works for the player, regular enemies and the boss.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterBob : MonoBehaviour
    {
        [Header("Source")]
        [SerializeField, Tooltip("Left empty for the player. Enemies pass themselves so the bob tracks their visual scale.")]
        private Enemy owner;

        [SerializeField, Tooltip("Used when no Enemy owner is set.")]
        private float baseScale = 1f;

        [Header("Idle breathing")]
        [SerializeField, Range(0f, 0.2f)] private float idleBreath = 0.03f;
        [SerializeField, Min(0.01f)] private float idleBreathePerSecond = 1.1f;

        [Header("Moving bounce")]
        [SerializeField, Range(0f, 0.3f)] private float moveBounce = 0.09f;
        [SerializeField, Min(0.01f)] private float moveBouncePerSecond = 6.5f;
        [SerializeField, Min(0f)] private float moveThreshold = 0.0005f;
        [SerializeField, Min(0f)] private float blendSharpness = 12f;

        private Transform cachedTransform;
        private Vector2 lastPosition;
        private bool hasLastPosition;
        private float idlePhase;
        private float movePhase;
        private float moving; // 0 idle .. 1 moving, smoothed so the switch is not a pop

        /// <summary>How much the body squashes while walking; bigger reads as a heavier creature.</summary>
        public float MoveBounce
        {
            get => moveBounce;
            set => moveBounce = Mathf.Clamp01(value);
        }

        /// <summary>Binds the enemy whose visual scale sets the rest pose.</summary>
        public void Bind(Enemy enemy)
        {
            owner = enemy;
        }

        private void Awake()
        {
            cachedTransform = transform;
        }

        private void OnEnable()
        {
            hasLastPosition = false;
            moving = 0f;
            idlePhase = 0f;
            movePhase = 0f;
        }

        private void LateUpdate()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            Vector2 position = cachedTransform.position;
            if (hasLastPosition)
            {
                float moved = (position - lastPosition).magnitude;
                float target = moved > moveThreshold ? 1f : 0f;
                moving = Mathf.MoveTowards(moving, target, blendSharpness * dt);
            }

            lastPosition = position;
            hasLastPosition = true;

            idlePhase += idleBreathePerSecond * Mathf.PI * 2f * dt;
            movePhase += moveBouncePerSecond * Mathf.PI * 2f * dt;
            if (idlePhase > Mathf.PI * 2f)
            {
                idlePhase -= Mathf.PI * 2f;
            }

            if (movePhase > Mathf.PI * 2f)
            {
                movePhase -= Mathf.PI * 2f;
            }

            float rest = CurrentRestScale();
            // The boss owns bossWalkFrames and a world-space health bar, so it keeps its rest
            // pose; the pooled instance may have been a small enemy before and must be reset.
            if (owner != null && owner.IsBoss)
            {
                Vector3 bossScale = cachedTransform.localScale;
                bossScale.x = rest;
                bossScale.y = rest;
                cachedTransform.localScale = bossScale;
                return;
            }

            // A big body (the boss) should wobble less than a small one.
            float amplitudeScale = Mathf.Clamp01(1f / Mathf.Max(1f, rest));

            float idle = 1f + (Mathf.Sin(idlePhase) * idleBreath * amplitudeScale);
            float bounce = 1f + (Mathf.Abs(Mathf.Sin(movePhase)) * moveBounce * amplitudeScale);
            float stretch = Mathf.Lerp(idle, bounce, moving);

            Vector3 scale = cachedTransform.localScale;
            scale.x = rest * (1f - ((stretch - 1f) * 0.5f));
            scale.y = rest * stretch;
            cachedTransform.localScale = scale;
        }

        private float CurrentRestScale()
        {
            if (owner != null)
            {
                return Mathf.Max(0.05f, owner.Stats.visualScale);
            }

            return Mathf.Max(0.05f, baseScale);
        }
    }
}
