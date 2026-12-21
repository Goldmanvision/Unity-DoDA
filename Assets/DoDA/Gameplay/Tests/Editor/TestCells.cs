using System.Collections.Generic;
using DoDA.Data;

namespace DoDA.Gameplay.Tests
{
    /// <summary>
    /// Shared helper of the inventory tests: turns a cell list such as 0,0;1,0 into item cells.
    /// Static helper only; nothing creates an instance of this class.
    /// </summary>
    internal static class TestCells
    {
        /// <summary>Parses cells written as x,y pairs separated by semicolons, for example 0,0;1,0.</summary>
        internal static ItemCell[] Parse(string text)
        {
            List<ItemCell> cells = new List<ItemCell>();
            foreach (string token in text.Split(';'))
            {
                string[] parts = token.Split(',');
                cells.Add(new ItemCell(int.Parse(parts[0]), int.Parse(parts[1])));
            }

            return cells.ToArray();
        }
    }
}
