using System;
using System.Collections.Generic;
using BagManagementBattler.Bag;
using UnityEngine;
using Random = System.Random;

namespace BagManagementBattler.Economy
{
    /// <summary>
    /// One bag expansion piece per preparation: a 1×1, 1×2, 2×1, 1×3 or 3×1 piece of locked cells that touches the
    /// unlocked area and fits the grid. Its price is per cell and rises with each piece bought in the run. Buying
    /// unlocks the cells through <see cref="BagManager"/>; the offer is then gone until the next preparation.
    /// </summary>
    public sealed class BagExpansionShop
    {
        private static readonly Vector2Int[][] Shapes =
        {
            new[] { Vector2Int.zero },
            new[] { Vector2Int.zero, Vector2Int.right },
            new[] { Vector2Int.zero, Vector2Int.up },
            new[] { Vector2Int.zero, Vector2Int.right, new Vector2Int(2, 0) },
            new[] { Vector2Int.zero, Vector2Int.up, new Vector2Int(0, 2) },
        };

        private readonly ShopDefinition definition;
        private readonly BagManager bag;
        private readonly Wallet wallet;
        private readonly Random random;

        public BagExpansionShop(ShopDefinition definition, BagManager bag, Wallet wallet, Random random)
        {
            this.definition = definition != null ? definition : throw new ArgumentNullException(nameof(definition));
            this.bag = bag ?? throw new ArgumentNullException(nameof(bag));
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            definition.Validate();
        }

        public event Action Changed;

        public bool IsOpen { get; private set; }

        /// <summary>The cells of the offered piece; null when bought, closed, or the grid is fully unlocked.</summary>
        public IReadOnlyList<Vector2Int> Offer { get; private set; }

        public int ExpansionsBought { get; private set; }

        public int Price => Offer == null ? 0 : definition.ExpansionPrice(Offer.Count, ExpansionsBought);

        // The bag lock is checked in Buy only: it lifts without an event when the preparation camera arrives.
        public bool CanBuy => IsOpen && Offer != null && wallet.CanAfford(Price);

        /// <summary>Every piece that could be offered now: each shape at each origin whose cells can unlock.</summary>
        public static List<Vector2Int[]> ValidPieces(BagGrid grid)
        {
            var pieces = new List<Vector2Int[]>();
            foreach (Vector2Int[] shape in Shapes)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    for (int y = 0; y < grid.Height; y++)
                    {
                        Vector2Int[] cells = new Vector2Int[shape.Length];
                        for (int index = 0; index < shape.Length; index++)
                        {
                            cells[index] = new Vector2Int(x, y) + shape[index];
                        }

                        if (grid.CanUnlock(cells))
                        {
                            pieces.Add(cells);
                        }
                    }
                }
            }

            return pieces;
        }

        /// <summary>Preparation starts: a new random piece, or none when nothing can be unlocked.</summary>
        public void Open()
        {
            IsOpen = true;
            List<Vector2Int[]> pieces = ValidPieces(bag.Grid);
            Offer = pieces.Count > 0 ? pieces[random.Next(pieces.Count)] : null;
            Changed?.Invoke();
        }

        public void Close()
        {
            IsOpen = false;
            Offer = null;
            Changed?.Invoke();
        }

        /// <summary>A new run: prices start again from the first expansion.</summary>
        public void ResetPrices()
        {
            ExpansionsBought = 0;
            Changed?.Invoke();
        }

        /// <summary>Pays and unlocks the offered piece; false and unchanged otherwise.</summary>
        public bool Buy()
        {
            if (!CanBuy || !bag.CanUnlockCells(Offer) || !wallet.Spend(Price))
            {
                return false;
            }

            bag.TryUnlockCells(Offer);
            ExpansionsBought++;
            Offer = null;
            Changed?.Invoke();
            return true;
        }
    }
}
