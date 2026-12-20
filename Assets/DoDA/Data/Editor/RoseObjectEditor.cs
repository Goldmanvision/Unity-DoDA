using System.Collections.Generic;
using DoDA.Data;
using UnityEditor;
using UnityEngine;

namespace DoDA.EditorTools
{
    /// <summary>
    /// Inspector for RoseObject. It draws the target vase, an evidence picker fed by the Workbench rules, a Pick vase button for choosing a vase in the Scene view, and warnings for problems. It works on several selected objects.
    /// </summary>
    [CustomEditor(typeof(RoseObject))]
    [CanEditMultipleObjects]
    public class RoseObjectEditor : Editor
    {
        private SerializedProperty targetVaseProp;
        private SerializedProperty evidenceProp;
        /// <summary>True while the Scene view is waiting for a click on a vase.</summary>
        private bool picking;

        /// <summary>Finds the serialized fields.</summary>
        private void OnEnable()
        {
            targetVaseProp = serializedObject.FindProperty("targetVase");
            evidenceProp = serializedObject.FindProperty("evidenceInstanceId");
        }

        /// <summary>Stops picking when the Inspector closes.</summary>
        private void OnDisable()
        {
            StopPicking();
        }

        /// <summary>Draws the fields, the Pick vase button and the issue messages.</summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(targetVaseProp);
            DrawEvidenceField();
            serializedObject.ApplyModifiedProperties();

            string label = picking ? "Cancel picking (Esc)" : "Pick vase";
            if (GUILayout.Button(label))
            {
                if (picking)
                {
                    StopPicking();
                }
                else
                {
                    StartPicking();
                }
            }

            if (picking)
            {
                EditorGUILayout.HelpBox("Click a vase in the Scene view. Press Esc to cancel.", MessageType.Info);
            }

            DrawMessages();
        }

        /// <summary>Draws the evidence picker, or a plain field when the rules are not loaded or list no evidence.</summary>
        private void DrawEvidenceField()
        {
            string message;
            RoseVaseRules rules = RoseVaseRulesCache.Get(out message);
            if (rules == null || rules.EvidenceIds.Count == 0)
            {
                EditorGUILayout.PropertyField(evidenceProp);
                return;
            }

            RosePickerField.Draw("Evidence Instance Id", evidenceProp, RoseVaseEditorLogic.BuildEvidenceItems(rules), "(none)", targets, Repaint);
        }

        /// <summary>Works out the issue flags for one ROSE. A ROSE with no target counts as being in the same scene.</summary>
        private static RoseVaseIssues IssuesFor(RoseObject rose, RoseVaseRules rules)
        {
            VaseObject vase = rose.TargetVase;
            bool hasTarget = vase != null;
            bool sameScene = !hasTarget || vase.gameObject.scene == rose.gameObject.scene;
            string typeId = hasTarget ? vase.VaseTypeId : string.Empty;
            string evidenceId = rose.EvidenceInstanceId;
            IReadOnlyCollection<string> allowed = rules == null ? null : rules.GetAllowedVaseTypeIds(evidenceId);
            return RoseVaseEditorLogic.ComposeIssues(hasTarget, sameScene, typeId, allowed, evidenceId);
        }

        /// <summary>
        /// Shows the rules load message, then warnings for the selection, then the rules-not-loaded note as information.
        /// </summary>
        private void DrawMessages()
        {
            string rulesMessage;
            RoseVaseRules rules = RoseVaseRulesCache.Get(out rulesMessage);

            List<RoseVaseIssues> perRose = new List<RoseVaseIssues>();
            foreach (Object t in targets)
            {
                RoseObject rose = t as RoseObject;
                if (rose != null)
                {
                    perRose.Add(IssuesFor(rose, rules));
                }
            }

            if (rules == null && !string.IsNullOrEmpty(rulesMessage))
            {
                EditorGUILayout.HelpBox(rulesMessage, MessageType.Info);
            }

            foreach (string message in RoseVaseEditorLogic.DescribeSelection(perRose, ~RoseVaseIssues.RulesNotLoaded, "ROSEs"))
            {
                EditorGUILayout.HelpBox(message, MessageType.Warning);
            }

            foreach (string message in RoseVaseEditorLogic.DescribeSelection(perRose, RoseVaseIssues.RulesNotLoaded, "ROSEs"))
            {
                EditorGUILayout.HelpBox(message, MessageType.Info);
            }
        }

        /// <summary>Starts picking by listening to Scene view input.</summary>
        private void StartPicking()
        {
            if (picking)
            {
                return;
            }

            picking = true;
            SceneView.duringSceneGui += OnSceneGui;
            SceneView.RepaintAll();
        }

        /// <summary>Stops picking and stops listening to Scene view input. Safe to call when not picking.</summary>
        private void StopPicking()
        {
            if (!picking)
            {
                return;
            }

            picking = false;
            SceneView.duringSceneGui -= OnSceneGui;
            SceneView.RepaintAll();
            Repaint();
        }

        /// <summary>
        /// Handles Scene view input while picking. Esc cancels. A left click without Alt picks the vase under the cursor, or the vase above it in the hierarchy. Clicks are consumed, and picking continues when the click finds no vase.
        /// </summary>
        private void OnSceneGui(SceneView sceneView)
        {
            Event e = Event.current;

            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                e.Use();
                StopPicking();
                return;
            }

            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            if (e.type == EventType.Layout)
            {
                HandleUtility.AddDefaultControl(controlId);
            }

            if (e.type == EventType.MouseDown && e.button == 0 && !e.alt)
            {
                GameObject picked = HandleUtility.PickGameObject(e.mousePosition, false);
                e.Use();

                if (picked != null)
                {
                    VaseObject vase = picked.GetComponentInParent<VaseObject>();
                    if (vase != null)
                    {
                        AssignTarget(vase);
                        StopPicking();
                    }
                }
            }
        }

        /// <summary>Sets the target vase on the selected ROSEs and names the undo step Pick vase.</summary>
        private void AssignTarget(VaseObject vase)
        {
            serializedObject.Update();
            Undo.SetCurrentGroupName("Pick vase");
            targetVaseProp.objectReferenceValue = vase;
            serializedObject.ApplyModifiedProperties();
            Repaint();
        }
    }
}
