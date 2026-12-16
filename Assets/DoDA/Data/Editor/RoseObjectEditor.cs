using System.Collections.Generic;
using DoDA.Data;
using UnityEditor;
using UnityEngine;

namespace DoDA.EditorTools
{
    [CustomEditor(typeof(RoseObject))]
    [CanEditMultipleObjects]
    public class RoseObjectEditor : Editor
    {
        private SerializedProperty targetVaseProp;
        private SerializedProperty evidenceProp;
        private bool picking;

        private void OnEnable()
        {
            targetVaseProp = serializedObject.FindProperty("targetVase");
            evidenceProp = serializedObject.FindProperty("evidenceInstanceId");
        }

        private void OnDisable()
        {
            StopPicking();
        }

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
