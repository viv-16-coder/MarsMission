// AI-assisted: Claude Code
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MarsMission.EditorTools
{
    /// <summary>Tools > Build Web: builds the single scene to Builds/Web as an uncompressed WebGL player (itch.io friendly).</summary>
    public static class WebBuild
    {
        private const string ScenePath = "Assets/01_design.unity";
        private const string OutputPath = "Builds/Web";

        [MenuItem("Tools/Build Web")]
        public static void Build()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log("[MarsMission] Web build finished: " + OutputPath + " (" + (report.summary.totalSize / (1024 * 1024)) + " MB)");
            else
                Debug.LogError("[MarsMission] Web build failed: " + report.summary.result);
        }
    }
}
