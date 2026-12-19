namespace DoDA.TestRoom
{
    // Ticket 28: anything the player can interact with. The interaction system finds it on the collider the player looks at.
    public interface IInteractable
    {
        string Prompt { get; }
        void Interact(PlayerInteraction by);
    }
}