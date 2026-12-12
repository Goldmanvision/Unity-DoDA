using UnityEngine;

namespace DoDA.Data
{
    [DisallowMultipleComponent]
    public class RoseObject : MonoBehaviour
    {
        [SerializeField]
        private VaseObject targetVase;

        public VaseObject TargetVase
        {
            get { return targetVase; }
        }
    }
}