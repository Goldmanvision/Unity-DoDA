using UnityEngine;

namespace DoDA.Data
{
    [DisallowMultipleComponent]
    public class VaseObject : MonoBehaviour
    {
        [SerializeField]
        private string vaseTypeId = string.Empty;

        public string VaseTypeId
        {
            get { return vaseTypeId; }
        }
    }
}