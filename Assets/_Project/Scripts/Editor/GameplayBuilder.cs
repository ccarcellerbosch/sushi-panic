using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Game;
using SushiPanic.Game.Board;
using SushiPanic.Game.Dining;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.Stations;
using SushiPanic.Game.UI;
using TMPro;
using UnityEngine;
using static SushiPanic.Editor.GreyboxPrimitives;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds what the player plays with: the board, the stations, the sell bin and the views that mirror the domain.
    /// Sizes and positions come from the rules (board size, station outputs), so the scene can't disagree with them.
    /// </summary>
    internal static class GameplayBuilder
    {
        public const string DishCataloguePath = "Assets/_Project/Settings/DishCatalogue.asset";
        private const float CellSize = 0.6f;
        private const float BoardSurfaceHeight = 0.3f;
        private const float BoardFrontZ = -4.2f;
        private const float TileThickness = 0.05f;
        private const float StationRowZ = 0.25f;
        private const float StationLabelHeight = 1.4f;
        private const float StationLabelFontSize = 5.6f;
        private const float PanelSignFontSize = 5f;

        // The roof's front right corner, where the "+" sign that opens the station panel stands.
        private static readonly Vector3 PanelSignPosition = new Vector3(0.42f, 1.32f, -0.32f);
        private static readonly Vector3 PanelSignTouchSize = new Vector3(0.46f, 0.46f, 0.12f);

        private static readonly PrimitiveType[] ChainShapes = { PrimitiveType.Cylinder, PrimitiveType.Sphere };
        private static readonly Color StationLabelColor = new Color32(255, 244, 222, 255);

        /// <summary>A centred board of the rules' size, at the front of the diorama in the thumb zone.</summary>
        public static BoardGrid CreateBoard(GameCatalogue rules, GreyboxPalette palette)
        {
            int columns = rules.BoardColumns;
            int rows = rules.BoardRows;
            float width = columns * CellSize;
            float depth = rows * CellSize;
            var origin = new Vector3(-width * 0.5f, BoardSurfaceHeight, BoardFrontZ);
            float counterHeight = BoardSurfaceHeight - TileThickness;

            Box("Board Counter", null, new Vector3(0f, counterHeight * 0.5f, BoardFrontZ + depth * 0.5f),
                new Vector3(width + 0.3f, counterHeight, depth + 0.3f), palette.BoardFrame);

            var board = new GameObject("Board").AddComponent<BoardGrid>();
            board.transform.position = origin;
            board.Configure(columns, rows, CellSize);

            for (int x = 0; x < columns; x++)
            {
                for (int z = 0; z < rows; z++)
                {
                    Material material = (x + z) % 2 == 0 ? palette.TileLight : palette.TileDark;
                    Box($"Cell {x},{z}", board.transform,
                        new Vector3((x + 0.5f) * CellSize, -TileThickness * 0.5f, (z + 0.5f) * CellSize),
                        new Vector3(CellSize - 0.04f, TileThickness, CellSize - 0.04f), material);
                }
            }

            return board;
        }

        /// <summary>One station per rules entry, standing behind its output point.</summary>
        public static void CreateStations(GameCatalogue rules, BoardGrid board, GreyboxPalette palette, FeelConfig feel, Camera camera,
            StationPanelView panel)
        {
            Material[] bodies = { palette.SushiStation, palette.NoodleStation };
            Transform root = Group("Stations");
            for (int index = 0; index < rules.Stations.Count; index++)
            {
                StationDefinition station = rules.Stations[index];
                float x = board.ToWorld(station.Output).x;
                Transform body = CreateStationBody(ToTitle(station.Id) + " Station", root, new Vector3(x, 0f, StationRowZ),
                    bodies[index % bodies.Length], palette.Wall);

                TextMeshPro charges = CreateWorldLabel(body, StationLabelHeight, camera);
                var view = body.gameObject.AddComponent<StationView>();
                SerializedFields.Set(view, "_station", index);
                SerializedFields.Set(view, "_charges", charges);
                SerializedFields.Set(view, "_panel", panel);
                SerializedFields.Set(view, "_feel", feel);
                SerializedFields.Set(view, "_camera", camera);
                CreatePanelSign(body, index, panel, palette, camera);
            }
        }

        // Tapping the station spawns; this sign, faced to the camera, opens its panel.
        private static void CreatePanelSign(Transform station, int index, StationPanelView panel, GreyboxPalette palette, Camera camera)
        {
            var sign = new GameObject("Panel Sign") { layer = GameLayers.Interactable };
            sign.transform.SetParent(station, false);
            sign.transform.localPosition = PanelSignPosition;
            sign.transform.rotation = camera.transform.rotation;
            sign.AddComponent<BoxCollider>().size = PanelSignTouchSize;

            GameObject disc = Create(PrimitiveType.Cylinder, "Disc", sign.transform, Vector3.zero, new Vector3(0.38f, 0.02f, 0.38f),
                palette.Cushion, keepCollider: false);
            disc.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var labelObject = new GameObject("Plus");
            labelObject.transform.SetParent(sign.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, 0f, -0.03f);
            var label = labelObject.AddComponent<TextMeshPro>();
            label.rectTransform.sizeDelta = new Vector2(0.38f, 0.38f);
            label.fontSize = PanelSignFontSize;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color32(74, 44, 32, 255);
            label.text = "+";

            var button = sign.AddComponent<StationPanelButton>();
            SerializedFields.Set(button, "_station", index);
            SerializedFields.Set(button, "_panel", panel);
        }

        public static SellBinView CreateSellBin(GreyboxPalette palette, FeelConfig feel)
        {
            // Right of the board and inside the default framing, so selling never needs a pan first.
            // Pivot at the base, so it grows from the floor when hovered.
            Transform bin = Group("Sell Bin");
            bin.localPosition = new Vector3(2.45f, 0f, -1.4f);
            Cylinder("Body", bin, new Vector3(0f, 0.28f, 0f), 0.6f, 0.56f, palette.SellBin);

            var view = bin.gameObject.AddComponent<SellBinView>();
            SerializedFields.Set(view, "_body", bin.Find("Body").GetComponent<Renderer>());
            SerializedFields.Set(view, "_feel", feel);
            return view;
        }

        /// <summary>Gives the dish catalogue its greybox looks: a shape per chain and a colour per level.</summary>
        public static DishCatalogue CreateDishCatalogue(GameCatalogue rules)
        {
            var dishes = EditorAssets.GetOrCreateAsset<DishCatalogue>(DishCataloguePath);
            var shapes = new Object[rules.Chains.Count];
            int longestChain = 0;
            for (int chain = 0; chain < shapes.Length; chain++)
            {
                shapes[chain] = GreyboxMeshes.UnitOnBase(ChainShapes[chain % ChainShapes.Length]);
                longestChain = Mathf.Max(longestChain, rules.Chains[chain].LevelCount);
            }

            SerializedFields.SetInEach(dishes, "_chains", "_mesh", shapes);
            SerializedFields.Set(dishes, "_levelMaterials", GreyboxPalette.Levels(longestChain));
            return dishes;
        }

        public static void CreateBoardView(BoardGrid board, SellBinView sellBin, GatePromptView gatePrompt, DiningView dining,
            DishCatalogue dishes, FeelConfig feel, Camera camera, GreyboxPalette palette)
        {
            ItemView itemPrefab = ItemPrefabBuilder.Build(dishes.Mesh(0), dishes.Material(new Item(0, 1)), palette.WantedBadge);

            var view = new GameObject("Board View").AddComponent<BoardView>();
            SerializedFields.Set(view, "_grid", board);
            SerializedFields.Set(view, "_sellBin", sellBin);
            SerializedFields.Set(view, "_gatePrompt", gatePrompt);
            SerializedFields.Set(view, "_dining", dining);
            SerializedFields.Set(view, "_itemPrefab", itemPrefab);
            SerializedFields.Set(view, "_dishes", dishes);
            SerializedFields.Set(view, "_feel", feel);
            SerializedFields.Set(view, "_camera", camera);
        }

        private static Transform CreateStationBody(string name, Transform parent, Vector3 position, Material body, Material roof)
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
            return station;
        }

        private static TextMeshPro CreateWorldLabel(Transform parent, float height, Camera camera)
        {
            var labelObject = new GameObject("Charges");
            labelObject.transform.SetParent(parent, false);
            labelObject.transform.localPosition = new Vector3(0f, height, 0f);
            labelObject.transform.rotation = camera.transform.rotation;

            var label = labelObject.AddComponent<TextMeshPro>();
            label.rectTransform.sizeDelta = new Vector2(1.6f, 0.5f);
            label.fontSize = StationLabelFontSize;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.color = StationLabelColor;
            label.text = "-";
            return label;
        }

        private static string ToTitle(string id) => id.Length == 0 ? id : char.ToUpperInvariant(id[0]) + id.Substring(1);
    }
}
