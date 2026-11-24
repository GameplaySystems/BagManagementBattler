using System;
using System.Collections.Generic;
using BagManagementBattler.Bag;
using BagManagementBattler.Combat;
using BagManagementBattler.Flow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BagManagementBattler.Tests
{
    public sealed class RunDefinitionTests
    {
        private static readonly Vector2Int[] OneCell = { Vector2Int.zero };
        private readonly List<Object> createdObjects = new List<Object>();
        private WaveDefinition wave;
        private BagItemDefinition item;

        [SetUp]
        public void SetUp()
        {
            UnitDefinition enemy = Track(UnitDefinition.CreateTransient(CombatTeam.Enemy, UnitArchetype.Basic, 1, 1f));
            BagItemDefinition weapon = Track(BagItemDefinition.CreateTransientWeapon("weapon", 1, 1f, 1f, 0.75f, OneCell));
            wave = Track(WaveDefinition.CreateTransient(new[] { new WaveSpawnEntry(enemy, weapon, 1, 1f, 0f) }));
            item = weapon;
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = createdObjects.Count - 1; index >= 0; index--)
            {
                if (createdObjects[index] != null)
                {
                    Object.DestroyImmediate(createdObjects[index]);
                }
            }

            createdObjects.Clear();
        }

        [Test]
        public void Validate_RejectsMissingWavesLivesAndItems()
        {
            AssertInvalid(Array.Empty<WaveDefinition>(), 3);
            AssertInvalid(new WaveDefinition[] { null }, 3);
            AssertInvalid(new[] { wave }, 0);
            AssertInvalid(new[] { wave }, 3, bagItems: new StartingBagItem[] { null });
            AssertInvalid(new[] { wave }, 3, bagItems: new[] { new StartingBagItem(null, Vector2Int.zero) });
            AssertInvalid(new[] { wave }, 3, containerItems: new BagItemDefinition[] { null });
            Assert.DoesNotThrow(() => Track(RunDefinition.CreateTransient(new[] { wave, wave }, 1)));
        }

        [Test]
        public void ApplyStartingItems_ReplacesBagContents_AndRejectsAnUnplaceableItem()
        {
            RunDefinition run = Track(RunDefinition.CreateTransient(
                new[] { wave },
                3,
                new[] { new StartingBagItem(item, new Vector2Int(1, 1)) },
                new[] { item }));
            BagManager bag = CreateBag();
            BagItemInstance stale = new BagItemInstance(item);
            bag.Container.AddBottom(stale);

            run.ApplyStartingItems(bag);
            run.ApplyStartingItems(bag);

            Assert.That(bag.Grid.GetOccupant(new Vector2Int(1, 1)).Definition, Is.SameAs(item));
            Assert.That(bag.Container.Count, Is.EqualTo(1), "applying twice does not duplicate");
            Assert.That(bag.Container.Items[0], Is.Not.SameAs(stale));

            RunDefinition overlapping = Track(RunDefinition.CreateTransient(
                new[] { wave },
                3,
                new[] { new StartingBagItem(item, Vector2Int.zero), new StartingBagItem(item, Vector2Int.zero) }));
            Assert.Throws<InvalidOperationException>(() => overlapping.ApplyStartingItems(bag));
        }

        [Test]
        public void AuthoredPlaceholderRun_ValidatesAndFitsTheDefaultBag()
        {
            RunDefinition run = AssetDatabase.LoadAssetAtPath<RunDefinition>("Assets/Game/Configs/PlaceholderRun.asset");
            BagGridDefinition grid = AssetDatabase.LoadAssetAtPath<BagGridDefinition>(
                "Assets/Game/Configs/DefaultBagGrid.asset");
            Assert.That(run, Is.Not.Null);
            Assert.DoesNotThrow(run.Validate);
            Assert.That(run.Waves.Count, Is.EqualTo(3));
            Assert.That(run.Lives, Is.EqualTo(3));

            var bag = new BagManager(new BagGrid(grid), new ItemContainer());
            run.ApplyStartingItems(bag);

            Assert.That(bag.Grid.GetOccupant(new Vector2Int(2, 1)).Definition.Role, Is.EqualTo(BagItemRole.Soldier));
            Assert.That(bag.Container.Count, Is.EqualTo(2));
        }

        private void AssertInvalid(
            IEnumerable<WaveDefinition> waves,
            int lives,
            IEnumerable<StartingBagItem> bagItems = null,
            IEnumerable<BagItemDefinition> containerItems = null)
        {
            Assert.Throws<InvalidOperationException>(
                () => Track(RunDefinition.CreateTransient(waves, lives, bagItems, containerItems)));
        }

        private BagManager CreateBag()
        {
            var cells = new List<Vector2Int>();
            for (int x = 0; x < 3; x++)
            {
                for (int y = 0; y < 3; y++)
                {
                    cells.Add(new Vector2Int(x, y));
                }
            }

            return new BagManager(new BagGrid(Track(BagGridDefinition.CreateTransient(3, 3, cells))), new ItemContainer());
        }

        private T Track<T>(T created) where T : Object
        {
            createdObjects.Add(created);
            return created;
        }
    }
}
