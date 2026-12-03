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
    public sealed class ShopTests
    {
        private static readonly Vector2Int[] OneCell = { Vector2Int.zero };
        private readonly List<Object> createdObjects = new List<Object>();
        private BagItemDefinition cheap;
        private BagItemDefinition expensive;
        private BagItemDefinition lateItem;

        [SetUp]
        public void SetUp()
        {
            cheap = Priced("cheap", 3);
            expensive = Priced("expensive", 7);
            lateItem = Priced("late", 3);
        }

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
        public void Buy_DeductsThePrice_AndAppendsToTheEndOfTheContainer()
        {
            var wallet = new Wallet(10);
            var container = new ItemContainer();
            var existing = new BagItemInstance(lateItem);
            container.AddBottom(existing);
            Shop shop = OpenShop(Single(cheap), wallet, container);

            Assert.That(shop.Buy(1), Is.True);

            Assert.That(wallet.Balance, Is.EqualTo(7));
            Assert.That(container.Count, Is.EqualTo(2));
            Assert.That(container.Items[0], Is.SameAs(existing), "existing items keep their place");
            Assert.That(container.Items[1].Definition, Is.SameAs(cheap));
            Assert.That(shop.Offers[1], Is.Null, "the bought slot is empty");
            Assert.That(shop.Buy(1), Is.False, "a bought slot cannot be bought again");
            Assert.That(wallet.Balance, Is.EqualTo(7));
        }

        [Test]
        public void Buy_Unaffordable_ChangesNothing()
        {
            var wallet = new Wallet(6);
            var container = new ItemContainer();
            Shop shop = OpenShop(Single(expensive), wallet, container);
            int changes = 0;
            shop.Changed += () => changes++;

            Assert.That(shop.CanBuy(0), Is.False);
            Assert.That(shop.Buy(0), Is.False);

            Assert.That(wallet.Balance, Is.EqualTo(6));
            Assert.That(container.Count, Is.Zero);
            Assert.That(shop.Offers[0], Is.SameAs(expensive), "the offer stays");
            Assert.That(changes, Is.Zero);
        }

        [Test]
        public void Buy_And_Reroll_AreRejected_WhileClosed_OrOutOfRange()
        {
            var wallet = new Wallet(100);
            var container = new ItemContainer();
            Shop shop = OpenShop(Single(cheap), wallet, container);

            Assert.That(shop.Buy(-1), Is.False);
            Assert.That(shop.Buy(3), Is.False);
            shop.Close();
            Assert.That(shop.Buy(0), Is.False);
            Assert.That(shop.Reroll(), Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(100));
            Assert.That(container.Count, Is.Zero);
        }

        [Test]
        public void RerollCost_RisesPerReroll_RepeatsTheLastCost_AndResets()
        {
            var wallet = new Wallet(100);
            Shop shop = OpenShop(Single(cheap), wallet, new ItemContainer(), rerollCosts: new[] { 1, 2, 3, 4, 5 });

            var paid = new List<int>();
            for (int reroll = 0; reroll < 7; reroll++)
            {
                int before = wallet.Balance;
                Assert.That(shop.Reroll(), Is.True);
                paid.Add(before - wallet.Balance);
            }

            Assert.That(paid, Is.EqualTo(new[] { 1, 2, 3, 4, 5, 5, 5 }));
            shop.Open(0);
            Assert.That(shop.RerollCost, Is.EqualTo(5), "a new preparation of the same wave (retry) keeps the cost");
            shop.ResetRerollCost();
            Assert.That(shop.RerollCost, Is.EqualTo(1), "a won wave or new run resets it");
        }

        [Test]
        public void Reroll_Unaffordable_ChangesNothing_AndAffordableRefillsBoughtSlots()
        {
            var wallet = new Wallet(4);
            Shop shop = OpenShop(Single(cheap), wallet, new ItemContainer(), rerollCosts: new[] { 1, 2 });
            Assert.That(shop.Buy(0), Is.True);
            Assert.That(wallet.Balance, Is.EqualTo(1));

            Assert.That(shop.Reroll(), Is.True);
            Assert.That(shop.Offers, Has.All.SameAs(cheap), "bought slots are restocked");
            Assert.That(wallet.Balance, Is.Zero);
            Assert.That(shop.CanReroll, Is.False);
            Assert.That(shop.Reroll(), Is.False);
            Assert.That(shop.RerollCost, Is.EqualTo(2), "a rejected reroll does not raise the cost");
        }

        [Test]
        public void Offers_ComeOnlyFromTheCurrentWaveBand()
        {
            ShopDefinition definition = Track(ShopDefinition.CreateTransient(
                new[]
                {
                    new ShopBand(1, new[] { new ShopOffer(cheap, 1), new ShopOffer(expensive, 3) }),
                    new ShopBand(4, new[] { new ShopOffer(lateItem, 1) })
                },
                3,
                new[] { 0 }));
            var shop = new Shop(definition, new Wallet(0), new ItemContainer(), new Random(7));

            var seen = new HashSet<BagItemDefinition>();
            foreach (int waveIndex in new[] { 0, 1, 2 })
            {
                shop.Open(waveIndex);
                for (int reroll = 0; reroll < 20; reroll++)
                {
                    seen.UnionWith(shop.Offers);
                    shop.Reroll();
                }
            }

            Assert.That(seen, Is.EquivalentTo(new[] { cheap, expensive }), "waves 1–3 use the first band only");

            foreach (int waveIndex in new[] { 3, 9 })
            {
                shop.Open(waveIndex);
                Assert.That(shop.Offers, Has.All.SameAs(lateItem), $"wave {waveIndex + 1} uses the band from wave 4");
            }
        }

        [Test]
        public void Validate_RejectsInvalidAuthoring()
        {
            ShopOffer valid = new ShopOffer(cheap, 1);
            AssertInvalid(new ShopBand[0], 3, new[] { 1 }, "no bands");
            AssertInvalid(new[] { new ShopBand(2, new[] { valid }) }, 3, new[] { 1 }, "first band not at wave 1");
            AssertInvalid(new[] { new ShopBand(1, new[] { valid }), new ShopBand(1, new[] { valid }) }, 3, new[] { 1 }, "start waves not increasing");
            AssertInvalid(new[] { new ShopBand(1, new ShopOffer[0]) }, 3, new[] { 1 }, "empty band");
            AssertInvalid(new[] { new ShopBand(1, new[] { new ShopOffer(null, 1) }) }, 3, new[] { 1 }, "missing item");
            AssertInvalid(new[] { new ShopBand(1, new[] { new ShopOffer(cheap, 0) }) }, 3, new[] { 1 }, "zero weight");
            AssertInvalid(new[] { new ShopBand(1, new[] { valid }) }, 0, new[] { 1 }, "no offers per row");
            AssertInvalid(new[] { new ShopBand(1, new[] { valid }) }, 3, new int[0], "no reroll costs");
            AssertInvalid(new[] { new ShopBand(1, new[] { valid }) }, 3, new[] { -1 }, "negative reroll cost");
            AssertInvalid(new[] { new ShopBand(1, new[] { valid }) }, 3, new[] { 2, 1 }, "falling reroll costs");
        }

        [Test]
        public void PlaceholderShop_IsValid_AndOffersLevel2OnlyFromWave4()
        {
            ShopDefinition shop = AssetDatabase.LoadAssetAtPath<ShopDefinition>("Assets/Game/Configs/PlaceholderShop.asset");
            Assert.That(shop, Is.Not.Null);
            Assert.DoesNotThrow(shop.Validate);
            Assert.That(shop.OffersPerRow, Is.EqualTo(3));
            Assert.That(Enumerable.Range(0, 7).Select(shop.RerollCost), Is.EqualTo(new[] { 1, 2, 3, 4, 5, 5, 5 }));
            foreach (int waveIndex in Enumerable.Range(0, 10))
            {
                IReadOnlyList<ShopOffer> pool = shop.OffersForWave(waveIndex);
                Assert.That(pool.Select(offer => offer.Item.BuyPrice), Has.All.GreaterThan(0), $"wave {waveIndex + 1}");
                Assert.That(pool.Any(offer => offer.Item.Level > 1), Is.EqualTo(waveIndex >= 3), $"wave {waveIndex + 1}");
            }
        }

        private Shop OpenShop(IEnumerable<ShopBand> bands, Wallet wallet, ItemContainer container, int[] rerollCosts = null)
        {
            ShopDefinition definition = Track(ShopDefinition.CreateTransient(bands, 3, rerollCosts ?? new[] { 1 }));
            var shop = new Shop(definition, wallet, container, new Random(1));
            shop.Open(0);
            return shop;
        }

        private static ShopBand[] Single(BagItemDefinition item) => new[] { new ShopBand(1, new[] { new ShopOffer(item, 1) }) };

        private void AssertInvalid(IEnumerable<ShopBand> bands, int offersPerRow, IEnumerable<int> rerollCosts, string why)
        {
            Assert.Throws<InvalidOperationException>(
                () => Track(ShopDefinition.CreateTransient(bands, offersPerRow, rerollCosts)),
                why);
        }

        private BagItemDefinition Priced(string id, int price)
        {
            BagItemDefinition item = Track(BagItemDefinition.CreateTransientWeapon(id, 1, 1f, 1f, 0.75f, OneCell));
            var serialized = new SerializedObject(item);
            serialized.FindProperty("buyPrice").intValue = price;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return item;
        }

        private T Track<T>(T created) where T : Object
        {
            createdObjects.Add(created);
            return created;
        }
    }
}
