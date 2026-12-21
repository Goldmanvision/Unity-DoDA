using DoDA.Data;
using DoDA.Gameplay;
using UnityEngine;

namespace DoDA.TestRoom
{
    /// <summary>
    /// Ticket 30: added at runtime to each ROSE object by RoseReturnSystem. It is the interactable of one
    /// 3D slot of a vase. The slot index counts from the leftmost slot (index 0) to the rightmost and is
    /// set by the system. A shown model means a piece sits in the slot: F takes it. A hidden model means
    /// the slot is empty: F opens the return panel for the vase. The model is tinted with the piece color.
    /// </summary>
    public sealed class RoseLocation : MonoBehaviour, IInteractable
    {
        private RoseReturnSystem system;
        private VaseReturn vase;
        private int index;
        private Renderer[] renderers = new Renderer[0];
        private MaterialPropertyBlock block;

        /// <summary>The vase this slot belongs to.</summary>
        public VaseReturn Vase { get { return vase; } }
        /// <summary>The slot index, counted from the leftmost slot (0) to the rightmost.</summary>
        public int Index { get { return index; } }

        /// <summary>The text shown when the player looks at the slot.</summary>
        public string Prompt
        {
            get
            {
                if (vase == null) return string.Empty;
                return vase.OccupantAt(index) == null ? "Put a ROSE back (" + vase.DisplayName + ")" : "Take this ROSE";
            }
        }

        /// <summary>Sets the owning system, the vase and the slot index.</summary>
        public void Setup(RoseReturnSystem owner, VaseReturn target, int slot)
        {
            system = owner;
            vase = target;
            index = slot;
            renderers = GetComponentsInChildren<Renderer>(true);
            EnsureCollider();
        }

        /// <summary>Changes the slot index. The system calls it when it reorders the slots.</summary>
        public void SetIndex(int slot)
        {
            index = slot;
        }

        /// <summary>
        /// Passes the interaction to the RoseReturnSystem, which takes the piece out of the slot or opens the
        /// return panel for the vase.
        /// </summary>
        public void Interact(PlayerInteraction by)
        {
            if (system != null) system.Interact(this);
        }

        /// <summary>Shows or hides the slot model and tints it with the piece color.</summary>
        public void SetShown(bool shown, Color color)
        {
            if (block == null) block = new MaterialPropertyBlock();
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                r.enabled = shown;
                if (!shown) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", color);
                block.SetColor("_Color", color);
                r.SetPropertyBlock(block);
            }
        }

        // The interaction ray needs a solid collider, and an empty location keeps its collider so F still works there.
        private void EnsureCollider()
        {
            if (GetComponentInChildren<Collider>() != null) return;
            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                Vector3 s = transform.lossyScale;
                box.center = transform.InverseTransformPoint(b.center);
                box.size = new Vector3(b.size.x / Mathf.Max(Mathf.Abs(s.x), 0.0001f), b.size.y / Mathf.Max(Mathf.Abs(s.y), 0.0001f), b.size.z / Mathf.Max(Mathf.Abs(s.z), 0.0001f));
            }
            else
            {
                box.size = new Vector3(0.3f, 0.3f, 0.3f);
            }
        }
    }
}
