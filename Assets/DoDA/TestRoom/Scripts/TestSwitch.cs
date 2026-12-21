using UnityEngine;

namespace DoDA.TestRoom
{
    /// <summary>
    /// Ticket 28, test only: a cube that changes color each time the player interacts with it.
    /// PlayerInteraction adds it when it spawns the test switch.
    /// </summary>
    public sealed class TestSwitch : MonoBehaviour, IInteractable
    {
        private bool on;
        private Renderer rend;

        /// <summary>The prompt text, Switch (on) or Switch (off).</summary>
        public string Prompt { get { return on ? "Switch (on)" : "Switch (off)"; } }

        private void Awake()
        {
            rend = GetComponent<Renderer>();
            Apply();
        }

        /// <summary>Flips the switch and updates its color.</summary>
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