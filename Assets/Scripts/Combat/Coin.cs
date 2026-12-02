using System;
using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// A pooled coin dropped by a dying enemy. It flies to the player once inside the
    /// magnet radius and is collected at the pickup radius.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Coin : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float magnetRange = 2.4f;
        [SerializeField, Min(0.05f)] private float pickupRange = 0.4f;
        [SerializeField, Min(0f)] private float moveSpeed = 9f;
        [SerializeField, Min(1f)] private float lifetime = 60f;

        private Action<Coin> releaseToPool;
        private Transform cachedTransform;
        private Transform player;
        private CoinWallet wallet;
        private int value;
        private float lifetimeRemaining;
        private bool activeCoin;

        private void Awake()
        {
            cachedTransform = transform;
        }

        public void Bind(Action<Coin> release)
        {
            releaseToPool = release;
        }

        public void Spawn(Vector2 position, Transform playerTransform, CoinWallet playerWallet, int coinValue)
        {
            cachedTransform.position = position;
            player = playerTransform;
            wallet = playerWallet;
            value = Mathf.Max(1, coinValue);
            lifetimeRemaining = lifetime;
            activeCoin = true;
        }

        /// <summary>Credits the coin to the wallet immediately; used when a node ends.</summary>
        public void CollectNow()
        {
            if (!activeCoin)
            {
                return;
            }

            wallet?.Add(value);
            GameAudio.Play(GameAudio.Sfx.Coin);
            activeCoin = false;
            releaseToPool?.Invoke(this);
        }

        private void Update()
        {
            if (!activeCoin || player == null)
            {
                return;
            }

            lifetimeRemaining -= Time.deltaTime;
            if (lifetimeRemaining <= 0f)
            {
                activeCoin = false;
                releaseToPool?.Invoke(this);
                return;
            }

            Vector2 position = cachedTransform.position;
            Vector2 toPlayer = (Vector2)player.position - position;
            float sqr = toPlayer.sqrMagnitude;

            if (sqr <= pickupRange * pickupRange)
            {
                wallet?.Add(value);
            GameAudio.Play(GameAudio.Sfx.Coin);
                activeCoin = false;
                releaseToPool?.Invoke(this);
                return;
            }

            if (sqr <= magnetRange * magnetRange)
            {
                position += toPlayer.normalized * (moveSpeed * Time.deltaTime);
                cachedTransform.position = position;
            }
        }
    }
}
