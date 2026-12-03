using System;
using System.Collections.Generic;
using UnityEngine;

namespace BagManagementBattler.Bag
{
    public sealed class BagGrid
    {
        private readonly BagGridDefinition definition;
        private readonly BagItemInstance[,] occupancy;
        private readonly bool[,] unlocked;

        public BagGrid(BagGridDefinition definition)
        {
            this.definition = definition != null
                ? definition
                : throw new ArgumentNullException(nameof(definition));
            this.definition.Validate();

            occupancy = new BagItemInstance[definition.Width, definition.Height];
            unlocked = new bool[definition.Width, definition.Height];
            ResetUnlockedCells();
        }

        public int Width => definition.Width;
        public int Height => definition.Height;

        public bool IsInBounds(Vector2Int cell)
        {
            return definition.IsInBounds(cell);
        }

        public bool IsUnlocked(Vector2Int cell)
        {
            return definition.IsInBounds(cell) && unlocked[cell.x, cell.y];
        }

        /// <summary>
        /// True when every cell is in bounds, locked and listed once, and at least one shares an edge with an
        /// unlocked cell (an expansion piece).
        /// </summary>
        public bool CanUnlock(IReadOnlyList<Vector2Int> cells)
        {
            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }

            bool touchesUnlocked = false;
            HashSet<Vector2Int> unique = new HashSet<Vector2Int>();
            foreach (Vector2Int cell in cells)
            {
                if (!IsInBounds(cell) || IsUnlocked(cell) || !unique.Add(cell))
                {
                    return false;
                }

                touchesUnlocked |= IsUnlocked(cell + Vector2Int.up) || IsUnlocked(cell + Vector2Int.down) ||
                                   IsUnlocked(cell + Vector2Int.left) || IsUnlocked(cell + Vector2Int.right);
            }

            return touchesUnlocked;
        }

        /// <summary>Unlocks all of the cells or none (see <see cref="CanUnlock"/>).</summary>
        public bool TryUnlock(IReadOnlyList<Vector2Int> cells)
        {
            if (!CanUnlock(cells))
            {
                return false;
            }

            foreach (Vector2Int cell in cells)
            {
                unlocked[cell.x, cell.y] = true;
            }

            return true;
        }

        /// <summary>Back to the definition's starting cells (new run). Only call on an empty grid.</summary>
        internal void ResetUnlockedCells()
        {
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    unlocked[x, y] = definition.IsInitiallyUnlocked(new Vector2Int(x, y));
                }
            }
        }

        public BagItemInstance GetOccupant(Vector2Int cell)
        {
            if (!IsInBounds(cell))
            {
                throw new ArgumentOutOfRangeException(nameof(cell), $"Cell {cell} is outside the grid.");
            }

            return occupancy[cell.x, cell.y];
        }

        public PlacementFailureReason ValidatePlacement(BagItemInstance item, Vector2Int origin)
        {
            return ValidatePlacementIgnoring(item, origin, null);
        }

        internal PlacementFailureReason ValidatePlacementIgnoring(
            BagItemInstance item,
            Vector2Int origin,
            BagItemInstance ignoredOccupant)
        {
            EnsureCanBeginPlacement(item);

            IReadOnlyList<Vector2Int> footprint = item.Definition.Footprint;

            for (int index = 0; index < footprint.Count; index++)
            {
                if (!IsInBounds(origin + footprint[index]))
                {
                    return PlacementFailureReason.OutOfBounds;
                }
            }

            for (int index = 0; index < footprint.Count; index++)
            {
                if (!IsUnlocked(origin + footprint[index]))
                {
                    return PlacementFailureReason.Locked;
                }
            }

            for (int index = 0; index < footprint.Count; index++)
            {
                BagItemInstance occupant = GetOccupant(origin + footprint[index]);
                if (occupant != null && !ReferenceEquals(occupant, ignoredOccupant))
                {
                    return PlacementFailureReason.Occupied;
                }
            }

            return PlacementFailureReason.None;
        }

        public bool TryPlace(
            BagItemInstance item,
            Vector2Int origin,
            out PlacementFailureReason failureReason)
        {
            failureReason = ValidatePlacement(item, origin);
            if (failureReason != PlacementFailureReason.None)
            {
                return false;
            }

            IReadOnlyList<Vector2Int> footprint = item.Definition.Footprint;
            for (int index = 0; index < footprint.Count; index++)
            {
                Vector2Int cell = origin + footprint[index];
                occupancy[cell.x, cell.y] = item;
            }

            item.SetPlacement(origin);
            return true;
        }

        public bool TryRemove(BagItemInstance item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            if (!item.Placement.HasValue)
            {
                return false;
            }

            Vector2Int origin = item.Placement.Value;
            IReadOnlyList<Vector2Int> footprint = item.Definition.Footprint;

            for (int index = 0; index < footprint.Count; index++)
            {
                Vector2Int cell = origin + footprint[index];
                if (!IsInBounds(cell) || !ReferenceEquals(occupancy[cell.x, cell.y], item))
                {
                    return false;
                }
            }

            for (int index = 0; index < footprint.Count; index++)
            {
                Vector2Int cell = origin + footprint[index];
                occupancy[cell.x, cell.y] = null;
            }

            item.ClearPlacement();
            return true;
        }

        private static void EnsureCanBeginPlacement(BagItemInstance item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            if (item.IsPlaced)
            {
                throw new InvalidOperationException("Remove an item from its current grid before placing it again.");
            }
        }
    }
}
