using DoDA.Data;
using UnityEngine;

namespace DoDA.TestRoom
{
    // Ticket 27: a prop in the world that carries item data. Not serialized; it is created at runtime when an item is dropped or a test item is spawned.
    public sealed class WorldItem : MonoBehaviour
    {
        public ItemDefinition Item;
        public int Count;
    }
}