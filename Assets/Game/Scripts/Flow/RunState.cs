using System;

namespace BagManagementBattler.Flow
{
    /// <summary>Progress through one run: current wave, lives left, and the best wave reached across runs.</summary>
    public sealed class RunState
    {
        public RunState(int waveCount, int startingLives)
        {
            if (waveCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(waveCount));
            }

            if (startingLives < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(startingLives));
            }

            WaveCount = waveCount;
            StartingLives = startingLives;
            Lives = startingLives;
        }

        public event Action Changed;

        public int WaveCount { get; }
        public int StartingLives { get; }
        /// <summary>Zero-based index of the wave to fight next; equals <see cref="WaveCount"/> once the run is won.</summary>
        public int WaveIndex { get; private set; }
        public int Lives { get; private set; }
        /// <summary>Most waves cleared in any run of this session.</summary>
        public int BestWave { get; private set; }
        public bool IsLost => Lives == 0;
        public bool IsWon => WaveIndex >= WaveCount;
        public bool IsOver => IsLost || IsWon;

        public void RecordWin()
        {
            EnsureNotOver();
            WaveIndex++;
            BestWave = Math.Max(BestWave, WaveIndex);
            Changed?.Invoke();
        }

        /// <summary>Costs a life; the same wave is retried.</summary>
        public void RecordLoss()
        {
            EnsureNotOver();
            Lives--;
            Changed?.Invoke();
        }

        public void StartNewRun()
        {
            WaveIndex = 0;
            Lives = StartingLives;
            Changed?.Invoke();
        }

        private void EnsureNotOver()
        {
            if (IsOver)
            {
                throw new InvalidOperationException("The run is over; start a new run first.");
            }
        }
    }
}
