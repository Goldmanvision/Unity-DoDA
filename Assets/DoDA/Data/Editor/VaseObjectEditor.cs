using System.Collections.Generic;
using DoDA.Data;
using UnityEditor;

namespace DoDA.EditorTools
{
    /// <summary>
    /// Inspector for VaseObject. It draws a vase type picker fed by the Workbench rules, or a plain field when the rules are not available, and warns when a vase has no type. It works on several selected objects.
    /// </summary>
    [CustomEditor(typeof(VaseObject))]
    [CanEditMultipleObjects]
    public class VaseObjectEditor : Editor
    {
        private SerializedProperty typeProp;

        /// <summary>Finds the serialized vase type field.</summary>
        private void OnEnable()
        {
            typeProp = serializedObject.FindProperty("vaseTypeId");
        }

        /// <summary>Draws the vase type picker, the rules load message and the no-vase-type warning.</summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            string message;
            RoseVaseRules rules = RoseVaseRulesCache.Get(out message);
            if (rules == null || rules.VaseTypes.Count == 0)
            {
                EditorGUILayout.PropertyField(typeProp);
            }
            else
            {
                RosePickerField.Draw("Vase Type Id", typeProp, RoseVaseEditorLogic.BuildVaseTypeItems(rules), "(none)", targets, Repaint);
            }

            serializedObject.ApplyModifiedProperties();

            if (rules == null && !string.IsNullOrEmpty(message))
            {
                EditorGUILayout.HelpBox(message, MessageType.Info);
            }

            List<RoseVaseIssues> perVase = new List<RoseVaseIssues>();
            foreach (UnityEngine.Object t in targets)
            {
                VaseObject vase = t as VaseObject;
                if (vase != null)
                {
                    perVase.Add(RoseVaseValidator.ValidateVaseType(vase.VaseTypeId));
                }
            }

            foreach (string line in RoseVaseEditorLogic.DescribeSelection(perVase, RoseVaseIssues.NoVaseType, "vase objects"))
            {
                EditorGUILayout.HelpBox(line, MessageType.Warning);
            }
        }
    }
}
