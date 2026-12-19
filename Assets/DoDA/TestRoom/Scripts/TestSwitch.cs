using UnityEngine;

namespace DoDA.TestRoom
{
    // Ticket 28 test only: a cube that changes color each time the player interacts with it.
    public sealed class TestSwitch : MonoBehaviour, IInteractable
    {
        private bool on;
        private Renderer rend;

        public string Prompt { get { return on ? "Switch (on)" : "Switch (off)"; } }

        private void Awake()
        {
            rend = GetComponent<Renderer>();
            Apply();
        }

        public void Interact(PlayerInteraction by)
        {
            on = !on;
            Apply();
        }

        private void Apply()
        {
            if (rend != null) rend.material.color = on ? new Color(0.2f, 0.9f, 0.3f) : new Color(0.8f, 0.2f, 0.2f);
        }
    }
}