using System;
using UnityEngine;

namespace BagManagementBattler.Combat
{
    /// <summary>
    /// Runs one <see cref="WaveDefinition"/> through the enemy <see cref="UnitSpawner"/> and raises
    /// <see cref="WaveCleared"/> once, when every scheduled enemy has spawned and none is active.
    /// It knows nothing about the base; <c>BattleOutcome</c> combines the clear with base depletion.
    /// </summary>
    public sealed class WaveRunner : MonoBehaviour
    {
        private UnitSpawner spawner;
        private int[] spawnedPerEntry = Array.Empty<int>();
        private float elapsed;

        public event Action ScheduleCompleted;
        public event Action WaveCleared;

        public WaveDefinition CurrentWave { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsCleared { get; private set; }
        public int SpawnedCount { get; private set; }
        public bool IsScheduleComplete => CurrentWave != null && SpawnedCount >= CurrentWave.TotalEnemyCount;

        private void Update()
        {
            if (IsRunning)
            {
                Tick(Time.deltaTime);
            }
        }

        public void Initialize(UnitSpawner configuredSpawner)
        {
            if (spawner != null)
            {
                throw new InvalidOperationException("The wave runner is already initialized.");
            }

            if (configuredSpawner == null)
            {
                throw new ArgumentNullException(nameof(configuredSpawner));
            }

            if (configuredSpawner.Team != CombatTeam.Enemy)
            {
                throw new ArgumentException("The wave runner requires the enemy unit spawner.", nameof(configuredSpawner));
            }

            spawner = configuredSpawner;
        }

        public void Begin(WaveDefinition configuredWave)
        {
            if (spawner == null)
            {
                throw new InvalidOperationException("Initialize the wave runner before use.");
            }

            if (IsRunning)
            {
                throw new InvalidOperationException("A wave is already running.");
            }

            if (configuredWave == null)
            {
                throw new ArgumentNullException(nameof(configuredWave));
            }

            configuredWave.Validate();
            CurrentWave = configuredWave;
            spawnedPerEntry = new int[configuredWave.Entries.Count];
            SpawnedCount = 0;
            elapsed = 0f;
            IsCleared = false;
            IsRunning = true;
            // Entries starting at time zero spawn now, not one frame late.
            Tick(0f);
        }

        /// <summary>Stops spawning without clearing (battle lost or aborted). Active enemies stay.</summary>
        public void Stop()
        {
            IsRunning = false;
        }

        public void Tick(float deltaTime)
        {
            if (!IsRunning)
            {
                return;
            }

            elapsed += deltaTime;
            SpawnDueEnemies();
            if (IsScheduleComplete && spawner.ActiveCount == 0)
            {
                IsRunning = false;
                IsCleared = true;
                WaveCleared?.Invoke();
            }
        }

        private void SpawnDueEnemies()
        {
            bool wasComplete = IsScheduleComplete;
            for (int entryIndex = 0; entryIndex < spawnedPerEntry.Length; entryIndex++)
            {
                WaveSpawnEntry entry = CurrentWave.Entries[entryIndex];
                while (spawnedPerEntry[entryIndex] < entry.Count &&
                       elapsed >= entry.SpawnTime(spawnedPerEntry[entryIndex]))
                {
                    int index = spawnedPerEntry[entryIndex];
                    float? spawnY = entry.Count > 1
                        ? SpreadY(index, entry.Count, spawner.BattlefieldMinY, spawner.BattlefieldMaxY)
                        : null;
                    spawner.Spawn(new CombatUnitLoadout(entry.EnemyDefinition, entry.WeaponDefinition), spawnY);
                    spawnedPerEntry[entryIndex]++;
                    SpawnedCount++;
                }
            }

            if (!wasComplete && IsScheduleComplete)
            {
                ScheduleCompleted?.Invoke();
            }
        }

        /// <summary>Centre of the index-th of count equal slices of the band; null if the band is unbounded.</summary>
        public static float? SpreadY(int index, int count, float minY, float maxY)
        {
            if (float.IsInfinity(minY) || float.IsInfinity(maxY))
            {
                return null;
            }

            return Mathf.Lerp(minY, maxY, (index + 0.5f) / count);
        }
    }
}
