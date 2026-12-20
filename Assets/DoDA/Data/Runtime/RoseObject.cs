using UnityEngine;

namespace DoDA.Data
{
    /// <summary>
    /// Marks a scene object as a ROSE and records its target vase and its evidence type. The component is added to the object by hand and is not created automatically.
    /// </summary>
    [DisallowMultipleComponent]
    public class RoseObject : MonoBehaviour
    {
        /// <summary>The vase this ROSE belongs to. Set in the Inspector with Pick vase or by dragging a vase in.</summary>
        [SerializeField]
        [Tooltip("The vase this ROSE belongs to. Set it with Pick vase or by dragging a vase in. Empty: no target vase is set.")]
        private VaseObject targetVase;

        /// <summary>The evidence type of this ROSE, chosen from the Workbench rules. Empty means none is set.</summary>
        [SerializeField]
        [Tooltip("The evidence type of this ROSE, chosen from the Workbench rules. Empty: no evidence type is set. A different type changes which vase types the rules allow for this ROSE.")]
        private string evidenceInstanceId = string.Empty;

        /// <summary>The target vase, or null when none is set.</summary>
        public VaseObject TargetVase
        {
            get { return targetVase; }
        }

        /// <summary>The evidence instance id, or an empty string when none is set.</summary>
        public string EvidenceInstanceId
        {
            get { return evidenceInstanceId; }
        }
    }
}