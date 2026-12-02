using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// Gives enemies physical volume without Collider2D or Rigidbody2D. One pass per
    /// frame pushes overlapping pairs apart, so the swarm forms a crowd instead of a
    /// single stack. O(n^2) but bounded by the 300 enemy cap and allocation-free after
    /// the first frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemySeparation : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float strength = 0.5f;
        [SerializeField, Min(0f)] private float maxPushPerFrame = 0.12f;

        [SerializeField, Tooltip("Share of the player-enemy overlap taken by the player. 1 = the player is pushed back fully, 0 = only the enemy moves.")]
        [Range(0f, 1f)] private float playerPushShare = 0.15f;

        [SerializeField, Min(0f)] private float maxPlayerPushPerFrame = 0.05f;

        private PlayerController player;
        private Vector2[] positions = new Vector2[0];
        private Vector2[] pushes = new Vector2[0];
        private float[] radii = new float[0];

        private void LateUpdate()
        {
            var active = Enemy.Active;
            int count = active.Count;
            if (count < 2)
            {
                return;
            }

            EnsureCapacity(count);

            for (int i = 0; i < count; i++)
            {
                Enemy enemy = active[i];
                positions[i] = enemy.transform.position;
                radii[i] = enemy.BodyRadius;
                pushes[i] = Vector2.zero;
            }

            for (int i = 0; i < count; i++)
            {
                for (int j = i + 1; j < count; j++)
                {
                    Vector2 delta = positions[j] - positions[i];
                    float minDistance = radii[i] + radii[j];
                    float sqr = delta.sqrMagnitude;
                    if (sqr >= minDistance * minDistance || sqr <= 0.000001f)
                    {
                        continue;
                    }

                    float distance = Mathf.Sqrt(sqr);
                    Vector2 push = (delta / distance) * ((minDistance - distance) * (strength * 0.5f));
                    pushes[i] -= push;
                    pushes[j] += push;
                }
            }

            float maxSqr = maxPushPerFrame * maxPushPerFrame;
            for (int i = 0; i < count; i++)
            {
                Vector2 push = pushes[i];
                if (push.sqrMagnitude <= 0f)
                {
                    continue;
                }

                if (push.sqrMagnitude > maxSqr)
                {
                    push = push.normalized * maxPushPerFrame;
                }

                Enemy enemy = active[i];
                // The boss drives its own movement; the crowd must never shove it off course.
                if (enemy.IsBoss)
                {
                    continue;
                }

                enemy.transform.position = (Vector2)enemy.transform.position + push;
            }

            ResolvePlayer(active, count);
        }

        /// <summary>
        /// The crowd has volume against the player too: walking into enemies shoves them
        /// aside and pushes the player back, so a dense pack resists movement.
        /// </summary>
        private void ResolvePlayer(System.Collections.Generic.IReadOnlyList<Enemy> active, int count)
        {
            if (player == null)
            {
                player = FindObjectOfType<PlayerController>();
                if (player == null)
                {
                    return;
                }
            }

            Vector2 playerPosition = player.Position;
            float playerRadius = player.BodyRadius;
            Vector2 playerPush = Vector2.zero;

            for (int i = 0; i < count; i++)
            {
                Enemy enemy = active[i];
                if (enemy.IsBoss)
                {
                    continue;
                }

                Vector2 delta = (Vector2)enemy.transform.position - playerPosition;
                float minDistance = playerRadius + enemy.BodyRadius;
                float sqr = delta.sqrMagnitude;
                if (sqr >= minDistance * minDistance || sqr <= 0.000001f)
                {
                    continue;
                }

                float distance = Mathf.Sqrt(sqr);
                Vector2 direction = delta / distance;
                float overlap = minDistance - distance;

                enemy.transform.position = (Vector2)enemy.transform.position +
                                           (direction * (overlap * (1f - playerPushShare)));
                playerPush -= direction * (overlap * playerPushShare);
            }

            if (playerPush.sqrMagnitude <= 0f)
            {
                return;
            }

            float maxSqr = maxPlayerPushPerFrame * maxPlayerPushPerFrame;
            if (playerPush.sqrMagnitude > maxSqr)
            {
                playerPush = playerPush.normalized * maxPlayerPushPerFrame;
            }

            player.ApplyExternalPush(playerPush);
        }

        private void EnsureCapacity(int count)
        {
            if (positions.Length >= count)
            {
                return;
            }

            positions = new Vector2[count];
            pushes = new Vector2[count];
            radii = new float[count];
        }
    }
}
