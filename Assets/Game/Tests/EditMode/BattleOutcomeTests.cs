using BagManagementBattler.Flow;
using NUnit.Framework;

namespace BagManagementBattler.Tests
{
    public sealed class BattleOutcomeTests
    {
        [Test]
        public void NothingReported_StaysUnresolved()
        {
            var outcome = new BattleOutcome();

            Assert.That(outcome.Resolve(), Is.False);
            Assert.That(outcome.Result, Is.EqualTo(BattleResult.None));
            Assert.That(outcome.IsResolved, Is.False);
        }

        [Test]
        public void WaveCleared_ResolvesAsWin()
        {
            var outcome = new BattleOutcome();
            outcome.ReportWaveCleared();

            Assert.That(outcome.Resolve(), Is.True);
            Assert.That(outcome.Result, Is.EqualTo(BattleResult.Won));
        }

        [Test]
        public void BaseDepleted_ResolvesAsLoss()
        {
            var outcome = new BattleOutcome();
            outcome.ReportBaseDepleted();

            Assert.That(outcome.Resolve(), Is.True);
            Assert.That(outcome.Result, Is.EqualTo(BattleResult.Lost));
        }

        [Test]
        public void ClearAndDepletionInTheSameFrame_LossWins_InEitherReportOrder()
        {
            var clearFirst = new BattleOutcome();
            clearFirst.ReportWaveCleared();
            clearFirst.ReportBaseDepleted();
            var depletionFirst = new BattleOutcome();
            depletionFirst.ReportBaseDepleted();
            depletionFirst.ReportWaveCleared();

            Assert.That(clearFirst.Resolve(), Is.True);
            Assert.That(depletionFirst.Resolve(), Is.True);
            Assert.That(clearFirst.Result, Is.EqualTo(BattleResult.Lost));
            Assert.That(depletionFirst.Result, Is.EqualTo(BattleResult.Lost));
        }

        [Test]
        public void ResolvesExactlyOnce_LaterReportsChangeNothing()
        {
            var outcome = new BattleOutcome();
            outcome.ReportWaveCleared();
            Assert.That(outcome.Resolve(), Is.True);

            outcome.ReportBaseDepleted();

            Assert.That(outcome.Resolve(), Is.False);
            Assert.That(outcome.Result, Is.EqualTo(BattleResult.Won));
        }
    }
}
