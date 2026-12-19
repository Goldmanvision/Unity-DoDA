using DoDA.Data;
using UnityEngine;

namespace DoDA.TestRoom
{
    // Ticket 27: a prop in the world that carries item data. Not serialized; it is created at runtime when an item is dropped or a test item is spawned.
    // Ticket 28: it is an interactable. Interacting with it picks it up through the player inventory.
    public sealed class WorldItem : MonoBehaviour, IInteractable
    {
        public ItemDefinition Item;
        public int Count;

        public string Prompt { get { return Item == null ? "Pick up" : "Pick up " + Item.DisplayName; } }

        public void Interact(PlayerInteraction by)
        {
            PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
            if (inventory != null) inventory.PickUp(this);
        }
    }
}
