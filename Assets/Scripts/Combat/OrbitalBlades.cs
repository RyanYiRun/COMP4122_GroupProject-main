using System.Collections.Generic;
using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// The second weapon: a ring of blades orbiting the player. Contact damage uses the same
    /// squared-distance check as the wand and enemies are never instantiated, so the pooled
    /// enemies keep their hit flash and death path. The blades live on their own root so the
    /// character's squash and stretch does not distort the orbit.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OrbitalBlades : MonoBehaviour
    {
        [Header("Blades")]
        [SerializeField, Min(1)] private int bladeCount = 2;
        [SerializeField, Min(0.2f)] private float orbitRadius = 1.15f;
        [SerializeField, Min(0f)] private float orbitDegreesPerSecond = 200f;
        [SerializeField, Min(0.05f)] private float bladeSize = 0.4f;
        [SerializeField] private Color bladeColor = new Color(0.78f, 0.93f, 1f, 1f);

        [Header("Damage")]
        [SerializeField, Min(0f)] private float contactDamage = 1f;
        [SerializeField, Min(0.05f)] private float hitIntervalPerEnemy = 0.8f;
        [SerializeField, Min(0f)] private float knockback = 2f;

        [Header("Progression")]
        [SerializeField, Tooltip("Off until the run flow unlocks it; act 2 onward by default.")]
        private bool unlocked;

        private static Sprite sharedBladeSprite;

        private readonly List<Transform> blades = new List<Transform>(4);
        private readonly Dictionary<Enemy, float> nextHitTime = new Dictionary<Enemy, float>(256);
        private readonly List<Enemy> staleBuffer = new List<Enemy>(64);
        private Transform orbitRoot;
        private PlayerController player;
        private float angle;
        private float cleanupTimer;

        /// <summary>Set by the run flow once the second weapon is available.</summary>
        public void SetUnlocked(bool value)
        {
            unlocked = value;
            if (orbitRoot != null)
            {
                orbitRoot.gameObject.SetActive(value);
            }
        }

        public bool IsUnlocked => unlocked;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            BuildBlades();
        }

        private void OnDestroy()
        {
            if (orbitRoot != null)
            {
                Destroy(orbitRoot.gameObject);
            }
        }

        private void BuildBlades()
        {
            orbitRoot = new GameObject("[Orbital Blades]").transform;
            orbitRoot.rotation = Quaternion.identity;

            Sprite sprite = sharedBladeSprite != null ? sharedBladeSprite : sharedBladeSprite = BuildBladeSprite();
            for (int i = 0; i < bladeCount; i++)
            {
                GameObject blade = new GameObject("Blade " + i);
                blade.transform.SetParent(orbitRoot, false);
                SpriteRenderer renderer = blade.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.color = bladeColor;
                renderer.sortingOrder = 20;
                blade.transform.localScale = new Vector3(bladeSize, bladeSize, 1f);
                blades.Add(blade.transform);
            }

            orbitRoot.gameObject.SetActive(unlocked);
        }

        /// <summary>A small white shard, so the weapon needs no extra art before C replaces it.</summary>
        private static Sprite BuildBladeSprite()
        {
            const int width = 8;
            const int height = 20;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            for (int y = 0; y < height; y++)
            {
                // A diamond: widest in the middle, a point at each end.
                float t = Mathf.Abs((y / (float)(height - 1)) - 0.5f) * 2f;
                int halfWidth = Mathf.RoundToInt((1f - t) * (width - 1) * 0.5f);
                int center = (width - 1) / 2;
                for (int x = 0; x < width; x++)
                {
                    bool inside = Mathf.Abs(x - center) <= halfWidth;
                    texture.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }

            texture.Apply();
            // One world unit tall, so bladeSize reads as world units instead of pixels.
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), height);
        }

        private void Update()
        {
            if (player == null)
            {
                return;
            }

            bool running = unlocked && player.InputEnabled && Time.timeScale > 0f;
            if (orbitRoot.gameObject.activeSelf != running)
            {
                orbitRoot.gameObject.SetActive(running);
            }

            if (!running)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            angle += orbitDegreesPerSecond * dt;
            orbitRoot.position = player.transform.position;

            float step = 360f / blades.Count;
            for (int i = 0; i < blades.Count; i++)
            {
                float radians = (angle + (i * step)) * Mathf.Deg2Rad;
                Vector2 offset = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * orbitRadius;
                blades[i].position = (Vector2)orbitRoot.position + offset;
                blades[i].rotation = Quaternion.Euler(0f, 0f, angle + (i * step));
            }

            ResolveHits();
            PruneHitTable(dt);
        }

        private void ResolveHits()
        {
            float now = Time.time;
            float bladeRadius = bladeSize * 0.5f;
            var active = Enemy.Active;

            for (int b = 0; b < blades.Count; b++)
            {
                Vector2 bladePosition = blades[b].position;
                for (int i = 0; i < active.Count; i++)
                {
                    Enemy enemy = active[i];
                    if (enemy == null || !enemy.IsAlive)
                    {
                        continue;
                    }

                    float radius = bladeRadius + enemy.BodyRadius;
                    if (((Vector2)enemy.transform.position - bladePosition).sqrMagnitude > radius * radius)
                    {
                        continue;
                    }

                    if (nextHitTime.TryGetValue(enemy, out float next) && now < next)
                    {
                        continue;
                    }

                    Vector2 direction = ((Vector2)enemy.transform.position - bladePosition).normalized;
                    enemy.TakeDamage(contactDamage, direction * knockback);
                    nextHitTime[enemy] = now + hitIntervalPerEnemy;
                }
            }
        }

        /// <summary>Drops entries for enemies that have been pooled, so the table cannot grow.</summary>
        private void PruneHitTable(float dt)
        {
            cleanupTimer += dt;
            if (cleanupTimer < 5f)
            {
                return;
            }

            cleanupTimer = 0f;
            staleBuffer.Clear();
            foreach (KeyValuePair<Enemy, float> pair in nextHitTime)
            {
                if (pair.Key == null || !pair.Key.IsAlive)
                {
                    staleBuffer.Add(pair.Key);
                }
            }

            for (int i = 0; i < staleBuffer.Count; i++)
            {
                nextHitTime.Remove(staleBuffer[i]);
            }
        }
    }
}
