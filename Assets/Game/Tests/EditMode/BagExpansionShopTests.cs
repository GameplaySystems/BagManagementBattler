using System;
using System.Collections.Generic;
using System.Linq;
using BagManagementBattler.Bag;
using BagManagementBattler.Economy;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace BagManagementBattler.Tests
{
    public sealed class BagExpansionShopTests
    {
        private readonly List<Object> createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in createdObjects)
            {
                Object.DestroyImmediate(created);
            }

            createdObjects.Clear();
        }

        [Test]
        public void TryUnlock_IsAtomic_AndNeedsLockedInBoundsCellsTouchingTheUnlockedArea()
        {
            BagGrid grid = CreateGrid(5, 5, new Vector2Int(2, 2));
            Vector2Int[][] rejected =
            {
                new[] { new Vector2Int(2, 3), new Vector2Int(2, 2) },          // one cell already unlocked
                new[] { new Vector2Int(2, 3), new Vector2Int(2, 3) },          // duplicate
                new[] { new Vector2Int(4, 2), new Vector2Int(5, 2) },          // runs off the grid
                new[] { new Vector2Int(0, 0), new Vector2Int(1, 0) },          // touches nothing
                new[] { new Vector2Int(3, 3) },                                // diagonal only
                new Vector2Int[0],
            };

            foreach (Vector2Int[] cells in rejected)
            {
                Assert.That(grid.TryUnlock(cells), Is.False, string.Join(", ", cells));
                Assert.That(UnlockedCells(grid), Is.EquivalentTo(new[] { new Vector2Int(2, 2) }), "nothing changed");
            }

            // The far cell (2,4) is not adjacent itself; one touching cell is enough for the piece.
            Assert.That(grid.TryUnlock(new[] { new Vector2Int(2, 3), new Vector2Int(2, 4) }), Is.True);
            Assert.That(UnlockedCells(grid), Is.EquivalentTo(new[] { new Vector2Int(2, 2), new Vector2Int(2, 3), new Vector2Int(2, 4) }));
        }

        [Test]
        public void BagManager_RejectsUnlockWhileLockedOrDragging_AndClearLocksExpansionsAgain()
        {
            BagGrid grid = CreateGrid(3, 3, new Vector2Int(1, 1));
            var manager = new BagManager(grid, new ItemContainer());
            Vector2Int[] piece = { new Vector2Int(1, 2) };

            manager.Lock();
            Assert.That(manager.TryUnlockCells(piece), Is.False, "locked for battle");
            manager.Unlock();

            BagItemInstance item = new BagItemInstance(Track(BagItemDefinition.CreateTransient("item", new[] { Vector2Int.zero })));
            manager.Container.AddBottom(item);
            Assert.That(manager.BeginDrag(item), Is.True);
            Assert.That(manager.TryUnlockCells(piece), Is.False, "dragging");
            manager.CancelDrag();

            Assert.That(manager.TryUnlockCells(piece), Is.True);
            Assert.That(grid.IsUnlocked(new Vector2Int(1, 2)), Is.True);

            manager.Clear();
            Assert.That(UnlockedCells(grid), Is.EquivalentTo(new[] { new Vector2Int(1, 1) }), "a new run starts from the initial cells");
        }

        [Test]
        public void Offers_OnlyValidAdjacentPiecesOfTheFiveShapes()
        {
            BagGrid grid = CreateGrid(3, 3, new Vector2Int(1, 1));
            List<Vector2Int[]> pieces = BagExpansionShop.ValidPieces(grid);

            foreach (Vector2Int[] piece in pieces)
            {
                Assert.That(grid.CanUnlock(piece), Is.True, string.Join(", ", piece));
            }

            // Around a single centre cell in 3×3: 4 singles; 8 dominoes (each side cell pairs with its 2 corners);
            // 4 triominoes (the full edge rows and columns).
            Assert.That(pieces.Count(p => p.Length == 1), Is.EqualTo(4));
            Assert.That(pieces.Count(p => p.Length == 2), Is.EqualTo(8));
            Assert.That(pieces.Count(p => p.Length == 3), Is.EqualTo(4));

            var expansions = new BagExpansionShop(Shop(), new BagManager(grid, new ItemContainer()), new Wallet(0), new Random(3));
            for (int open = 0; open < 50; open++)
            {
                expansions.Open();
                Assert.That(pieces.Any(p => p.SequenceEqual(expansions.Offer)), Is.True, "the offer is one of the valid pieces");
            }
        }

        [Test]
        public void Buy_UnlocksAtomically_PaysPerCell_AndPricesRisePerPurchase()
        {
            BagGrid grid = CreateGrid(5, 5, new Vector2Int(2, 2));
            var wallet = new Wallet(1000);
            var expansions = new BagExpansionShop(Shop(), new BagManager(grid, new ItemContainer()), wallet, new Random(5));
            var perCellPrices = new List<int>();

            for (int purchase = 0; purchase < 4; purchase++)
            {
                expansions.Open();
                IReadOnlyList<Vector2Int> piece = expansions.Offer;
                int price = expansions.Price;
                perCellPrices.Add(price / piece.Count);
                Assert.That(price % piece.Count, Is.Zero);
                int balance = wallet.Balance;

                Assert.That(expansions.Buy(), Is.True);

                Assert.That(piece.All(grid.IsUnlocked), Is.True, "every cell of the piece is unlocked");
                Assert.That(wallet.Balance, Is.EqualTo(balance - price));
                Assert.That(expansions.Offer, Is.Null, "one piece per preparation");
                Assert.That(expansions.Buy(), Is.False);
            }

            Assert.That(perCellPrices, Is.EqualTo(new[] { 4, 6, 8, 10 }));
            expansions.ResetPrices();
            expansions.Open();
            Assert.That(expansions.Price, Is.EqualTo(4 * expansions.Offer.Count), "a new run starts at the first price");
        }

        [Test]
        public void Buy_IsRejectedAndChangesNothing_WhenPoorClosedOrTheBagIsLocked()
        {
            BagGrid grid = CreateGrid(3, 3, new Vector2Int(1, 1));
            var wallet = new Wallet(3);
            var manager = new BagManager(grid, new ItemContainer());
            var expansions = new BagExpansionShop(Shop(), manager, wallet, new Random(1));

            expansions.Open();
            Assert.That(expansions.CanBuy, Is.False, "4g needed at least");
            Assert.That(expansions.Buy(), Is.False);

            wallet.Grant(100);
            manager.Lock();
            Assert.That(expansions.Buy(), Is.False, "bag locked");
            manager.Unlock();
            expansions.Close();
            Assert.That(expansions.Buy(), Is.False, "closed");

            Assert.That(wallet.Balance, Is.EqualTo(103));
            Assert.That(UnlockedCells(grid), Is.EquivalentTo(new[] { new Vector2Int(1, 1) }));
            Assert.That(expansions.ExpansionsBought, Is.Zero);
        }

        [Test]
        public void NoOffer_WhenTheGridIsFullyUnlocked()
        {
            BagGrid grid = CreateGrid(2, 2, new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1));
            var expansions = new BagExpansionShop(Shop(), new BagManager(grid, new ItemContainer()), new Wallet(100), new Random(1));

            expansions.Open();

            Assert.That(expansions.Offer, Is.Null);
            Assert.That(expansions.Price, Is.Zero);
            Assert.That(expansions.Buy(), Is.False);
        }

        [Test]
        public void RealGrid_CanBeExpandedToFull_ThenOffersNothing()
        {
            BagGridDefinition definition = AssetDatabase.LoadAssetAtPath<BagGridDefinition>("Assets/Game/Configs/DefaultBagGrid.asset");
            ShopDefinition shop = AssetDatabase.LoadAssetAtPath<ShopDefinition>("Assets/Game/Configs/PlaceholderShop.asset");
            var grid = new BagGrid(definition);
            var expansions = new BagExpansionShop(shop, new BagManager(grid, new ItemContainer()), new Wallet(100000), new Random(7));

            Assert.That(shop.ExpansionPrice(1, 0), Is.EqualTo(4));
            Assert.That(shop.ExpansionPrice(3, 1), Is.EqualTo(18));
            for (int preparation = 0; preparation < grid.Width * grid.Height; preparation++)
            {
                expansions.Open();
                if (expansions.Offer == null)
                {
                    break;
                }

                Assert.That(expansions.Buy(), Is.True);
            }

            Assert.That(UnlockedCells(grid).Count, Is.EqualTo(grid.Width * grid.Height), "every cell reachable");
            Assert.That(expansions.Offer, Is.Null);
        }

        [Test]
        public void Validate_RejectsInvalidExpansionPrices()
        {
            var bands = new[] { new ShopBand(1, new[] { new ShopOffer(Item(), 1) }) };
            Assert.Throws<InvalidOperationException>(() => Track(ShopDefinition.CreateTransient(bands, 3, new[] { 1 }, 0, 2)), "zero price");
            Assert.Throws<InvalidOperationException>(() => Track(ShopDefinition.CreateTransient(bands, 3, new[] { 1 }, 4, -1)), "falling price");
        }

        private ShopDefinition Shop() =>
            Track(ShopDefinition.CreateTransient(new[] { new ShopBand(1, new[] { new ShopOffer(Item(), 1) }) }, 3, new[] { 1 }));

        private BagItemDefinition Item() =>
            Track(BagItemDefinition.CreateTransientWeapon("weapon", 1, 1f, 1f, 0.75f, new[] { Vector2Int.zero }));

        private BagGrid CreateGrid(int width, int height, params Vector2Int[] unlocked) =>
            new BagGrid(Track(BagGridDefinition.CreateTransient(width, height, unlocked)));

        private static List<Vector2Int> UnlockedCells(BagGrid grid)
        {
            var cells = new List<Vector2Int>();
            for (int x = 0; x < grid.Width; x++)
            {
                for (int y = 0; y < grid.Height; y++)
                {
                    if (grid.IsUnlocked(new Vector2Int(x, y)))
                    {
                        cells.Add(new Vector2Int(x, y));
                    }
                }
            }

            return cells;
        }

        private T Track<T>(T created) where T : Object
        {
            createdObjects.Add(created);
            return created;
        }
    }
}
