using System;
using System.Collections.Generic;
using COMP4122.UI.Contracts;
using UnityEngine;

namespace COMP4122.UI
{
    public sealed class UiPrefabPreviewHarness : MonoBehaviour, IRunHudEventSource, IRunFlowUiEvents, IRunFlowUiCommands
    {
        [SerializeField] private HudPresenter hudPresenter;
        [SerializeField] private ShopPanelPresenter shopPresenter;
        [SerializeField] private EvolutionPanelPresenter evolutionPresenter;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip clickClip;
        [SerializeField] private AudioClip purchaseClip;
        [SerializeField] private AudioClip skipClip;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip chooseClip;
        [SerializeField] private Sprite frostWandIcon;
        [SerializeField] private Sprite flameTomeIcon;
        [SerializeField] private Sprite luckyCloverIcon;
        [SerializeField] private Sprite swiftBootsIcon;
        [SerializeField, Tooltip("Disable when a game-flow owner supplies the UI event and command interfaces.")]
        private bool previewOnPlay = true;

        private bool previewRerolled;

        public event Action<HudSnapshot> HudChanged;
        public event Action<IReadOnlyList<ShopOfferViewData>> ShopOpened;
        public event Action<ShopPurchaseResult> ShopPurchaseResolved;
        public event Action ShopClosed;
        public event Action<IReadOnlyList<EvolutionOptionViewData>> EvolutionOpened;
        public event Action EvolutionClosed;

        private void Start()
        {
            if (!previewOnPlay)
            {
                return;
            }

            if (hudPresenter != null)
            {
                hudPresenter.Bind(this);
                HudChanged?.Invoke(new HudSnapshot(72f, 100f, 125, 3, 8));
            }

            if (shopPresenter != null)
            {
                shopPresenter.Bind(this, this);
                Play(openClip);
                ShopOpened?.Invoke(BuildPreviewShopOffers());
            }

            if (evolutionPresenter != null)
            {
                evolutionPresenter.Bind(this, this);
                Play(openClip);
                EvolutionOpened?.Invoke(new[]
                {
                    new EvolutionOptionViewData("swift", "Swift Strikes", "Attack faster with every hit."),
                    new EvolutionOptionViewData("fortify", "Stone Skin", "Take less damage from enemies.")
                });
            }
        }

        public void RequestPurchase(string offerId)
        {
            if (string.IsNullOrWhiteSpace(offerId))
            {
                Debug.LogError("Preview purchase requires an offer ID.", this);
                return;
            }

            Play(clickClip);
            if (offerId == ShopActionIds.Reroll)
            {
                previewRerolled = !previewRerolled;
                ShopOpened?.Invoke(BuildPreviewShopOffers());
            }

            ShopPurchaseResolved?.Invoke(new ShopPurchaseResult(offerId, true, string.Empty));
            Play(purchaseClip);
        }

        public void RequestShopSkip()
        {
            Play(skipClip);
            ShopClosed?.Invoke();
        }

        public void ChooseEvolution(string optionId)
        {
            if (string.IsNullOrWhiteSpace(optionId))
            {
                Debug.LogError("Preview evolution choice requires an option ID.", this);
                return;
            }

            Play(chooseClip);
            EvolutionClosed?.Invoke();
        }

        private void Play(AudioClip clip)
        {
            if (clip == null)
            {
                return;
            }

            if (audioSource == null)
            {
                Debug.LogError("UI preview audio clips are assigned but the AudioSource is missing.", this);
                return;
            }

            audioSource.PlayOneShot(clip);
        }

        private ShopOfferViewData[] BuildPreviewShopOffers()
        {
            if (!previewRerolled)
            {
                return new[]
                {
                    new ShopOfferViewData("frost-wand", "Frost Wand", "Slow nearby enemies.", 300, frostWandIcon),
                    new ShopOfferViewData("flame-tome", "Flame Tome", "Burn enemies on hit.", 280, flameTomeIcon),
                    new ShopOfferViewData("lucky-clover", "Lucky Clover", "Improve your fortune.", 180, luckyCloverIcon),
                    new ShopOfferViewData("swift-boots", "Swift Boots", "Move faster.", 220, swiftBootsIcon)
                };
            }

            return new[]
            {
                new ShopOfferViewData("ice-shards", "Ice Shards", "Add a chilling attack.", 260, frostWandIcon),
                new ShopOfferViewData("ember-tome", "Ember Tome", "Add a burning attack.", 290, flameTomeIcon),
                new ShopOfferViewData("fortune-charm", "Fortune Charm", "Improve your fortune.", 200, luckyCloverIcon),
                new ShopOfferViewData("gale-boots", "Gale Boots", "Move faster.", 240, swiftBootsIcon)
            };
        }
    }
}
