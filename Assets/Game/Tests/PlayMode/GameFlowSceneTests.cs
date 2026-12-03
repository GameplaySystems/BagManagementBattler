using System.Collections;
using System.Collections.Generic;
using BagManagementBattler.Bag;
using BagManagementBattler.Combat;
using BagManagementBattler.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BagManagementBattler.Tests
{
    /// <summary>GameScene through <see cref="GameFlowController"/>, including full scripted waves won and lost.</summary>
    public sealed class GameFlowSceneTests
    {
        private const float TestTimeScale = 4f;
        // Scaled seconds; the placeholder wave's schedule alone runs ~19.5 s.
        private const float BattleTimeout = 150f;

        private GameSceneBootstrap bootstrap;
        private GameFlowController flow;
        private BagManager bag;
        private UnitSpawner friendlySpawner;
        private UnitSpawner enemySpawner;
        private PlayerBase playerBase;
        private BagProductionController production;
        private WaveRunner waveRunner;
        private CameraDirector cameraDirector;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync("GameScene", LoadSceneMode.Single);
            yield return null;
            bootstrap = Object.FindFirstObjectByType<GameSceneBootstrap>();
            Assert.That(bootstrap, Is.Not.Null);
            flow = bootstrap.Flow;
            bag = bootstrap.Manager;
            GameObject friendlyObject = GameObject.Find("Friendly Soldier Spawner");
            friendlySpawner = friendlyObject.GetComponent<UnitSpawner>();
            production = friendlyObject.GetComponent<BagProductionController>();
            GameObject enemyObject = GameObject.Find("Enemy Wave");
            enemySpawner = enemyObject.GetComponent<UnitSpawner>();
            waveRunner = enemyObject.GetComponent<WaveRunner>();
            playerBase = GameObject.Find("Friendly blue base tent sprite-1").GetComponent<PlayerBase>();
            cameraDirector = Camera.main.GetComponent<CameraDirector>();
            Assert.That(cameraDirector, Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            Scene loadedScene = SceneManager.GetActiveScene();
            Scene cleanupScene = SceneManager.CreateScene("GameFlow Test Cleanup");
            SceneManager.SetActiveScene(cleanupScene);
            if (loadedScene.IsValid() && loadedScene.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(loadedScene);
            }
        }

        [UnityTest]
        public IEnumerator Scene_StartsInPreparation_WithNothingRunning()
        {
            Assert.That(flow.Phase, Is.EqualTo(GamePhase.Preparation));
            Assert.That(bag.IsLocked, Is.False);
            Assert.That(production.IsProducing, Is.False);
            Assert.That(waveRunner.IsRunning, Is.False);
            Assert.That(flow.Run.WaveIndex, Is.Zero);
            Assert.That(flow.Run.Lives, Is.EqualTo(3));
            Assert.That(bag.Container.Count, Is.EqualTo(2), "starting items come from the run definition");
            Assert.That(cameraDirector.IsMoving, Is.False, "the scene starts snapped to the preparation view");
            AssertCameraAt(cameraDirector.PreparationPosition, cameraDirector.PreparationSize);
            yield return null;
            Assert.That(enemySpawner.ActiveCount, Is.Zero);
            Assert.That(friendlySpawner.ActiveCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator BattleStart_LocksBag_RestoresADragInProgress_AndIgnoresDuplicates()
        {
            BagItemInstance dragged = bag.Grid.GetOccupant(new Vector2Int(3, 3));
            Vector2Int origin = dragged.Placement.Value;
            Assert.That(bag.BeginDrag(dragged), Is.True);
            // What BagDragController does when a drag begins.
            Object.FindFirstObjectByType<ItemContainerView>().ShowGhost(dragged, Vector2.zero);
            GameObject ghost = GameObject.Find("Drag Ghost");
            Assert.That(ghost.activeInHierarchy, Is.True);

            flow.RequestBattle();
            flow.RequestBattle();

            Assert.That(flow.Phase, Is.EqualTo(GamePhase.Battle));
            Assert.That(bag.IsLocked, Is.True);
            Assert.That(bag.IsDragging, Is.False);
            Assert.That(dragged.Placement, Is.EqualTo(origin));
            Assert.That(bag.BeginDrag(dragged), Is.False, "no drags during battle");
            Assert.That(ghost.activeInHierarchy, Is.False, "the cancelled drag's ghost is hidden");

            // Production and the wave wait for the camera move.
            Assert.That(cameraDirector.IsMoving, Is.True);
            yield return null;
            Assert.That(production.IsProducing, Is.False);
            Assert.That(waveRunner.IsRunning, Is.False);

            yield return WaitForCamera();
            AssertCameraAt(cameraDirector.BattlePosition, cameraDirector.BattleSize);
            Assert.That(production.IsProducing, Is.True);
            Assert.That(waveRunner.IsRunning, Is.True);
            int spawnedAfterStart = waveRunner.SpawnedCount;
            flow.RequestBattle();
            Assert.That(waveRunner.SpawnedCount, Is.EqualTo(spawnedAfterStart), "a duplicate start restarts nothing");
            Assert.That(cameraDirector.IsMoving, Is.False, "a duplicate start moves nothing");
        }

        [UnityTest]
        public IEnumerator BattleEndingBeforeTheCameraArrives_StartsNothingLate()
        {
            flow.RequestBattle();
            playerBase.TakeDamage(playerBase.Health.Max);
            yield return null;
            Assert.That(flow.Phase, Is.EqualTo(GamePhase.Result));

            yield return WaitForCamera();

            Assert.That(production.IsProducing, Is.False);
            Assert.That(waveRunner.IsRunning, Is.False);
            Assert.That(enemySpawner.ActiveCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator BattleRequestedDuringThePreparationMove_KeepsTheBagLocked()
        {
            flow.RequestBattle();
            playerBase.TakeDamage(playerBase.Health.Max);
            yield return null;
            yield return WaitForCamera();
            flow.Continue();
            Assert.That(cameraDirector.IsMoving, Is.True);
            Assert.That(bag.IsLocked, Is.True, "no bag input while the camera moves down");

            flow.RequestBattle();
            yield return WaitForCamera();

            Assert.That(flow.Phase, Is.EqualTo(GamePhase.Battle));
            Assert.That(bag.IsLocked, Is.True, "the replaced preparation move never unlocks the bag");
            AssertCameraAt(cameraDirector.BattlePosition, cameraDirector.BattleSize);
            Assert.That(waveRunner.IsRunning, Is.True);
        }

        [UnityTest]
        public IEnumerator FullWave_Won_AdvancesAndCleansUp()
        {
            // Scripted win: the whole schedule runs and every enemy dies through its normal death path, but
            // the test does the killing so the result does not depend on content balance.
            Time.timeScale = TestTimeScale;
            flow.RequestBattle();

            float deadline = Time.time + BattleTimeout;
            while (flow.Phase == GamePhase.Battle && Time.time < deadline)
            {
                foreach (CombatUnit enemy in new List<CombatUnit>(enemySpawner.ActiveUnits))
                {
                    if (enemy.Health.Current > 0f)
                    {
                        enemy.TakeDamage(enemy.Health.Current);
                    }
                }

                yield return null;
            }

            yield return WaitForResult();

            Assert.That(flow.LastResult, Is.EqualTo(BattleResult.Won));
            Assert.That(waveRunner.SpawnedCount, Is.EqualTo(waveRunner.CurrentWave.TotalEnemyCount));
            AssertBattleCleanedUp();
            Assert.That(flow.Run.WaveIndex, Is.EqualTo(1));
            Assert.That(flow.Run.BestWave, Is.EqualTo(1));
            Assert.That(flow.Run.Lives, Is.EqualTo(3));

            flow.Continue();
            Assert.That(flow.Phase, Is.EqualTo(GamePhase.Preparation));
            Assert.That(bag.IsLocked, Is.True, "bag input stays blocked during the camera move");
            yield return WaitForCamera();
            AssertCameraAt(cameraDirector.PreparationPosition, cameraDirector.PreparationSize);
            Assert.That(bag.IsLocked, Is.False);
        }

        [UnityTest]
        public IEnumerator FullWave_Lost_CostsALife_KeepsBag_AndRetriesTheSameWave()
        {
            // An empty bag produces nothing, so the wave walks to the tent and destroys it.
            var looseItems = new List<BagItemInstance>();
            for (int x = 0; x < bag.Grid.Width; x++)
            {
                for (int y = 0; y < bag.Grid.Height; y++)
                {
                    BagItemInstance occupant = bag.Grid.GetOccupant(new Vector2Int(x, y));
                    if (occupant != null && bag.BeginDrag(occupant))
                    {
                        bag.DropToContainer();
                        looseItems.Add(occupant);
                    }
                }
            }

            int containerCount = bag.Container.Count;
            Time.timeScale = TestTimeScale;
            flow.RequestBattle();

            yield return WaitForResult();

            Assert.That(flow.LastResult, Is.EqualTo(BattleResult.Lost));
            AssertBattleCleanedUp();
            Assert.That(flow.Run.Lives, Is.EqualTo(2));
            Assert.That(flow.Run.WaveIndex, Is.Zero);
            Assert.That(bag.Container.Count, Is.EqualTo(containerCount), "the bag and container are kept");
            Assert.That(bag.Container.Items, Is.SupersetOf(looseItems));

            flow.Continue();
            Assert.That(flow.Phase, Is.EqualTo(GamePhase.Preparation));
            flow.RequestBattle();
            yield return WaitForCamera();
            Assert.That(waveRunner.IsRunning, Is.True, "the same wave is retried");
        }

        [UnityTest]
        public IEnumerator LosingEveryLife_EndsTheRun_AndANewRunRestartsWithTheStartingBag()
        {
            BagItemInstance starter = bag.Grid.GetOccupant(new Vector2Int(3, 3));
            Assert.That(bag.BeginDrag(starter), Is.True);
            bag.DropToContainer();

            for (int life = 3; life > 0; life--)
            {
                Assert.That(flow.Phase, Is.EqualTo(GamePhase.Preparation));
                flow.RequestBattle();
                playerBase.TakeDamage(playerBase.Health.Max);
                yield return null;
                Assert.That(flow.Phase, Is.EqualTo(GamePhase.Result));
                Assert.That(flow.LastResult, Is.EqualTo(BattleResult.Lost));
                AssertBattleCleanedUp();
                flow.Continue();
            }

            Assert.That(flow.Phase, Is.EqualTo(GamePhase.RunEnd));
            Assert.That(flow.Run.IsLost, Is.True);
            flow.RequestBattle();
            Assert.That(flow.Phase, Is.EqualTo(GamePhase.RunEnd), "no battle from RunEnd");

            flow.Continue();

            Assert.That(flow.Phase, Is.EqualTo(GamePhase.Preparation));
            Assert.That(flow.Run.Lives, Is.EqualTo(3));
            Assert.That(flow.Run.WaveIndex, Is.Zero);
            Assert.That(bag.Grid.GetOccupant(new Vector2Int(3, 3)).Definition.Role, Is.EqualTo(BagItemRole.Soldier));
            Assert.That(bag.Container.Count, Is.EqualTo(2), "the starting container, not the old one");
        }

        private IEnumerator WaitForResult()
        {
            float deadline = Time.time + BattleTimeout;
            while (flow.Phase == GamePhase.Battle && Time.time < deadline)
            {
                yield return null;
            }

            Assert.That(flow.Phase, Is.EqualTo(GamePhase.Result), "the battle did not end in time");
        }

        private IEnumerator WaitForCamera()
        {
            float deadline = Time.time + 5f;
            while (cameraDirector.IsMoving && Time.time < deadline)
            {
                yield return null;
            }

            Assert.That(cameraDirector.IsMoving, Is.False, "the camera move did not finish in time");
        }

        private static void AssertCameraAt(Vector2 position, float size)
        {
            Camera camera = Camera.main;
            Assert.That(camera.transform.position.x, Is.EqualTo(position.x).Within(0.001f));
            Assert.That(camera.transform.position.y, Is.EqualTo(position.y).Within(0.001f));
            Assert.That(camera.orthographicSize, Is.EqualTo(size).Within(0.001f));
        }

        private void AssertBattleCleanedUp()
        {
            Assert.That(friendlySpawner.ActiveCount, Is.Zero);
            Assert.That(enemySpawner.ActiveCount, Is.Zero);
            Assert.That(production.IsProducing, Is.False);
            Assert.That(waveRunner.IsRunning, Is.False);
            Assert.That(playerBase.Health.Current, Is.EqualTo(playerBase.Health.Max), "base restored");
            Assert.That(bag.IsLocked, Is.True, "the bag stays locked until Preparation");
        }
    }
}
