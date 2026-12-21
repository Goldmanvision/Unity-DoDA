using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DoDA.TestRoom.EditorTools
{
    /// <summary>
    /// Builds Assets/Scenes/TestRoom.unity. Refuses to run if the scene already exists. Never touches
    /// SampleScene.
    /// </summary>
    public static class TestRoomSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/TestRoom.unity";
        private const string MatDir = "Assets/DoDA/TestRoom/Materials";

        /// <summary>
        /// The menu command DoDA, Build Test Room Scene. It stops with an error when the scene file already
        /// exists.
        /// </summary>
        [MenuItem("DoDA/Build Test Room Scene")]
        public static void Build()
        {
            if (File.Exists(ScenePath)) { Fail("Scene already exists: " + ScenePath); return; }
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory(MatDir);
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material floorMat = Mat("TR_Floor", new Color(0.35f, 0.35f, 0.38f));
            Material wallMat = Mat("TR_Wall", new Color(0.70f, 0.70f, 0.72f));
            Material red = Mat("TR_Red", new Color(0.85f, 0.15f, 0.15f));
            Material green = Mat("TR_Green", new Color(0.15f, 0.75f, 0.25f));
            Material blue = Mat("TR_Blue", new Color(0.15f, 0.3f, 0.85f));
            Material yellow = Mat("TR_Yellow", new Color(0.9f, 0.8f, 0.15f));
            Material magenta = Mat("TR_Magenta", new Color(0.8f, 0.2f, 0.8f));

            var room = new GameObject("TestRoom").transform;
            Prim(PrimitiveType.Cube, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(20f, 0.2f, 20f), floorMat, room);
            Prim(PrimitiveType.Cube, "Wall_North", new Vector3(0f, 1.5f, 10.25f), new Vector3(21f, 3f, 0.5f), wallMat, room);
            Prim(PrimitiveType.Cube, "Wall_South", new Vector3(0f, 1.5f, -10.25f), new Vector3(21f, 3f, 0.5f), wallMat, room);
            Prim(PrimitiveType.Cube, "Wall_East", new Vector3(10.25f, 1.5f, 0f), new Vector3(0.5f, 3f, 20f), wallMat, room);
            Prim(PrimitiveType.Cube, "Wall_West", new Vector3(-10.25f, 1.5f, 0f), new Vector3(0.5f, 3f, 20f), wallMat, room);
            Prim(PrimitiveType.Cube, "Landmark_Red", new Vector3(-6f, 0.5f, 6f), Vector3.one, red, room);
            Prim(PrimitiveType.Sphere, "Landmark_Green", new Vector3(6f, 0.75f, 6f), new Vector3(1.5f, 1.5f, 1.5f), green, room);
            Prim(PrimitiveType.Cylinder, "Landmark_Blue", new Vector3(-6f, 1f, -2f), Vector3.one, blue, room);
            Prim(PrimitiveType.Cube, "Landmark_Yellow", new Vector3(6f, 1.5f, -2f), new Vector3(1f, 3f, 1f), yellow, room);
            Prim(PrimitiveType.Cube, "Landmark_Magenta", new Vector3(0f, 0.5f, 7f), Vector3.one, magenta, room);

            var spawn = new GameObject("SpawnPoint");
            spawn.transform.position = new Vector3(0f, 0f, -7f);

            var player = new GameObject("Player");
            player.transform.position = spawn.transform.position;
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.10f, 0.14f);
            cam.fieldOfView = 70f;
            camGo.AddComponent<AudioListener>();

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);

            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var boundsGo = new GameObject("ReticleBounds", typeof(RectTransform), typeof(Image));
            boundsGo.transform.SetParent(canvasGo.transform, false);
            var boundsRt = boundsGo.GetComponent<RectTransform>();
            boundsRt.anchorMin = new Vector2(0.2f, 0.2f);
            boundsRt.anchorMax = new Vector2(0.8f, 0.8f);
            boundsRt.offsetMin = Vector2.zero;
            boundsRt.offsetMax = Vector2.zero;
            var boundsImg = boundsGo.GetComponent<Image>();
            boundsImg.color = new Color(1f, 1f, 1f, 0.08f);
            boundsImg.raycastTarget = false;

            var reticleGo = new GameObject("Reticle", typeof(RectTransform), typeof(Image));
            reticleGo.transform.SetParent(boundsGo.transform, false);
            var reticleRt = reticleGo.GetComponent<RectTransform>();
            reticleRt.anchorMin = new Vector2(0.5f, 0.5f);
            reticleRt.anchorMax = new Vector2(0.5f, 0.5f);
            reticleRt.pivot = new Vector2(0.5f, 0.5f);
            reticleRt.sizeDelta = new Vector2(16f, 16f);
            reticleRt.anchoredPosition = Vector2.zero;
            var reticleImg = reticleGo.GetComponent<Image>();
            reticleImg.color = new Color(1f, 0.25f, 0.25f, 1f);
            reticleImg.raycastTarget = false;

            var labelGo = new GameObject("ModeLabel", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(canvasGo.transform, false);
            var labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = new Vector2(0f, 1f);
            labelRt.anchorMax = new Vector2(0f, 1f);
            labelRt.pivot = new Vector2(0f, 1f);
            labelRt.anchoredPosition = new Vector2(12f, -12f);
            labelRt.sizeDelta = new Vector2(700f, 40f);
            var label = labelGo.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 24;
            label.color = Color.white;
            label.raycastTarget = false;
            label.text = "FIELD MODE";

            var systems = new GameObject("TestRoomSystems");
            var router = systems.AddComponent<FieldInputRouter>();
            var aim = systems.AddComponent<ReticleAim>();
            var mover = player.AddComponent<TestRoomPlayerMover>();

            SetRef(router, "modeLabel", label);
            SetRef(mover, "input", router);
            SetRef(mover, "spawnPoint", spawn.transform);
            SetRef(aim, "input", router);
            SetRef(aim, "reticle", reticleRt);
            SetRef(aim, "bounds", boundsRt);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("TESTROOM_BUILD_OK " + ScenePath);
        }

        private static void Fail(string message)
        {
            Debug.LogError("TESTROOM_BUILD_FAILED " + message);
            if (Application.isBatchMode) EditorApplication.Exit(2);
        }

        private static void SetRef(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null) { Debug.LogError("TESTROOM_BUILD_FAILED missing property " + property); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material Mat(string name, Color color)
        {
            string path = MatDir + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static GameObject Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Transform parent)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }
    }
}
