using System;
using COMP4122.UI.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace COMP4122.UI
{
    public sealed class ShopOfferCardView : MonoBehaviour
    {
        [SerializeField] private Button purchaseButton;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Image offerIcon;

        private string offerId;
        private Action<string> purchaseRequested;

        private void Awake()
        {
            if (purchaseButton == null || titleText == null || descriptionText == null || priceText == null || statusText == null || offerIcon == null)
            {
                Debug.LogError("ShopOfferCardView requires a purchase button, offer icon, and title, description, price, and status text references.", this);
            }
        }

        public bool Bind(ShopOfferViewData offer, Action<string> onPurchaseRequested)
        {
            if (offer == null)
            {
                Debug.LogError("ShopOfferCardView cannot display a null offer.", this);
                return false;
            }

            if (onPurchaseRequested == null)
            {
                Debug.LogError("ShopOfferCardView requires a purchase callback.", this);
                return false;
            }

            if (string.IsNullOrWhiteSpace(offer.Id))
            {
                Debug.LogError("Shop offer must include a stable ID.", this);
                return false;
            }

            if (offer.Icon == null)
            {
                Debug.LogError($"Shop offer '{offer.Id}' must include an icon.", this);
                return false;
            }

            if (purchaseButton == null || titleText == null || descriptionText == null || priceText == null || statusText == null || offerIcon == null)
            {
                Debug.LogError("ShopOfferCardView has missing UI references and cannot display the offer.", this);
                return false;
            }

            offerId = offer.Id;
            purchaseRequested = onPurchaseRequested;
            titleText.text = offer.Title;
            descriptionText.text = offer.Description;
            priceText.text = offer.Price.ToString();
            offerIcon.sprite = offer.Icon;
            statusText.text = string.Empty;
            purchaseButton.interactable = true;
            purchaseButton.onClick.RemoveListener(HandlePurchaseClicked);
            purchaseButton.onClick.AddListener(HandlePurchaseClicked);
            return true;
        }

        public bool DisplayPurchaseResult(ShopPurchaseResult result)
        {
            if (result == null)
            {
                Debug.LogError("ShopOfferCardView received a null purchase result.", this);
                return false;
            }

            if (result.OfferId != offerId)
            {
                return false;
            }

            if (statusText == null || purchaseButton == null)
            {
                Debug.LogError("ShopOfferCardView has missing UI references and cannot display the purchase result.", this);
                return false;
            }

            if (!result.Succeeded && string.IsNullOrWhiteSpace(result.Message))
            {
                Debug.LogError("Failed purchase result must include a user-facing message.", this);
                statusText.text = "Purchase failed.";
            }
            else
            {
                statusText.text = result.Succeeded ? "Purchased" : result.Message;
            }

            purchaseButton.interactable = !result.Succeeded;
            return true;
        }

        private void HandlePurchaseClicked()
        {
            if (purchaseRequested == null)
            {
                Debug.LogError("ShopOfferCardView has no purchase callback.", this);
                return;
            }

            if (purchaseButton == null)
            {
                Debug.LogError("ShopOfferCardView has no purchase button.", this);
                return;
            }

            purchaseButton.interactable = false;
            statusText.text = "Purchasing...";
            purchaseRequested.Invoke(offerId);
        }

        private void OnDestroy()
        {
            if (purchaseButton != null)
            {
                purchaseButton.onClick.RemoveListener(HandlePurchaseClicked);
            }
        }
    }
}
