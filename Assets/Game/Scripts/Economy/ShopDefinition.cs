using System;
using System.Collections.Generic;
using BagManagementBattler.Bag;
using UnityEngine;

namespace BagManagementBattler.Economy
{
    [Serializable]
    public sealed class ShopOffer
    {
        [SerializeField] private BagItemDefinition item;
        [SerializeField, Min(1)] private int weight = 1;

        public ShopOffer(BagItemDefinition item, int weight)
        {
            this.item = item;
            this.weight = weight;
        }

        public BagItemDefinition Item => item;
        public int Weight => weight;
    }

    /// <summary>The offer pool used from <see cref="FromWave"/> (1-based) until the next band starts.</summary>
    [Serializable]
    public sealed class ShopBand
    {
        [SerializeField, Min(1)] private int fromWave = 1;
        [SerializeField] private List<ShopOffer> offers = new List<ShopOffer>();

        public ShopBand(int fromWave, IEnumerable<ShopOffer> offers)
        {
            this.fromWave = fromWave;
            this.offers = new List<ShopOffer>(offers);
        }

        public int FromWave => fromWave;
        public IReadOnlyList<ShopOffer> Offers => offers;
    }

    /// <summary>
    /// What the shop can offer per wave band (weighted), how many offers a row holds, and the reroll costs per wave.
    /// Buy price is on <see cref="BagItemDefinition"/>, sell percent on the run definition.
    /// </summary>
    [CreateAssetMenu(fileName = "ShopDefinition", menuName = "Bag Game/Shop Definition")]
    public sealed class ShopDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("Ordered by FromWave; the first band starts at wave 1.")]
        private List<ShopBand> bands = new List<ShopBand>();
        [SerializeField, Min(1)] private int offersPerRow = 3;
        [SerializeField, Tooltip("Cost of the 1st, 2nd, … reroll in a wave; the last cost repeats.")]
        private List<int> rerollCosts = new List<int> { 1, 2, 3, 4, 5 };
        [SerializeField, Min(1), Tooltip("Price per cell of the first bag expansion in a run.")]
        private int expansionCellPrice = 4;
        [SerializeField, Min(0), Tooltip("Added to the price per cell after each expansion bought in the run.")]
        private int expansionCellPriceStep = 2;

        public int OffersPerRow => offersPerRow;

        /// <summary>Price of an expansion piece: (first price + step × expansions already bought) × cells.</summary>
        public int ExpansionPrice(int cells, int expansionsBought) =>
            (expansionCellPrice + expansionCellPriceStep * expansionsBought) * cells;

        /// <summary>The pool for the wave at this zero-based index.</summary>
        public IReadOnlyList<ShopOffer> OffersForWave(int waveIndex)
        {
            ShopBand current = bands[0];
            foreach (ShopBand band in bands)
            {
                if (band.FromWave <= waveIndex + 1)
                {
                    current = band;
                }
            }

            return current.Offers;
        }

        public int RerollCost(int rerollsThisWave) => rerollCosts[Mathf.Min(rerollsThisWave, rerollCosts.Count - 1)];

        public void Validate()
        {
            if (bands == null || bands.Count == 0)
            {
                throw new InvalidOperationException($"Shop '{name}' needs at least one band.");
            }

            int previousFromWave = 0;
            foreach (ShopBand band in bands)
            {
                if (band == null)
                {
                    throw new InvalidOperationException($"Shop '{name}' has an empty band.");
                }

                if (previousFromWave == 0 ? band.FromWave != 1 : band.FromWave <= previousFromWave)
                {
                    throw new InvalidOperationException(
                        $"Shop '{name}' bands must start at wave 1 and have strictly increasing start waves.");
                }

                previousFromWave = band.FromWave;
                if (band.Offers == null || band.Offers.Count == 0)
                {
                    throw new InvalidOperationException($"Shop '{name}' band from wave {band.FromWave} has no offers.");
                }

                foreach (ShopOffer offer in band.Offers)
                {
                    if (offer == null || offer.Item == null)
                    {
                        throw new InvalidOperationException($"Shop '{name}' band from wave {band.FromWave} has an empty offer.");
                    }

                    if (offer.Weight < 1)
                    {
                        throw new InvalidOperationException($"Shop '{name}' offer '{offer.Item.name}' needs a weight of at least 1.");
                    }

                    offer.Item.Validate();
                }
            }

            if (offersPerRow < 1)
            {
                throw new InvalidOperationException($"Shop '{name}' needs at least one offer per row.");
            }

            if (rerollCosts == null || rerollCosts.Count == 0)
            {
                throw new InvalidOperationException($"Shop '{name}' needs at least one reroll cost.");
            }

            for (int index = 0; index < rerollCosts.Count; index++)
            {
                if (rerollCosts[index] < 0 || (index > 0 && rerollCosts[index] < rerollCosts[index - 1]))
                {
                    throw new InvalidOperationException($"Shop '{name}' reroll costs must be non-negative and never fall.");
                }
            }

            if (expansionCellPrice < 1 || expansionCellPriceStep < 0)
            {
                throw new InvalidOperationException(
                    $"Shop '{name}' needs an expansion cell price of at least 1 and a step that never lowers it.");
            }
        }

        public static ShopDefinition CreateTransient(
            IEnumerable<ShopBand> configuredBands,
            int configuredOffersPerRow,
            IEnumerable<int> configuredRerollCosts,
            int configuredExpansionCellPrice = 4,
            int configuredExpansionCellPriceStep = 2)
        {
            ShopDefinition shop = CreateInstance<ShopDefinition>();
            shop.hideFlags = HideFlags.HideAndDontSave;
            shop.bands = new List<ShopBand>(configuredBands);
            shop.offersPerRow = configuredOffersPerRow;
            shop.rerollCosts = new List<int>(configuredRerollCosts);
            shop.expansionCellPrice = configuredExpansionCellPrice;
            shop.expansionCellPriceStep = configuredExpansionCellPriceStep;
            shop.Validate();
            return shop;
        }
    }
}
