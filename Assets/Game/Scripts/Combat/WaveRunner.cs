using System;
using UnityEngine;

namespace BagManagementBattler.Combat
{
    public enum BattleOutcome
    {
        None,
        Won,
        Lost
    }

    /// <summary>
    /// Runs one <see cref="WaveDefinition"/> through the enemy <see cref="UnitSpawner"/> and resolves the
    /// battle outcome exactly once: lost when the base is depleted, won when every scheduled enemy has
    /// spawned and none is active while the base lives.
    /// </summary>
    public sealed class WaveRunner : MonoBehaviour
    {
        [SerializeField] private UnitSpawner enemySpawner;
        [SerializeField] private PlayerBase playerBase;
        [SerializeField] private WaveDefinition wave;
        // M2-2 removes this when GameFlowController starts waves.
        [SerializeField] private bool beginOnStart = true;

        private UnitSpawner spawner;
        private Health baseHealth;
        private int[] spawnedPerEntry = Array.Empty<int>();
        private float elapsed;

        public event Action ScheduleCompleted;
        public event Action<BattleOutcome> BattleEnded;

        public WaveDefinition CurrentWave { get; private set; }
        public BattleOutcome Outcome { get; private set; }
        public int SpawnedCount { get; private set; }
        public bool IsRunning => CurrentWave != null && Outcome == BattleOutcome.None;
        public bool IsScheduleComplete => CurrentWave != null && SpawnedCount >= CurrentWave.TotalEnemyCount;

        private void Start()
        {
            if (spawner == null && enemySpawner != null && playerBase != null)
            {
                Initialize(enemySpawner, playerBase.Health);
            }

            if (!beginOnStart)
            {
                return;
            }

            if (spawner == null || wave == null)
            {
                Debug.LogError("Wave runner is missing its enemy spawner, player base or wave.", this);
                enabled = false;
                return;
            }

            Begin(wave);
        }

        private void Update()
        {
            if (IsRunning)
            {
                Tick(Time.deltaTime);
            }
        }

        public void Initialize(UnitSpawner configuredSpawner, Health configuredBaseHealth)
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
            baseHealth = configuredBaseHealth ?? throw new ArgumentNullException(nameof(configuredBaseHealth));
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
            Outcome = BattleOutcome.None;
            // Entries starting at time zero spawn now, not one frame late.
            Tick(0f);
        }

        public void Tick(float deltaTime)
        {
            if (!IsRunning)
            {
                return;
            }

            elapsed += deltaTime;
            // A depleted base ends the battle before anything else spawns.
            if (!baseHealth.IsDepleted)
            {
                SpawnDueEnemies();
            }

            ResolveOutcome();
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

        private void ResolveOutcome()
        {
            // Loss is checked first, so a base depleted in the same frame as the last kill is a loss.
            BattleOutcome outcome = baseHealth.IsDepleted
                ? BattleOutcome.Lost
                : IsScheduleComplete && spawner.ActiveCount == 0
                    ? BattleOutcome.Won
                    : BattleOutcome.None;
            if (outcome == BattleOutcome.None)
            {
                return;
            }

            Outcome = outcome;
            Debug.Log($"Wave '{CurrentWave.name}' {(outcome == BattleOutcome.Won ? "won" : "lost")}.", this);
            BattleEnded?.Invoke(outcome);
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
