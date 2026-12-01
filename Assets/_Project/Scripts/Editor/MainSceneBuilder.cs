using System;
using System.IO;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Game;
using SushiPanic.Game.Board;
using SushiPanic.Game.CameraControl;
using SushiPanic.Game.Debugging;
using SushiPanic.Game.Dining;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.Furniture;
using SushiPanic.Game.Interaction;
using SushiPanic.Game.Rules;
using SushiPanic.Game.Save;
using SushiPanic.Game.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static SushiPanic.Editor.GreyboxPrimitives;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the greybox Main scene from code, so the layout is reviewable in a diff and can be rebuilt at will.
    /// Menu: Sushi Panic/Scene/Rebuild Main Scene. Batchmode: -executeMethod SushiPanic.Editor.MainSceneBuilder.RebuildBatch
    /// </summary>
    /// <remarks>
    /// Layout in metres. X runs left to right; Z runs from the front of the diorama (bottom of the screen) to the back.
    /// The board sits at the front in the thumb zone, the stations right behind it, the dining area at the back.
    /// </remarks>
    public static class MainSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Main.unity";

        public const string RulesSettingsPath = "Assets/_Project/Settings/RulesSettings.asset";
        private const string GestureSettingsPath = "Assets/_Project/Settings/GestureSettings.asset";
        private const string FeelConfigPath = "Assets/_Project/Settings/FeelConfig.asset";
        private const float WallHeight = 2.4f;
        private const float WallThickness = 0.2f;
        private const float DoorwayWidth = 1.2f;

        private static readonly Vector2 FloorSize = new Vector2(7.2f, 9.6f);
        private static readonly Color NightBackground = new Color32(20, 26, 46, 255);

        [MenuItem("Sushi Panic/Scene/Rebuild Main Scene")]
        public static void Rebuild()
        {
            ProjectSetup.EnsureInteractableLayer();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var palette = new GreyboxPalette();
            var rulesSettings = EditorAssets.GetOrCreateAsset<RulesSettings>(RulesSettingsPath);
            var gestureSettings = EditorAssets.GetOrCreateAsset<GestureSettings>(GestureSettingsPath);
            var feel = EditorAssets.GetOrCreateAsset<FeelConfig>(FeelConfigPath);
            GameCatalogue rules = rulesSettings.ToCatalogue();

            // Saved with the scene, so the shipped asset holds every field, including ones added since it was created.
            EditorUtility.SetDirty(rulesSettings);

            ConfigureLighting();
            Camera camera = CreateCamera();
            var cameraRig = new GameObject("Camera Rig").AddComponent<CameraRig>();
            CreateKeyLight();

            DiningFloor floor = DiningBuilder.CreateFloor(rules.Floor);
            CreateEnvironment(palette, doorwayZ: floor.CellCenter(rules.Floor.Entrance).z);
            var bubbleLooks = new OrderBubbleBuilder.Looks(palette.Bubble, palette.BubbleReady, palette.Tick, palette.VipTimer, palette.TimerTrack);
            OrderBubble[] bubbles = DiningBuilder.CreateBubbles(rules.TableSlotCount, bubbleLooks);

            BoardGrid board = GameplayBuilder.CreateBoard(rules, palette);

            // Pose the camera now: world labels face it, and the Scene and Game views match what the player sees.
            cameraRig.Initialize(camera, board.Center);

            SellBinView sellBin = GameplayBuilder.CreateSellBin(palette, feel);
            DishCatalogue dishes = GameplayBuilder.CreateDishCatalogue(rules);
            FurnitureCatalogue furniture = FurnitureBuilder.CreateCatalogue(rules, palette, feel);

            // Later siblings draw on top: the panels cover the HUD and the toasts.
            RectTransform ui = UiBuilder.CreateCanvas();
            HudBuilder.BuildCoinCounter(ui, feel);
            FurnitureUiBuilder.HudButtons hudButtons = FurnitureUiBuilder.BuildHudButtons(ui);
            EditModeView editMode = FurnitureUiBuilder.BuildEditBar(ui, hudButtons);
            UiBuilder.BuildUndoToast(ui);
            MessageToastView toast = UiBuilder.BuildMessageToast(ui);
            UiBuilder.BuildNewDishBanner(ui, dishes, feel);
            StationPanelView stationPanel = StationPanelBuilder.Build(ui, dishes, feel);
            FurnitureUiBuilder.BuildShopPanel(ui, hudButtons, rules, furniture, editMode, feel);
            GatePromptView gatePrompt = UiBuilder.BuildGatePrompt(ui, dishes, feel);

            GameplayBuilder.CreateStations(rules, board, palette, feel, camera, stationPanel);

            CustomerView customer = CatPrefabBuilder.Build(palette.Furs[0], palette.CatEyes, palette.Sunglasses);
            DiningView dining = DiningBuilder.CreateView(floor, customer, bubbles, dishes, feel, toast, camera, palette.Furs, palette.FurWhite);
            FurnitureLayoutView furnitureLayout = FurnitureBuilder.CreateLayoutView(floor, furniture, feel, editMode);
            FurnitureUiBuilder.WireEditMode(editMode, furnitureLayout, floor, dining, furniture, toast, camera);
            GameplayBuilder.CreateBoardView(board, sellBin, gatePrompt, dining, dishes, feel, camera, palette);
            new GameObject("Rules Ticker").AddComponent<RulesTicker>();
            var autosave = new GameObject("Autosave").AddComponent<AutosaveDriver>();

            EventSystem eventSystem = CreateEventSystem();
            var pointerInput = new GameObject("Pointer Input").AddComponent<PointerInput>();
            var debugHud = new GameObject("Debug HUD").AddComponent<DebugHud>();

            var bootstrap = new GameObject("GameBootstrap").AddComponent<GameBootstrap>();
            SerializedFields.Set(bootstrap, "_rules", rulesSettings);
            SerializedFields.Set(bootstrap, "_dishes", dishes);
            SerializedFields.Set(bootstrap, "_furniture", furniture);
            SerializedFields.Set(bootstrap, "_autosave", autosave);
            SerializedFields.Set(bootstrap, "_camera", camera);
            SerializedFields.Set(bootstrap, "_cameraRig", cameraRig);
            SerializedFields.Set(bootstrap, "_pointerInput", pointerInput);
            SerializedFields.Set(bootstrap, "_eventSystem", eventSystem);
            SerializedFields.Set(bootstrap, "_board", board);
            SerializedFields.Set(bootstrap, "_gestureSettings", gestureSettings);
            SerializedFields.Set(bootstrap, "_debugHud", debugHud);

            EditorAssets.EnsureFolder(Path.GetDirectoryName(ScenePath));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Could not save {ScenePath}.");
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[MainSceneBuilder] Main scene rebuilt.");
        }

        /// <summary>Batchmode entry point. Exits with a non-zero code on failure so scripts can detect it.</summary>
        public static void RebuildBatch()
        {
            try
            {
                Rebuild();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static void ConfigureLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(112, 120, 164, 255);
            RenderSettings.ambientEquatorColor = new Color32(92, 82, 100, 255);
            RenderSettings.ambientGroundColor = new Color32(40, 36, 50, 255);
        }

        private static Camera CreateCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = NightBackground;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            go.AddComponent<AudioListener>();
            return camera;
        }

        private static void CreateKeyLight()
        {
            var go = new GameObject("Key Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color32(255, 214, 170, 255);
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            go.AddComponent<UniversalAdditionalLightData>();
            go.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
        }

        /// <param name="doorwayZ">Middle of the doorway in the right wall, in front of the floor plan's entrance.</param>
        private static void CreateEnvironment(GreyboxPalette palette, float doorwayZ)
        {
            float doorwayMinZ = doorwayZ - DoorwayWidth * 0.5f;
            float doorwayMaxZ = doorwayZ + DoorwayWidth * 0.5f;
            Transform root = Group("Environment");
            float halfX = FloorSize.x * 0.5f;
            float halfZ = FloorSize.y * 0.5f;
            float wallY = WallHeight * 0.5f;

            Box("Diorama Base", root, new Vector3(0f, -0.3f, 0f), new Vector3(FloorSize.x + 0.8f, 0.5f, FloorSize.y + 0.8f), palette.Base);
            Box("Floor", root, new Vector3(0f, -0.05f, 0f), new Vector3(FloorSize.x, 0.1f, FloorSize.y), palette.Floor);

            // Cut-away: walls only on the far sides (+Z back, +X right), so the camera always sees in.
            Box("Back Wall", root, new Vector3(0f, wallY, halfZ + WallThickness * 0.5f),
                new Vector3(FloorSize.x + WallThickness * 2f, WallHeight, WallThickness), palette.Wall);

            float rightX = halfX + WallThickness * 0.5f;
            float frontLength = doorwayMinZ + halfZ;
            float backLength = halfZ - doorwayMaxZ;
            Box("Right Wall", root, new Vector3(rightX, wallY, -halfZ + frontLength * 0.5f),
                new Vector3(WallThickness, WallHeight, frontLength), palette.Wall);
            Box("Right Wall (Back)", root, new Vector3(rightX, wallY, doorwayMaxZ + backLength * 0.5f),
                new Vector3(WallThickness, WallHeight, backLength), palette.Wall);
            Box("Doorway Lintel", root, new Vector3(rightX, WallHeight - 0.25f, doorwayZ),
                new Vector3(WallThickness, 0.5f, DoorwayWidth), palette.Wall);
        }

        private static EventSystem CreateEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            return go.GetComponent<EventSystem>();
        }
    }
}
