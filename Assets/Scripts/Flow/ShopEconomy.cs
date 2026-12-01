using System;
using System.Collections.Generic;
using UnityEngine;

namespace COMP4122.Flow
{
    /// <summary>
    /// One shop visit: three distinct offers drawn from the unlocked pool, prices scaled by
    /// act, and each offer sold at most once. Gold is the only currency, so the wallet check
    /// happens here and nowhere else.
    /// </summary>
    public sealed class ShopEconomy
    {
        public const int OffersPerShop = 3;
        public const float PriceGrowthPerAct = 0.3f;

        private readonly List<ShopItemDef> stock = new List<ShopItemDef>(OffersPerShop);
        private readonly HashSet<string> sold = new HashSet<string>();

        public IReadOnlyList<ShopItemDef> Stock => stock;

        public int Act { get; private set; } = 1;

        public static int PriceFor(ShopItemDef item, int act)
        {
            return Mathf.RoundToInt(item.BasePrice * (1f + (PriceGrowthPerAct * Mathf.Max(0, act - 1))));
        }

        /// <summary>Rolls a new shelf. The stock is partly random, so builds adapt to it.</summary>
        public void Roll(int act, ICollection<string> unlocked, System.Random random)
        {
            Act = Math.Max(1, act);
            stock.Clear();
            sold.Clear();

            List<ShopItemDef> pool = new List<ShopItemDef>();
            foreach (ShopItemDef item in FlowContent.ShopItems)
            {
                if (item.UnlockId == null || unlocked.Contains(item.UnlockId))
                {
                    pool.Add(item);
                }
            }

            while (stock.Count < OffersPerShop && pool.Count > 0)
            {
                int index = random.Next(pool.Count);
                stock.Add(pool[index]);
                pool.RemoveAt(index);
            }
        }

        public ShopItemDef Find(string offerId)
        {
            for (int i = 0; i < stock.Count; i++)
            {
                if (stock[i].Id == offerId)
                {
                    return stock[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Validates a purchase. Returns null when it may go ahead, otherwise the user-facing
        /// reason. Does not spend; the caller spends only after this passes.
        /// </summary>
        public string Validate(string offerId, int coins, bool atFullHealth)
        {
            ShopItemDef item = Find(offerId);
            if (item == null)
            {
                return "That item is not for sale.";
            }

            if (sold.Contains(offerId))
            {
                return "Already bought.";
            }

            if (coins < PriceFor(item, Act))
            {
                return "Not enough gold.";
            }

            if (item.Heal > 0f && item.Modifiers.Length == 0 && atFullHealth)
            {
                return "Already at full health.";
            }

            return null;
        }

        public void MarkSold(string offerId)
        {
            sold.Add(offerId);
        }
    }
}
