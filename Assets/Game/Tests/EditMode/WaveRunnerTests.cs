using System;
using System.Collections.Generic;
using BagManagementBattler.Bag;
using BagManagementBattler.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BagManagementBattler.Tests
{
    public sealed class WaveRunnerTests
    {
        private static readonly Vector2Int[] OneCell = { Vector2Int.zero };
        private readonly List<Object> createdObjects = new List<Object>();
        private UnitDefinition enemy;
        private BagItemDefinition weapon;

        [SetUp]
        public void SetUp()
        {
            enemy = Track(UnitDefinition.CreateTransient(CombatTeam.Enemy, UnitArchetype.Basic, 1, 1f));
            weapon = Track(BagItemDefinition.CreateTransientWeapon("weapon", 1, 1f, 1f, 0.75f, OneCell));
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
        public void Schedule_SpawnsEachEntryAtItsTimes()
        {
            WaveRunner runner = CreateRunner(out UnitSpawner spawner, out _);
            int completedEvents = 0;
            runner.ScheduleCompleted += () => completedEvents++;

            runner.Begin(Wave(Entry(3, 1f, 0f), Entry(2, 0.5f, 4f)));
            Assert.That(spawner.ActiveCount, Is.EqualTo(1), "time-zero entry spawns on Begin");

            float[] steps = { 0.5f, 0.5f, 1f, 1.5f, 0.5f, 0.5f };
            int[] expected = { 1, 2, 3, 3, 4, 5 };
            for (int index = 0; index < steps.Length; index++)
            {
                runner.Tick(steps[index]);
                Assert.That(runner.SpawnedCount, Is.EqualTo(expected[index]), $"after step {index}");
                Assert.That(spawner.ActiveCount, Is.EqualTo(expected[index]));
            }

            Assert.That(runner.IsScheduleComplete, Is.True);
            Assert.That(completedEvents, Is.EqualTo(1));
            Assert.That(runner.Outcome, Is.EqualTo(BattleOutcome.None), "enemies are still alive");
            runner.Tick(10f);
            Assert.That(spawner.ActiveCount, Is.EqualTo(5), "nothing spawns past the schedule");
            Assert.That(completedEvents, Is.EqualTo(1));
        }

        [Test]
        public void Schedule_CatchesUpOnALongFrame()
        {
            WaveRunner runner = CreateRunner(out UnitSpawner spawner, out _);
            runner.Begin(Wave(Entry(4, 0.25f, 0f)));

            runner.Tick(1f);

            Assert.That(spawner.ActiveCount, Is.EqualTo(4));
            Assert.That(runner.IsScheduleComplete, Is.True);
        }

        [Test]
        public void Win_OnlyAfterTheLastScheduledEnemyIsGone()
        {
            WaveRunner runner = CreateRunner(out UnitSpawner spawner, out _);
            var outcomes = new List<BattleOutcome>();
            runner.BattleEnded += outcomes.Add;
            runner.Begin(Wave(Entry(3, 0f, 0f)));
            List<CombatUnit> units = new List<CombatUnit>(spawner.ActiveUnits);

            spawner.Release(units[0]);
            spawner.Release(units[1]);
            runner.Tick(1f);
            Assert.That(runner.Outcome, Is.EqualTo(BattleOutcome.None));

            spawner.Release(units[2]);
            runner.Tick(0.1f);
            Assert.That(runner.Outcome, Is.EqualTo(BattleOutcome.Won));
            Assert.That(runner.IsRunning, Is.False);
            Assert.That(outcomes, Is.EqualTo(new[] { BattleOutcome.Won }));
        }

        [Test]
        public void QuietGapBetweenEntries_DoesNotWinEarly()
        {
            WaveRunner runner = CreateRunner(out UnitSpawner spawner, out _);
            runner.Begin(Wave(Entry(1, 1f, 0f), Entry(1, 1f, 10f)));
            spawner.RecycleAll();

            runner.Tick(5f);
            Assert.That(spawner.ActiveCount, Is.Zero);
            Assert.That(runner.Outcome, Is.EqualTo(BattleOutcome.None), "the second entry has not spawned");

            runner.Tick(5f);
            Assert.That(spawner.ActiveCount, Is.EqualTo(1));
            Assert.That(runner.Outcome, Is.EqualTo(BattleOutcome.None));

            spawner.RecycleAll();
            runner.Tick(0.1f);
            Assert.That(runner.Outcome, Is.EqualTo(BattleOutcome.Won));
        }

        [Test]
        public void Loss_WhenBaseIsDepleted_AndSpawningStops()
        {
            WaveRunner runner = CreateRunner(out UnitSpawner spawner, out Health baseHealth);
            var outcomes = new List<BattleOutcome>();
            runner.BattleEnded += outcomes.Add;
            runner.Begin(Wave(Entry(5, 1f, 0f)));

            baseHealth.TakeDamage(baseHealth.Max);
            runner.Tick(3f);

            Assert.That(runner.Outcome, Is.EqualTo(BattleOutcome.Lost));
            Assert.That(spawner.ActiveCount, Is.EqualTo(1), "no enemy spawns after the base falls");
            runner.Tick(10f);
            Assert.That(spawner.ActiveCount, Is.EqualTo(1));
            Assert.That(outcomes, Is.EqualTo(new[] { BattleOutcome.Lost }));
        }

        [Test]
        public void WinAndLossInTheSameFrame_ResolveOnceAsLoss()
        {
            WaveRunner runner = CreateRunner(out UnitSpawner spawner, out Health baseHealth);
            var outcomes = new List<BattleOutcome>();
            runner.BattleEnded += outcomes.Add;
            runner.Begin(Wave(Entry(1, 0f, 0f)));

            spawner.RecycleAll();
            baseHealth.TakeDamage(baseHealth.Max);
            runner.Tick(0.1f);
            runner.Tick(0.1f);

            Assert.That(outcomes, Is.EqualTo(new[] { BattleOutcome.Lost }));
        }

        [Test]
        public void BeginAndInitialize_RejectInvalidUse()
        {
            WaveRunner runner = CreateRunner(out _, out _);
            WaveDefinition wave = Wave(Entry(2, 1f, 0f));
            runner.Begin(wave);
            Assert.Throws<InvalidOperationException>(() => runner.Begin(wave), "already running");
            Assert.Throws<InvalidOperationException>(
                () => runner.Initialize(CreateSpawner(CombatTeam.Enemy), new Health(1f)));

            WaveRunner fresh = Track(new GameObject("Fresh Runner")).AddComponent<WaveRunner>();
            Assert.Throws<InvalidOperationException>(() => fresh.Begin(wave), "not initialized");
            Assert.Throws<ArgumentException>(
                () => fresh.Initialize(CreateSpawner(CombatTeam.Friendly), new Health(1f)));
        }

        [Test]
        public void WaveDefinition_ValidatesEveryEntryRule()
        {
            UnitDefinition friendly = Track(UnitDefinition.CreateTransient(
                CombatTeam.Friendly, UnitArchetype.Basic, 1, 1f));
            BagItemDefinition soldier = Track(BagItemDefinition.CreateTransientSoldier(
                "soldier", 1, friendly, OneCell));

            AssertInvalid(new WaveSpawnEntry(null, weapon, 1, 1f, 0f));
            AssertInvalid(new WaveSpawnEntry(enemy, null, 1, 1f, 0f));
            AssertInvalid(new WaveSpawnEntry(friendly, weapon, 1, 1f, 0f));
            AssertInvalid(new WaveSpawnEntry(enemy, soldier, 1, 1f, 0f));
            AssertInvalid(new WaveSpawnEntry(enemy, weapon, 0, 1f, 0f));
            AssertInvalid(new WaveSpawnEntry(enemy, weapon, 1, -1f, 0f));
            AssertInvalid(new WaveSpawnEntry(enemy, weapon, 1, float.NaN, 0f));
            AssertInvalid(new WaveSpawnEntry(enemy, weapon, 1, 1f, -0.1f));
            AssertInvalid(new WaveSpawnEntry(enemy, weapon, 1, 1f, float.PositiveInfinity));
            AssertInvalid(null);
            Assert.Throws<InvalidOperationException>(
                () => WaveDefinition.CreateTransient(Array.Empty<WaveSpawnEntry>()));
            Assert.DoesNotThrow(() => Wave(Entry(1, 0f, 0f, isBoss: true)));
        }

        [Test]
        public void AuthoredPlaceholderWave_ValidatesWithAGapBetweenEntries()
        {
            WaveDefinition wave = AssetDatabase.LoadAssetAtPath<WaveDefinition>(
                "Assets/Game/Configs/PlaceholderWave.asset");
            Assert.That(wave, Is.Not.Null);
            Assert.DoesNotThrow(wave.Validate);
            Assert.That(wave.Entries.Count, Is.EqualTo(2));
            Assert.That(wave.TotalEnemyCount, Is.EqualTo(8));
            WaveSpawnEntry first = wave.Entries[0];
            Assert.That(
                wave.Entries[1].StartTime,
                Is.GreaterThan(first.SpawnTime(first.Count - 1)),
                "the placeholder wave shows a quiet gap between sub-waves");
        }

        private void AssertInvalid(WaveSpawnEntry entry)
        {
            Assert.Throws<InvalidOperationException>(() => WaveDefinition.CreateTransient(new[] { entry }));
        }

        private WaveSpawnEntry Entry(int count, float interval, float startTime, bool isBoss = false)
        {
            return new WaveSpawnEntry(enemy, weapon, count, interval, startTime, isBoss);
        }

        private WaveDefinition Wave(params WaveSpawnEntry[] entries)
        {
            return Track(WaveDefinition.CreateTransient(entries));
        }

        private WaveRunner CreateRunner(out UnitSpawner spawner, out Health baseHealth)
        {
            spawner = CreateSpawner(CombatTeam.Enemy);
            baseHealth = new Health(100f);
            WaveRunner runner = Track(new GameObject("Wave Runner")).AddComponent<WaveRunner>();
            runner.Initialize(spawner, baseHealth);
            return runner;
        }

        private UnitSpawner CreateSpawner(CombatTeam team)
        {
            CombatUnit prefab = Track(new GameObject("Unit Prefab")).AddComponent<CombatUnit>();
            Transform anchor = Track(new GameObject("Spawn Anchor")).transform;
            UnitSpawner spawner = Track(new GameObject("Spawner")).AddComponent<UnitSpawner>();
            spawner.Initialize(team, prefab, anchor, 0);
            return spawner;
        }

        private T Track<T>(T created) where T : Object
        {
            createdObjects.Add(created);
            return created;
        }
    }
}
