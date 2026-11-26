using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BrawlTCG.EditorTools
{
    /// <summary>
    /// Builds the browser (WebGL) version for itch.io into Builds/Web. Gzip with decompression fallback, so it runs on
    /// hosts that don't send Content-Encoding headers. From batchmode:
    /// Unity.exe -batchmode -quit -nographics -projectPath &lt;proj&gt; -buildTarget WebGL -executeMethod BrawlTCG.EditorTools.WebBuild.Build
    /// </summary>
    static class WebBuild
    {
        const string Output = "Builds/Web";

        [MenuItem("BrawlTCG/Build Web (itch.io)")]
        public static void Build()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;

            if (Directory.Exists(Output)) Directory.Delete(Output, true);
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"Web build {report.summary.result}: {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
