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
        // Wave numbering is one-based.
        public int CurrentWave { get; }
        public int TotalWaves { get; }

        public HudSnapshot(float currentHealth, float maximumHealth, int coins, int currentWave, int totalWaves)
        {
            CurrentHealth = currentHealth;
            MaximumHealth = maximumHealth;
            Coins = coins;
            CurrentWave = currentWave;
            TotalWaves = totalWaves;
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

        public ShopOfferViewData(string id, string title, string description, int price, Sprite icon)
        {
            Id = id;
            Title = title;
            Description = description;
            Price = price;
            Icon = icon;
        }
    }

    /// <summary>
    /// Stable IDs for the shop actions that are not regular offer cards.
    /// </summary>
    public static class ShopActionIds
    {
        public const string HealingPotion = "shop-action:healing-potion";
        public const string Reroll = "shop-action:reroll";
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

    public enum MapRouteNodeType
    {
        Start,
        NormalBattle,
        EliteBattle,
        Shop,
        Event,
        Boss
    }

    /// <summary>
    /// Presentation-only route node. Position is normalized within the map area.
    /// The flow owner decides which nodes can be selected and what selection does.
    /// </summary>
    public sealed class MapRouteNodeViewData
    {
        public string Id { get; }
        public MapRouteNodeType Type { get; }
        public string Title { get; }
        public Vector2 Position { get; }
        public bool IsAvailable { get; }
        public bool IsCurrent { get; }
        public bool IsVisited { get; }
        public Sprite Icon { get; }

        public MapRouteNodeViewData(
            string id,
            MapRouteNodeType type,
            string title,
            Vector2 position,
            bool isAvailable,
            bool isCurrent,
            bool isVisited,
            Sprite icon = null)
        {
            Id = id;
            Type = type;
            Title = title;
            Position = position;
            IsAvailable = isAvailable;
            IsCurrent = isCurrent;
            IsVisited = isVisited;
            Icon = icon;
        }
    }

    public sealed class MapRouteConnectionViewData
    {
        public string FromNodeId { get; }
        public string ToNodeId { get; }
        public bool IsVisited { get; }

        public MapRouteConnectionViewData(string fromNodeId, string toNodeId, bool isVisited)
        {
            FromNodeId = fromNodeId;
            ToNodeId = toNodeId;
            IsVisited = isVisited;
        }
    }

    public sealed class MapRouteSnapshot
    {
        public IReadOnlyList<MapRouteNodeViewData> Nodes { get; }
        public IReadOnlyList<MapRouteConnectionViewData> Connections { get; }

        public MapRouteSnapshot(
            IReadOnlyList<MapRouteNodeViewData> nodes,
            IReadOnlyList<MapRouteConnectionViewData> connections)
        {
            Nodes = nodes;
            Connections = connections;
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
    /// A purchase result is published once per request. For a successful reroll, publish
    /// the refreshed ShopOpened snapshot before its purchase result. Close events follow
    /// accepted shop skips/completion or a committed evolution choice.
    /// </summary>
    public interface IRunFlowUiEvents
    {
        event Action<IReadOnlyList<ShopOfferViewData>> ShopOpened;
        event Action<ShopPurchaseResult> ShopPurchaseResolved;
        event Action ShopClosed;
        event Action<IReadOnlyList<EvolutionOptionViewData>> EvolutionOpened;
        event Action EvolutionClosed;
    }

    public interface IRunMapUiEvents
    {
        event Action<MapRouteSnapshot> MapRouteOpened;
        event Action MapRouteClosed;
    }

    /// <summary>
    /// UI forwards intent only. B owns purchase validation, currency changes,
    /// shop progression, and evolution effects. Healing and reroll use ShopActionIds
    /// with RequestPurchase, just like offer cards use their stable offer IDs.
    /// </summary>
    public interface IRunFlowUiCommands
    {
        void RequestPurchase(string offerId);
        void RequestShopSkip();
        void ChooseEvolution(string optionId);
    }

    /// <summary>
    /// UI forwards a stable route-node ID; the flow owner validates and commits the choice.
    /// </summary>
    public interface IRunMapUiCommands
    {
        void SelectMapRouteNode(string nodeId);
    }
}
