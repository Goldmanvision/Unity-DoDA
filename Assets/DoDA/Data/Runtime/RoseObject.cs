using UnityEngine;

namespace DoDA.Data
{
    [DisallowMultipleComponent]
    public class RoseObject : MonoBehaviour
    {
        [SerializeField]
        private VaseObject targetVase;

        [SerializeField]
        private string evidenceInstanceId = string.Empty;

        public VaseObject TargetVase
        {
            get { return targetVase; }
        }

        public string EvidenceInstanceId
        {
            get { return evidenceInstanceId; }
        }
    }
}