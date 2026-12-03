using System;
using BagManagementBattler.Bag;
using BagManagementBattler.Combat;
using BagManagementBattler.Economy;
using UnityEngine;

namespace BagManagementBattler.Flow
{
    public enum GamePhase
    {
        Preparation,
        Battle,
        Result,
        RunEnd
    }

    /// <summary>
    /// Phase machine for the run loop: Preparation → Battle → Result → Preparation or RunEnd. The only class that
    /// calls across controllers in order (battle start and end). Each phase is its own state object.
    /// </summary>
    public sealed class GameFlowController : MonoBehaviour
    {
        private BagManager bag;
        private BagProductionController production;
        private WaveRunner waveRunner;
        private UnitSpawner friendlySpawner;
        private UnitSpawner enemySpawner;
        private PlayerBase playerBase;
        private RunDefinition runDefinition;
        private ShopDefinition shopDefinition;
        private CameraDirector cameraDirector;

        private IGamePhase current;
        private IGamePhase preparation;
        private IGamePhase battle;
        private IGamePhase result;
        private IGamePhase runEnd;

        public event Action PhaseChanged;

        public RunState Run { get; private set; }
        public Wallet Wallet { get; private set; }
        public Shop Shop { get; private set; }
        public BagExpansionShop Expansions { get; private set; }
        public RunDefinition RunDefinition => runDefinition;
        public ShopDefinition ShopDefinition => shopDefinition;
        public GamePhase Phase => current.Id;
        public BattleResult LastResult { get; private set; }
        public bool IsInitialized => current != null;

        public void Initialize(
            BagManager configuredBag,
            BagProductionController configuredProduction,
            WaveRunner configuredWaveRunner,
            UnitSpawner configuredFriendlySpawner,
            UnitSpawner configuredEnemySpawner,
            PlayerBase configuredPlayerBase,
            RunDefinition configuredRun,
            ShopDefinition configuredShop,
            CameraDirector configuredCamera)
        {
            if (IsInitialized)
            {
                throw new InvalidOperationException("The game flow is already initialized.");
            }

            bag = configuredBag ?? throw new ArgumentNullException(nameof(configuredBag));
            production = configuredProduction != null ? configuredProduction : throw new ArgumentNullException(nameof(configuredProduction));
            waveRunner = configuredWaveRunner != null ? configuredWaveRunner : throw new ArgumentNullException(nameof(configuredWaveRunner));
            friendlySpawner = configuredFriendlySpawner != null ? configuredFriendlySpawner : throw new ArgumentNullException(nameof(configuredFriendlySpawner));
            enemySpawner = configuredEnemySpawner != null ? configuredEnemySpawner : throw new ArgumentNullException(nameof(configuredEnemySpawner));
            playerBase = configuredPlayerBase != null ? configuredPlayerBase : throw new ArgumentNullException(nameof(configuredPlayerBase));
            runDefinition = configuredRun != null ? configuredRun : throw new ArgumentNullException(nameof(configuredRun));
            shopDefinition = configuredShop != null ? configuredShop : throw new ArgumentNullException(nameof(configuredShop));
            cameraDirector = configuredCamera != null ? configuredCamera : throw new ArgumentNullException(nameof(configuredCamera));
            runDefinition.Validate();

            Run = new RunState(runDefinition.Waves.Count, runDefinition.Lives);
            Wallet = new Wallet(runDefinition.StartingGold);
            Shop = new Shop(shopDefinition, Wallet, bag.Container, new System.Random());
            Expansions = new BagExpansionShop(shopDefinition, bag, Wallet, new System.Random());
            preparation = new PreparationPhase(this);
            battle = new BattlePhase(this);
            result = new ResultPhase();
            runEnd = new RunEndPhase();
            runDefinition.ApplyStartingItems(bag);
            ChangePhase(preparation);
        }

        // LateUpdate: every report of this frame (wave clear, base damage) is in before the outcome resolves.
        private void LateUpdate()
        {
            current?.Tick();
        }

        /// <summary>Starts the battle from Preparation; ignored in any other phase (duplicate starts).</summary>
        public void RequestBattle()
        {
            if (current == preparation)
            {
                ChangePhase(battle);
            }
        }

        /// <summary>Leaves Result (to Preparation, or RunEnd when the run is over) or RunEnd (new run).</summary>
        public void Continue()
        {
            if (current == result)
            {
                ChangePhase(Run.IsOver ? runEnd : preparation);
            }
            else if (current == runEnd)
            {
                Run.StartNewRun();
                Wallet.Reset(runDefinition.StartingGold);
                Shop.ResetRerollCost();
                Expansions.ResetPrices();
                runDefinition.ApplyStartingItems(bag);
                ChangePhase(preparation);
            }
        }

        private void ChangePhase(IGamePhase next)
        {
            current?.Exit();
            current = next;
            current.Enter();
            PhaseChanged?.Invoke();
        }

        private interface IGamePhase
        {
            GamePhase Id { get; }
            void Enter();
            void Tick();
            void Exit();
        }

        private sealed class PreparationPhase : IGamePhase
        {
            private readonly GameFlowController flow;

            public PreparationPhase(GameFlowController flow)
            {
                this.flow = flow;
            }

            public GamePhase Id => GamePhase.Preparation;

            public void Enter()
            {
                // New offers every preparation, including the retry after a loss.
                flow.Shop.Open(flow.Run.WaveIndex);
                flow.Expansions.Open();
                // The bag stays locked (from the battle) until the camera has arrived.
                flow.cameraDirector.MoveToPreparation(() =>
                {
                    if (flow.current == this)
                    {
                        flow.bag.Unlock();
                    }
                });
            }

            public void Tick() { }
            public void Exit() { }
        }

        private sealed class BattlePhase : IGamePhase
        {
            private readonly GameFlowController flow;
            private BattleOutcome outcome;

            public BattlePhase(GameFlowController flow)
            {
                this.flow = flow;
            }

            public GamePhase Id => GamePhase.Battle;

            public void Enter()
            {
                // Lock first: a cancelled container drag goes back to the container and is sold with it.
                flow.bag.Lock();
                flow.Shop.Close();
                flow.Expansions.Close();
                foreach (BagItemInstance item in flow.bag.Container.RemoveAll())
                {
                    flow.Wallet.Grant(flow.runDefinition.SellValue(item.Definition));
                }

                outcome = new BattleOutcome();
                flow.waveRunner.WaveCleared += outcome.ReportWaveCleared;
                flow.playerBase.Depleted += outcome.ReportBaseDepleted;
                flow.cameraDirector.MoveToBattle(BeginFighting);
            }

            // Production timers and the wave schedule start at zero once the camera has arrived.
            private void BeginFighting()
            {
                if (flow.current != this)
                {
                    return;
                }

                flow.production.BeginProduction();
                flow.waveRunner.Begin(flow.runDefinition.Waves[flow.Run.WaveIndex]);
            }

            public void Tick()
            {
                if (outcome.Resolve())
                {
                    flow.LastResult = outcome.Result;
                    flow.ChangePhase(flow.result);
                }
            }

            public void Exit()
            {
                flow.waveRunner.WaveCleared -= outcome.ReportWaveCleared;
                flow.playerBase.Depleted -= outcome.ReportBaseDepleted;
                flow.production.EndProduction();
                flow.waveRunner.Stop();
                flow.friendlySpawner.RecycleAll();
                flow.enemySpawner.RecycleAll();
                // Restored after a loss too, or the retry would start with a depleted base.
                flow.playerBase.Health.Restore();
                if (outcome.Result == BattleResult.Won)
                {
                    flow.Wallet.Grant(flow.runDefinition.WaveReward(flow.Run.WaveIndex));
                    flow.Run.RecordWin();
                    flow.Shop.ResetRerollCost();
                }
                else
                {
                    flow.Wallet.Grant(flow.runDefinition.LossConsolation);
                    flow.Run.RecordLoss();
                }
            }
        }

        private sealed class ResultPhase : IGamePhase
        {
            public GamePhase Id => GamePhase.Result;
            public void Enter() { }
            public void Tick() { }
            public void Exit() { }
        }

        private sealed class RunEndPhase : IGamePhase
        {
            public GamePhase Id => GamePhase.RunEnd;
            public void Enter() { }
            public void Tick() { }
            public void Exit() { }
        }
    }
}
