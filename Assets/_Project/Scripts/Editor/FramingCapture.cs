using System;
using System.IO;
using SushiPanic.Game.Board;
using SushiPanic.Game.CameraControl;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Renders every camera framing at the Xiaomi 13T Pro's portrait aspect and logs how big a board cell is in
    /// millimetres on that screen. Lets the M2 framing decision start from numbers, then be confirmed on device.
    /// Menu: Sushi Panic/Debug/Capture Framings. Batchmode: -executeMethod SushiPanic.Editor.FramingCapture.CaptureBatch
    /// </summary>
    public static class FramingCapture
    {
        private const int DeviceWidth = 1220;
        private const int DeviceHeight = 2712;
        private const float DeviceDpi = 446f;
        private const int CaptureScale = 2;
        private const string OutputFolder = "Logs/framing";

        [MenuItem("Sushi Panic/Debug/Capture Framings")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene(MainSceneBuilder.ScenePath, OpenSceneMode.Single);
            var rig = Object.FindFirstObjectByType<CameraRig>();
            var board = Object.FindFirstObjectByType<BoardGrid>();
            Camera camera = Camera.main;
            if (rig == null || board == null || camera == null)
            {
                throw new InvalidOperationException("Main scene is missing the camera, camera rig or board.");
            }

            Directory.CreateDirectory(OutputFolder);
            var target = new RenderTexture(DeviceWidth / CaptureScale, DeviceHeight / CaptureScale, 24);
            var deviceScreen = new Vector2(DeviceWidth, DeviceHeight);

            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)DeviceWidth / DeviceHeight;
                rig.Initialize(camera, board.Center);

                for (int i = 0; i < rig.FramingCount; i++)
                {
                    rig.SetFraming(i, animate: false);
                    string path = $"{OutputFolder}/{i}_{Sanitize(rig.FramingName)}.png";
                    RenderToPng(camera, target, path);

                    Vector2 cell = BoardScreenMetrics.MeasureCellPixels(camera, board, deviceScreen);
                    Vector2 boardSize = BoardScreenMetrics.MeasureBoardPixels(camera, board, deviceScreen);
                    Debug.Log($"[FramingCapture] {rig.FramingName}: cell " +
                              $"{BoardScreenMetrics.PixelsToMillimetres(cell.x, DeviceDpi):F1} x " +
                              $"{BoardScreenMetrics.PixelsToMillimetres(cell.y, DeviceDpi):F1} mm (bounding box), " +
                              $"board {boardSize.x / DeviceWidth:P0} of screen width -> {path}");
                }
            }
            finally
            {
                camera.targetTexture = null;
                camera.ResetAspect();
                target.Release();
                Object.DestroyImmediate(target);
            }
        }

        /// <summary>Batchmode entry point. Exits with a non-zero code on failure so scripts can detect it.</summary>
        public static void CaptureBatch()
        {
            try
            {
                Capture();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static void RenderToPng(Camera camera, RenderTexture target, string path)
        {
            // The first render of a fresh editor session can miss per-material data: render twice.
            Render(camera, target);
            Render(camera, target);

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, mipChain: false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        private static void Render(Camera camera, RenderTexture target)
        {
            var request = new RenderPipeline.StandardRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request))
            {
                RenderPipeline.SubmitRenderRequest(camera, request);
            }
            else
            {
                camera.Render();
            }
        }

        private static string Sanitize(string name)
        {
            char[] chars = name.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (!char.IsLetterOrDigit(chars[i]))
                {
                    chars[i] = '_';
                }
            }

            return new string(chars);
        }
    }
}
