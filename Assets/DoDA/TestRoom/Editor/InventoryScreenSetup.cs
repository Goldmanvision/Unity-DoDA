using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace DoDA.TestRoom.EditorTools
{
    /// <summary>
    /// Ticket 26: adds the temporary inventory screen to the open TestRoom scene (same pattern as the
    /// FOIMS-X overlay setup).
    /// </summary>
    public static class InventoryScreenSetup
    {
        private const string PanelPath = "Assets/DoDA/TestRoom/UI/InventoryPanelSettings.asset";
        private const string UxmlPath = "Assets/DoDA/TestRoom/UI/InventoryScreen.uxml";
        private const string UssPath = "Assets/DoDA/TestRoom/UI/InventoryScreen.uss";

        /// <summary>
        /// The menu command DoDA, Add Inventory Screen to TestRoom. It logs a message and does nothing when the
        /// open scene already has an Inventory Screen.
        /// </summary>
        [MenuItem("DoDA/Add Inventory Screen to TestRoom")]
        public static void Add()
        {
            if (Object.FindFirstObjectByType<InventoryScreenController>() != null)
            {
                Debug.Log("INVENTORY_SETUP the open scene already has an Inventory Screen.");
                return;
            }

            VisualTreeAsset vta = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            StyleSheet uss = AssetDatabase.LoadAssetAtPath<StyleSheet>(UssPath);
            if (vta == null || uss == null)
            {
                Debug.LogError("INVENTORY_SETUP the UXML or USS asset is missing under Assets/DoDA/TestRoom/UI.");
                return;
            }

            PanelSettings ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (ps == null)
            {
                ps = ScriptableObject.CreateInstance<PanelSettings>();
                ps.scaleMode = PanelScaleMode.ConstantPixelSize;
                ps.sortingOrder = 20f;
                ThemeStyleSheet theme = FindDefaultTheme();
                if (theme != null) ps.themeStyleSheet = theme;
                else Debug.LogWarning("INVENTORY_SETUP no default runtime theme found; assign a Theme Style Sheet to InventoryPanelSettings in the Inspector.");
                AssetDatabase.CreateAsset(ps, PanelPath);
                AssetDatabase.SaveAssets();
            }

            GameObject go = new GameObject("InventoryScreen");
            Undo.RegisterCreatedObjectUndo(go, "Add Inventory Screen");
            UIDocument doc = go.AddComponent<UIDocument>();
            doc.panelSettings = ps;
            doc.visualTreeAsset = vta;
            InventoryScreenController ctrl = go.AddComponent<InventoryScreenController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("styleSheet").objectReferenceValue = uss;
            so.FindProperty("router").objectReferenceValue = Object.FindFirstObjectByType<FieldInputRouter>();
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(go.scene);
            Selection.activeGameObject = go;
            Debug.Log("INVENTORY_SETUP added the Inventory Screen to the open scene. Save the scene (Ctrl+S).");
        }

        private static ThemeStyleSheet FindDefaultTheme()
        {
            ThemeStyleSheet first = null;
            foreach (string guid in AssetDatabase.FindAssets("t:ThemeStyleSheet"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ThemeStyleSheet t = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(path);
                if (t == null) continue;
                if (path.Contains("UnityDefaultRuntimeTheme")) return t;
                if (first == null) first = t;
            }

            return first;
        }
    }
}