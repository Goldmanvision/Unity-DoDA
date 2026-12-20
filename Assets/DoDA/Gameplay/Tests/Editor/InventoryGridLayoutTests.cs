using System;
using NUnit.Framework;

namespace DoDA.Gameplay.Tests
{
    /// <summary>EditMode tests for InventoryGridLayout: width and rows from the capacity, the centered last row, the enabled cells and the cells outside the grid.</summary>
    public class InventoryGridLayoutTests
    {
        private static string Picture(InventoryGridLayout layout)
        {
            string[] rows = new string[layout.Rows];
            for (int y = 0; y < layout.Rows; y++)
            {
                char[] row = new char[layout.Width];
                for (int x = 0; x < layout.Width; x++)
                {
                    row[x] = layout.IsEnabled(x, y) ? '#' : '.';
                }

                rows[y] = new string(row);
            }

            return string.Join("/", rows);
        }

        [TestCase(0, 0, 0)]
        [TestCase(1, 1, 1)]
        [TestCase(2, 2, 1)]
        [TestCase(3, 2, 2)]
        [TestCase(4, 2, 2)]
        [TestCase(5, 3, 2)]
        [TestCase(9, 3, 3)]
        [TestCase(10, 4, 3)]
        [TestCase(16, 4, 4)]
        [TestCase(17, 5, 4)]
        public void WidthAndRows_FollowTheSquareRootRule(int capacity, int width, int rows)
        {
            InventoryGridLayout layout = InventoryGridLayout.Create(capacity);
            Assert.AreEqual(width, layout.Width);
            Assert.AreEqual(rows, layout.Rows);
        }

        [TestCase(0, "")]
        [TestCase(1, "#")]
        [TestCase(2, "##")]
        [TestCase(3, "##/.#")]
        [TestCase(4, "##/##")]
        [TestCase(5, "###/.##")]
        [TestCase(6, "###/###")]
        [TestCase(7, "###/###/.#.")]
        [TestCase(8, "###/###/.##")]
        [TestCase(9, "###/###/###")]
        [TestCase(10, "####/####/.##.")]
        [TestCase(11, "####/####/.###")]
        public void LastRow_IsCenteredAndCellsFillFromTheRight(int capacity, string expected)
        {
            Assert.AreEqual(expected, Picture(InventoryGridLayout.Create(capacity)));
        }

        [Test]
        public void EnabledCellCount_EqualsTheCapacity()
        {
            for (int capacity = 0; capacity <= 100; capacity++)
            {
                InventoryGridLayout layout = InventoryGridLayout.Create(capacity);
                int enabled = 0;
                for (int y = 0; y < layout.Rows; y++)
                {
                    for (int x = 0; x < layout.Width; x++)
                    {
                        if (layout.IsEnabled(x, y))
                        {
                            enabled++;
                        }
                    }
                }

                Assert.AreEqual(capacity, enabled, "capacity " + capacity);
            }
        }

        [Test]
        public void OutsideTheGrid_IsNeverEnabled()
        {
            InventoryGridLayout layout = InventoryGridLayout.Create(4);
            Assert.IsFalse(layout.IsEnabled(-1, 0));
            Assert.IsFalse(layout.IsEnabled(0, -1));
            Assert.IsFalse(layout.IsEnabled(2, 0));
            Assert.IsFalse(layout.IsEnabled(0, 2));
        }

        [Test]
        public void NegativeCapacity_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => InventoryGridLayout.Create(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => InventoryGridLayout.WidthFor(-1));
        }
    }
}