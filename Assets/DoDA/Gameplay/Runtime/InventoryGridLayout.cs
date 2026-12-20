using System;

namespace DoDA.Gameplay
{
    /// <summary>
    /// The shape of an inventory grid: its width, its rows and which cells are enabled.
    /// </summary>
    /// <remarks>
    /// Grid rules from GDD-946. The width is the square root of the capacity rounded up.
    /// Full rows come first. The last row may be partial and is centered on the integer grid; when the
    /// leftover columns are odd, the extra empty column goes on the left, so cells fill from the right.
    /// </remarks>
    public sealed class InventoryGridLayout
    {
        private readonly bool[] enabled;

        private InventoryGridLayout(int capacity, int width, int rows, bool[] enabled)
        {
            Capacity = capacity;
            Width = width;
            Rows = rows;
            this.enabled = enabled;
        }

        /// <summary>The number of enabled cells.</summary>
        public int Capacity { get; private set; }
        /// <summary>The number of columns.</summary>
        public int Width { get; private set; }
        /// <summary>The number of rows.</summary>
        public int Rows { get; private set; }

        /// <summary>
        /// The grid width for a capacity: the square root rounded up, and 0 for a capacity of 0.
        /// </summary>
        /// <remarks>Throws ArgumentOutOfRangeException when the capacity is negative.</remarks>
        public static int WidthFor(int capacity)
        {
            if (capacity < 0)
            {
                throw new ArgumentOutOfRangeException("capacity");
            }

            if (capacity == 0)
            {
                return 0;
            }

            int w = (int)Math.Ceiling(Math.Sqrt(capacity));
            while (w * w < capacity)
            {
                w++;
            }

            while (w > 1 && (w - 1) * (w - 1) >= capacity)
            {
                w--;
            }

            return w;
        }

        /// <summary>Creates the layout for a capacity, with full rows first and a centered partial last row.</summary>
        public static InventoryGridLayout Create(int capacity)
        {
            int width = WidthFor(capacity);
            if (capacity == 0)
            {
                return new InventoryGridLayout(0, 0, 0, new bool[0]);
            }

            int rows = (capacity + width - 1) / width;
            bool[] cells = new bool[width * rows];
            for (int y = 0; y < rows - 1; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    cells[y * width + x] = true;
                }
            }

            int lastCount = capacity - width * (rows - 1);
            int gap = width - lastCount;
            int left = (gap + 1) / 2;
            for (int i = 0; i < lastCount; i++)
            {
                cells[(rows - 1) * width + left + i] = true;
            }

            return new InventoryGridLayout(capacity, width, rows, cells);
        }

        /// <summary>
        /// A full rectangle of enabled cells, used by the vase return grids. The capacity is width times rows.
        /// </summary>
        /// <remarks>Added for Ticket 30. Throws ArgumentOutOfRangeException when the width or the rows are below 1.</remarks>
        public static InventoryGridLayout CreateRect(int width, int rows)
        {
            if (width < 1)
            {
                throw new ArgumentOutOfRangeException("width");
            }

            if (rows < 1)
            {
                throw new ArgumentOutOfRangeException("rows");
            }

            bool[] cells = new bool[width * rows];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = true;
            }

            return new InventoryGridLayout(width * rows, width, rows, cells);
        }
        /// <summary>Whether the cell is inside the grid and enabled.</summary>
        public bool IsEnabled(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Rows)
            {
                return false;
            }

            return enabled[y * Width + x];
        }
    }
}