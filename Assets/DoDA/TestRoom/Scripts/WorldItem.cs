using DoDA.Data;
using UnityEngine;

namespace DoDA.TestRoom
{
    /// <summary>
    /// Ticket 27: a prop in the world that carries item data. It is not serialized; WorldItems adds it at
    /// runtime when an item is dropped or a test item is spawned. Ticket 28: it is an interactable, and
    /// interacting with it picks it up through the player inventory.
    /// </summary>
    public sealed class WorldItem : MonoBehaviour, IInteractable
    {
        /// <summary>The item definition the prop carries.</summary>
        public ItemDefinition Item;
        /// <summary>How many of the item the prop holds.</summary>
        public int Count;

        /// <summary>The prompt text: Pick up, followed by the item name when there is one.</summary>
        public string Prompt { get { return Item == null ? "Pick up" : "Pick up " + Item.DisplayName; } }

        /// <summary>Picks the item up through the PlayerInventory.</summary>
        public void Interact(PlayerInteraction by)
        {
            PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
            if (inventory != null) inventory.PickUp(this);
        }
    }
}
