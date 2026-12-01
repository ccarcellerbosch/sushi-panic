using System;
using System.IO;
using SushiPanic.Domain.Board;
using SushiPanic.Game.Board;
using SushiPanic.Game.CameraControl;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.Platform;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Renders the camera at the Xiaomi 13T Pro's portrait resolution (default zoom, fully zoomed out, and a full
    /// board of sample dishes) and logs the board cell size in millimetres on that screen, so visual changes can be
    /// checked without a device.
    /// Menu: Sushi Panic/Debug/Capture Framing. Batchmode: -executeMethod SushiPanic.Editor.FramingCapture.CaptureBatch
    /// </summary>
    public static class FramingCapture
    {
        private const int DeviceWidth = 1220;
        private const int DeviceHeight = 2712;
        private const float DeviceDpi = 446f;
        private const int CaptureDownscale = 2;
        private const string OutputFolder = "Logs/framing";

        [MenuItem("Sushi Panic/Debug/Capture Framing")]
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
            var target = new RenderTexture(DeviceWidth / CaptureDownscale, DeviceHeight / CaptureDownscale, 24);

            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)DeviceWidth / DeviceHeight;
                rig.Initialize(camera, board.Center);
                CaptureView(camera, board, target, "default");

                var screenCenter = new Vector2(target.width * 0.5f, target.height * 0.5f);
                rig.ZoomAt(rig.Size / rig.Framing.MaxSize, screenCenter);
                CaptureView(camera, board, target, "zoomed_out");

                rig.Initialize(camera, board.Center);
                PlaceSampleDishes(board, camera);
                CaptureView(camera, board, target, "full_board");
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

        // Every level of both chains, as a busy board would look, to check that levels stay readable on the cells.
        private static void PlaceSampleDishes(BoardGrid board, Camera camera)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<ItemView>(ItemPrefabBuilder.PrefabPath);
            var dishes = AssetDatabase.LoadAssetAtPath<DishCatalogue>(GameplayBuilder.DishCataloguePath);
            var feel = new ItemFeel();
            int cells = board.Columns * board.Rows;
            for (int cell = 0; cell < cells; cell++)
            {
                var item = new Item(cell / 3 % 2, cell % 15 + 1);
                ItemView view = Object.Instantiate(prefab);
                view.Setup(feel, Vector3.right, camera.transform.rotation, dragHandler: null, onRetired: null);
                view.Show(item, dishes.Mesh(item.Chain), dishes.Material(item));
                view.AssignCell(cell, board.GetCellCenter(cell));
                view.PlaceAtHome();
            }
        }

        private static void CaptureView(Camera camera, BoardGrid board, RenderTexture target, string name)
        {
            string path = $"{OutputFolder}/{name}.png";
            RenderToPng(camera, target, path);

            var deviceScreen = new Vector2(DeviceWidth, DeviceHeight);
            Vector2 cell = BoardScreenMetrics.MeasureCellPixels(camera, board, deviceScreen);
            Vector2 boardSize = BoardScreenMetrics.MeasureBoardPixels(camera, board, deviceScreen);
            float cellWidth = ScreenDensity.PixelsToMillimetres(cell.x, DeviceDpi);
            float cellHeight = ScreenDensity.PixelsToMillimetres(cell.y, DeviceDpi);
            float boardShare = boardSize.x / DeviceWidth;
            Debug.Log(FormattableString.Invariant(
                $"[FramingCapture] {name}: cell {cellWidth:F1} x {cellHeight:F1} mm (bounding box), board {boardShare:P0} of screen width -> {path}"));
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
    }
}
