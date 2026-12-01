using System;
using System.Collections.Generic;
using UnityEngine;

namespace COMP4122.Flow
{
    /// <summary>
    /// One shop visit: four distinct offers drawn from the unlocked pool, prices scaled by
    /// act, and each offer sold at most once. Gold is the only currency, so the wallet check
    /// happens here and nowhere else.
    /// </summary>
    public sealed class ShopEconomy
    {
        public const int OffersPerShop = 4;
        public const float PriceGrowthPerAct = 0.3f;

        // Reroll costs 10, 20, 30... within one shop visit, scaled by act like item prices,
        // so a reroll has to be worth more than a guaranteed buy.
        public const int RerollBaseCost = 10;
        public const int RerollCostStep = 10;

        private readonly List<ShopItemDef> stock = new List<ShopItemDef>(OffersPerShop);
        private readonly HashSet<string> sold = new HashSet<string>();

        public IReadOnlyList<ShopItemDef> Stock => stock;

        public int Act { get; private set; } = 1;

        public int RerollsThisVisit { get; private set; }

        public int RerollCost => Scale(RerollBaseCost + (RerollCostStep * RerollsThisVisit), Act);

        public static int PriceFor(ShopItemDef item, int act)
        {
            return Scale(item.BasePrice, act);
        }

        private static int Scale(int basePrice, int act)
        {
            return Mathf.RoundToInt(basePrice * (1f + (PriceGrowthPerAct * Mathf.Max(0, act - 1))));
        }

        /// <summary>Rolls a new shelf for a new shop visit. The stock is partly random, so builds adapt to it.</summary>
        public void Roll(int act, ICollection<string> unlocked, System.Random random)
        {
            Act = Math.Max(1, act);
            RerollsThisVisit = 0;
            Restock(unlocked, random, null);
        }

        /// <summary>
        /// Replaces the shelf within the same visit and raises the next reroll's cost. Items on the
        /// current shelf are left out when the pool is big enough, so a reroll always shows something new.
        /// Does not spend; the caller spends RerollCost first.
        /// </summary>
        public void Reroll(ICollection<string> unlocked, System.Random random)
        {
            List<ShopItemDef> previous = new List<ShopItemDef>(stock);
            RerollsThisVisit++;
            Restock(unlocked, random, previous);
        }

        private void Restock(ICollection<string> unlocked, System.Random random, List<ShopItemDef> exclude)
        {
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

            // Prefer items not on the last shelf; top up from it only when the pool is too small.
            List<ShopItemDef> repeats = new List<ShopItemDef>();
            if (exclude != null)
            {
                foreach (ShopItemDef item in exclude)
                {
                    if (pool.Remove(item))
                    {
                        repeats.Add(item);
                    }
                }
            }

            Draw(pool, random);
            Draw(repeats, random);
        }

        private void Draw(List<ShopItemDef> source, System.Random random)
        {
            while (stock.Count < OffersPerShop && source.Count > 0)
            {
                int index = random.Next(source.Count);
                stock.Add(source[index]);
                source.RemoveAt(index);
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
