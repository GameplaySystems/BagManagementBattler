using System;
using System.Collections.Generic;
using BagManagementBattler.Bag;

namespace BagManagementBattler.Economy
{
    /// <summary>
    /// The preparation shop: a row of offers from the current wave band, click-to-buy into the end of the container,
    /// and rerolls at a rising cost. Open only during Preparation. The only container change is appending a purchase.
    /// </summary>
    public sealed class Shop
    {
        private readonly ShopDefinition definition;
        private readonly Wallet wallet;
        private readonly ItemContainer container;
        private readonly Random random;
        private readonly BagItemDefinition[] offers;
        private int waveIndex;
        private int rerollsThisWave;

        public Shop(ShopDefinition definition, Wallet wallet, ItemContainer container, Random random)
        {
            this.definition = definition != null ? definition : throw new ArgumentNullException(nameof(definition));
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.container = container ?? throw new ArgumentNullException(nameof(container));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            definition.Validate();
            offers = new BagItemDefinition[definition.OffersPerRow];
        }

        public event Action Changed;

        public bool IsOpen { get; private set; }

        /// <summary>The current row; a bought slot is null until the next restock or reroll.</summary>
        public IReadOnlyList<BagItemDefinition> Offers => offers;

        public int RerollCost => definition.RerollCost(rerollsThisWave);

        /// <summary>Preparation starts: new offers from the band of the wave at this zero-based index.</summary>
        public void Open(int configuredWaveIndex)
        {
            waveIndex = configuredWaveIndex;
            IsOpen = true;
            Roll();
        }

        public void Close()
        {
            IsOpen = false;
            Changed?.Invoke();
        }

        /// <summary>A wave was won or a new run started: the next reroll costs the first price again.</summary>
        public void ResetRerollCost()
        {
            rerollsThisWave = 0;
            Changed?.Invoke();
        }

        public bool CanBuy(int slot) =>
            IsOpen && slot >= 0 && slot < offers.Length && offers[slot] != null && wallet.CanAfford(offers[slot].BuyPrice);

        /// <summary>Pays and appends the offer to the end of the container; false and unchanged otherwise.</summary>
        public bool Buy(int slot)
        {
            if (!CanBuy(slot) || !wallet.Spend(offers[slot].BuyPrice))
            {
                return false;
            }

            container.AddBottom(new BagItemInstance(offers[slot]));
            offers[slot] = null;
            Changed?.Invoke();
            return true;
        }

        public bool CanReroll => IsOpen && wallet.CanAfford(RerollCost);

        public bool Reroll()
        {
            if (!CanReroll || !wallet.Spend(RerollCost))
            {
                return false;
            }

            rerollsThisWave++;
            Roll();
            return true;
        }

        private void Roll()
        {
            IReadOnlyList<ShopOffer> pool = definition.OffersForWave(waveIndex);
            int totalWeight = 0;
            foreach (ShopOffer offer in pool)
            {
                totalWeight += offer.Weight;
            }

            for (int slot = 0; slot < offers.Length; slot++)
            {
                int pick = random.Next(totalWeight);
                foreach (ShopOffer offer in pool)
                {
                    pick -= offer.Weight;
                    if (pick < 0)
                    {
                        offers[slot] = offer.Item;
                        break;
                    }
                }
            }

            Changed?.Invoke();
        }
    }
}
