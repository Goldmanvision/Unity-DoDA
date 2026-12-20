namespace DoDA.Gameplay
{
    /// <summary>
    /// Plain rules for the auto-drop option and for how much of a pickup was taken.
    /// </summary>
    /// <remarks>Added for Ticket 27.</remarks>
    public static class OverflowPolicy
    {
        /// <summary>
        /// Whether to ask the player first: true when a change leaves stacks without room and the auto-drop option is off.
        /// </summary>
        public static bool NeedsPrompt(bool autoDropOnCapacityLoss, int droppedStacks)
        {
            return droppedStacks > 0 && !autoDropOnCapacityLoss;
        }

        /// <summary>
        /// How many items of a pickup went into the inventory, given how many Inventory.Add could not place.
        /// </summary>
        public static int Taken(int requested, int notPlaced)
        {
            if (requested <= 0) return 0;
            if (notPlaced < 0) notPlaced = 0;
            if (notPlaced > requested) notPlaced = requested;
            return requested - notPlaced;
        }
    }
}