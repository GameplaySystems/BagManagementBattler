namespace BagManagementBattler.Flow
{
    public enum BattleResult
    {
        None,
        Won,
        Lost
    }

    /// <summary>
    /// One battle's outcome. Reports collect during a frame; <see cref="Resolve"/> runs once per frame after
    /// them and settles the result exactly once. A loss wins a same-frame tie with the wave clear.
    /// </summary>
    public sealed class BattleOutcome
    {
        private bool waveCleared;
        private bool baseDepleted;

        public BattleResult Result { get; private set; }
        public bool IsResolved => Result != BattleResult.None;

        public void ReportWaveCleared()
        {
            waveCleared = true;
        }

        public void ReportBaseDepleted()
        {
            baseDepleted = true;
        }

        /// <summary>True only on the call that settles the result; later calls and reports change nothing.</summary>
        public bool Resolve()
        {
            if (IsResolved)
            {
                return false;
            }

            Result = baseDepleted ? BattleResult.Lost
                : waveCleared ? BattleResult.Won
                : BattleResult.None;
            return IsResolved;
        }
    }
}
