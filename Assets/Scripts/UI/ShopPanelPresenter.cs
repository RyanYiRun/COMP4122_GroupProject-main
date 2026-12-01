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
        [SerializeField] private TMP_Text healingStatusText;
        [SerializeField] private Button rerollButton;
        [SerializeField] private TMP_Text rerollStatusText;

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
                         healingStatusText != null &&
                         rerollButton != null &&
                         rerollStatusText != null;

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
                Debug.LogError("ShopPanelPresenter requires a CanvasGroup, exactly four offer cards, and leave, healing, and reroll controls.", this);
            }

            ResetActionButtons();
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
            if (skipButton != null)
            {
                skipButton.onClick.AddListener(HandleSkipClicked);
            }

            if (healingButton != null)
            {
                healingButton.onClick.AddListener(HandleHealingClicked);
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

            if (healingButton != null)
            {
                healingButton.onClick.RemoveListener(HandleHealingClicked);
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
            ResetActionButtons();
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

            if (DisplayActionPurchaseResult(result, ShopActionIds.HealingPotion, healingButton, healingStatusText))
            {
                return;
            }

            if (DisplayActionPurchaseResult(result, ShopActionIds.Reroll, rerollButton, rerollStatusText))
            {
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

            ResetActionButtons();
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

        private void HandleHealingClicked()
        {
            RequestActionPurchase(ShopActionIds.HealingPotion, healingButton, healingStatusText, "Purchasing...");
        }

        private void HandleRerollClicked()
        {
            RequestActionPurchase(ShopActionIds.Reroll, rerollButton, rerollStatusText, "Rerolling...");
        }

        private void RequestActionPurchase(string actionId, Button actionButton, TMP_Text actionStatusText, string pendingMessage)
        {
            if (commands == null)
            {
                Debug.LogError("ShopPanelPresenter has no flow command source.", this);
                return;
            }

            if (actionButton == null || actionStatusText == null)
            {
                Debug.LogError($"ShopPanelPresenter has missing UI references for shop action '{actionId}'.", this);
                return;
            }

            actionButton.interactable = false;
            actionStatusText.text = pendingMessage;
            commands.RequestPurchase(actionId);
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

        private bool DisplayActionPurchaseResult(ShopPurchaseResult result, string actionId, Button actionButton, TMP_Text actionStatusText)
        {
            if (result.OfferId != actionId)
            {
                return false;
            }

            if (actionButton == null || actionStatusText == null)
            {
                Debug.LogError($"ShopPanelPresenter has missing UI references for shop action '{actionId}'.", this);
                return false;
            }

            if (!result.Succeeded && string.IsNullOrWhiteSpace(result.Message))
            {
                Debug.LogError($"Failed shop action '{actionId}' must include a user-facing message.", this);
                actionStatusText.text = "Purchase failed.";
            }
            else
            {
                if (!result.Succeeded)
                {
                    actionStatusText.text = result.Message;
                }
                else
                {
                    actionStatusText.text = actionId == ShopActionIds.Reroll ? "Rerolled" : "Purchased";
                }
            }

            actionButton.interactable = true;
            return true;
        }

        private void ResetActionButtons()
        {
            if (healingButton != null)
            {
                healingButton.interactable = true;
            }

            if (healingStatusText != null)
            {
                healingStatusText.text = string.Empty;
            }

            if (rerollButton != null)
            {
                rerollButton.interactable = true;
            }

            if (rerollStatusText != null)
            {
                rerollStatusText.text = string.Empty;
            }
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
