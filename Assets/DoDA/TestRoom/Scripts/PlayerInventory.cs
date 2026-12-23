using DoDA.Data;
using DoDA.Gameplay;
using UnityEngine;

namespace DoDA.TestRoom
{
    /// <summary>
    /// Ticket 27: the player inventory shared by the inventory screen, the temporary F pickup and the drop.
    /// It owns the Loadout, holds the auto-drop option and spawns a few test items in front of the player
    /// at the start. The Ticket 28 interaction system replaces the temporary F pickup. The inventory screen
    /// adds this component to its own object if none exists.
    /// </summary>
    public sealed class PlayerInventory : MonoBehaviour
    {
        [Tooltip("Auto drop on capacity loss. On: when wearing, removing or a capacity change leaves items without room, the overflow drops to the floor with no question asked. Off: the screen asks first and the change can be cancelled. Either way the inventory repacks first and drops only what does not fit. Placeholder default off. What the option finally changes is open (GDD-949).")]
        [SerializeField] private bool autoDropOnCapacityLoss = false;
        [Tooltip("Pickup reach in meters, measured from the camera along the look ray, or along the aim reticle ray while aiming. Higher: items can be picked up from farther away. Lower: the player must be closer. Placeholder until Ticket 28.")]
        [SerializeField, Min(0.5f)] private float reach = 2.5f;
        [Tooltip("Spawn a few test items on the floor in front of the player when play starts. Off: no test items, so only dropped items can be picked up.")]
        [SerializeField] private bool spawnTestItems = true;
        [Tooltip("Supplies the field inputs and the current input mode. Empty: the first Field Input Router in the scene is used.")]
        [SerializeField] private FieldInputRouter router;

        private InventoryFixtureData fixture;
        private Loadout loadout;
        private Transform ownerRoot;
        private string message = string.Empty;
        private float messageUntil;

        /// <summary>
        /// True when items that no longer fit after a capacity loss are dropped without asking. When false, the
        /// screen asks first.
        /// </summary>
        public bool AutoDropOnCapacityLoss { get { return autoDropOnCapacityLoss; } }
        /// <summary>The test item fixture, built on first use.</summary>
        public InventoryFixtureData Fixture { get { Ensure(); return fixture; } }
        /// <summary>The loadout of the player, created on first use.</summary>
        public Loadout Loadout { get { Ensure(); return loadout; } }
        /// <summary>The reach distance used for picking up items.</summary>
        public float Reach { get { return reach; } }

        private void Ensure()
        {
            if (fixture == null) fixture = InventoryFixtureData.Build();
            if (loadout == null) loadout = new Loadout(InventoryFixtureData.Capacity);
        }

        /// <summary>Replaces the loadout with a new one of the fixture capacity.</summary>
        public void ResetLoadout()
        {
            Ensure();
            loadout = new Loadout(InventoryFixtureData.Capacity);
        }

        private void Start()
        {
            if (router == null) router = FindFirstObjectByType<FieldInputRouter>();
            TestRoomPlayerMover mover = FindFirstObjectByType<TestRoomPlayerMover>();
            if (mover != null) ownerRoot = mover.transform;
            if (spawnTestItems) SpawnTestItems();
        }

        private void SpawnTestItems()
        {
            Ensure();
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 flat = cam.transform.forward;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f) flat = Vector3.forward;
            flat.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, flat);
            int shown = Mathf.Min(5, fixture.Items.Count);
            for (int i = 0; i < shown; i++)
            {
                ItemDefinition def = fixture.Items[i];
                Vector3 pos = cam.transform.position + flat * 2.0f + right * ((i - (shown - 1) * 0.5f) * 0.6f) + Vector3.down * 0.4f;
                WorldItems.Spawn(pos, Quaternion.LookRotation(flat, Vector3.up), def, 1, fixture.ColorFor(def.Id));
            }
        }

        private void Say(string text)
        {
            message = text;
            messageUntil = Time.time + 2.5f;
        }

        /// <summary>
        /// Takes a world item into the inventory. WorldItem calls it when the interaction system picks the item
        /// up (Ticket 28).
        /// </summary>
        public void PickUp(WorldItem found)
        {
            Ensure();
            if (found == null || found.Item == null) { Say("Nothing to pick up within reach."); return; }
            int requested = found.Count;
            int notPlaced = loadout.Grid.Add(found.Item, requested);
            int taken = OverflowPolicy.Taken(requested, notPlaced);
            if (taken <= 0) { Say("No room for " + found.Item.DisplayName + "."); return; }
            if (taken >= requested)
            {
                Say("Picked up " + taken + " x " + found.Item.DisplayName + ".");
                Destroy(found.gameObject);
            }
            else
            {
                found.Count = requested - taken;
                Say("Picked up " + taken + " x " + found.Item.DisplayName + ". " + found.Count + " left in the world (no room).");
            }
        }

        private void OnGUI()
        {
            if (message.Length == 0 || Time.time > messageUntil) return;
            GUI.Label(new Rect(Screen.width * 0.5f - 220f, Screen.height - 90f, 440f, 28f), message);
        }
    }
}