using System;
using System.Collections.Generic;
using System.IO;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Orders;
using SushiPanic.Game.Board;
using SushiPanic.Game.CameraControl;
using SushiPanic.Game.Dining;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.Platform;
using SushiPanic.Game.Rules;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Renders the camera at the Xiaomi 13T Pro's portrait resolution (default zoom, fully zoomed out, and a full
    /// board of sample dishes with a customer at every table) and logs the board cell size in millimetres on that
    /// screen, so visual changes can be checked without a device.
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
                PlaceSampleCustomers(camera);
                CaptureView(camera, board, target, "full_board");
            }
            finally
            {
                camera.targetTexture = null;
                camera.ResetAspect();
                target.Release();
                Object.DestroyImmediate(target);

                // Reload the saved scene, so the sample dishes and customers never stay in an open Editor, where a
                // save would keep them.
                EditorSceneManager.OpenScene(MainSceneBuilder.ScenePath, OpenSceneMode.Single);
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

        // Seated customers at every table and their order: a VIP at the first, a pair at the next with one dish ready.
        private static void PlaceSampleCustomers(Camera camera)
        {
            var floor = Object.FindFirstObjectByType<DiningFloor>();
            var prefab = AssetDatabase.LoadAssetAtPath<CustomerView>(CatPrefabBuilder.PrefabPath);
            var dishes = AssetDatabase.LoadAssetAtPath<DishCatalogue>(GameplayBuilder.DishCataloguePath);
            GameCatalogue rules = AssetDatabase.LoadAssetAtPath<RulesSettings>(MainSceneBuilder.RulesSettingsPath).ToCatalogue();
            var palette = new GreyboxPalette();
            var seat = new List<Vector3>(1);

            for (int table = 0; table < rules.Floor.Tables.Count; table++)
            {
                TableDefinition definition = rules.Floor.Tables[table];

                // A VIP at the first table; a pair at the next, with the first dish ready on the board.
                Order order = table % 2 == 0
                    ? Order.Vip(new Item(0, 2), 51, TimeSpan.FromSeconds(45))
                    : Order.Pair(new Item(1, 3), new Item(0, 4), 131);

                OrderBubble bubble = GameObject.Find($"Dining Area/Table {table}").GetComponentInChildren<OrderBubble>(includeInactive: true);
                bubble.Setup(table, onTapped: null, camera.transform.rotation);
                bubble.Show(order, dishes);
                bubble.SetDishReady(0, isReady: true);
                bubble.SetTimeLeft(0.6f);

                for (int dish = 0; dish < order.Count; dish++)
                {
                    // Like the game: a VIP takes the last seat, facing the player.
                    int seatIndex = order.IsVip ? definition.Seats.Count - 1 : dish;
                    Vector3 seatCenter = floor.CellCenter(definition.Seats[seatIndex]);
                    Vector3 toTable = floor.AreaCenter(definition.Footprint) - seatCenter;
                    seat.Clear();
                    seat.Add(seatCenter + Vector3.up * DiningBuilder.StoolHeight);

                    CustomerView customer = Object.Instantiate(prefab);
                    customer.Setup(new CatFeel(), maxWaypoints: 1, onSeated: null, onDoneEating: null, onGone: null);
                    Material fur = order.IsVip ? palette.FurWhite : palette.Furs[(table * 2 + dish) % palette.Furs.Length];
                    customer.Arrive(table, seatIndex, order.IsVip, fur, seat, Mathf.Atan2(toTable.x, toTable.z) * Mathf.Rad2Deg,
                        startDelaySeconds: 0f);
                }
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
