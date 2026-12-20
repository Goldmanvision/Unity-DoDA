using System.IO;
using DoDA.TestRoom;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace DoDA.FoimsX.EditorTools
{
    /// <summary>Adds the FOIMS-X overlay to Assets/Scenes/TestRoom.unity. It does not touch SampleScene.</summary>
    public static class FoimsXOverlaySetup
    {
        private const string ScenePath = "Assets/Scenes/TestRoom.unity";
        private const string PanelPath = "Assets/DoDA/FoimsX/FoimsXPanelSettings.asset";
        private const string UxmlPath = "Assets/DoDA/FoimsX/UI/FoimsXOverlay.uxml";
        private const string UssPath = "Assets/DoDA/FoimsX/UI/FoimsXOverlay.uss";

        /// <summary>
        /// Menu entry DoDA/Add FOIMS-X Overlay to TestRoom: adds the overlay object to the TestRoom scene and saves it.
        /// </summary>
        /// System.Xml.XmlDocument
        [MenuItem("DoDA/Add FOIMS-X Overlay to TestRoom")]
        public static void Add()
        {
            if (!File.Exists(ScenePath)) { Debug.LogError("FOIMSX_SETUP_FAILED missing " + ScenePath); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (Object.FindFirstObjectByType<FoimsXOverlayController>() != null)
            {
                Debug.LogWarning("FOIMSX_SETUP_SKIPPED overlay already present in " + ScenePath);
                return;
            }
            var router = Object.FindFirstObjectByType<FieldInputRouter>();
            if (router == null) { Debug.LogError("FOIMSX_SETUP_FAILED FieldInputRouter not found in scene"); return; }

            var vta = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            var uss = AssetDatabase.LoadAssetAtPath<StyleSheet>(UssPath);
            if (vta == null || uss == null) { Debug.LogError("FOIMSX_SETUP_FAILED UXML or USS asset not imported yet"); return; }

            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (ps == null)
            {
                ps = ScriptableObject.CreateInstance<PanelSettings>();
                ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                ps.referenceResolution = new Vector2Int(1280, 720);
                ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                ps.match = 0.5f;
                ThemeStyleSheet theme = FindDefaultTheme();
                if (theme != null) ps.themeStyleSheet = theme;
                else Debug.LogWarning("FOIMSX_SETUP_WARNING no default runtime theme found; assign a Theme Style Sheet to FoimsXPanelSettings in the Inspector.");
                AssetDatabase.CreateAsset(ps, PanelPath);
            }

            var go = new GameObject("FoimsXOverlay");
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = ps;
            doc.visualTreeAsset = vta;
            var ctrl = go.AddComponent<FoimsXOverlayController>();

            var so = new SerializedObject(ctrl);
            so.FindProperty("router").objectReferenceValue = router;
            so.FindProperty("styleSheet").objectReferenceValue = uss;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("FOIMSX_OVERLAY_ADDED " + ScenePath);
        }

        private static ThemeStyleSheet FindDefaultTheme()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:ThemeStyleSheet"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("UnityDefaultRuntimeTheme"))
                {
                    return AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(path);
                }
            }
            return null;
        }
    }
}
