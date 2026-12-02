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
using TutorialKit;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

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
            RoomBuilder.Build(palette, doorwayZ: floor.CellCenter(rules.Floor.Entrance).z);
            var bubbleLooks = new OrderBubbleBuilder.Looks(palette.Bubble, palette.BubbleReady, palette.Tick, palette.VipTimer, palette.TimerTrack);
            OrderBubble[] bubbles = DiningBuilder.CreateBubbles(rules.TableSlotCount, bubbleLooks);

            BoardGrid board = GameplayBuilder.CreateBoard(rules, palette);

            // Pose the camera now: world labels face it, and the Scene and Game views match what the player sees.
            cameraRig.Initialize(camera, board.Center);
            VfxPlayer vfx = VfxBuilder.Create();
            AtmosphereBuilder.CreateVolume();
            AtmosphereBuilder.CreateBackdrop(camera, cameraRig.Framing.MaxSize, palette);

            SellBinView sellBin = GameplayBuilder.CreateSellBin(palette, feel);
            DishCatalogue dishes = GameplayBuilder.CreateDishCatalogue(rules, palette);
            FurnitureCatalogue furniture = FurnitureBuilder.CreateCatalogue(rules, palette, feel);

            // Later siblings draw on top: the panels cover the HUD and the toasts.
            RectTransform ui = UiBuilder.CreateCanvas();
            CoinCounterView coinCounter = HudBuilder.BuildCoinCounter(ui, feel);
            FurnitureUiBuilder.HudButtons hudButtons = FurnitureUiBuilder.BuildHudButtons(ui);
            EditModeView editMode = FurnitureUiBuilder.BuildEditBar(ui, hudButtons);
            UiBuilder.BuildUndoToast(ui);
            MessageToastView toast = UiBuilder.BuildMessageToast(ui);
            NewDishBannerView banner = UiBuilder.BuildNewDishBanner(ui, dishes, feel, vfx, camera);
            CoinFlightView coinFlight = HudBuilder.BuildCoinFlight(ui, coinCounter, banner, feel);
            StationPanelView stationPanel = StationPanelBuilder.Build(ui, dishes, feel);
            ShopPanelView shopPanel = FurnitureUiBuilder.BuildShopPanel(ui, hudButtons, rules, furniture, editMode, feel);
            GatePromptView gatePrompt = UiBuilder.BuildGatePrompt(ui, dishes, feel);
            TutorialOverlay tutorialOverlay = TutorialUiBuilder.BuildOverlay(ui);

            Transform[] stations = GameplayBuilder.CreateStations(rules, board, palette, feel, camera, stationPanel, dishes, vfx);

            Mesh[] coats = CatMeshBuilder.BuildCoats();
            CustomerView customer = CatPrefabBuilder.Build(coats[0], palette.VertexColour, palette.Sunglasses);
            DiningView dining = DiningBuilder.CreateView(floor, customer, bubbles, dishes, feel, vfx, toast, camera, coats,
                coats[CatMeshBuilder.WhiteCoat]);
            FurnitureLayoutView furnitureLayout = FurnitureBuilder.CreateLayoutView(floor, furniture, feel, editMode, vfx);
            FurnitureUiBuilder.WireEditMode(editMode, furnitureLayout, floor, dining, furniture, toast, camera);
            TutorialUiBuilder.CreateTutorial(tutorialOverlay, camera, board, dining, stations, stationPanel, shopPanel, hudButtons,
                editMode, gatePrompt, coinFlight);
            FeedbackDirector feedback = CreateFeedback(vfx, feel);
            HudBuilder.WireCoinFlight(coinFlight, camera, dining, sellBin.transform, feedback);
            GameplayBuilder.CreateBoardView(board, sellBin, gatePrompt, dining, feedback, vfx, dishes, feel, camera, palette);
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
            SerializedFields.Set(bootstrap, "_feedback", feedback);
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
            // Warm and bright inside, as in the mockup: the night stays outside the diorama.
            RenderSettings.ambientSkyColor = new Color32(156, 146, 172, 255);
            RenderSettings.ambientEquatorColor = new Color32(150, 116, 100, 255);
            RenderSettings.ambientGroundColor = new Color32(84, 62, 58, 255);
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
            light.color = new Color32(255, 226, 190, 255);
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;

            // Soft, cosy shadows: they ground the furniture without darkening the room.
            light.shadowStrength = 0.55f;
            go.AddComponent<UniversalAdditionalLightData>();
            go.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
        }

        // Sound and vibration for the feedback matrix (spec §12); the sounds are synthesised on every rebuild.
        private static FeedbackDirector CreateFeedback(VfxPlayer vfx, FeelConfig feel)
        {
            var feedback = new GameObject("Feedback");
            var sounds = feedback.AddComponent<SoundPlayer>();
            SerializedFields.Set(sounds, "_bank", SoundSynth.CreateBank());
            var director = feedback.AddComponent<FeedbackDirector>();
            SerializedFields.Set(director, "_sounds", sounds);
            SerializedFields.Set(director, "_vfx", vfx);
            SerializedFields.Set(director, "_feel", feel);
            return director;
        }

        private static EventSystem CreateEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            return go.GetComponent<EventSystem>();
        }
    }
}
