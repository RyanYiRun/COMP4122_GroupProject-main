using COMP4122.UI.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace COMP4122.UI
{
    public sealed class HudPresenter : MonoBehaviour
    {
        [SerializeField] private Slider healthSlider;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text waveText;

        private IRunHudEventSource eventSource;
        private bool subscribed;

        private void Awake()
        {
            if (healthSlider == null || healthText == null || coinsText == null || waveText == null)
            {
                Debug.LogError("HudPresenter requires a health slider and health, coins, and wave text references.", this);
            }
        }

        public void Bind(IRunHudEventSource source)
        {
            if (source == null)
            {
                Debug.LogError("HudPresenter cannot bind to a null HUD event source.", this);
                return;
            }

            Unsubscribe();
            eventSource = source;
            Subscribe();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (!isActiveAndEnabled || eventSource == null || subscribed)
            {
                return;
            }

            eventSource.HudChanged += HandleHudChanged;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed || eventSource == null)
            {
                return;
            }

            eventSource.HudChanged -= HandleHudChanged;
            subscribed = false;
        }

        private void HandleHudChanged(HudSnapshot snapshot)
        {
            if (snapshot == null)
            {
                Debug.LogError("HUD event source published a null snapshot.", this);
                return;
            }

            if (healthSlider == null || healthText == null || coinsText == null || waveText == null)
            {
                Debug.LogError("HudPresenter has missing UI references and cannot display the HUD snapshot.", this);
                return;
            }

            healthSlider.minValue = 0f;
            healthSlider.maxValue = snapshot.MaximumHealth;
            healthSlider.value = snapshot.CurrentHealth;
            healthText.text = $"HP: {snapshot.CurrentHealth:0.#} / {snapshot.MaximumHealth:0.#}";
            coinsText.text = $"Coins: {snapshot.Coins}";
            waveText.text = $"Wave: {snapshot.CurrentWave} / {snapshot.TotalWaves}";
        }
    }
}
