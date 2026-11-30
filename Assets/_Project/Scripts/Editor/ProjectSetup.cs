using System;
using System.IO;
using SushiPanic.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Applies player, graphics and scene setup in code so it is reviewable and repeatable.
    /// Menu: Sushi Panic/Setup. Batchmode: -executeMethod SushiPanic.Editor.ProjectSetup.RunBatch
    /// </summary>
    public static class ProjectSetup
    {
        public const string MainScenePath = "Assets/_Project/Scenes/Main.unity";

        private const string RenderPipelinePath = "Assets/_Project/Settings/Mobile_RPAsset.asset";
        private const string MaterialsFolder = "Assets/_Project/Materials";
        private const string ApplicationId = "com.criscarceller.sushipanic";

        private static readonly Color NightBackground = new Color32(20, 26, 46, 255);
        private static readonly Color AmbientColor = new Color32(88, 96, 128, 255);
        private static readonly Color KeyLightColor = new Color32(255, 214, 170, 255);
        private static readonly Color StoneColor = new Color32(138, 122, 110, 255);
        private static readonly Color WoodColor = new Color32(200, 105, 58, 255);

        [MenuItem("Sushi Panic/Setup/Apply Project Settings")]
        public static void Apply()
        {
            ApplyPlayerSettings();
            ApplyGraphicsSettings();
            CreateMainSceneIfMissing();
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

        private static void CreateMainSceneIfMissing()
        {
            if (!File.Exists(MainScenePath))
            {
                EnsureFolder(Path.GetDirectoryName(MainScenePath));
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = AmbientColor;

                CreateCamera();
                CreateKeyLight();
                CreateGreybox();
                new GameObject("GameBootstrap", typeof(GameBootstrap));

                if (!EditorSceneManager.SaveScene(scene, MainScenePath))
                {
                    throw new IOException($"Could not save {MainScenePath}.");
                }
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
        }

        private static void CreateCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 7f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = NightBackground;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            go.AddComponent<AudioListener>();

            // Placeholder isometric view. Framing A/B is decided on device in M2.
            go.transform.rotation = Quaternion.Euler(35f, 45f, 0f);
            go.transform.position = go.transform.rotation * new Vector3(0f, 0f, -40f);
        }

        private static void CreateKeyLight()
        {
            var go = new GameObject("Key Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = KeyLightColor;
            light.intensity = 1.3f;
            light.shadows = LightShadows.Soft;
            go.AddComponent<UniversalAdditionalLightData>();
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private static void CreateGreybox()
        {
            Material stone = GetOrCreateMaterial("Greybox_Stone", StoneColor);
            Material wood = GetOrCreateMaterial("Greybox_Wood", WoodColor);

            Transform root = new GameObject("Diorama").transform;
            CreatePrimitive(PrimitiveType.Cylinder, "Base", root, new Vector3(0f, -0.25f, 0f), new Vector3(10f, 0.25f, 10f), stone);
            CreatePrimitive(PrimitiveType.Cube, "Board Placeholder", root, new Vector3(0f, 0.15f, 0f), new Vector3(3.6f, 0.3f, 3.6f), wood);
        }

        private static void CreatePrimitive(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Material GetOrCreateMaterial(string name, Color color)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("URP Lit shader not found.");
            }

            EnsureFolder(MaterialsFolder);
            material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
