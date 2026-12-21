namespace DoDA.TestRoom
{
    /// <summary>
    /// Anything the player can interact with (Ticket 28). The interaction system finds it on the collider
    /// the player looks at.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>The text shown to the player while looking at it.</summary>
        string Prompt { get; }
        /// <summary>
        /// Called when the player interacts with it. by is the interaction system that made the call.
        /// </summary>
        void Interact(PlayerInteraction by);
    }
}