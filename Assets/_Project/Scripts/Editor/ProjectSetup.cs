using System;
using System.IO;
using SushiPanic.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Applies player and graphics settings in code so they are reviewable and repeatable.
    /// Menu: Sushi Panic/Setup. Batchmode: -executeMethod SushiPanic.Editor.ProjectSetup.RunBatch
    /// </summary>
    public static class ProjectSetup
    {
        private const string RenderPipelinePath = "Assets/_Project/Settings/Mobile_RPAsset.asset";
        private const string TagManagerPath = "ProjectSettings/TagManager.asset";
        private const string ApplicationId = "com.criscarceller.sushipanic";

        [MenuItem("Sushi Panic/Setup/Apply Project Settings")]
        public static void Apply()
        {
            ApplyPlayerSettings();
            ApplyGraphicsSettings();
            EnsureInteractableLayer();

            if (File.Exists(MainSceneBuilder.ScenePath))
            {
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainSceneBuilder.ScenePath, true) };
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetup] Project settings applied.");
        }

        /// <summary>Batchmode entry point. Exits with a non-zero code on failure so scripts can detect it.</summary>
        public static void RunBatch()
        {
            try
            {
                Apply();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Names the physics layer that input raycasts target (<see cref="GameLayers.Interactable"/>).</summary>
        public static void EnsureInteractableLayer()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(TagManagerPath);
            if (assets.Length == 0)
            {
                throw new FileNotFoundException("TagManager not found.", TagManagerPath);
            }

            var tagManager = new SerializedObject(assets[0]);
            SerializedProperty layer = tagManager.FindProperty("layers").GetArrayElementAtIndex(GameLayers.Interactable);
            if (layer.stringValue == GameLayers.InteractableName)
            {
                return;
            }

            if (!string.IsNullOrEmpty(layer.stringValue))
            {
                throw new InvalidOperationException(
                    $"Layer {GameLayers.Interactable} is already named '{layer.stringValue}'; GameLayers expects '{GameLayers.InteractableName}'.");
            }

            layer.stringValue = GameLayers.InteractableName;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ApplyPlayerSettings()
        {
            NamedBuildTarget android = NamedBuildTarget.Android;

            PlayerSettings.companyName = "Cris Carceller";
            PlayerSettings.productName = "Sushi Panic";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(android, ApplicationId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, ApplicationId);

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.colorSpace = ColorSpace.Linear;

            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);
            PlayerSettings.stripEngineCode = true;

            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.optimizedFramePacing = true;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
        }

        private static void ApplyGraphicsSettings()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RenderPipelinePath);
            if (pipeline == null)
            {
                throw new FileNotFoundException("URP asset not found.", RenderPipelinePath);
            }

            // MSAA is cheap on tile-based mobile GPUs and keeps edges clean at orthographic angles.
            pipeline.msaaSampleCount = 4;
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
        }
    }
}
