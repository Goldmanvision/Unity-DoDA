using UnityEngine;

namespace DoDA.Data
{
    /// <summary>
    /// Marks a scene object as a vase and records its vase type. The component is added to the object by hand and is not created automatically.
    /// </summary>
    [DisallowMultipleComponent]
    public class VaseObject : MonoBehaviour
    {
        /// <summary>The vase type, chosen from the Workbench rules. Empty means none is set.</summary>
        [SerializeField]
        [Tooltip("The type of this vase, chosen from the Workbench rules. Empty: no vase type is set. The type is checked against the evidence type of a ROSE that targets this vase.")]
        private string vaseTypeId = string.Empty;

        /// <summary>The vase type id, or an empty string when none is set.</summary>
        public string VaseTypeId
        {
            get { return vaseTypeId; }
        }
    }
}