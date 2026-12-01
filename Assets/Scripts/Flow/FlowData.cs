using System.Collections.Generic;

namespace COMP4122.Flow
{
    public enum NodeType
    {
        Battle,
        Elite,
        Event,
        Shop,
        Boss
    }

    /// <summary>Player stats that shop items, events and evolutions can change.</summary>
    public enum StatId
    {
        Damage,
        FireInterval,
        Range,
        Knockback,
        ProjectileSpeed,
        ProjectilesPerShot,
        MoveSpeed,
        MaxHealth,
        DamageTaken
    }

    public enum ModifierOp
    {
        Add,
        Multiply
    }

    /// <summary>One stat change. Totals are (base + sum of Add) * product of Multiply.</summary>
    public readonly struct StatModifier
    {
        public readonly StatId Stat;
        public readonly ModifierOp Op;
        public readonly float Value;

        public StatModifier(StatId stat, ModifierOp op, float value)
        {
            Stat = stat;
            Op = op;
            Value = value;
        }

        public static StatModifier Add(StatId stat, float value) => new StatModifier(stat, ModifierOp.Add, value);

        public static StatModifier Mul(StatId stat, float value) => new StatModifier(stat, ModifierOp.Multiply, value);
    }

    public sealed class ShopItemDef
    {
        public readonly string Id;
        public readonly string Title;
        public readonly string Description;
        public readonly int BasePrice;
        public readonly float Heal;
        public readonly StatModifier[] Modifiers;
        // Null means always in the pool; otherwise a meta unlock id from AchievementDef.
        public readonly string UnlockId;

        public ShopItemDef(string id, string title, string description, int basePrice, float heal, StatModifier[] modifiers, string unlockId = null)
        {
            Id = id;
            Title = title;
            Description = description;
            BasePrice = basePrice;
            Heal = heal;
            Modifiers = modifiers ?? new StatModifier[0];
            UnlockId = unlockId;
        }
    }

    /// <summary>A node of the evolution tree. ParentId null marks the base kit.</summary>
    public sealed class EvolutionDef
    {
        public readonly string Id;
        public readonly string ParentId;
        public readonly string Title;
        public readonly string Description;
        public readonly StatModifier[] Modifiers;
        public readonly string UnlockId;

        public EvolutionDef(string id, string parentId, string title, string description, StatModifier[] modifiers, string unlockId = null)
        {
            Id = id;
            ParentId = parentId;
            Title = title;
            Description = description;
            Modifiers = modifiers ?? new StatModifier[0];
            UnlockId = unlockId;
        }
    }

    public sealed class EventDef
    {
        public readonly string Id;
        public readonly string Text;
        public readonly int Gold;
        public readonly float Heal;
        public readonly StatModifier[] Modifiers;
        public readonly float Weight;

        public EventDef(string id, string text, int gold, float heal, StatModifier[] modifiers, float weight)
        {
            Id = id;
            Text = text;
            Gold = gold;
            Heal = heal;
            Modifiers = modifiers ?? new StatModifier[0];
            Weight = weight;
        }
    }

    public enum MetaCounter
    {
        RunsStarted,
        RunsWon,
        BossesDefeated,
        BestAct
    }

    /// <summary>Reaching Threshold on Counter (across all runs) unlocks UnlockId forever.</summary>
    public sealed class AchievementDef
    {
        public readonly string UnlockId;
        public readonly string Title;
        public readonly MetaCounter Counter;
        public readonly int Threshold;

        public AchievementDef(string unlockId, string title, MetaCounter counter, int threshold)
        {
            UnlockId = unlockId;
            Title = title;
            Counter = counter;
            Threshold = threshold;
        }
    }

    /// <summary>
    /// All authored content for the run layer. Plain C# data (no ScriptableObjects) so the
    /// team can merge without asset conflicts.
    /// </summary>
    public static class FlowContent
    {
        public const int Acts = 3;
        public const int RowsPerAct = 6;
        public const float NodeSeconds = 60f;

        // Meta stat track: +5 max health per boss ever defeated, hard-capped at +20.
        public const float MetaHealthPerBoss = 5f;
        public const float MetaHealthCap = 20f;

        public static readonly ShopItemDef[] ShopItems =
        {
            new ShopItemDef("potion", "Healing Potion", "Restore 30 health.", 20, 30f, null),
            new ShopItemDef("whetstone", "Whetstone", "+2 wand damage.", 35, 0f, new[] { StatModifier.Add(StatId.Damage, 2f) }),
            new ShopItemDef("quick_draw", "Quick Draw", "Fire 12% faster.", 40, 0f, new[] { StatModifier.Mul(StatId.FireInterval, 0.88f) }),
            new ShopItemDef("boots", "Swift Boots", "+0.8 move speed.", 30, 0f, new[] { StatModifier.Add(StatId.MoveSpeed, 0.8f) }),
            new ShopItemDef("heart", "Heart Charm", "+20 max health.", 40, 0f, new[] { StatModifier.Add(StatId.MaxHealth, 20f) }),
            new ShopItemDef("lens", "Far Lens", "+2 targeting range.", 25, 0f, new[] { StatModifier.Add(StatId.Range, 2f) }),
            new ShopItemDef("heavy_shot", "Heavy Shot", "+3 knockback.", 25, 0f, new[] { StatModifier.Add(StatId.Knockback, 3f) }),
            new ShopItemDef("twin_rune", "Twin Rune", "Weapon: +1 bolt per shot, -15% damage.", 80, 0f,
                new[] { StatModifier.Add(StatId.ProjectilesPerShot, 1f), StatModifier.Mul(StatId.Damage, 0.85f) }),
            new ShopItemDef("iron_skin", "Iron Skin", "Take 15% less damage.", 50, 0f,
                new[] { StatModifier.Mul(StatId.DamageTaken, 0.85f) }, "iron_skin"),
            new ShopItemDef("elixir", "Grand Elixir", "Restore 60 health, +10 max health.", 45, 60f,
                new[] { StatModifier.Add(StatId.MaxHealth, 10f) }, "elixir"),
        };

        public const string BaseEvolutionId = "base_wand";

        // Each boss offers two children of the current evolution: they change how the wand
        // behaves (spread, cadence, reach), not just its damage.
        public static readonly EvolutionDef[] Evolutions =
        {
            new EvolutionDef(BaseEvolutionId, null, "Apprentice Wand", "Single bolt at the nearest enemy.", null),

            new EvolutionDef("scatter", BaseEvolutionId, "Scatter Wand", "Fire a 3-bolt fan; each bolt hits softer.",
                new[] { StatModifier.Add(StatId.ProjectilesPerShot, 2f), StatModifier.Mul(StatId.Damage, 0.7f) }),
            new EvolutionDef("rapid", BaseEvolutionId, "Rapid Wand", "Fire twice as fast at shorter range.",
                new[] { StatModifier.Mul(StatId.FireInterval, 0.5f), StatModifier.Mul(StatId.Damage, 0.7f), StatModifier.Add(StatId.Range, -2f) }),
            new EvolutionDef("storm", BaseEvolutionId, "Storm Wand", "Two fast bolts per shot. Unlocked by winning a run.",
                new[] { StatModifier.Add(StatId.ProjectilesPerShot, 1f), StatModifier.Mul(StatId.FireInterval, 0.75f), StatModifier.Mul(StatId.Damage, 0.8f) },
                "storm"),

            new EvolutionDef("nova", "scatter", "Nova", "A wide 6-bolt ring that fires a little slower.",
                new[] { StatModifier.Add(StatId.ProjectilesPerShot, 3f), StatModifier.Mul(StatId.FireInterval, 1.2f) }),
            new EvolutionDef("buckshot", "scatter", "Buckshot", "Close-range blast that hurls enemies back.",
                new[] { StatModifier.Add(StatId.Knockback, 8f), StatModifier.Mul(StatId.Damage, 1.4f), StatModifier.Add(StatId.Range, -3f) }),

            new EvolutionDef("gatling", "rapid", "Gatling", "Fire even faster, but move slower while you do.",
                new[] { StatModifier.Mul(StatId.FireInterval, 0.6f), StatModifier.Mul(StatId.MoveSpeed, 0.85f) }),
            new EvolutionDef("sniper", "rapid", "Sniper", "Slow, long-range bolts that hit very hard.",
                new[] { StatModifier.Add(StatId.Range, 8f), StatModifier.Mul(StatId.Damage, 3f), StatModifier.Mul(StatId.FireInterval, 2.2f), StatModifier.Mul(StatId.ProjectileSpeed, 1.6f) }),

            new EvolutionDef("tempest", "storm", "Tempest", "Four bolts per shot.",
                new[] { StatModifier.Add(StatId.ProjectilesPerShot, 2f), StatModifier.Mul(StatId.Damage, 0.85f) }),
            new EvolutionDef("eye", "storm", "Eye of the Storm", "Bolts fly faster and further; you take less damage.",
                new[] { StatModifier.Mul(StatId.ProjectileSpeed, 1.5f), StatModifier.Add(StatId.Range, 4f), StatModifier.Mul(StatId.DamageTaken, 0.8f) }),
        };

        public static readonly EventDef[] Events =
        {
            new EventDef("purse", "You find a dropped purse: +40 gold.", 40, 0f, null, 1f),
            new EventDef("spring", "A healing spring restores 35 health.", 0, 35f, null, 1f),
            new EventDef("shrine", "A cursed shrine: -10 max health, +80 gold.", 80, 0f, new[] { StatModifier.Add(StatId.MaxHealth, -10f) }, 0.7f),
            new EventDef("dummy", "A training dummy sharpens your aim: +1 wand damage.", 0, 0f, new[] { StatModifier.Add(StatId.Damage, 1f) }, 0.8f),
        };

        public static readonly AchievementDef[] Achievements =
        {
            new AchievementDef("iron_skin", "Defeat a boss: Iron Skin joins the shop.", MetaCounter.BossesDefeated, 1),
            new AchievementDef("elixir", "Reach act 2: Grand Elixir joins the shop.", MetaCounter.BestAct, 2),
            new AchievementDef("storm", "Win a run: the Storm Wand branch unlocks.", MetaCounter.RunsWon, 1),
        };

        public static EvolutionDef FindEvolution(string id)
        {
            for (int i = 0; i < Evolutions.Length; i++)
            {
                if (Evolutions[i].Id == id)
                {
                    return Evolutions[i];
                }
            }

            return null;
        }

        /// <summary>Children of an evolution that the player has unlocked.</summary>
        public static List<EvolutionDef> UnlockedChildren(string parentId, ICollection<string> unlocked)
        {
            List<EvolutionDef> result = new List<EvolutionDef>();
            for (int i = 0; i < Evolutions.Length; i++)
            {
                EvolutionDef def = Evolutions[i];
                if (def.ParentId == parentId && (def.UnlockId == null || unlocked.Contains(def.UnlockId)))
                {
                    result.Add(def);
                }
            }

            return result;
        }
    }
}
