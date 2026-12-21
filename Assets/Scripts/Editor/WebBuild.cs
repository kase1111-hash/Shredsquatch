using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shredsquatch.Editor
{
    /// <summary>
    /// Builds the game to run in a web browser (WebGL 2), from the menu (Shredsquatch > Build for Web)
    /// or from the command line:
    ///   Unity -batchmode -quit -projectPath . -buildTarget WebGL
    ///         -executeMethod Shredsquatch.Editor.WebBuild.BuildFromCommandLine [-buildPath Builds/WebGL] [-development]
    /// The files are written uncompressed, so any static web server can serve the folder without
    /// Content-Encoding headers (see the README's "Play in a browser").
    /// </summary>
    public static class WebBuild
    {
        public const string DefaultOutput = "Builds/WebGL";

        [MenuItem("Shredsquatch/Build for Web")]
        private static void BuildFromMenu()
        {
            BuildReport report = Build(DefaultOutput, development: false);
            if (report.summary.result == BuildResult.Succeeded)
                EditorUtility.RevealInFinder(DefaultOutput);
        }

        /// <summary>Entry point for -executeMethod: exits the Editor with 0 when the build succeeds, 1 when it does not.</summary>
        public static void BuildFromCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            string output = ValueAfter(args, "-buildPath") ?? DefaultOutput;
            bool development = args.Contains("-development");
            BuildReport report = Build(output, development);
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        public static BuildReport Build(string output, bool development)
        {
            ApplyWebSettings(development);

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = development ? BuildOptions.Development : BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[WebBuild] {summary.result}: {summary.totalErrors} errors, {summary.totalWarnings} warnings, " +
                      $"{summary.totalSize / (1024f * 1024f):0.0} MB in {summary.totalTime.TotalMinutes:0.0} min, to {Path.GetFullPath(output)}");
            return report;
        }

        /// <summary>
        /// The player settings the web build needs. They are set on every build, so a build never
        /// depends on what was last picked in the Player Settings window. A development build also
        /// names the game's functions and logs every exception with its stack trace.
        /// </summary>
        public static void ApplyWebSettings(bool development)
        {
            // Plain files, named as Unity names them: no server setup, and a page can unpack them itself
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.WebGL.dataCaching = false;
            PlayerSettings.WebGL.template = "APPLICATION:Default";

            // Single-threaded WebAssembly, which every desktop browser runs without special headers
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;

            // Exceptions behave as they do in the Editor: one is logged and the game goes on (the
            // error recovery counts them). With only explicitly thrown exceptions, a null reference
            // anywhere would stop the page instead.
            PlayerSettings.WebGL.exceptionSupport = development
                ? WebGLExceptionSupport.FullWithStacktrace
                : WebGLExceptionSupport.FullWithoutStacktrace;
            PlayerSettings.WebGL.debugSymbolMode = development ? WebGLDebugSymbolMode.Embedded : WebGLDebugSymbolMode.Off;

            // The slope is built as the rider goes, so start with room and grow as needed
            PlayerSettings.WebGL.initialMemorySize = 256;
            PlayerSettings.WebGL.maximumMemorySize = 2048;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;

            NamedBuildTarget web = NamedBuildTarget.WebGL;
            PlayerSettings.SetScriptingBackend(web, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.Low);
            PlayerSettings.SetIl2CppCodeGeneration(web, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetIl2CppCompilerConfiguration(web, Il2CppCompilerConfiguration.Release);

            // WebGL 2 only: URP's linear colour space needs it
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
        }

        private static string ValueAfter(string[] args, string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
