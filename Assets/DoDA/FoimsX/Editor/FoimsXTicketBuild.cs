using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DoDA.FoimsX.EditorTools
{
    /// <summary>The shared build code of the Ticket 02 and Ticket 03 menu entries.</summary>
    /// <remarks>
    /// Builds Assets/Scenes/TestRoom.unity as a Windows x64 Mono player. It does not change EditorBuildSettings, SampleScene or any project setting.
    /// Each entry class passes its own log tag, output folder and exe name. Every log message is the tag followed by the same text as before,
    /// for example T02BUILD_BLOCKED stop Play Mode first.
    /// </remarks>
    internal static class FoimsXTicketBuild
    {
        /// <summary>The scene both builds use.</summary>
        internal const string ScenePath = "Assets/Scenes/TestRoom.unity";

        /// <summary>Runs the build: checks Play Mode, the scene file, unsaved scenes and the Mono2x backend, then builds the player and writes build-summary.txt.</summary>
        /// <param name="tag">The log prefix, for example T02BUILD.</param>
        /// <param name="outRoot">The folder that gets one time-stamped build folder per run.</param>
        /// <param name="exeName">The file name of the player.</param>
        internal static void Run(string tag, string outRoot, string exeName)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError(tag + "_BLOCKED stop Play Mode first"); return; }
            if (!File.Exists(ScenePath)) { Debug.LogError(tag + "_BLOCKED missing " + ScenePath); return; }
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            {
                if (EditorSceneManager.GetSceneAt(i).isDirty) { Debug.LogError(tag + "_BLOCKED unsaved scene changes; save first"); return; }
            }

            ScriptingImplementation backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
            Debug.Log(tag + "_BACKEND Standalone scripting backend = " + backend);
            if (backend != ScriptingImplementation.Mono2x) { Debug.LogError(tag + "_BLOCKED backend is not Mono2x; no setting was changed"); return; }

            string dir = Path.Combine(outRoot, DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(dir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(dir, exeName),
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
            if (s.result == BuildResult.Succeeded) Debug.Log(tag + "_RESULT " + line);
            else Debug.LogError(tag + "_RESULT " + line);
        }
    }
}
