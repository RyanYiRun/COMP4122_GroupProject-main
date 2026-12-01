using System;
using System.Collections.Generic;
using UnityEngine;

namespace COMP4122.UI.Contracts
{
    /// <summary>
    /// Immutable presentation snapshot. A must publish a complete initial snapshot
    /// when a HUD consumer subscribes, then publish again whenever a value changes.
    /// </summary>
    public sealed class HudSnapshot
    {
        public float CurrentHealth { get; }
        public float MaximumHealth { get; }
        public int Coins { get; }
        public float RemainingTimeSeconds { get; }
        public bool ShowRunHud { get; }
        public bool ShowCombatTimer { get; }

        public HudSnapshot(
            float currentHealth,
            float maximumHealth,
            int coins,
            float remainingTimeSeconds,
            bool showRunHud,
            bool showCombatTimer)
        {
            CurrentHealth = currentHealth;
            MaximumHealth = maximumHealth;
            Coins = coins;
            RemainingTimeSeconds = remainingTimeSeconds;
            ShowRunHud = showRunHud;
            ShowCombatTimer = showCombatTimer;
        }
    }

    /// <summary>
    /// Presentation-only shop data. Id is the stable key sent back to B for a purchase.
    /// </summary>
    public sealed class ShopOfferViewData
    {
        public string Id { get; }
        public string Title { get; }
        public string Description { get; }
        public int Price { get; }
        public Sprite Icon { get; }

        public ShopOfferViewData(string id, string title, string description, int price, Sprite icon = null)
        {
            Id = id;
            Title = title;
            Description = description;
            Price = price;
            Icon = icon;
        }
    }

    /// <summary>
    /// Result raised by B for every purchase request. A failed result includes a
    /// user-facing reason in Message; the UI does not decide whether a purchase is valid.
    /// </summary>
    public sealed class ShopPurchaseResult
    {
        public string OfferId { get; }
        public bool Succeeded { get; }
        public string Message { get; }

        public ShopPurchaseResult(string offerId, bool succeeded, string message)
        {
            OfferId = offerId;
            Succeeded = succeeded;
            Message = message;
        }
    }

    /// <summary>
    /// Reroll state for the open shop: gold the next reroll costs and whether the wallet
    /// covers it. B publishes it when a shop opens and whenever either value changes.
    /// </summary>
    public sealed class ShopRerollViewData
    {
        public int Cost { get; }
        public bool Affordable { get; }

        public ShopRerollViewData(int cost, bool affordable)
        {
            Cost = cost;
            Affordable = affordable;
        }
    }

    /// <summary>
    /// Presentation-only evolution data. Id is the stable key sent back to B.
    /// </summary>
    public sealed class EvolutionOptionViewData
    {
        public string Id { get; }
        public string Title { get; }
        public string Description { get; }

        public EvolutionOptionViewData(string id, string title, string description)
        {
            Id = id;
            Title = title;
            Description = description;
        }
    }

    /// <summary>
    /// A publishes complete snapshots, including one immediately after a HUD listener
    /// subscribes, so the view can render without reading or deriving game state.
    /// </summary>
    public interface IRunHudEventSource
    {
        event Action<HudSnapshot> HudChanged;
    }

    /// <summary>
    /// B publishes four offers per shop and two choices per evolution selection.
    /// A purchase result is published once per request. Close events follow accepted
    /// shop skips/completion or a committed evolution choice. A reroll republishes
    /// ShopOpened with the new offers.
    /// </summary>
    public interface IRunFlowUiEvents
    {
        event Action<IReadOnlyList<ShopOfferViewData>> ShopOpened;
        event Action<ShopPurchaseResult> ShopPurchaseResolved;
        event Action<ShopRerollViewData> ShopRerollChanged;
        event Action ShopClosed;
        event Action<IReadOnlyList<EvolutionOptionViewData>> EvolutionOpened;
        event Action EvolutionClosed;
    }

    /// <summary>
    /// UI forwards intent only. B owns purchase validation, currency changes,
    /// shop progression, and evolution effects.
    /// </summary>
    public interface IRunFlowUiCommands
    {
        void RequestPurchase(string offerId);
        void RequestShopReroll();
        void RequestShopSkip();
        void ChooseEvolution(string optionId);
    }

}
