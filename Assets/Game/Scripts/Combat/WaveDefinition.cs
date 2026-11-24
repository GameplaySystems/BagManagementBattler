using System;
using System.Collections.Generic;
using BagManagementBattler.Bag;
using UnityEngine;

namespace BagManagementBattler.Combat
{
    /// <summary>One group of identical enemies: <c>count</c> spawns, <c>interval</c> apart, from <c>startTime</c>.</summary>
    [Serializable]
    public sealed class WaveSpawnEntry
    {
        [SerializeField] private UnitDefinition enemyDefinition;
        [SerializeField] private BagItemDefinition weaponDefinition;
        [SerializeField, Min(1)] private int count = 1;
        [SerializeField, Min(0f)] private float interval = 1f;
        [SerializeField, Min(0f)] private float startTime;
        [SerializeField] private bool isBoss;

        public WaveSpawnEntry(
            UnitDefinition enemyDefinition,
            BagItemDefinition weaponDefinition,
            int count,
            float interval,
            float startTime,
            bool isBoss = false)
        {
            this.enemyDefinition = enemyDefinition;
            this.weaponDefinition = weaponDefinition;
            this.count = count;
            this.interval = interval;
            this.startTime = startTime;
            this.isBoss = isBoss;
        }

        public UnitDefinition EnemyDefinition => enemyDefinition;
        public BagItemDefinition WeaponDefinition => weaponDefinition;
        public int Count => count;
        public float Interval => interval;
        public float StartTime => startTime;
        public bool IsBoss => isBoss;

        /// <summary>Wave time at which the index-th unit of this entry spawns.</summary>
        public float SpawnTime(int index) => startTime + index * interval;

        public void Validate()
        {
            if (enemyDefinition == null || weaponDefinition == null)
            {
                throw new InvalidOperationException("A wave entry needs an enemy unit and a weapon definition.");
            }

            enemyDefinition.Validate();
            if (enemyDefinition.Team != CombatTeam.Enemy)
            {
                throw new InvalidOperationException(
                    $"A wave entry must reference an enemy unit definition, not {enemyDefinition.Team}.");
            }

            weaponDefinition.Validate();
            if (weaponDefinition.Role != BagItemRole.Weapon)
            {
                throw new InvalidOperationException(
                    $"Wave entry weapon '{weaponDefinition.ItemTypeId}' must be a weapon.");
            }

            if (count < 1)
            {
                throw new InvalidOperationException("A wave entry must spawn at least one enemy.");
            }

            if (!IsFiniteNonNegative(interval) || !IsFiniteNonNegative(startTime))
            {
                throw new InvalidOperationException(
                    "A wave entry interval and start time must be finite and non-negative.");
            }
        }

        private static bool IsFiniteNonNegative(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
        }
    }

    [CreateAssetMenu(fileName = "WaveDefinition", menuName = "Bag Game/Wave Definition")]
    public sealed class WaveDefinition : ScriptableObject
    {
        [SerializeField] private List<WaveSpawnEntry> entries = new List<WaveSpawnEntry>();

        public IReadOnlyList<WaveSpawnEntry> Entries => entries;

        public int TotalEnemyCount
        {
            get
            {
                int total = 0;
                foreach (WaveSpawnEntry entry in entries)
                {
                    total += entry.Count;
                }

                return total;
            }
        }

        public void Validate()
        {
            if (entries == null || entries.Count == 0)
            {
                throw new InvalidOperationException($"Wave '{name}' needs at least one spawn entry.");
            }

            foreach (WaveSpawnEntry entry in entries)
            {
                if (entry == null)
                {
                    throw new InvalidOperationException($"Wave '{name}' has an empty spawn entry.");
                }

                entry.Validate();
            }
        }

        public static WaveDefinition CreateTransient(IEnumerable<WaveSpawnEntry> configuredEntries)
        {
            WaveDefinition wave = CreateInstance<WaveDefinition>();
            wave.hideFlags = HideFlags.HideAndDontSave;
            wave.entries = configuredEntries != null
                ? new List<WaveSpawnEntry>(configuredEntries)
                : new List<WaveSpawnEntry>();
            wave.Validate();
            return wave;
        }
    }
}
