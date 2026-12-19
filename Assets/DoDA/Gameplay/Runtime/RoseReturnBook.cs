using System.Collections.Generic;
using DoDA.Data;

namespace DoDA.Gameplay
{
    // Ticket 30: all the vase return grids of a scene, and the hidden check. A piece is right only in the grid of its own vase
    // at exactly its target X, Y and rotation. The check is for the debrief and a development label; it is never shown to the player.
    // A piece that is in no vase grid and not carried is counted as dropped.
    public sealed class RoseReturnBook
    {
        private readonly List<VaseReturn> vases = new List<VaseReturn>();

        public RoseReturnBook(IEnumerable<VaseReturn> source)
        {
            foreach (VaseReturn v in source)
            {
                vases.Add(v);
                v.Accepts = IsPiece;
            }
        }

        public IReadOnlyList<VaseReturn> Vases
        {
            get { return vases; }
        }

        public VasePiece PieceOf(ItemDefinition item)
        {
            foreach (VaseReturn v in vases)
            {
                foreach (VasePiece p in v.Pieces)
                {
                    if (ReferenceEquals(p.Item, item))
                    {
                        return p;
                    }
                }
            }

            return null;
        }

        public bool IsPiece(ItemDefinition item)
        {
            return PieceOf(item) != null;
        }

        public PieceState StateOf(VasePiece piece, Inventory carried)
        {
            foreach (VaseReturn v in vases)
            {
                InventoryEntry e = v.EntryOf(piece.Item);
                if (e == null)
                {
                    continue;
                }

                if (!string.Equals(v.Key, piece.HomeKey, System.StringComparison.Ordinal))
                {
                    return PieceState.OtherVase;
                }

                bool exact = e.X == piece.TargetX && e.Y == piece.TargetY && e.Rotation == piece.TargetRotation;
                return exact ? PieceState.Right : PieceState.Misplaced;
            }

            if (carried != null)
            {
                foreach (InventoryEntry e in carried.Entries)
                {
                    if (ReferenceEquals(e.Item, piece.Item))
                    {
                        return PieceState.Carried;
                    }
                }
            }

            return PieceState.Dropped;
        }

        public ReturnCounts Count(Inventory carried)
        {
            ReturnCounts c = new ReturnCounts();
            foreach (VaseReturn v in vases)
            {
                foreach (VasePiece p in v.Pieces)
                {
                    switch (StateOf(p, carried))
                    {
                        case PieceState.Right: c.Right++; break;
                        case PieceState.Misplaced: c.Misplaced++; break;
                        case PieceState.OtherVase: c.OtherVase++; break;
                        case PieceState.Carried: c.Carried++; break;
                        default: c.Dropped++; break;
                    }
                }
            }

            return c;
        }
    }
}
