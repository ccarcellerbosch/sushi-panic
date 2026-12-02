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
        // Above the chef's hat, a little behind the counter's middle, so it never covers the chef's face.
        private static readonly Vector3 BadgePosition = new Vector3(0f, 2.05f, 0.45f);
        private const float BadgeScale = 1.25f;
        private const float BadgeFontSize = 2.2f;
        private const float BadgeIconScale = 0.42f;
        private const float RingSize = 0.3f;
        private const float CounterTop = 0.8f;
        private const float ChefScale = 1.15f;
        private static readonly int[] ChefCoats = { CatMeshBuilder.CalicoCoat, CatMeshBuilder.GreyCoat };

        // The chef stands on a step behind the counter, so the player sees it above the top, as in the mockup.
        private static readonly Vector3 ChefPosition = new Vector3(0.05f, 0.42f, 0.48f);
        private const float PanelSignFontSize = 5f;

        // The roof's front right corner, where the "+" sign that opens the station panel stands.
        private static readonly Vector3 PanelSignPosition = new Vector3(0.44f, 1.12f, -0.36f);
        private static readonly Vector3 PanelSignTouchSize = new Vector3(0.46f, 0.46f, 0.12f);

        private static readonly Color BadgeTextColor = new Color32(74, 44, 32, 255);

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

            // Thirty-six tiles, one draw call.
            MeshBaker.Bake(board.transform, "BoardTiles", palette);
            return board;
        }

        /// <summary>One station per rules entry, standing behind its output point.</summary>
        /// <returns>The stations, in rules order.</returns>
        public static Transform[] CreateStations(GameCatalogue rules, BoardGrid board, GreyboxPalette palette, FeelConfig feel, Camera camera,
            StationPanelView panel, DishCatalogue dishes, VfxPlayer vfx)
        {
            var stations = new Transform[rules.Stations.Count];
            Material[] bodies = { palette.SushiStation, palette.NoodleStation };
            Transform root = Group("Stations");
            for (int index = 0; index < rules.Stations.Count; index++)
            {
                StationDefinition station = rules.Stations[index];
                float x = board.ToWorld(station.Output).x;
                Transform body = CreateStationBody(ToTitle(station.Id) + " Station", root, new Vector3(x, 0f, StationRowZ),
                    bodies[index % bodies.Length], palette);
                // Every counter has its chef, who works while the station charges, so it stays out of the bake.
                Transform chef = CatPrefabBuilder.BuildChef(body, ChefPosition, ChefScale,
                    CatMeshBuilder.BuildChef(ChefCoats[index % ChefCoats.Length]), palette.VertexColour);
                if (index == 0)
                {
                    DressSushiCounter(body, palette);
                }
                else
                {
                    DressNoodleCounter(body, palette);
                }

                Badge badge = CreateBadge(body, camera, dishes.Model(new Item(station.Chain, 1)), dishes.DishMaterial, palette);
                var view = body.gameObject.AddComponent<StationView>();
                SerializedFields.Set(view, "_station", index);
                SerializedFields.Set(view, "_charges", badge.Count);
                SerializedFields.Set(view, "_chargeBar", badge.Bar);
                SerializedFields.Set(view, "_chargeFill", badge.Fill);
                SerializedFields.Set(view, "_progressRing", badge.Ring);
                SerializedFields.Set(view, "_panel", panel);
                SerializedFields.Set(view, "_feel", feel);
                SerializedFields.Set(view, "_camera", camera);
                SerializedFields.Set(view, "_vfx", vfx);
                Transform sign = CreatePanelSign(body, index, panel, palette, camera);

                WithoutShadows(badge.Root);
                WithoutShadows(sign);

                // Counter, props and chef in one mesh; the badge and the sign stay apart, since views drive them.
                SerializedFields.Set(view, "_chef", chef);
                MeshBaker.Bake(body, $"Station_{station.Id}", palette, badge.Root, sign, chef);
                stations[index] = body;
            }

            return stations;
        }

        // Tapping the station spawns; this sign, faced to the camera, opens its panel.
        private static Transform CreatePanelSign(Transform station, int index, StationPanelView panel, GreyboxPalette palette, Camera camera)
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
            return sign.transform;
        }

        public static SellBinView CreateSellBin(GreyboxPalette palette, FeelConfig feel)
        {
            // Right of the board and inside the default framing, so selling never needs a pan first.
            // Pivot at the base, so it grows from the floor when hovered.
            Transform bin = Group("Sell Bin");
            bin.localPosition = new Vector3(2.45f, 0f, -1.4f);
            // A wooden tub with two dark hoops, warmer than a bin, as everything in the mockup's room.
            Cylinder("Body", bin, new Vector3(0f, 0.28f, 0f), 0.6f, 0.56f, palette.LightWood);
            Cylinder("Hoop Low", bin, new Vector3(0f, 0.12f, 0f), 0.62f, 0.05f, palette.DarkWood);
            Cylinder("Hoop High", bin, new Vector3(0f, 0.44f, 0f), 0.62f, 0.05f, palette.DarkWood);
            Cylinder("Inside", bin, new Vector3(0f, 0.555f, 0f), 0.5f, 0.012f, palette.DarkWood);

            MeshBaker.Bake(bin, "SellBin", palette);
            var view = bin.gameObject.AddComponent<SellBinView>();
            SerializedFields.Set(view, "_body", bin.GetComponentInChildren<Renderer>());
            SerializedFields.Set(view, "_feel", feel);
            return view;
        }

        /// <summary>Gives the dish catalogue its looks: the dish models of each chain, their material, a colour per level.</summary>
        public static DishCatalogue CreateDishCatalogue(GameCatalogue rules, GreyboxPalette palette)
        {
            var dishes = EditorAssets.GetOrCreateAsset<DishCatalogue>(DishCataloguePath);
            var models = new Object[rules.Chains.Count][];
            int longestChain = 0;
            for (int chain = 0; chain < models.Length; chain++)
            {
                models[chain] = DishMeshBuilder.Build(chain);
                longestChain = Mathf.Max(longestChain, rules.Chains[chain].LevelCount);
            }

            SerializedFields.SetInEach(dishes, "_chains", "_models", models);
            SerializedFields.Set(dishes, "_dishMaterial", palette.VertexColour);
            SerializedFields.Set(dishes, "_levelColors", GreyboxPalette.LevelColors(longestChain));
            return dishes;
        }

        public static void CreateBoardView(BoardGrid board, SellBinView sellBin, GatePromptView gatePrompt, DiningView dining,
            FeedbackDirector feedback, VfxPlayer vfx, DishCatalogue dishes, FeelConfig feel, Camera camera, GreyboxPalette palette)
        {
            ItemView itemPrefab = ItemPrefabBuilder.Build(dishes.Model(new Item(0, 1)), dishes.DishMaterial, palette.WantedBadge);

            var view = new GameObject("Board View").AddComponent<BoardView>();
            SerializedFields.Set(view, "_grid", board);
            SerializedFields.Set(view, "_sellBin", sellBin);
            SerializedFields.Set(view, "_gatePrompt", gatePrompt);
            SerializedFields.Set(view, "_feedback", feedback);
            SerializedFields.Set(view, "_vfx", vfx);
            SerializedFields.Set(view, "_dining", dining);
            SerializedFields.Set(view, "_itemPrefab", itemPrefab);
            SerializedFields.Set(view, "_dishes", dishes);
            SerializedFields.Set(view, "_feel", feel);
            SerializedFields.Set(view, "_camera", camera);
        }

        // A counter: dark plinth, coloured body, cream top, as in the mockup. Pivot at the base, so the tap squash
        // stays grounded.
        private static Transform CreateStationBody(string name, Transform parent, Vector3 position, Material body, GreyboxPalette palette)
        {
            Transform station = Group(name, parent);
            station.localPosition = position;
            station.gameObject.layer = GameLayers.Interactable;
            Box("Plinth", station, new Vector3(0f, 0.04f, 0f), new Vector3(0.96f, 0.08f, 0.78f), palette.DarkWood);
            Box("Body", station, new Vector3(0f, 0.41f, 0f), new Vector3(0.94f, 0.66f, 0.76f), body);
            Box("Top", station, new Vector3(0f, CounterTop - 0.05f, 0f), new Vector3(1.06f, 0.1f, 0.88f), palette.Wall);

            // Taller than the counter, so a tap on the chef or the props counts too.
            var collider = station.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.6f, 0.1f);
            collider.size = new Vector3(1.06f, 1.2f, 1.1f);
            return station;
        }

        // A cutting board with a block of salmon on top.
        private static void DressSushiCounter(Transform counter, GreyboxPalette palette)
        {
            Box("Cutting Board", counter, new Vector3(-0.1f, CounterTop + 0.015f, -0.05f), new Vector3(0.5f, 0.03f, 0.3f), palette.LightWood);
            Box("Salmon", counter, new Vector3(-0.12f, CounterTop + 0.06f, -0.05f), new Vector3(0.26f, 0.06f, 0.12f), palette.Salmon);
            Cylinder("Soy Bottle", counter, new Vector3(0.32f, CounterTop + 0.1f, 0.18f), 0.08f, 0.2f, palette.DarkWood);
        }

        // A stack of plates and a pot of broth.
        private static void DressNoodleCounter(Transform counter, GreyboxPalette palette)
        {
            for (int plate = 0; plate < 3; plate++)
            {
                Cylinder($"Plate {plate}", counter, new Vector3(0.22f, CounterTop + 0.015f + plate * 0.03f, 0.12f), 0.26f, 0.025f,
                    plate % 2 == 0 ? palette.Celadon : palette.Wall);
            }

            Cylinder("Pot", counter, new Vector3(-0.2f, CounterTop + 0.09f, 0.05f), 0.3f, 0.18f, palette.DarkWood);
            Cylinder("Broth", counter, new Vector3(-0.2f, CounterTop + 0.181f, 0.05f), 0.26f, 0.005f, palette.LightWood);
        }

        private readonly struct Badge
        {
            public Badge(Transform root, TMP_Text count, GameObject bar, Transform fill, Renderer ring)
            {
                Root = root;
                Ring = ring;
                Count = count;
                Bar = bar;
                Fill = fill;
            }

            public Transform Root { get; }
            public Renderer Ring { get; }
            public TMP_Text Count { get; }
            public GameObject Bar { get; }
            public Transform Fill { get; }
        }

        // A paper bubble above the counter, as in the mockup: the dish the station makes, a green charge bar and the
        // count. Faced to the camera; the dish keeps the world's up, so it looks as it does on the board.
        private static Badge CreateBadge(Transform station, Camera camera, Mesh dish, Material dishMaterial, GreyboxPalette palette)
        {
            var badge = new GameObject("Badge").transform;
            badge.SetParent(station, false);
            badge.localPosition = BadgePosition;
            badge.localScale = Vector3.one * BadgeScale;
            badge.rotation = camera.transform.rotation;
            Create(PrimitiveType.Sphere, "Paper", badge, Vector3.zero, new Vector3(0.66f, 0.36f, 0.04f), palette.Bubble, keepCollider: false);

            var icon = new GameObject("Dish");
            icon.transform.SetParent(badge, false);
            icon.transform.localPosition = new Vector3(-0.16f, -0.04f, -0.12f);
            icon.transform.localScale = Vector3.one * BadgeIconScale;
            icon.transform.rotation = Quaternion.identity;
            icon.AddComponent<MeshFilter>().sharedMesh = dish;
            var iconRenderer = icon.AddComponent<MeshRenderer>();
            iconRenderer.sharedMaterial = dishMaterial;
            iconRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var bar = new GameObject("Charge Bar").transform;
            bar.SetParent(badge, false);
            bar.localPosition = new Vector3(0.1f, -0.07f, -0.03f);
            Box("Track", bar, Vector3.zero, new Vector3(0.28f, 0.055f, 0.01f), palette.TimerTrack);
            Transform fill = Box("Fill", bar, new Vector3(0f, 0f, -0.006f), new Vector3(0.26f, 0.038f, 0.01f), palette.Tick);

            var countObject = new GameObject("Count");
            countObject.transform.SetParent(badge, false);
            countObject.transform.localPosition = new Vector3(0.08f, 0.05f, -0.04f);
            var count = countObject.AddComponent<TextMeshPro>();
            count.rectTransform.sizeDelta = new Vector2(0.44f, 0.16f);
            count.fontSize = BadgeFontSize;

            // "Unlock 150" is longer than a count: it shrinks to fit the bubble.
            count.enableAutoSizing = true;
            count.fontSizeMin = BadgeFontSize * 0.5f;
            count.fontSizeMax = BadgeFontSize;
            count.fontStyle = FontStyles.Bold;
            count.alignment = TextAlignmentOptions.Center;
            count.textWrappingMode = TextWrappingModes.NoWrap;
            count.color = BadgeTextColor;
            count.text = "-";
            // Round the dish: the next charge filling up.
            GameObject ring = Create(PrimitiveType.Quad, "Progress Ring", badge, new Vector3(-0.16f, 0f, -0.07f),
                Vector3.one * RingSize, palette.RingFill, keepCollider: false);
            ring.SetActive(false);
            return new Badge(badge, count, bar.gameObject, fill, ring.GetComponent<Renderer>());
        }

        private static string ToTitle(string id) => id.Length == 0 ? id : char.ToUpperInvariant(id[0]) + id.Substring(1);
    }
}
