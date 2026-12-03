using System;

namespace BagManagementBattler.Economy
{
    /// <summary>The run's gold. The balance never goes negative: an unaffordable spend changes nothing.</summary>
    public sealed class Wallet
    {
        public Wallet(int startingBalance)
        {
            Balance = RequireNonNegative(startingBalance, nameof(startingBalance));
        }

        public event Action Changed;

        public int Balance { get; private set; }

        public bool CanAfford(int amount) => RequireNonNegative(amount, nameof(amount)) <= Balance;

        /// <summary>Deducts the amount if affordable; returns false and changes nothing otherwise.</summary>
        public bool Spend(int amount)
        {
            if (!CanAfford(amount))
            {
                return false;
            }

            Set(Balance - amount);
            return true;
        }

        public void Grant(int amount)
        {
            Set(Balance + RequireNonNegative(amount, nameof(amount)));
        }

        /// <summary>New run: back to the starting balance.</summary>
        public void Reset(int balance)
        {
            Set(RequireNonNegative(balance, nameof(balance)));
        }

        private void Set(int balance)
        {
            if (balance == Balance)
            {
                return;
            }

            Balance = balance;
            Changed?.Invoke();
        }

        private static int RequireNonNegative(int amount, string parameterName)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Gold amounts cannot be negative.");
            }

            return amount;
        }
    }
}
