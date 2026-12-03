using BagManagementBattler.Presentation;
using NUnit.Framework;

namespace BagManagementBattler.Tests
{
    public sealed class ShopViewLayoutTests
    {
        private const float BagCell = 145f;

        [Test]
        public void Offers_UseTheBagCellSize_WhenTheRowFits()
        {
            // Soldier + crowbar + rifle: 4 cells wide.
            Assert.That(ShopView.CellPixelsFor(4, 3, BagCell), Is.EqualTo(BagCell));
        }

        [Test]
        public void Offers_ShrinkTogether_ToFillTheRowWidth_WhenTheyWouldNotFit()
        {
            // Three 2-wide offers: 6 × 145 + 2 gaps is wider than the row.
            float cell = ShopView.CellPixelsFor(6, 3, BagCell);
            Assert.That(cell, Is.LessThan(BagCell));
            Assert.That(6 * cell + 2 * ShopView.Gap, Is.EqualTo(ShopView.RowWidth).Within(1e-3f));
        }
    }
}
