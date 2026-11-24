using System;
using BagManagementBattler.Flow;
using NUnit.Framework;

namespace BagManagementBattler.Tests
{
    public sealed class RunStateTests
    {
        [Test]
        public void Win_AdvancesWaveAndBestWave()
        {
            var run = new RunState(3, 3);
            int changes = 0;
            run.Changed += () => changes++;

            run.RecordWin();

            Assert.That(run.WaveIndex, Is.EqualTo(1));
            Assert.That(run.BestWave, Is.EqualTo(1));
            Assert.That(run.Lives, Is.EqualTo(3));
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void Loss_CostsALifeAndRetriesTheSameWave()
        {
            var run = new RunState(3, 3);
            run.RecordWin();

            run.RecordLoss();

            Assert.That(run.Lives, Is.EqualTo(2));
            Assert.That(run.WaveIndex, Is.EqualTo(1));
            Assert.That(run.IsOver, Is.False);
        }

        [Test]
        public void LastLife_EndsTheRun_AndRejectsFurtherResults()
        {
            var run = new RunState(3, 2);
            run.RecordLoss();
            run.RecordLoss();

            Assert.That(run.IsLost, Is.True);
            Assert.That(run.IsOver, Is.True);
            Assert.Throws<InvalidOperationException>(run.RecordLoss);
            Assert.Throws<InvalidOperationException>(run.RecordWin);
        }

        [Test]
        public void ClearingTheLastWave_WinsTheRun()
        {
            var run = new RunState(2, 3);
            run.RecordWin();
            run.RecordWin();

            Assert.That(run.IsWon, Is.True);
            Assert.That(run.IsOver, Is.True);
            Assert.Throws<InvalidOperationException>(run.RecordWin);
        }

        [Test]
        public void NewRun_ResetsWaveAndLives_KeepsBestWave()
        {
            var run = new RunState(3, 2);
            run.RecordWin();
            run.RecordWin();
            run.RecordLoss();
            run.RecordLoss();

            run.StartNewRun();

            Assert.That(run.WaveIndex, Is.Zero);
            Assert.That(run.Lives, Is.EqualTo(2));
            Assert.That(run.BestWave, Is.EqualTo(2));
            run.RecordWin();
            Assert.That(run.BestWave, Is.EqualTo(2), "a worse run does not lower the best wave");
        }

        [Test]
        public void Constructor_RejectsInvalidRanges()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RunState(0, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RunState(3, 0));
        }
    }
}
