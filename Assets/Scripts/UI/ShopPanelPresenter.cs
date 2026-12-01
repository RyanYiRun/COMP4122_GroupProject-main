using System.Collections.Generic;
using COMP4122.UI.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace COMP4122.UI
{
    public sealed class ShopPanelPresenter : MonoBehaviour
    {
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private ShopOfferCardView[] offerCards;
        [SerializeField] private Button skipButton;
        [SerializeField] private Button healingButton;
        [SerializeField] private Button rerollButton;
        [SerializeField] private TMP_Text rerollPriceText;

        private IRunFlowUiEvents events;
        private IRunFlowUiCommands commands;
        private bool subscribed;
        private bool setupValid;

        private void Awake()
        {
            setupValid = panel != null &&
                         offerCards != null &&
                         offerCards.Length == 4 &&
                         skipButton != null &&
                         healingButton != null &&
                         rerollButton != null &&
                         rerollPriceText != null;

            if (setupValid)
            {
                for (int i = 0; i < offerCards.Length; i++)
                {
                    if (offerCards[i] == null)
                    {
                        setupValid = false;
                        break;
                    }
                }
            }

            if (!setupValid)
            {
                Debug.LogError("ShopPanelPresenter requires a CanvasGroup, exactly four offer cards, skip, healing and reroll buttons, and the reroll price text.", this);
            }

            DisableUnsupportedActions();
            // Stays off until B publishes the reroll cost for an open shop.
            if (rerollButton != null)
            {
                rerollButton.interactable = false;
            }

            SetVisible(false);
        }

        public void Bind(IRunFlowUiEvents eventSource, IRunFlowUiCommands commandSource)
        {
            if (eventSource == null || commandSource == null)
            {
                Debug.LogError("ShopPanelPresenter requires non-null flow events and commands.", this);
                return;
            }

            Unsubscribe();
            events = eventSource;
            commands = commandSource;
            Subscribe();
        }

        private void OnEnable()
        {
            DisableUnsupportedActions();

            if (skipButton != null)
            {
                skipButton.onClick.AddListener(HandleSkipClicked);
            }

            if (rerollButton != null)
            {
                rerollButton.onClick.AddListener(HandleRerollClicked);
            }

            Subscribe();
        }

        private void OnDisable()
        {
            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(HandleSkipClicked);
            }

            if (rerollButton != null)
            {
                rerollButton.onClick.RemoveListener(HandleRerollClicked);
            }

            Unsubscribe();
        }

        private void Subscribe()
        {
            if (!isActiveAndEnabled || events == null || subscribed)
            {
                return;
            }

            events.ShopOpened += HandleShopOpened;
            events.ShopPurchaseResolved += HandlePurchaseResolved;
            events.ShopRerollChanged += HandleRerollChanged;
            events.ShopClosed += HandleShopClosed;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed || events == null)
            {
                return;
            }

            events.ShopOpened -= HandleShopOpened;
            events.ShopPurchaseResolved -= HandlePurchaseResolved;
            events.ShopRerollChanged -= HandleRerollChanged;
            events.ShopClosed -= HandleShopClosed;
            subscribed = false;
        }

        private void HandleShopOpened(IReadOnlyList<ShopOfferViewData> offers)
        {
            SetVisible(false);

            if (!setupValid)
            {
                Debug.LogError("ShopPanelPresenter cannot display offers because its UI references are invalid.", this);
                return;
            }

            if (offers == null || offers.Count != offerCards.Length)
            {
                Debug.LogError($"Shop event must contain exactly {offerCards.Length} offers.", this);
                return;
            }

            for (int i = 0; i < offers.Count; i++)
            {
                if (offers[i] == null)
                {
                    Debug.LogError($"Shop event contained a null offer at index {i}.", this);
                    return;
                }
            }

            for (int i = 0; i < offers.Count; i++)
            {
                if (!offerCards[i].Bind(offers[i], RequestPurchase))
                {
                    Debug.LogError($"Shop offer card at index {i} could not be bound.", this);
                    return;
                }
            }

            skipButton.interactable = true;
            DisableUnsupportedActions();
            SetVisible(true);
        }

        private void HandlePurchaseResolved(ShopPurchaseResult result)
        {
            if (!setupValid)
            {
                Debug.LogError("ShopPanelPresenter cannot display a purchase result because its UI references are invalid.", this);
                return;
            }

            if (result == null)
            {
                Debug.LogError("Shop event source published a null purchase result.", this);
                return;
            }

            for (int i = 0; i < offerCards.Length; i++)
            {
                if (offerCards[i].DisplayPurchaseResult(result))
                {
                    return;
                }
            }

            Debug.LogWarning($"No visible shop offer matched purchase result '{result.OfferId}'.", this);
        }

        private void HandleShopClosed()
        {
            if (skipButton != null)
            {
                skipButton.interactable = true;
            }

            if (rerollButton != null)
            {
                rerollButton.interactable = false;
            }

            SetVisible(false);
        }

        private void HandleSkipClicked()
        {
            if (commands == null)
            {
                Debug.LogError("ShopPanelPresenter has no flow command source.", this);
                return;
            }

            if (skipButton == null)
            {
                Debug.LogError("ShopPanelPresenter has no skip button.", this);
                return;
            }

            skipButton.interactable = false;
            commands.RequestShopSkip();
        }

        private void RequestPurchase(string offerId)
        {
            if (commands == null)
            {
                Debug.LogError("ShopPanelPresenter has no flow command source.", this);
                return;
            }

            commands.RequestPurchase(offerId);
        }

        private void DisableUnsupportedActions()
        {
            // Healing is display-only for now; reroll is driven by ShopRerollChanged.
            if (healingButton != null)
            {
                healingButton.interactable = false;
            }
        }

        private void HandleRerollChanged(ShopRerollViewData reroll)
        {
            if (reroll == null || rerollButton == null)
            {
                return;
            }

            rerollButton.interactable = reroll.Affordable;
            if (rerollPriceText != null)
            {
                rerollPriceText.text = reroll.Cost.ToString();
            }
        }

        private void HandleRerollClicked()
        {
            if (commands == null)
            {
                Debug.LogError("ShopPanelPresenter has no flow command source.", this);
                return;
            }

            // Re-enabled by the ShopRerollChanged that follows the reroll.
            rerollButton.interactable = false;
            commands.RequestShopReroll();
        }

        private void SetVisible(bool visible)
        {
            if (panel == null)
            {
                return;
            }

            panel.alpha = visible ? 1f : 0f;
            panel.interactable = visible;
            panel.blocksRaycasts = visible;
        }
    }
}
