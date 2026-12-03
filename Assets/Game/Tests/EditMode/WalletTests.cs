using System;
using BagManagementBattler.Economy;
using NUnit.Framework;

namespace BagManagementBattler.Tests
{
    public sealed class WalletTests
    {
        [Test]
        public void Spend_DeductsWhenAffordable_AndNeverGoesNegative()
        {
            var wallet = new Wallet(5);
            int changes = 0;
            wallet.Changed += () => changes++;

            Assert.That(wallet.CanAfford(5), Is.True);
            Assert.That(wallet.CanAfford(6), Is.False);
            Assert.That(wallet.Spend(6), Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(5), "a rejected spend changes nothing");
            Assert.That(changes, Is.Zero);

            Assert.That(wallet.Spend(5), Is.True);
            Assert.That(wallet.Balance, Is.Zero);
            Assert.That(changes, Is.EqualTo(1));
            Assert.That(wallet.Spend(1), Is.False);
            Assert.That(wallet.Spend(0), Is.True);
            Assert.That(changes, Is.EqualTo(1), "no change, no event");
        }

        [Test]
        public void GrantAndReset_ChangeTheBalance()
        {
            var wallet = new Wallet(0);
            int changes = 0;
            wallet.Changed += () => changes++;

            wallet.Grant(9);
            wallet.Reset(10);

            Assert.That(wallet.Balance, Is.EqualTo(10));
            Assert.That(changes, Is.EqualTo(2));
        }

        [Test]
        public void NegativeAmounts_AreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Wallet(-1));
            var wallet = new Wallet(3);
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Spend(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Grant(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.CanAfford(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Reset(-1));
            Assert.That(wallet.Balance, Is.EqualTo(3));
        }
    }
}
