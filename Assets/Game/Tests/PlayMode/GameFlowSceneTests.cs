using System.Collections;
using System.Collections.Generic;
using BagManagementBattler.Bag;
using BagManagementBattler.Combat;
using BagManagementBattler.Economy;
using BagManagementBattler.Flow;
using BagManagementBattler.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.EventSystems;
using UnityEngine.UI;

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
        public IEnumerator ShopRow_BuysIntoTheContainerView_GreysOutWhenPoor_AndClosesForBattle()
        {
            Shop shop = flow.Shop;
            Assert.That(shop.IsOpen, Is.True, "the shop opens with the first preparation");
            Assert.That(shop.Offers.Count, Is.EqualTo(3));
            Assert.That(shop.Offers, Is.All.Not.Null);
            int containerCount = bag.Container.Count;
            int gold = flow.Wallet.Balance;
            BagItemDefinition offer = shop.Offers[0];

            Button offerButton = GameObject.Find("Shop Offer 0").GetComponent<Button>();
            Click(offerButton.transform.Find("Item").GetChild(0).gameObject);
            yield return null;

            Assert.That(flow.Wallet.Balance, Is.EqualTo(gold - offer.BuyPrice));
            Assert.That(bag.Container.Count, Is.EqualTo(containerCount + 1));
            Assert.That(bag.Container.Items[containerCount].Definition, Is.SameAs(offer), "appended at the end");
            Assert.That(
                GameObject.Find("Item Container").GetComponentsInChildren<ContainerSlotView>().Length,
                Is.EqualTo(containerCount + 1),
                "the container view shows the purchase");
            Assert.That(offerButton.gameObject.activeSelf, Is.False, "the bought slot is hidden");

            flow.Wallet.Spend(flow.Wallet.Balance);
            Button rerollButton = GameObject.Find("Shop Reroll").GetComponent<Button>();
            Assert.That(rerollButton.interactable, Is.False, "out of money: reroll unavailable");
            Assert.That(GameObject.Find("Shop Offer 1").GetComponent<Button>().interactable, Is.False);

            flow.Wallet.Grant(100);
            Assert.That(rerollButton.interactable, Is.True);
            Click(GameObject.Find("Shop Offer 2").transform.Find("Price Tag").gameObject);
            Assert.That(shop.Offers[2], Is.Null, "clicking the price tag buys too");
            flow.RequestBattle();
            Assert.That(shop.IsOpen, Is.False, "the shop closes at battle start");
            Assert.That(rerollButton.interactable, Is.False);
            Assert.That(shop.Buy(1), Is.False);
        }

        [UnityTest]
        public IEnumerator ShopOffers_LookLikeTheirContainerItems_InFootprintProportions()
        {
            // Reroll until every item of the wave-1 pool has been offered, bought, and compared with its slot.
            var pending = new HashSet<BagItemDefinition>();
            foreach (ShopOffer pooled in flow.ShopDefinition.OffersForWave(0))
            {
                pending.Add(pooled.Item);
            }

            ShopView shopView = Object.FindFirstObjectByType<ShopView>();
            Assert.That(shopView, Is.Not.Null);
            flow.Wallet.Grant(1000);
            for (int reroll = 0; reroll < 50 && pending.Count > 0; reroll++)
            {
                int rowWidthInCells = 0;
                foreach (BagItemDefinition shown in flow.Shop.Offers)
                {
                    rowWidthInCells += ItemVisuals.FootprintSize(shown).x;
                }

                float bagCellPixels = bootstrap.CellSize / GameObject.Find("Preparation Canvas").transform.lossyScale.x;
                bool fits = rowWidthInCells * bagCellPixels + 2f * ShopView.Gap <= ShopView.RowWidth;
                Assert.That(shopView.CellPixels, fits ? Is.EqualTo(bagCellPixels).Within(1e-3f) : Is.LessThan(bagCellPixels), "bag scale whenever three offers fit");

                for (int slot = 0; slot < flow.Shop.Offers.Count; slot++)
                {
                    BagItemDefinition offer = flow.Shop.Offers[slot];
                    if (offer == null || !pending.Remove(offer))
                    {
                        continue;
                    }

                    // Last child: a replaced visual is destroyed only at the end of the frame.
                    Transform shopItem = GameObject.Find($"Shop Offer {slot}").transform.Find("Item");
                    RectTransform shopVisual = (RectTransform)shopItem.GetChild(shopItem.childCount - 1);
                    Vector2 footprint = ItemVisuals.FootprintSize(offer);
                    Assert.That(shopVisual.sizeDelta, Is.EqualTo(footprint * shopView.CellPixels), $"{offer.name} keeps its footprint proportions");
                    // Same world size as in the bag, times the row's one shared scale (1 unless three would not fit).
                    float rowScale = shopView.CellPixels / (bootstrap.CellSize / shopItem.lossyScale.x);
                    Assert.That(rowScale, Is.LessThanOrEqualTo(1f + 1e-4f));
                    var corners = new Vector3[4];
                    shopVisual.GetWorldCorners(corners);
                    Assert.That(corners[2].x - corners[0].x, Is.EqualTo(footprint.x * bootstrap.CellSize * rowScale).Within(1e-4f), $"{offer.name} at bag scale");
                    Assert.That(corners[2].y - corners[0].y, Is.EqualTo(footprint.y * bootstrap.CellSize * rowScale).Within(1e-4f));
                    string[] shopSprites = SpriteNames(shopVisual);

                    Assert.That(flow.Shop.Buy(slot), Is.True);
                    yield return null;
                    ContainerSlotView[] slots = GameObject.Find("Item Container").GetComponentsInChildren<ContainerSlotView>();
                    string[] containerSprites = SpriteNames(slots[slots.Length - 1].RectTransform);
                    Assert.That(shopSprites, Is.EqualTo(containerSprites), $"{offer.name} looks the same in the shop and container");
                    Assert.That(shopSprites.Length, Is.GreaterThan(1), $"{offer.name} shows its art, not just a background");
                }

                flow.Shop.Reroll();
            }

            Assert.That(pending, Is.Empty, "every pool item was offered");
        }

        [UnityTest]
        public IEnumerator ExpansionOffer_PreviewsItsCells_GrowsTheBag_AndANewRunShrinksItAgain()
        {
            BagExpansionShop expansions = flow.Expansions;
            IReadOnlyList<Vector2Int> piece = expansions.Offer;
            Assert.That(piece, Is.Not.Null, "an expansion is offered with the first preparation");
            Color lockedColor = CellColor(FindLockedCellOutside(piece));
            foreach (Vector2Int cell in piece)
            {
                Assert.That(bag.Grid.IsUnlocked(cell), Is.False);
                Assert.That(CellColor(cell), Is.Not.EqualTo(lockedColor), $"cell {cell} is previewed");
            }

            yield return WaitForCamera();
            flow.Wallet.Grant(100);
            int gold = flow.Wallet.Balance;
            int price = expansions.Price;
            Click(GameObject.Find("Bag Expansion Offer"));
            yield return null;

            Assert.That(flow.Wallet.Balance, Is.EqualTo(gold - price));
            foreach (Vector2Int cell in piece)
            {
                Assert.That(bag.Grid.IsUnlocked(cell), Is.True, $"cell {cell} unlocked");
                Assert.That(CellColor(cell), Is.EqualTo(CellColor(new Vector2Int(2, 3))), $"cell {cell} drawn unlocked");
            }

            Assert.That(GameObject.Find("Bag Expansion Offer"), Is.Null, "one piece per preparation");

            flow.RequestBattle();
            Assert.That(expansions.IsOpen, Is.False, "closed for battle");
            for (int life = flow.Run.Lives; life > 0; life--)
            {
                playerBase.TakeDamage(playerBase.Health.Max);
                yield return null;
                flow.Continue();
                if (flow.Phase == GamePhase.Preparation)
                {
                    Assert.That(expansions.Offer, Is.Not.Null, "a retry offers a new piece");
                    Assert.That(bag.Grid.IsUnlocked(piece[0]), Is.True, "the bag keeps its expansions within a run");
                    flow.RequestBattle();
                }
            }

            Assert.That(flow.Phase, Is.EqualTo(GamePhase.RunEnd));
            flow.Continue();
            Assert.That(bag.Grid.IsUnlocked(piece[0]), Is.False, "a new run starts with the starting bag");
            Assert.That(expansions.ExpansionsBought, Is.Zero);
        }

        private Vector2Int FindLockedCellOutside(IReadOnlyList<Vector2Int> piece)
        {
            for (int x = 0; x < bag.Grid.Width; x++)
            {
                for (int y = 0; y < bag.Grid.Height; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!bag.Grid.IsUnlocked(cell) && !System.Linq.Enumerable.Contains(piece, cell))
                    {
                        return cell;
                    }
                }
            }

            throw new AssertionException("no other locked cell");
        }

        private static Color CellColor(Vector2Int cell) =>
            GameObject.Find($"Cell {cell.x},{cell.y}").GetComponent<SpriteRenderer>().color;

        private static void Click(GameObject target)
        {
            Assert.That(target, Is.Not.Null);
            Assert.That(target.GetComponent<Graphic>().raycastTarget, Is.True, $"{target.name} takes clicks");
            ExecuteEvents.ExecuteHierarchy(target, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        }

        private static string[] SpriteNames(RectTransform root)
        {
            var names = new List<string>();
            foreach (Image image in root.GetComponentsInChildren<Image>())
            {
                names.Add(image.sprite != null ? image.sprite.name : "(none)");
            }

            return names.ToArray();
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
        public IEnumerator BattleStart_SellsTheContainer_IncludingACancelledContainerDrag()
        {
            Assert.That(flow.Wallet.Balance, Is.EqualTo(flow.RunDefinition.StartingGold));
            Assert.That(bag.Container.Count, Is.EqualTo(2));
            int expected = flow.Wallet.Balance + ContainerSellValue();
            Assert.That(bag.BeginDrag(bag.Container.Items[0]), Is.True);

            flow.RequestBattle();

            Assert.That(bag.IsDragging, Is.False);
            Assert.That(bag.Container.Count, Is.Zero, "the container ends empty");
            Assert.That(flow.Wallet.Balance, Is.EqualTo(expected));
            Assert.That(expected, Is.GreaterThan(flow.RunDefinition.StartingGold), "real items have a sell value");
            flow.RequestBattle();
            Assert.That(flow.Wallet.Balance, Is.EqualTo(expected), "a duplicate start sells nothing");
            yield return null;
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
            int firstRerollCost = flow.Shop.RerollCost;
            Assert.That(flow.Shop.Reroll(), Is.True);
            int expectedGold = flow.Wallet.Balance + ContainerSellValue() + flow.RunDefinition.WaveReward(0);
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
            Assert.That(flow.Wallet.Balance, Is.EqualTo(expectedGold), "sell-off + wave 1 reward");

            flow.Continue();
            Assert.That(flow.Phase, Is.EqualTo(GamePhase.Preparation));
            Assert.That(flow.Shop.IsOpen, Is.True);
            Assert.That(flow.Shop.RerollCost, Is.EqualTo(firstRerollCost), "a won wave resets the reroll cost");
            Assert.That(bag.IsLocked, Is.True, "bag input stays blocked during the camera move");
            yield return WaitForCamera();
            AssertCameraAt(cameraDirector.PreparationPosition, cameraDirector.PreparationSize);
            Assert.That(bag.IsLocked, Is.False);
        }

        [UnityTest]
        public IEnumerator FullWave_Lost_CostsALife_KeepsBag_AndRetriesTheSameWave()
        {
            // Weapons without the soldier produce nothing, so the wave walks to the tent and destroys it.
            BagItemInstance soldier = bag.Grid.GetOccupant(new Vector2Int(3, 3));
            Assert.That(bag.BeginDrag(soldier), Is.True);
            bag.DropToContainer();
            var weapons = new List<BagItemInstance>();
            var weaponCells = new List<Vector2Int>();
            for (int x = 0; x < bag.Grid.Width; x++)
            {
                for (int y = 0; y < bag.Grid.Height; y++)
                {
                    BagItemInstance occupant = bag.Grid.GetOccupant(new Vector2Int(x, y));
                    if (occupant != null && !weapons.Contains(occupant))
                    {
                        weapons.Add(occupant);
                        weaponCells.Add(occupant.Placement.Value);
                    }
                }
            }

            Assert.That(weapons, Is.Not.Empty);
            Assert.That(flow.Shop.Reroll(), Is.True);
            int raisedRerollCost = flow.Shop.RerollCost;
            int expectedGold = flow.Wallet.Balance + ContainerSellValue() + flow.RunDefinition.LossConsolation;
            Time.timeScale = TestTimeScale;
            flow.RequestBattle();

            yield return WaitForResult();

            Assert.That(flow.LastResult, Is.EqualTo(BattleResult.Lost));
            AssertBattleCleanedUp();
            Assert.That(flow.Run.Lives, Is.EqualTo(2));
            Assert.That(flow.Run.WaveIndex, Is.Zero);
            for (int index = 0; index < weapons.Count; index++)
            {
                Assert.That(weapons[index].Placement, Is.EqualTo(weaponCells[index]), "the bag is kept");
            }

            Assert.That(bag.Container.Count, Is.Zero, "the container was sold at battle start");
            Assert.That(flow.Wallet.Balance, Is.EqualTo(expectedGold), "sell-off + loss consolation");

            flow.Continue();
            Assert.That(flow.Phase, Is.EqualTo(GamePhase.Preparation));
            Assert.That(flow.Shop.RerollCost, Is.EqualTo(raisedRerollCost), "a retry keeps the wave's reroll cost");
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
            Assert.That(flow.Wallet.Balance, Is.EqualTo(flow.RunDefinition.StartingGold), "a new run resets gold");
        }

        private int ContainerSellValue()
        {
            int total = 0;
            foreach (BagItemInstance item in bag.Container.Items)
            {
                total += flow.RunDefinition.SellValue(item.Definition);
            }

            return total;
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
