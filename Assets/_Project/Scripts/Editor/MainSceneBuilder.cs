using System;
using System.IO;
using SushiPanic.Game;
using SushiPanic.Game.Board;
using SushiPanic.Game.CameraControl;
using SushiPanic.Game.Debugging;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.Greybox;
using SushiPanic.Game.Interaction;
using SushiPanic.Game.Rules;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static SushiPanic.Editor.GreyboxPrimitives;
using Object = UnityEngine.Object;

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

        private const string RulesSettingsPath ="Assets/_Project/Settings/RulesSettings.asset";
        private const string GestureSettingsPath = "Assets/_Project/Settings/GestureSettings.asset";
        private const int BoardCells = 6;
        private const float CellSize = 0.6f;
        private const float BoardSurfaceHeight = 0.3f;
        private const float TileThickness = 0.05f;
        private const float WallHeight = 2.4f;
        private const float WallThickness = 0.2f;
        private const float DoorwayMinZ = 2.4f;
        private const float DoorwayMaxZ = 3.6f;
        private const float TokenDiameter = 0.44f;

        private static readonly Vector3 BoardOrigin = new Vector3(-1.8f, BoardSurfaceHeight, -4.2f);
        private static readonly Vector2 FloorSize = new Vector2(7.2f, 9.6f);
        private static readonly Color NightBackground = new Color32(20, 26, 46, 255);

        [MenuItem("Sushi Panic/Scene/Rebuild Main Scene")]
        public static void Rebuild()
        {
            ProjectSetup.EnsureInteractableLayer();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var palette = new GreyboxPalette();

            ConfigureLighting();
            Camera camera = CreateCamera();
            var cameraRig = new GameObject("Camera Rig").AddComponent<CameraRig>();
            CreateKeyLight();

            CreateEnvironment(palette);
            BoardGrid board = CreateBoard(palette);
            CreateStations(palette);
            CreateSellBin(palette);
            DragTestToken[] tokens = CreateTestTokens(board, palette);
            CreateDiningArea(palette);

            EventSystem eventSystem = CreateEventSystem();
            var pointerInput = new GameObject("Pointer Input").AddComponent<PointerInput>();
            var debugHud = new GameObject("Debug HUD").AddComponent<DebugHud>();
            var gestureSettings = EditorAssets.GetOrCreateAsset<GestureSettings>(GestureSettingsPath);
            var rulesSettings = EditorAssets.GetOrCreateAsset<RulesSettings>(RulesSettingsPath);

            var bootstrap = new GameObject("GameBootstrap").AddComponent<GameBootstrap>();
            var serialized = new SerializedObject(bootstrap);
            SetReference(serialized, "_rules", rulesSettings);
            SetReference(serialized, "_camera", camera);
            SetReference(serialized, "_cameraRig", cameraRig);
            SetReference(serialized, "_pointerInput", pointerInput);
            SetReference(serialized, "_eventSystem", eventSystem);
            SetReference(serialized, "_board", board);
            SetReference(serialized, "_gestureSettings", gestureSettings);
            SetReference(serialized, "_debugHud", debugHud);
            SetReferences(serialized, "_testTokens", tokens);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Pose the camera in edit mode too, so the Scene and Game views match what the player sees.
            cameraRig.Initialize(camera, board.Center);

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

        private static void CreateEnvironment(GreyboxPalette palette)
        {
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
            float frontLength = DoorwayMinZ + halfZ;
            float backLength = halfZ - DoorwayMaxZ;
            Box("Right Wall", root, new Vector3(rightX, wallY, -halfZ + frontLength * 0.5f),
                new Vector3(WallThickness, WallHeight, frontLength), palette.Wall);
            Box("Right Wall (Back)", root, new Vector3(rightX, wallY, DoorwayMaxZ + backLength * 0.5f),
                new Vector3(WallThickness, WallHeight, backLength), palette.Wall);
            Box("Doorway Lintel", root, new Vector3(rightX, WallHeight - 0.25f, (DoorwayMinZ + DoorwayMaxZ) * 0.5f),
                new Vector3(WallThickness, 0.5f, DoorwayMaxZ - DoorwayMinZ), palette.Wall);
        }

        private static BoardGrid CreateBoard(GreyboxPalette palette)
        {
            float boardSize = BoardCells * CellSize;
            Vector3 boardCenter = BoardOrigin + new Vector3(boardSize * 0.5f, 0f, boardSize * 0.5f);
            float counterHeight = BoardSurfaceHeight - TileThickness;

            Box("Board Counter", null, new Vector3(boardCenter.x, counterHeight * 0.5f, boardCenter.z),
                new Vector3(boardSize + 0.3f, counterHeight, boardSize + 0.3f), palette.BoardFrame);

            var board = new GameObject("Board").AddComponent<BoardGrid>();
            board.transform.position = BoardOrigin;
            board.Configure(BoardCells, BoardCells, CellSize);

            for (int x = 0; x < BoardCells; x++)
            {
                for (int z = 0; z < BoardCells; z++)
                {
                    Material material = (x + z) % 2 == 0 ? palette.TileLight : palette.TileDark;
                    Box($"Cell {x},{z}", board.transform,
                        new Vector3((x + 0.5f) * CellSize, -TileThickness * 0.5f, (z + 0.5f) * CellSize),
                        new Vector3(CellSize - 0.04f, TileThickness, CellSize - 0.04f), material);
                }
            }

            return board;
        }

        private static void CreateStations(GreyboxPalette palette)
        {
            Transform root = Group("Stations");
            CreateStation("Sushi Station", root, new Vector3(-1f, 0f, 0.25f), palette.SushiStation, palette.Wall);
            CreateStation("Noodle Station", root, new Vector3(1f, 0f, 0.25f), palette.NoodleStation, palette.Wall);
        }

        private static void CreateStation(string name, Transform parent, Vector3 position, Material body, Material roof)
        {
            // Pivot at the base, so the tap squash stays grounded.
            Transform station = Group(name, parent);
            station.localPosition = position;
            station.gameObject.layer = GameLayers.Interactable;
            Box("Body", station, new Vector3(0f, 0.45f, 0f), new Vector3(1f, 0.9f, 0.9f), body);
            Box("Roof", station, new Vector3(0f, 0.98f, 0f), new Vector3(1.15f, 0.16f, 1.05f), roof);

            var collider = station.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.53f, 0f);
            collider.size = new Vector3(1.15f, 1.06f, 1.05f);
            station.gameObject.AddComponent<SquashOnTap>();
        }

        private static void CreateSellBin(GreyboxPalette palette)
        {
            Transform bin = Group("Sell Bin");
            bin.localPosition = new Vector3(2.5f, 0f, -3.7f);
            Cylinder("Body", bin, new Vector3(0f, 0.28f, 0f), 0.6f, 0.56f, palette.SellBin);
        }

        private static DragTestToken[] CreateTestTokens(BoardGrid board, GreyboxPalette palette)
        {
            Vector2Int[] cells = { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(3, 2), new Vector2Int(5, 5) };
            Transform root = Group("Test Tokens (M2)");
            var tokens = new DragTestToken[cells.Length];

            for (int i = 0; i < cells.Length; i++)
            {
                Vector3 position = board.GetCellCenter(cells[i]) + Vector3.up * (TokenDiameter * 0.5f);
                Material material = i % 2 == 0 ? palette.TokenSalmon : palette.TokenCream;
                GameObject token = Create(PrimitiveType.Sphere, $"Token {i}", root, position, Vector3.one * TokenDiameter, material, keepCollider: true);
                token.layer = GameLayers.Interactable;
                tokens[i] = token.AddComponent<DragTestToken>();
            }

            return tokens;
        }

        private static void CreateDiningArea(GreyboxPalette palette)
        {
            Transform root = Group("Dining Area");
            CreateTable("Table A", root, new Vector3(-1.4f, 0f, 2.8f), palette);
            CreateTable("Table B", root, new Vector3(1.4f, 0f, 2.8f), palette);
        }

        private static void CreateTable(string name, Transform parent, Vector3 position, GreyboxPalette palette)
        {
            Transform table = Group(name, parent);
            table.localPosition = position;
            Box("Top", table, new Vector3(0f, 0.7f, 0f), new Vector3(1f, 0.08f, 1f), palette.TableWood);
            Box("Leg", table, new Vector3(0f, 0.33f, 0f), new Vector3(0.16f, 0.66f, 0.16f), palette.TableWood);
            Cylinder("Stool Front", table, new Vector3(0f, 0.22f, -0.8f), 0.44f, 0.44f, palette.Cushion);
            Cylinder("Stool Back", table, new Vector3(0f, 0.22f, 0.8f), 0.44f, 0.44f, palette.Cushion);
        }

        private static EventSystem CreateEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            return go.GetComponent<EventSystem>();
        }

        private static void SetReference(SerializedObject serialized, string field, Object value) =>
            FindProperty(serialized, field).objectReferenceValue = value;

        private static void SetReferences(SerializedObject serialized, string field, Object[] values)
        {
            SerializedProperty property = FindProperty(serialized, field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static SerializedProperty FindProperty(SerializedObject serialized, string field) =>
            serialized.FindProperty(field)
            ?? throw new InvalidOperationException($"{serialized.targetObject.GetType().Name} has no serialized field '{field}'.");
    }
}
