using System.Collections.Generic;
using System.IO;
using DoDA.Data;
using UnityEditor;
using UnityEngine;

namespace DoDA.EditorTools
{
    [CustomEditor(typeof(RoseObject))]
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

        private static string cachedPath;
        private static long cachedTicks = -1;
        private static RoseVaseRules cachedRules;
        private static string cachedMessage = string.Empty;

        private static RoseVaseRules LoadRules(out string message)
        {
            string path = Path.Combine(Application.dataPath, RoseVaseRulesLoader.RelativeAssetPath);
            long ticks = File.Exists(path) ? File.GetLastWriteTimeUtc(path).Ticks : -2;
            if (path != cachedPath || ticks != cachedTicks)
            {
                cachedRules = RoseVaseRulesLoader.Load(path, out cachedMessage);
                cachedPath = path;
                cachedTicks = ticks;
            }

            message = cachedMessage;
            return cachedRules;
        }

        private void DrawEvidenceField()
        {
            string message;
            RoseVaseRules rules = LoadRules(out message);
            if (rules == null || rules.EvidenceIds.Count == 0)
            {
                EditorGUILayout.PropertyField(evidenceProp);
                return;
            }

            List<string> ids = new List<string>(rules.EvidenceIds);
            string current = evidenceProp.stringValue;
            List<string> options = new List<string>();
            options.Add("(none)");
            options.AddRange(ids);

            int selected = 0;
            if (!string.IsNullOrEmpty(current))
            {
                int index = ids.IndexOf(current);
                if (index >= 0)
                {
                    selected = index + 1;
                }
                else
                {
                    options.Add(current + " (not in rules)");
                    selected = options.Count - 1;
                }
            }

            EditorGUI.BeginChangeCheck();
            int picked = EditorGUILayout.Popup("Evidence Instance Id", selected, options.ToArray());
            if (EditorGUI.EndChangeCheck())
            {
                evidenceProp.stringValue = picked == 0 ? string.Empty : (picked <= ids.Count ? ids[picked - 1] : current);
            }
        }

        private void DrawMessages()
        {
            RoseObject rose = (RoseObject)target;
            VaseObject vase = rose.TargetVase;
            bool hasTarget = vase != null;
            bool sameScene = !hasTarget || vase.gameObject.scene == rose.gameObject.scene;
            string typeId = hasTarget ? vase.VaseTypeId : string.Empty;

            string rulesMessage;
            RoseVaseRules rules = LoadRules(out rulesMessage);
            string evidenceId = rose.EvidenceInstanceId;
            IReadOnlyCollection<string> allowed = rules == null ? null : rules.GetAllowedVaseTypeIds(evidenceId);

            RoseVaseIssues issues = RoseVaseValidator.Validate(hasTarget, sameScene, typeId, allowed) | RoseVaseValidator.ValidateEvidence(evidenceId);
            if ((issues & RoseVaseIssues.NoEvidence) != 0)
            {
                issues &= ~RoseVaseIssues.VaseTypeNotAllowed;
            }

            if (rules == null && !string.IsNullOrEmpty(rulesMessage))
            {
                EditorGUILayout.HelpBox(rulesMessage, MessageType.Info);
            }

            foreach (string message in RoseVaseMessages.Describe(issues & ~RoseVaseIssues.RulesNotLoaded))
            {
                EditorGUILayout.HelpBox(message, MessageType.Warning);
            }

            foreach (string message in RoseVaseMessages.Describe(issues & RoseVaseIssues.RulesNotLoaded))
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