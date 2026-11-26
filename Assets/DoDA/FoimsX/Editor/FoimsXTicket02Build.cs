using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DoDA.FoimsX.EditorTools
{
    // Ticket 02 only: builds Assets/Scenes/TestRoom.unity as a Windows x64 Mono player.
    // Does not change EditorBuildSettings, SampleScene or any project setting.
    public static class FoimsXTicket02Build
    {
        private const string ScenePath = "Assets/Scenes/TestRoom.unity";
        private const string OutRoot = @"E:\Dev\Unity-DoDA-builds\ticket02";
        private const string ExeName = "Unity-DoDA-Ticket02.exe";

        [MenuItem("DoDA/Build Ticket 02 Windows x64 Mono")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("T02BUILD_BLOCKED stop Play Mode first"); return; }
            if (!File.Exists(ScenePath)) { Debug.LogError("T02BUILD_BLOCKED missing " + ScenePath); return; }
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            {
                if (EditorSceneManager.GetSceneAt(i).isDirty) { Debug.LogError("T02BUILD_BLOCKED unsaved scene changes; save first"); return; }
            }

            ScriptingImplementation backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
            Debug.Log("T02BUILD_BACKEND Standalone scripting backend = " + backend);
            if (backend != ScriptingImplementation.Mono2x) { Debug.LogError("T02BUILD_BLOCKED backend is not Mono2x; no setting was changed"); return; }

            string dir = Path.Combine(OutRoot, DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(dir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(dir, ExeName),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            string line = "result=" + s.result + " errors=" + s.totalErrors + " warnings=" + s.totalWarnings
                + " bytes=" + s.totalSize + " seconds=" + s.totalTime.TotalSeconds.ToString("F1") + " path=" + s.outputPath;
            File.WriteAllText(Path.Combine(dir, "build-summary.txt"),
                "Unity " + Application.unityVersion + Environment.NewLine +
                "Scene " + ScenePath + Environment.NewLine +
                "Backend " + backend + Environment.NewLine + line + Environment.NewLine);
            if (s.result == BuildResult.Succeeded) Debug.Log("T02BUILD_RESULT " + line);
            else Debug.LogError("T02BUILD_RESULT " + line);
        }
    }
}
