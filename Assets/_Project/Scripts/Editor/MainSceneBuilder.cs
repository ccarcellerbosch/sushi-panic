using System;
using System.IO;
using SushiPanic.Game;
using SushiPanic.Game.Board;
using SushiPanic.Game.CameraControl;
using SushiPanic.Game.Debugging;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.Greybox;
using SushiPanic.Game.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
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

        private const string MaterialsFolder = "Assets/_Project/Materials/Greybox";

        private const int BoardCells = 6;
        private const float CellSize = 0.6f;
        private const float BoardSurfaceHeight = 0.3f;
        private const float WallHeight = 2.4f;
        private const float WallThickness = 0.2f;
        private const float DoorwayMinZ = 2.4f;
        private const float DoorwayMaxZ = 3.6f;

        private static readonly Vector3 BoardOrigin = new Vector3(-1.8f, BoardSurfaceHeight, -4.2f);
        private static readonly Vector2 FloorSize = new Vector2(7.2f, 9.6f);
        private static readonly Color NightBackground = new Color32(20, 26, 46, 255);

        [MenuItem("Sushi Panic/Scene/Rebuild Main Scene")]
        public static void Rebuild()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var palette = new Palette();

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

            CreateEventSystem();
            var inputRouter = new GameObject("Input Router").AddComponent<InputRouter>();
            var debugHud = new GameObject("Debug HUD").AddComponent<DebugHud>();
            var bootstrap = new GameObject("GameBootstrap").AddComponent<GameBootstrap>();
            WireBootstrap(bootstrap, camera, cameraRig, inputRouter, board, tokens, debugHud);

            // Pose the camera in edit mode too, so the Scene and Game views match what the player sees.
            cameraRig.Initialize(camera, board.Center);

            EnsureFolder(Path.GetDirectoryName(ScenePath));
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

        private static void CreateEnvironment(Palette palette)
        {
            Transform root = Group("Environment");
            float halfX = FloorSize.x * 0.5f;
            float halfZ = FloorSize.y * 0.5f;

            Box("Diorama Base", root, new Vector3(0f, -0.3f, 0f), new Vector3(FloorSize.x + 0.8f, 0.5f, FloorSize.y + 0.8f), palette.Base);
            Box("Floor", root, new Vector3(0f, -0.05f, 0f), new Vector3(FloorSize.x, 0.1f, FloorSize.y), palette.Floor);

            // Cut-away: walls only on the far sides (+Z back, +X right), so the camera always sees in.
            float wallY = WallHeight * 0.5f;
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

        private static BoardGrid CreateBoard(Palette palette)
        {
            float boardSize = BoardCells * CellSize;
            Vector3 boardCenter = BoardOrigin + new Vector3(boardSize * 0.5f, 0f, boardSize * 0.5f);
            const float tileThickness = 0.05f;
            float counterHeight = BoardSurfaceHeight - tileThickness;

            Transform counter = Group("Board Counter");
            Box("Counter", counter, new Vector3(boardCenter.x, counterHeight * 0.5f, boardCenter.z),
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
                        new Vector3((x + 0.5f) * CellSize, -tileThickness * 0.5f, (z + 0.5f) * CellSize),
                        new Vector3(CellSize - 0.04f, tileThickness, CellSize - 0.04f), material);
                }
            }

            return board;
        }

        private static void CreateStations(Palette palette)
        {
            Transform root = Group("Stations");
            CreateStation("Sushi Station", root, new Vector3(-1f, 0f, 0.25f), palette.SushiStation, palette);
            CreateStation("Noodle Station", root, new Vector3(1f, 0f, 0.25f), palette.NoodleStation, palette);
        }

        private static void CreateStation(string name, Transform parent, Vector3 position, Material body, Palette palette)
        {
            // Pivot at the base, so the tap squash stays grounded.
            Transform station = Group(name, parent);
            station.localPosition = position;
            Box("Body", station, new Vector3(0f, 0.45f, 0f), new Vector3(1f, 0.9f, 0.9f), body);
            Box("Roof", station, new Vector3(0f, 0.98f, 0f), new Vector3(1.15f, 0.16f, 1.05f), palette.Wall);

            var collider = station.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.53f, 0f);
            collider.size = new Vector3(1.15f, 1.06f, 1.05f);
            station.gameObject.AddComponent<SquashOnTap>();
        }

        private static void CreateSellBin(Palette palette)
        {
            Transform bin = Group("Sell Bin");
            bin.localPosition = new Vector3(2.5f, 0f, -3.7f);
            Cylinder("Body", bin, new Vector3(0f, 0.28f, 0f), 0.6f, 0.56f, palette.SellBin);
        }

        private static DragTestToken[] CreateTestTokens(BoardGrid board, Palette palette)
        {
            Vector2Int[] cells = { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(3, 2), new Vector2Int(5, 5) };
            const float diameter = 0.44f;

            Transform root = Group("Test Tokens (M2)");
            var tokens = new DragTestToken[cells.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                Vector3 position = board.GetCellCenter(cells[i]) + Vector3.up * (diameter * 0.5f);
                Material material = i % 2 == 0 ? palette.TokenSalmon : palette.TokenCream;
                GameObject token = Primitive(PrimitiveType.Sphere, $"Token {i}", root, position, Vector3.one * diameter, material, keepCollider: true);
                tokens[i] = token.AddComponent<DragTestToken>();
            }

            return tokens;
        }

        private static void CreateDiningArea(Palette palette)
        {
            Transform root = Group("Dining Area");
            CreateTable("Table A", root, new Vector3(-1.4f, 0f, 2.8f), palette);
            CreateTable("Table B", root, new Vector3(1.4f, 0f, 2.8f), palette);
        }

        private static void CreateTable(string name, Transform parent, Vector3 position, Palette palette)
        {
            Transform table = Group(name, parent);
            table.localPosition = position;
            Box("Top", table, new Vector3(0f, 0.7f, 0f), new Vector3(1f, 0.08f, 1f), palette.TableWood);
            Box("Leg", table, new Vector3(0f, 0.33f, 0f), new Vector3(0.16f, 0.66f, 0.16f), palette.TableWood);
            Cylinder("Stool Front", table, new Vector3(0f, 0.22f, -0.8f), 0.44f, 0.44f, palette.Cushion);
            Cylinder("Stool Back", table, new Vector3(0f, 0.22f, 0.8f), 0.44f, 0.44f, palette.Cushion);
        }

        private static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private static void WireBootstrap(GameBootstrap bootstrap, Camera camera, CameraRig cameraRig, InputRouter inputRouter,
            BoardGrid board, DragTestToken[] tokens, DebugHud debugHud)
        {
            var serialized = new SerializedObject(bootstrap);
            SetReference(serialized, "_camera", camera);
            SetReference(serialized, "_cameraRig", cameraRig);
            SetReference(serialized, "_inputRouter", inputRouter);
            SetReference(serialized, "_board", board);
            SetReference(serialized, "_debugHud", debugHud);

            SerializedProperty tokensProperty = FindProperty(serialized, "_testTokens");
            tokensProperty.arraySize = tokens.Length;
            for (int i = 0; i < tokens.Length; i++)
            {
                tokensProperty.GetArrayElementAtIndex(i).objectReferenceValue = tokens[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetReference(SerializedObject serialized, string field, Object value) =>
            FindProperty(serialized, field).objectReferenceValue = value;

        private static SerializedProperty FindProperty(SerializedObject serialized, string field) =>
            serialized.FindProperty(field)
            ?? throw new InvalidOperationException($"{serialized.targetObject.GetType().Name} has no serialized field '{field}'.");

        private static Transform Group(string name, Transform parent = null)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static void Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material) =>
            Primitive(PrimitiveType.Cube, name, parent, localPosition, size, material, keepCollider: false);

        private static void Cylinder(string name, Transform parent, Vector3 localPosition, float diameter, float height, Material material) =>
            Primitive(PrimitiveType.Cylinder, name, parent, localPosition, new Vector3(diameter, height * 0.5f, diameter), material, keepCollider: false);

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale,
            Material material, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;

            // Only interactive objects keep colliders, so input raycasts never hit scenery.
            if (!keepCollider)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }

            return go;
        }

        private static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Greybox materials, created on first use and recoloured on every rebuild.</summary>
        private sealed class Palette
        {
            public readonly Material Base = Get("Base", new Color32(74, 68, 84, 255));
            public readonly Material Floor = Get("Floor", new Color32(201, 138, 85, 255));
            public readonly Material Wall = Get("Wall", new Color32(234, 219, 196, 255));
            public readonly Material BoardFrame = Get("BoardFrame", new Color32(200, 85, 58, 255));
            public readonly Material TileLight = Get("TileLight", new Color32(242, 210, 160, 255));
            public readonly Material TileDark = Get("TileDark", new Color32(229, 190, 133, 255));
            public readonly Material SushiStation = Get("SushiStation", new Color32(217, 71, 58, 255));
            public readonly Material NoodleStation = Get("NoodleStation", new Color32(47, 93, 140, 255));
            public readonly Material TableWood = Get("TableWood", new Color32(138, 75, 46, 255));
            public readonly Material Cushion = Get("Cushion", new Color32(232, 178, 58, 255));
            public readonly Material TokenSalmon = Get("TokenSalmon", new Color32(240, 138, 108, 255));
            public readonly Material TokenCream = Get("TokenCream", new Color32(245, 230, 200, 255));
            public readonly Material SellBin = Get("SellBin", new Color32(107, 122, 85, 255));

            private static Material Get(string name, Color color)
            {
                EnsureFolder(MaterialsFolder);
                string path = $"{MaterialsFolder}/GB_{name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                                    ?? throw new InvalidOperationException("URP Lit shader not found.");
                    material = new Material(shader) { name = $"GB_{name}" };
                    AssetDatabase.CreateAsset(material, path);
                }

                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", 0.12f);
                EditorUtility.SetDirty(material);
                return material;
            }
        }
    }
}
