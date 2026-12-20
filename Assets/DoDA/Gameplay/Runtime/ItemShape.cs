using System;
using System.Collections.Generic;
using DoDA.Data;

namespace DoDA.Gameplay
{
    /// <summary>Rotation and size helpers for item footprints, which are lists of grid cells.</summary>
    public static class ItemShape
    {
        /// <summary>
        /// Rotates a footprint by quarter turns and moves it so its top-left corner is at 0,0. The result is sorted by row, then column.
        /// </summary>
        public static ItemCell[] Rotate(IReadOnlyList<ItemCell> cells, int quarterTurns)
        {
            if (cells == null)
            {
                throw new ArgumentNullException("cells");
            }

            int turns = ((quarterTurns % 4) + 4) % 4;
            int count = cells.Count;
            int[] xs = new int[count];
            int[] ys = new int[count];
            int minX = int.MaxValue;
            int minY = int.MaxValue;
            for (int i = 0; i < count; i++)
            {
                int x = cells[i].X;
                int y = cells[i].Y;
                for (int t = 0; t < turns; t++)
                {
                    int nx = -y;
                    int ny = x;
                    x = nx;
                    y = ny;
                }

                xs[i] = x;
                ys[i] = y;
                if (x < minX)
                {
                    minX = x;
                }

                if (y < minY)
                {
                    minY = y;
                }
            }

            ItemCell[] result = new ItemCell[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = new ItemCell(xs[i] - minX, ys[i] - minY);
            }

            Array.Sort(result, CompareCells);
            return result;
        }

        /// <summary>The width of a footprint in cells: the largest column plus one.</summary>
        public static int Width(ItemCell[] cells)
        {
            int max = -1;
            foreach (ItemCell c in cells)
            {
                if (c.X > max)
                {
                    max = c.X;
                }
            }

            return max + 1;
        }

        /// <summary>The height of a footprint in cells: the largest row plus one.</summary>
        public static int Height(ItemCell[] cells)
        {
            int max = -1;
            foreach (ItemCell c in cells)
            {
                if (c.Y > max)
                {
                    max = c.Y;
                }
            }

            return max + 1;
        }

        private static int CompareCells(ItemCell a, ItemCell b)
        {
            int c = a.Y.CompareTo(b.Y);
            return c != 0 ? c : a.X.CompareTo(b.X);
        }
    }
}