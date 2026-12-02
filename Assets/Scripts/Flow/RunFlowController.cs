using System;
using System.Collections.Generic;
using COMP4122.Combat;
using COMP4122.Flow.Contracts;
using COMP4122.UI;
using COMP4122.UI.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace COMP4122.Flow
{
    public enum RunState
    {
        Starting,
        Map,
        Combat,
        Shop,
        Evolution,
        Ended
    }

    /// <summary>
    /// B's run state machine: map -> battle / elite / event / boss -> post-combat shop
    /// -> map ... -> boss -> evolution -> next act. It drives A's WaveDirector,
    /// feeds C's shop and evolution panels, and keeps meta progress in a save file.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RunFlowController : MonoBehaviour,
        IRunFlowUiEvents, IRunFlowUiCommands, IRunMapEvents, IRunMapCommands
    {
        [SerializeField, Tooltip("0 picks a random seed each run.")]
        private int seed;

        [SerializeField, Min(1)] private int acts = FlowContent.Acts;
        [SerializeField, Min(2)] private int rowsPerAct = FlowContent.RowsPerAct;

        [Header("Difficulty")]
        [SerializeField, Min(0.1f), Tooltip("Enemy health multiplier in act 1. 0.5 lets the starting wand kill grunts in one bolt.")]
        private float enemyHealthScaleAct1 = 0.5f;

        [SerializeField, Min(0f), Tooltip("Added to the enemy health multiplier for each act after the first.")]
        private float enemyHealthGrowthPerAct = 0.3f;

        [SerializeField, Min(0)] private int eliteBounty = 80;
        [SerializeField, Tooltip("Walk frames used by elite nodes (pill bug).")]
        private Sprite[] eliteWalkFrames;
        [SerializeField, Tooltip("Curl poses stepped through while the elite winds up its charge.")]
        private Sprite[] eliteTelegraphFrames;

        [SerializeField, Range(0.1f, 1f), Tooltip("Multiplies all damage the player takes, before items and evolutions.")]
        private float playerDamageTakenScale = 0.7f;

        public event Action<IReadOnlyList<ShopOfferViewData>> ShopOpened;
        public event Action<ShopPurchaseResult> ShopPurchaseResolved;
        public event Action<ShopRerollViewData> ShopRerollChanged;
        public event Action ShopClosed;
        public event Action<IReadOnlyList<EvolutionOptionViewData>> EvolutionOpened;
        public event Action EvolutionClosed;
        public event Action<MapViewData> MapOpened;
        public event Action MapClosed;
        public event Action<RunSummaryViewData> RunEnded;

        public RunState State { get; private set; } = RunState.Starting;

        public int Act { get; private set; }

        public string CurrentEvolutionId { get; private set; } = FlowContent.BaseEvolutionId;

        public MapViewData LastMap { get; private set; }

        public RunSummaryViewData LastSummary { get; private set; }

        public bool IsPaused { get; private set; }

        public int TotalActs => acts;

        public int NodesCleared => nodesCleared;

        /// <summary>One-based row of the node being played (boss row = TotalRows); 0 before the first pick.</summary>
        public int CurrentRow => current != null ? current.Row + 1 : 0;

        public int TotalRows => map != null ? map.Rows + 1 : 0;

        // Survives the scene reload so Restart Run skips the main menu.
        private static bool startRunOnNextLoad;

        private WaveDirector waveDirector;
        private CoinWallet wallet;
        private PlayerHealth health;
        private PlayerController controller;
        private AutoWeapon weapon;

        private readonly PlayerStats stats = new PlayerStats();
        private readonly ShopEconomy shop = new ShopEconomy();
        private readonly HashSet<int> visited = new HashSet<int>();
        private readonly List<EvolutionDef> evolutionChoices = new List<EvolutionDef>(2);
        private System.Random random;
        private MetaSaveData meta;
        private string savePath;
        private ActMap map;
        private MapNode current;
        private string pendingMessage;
        private int nodesCleared;
        private bool waveTimerDone;
        private bool bossDefeated;
        private bool weaponUsable;
        private float timeScaleBeforePause = 1f;
        private Enemy boss;

        private void Awake()
        {
            GameAudio.EnsureExists();
            ArenaCameraFit.Install();
            waveDirector = FindObjectOfType<WaveDirector>();
            wallet = FindObjectOfType<CoinWallet>();
            health = FindObjectOfType<PlayerHealth>();
            controller = FindObjectOfType<PlayerController>();
            weapon = FindObjectOfType<AutoWeapon>();

            if (waveDirector == null || wallet == null || health == null)
            {
                Debug.LogError("RunFlowController needs a WaveDirector, CoinWallet and PlayerHealth in the scene.", this);
                enabled = false;
                return;
            }

            // Must happen before WaveDirector.Start, which would otherwise auto-run its waves.
            waveDirector.ExternallyDriven = true;
            savePath = MetaSave.DefaultPath;

            // Added in code so the scene setup tool can never leave the run without a run-over screen.
            if (GetComponent<RunOverGui>() == null)
            {
                gameObject.AddComponent<RunOverGui>();
            }

            if (GetComponent<PauseMenu>() == null)
            {
                gameObject.AddComponent<PauseMenu>();
            }
        }

        private void Start()
        {
            weaponUsable = weapon != null && weapon.enabled;
            // The run waits on the main menu; keep the player still and the wand off until it starts.
            SetPlayerActive(false);
            BindPresenters();
            waveDirector.WaveEnded += HandleWaveEnded;
            health.Died += HandlePlayerDied;

            if (startRunOnNextLoad)
            {
                startRunOnNextLoad = false;
                if (BeginRunFromMenu())
                {
                    MainMenuPresenter menu = FindObjectOfType<MainMenuPresenter>();
                    if (menu != null)
                    {
                        menu.gameObject.SetActive(false);
                    }
                }
            }
        }

        private void OnDestroy()
        {
            if (waveDirector != null)
            {
                waveDirector.WaveEnded -= HandleWaveEnded;
            }

            if (health != null)
            {
                health.Died -= HandlePlayerDied;
            }

            if (boss != null)
            {
                boss.Died -= HandleBossDied;
            }
        }

        private void Update()
        {
            // Completion is checked here, not inside the death/wave callbacks, so the
            // field is never cleared while combat code is still iterating its lists.
            if (State == RunState.Combat && waveTimerDone && (current.Type != NodeType.Boss || bossDefeated))
            {
                CompleteCombat();
            }
        }

        private void BindPresenters()
        {
            ShopPanelPresenter shopPresenter = FindObjectOfType<ShopPanelPresenter>(true);
            if (shopPresenter != null)
            {
                shopPresenter.Bind(this, this);
            }
            else
            {
                Debug.LogError("RunFlowController found no ShopPanelPresenter. Run Tools > Flow > Add Run Flow To Scene.", this);
            }

            EvolutionPanelPresenter evolutionPresenter = FindObjectOfType<EvolutionPanelPresenter>(true);
            if (evolutionPresenter != null)
            {
                evolutionPresenter.Bind(this, this);
            }
            else
            {
                Debug.LogError("RunFlowController found no EvolutionPanelPresenter. Run Tools > Flow > Add Run Flow To Scene.", this);
            }
        }

        // ---- Run and act ----

        private void BeginRun()
        {
            Time.timeScale = 1f;
            random = seed != 0 ? new System.Random(seed) : new System.Random();

            meta = MetaSave.Load(savePath);
            meta.runsStarted++;
            pendingMessage = UnlockMessage(meta.CheckAchievements());
            MetaSave.Save(meta, savePath);

            stats.CaptureBase(weapon, controller, health);
            stats.SetBase(StatId.DamageTaken, playerDamageTakenScale);
            if (meta.MetaHealthBonus > 0f)
            {
                stats.AddModifiers(new[] { StatModifier.Add(StatId.MaxHealth, meta.MetaHealthBonus) });
            }

            stats.Apply(weapon, controller, health);
            CurrentEvolutionId = FlowContent.BaseEvolutionId;
            nodesCleared = 0;
            Act = 1;
            StartAct();
        }

        public bool BeginRunFromMenu()
        {
            if (!isActiveAndEnabled)
            {
                Debug.LogError("RunFlowController is disabled and cannot start a run.", this);
                return false;
            }

            if (State != RunState.Starting)
            {
                Debug.LogWarning($"A new run cannot start from state {State}.", this);
                return false;
            }

            BeginRun();
            return State == RunState.Map;
        }

        private void StartAct()
        {
            map = MapGenerator.Generate(rowsPerAct, random);
            current = null;
            visited.Clear();

            if (Act > meta.bestAct)
            {
                meta.bestAct = Act;
                AppendMessage(UnlockMessage(meta.CheckAchievements()));
                MetaSave.Save(meta, savePath);
            }

            OpenMap();
        }

        private void OpenMap()
        {
            State = RunState.Map;
            SetPlayerActive(false);
            LastMap = BuildMapView(pendingMessage);
            pendingMessage = null;
            MapOpened?.Invoke(LastMap);
        }

        private MapViewData BuildMapView(string message)
        {
            List<MapNodeViewData> nodes = new List<MapNodeViewData>(map.Nodes.Count);
            foreach (MapNode node in map.Nodes)
            {
                List<string> next = new List<string>(node.Next.Count);
                foreach (int id in node.Next)
                {
                    next.Add(id.ToString());
                }

                nodes.Add(new MapNodeViewData(node.Id.ToString(), node.Type, node.Row, node.Column, next,
                    IsSelectable(node), visited.Contains(node.Id)));
            }

            return new MapViewData(Act, acts, map.Rows, nodes, message);
        }

        private bool IsSelectable(MapNode node)
        {
            return current == null ? node.Row == 0 : current.Next.Contains(node.Id);
        }

        public void ChooseNode(string nodeId)
        {
            if (State != RunState.Map)
            {
                Debug.LogWarning($"[RunFlow] Ignored node choice '{nodeId}' outside the map.", this);
                return;
            }

            GameAudio.Play(GameAudio.Sfx.Click);
            MapNode node = int.TryParse(nodeId, out int id) ? map.Get(id) : null;
            if (node == null || !IsSelectable(node))
            {
                Debug.LogWarning($"[RunFlow] Node '{nodeId}' is not reachable from the current position.", this);
                return;
            }

            current = node;
            visited.Add(node.Id);
            MapClosed?.Invoke();

            switch (node.Type)
            {
                case NodeType.Shop:
                    Debug.LogError("[RunFlow] Shop nodes are not selectable; shops are opened after combat.", this);
                    return;
                case NodeType.Event:
                    ResolveEvent();
                    break;
                default:
                    StartCombat(node);
                    break;
            }
        }

        // ---- Combat nodes ----

        private void StartCombat(MapNode node)
        {
            State = RunState.Combat;
            waveTimerDone = false;
            bossDefeated = false;

            // Tier drives spawn density and enemy mix: rises each act and halfway through it.
            int tier = Act + (node.Row * 2 >= map.Rows ? 1 : 0);
            if (node.Type != NodeType.Battle)
            {
                tier++;
            }

            float healthScale = enemyHealthScaleAct1 + (enemyHealthGrowthPerAct * (Act - 1));
            SetPlayerActive(true);
            waveDirector.StartWave(node.Row + 1, map.Rows + 1, tier, healthScale);

            if (node.Type == NodeType.Elite)
            {
                // Elite nodes pay their bounty up front, so taking the risky node is worth it.
                wallet.Add(eliteBounty);
                AppendMessage($"Elite bounty: +{eliteBounty} gold.");

                // Spread the three pill bugs over three different corners: bunched up they are
                // easy to circle around, spread out they pinch the player from several sides.
                Vector2[] corners =
                {
                    new Vector2(-7.4f, 3.9f),
                    new Vector2(7.4f, 3.9f),
                    new Vector2(7.4f, -3.9f),
                    new Vector2(-7.4f, -3.9f)
                };

                int skipped = random.Next(corners.Length);
                for (int i = 0; i < corners.Length; i++)
                {
                    if (i == skipped)
                    {
                        continue;
                    }

                    waveDirector.SpawnExtra(EliteStats(), corners[i]);
                }
            }
            else if (node.Type == NodeType.Boss)
            {
                boss = waveDirector.SpawnExtra(BossStats());
                if (boss != null)
                {
                    boss.Died += HandleBossDied;
                }
                else
                {
                    bossDefeated = true;
                }
            }
        }

        private void HandleWaveEnded(int wave)
        {
            if (State == RunState.Combat)
            {
                waveTimerDone = true;
            }
        }

        private void HandleBossDied(Enemy enemy)
        {
            enemy.Died -= HandleBossDied;
            boss = null;
            bossDefeated = true;
        }

        private void CompleteCombat()
        {
            waveDirector.ClearField();
            health.Heal(health.MaximumHealth);
            SetPlayerActive(false);
            nodesCleared++;

            if (current.Type != NodeType.Boss)
            {
                OpenShop();
                return;
            }

            meta.bossesDefeated++;
            AppendMessage(UnlockMessage(meta.CheckAchievements()));
            MetaSave.Save(meta, savePath);

            if (Act >= acts)
            {
                EndRun(true);
            }
            else
            {
                OpenEvolution();
            }
        }

        private void HandlePlayerDied()
        {
            if (State != RunState.Ended)
            {
                EndRun(false);
            }
        }

        private EnemyStats EliteStats()
        {
            // The elite is a pill bug that curls up and charges the player. The frames are
            // authored in the inspector so the flow data stays free of asset references.
            EnemyStats brute = waveDirector != null ? waveDirector.FindEnemyType("brute") : null;
            Sprite[] frames = eliteWalkFrames != null && eliteWalkFrames.Length > 0
                ? eliteWalkFrames
                : brute != null ? brute.walkFrames : null;
            return new EnemyStats
            {
                id = "elite",
                maxHealth = 120f,
                moveSpeed = 2.0f,
                contactDamage = 9f,
                contactRange = 0.9f,
                attackInterval = 0.9f,
                knockbackResistance = 0.6f,
                coinReward = 12,
                bodyRadius = 0.52f,
                visualScale = 1.35f,
                tint = Color.white,
                walkFrames = frames,
                frameSeconds = 0.12f,
                walkBounce = 0.18f,
                spawnCount = 1,
                charges = true,
                telegraphFrames = eliteTelegraphFrames
            };
        }

        private EnemyStats BossStats()
        {
            // The base wand does ~5.7 damage per second, so the old 1000 health boss took
            // almost three minutes and its health bar moved less than a pixel per hit, which
            // read as "the boss takes no damage". These are the effective health values;
            // SpawnExtra multiplies by the act's enemy scale, so undo that here.
            float actScale = enemyHealthScaleAct1 + (enemyHealthGrowthPerAct * (Act - 1));
            float bossHealth = 260f + (140f * (Act - 1));

            return new EnemyStats
            {
                id = "boss",
                maxHealth = bossHealth / Mathf.Max(0.1f, actScale),
                moveSpeed = 1.5f,
                contactDamage = 14f,
                contactRange = 1.25f,
                attackInterval = 1f,
                knockbackResistance = 0.9f,
                coinReward = 60,
                bodyRadius = 0.8f,
                visualScale = 1.8f,
                tint = new Color32(140, 20, 40, 255)
            };
        }

        // ---- Event nodes ----

        private void ResolveEvent()
        {
            EventDef chosen = PickEvent();
            wallet.Add(chosen.Gold);
            if (chosen.Heal > 0f)
            {
                health.Heal(chosen.Heal);
            }

            stats.AddModifiers(chosen.Modifiers);
            stats.Apply(weapon, controller, health);
            nodesCleared++;
            AppendMessage(chosen.Text);
            OpenMap();
        }

        private EventDef PickEvent()
        {
            float total = 0f;
            foreach (EventDef e in FlowContent.Events)
            {
                total += e.Weight;
            }

            double roll = random.NextDouble() * total;
            foreach (EventDef e in FlowContent.Events)
            {
                if ((roll -= e.Weight) < 0)
                {
                    return e;
                }
            }

            return FlowContent.Events[FlowContent.Events.Length - 1];
        }

        // ---- Shop ----

        private void OpenShop()
        {
            State = RunState.Shop;
            shop.Roll(Act, meta.unlocked, random);
            PublishShop();
        }

        /// <summary>
        /// Spends gold to replace every offer. Republishes ShopOpened so C's panel rebinds its
        /// cards, then the new reroll cost. Refused (state republished) when the wallet is short.
        /// </summary>
        public void RequestShopReroll()
        {
            if (State != RunState.Shop)
            {
                return;
            }

            if (wallet.TrySpend(shop.RerollCost))
            {
                shop.Reroll(meta.unlocked, random);
                PublishShop();
            }
            else
            {
                PublishReroll();
            }
        }

        private void PublishShop()
        {
            List<ShopOfferViewData> offers = new List<ShopOfferViewData>(shop.Stock.Count);
            foreach (ShopItemDef item in shop.Stock)
            {
                offers.Add(new ShopOfferViewData(item.Id, item.Title, item.Description, ShopEconomy.PriceFor(item, Act)));
            }

            ShopOpened?.Invoke(offers);
            PublishReroll();
        }

        private void PublishReroll()
        {
            ShopRerollChanged?.Invoke(new ShopRerollViewData(shop.RerollCost, wallet.Coins >= shop.RerollCost));
        }

        public void RequestPurchase(string offerId)
        {
            if (State != RunState.Shop)
            {
                ShopPurchaseResolved?.Invoke(new ShopPurchaseResult(offerId, false, "The shop is closed."));
                return;
            }

            bool atFullHealth = health.CurrentHealth >= health.MaximumHealth;
            string error = shop.Validate(offerId, wallet.Coins, atFullHealth);
            ShopItemDef item = shop.Find(offerId);
            if (error == null && !wallet.TrySpend(ShopEconomy.PriceFor(item, Act)))
            {
                error = "Not enough gold.";
            }

            if (error != null)
            {
                ShopPurchaseResolved?.Invoke(new ShopPurchaseResult(offerId, false, error));
                return;
            }

            shop.MarkSold(offerId);
            stats.AddModifiers(item.Modifiers);
            stats.Apply(weapon, controller, health);
            if (item.Heal > 0f)
            {
                health.Heal(item.Heal);
            }

            ShopPurchaseResolved?.Invoke(new ShopPurchaseResult(offerId, true, string.Empty));
            // Gold went down, so the reroll may no longer be affordable.
            PublishReroll();
        }

        public void RequestShopSkip()
        {
            if (State != RunState.Shop)
            {
                return;
            }

            ShopClosed?.Invoke();
            OpenMap();
        }

        // ---- Evolution ----

        private void OpenEvolution()
        {
            evolutionChoices.Clear();
            List<EvolutionDef> children = FlowContent.UnlockedChildren(CurrentEvolutionId, meta.unlocked);
            while (evolutionChoices.Count < 2 && children.Count > 0)
            {
                int index = random.Next(children.Count);
                evolutionChoices.Add(children[index]);
                children.RemoveAt(index);
            }

            if (evolutionChoices.Count < 2)
            {
                Debug.LogWarning($"[RunFlow] Evolution '{CurrentEvolutionId}' has fewer than two unlocked branches; skipping the choice.", this);
                AdvanceAct();
                return;
            }

            State = RunState.Evolution;
            List<EvolutionOptionViewData> views = new List<EvolutionOptionViewData>(2);
            foreach (EvolutionDef def in evolutionChoices)
            {
                views.Add(new EvolutionOptionViewData(def.Id, def.Title, def.Description));
            }

            EvolutionOpened?.Invoke(views);
        }

        public void ChooseEvolution(string optionId)
        {
            if (State != RunState.Evolution)
            {
                return;
            }

            EvolutionDef chosen = evolutionChoices.Find(def => def.Id == optionId);
            if (chosen == null)
            {
                Debug.LogError($"[RunFlow] '{optionId}' is not one of the offered evolutions.", this);
                return;
            }

            stats.AddModifiers(chosen.Modifiers);
            stats.Apply(weapon, controller, health);
            CurrentEvolutionId = chosen.Id;
            EvolutionClosed?.Invoke();
            AppendMessage($"Evolved: {chosen.Title}.");
            AdvanceAct();
        }

        private void AdvanceAct()
        {
            Act++;
            StartAct();
        }

        // ---- End of run ----

        private void EndRun(bool won)
        {
            State = RunState.Ended;
            SetPlayerActive(false);

            if (won)
            {
                meta.runsWon++;
            }

            string unlocks = UnlockMessage(meta.CheckAchievements());
            MetaSave.Save(meta, savePath);

            string headline = won ? "You cleared every act!" : $"You fell in act {Act}.";
            LastSummary = new RunSummaryViewData(won, Act, nodesCleared, string.IsNullOrEmpty(unlocks) ? headline : headline + "\n" + unlocks);
            RunEnded?.Invoke(LastSummary);
        }

        /// <summary>
        /// Freezes or resumes the run. Refused on the main menu and after the run has ended.
        /// The weapon is switched off while paused so it cannot fire at timeScale 0.
        /// </summary>
        public bool SetPaused(bool paused)
        {
            if (paused == IsPaused)
            {
                return true;
            }

            if (paused && (State == RunState.Ended || State == RunState.Starting))
            {
                return false;
            }

            IsPaused = paused;
            if (paused)
            {
                timeScaleBeforePause = Time.timeScale;
                Time.timeScale = 0f;
                SetPlayerActive(false);
            }
            else
            {
                Time.timeScale = timeScaleBeforePause;
                SetPlayerActive(State == RunState.Combat);
            }

            return true;
        }

        /// <summary>Ends the run as a loss (restart / quit from the pause menu). Meta progress is saved.</summary>
        public void AbandonRun()
        {
            IsPaused = false;
            if (State != RunState.Ended)
            {
                EndRun(false);
            }
        }

        /// <summary>Abandons the run and starts a fresh one straight away, skipping the main menu.</summary>
        public void RestartRun()
        {
            AbandonRun();
            startRunOnNextLoad = true;
            StartNewRun();
        }

        /// <summary>Wipes meta progress (unlocks, bosses, best act) on disk and in memory.</summary>
        public void ResetMetaProgress()
        {
            meta = new MetaSaveData { runsStarted = 1 };
            MetaSave.Save(meta, savePath);
        }

        public void StartNewRun()
        {
            if (State != RunState.Ended)
            {
                return;
            }

            // A fresh scene resets every combat system and pool; meta progress is on disk.
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // ---- Helpers ----

        private void SetPlayerActive(bool active)
        {
            if (controller != null)
            {
                controller.InputEnabled = active;
            }

            // AutoWeapon disables itself when misconfigured; never re-enable it in that case.
            if (weaponUsable)
            {
                weapon.enabled = active;
            }
        }

        private void AppendMessage(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            pendingMessage = string.IsNullOrEmpty(pendingMessage) ? message : pendingMessage + "\n" + message;
        }

        private static string UnlockMessage(List<AchievementDef> earned)
        {
            if (earned == null || earned.Count == 0)
            {
                return null;
            }

            List<string> lines = new List<string>(earned.Count);
            foreach (AchievementDef a in earned)
            {
                lines.Add("Unlocked! " + a.Title);
            }

            return string.Join("\n", lines);
        }
    }
}
