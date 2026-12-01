using System.Collections.Generic;
using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// The third weapon: a shockwave ring that expands from the player and damages everything
    /// it passes through. One ring object is reused for every pulse and the hit table is
    /// cleared per pulse, so nothing is instantiated or destroyed during play.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShockwaveWeapon : MonoBehaviour
    {
        [Header("Pulse")]
        [SerializeField, Min(0.5f)] private float intervalSeconds = 3.5f;
        [SerializeField, Min(1f)] private float maxRadius = 3.6f;
        [SerializeField, Min(0.5f)] private float expansionSpeed = 9f;

        [Header("Damage")]
        [SerializeField, Min(0f)] private float damage = 3f;
        [SerializeField, Min(0f)] private float knockback = 5f;
        [SerializeField, Min(0.05f)] private float ringBand = 0.45f;
        [SerializeField] private Color ringColor = new Color(1f, 0.72f, 0.35f, 0.85f);

        [Header("Progression")]
        [SerializeField, Tooltip("Off until the run flow unlocks it; act 3 onward by default.")]
        private bool unlocked;

        private static Sprite sharedRingSprite;

        private readonly HashSet<Enemy> hitThisPulse = new HashSet<Enemy>();
        private readonly List<Enemy> staleBuffer = new List<Enemy>(32);
        private Transform ringRoot;
        private Transform ring;
        private PlayerController player;
        private float cooldown;
        private float radius;
        private bool pulsing;

        public void SetUnlocked(bool value)
        {
            unlocked = value;
            if (!value)
            {
                StopPulse();
            }
        }

        public bool IsUnlocked => unlocked;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            BuildRing();
            cooldown = intervalSeconds;
        }

        private void OnDestroy()
        {
            if (ringRoot != null)
            {
                Destroy(ringRoot.gameObject);
            }
        }

        private void BuildRing()
        {
            ringRoot = new GameObject("[Shockwave]").transform;
            GameObject go = new GameObject("Ring");
            go.transform.SetParent(ringRoot, false);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            Sprite sprite = sharedRingSprite != null ? sharedRingSprite : sharedRingSprite = BuildRingSprite();
            renderer.sprite = sprite;
            renderer.color = ringColor;
            renderer.sortingOrder = 15;
            ring = go.transform;
            ringRoot.gameObject.SetActive(false);
        }

        /// <summary>A soft white ring, one world unit across so scale equals diameter.</summary>
        private static Sprite BuildRingSprite()
        {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float outer = size * 0.5f;
            float inner = outer - 5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = distance <= outer && distance >= inner ? 1f : 0f;
                    // Fade towards the outer edge so the ring reads as a wave.
                    if (alpha > 0f)
                    {
                        alpha = Mathf.Clamp01(1f - ((distance - inner) / (outer - inner)) * 0.4f);
                    }

                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private void Update()
        {
            if (player == null)
            {
                return;
            }

            if (!unlocked || !player.InputEnabled || Time.timeScale <= 0f)
            {
                if (pulsing)
                {
                    StopPulse();
                }

                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (!pulsing)
            {
                cooldown -= dt;
                if (cooldown <= 0f)
                {
                    StartPulse();
                }

                return;
            }

            radius += expansionSpeed * dt;
            ringRoot.position = player.transform.position;
            ring.localScale = new Vector3(radius * 2f, radius * 2f, 1f);

            ApplyHit();
            PruneHits();

            if (radius >= maxRadius)
            {
                StopPulse();
            }
        }

        private void StartPulse()
        {
            pulsing = true;
            radius = 0.2f;
            hitThisPulse.Clear();
            cooldown = intervalSeconds;
            ringRoot.position = player.transform.position;
            ring.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            ringRoot.gameObject.SetActive(true);
        }

        private void StopPulse()
        {
            pulsing = false;
            radius = 0f;
            hitThisPulse.Clear();
            if (ringRoot != null)
            {
                ringRoot.gameObject.SetActive(false);
            }
        }

        private void ApplyHit()
        {
            var active = Enemy.Active;
            for (int i = 0; i < active.Count; i++)
            {
                Enemy enemy = active[i];
                if (enemy == null || !enemy.IsAlive || hitThisPulse.Contains(enemy))
                {
                    continue;
                }

                float distance = ((Vector2)enemy.transform.position - (Vector2)player.transform.position).magnitude;
                if (distance > radius + ringBand || distance < radius - ringBand)
                {
                    continue;
                }

                Vector2 direction = ((Vector2)enemy.transform.position - (Vector2)player.transform.position).normalized;
                enemy.TakeDamage(damage, direction * knockback);
                hitThisPulse.Add(enemy);
            }
        }

        private void PruneHits()
        {
            staleBuffer.Clear();
            foreach (Enemy enemy in hitThisPulse)
            {
                if (enemy == null || !enemy.IsAlive)
                {
                    staleBuffer.Add(enemy);
                }
            }

            for (int i = 0; i < staleBuffer.Count; i++)
            {
                hitThisPulse.Remove(staleBuffer[i]);
            }
        }
    }
}
