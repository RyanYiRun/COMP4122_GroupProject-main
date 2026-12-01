using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// WASD movement for the player avatar, hard-clamped to the playfield.
    /// Movement is applied through Transform (no Rigidbody2D), matching the enemy
    /// and projectile constraints used by the rest of the project.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(0f)] private float moveSpeed = 6f;

        [Header("Playfield")]
        [SerializeField, Tooltip("Half extents of the playable area. Orthographic size 5.4 at 16:9 gives (9.6, 5.4).")]
        private Vector2 playfieldHalfExtents = new Vector2(9.6f, 5.4f);

        [SerializeField, Tooltip("Half size of the player body, so the square stops with its edge on the border.")]
        private float bodyHalfExtent = 0.4f;

        private Transform cachedTransform;
        private Vector2 moveDirection;
        private Animator cachedAnimator;
        private SpriteRenderer cachedSpriteRenderer;
        private static readonly int IsMovingParameter = Animator.StringToHash("IsMoving");

        /// <summary>Current world position of the player on the playfield plane.</summary>
        public Vector2 Position => cachedTransform.position;

        /// <summary>Normalized input direction for the current frame; zero when standing still.</summary>
        public Vector2 MoveDirection => moveDirection;

        /// <summary>Movement speed in world units per second; set by B's stat system.</summary>
        public float MoveSpeed
        {
            get => moveSpeed;
            set => moveSpeed = Mathf.Max(0f, value);
        }

        /// <summary>Lets the run state freeze the player without disabling the component.</summary>
        public bool InputEnabled { get; set; } = true;

        /// <summary>Collision radius used when the crowd pushes against the player.</summary>
        public float BodyRadius => bodyHalfExtent;

        /// <summary>Applies a positional push from the crowd, clamped to the playfield.</summary>
        public void ApplyExternalPush(Vector2 push)
        {
            if (push.sqrMagnitude <= 0f)
            {
                return;
            }

            Vector3 position = cachedTransform.position;
            position.x += push.x;
            position.y += push.y;
            cachedTransform.position = ClampToPlayfield(position);
        }

        private void Awake()
        {
            cachedTransform = transform;
            cachedAnimator = GetComponent<Animator>();
            cachedSpriteRenderer = GetComponent<SpriteRenderer>();

            // Tutorial squash and stretch lives on the same object, so the prefab rebuild tool
            // does not have to know about it.
            if (!TryGetComponent(out CharacterBob bob))
            {
                bob = gameObject.AddComponent<CharacterBob>();
            }

            bob.Bind(null);

            // Second weapon. It stays locked until the run flow unlocks it (act 2 onward).
            if (!TryGetComponent(out OrbitalBlades _))
            {
                gameObject.AddComponent<OrbitalBlades>();
            }

            // Third weapon: the shockwave ring, unlocked at act 3.
            if (!TryGetComponent(out ShockwaveWeapon _))
            {
                gameObject.AddComponent<ShockwaveWeapon>();
            }
        }

        private void Update()
        {
            if (!InputEnabled)
            {
                moveDirection = Vector2.zero;
                UpdateAnimation();
                return;
            }

            moveDirection = ReadMoveInput();
            if (moveDirection.sqrMagnitude <= 0f)
            {
                UpdateAnimation();
                return;
            }

            Vector3 position = cachedTransform.position;
            position += (Vector3)(moveDirection * (moveSpeed * Time.deltaTime));
            cachedTransform.position = ClampToPlayfield(position);
            UpdateAnimation();
        }

        private static Vector2 ReadMoveInput()
        {
            Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 1f)
            {
                input.Normalize();
            }

            return input;
        }

        private Vector3 ClampToPlayfield(Vector3 position)
        {
            float halfX = Mathf.Max(0f, playfieldHalfExtents.x - bodyHalfExtent);
            float halfY = Mathf.Max(0f, playfieldHalfExtents.y - bodyHalfExtent);
            position.x = Mathf.Clamp(position.x, -halfX, halfX);
            position.y = Mathf.Clamp(position.y, -halfY, halfY);
            return position;
        }

        private void UpdateAnimation()
        {
            if (cachedSpriteRenderer != null && Mathf.Abs(moveDirection.x) > 0.001f)
            {
                cachedSpriteRenderer.flipX = moveDirection.x < 0f;
            }

            if (cachedAnimator != null)
            {
                cachedAnimator.SetBool(IsMovingParameter, moveDirection.sqrMagnitude > 0f);
            }
        }
    }
}
