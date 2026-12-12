using DoDA.Data;
using UnityEditor;
using UnityEngine;

namespace DoDA.EditorTools
{
    [CustomEditor(typeof(RoseObject))]
    public class RoseObjectEditor : Editor
    {
        private SerializedProperty targetVaseProp;
        private bool picking;

        private void OnEnable()
        {
            targetVaseProp = serializedObject.FindProperty("targetVase");
        }

        private void OnDisable()
        {
            StopPicking();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(targetVaseProp);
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

        private void DrawMessages()
        {
            RoseObject rose = (RoseObject)target;
            VaseObject vase = rose.TargetVase;
            bool hasTarget = vase != null;
            bool sameScene = !hasTarget || vase.gameObject.scene == rose.gameObject.scene;
            string typeId = hasTarget ? vase.VaseTypeId : string.Empty;

            RoseVaseIssues issues = RoseVaseValidator.Validate(hasTarget, sameScene, typeId, null);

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