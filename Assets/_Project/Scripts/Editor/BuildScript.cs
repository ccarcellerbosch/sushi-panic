using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Android builds from the menu or batchmode:
    /// -buildTarget Android -executeMethod SushiPanic.Editor.BuildScript.BuildAndroidDevelopment
    /// </summary>
    public static class BuildScript
    {
        private const string OutputFolder = "Builds/Android";

        [MenuItem("Sushi Panic/Build/Android (Development)")]
        public static void BuildAndroidDevelopment() => BuildAndroid(development: true);

        [MenuItem("Sushi Panic/Build/Android (Release)")]
        public static void BuildAndroidRelease() => BuildAndroid(development: false);

        private static void BuildAndroid(bool development)
        {
            EditorUserBuildSettings.buildAppBundle = false;

            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            string fileName = development ? "SushiPanic-dev.apk" : "SushiPanic.apk";

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                locationPathName = Path.Combine(OutputFolder, fileName),
                options = development ? BuildOptions.Development : BuildOptions.None,
            };

            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;

            // summary.totalSize counts uncompressed content; the APK file on disk is what ships.
            var apk = new FileInfo(summary.outputPath);
            string apkSize = apk.Exists ? FormattableString.Invariant($"{apk.Length / (1024f * 1024f):F1} MB") : "no file";
            Debug.Log(FormattableString.Invariant($"[BuildScript] {summary.result}: {summary.outputPath} ({apkSize}, {summary.totalTime:mm\\:ss})"));

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
            }
        }
    }
}
