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

        private Canvas hudCanvas;
        private GameObject timerPanel;
        private GameObject healthPanel;
        private IRunHudEventSource eventSource;
        private bool subscribed;

        private void Awake()
        {
            hudCanvas = GetComponent<Canvas>();
            timerPanel = waveText != null && waveText.transform.parent != null
                ? waveText.transform.parent.gameObject
                : null;
            healthPanel = healthSlider != null && healthSlider.transform.parent != null
                ? healthSlider.transform.parent.gameObject
                : null;

            if (hudCanvas == null || timerPanel == null || healthPanel == null ||
                healthSlider == null || healthText == null || coinsText == null || waveText == null)
            {
                Debug.LogError("HudPresenter requires a Canvas, timer and health panels, health slider, and health, coins, and timer text references.", this);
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

            if (hudCanvas == null || timerPanel == null || healthPanel == null ||
                healthSlider == null || healthText == null || coinsText == null || waveText == null)
            {
                Debug.LogError("HudPresenter has missing UI references and cannot display the HUD snapshot.", this);
                return;
            }

            hudCanvas.enabled = snapshot.ShowRunHud;
            healthPanel.SetActive(snapshot.ShowCombatTimer);
            timerPanel.SetActive(snapshot.ShowCombatTimer);
            healthSlider.minValue = 0f;
            healthSlider.maxValue = snapshot.MaximumHealth;
            healthSlider.value = snapshot.CurrentHealth;
            healthText.text = $"HP: {snapshot.CurrentHealth:0.#} / {snapshot.MaximumHealth:0.#}";
            coinsText.text = snapshot.Coins.ToString();
            int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(snapshot.RemainingTimeSeconds));
            waveText.text = totalSeconds.ToString();
        }
    }
}
