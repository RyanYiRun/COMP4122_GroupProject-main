using System;
using System.Collections.Generic;
using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// Runs the timed combat phase. A node is one wave, and the wave gets longer the
    /// further its row sits in the act (first row 30 s, +15 s per row), so early fights
    /// stay short and the act builds up. Enemies are taken from a pool and dropped coins
    /// are pooled too, so nothing is instantiated or destroyed during play.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WaveDirector : MonoBehaviour
    {
        [Header("Run structure")]
        [SerializeField, Min(1)] private int totalWaves = 3;
        [SerializeField, Min(5f)] private float firstWaveDuration = 30f;
        [SerializeField, Min(0f)] private float waveDurationGrowth = 10f;
        [SerializeField, Min(5f)] private float maxWaveDuration = 60f;
        [SerializeField, Min(0f)] private float restBetweenWaves = 4f;

        [Header("Enemies")]
        [SerializeField] private Enemy enemyPrefab;
        [SerializeField, Min(1)] private int enemyPrewarm = 240;
        [SerializeField, Min(1)] private int enemyCapacity = 300;
        [SerializeField, Min(1)] private int baseMaxAlive = 90;
        [SerializeField, Min(0)] private int maxAliveIncreasePerWave = 40;
        [SerializeField, Min(0.05f)] private float firstWaveSpawnInterval = 0.95f;
        [SerializeField, Min(0.01f)] private float spawnIntervalRampPerWave = 0.12f;
        [SerializeField] private EnemyStats[] enemyTypes;
        [SerializeField, Min(0f)] private float spawnMargin = 1.5f;
        [SerializeField] private Vector2 playfieldHalfExtents = new Vector2(9.6f, 5.4f);

        [Header("Coins")]
        [SerializeField] private Coin coinPrefab;
        [SerializeField, Min(1)] private int coinPrewarm = 200;
        [SerializeField, Min(1)] private int coinCapacity = 400;

        [Header("References")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private CoinWallet wallet;

        /// <summary>Raised with (currentWave, totalWaves) whenever a wave starts.</summary>
        public event Action<int, int> WaveChanged;

        /// <summary>Raised with the wave number when a wave's timer runs out. Used by B's run flow.</summary>
        public event Action<int> WaveEnded;

        public int CurrentWave { get; private set; } = 1;

        public int TotalWaves => totalWaves;

        public bool RunComplete { get; private set; }

        /// <summary>
        /// Set by B's run flow before Start. When true the director never starts or advances
        /// waves on its own; each wave is started with <see cref="StartWave"/>.
        /// </summary>
        public bool ExternallyDriven { get; set; }

        public bool WaveActive => waveActive;

        public float RemainingWaveTime => waveActive ? Mathf.Max(0f, waveTimer) : 0f;

        private ComponentPool<Enemy> enemies;
        private ComponentPool<Coin> coins;
        private readonly List<Coin> activeCoins = new List<Coin>(400);
        private readonly List<Enemy> clearBuffer = new List<Enemy>(512);
        private Transform playerTransform;
        private float waveTimer;
        private float waveDuration = 1f;
        private const float MinimumSpawnInterval = 0.5f;
        private float spawnTimer;
        private float restTimer;
        private bool waveActive;
        private int difficultyTier = 1;
        private float enemyHealthScale = 1f;

        private void Awake()
        {
            if (enemyPrefab == null || coinPrefab == null)
            {
                Debug.LogError("WaveDirector requires enemy and coin prefabs.", this);
                enabled = false;
                return;
            }

            if (playerHealth == null)
            {
                playerHealth = FindObjectOfType<PlayerHealth>();
            }

            // Ranged archetypes share one prewarmed bullet pool, created here so nothing is
            // instantiated while a wave is running.
            if (EnemyBulletPool.Instance == null)
            {
                EnemyBulletPool.Create(transform);
            }

            if (wallet == null)
            {
                wallet = FindObjectOfType<CoinWallet>();
            }

            playerTransform = playerHealth != null ? playerHealth.transform : null;

            GameObject enemyContainer = new GameObject("Enemies");
            enemies = new ComponentPool<Enemy>(enemyPrefab, enemyContainer.transform, enemyPrewarm, enemyCapacity);

            GameObject coinContainer = new GameObject("Coins");
            coins = new ComponentPool<Coin>(coinPrefab, coinContainer.transform, coinPrewarm, coinCapacity);
        }

        private void Start()
        {
            if (!ExternallyDriven)
            {
                BeginWave(1);
            }
        }

        /// <summary>
        /// Starts one wave for B's run flow. displayWave/displayTotal feed the HUD; tier picks
        /// spawn density and enemy types; healthScale multiplies enemy health.
        /// </summary>
        public void StartWave(int displayWave, int displayTotal, int tier, float healthScale)
        {
            totalWaves = Mathf.Max(1, displayTotal);
            enemyHealthScale = Mathf.Max(0.1f, healthScale);
            RunComplete = false;
            BeginWave(displayWave, Mathf.Max(1, tier));
        }

        /// <summary>Spawns one enemy with custom stats (elites, bosses) at the playfield edge.</summary>
        public Enemy SpawnExtra(EnemyStats stats)
        {
            return SpawnExtra(stats, RandomEdgePosition());
        }

        /// <summary>Spawns one enemy with custom stats at an explicit position.</summary>
        public Enemy SpawnExtra(EnemyStats stats, Vector2 position)
        {
            Enemy enemy = enemies.Get();
            if (enemy == null)
            {
                return null;
            }

            enemy.Died += HandleEnemyDied;
            enemy.Spawn(position, stats, playerTransform, playerHealth, enemyHealthScale);
            return enemy;
        }

        /// <summary>
        /// Ends the field between nodes: returns every enemy to the pool and credits every
        /// coin still on the ground to the wallet.
        /// </summary>
        public void ClearField()
        {
            waveActive = false;

            clearBuffer.Clear();
            clearBuffer.AddRange(Enemy.Active);
            for (int i = 0; i < clearBuffer.Count; i++)
            {
                Enemy enemy = clearBuffer[i];
                enemy.Died -= HandleEnemyDied;
                enemies.Release(enemy);
            }

            clearBuffer.Clear();

            for (int i = activeCoins.Count - 1; i >= 0; i--)
            {
                // Collecting releases the coin, which removes it from activeCoins.
                activeCoins[i].CollectNow();
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F9))
            {
                FinishWaveForTesting();
                return;
            }

            if (RunComplete || !enabled)
            {
                return;
            }

            if (!waveActive)
            {
                if (ExternallyDriven)
                {
                    return;
                }

                restTimer -= Time.deltaTime;
                if (restTimer <= 0f)
                {
                    BeginWave(CurrentWave + 1);
                }

                return;
            }

            waveTimer -= Time.deltaTime;
            spawnTimer -= Time.deltaTime;

            int maxAlive = Mathf.Min(enemyCapacity, baseMaxAlive + ((difficultyTier - 1) * maxAliveIncreasePerWave));
            float pace = SpawnPace(1f - (waveTimer / waveDuration));
            if (pace > 0f && spawnTimer <= 0f && Enemy.Active.Count < maxAlive)
            {
                // The wave ramp and the pace multiplier may stack; never spawn faster than
                // one enemy every half second, so a full screen stays readable.
                spawnTimer = Mathf.Max(MinimumSpawnInterval, CurrentSpawnInterval() / pace);
                SpawnEnemy();
            }

            if (waveTimer <= 0f)
            {
                EndWave();
            }
        }

        /// <summary>
        /// Spawn-rate multiplier for a point in the wave (0 = start, 1 = end), following the
        /// design deck's minute scaled to any wave length: first wave (0-25%), density climbs
        /// (25-67%), final push (67-92%), then no spawns so the player can collect the drops.
        /// </summary>
        public static float SpawnPace(float progress)
        {
            if (progress < 0.25f)
            {
                return 1f;
            }

            if (progress < 0.67f)
            {
                return Mathf.Lerp(1f, 2f, (progress - 0.25f) / 0.42f);
            }

            return progress < 0.92f ? 2.5f : 0f;
        }

        /// <summary>Developer shortcut: F9 ends the current fight immediately so a level can be skipped while testing.</summary>
        private void FinishWaveForTesting()
        {
            if (!waveActive)
            {
                return;
            }

            Debug.Log($"[WaveDirector] F9: ending wave {CurrentWave} for testing.", this);
            EndWave();
        }

        private float CurrentSpawnInterval()
        {
            float interval = firstWaveSpawnInterval - ((CurrentWave - 1) * spawnIntervalRampPerWave);
            return Mathf.Max(0.05f, interval);
        }

        /// <summary>
        /// Row n runs firstWaveDuration + (n - 1) * growth, capped so a long act never
        /// stalls on one fight.
        /// </summary>
        private float DurationForWave(int wave)
        {
            return Mathf.Min(maxWaveDuration, firstWaveDuration + ((wave - 1) * waveDurationGrowth));
        }

        private void BeginWave(int wave)
        {
            BeginWave(wave, wave);
        }

        private void BeginWave(int wave, int tier)
        {
            CurrentWave = Mathf.Clamp(wave, 1, totalWaves);
            difficultyTier = tier;
            waveActive = true;
            waveDuration = DurationForWave(CurrentWave);
            waveTimer = waveDuration;
            spawnTimer = 0f;
            WaveChanged?.Invoke(CurrentWave, totalWaves);
        }

        private void EndWave()
        {
            waveActive = false;
            WaveEnded?.Invoke(CurrentWave);

            if (ExternallyDriven)
            {
                return;
            }

            if (CurrentWave >= totalWaves)
            {
                RunComplete = true;
                Debug.Log($"[WaveDirector] Run complete: {totalWaves} waves cleared.");
                return;
            }

            restTimer = restBetweenWaves;
        }

        private void SpawnEnemy()
        {
            // One spawn tick picks a type once and drops its whole group, so runners arrive in
            // threes while the ranged elite arrives alone.
            EnemyStats type = PickEnemyType();
            if (type == null)
            {
                return;
            }

            int count = Mathf.Clamp(1 + ((CurrentWave - 1) / 2), 1, Mathf.Max(1, type.spawnCount));
            float waveScale = 1f + ((CurrentWave - 1) * 0.33f);
            for (int i = 0; i < count; i++)
            {
                Enemy enemy = enemies.Get();
                if (enemy == null)
                {
                    return;
                }

                enemy.Died += HandleEnemyDied;
                enemy.Spawn(RandomEdgePosition(), type, playerTransform, playerHealth, enemyHealthScale * waveScale);
            }
        }

        /// <summary>Returns the authored archetype with the given id, or null when there is none.</summary>
        public EnemyStats FindEnemyType(string id)
        {
            if (enemyTypes == null)
            {
                return null;
            }

            for (int i = 0; i < enemyTypes.Length; i++)
            {
                EnemyStats stats = enemyTypes[i];
                if (stats != null && stats.id == id)
                {
                    return stats;
                }
            }

            return null;
        }

        private EnemyStats PickEnemyType()
        {
            if (enemyTypes == null || enemyTypes.Length == 0)
            {
                return null;
            }

            float totalWeight = 0f;
            for (int i = 0; i < enemyTypes.Length; i++)
            {
                EnemyStats stats = enemyTypes[i];
                if (stats != null && stats.minWave <= difficultyTier)
                {
                    totalWeight += stats.spawnWeight;
                }
            }

            if (totalWeight <= 0f)
            {
                return null;
            }

            float roll = UnityEngine.Random.value * totalWeight;
            for (int i = 0; i < enemyTypes.Length; i++)
            {
                EnemyStats stats = enemyTypes[i];
                if (stats == null || stats.minWave > difficultyTier)
                {
                    continue;
                }

                roll -= stats.spawnWeight;
                if (roll <= 0f)
                {
                    return stats;
                }
            }

            return null;
        }

        private Vector2 RandomEdgePosition()
        {
            float halfX = playfieldHalfExtents.x + spawnMargin;
            float halfY = playfieldHalfExtents.y + spawnMargin;

            switch (UnityEngine.Random.Range(0, 4))
            {
                case 0:
                    return new Vector2(UnityEngine.Random.Range(-halfX, halfX), halfY);
                case 1:
                    return new Vector2(UnityEngine.Random.Range(-halfX, halfX), -halfY);
                case 2:
                    return new Vector2(-halfX, UnityEngine.Random.Range(-halfY, halfY));
                default:
                    return new Vector2(halfX, UnityEngine.Random.Range(-halfY, halfY));
            }
        }

        private void HandleEnemyDied(Enemy enemy)
        {
            if (enemy == null)
            {
                return;
            }

            enemy.Died -= HandleEnemyDied;

            if (coinPrefab != null && wallet != null)
            {
                Coin coin = coins.Get();
                if (coin != null)
                {
                    coin.Bind(ReleaseCoin);
                    activeCoins.Add(coin);
                    coin.Spawn(enemy.transform.position, playerTransform, wallet, enemy.Stats.coinReward);
                }
            }

            enemies.Release(enemy);
        }

        private void ReleaseCoin(Coin coin)
        {
            activeCoins.Remove(coin);
            coins.Release(coin);
        }
    }
}
