using System;
using COMP4122.Flow;
using COMP4122.UI.Contracts;
using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// The single <see cref="IRunHudEventSource"/> for the run. It aggregates the health,
    /// wallet and combat timer and publishes a complete snapshot whenever any of them changes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RunHudSource : MonoBehaviour, IRunHudEventSource
    {
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private CoinWallet wallet;
        [SerializeField] private WaveDirector waveDirector;

        public event Action<HudSnapshot> HudChanged;

        private RunFlowController runFlow;
        private int lastPublishedRemainingSecond = -1;
        private int lastPublishedRunState = int.MinValue;
        private bool hasPublishedSnapshot;

        private void Awake()
        {
            runFlow = FindObjectOfType<RunFlowController>();
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged += OnHealthChanged;
            }

            if (wallet != null)
            {
                wallet.Changed += OnWalletChanged;
            }

            if (waveDirector != null)
            {
                waveDirector.WaveChanged += OnWaveChanged;
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged -= OnHealthChanged;
            }

            if (wallet != null)
            {
                wallet.Changed -= OnWalletChanged;
            }

            if (waveDirector != null)
            {
                waveDirector.WaveChanged -= OnWaveChanged;
            }
        }

        private void Start()
        {
            Publish();
        }

        private void Update()
        {
            int remainingSecond = Mathf.CeilToInt(waveDirector != null ? waveDirector.RemainingWaveTime : 0f);
            int runState = runFlow != null ? (int)runFlow.State : -1;
            if (hasPublishedSnapshot &&
                remainingSecond == lastPublishedRemainingSecond &&
                runState == lastPublishedRunState)
            {
                return;
            }

            Publish();
        }

        private void OnHealthChanged(float current, float maximum)
        {
            Publish();
        }

        private void OnWalletChanged(int coins)
        {
            Publish();
        }

        private void OnWaveChanged(int current, int total)
        {
            Publish();
        }

        private void Publish()
        {
            float remainingTime = waveDirector != null ? waveDirector.RemainingWaveTime : 0f;
            bool showRunHud = runFlow == null || runFlow.State != RunState.Starting;
            bool showCombatTimer = runFlow != null
                ? runFlow.State == RunState.Combat
                : waveDirector != null && waveDirector.WaveActive;

            lastPublishedRemainingSecond = Mathf.CeilToInt(remainingTime);
            lastPublishedRunState = runFlow != null ? (int)runFlow.State : -1;
            hasPublishedSnapshot = true;
            HudChanged?.Invoke(new HudSnapshot(
                playerHealth != null ? playerHealth.CurrentHealth : 0f,
                playerHealth != null ? playerHealth.MaximumHealth : 0f,
                wallet != null ? wallet.Coins : 0,
                remainingTime,
                showRunHud,
                showCombatTimer));
        }
    }
}
