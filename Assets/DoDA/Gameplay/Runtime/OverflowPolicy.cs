namespace DoDA.Gameplay
{
    // Ticket 27: plain rules for the auto-drop option and for how much of a pickup was taken.
    public static class OverflowPolicy
    {
        // A change that leaves items without room asks the player first unless the auto-drop option is on.
        public static bool NeedsPrompt(bool autoDropOnCapacityLoss, int droppedStacks)
        {
            return droppedStacks > 0 && !autoDropOnCapacityLoss;
        }

        // How many of a pickup went into the inventory, given how many Inventory.Add could not place.
        public static int Taken(int requested, int notPlaced)
        {
            if (requested <= 0) return 0;
            if (notPlaced < 0) notPlaced = 0;
            if (notPlaced > requested) notPlaced = requested;
            return requested - notPlaced;
        }
    }
}