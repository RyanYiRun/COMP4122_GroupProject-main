using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace COMP4122.Flow.EditorTools
{
    /// <summary>
    /// Editor-only self-check for B's pure logic: map generation, stat math, shop rules,
    /// evolution data and save round-trip. Menu: Tools > Flow > Run Self-Check.
    /// </summary>
    public static class FlowSelfCheck
    {
        private static int failures;

        [MenuItem("Tools/Flow/Run Self-Check")]
        public static void Run()
        {
            failures = 0;
            CheckMaps();
            CheckStats();
            CheckShop();
            CheckEvolutionData();
            CheckSave();
            CheckWavePacing();

            if (failures == 0)
            {
                Debug.Log("[Flow] Self-check passed.");
            }
            else
            {
                Debug.LogError($"[Flow] Self-check failed: {failures} problem(s).");
            }
        }

        private static void Expect(bool condition, string message)
        {
            if (!condition)
            {
                failures++;
                Debug.LogError("[Flow] " + message);
            }
        }

        private static void CheckMaps()
        {
            for (int seed = 1; seed <= 300; seed++)
            {
                ActMap map = MapGenerator.Generate(FlowContent.RowsPerAct, new System.Random(seed));
                Expect(map.Boss != null && map.Boss.Type == NodeType.Boss, $"seed {seed}: no boss");

                HashSet<int> reachable = new HashSet<int>();
                Queue<MapNode> open = new Queue<MapNode>();
                foreach (MapNode node in map.Row(0))
                {
                    Expect(node.Type == NodeType.Battle, $"seed {seed}: entry node {node.Id} is {node.Type}");
                    reachable.Add(node.Id);
                    open.Enqueue(node);
                }

                while (open.Count > 0)
                {
                    foreach (int next in open.Dequeue().Next)
                    {
                        if (reachable.Add(next))
                        {
                            open.Enqueue(map.Get(next));
                        }
                    }
                }

                foreach (MapNode node in map.Nodes)
                {
                    Expect(reachable.Contains(node.Id), $"seed {seed}: node {node.Id} unreachable");
                    Expect(node == map.Boss || node.Next.Count > 0, $"seed {seed}: node {node.Id} is a dead end");
                    foreach (int next in node.Next)
                    {
                        MapNode child = map.Get(next);
                        Expect(child.Row == node.Row + 1, $"seed {seed}: edge {node.Id}->{next} skips a row");
                        Expect(!(node.Type == NodeType.Shop && child.Type == NodeType.Shop), $"seed {seed}: shop follows shop");
                    }
                }
            }
        }

        private static void CheckStats()
        {
            PlayerStats stats = new PlayerStats();
            stats.SetBase(StatId.Damage, 10f);
            stats.AddModifiers(new[] { StatModifier.Add(StatId.Damage, 2f), StatModifier.Mul(StatId.Damage, 0.5f) });
            Expect(Mathf.Approximately(stats.Get(StatId.Damage), 6f), $"stat math: expected 6, got {stats.Get(StatId.Damage)}");
            Expect(Mathf.Approximately(stats.Get(StatId.Range), 0f), "unset stat should be 0");
        }

        private static void CheckShop()
        {
            ShopEconomy shop = new ShopEconomy();
            shop.Roll(1, new List<string>(), new System.Random(7));
            Expect(shop.Stock.Count == ShopEconomy.OffersPerShop, "shop must offer four items");

            HashSet<string> ids = new HashSet<string>();
            foreach (ShopItemDef item in shop.Stock)
            {
                Expect(ids.Add(item.Id), $"duplicate offer {item.Id}");
                Expect(item.UnlockId == null, $"locked item {item.Id} offered without unlock");
            }

            ShopItemDef first = shop.Stock[0];
            int price = ShopEconomy.PriceFor(first, 1);
            Expect(shop.Validate(first.Id, price - 1, false) == "Not enough gold.", "broke player could buy");
            Expect(shop.Validate("nope", 999, false) != null, "unknown offer accepted");
            Expect(shop.Validate(first.Id, price, false) == null, "affordable purchase rejected");
            shop.MarkSold(first.Id);
            Expect(shop.Validate(first.Id, 999, false) == "Already bought.", "item sold twice");

            ShopItemDef whetstone = System.Array.Find(FlowContent.ShopItems, i => i.Id == "whetstone");
            Expect(ShopEconomy.PriceFor(whetstone, 3) == Mathf.RoundToInt(whetstone.BasePrice * 1.6f), "act 3 price scaling");

            // Reroll: cost climbs within a visit, resets on the next visit, scales by act,
            // shows a full new shelf, and clears the sold marks.
            List<string> noUnlocks = new List<string>();
            shop.Roll(1, noUnlocks, new System.Random(3));
            Expect(shop.RerollCost == 10, $"first reroll should cost 10, got {shop.RerollCost}");
            HashSet<string> before = new HashSet<string>();
            foreach (ShopItemDef item in shop.Stock)
            {
                before.Add(item.Id);
            }

            shop.MarkSold(shop.Stock[0].Id);
            shop.Reroll(noUnlocks, new System.Random(4));
            Expect(shop.Stock.Count == ShopEconomy.OffersPerShop, "reroll must restock a full shelf");
            int fresh = 0;
            foreach (ShopItemDef item in shop.Stock)
            {
                fresh += before.Contains(item.Id) ? 0 : 1;
                Expect(shop.Validate(item.Id, 999, false) == null, $"rerolled {item.Id} still marked sold");
            }

            int basePool = System.Array.FindAll(FlowContent.ShopItems, i => i.UnlockId == null).Length;
            int expectedFresh = Mathf.Min(ShopEconomy.OffersPerShop, basePool - before.Count);
            Expect(fresh == expectedFresh, $"reroll should show {expectedFresh} new items, got {fresh}");

            Expect(shop.RerollCost == 20, $"second reroll should cost 20, got {shop.RerollCost}");
            shop.Roll(3, noUnlocks, new System.Random(5));
            Expect(shop.RerollCost == 16, $"act 3 first reroll should cost 16, got {shop.RerollCost}");
        }

        private static void CheckWavePacing()
        {
            float Pace(float progress) => COMP4122.Combat.WaveDirector.SpawnPace(progress);
            Expect(Mathf.Approximately(Pace(0.1f), 1f), "first wave should spawn at base rate");
            Expect(Pace(0.5f) > 1f && Pace(0.5f) < 2f, "density should climb mid-wave");
            Expect(Mathf.Approximately(Pace(0.8f), 2.5f), "final push should spawn fastest");
            Expect(Pace(0.95f) == 0f, "no spawns while rewards drop");
        }

        private static void CheckEvolutionData()
        {
            HashSet<string> ids = new HashSet<string>();
            foreach (EvolutionDef def in FlowContent.Evolutions)
            {
                Expect(ids.Add(def.Id), $"duplicate evolution id {def.Id}");
                Expect(def.ParentId == null || FlowContent.FindEvolution(def.ParentId) != null, $"{def.Id} has unknown parent {def.ParentId}");
            }

            // A boss before the last act offers two branches of the current evolution, so every
            // evolution reachable before then needs at least two unlocked children.
            List<string> none = new List<string>();
            List<string> all = new List<string>();
            foreach (AchievementDef a in FlowContent.Achievements)
            {
                all.Add(a.UnlockId);
            }

            CheckBranches(FlowContent.BaseEvolutionId, 0, none);
            CheckBranches(FlowContent.BaseEvolutionId, 0, all);
        }

        private static void CheckBranches(string id, int depth, List<string> unlocked)
        {
            if (depth >= FlowContent.Acts - 1)
            {
                return;
            }

            List<EvolutionDef> children = FlowContent.UnlockedChildren(id, unlocked);
            Expect(children.Count >= 2, $"evolution {id} has {children.Count} branch(es) with unlocks [{string.Join(",", unlocked)}]");
            foreach (EvolutionDef child in children)
            {
                CheckBranches(child.Id, depth + 1, unlocked);
            }
        }

        private static void CheckSave()
        {
            string path = Path.Combine(Path.GetTempPath(), "evoture_selfcheck.json");
            try
            {
                MetaSaveData data = new MetaSaveData { runsStarted = 3, bossesDefeated = 1 };
                Expect(data.CheckAchievements().Count == 1 && data.unlocked.Contains("iron_skin"), "boss achievement did not unlock iron_skin");
                Expect(Mathf.Approximately(new MetaSaveData { bossesDefeated = 99 }.MetaHealthBonus, FlowContent.MetaHealthCap), "meta health not capped");

                MetaSave.Save(data, path);
                MetaSave.Save(data, path); // second save exercises the replace path
                MetaSaveData loaded = MetaSave.Load(path);
                Expect(loaded.runsStarted == 3 && loaded.unlocked.Contains("iron_skin"), "save round-trip lost data");

                File.WriteAllText(path, "{ not json");
                Expect(MetaSave.Load(path).runsStarted == 0, "corrupt save did not reset");
                Expect(File.Exists(path + ".bak"), "corrupt save was not backed up");
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".bak");
            }
        }
    }
}
