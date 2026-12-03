using System;
using System.Collections.Generic;
using BagManagementBattler.Bag;
using BagManagementBattler.Combat;
using UnityEngine;

namespace BagManagementBattler.Flow
{
    [Serializable]
    public sealed class StartingBagItem
    {
        [SerializeField] private BagItemDefinition item;
        [SerializeField] private Vector2Int origin;

        public StartingBagItem(BagItemDefinition item, Vector2Int origin)
        {
            this.item = item;
            this.origin = origin;
        }

        public BagItemDefinition Item => item;
        public Vector2Int Origin => origin;
    }

    /// <summary>One run: ordered waves, lives, and the bag and container a new run starts with.</summary>
    [CreateAssetMenu(fileName = "RunDefinition", menuName = "Bag Game/Run Definition")]
    public sealed class RunDefinition : ScriptableObject
    {
        [SerializeField] private List<WaveDefinition> waves = new List<WaveDefinition>();
        [SerializeField, Min(1)] private int lives = 3;
        [SerializeField] private List<StartingBagItem> startingBagItems = new List<StartingBagItem>();
        [SerializeField] private List<BagItemDefinition> startingContainerItems = new List<BagItemDefinition>();

        [Header("Gold")]
        [SerializeField, Min(0)] private int startingGold = 10;
        [SerializeField, Tooltip("Wave reward = base + per wave × wave number (+ boss bonus)."), Min(0)]
        private int waveRewardBase = 8;
        [SerializeField, Min(0)] private int waveRewardPerWave = 1;
        [SerializeField, Min(0)] private int bossWaveBonus = 5;
        [SerializeField, Min(0)] private int lossConsolation = 4;
        [SerializeField, Tooltip("Sell value = buy price × percent / 100, rounded down."), Range(0, 100)]
        private int sellPercent = 50;

        public IReadOnlyList<WaveDefinition> Waves => waves;
        public int Lives => lives;
        public int StartingGold => startingGold;
        public int LossConsolation => lossConsolation;
        public IReadOnlyList<StartingBagItem> StartingBagItems => startingBagItems;
        public IReadOnlyList<BagItemDefinition> StartingContainerItems => startingContainerItems;

        public void Validate()
        {
            if (waves == null || waves.Count == 0)
            {
                throw new InvalidOperationException($"Run '{name}' needs at least one wave.");
            }

            foreach (WaveDefinition wave in waves)
            {
                if (wave == null)
                {
                    throw new InvalidOperationException($"Run '{name}' has an empty wave slot.");
                }

                wave.Validate();
            }

            if (lives < 1)
            {
                throw new InvalidOperationException($"Run '{name}' needs at least one life.");
            }

            foreach (StartingBagItem entry in startingBagItems)
            {
                if (entry == null || entry.Item == null)
                {
                    throw new InvalidOperationException($"Run '{name}' has an empty starting bag item.");
                }

                entry.Item.Validate();
            }

            foreach (BagItemDefinition item in startingContainerItems)
            {
                if (item == null)
                {
                    throw new InvalidOperationException($"Run '{name}' has an empty starting container item.");
                }

                item.Validate();
            }

            if (startingGold < 0 || waveRewardBase < 0 || waveRewardPerWave < 0 || bossWaveBonus < 0 || lossConsolation < 0)
            {
                throw new InvalidOperationException($"Run '{name}' has a negative gold value.");
            }

            if (sellPercent < 0 || sellPercent > 100)
            {
                throw new InvalidOperationException($"Run '{name}' sell percent must be 0–100.");
            }
        }

        /// <summary>Gold for clearing the wave at this zero-based index; boss waves pay a bonus.</summary>
        public int WaveReward(int waveIndex)
        {
            WaveDefinition wave = waves[waveIndex];
            bool isBossWave = false;
            foreach (WaveSpawnEntry entry in wave.Entries)
            {
                isBossWave |= entry.IsBoss;
            }

            return waveRewardBase + waveRewardPerWave * (waveIndex + 1) + (isBossWave ? bossWaveBonus : 0);
        }

        public int SellValue(BagItemDefinition item) => item.BuyPrice * sellPercent / 100;

        /// <summary>Empties the bag and container, then fills them with the starting items.</summary>
        public void ApplyStartingItems(BagManager bag)
        {
            if (bag == null)
            {
                throw new ArgumentNullException(nameof(bag));
            }

            bag.Clear();
            foreach (StartingBagItem entry in startingBagItems)
            {
                if (!bag.Grid.TryPlace(new BagItemInstance(entry.Item), entry.Origin, out PlacementFailureReason failure))
                {
                    throw new InvalidOperationException(
                        $"Run '{name}' cannot place starting item '{entry.Item.ItemTypeId}' at {entry.Origin}: {failure}.");
                }
            }

            foreach (BagItemDefinition item in startingContainerItems)
            {
                bag.Container.AddBottom(new BagItemInstance(item));
            }
        }

        public static RunDefinition CreateTransient(
            IEnumerable<WaveDefinition> configuredWaves,
            int configuredLives,
            IEnumerable<StartingBagItem> bagItems = null,
            IEnumerable<BagItemDefinition> containerItems = null)
        {
            RunDefinition run = CreateInstance<RunDefinition>();
            run.hideFlags = HideFlags.HideAndDontSave;
            run.waves = configuredWaves != null ? new List<WaveDefinition>(configuredWaves) : new List<WaveDefinition>();
            run.lives = configuredLives;
            run.startingBagItems = bagItems != null ? new List<StartingBagItem>(bagItems) : new List<StartingBagItem>();
            run.startingContainerItems = containerItems != null
                ? new List<BagItemDefinition>(containerItems)
                : new List<BagItemDefinition>();
            run.Validate();
            return run;
        }
    }
}
