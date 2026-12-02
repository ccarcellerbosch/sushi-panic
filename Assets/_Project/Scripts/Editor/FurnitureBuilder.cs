using System.IO;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Floor;
using SushiPanic.Game;
using SushiPanic.Game.Dining;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.Furniture;
using UnityEditor;
using UnityEngine;
using static SushiPanic.Editor.GreyboxPrimitives;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the shop's furniture (spec §9): one greybox prefab per piece, sized from the rules, the catalogue that
    /// names them, and the view that shows what stands on the floor. A prefab's root sits on the floor under the
    /// middle of its unturned footprint and faces -Z, towards the player.
    /// </summary>
    internal static class FurnitureBuilder
    {
        public const string CataloguePath = "Assets/_Project/Settings/FurnitureCatalogue.asset";
        private const string PrefabFolder = "Assets/_Project/Prefabs/Furniture";

        private const float TableHeight = 0.62f;
        private const float TableInset = 0.2f;
        private const float ChairWidth = 0.36f;

        // Tall enough to catch a finger on the smallest piece, low enough not to cover the customers behind it.
        private const float TouchHeight = 0.8f;
        private const float FootprintInset = 0.04f;

        public static FurnitureCatalogue CreateCatalogue(GameCatalogue rules, GreyboxPalette palette, FeelConfig feel)
        {
            var catalogue = EditorAssets.GetOrCreateAsset<FurnitureCatalogue>(CataloguePath);
            var prefabs = new Object[rules.Furniture.Count];
            for (int furniture = 0; furniture < prefabs.Length; furniture++)
            {
                prefabs[furniture] = BuildPrefab(rules.Furniture[furniture], palette, feel);
            }

            SerializedFields.SetInEach(catalogue, "_pieces", "_prefab", prefabs);
            return catalogue;
        }

        public static FurnitureLayoutView CreateLayoutView(DiningFloor floor, FurnitureCatalogue catalogue, FeelConfig feel, EditModeView editMode,
            VfxPlayer vfx)
        {
            var view = new GameObject("Furniture").AddComponent<FurnitureLayoutView>();
            SerializedFields.Set(view, "_floor", floor);
            SerializedFields.Set(view, "_catalogue", catalogue);
            SerializedFields.Set(view, "_feel", feel);
            SerializedFields.Set(view, "_editor", editMode);
            SerializedFields.Set(view, "_vfx", vfx);
            return view;
        }

        private static FurnitureView BuildPrefab(FurnitureDefinition definition, GreyboxPalette palette, FeelConfig feel)
        {
            float width = definition.Width * DiningBuilder.CellSize;
            float depth = definition.Height * DiningBuilder.CellSize;
            var root = new GameObject(definition.Id) { layer = GameLayers.Interactable };
            Transform model = Group("Model", root.transform);

            Transform paw = null;
            switch (definition.Id)
            {
                case "table":
                    BuildTable(model, definition, width, depth, palette);
                    break;
                case "potted_bamboo":
                    BuildBamboo(model, palette);
                    break;
                case "paper_lantern":
                    BuildLantern(model, palette);
                    break;
                case "bench":
                    BuildBench(model, width, palette);
                    break;
                case "maneki_neko":
                    paw = BuildManekiNeko(model, palette);
                    break;
                default:
                    Box("Crate", model, new Vector3(0f, 0.25f, 0f), new Vector3(width - TableInset, 0.5f, depth - TableInset), palette.TableWood);
                    break;
            }

            // One draw call per piece; the maneki-neko's paw stays apart, since it waves.
            MeshBaker.Bake(model, $"Furniture_{definition.Id}", palette, paw);

            var collider = root.AddComponent<BoxCollider>();
            collider.size = new Vector3(width, TouchHeight, depth);
            collider.center = new Vector3(0f, TouchHeight * 0.5f, 0f);

            GameObject footprint = Create(PrimitiveType.Cube, "Footprint", root.transform, new Vector3(0f, 0.012f, 0f),
                new Vector3(width - FootprintInset, 0.02f, depth - FootprintInset), palette.FootprintAllowed, keepCollider: false);

            var view = root.AddComponent<FurnitureView>();
            SerializedFields.Set(view, "_model", model);
            SerializedFields.Set(view, "_collider", collider);
            SerializedFields.Set(view, "_footprint", footprint.GetComponent<Renderer>());
            SerializedFields.Set(view, "_allowedFootprint", palette.FootprintAllowed);
            SerializedFields.Set(view, "_refusedFootprint", palette.FootprintRefused);

            if (paw != null)
            {
                var maneki = root.AddComponent<ManekiNekoView>();
                SerializedFields.Set(maneki, "_paw", paw);
                SerializedFields.Set(maneki, "_feel", feel);
            }

            string path = $"{PrefabFolder}/{definition.Id}.prefab";
            EditorAssets.EnsureFolder(Path.GetDirectoryName(path));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<FurnitureView>();
        }

        // The stools stand on the seats, so they turn with the table.
        private static void BuildTable(Transform model, FurnitureDefinition definition, float width, float depth, GreyboxPalette palette)
        {
            Box("Top", model, new Vector3(0f, TableHeight, 0f), new Vector3(width - TableInset, 0.08f, depth - TableInset), palette.TableWood);
            Box("Leg", model, new Vector3(0f, TableHeight * 0.5f, 0f), new Vector3(0.16f, TableHeight, 0.16f), palette.TableWood);
            for (int seat = 0; seat < definition.Seats.Count; seat++)
            {
                FloorCell cell = definition.Seats[seat];
                var position = new Vector3((cell.X + 0.5f) * DiningBuilder.CellSize - width * 0.5f, 0f,
                    (cell.Y + 0.5f) * DiningBuilder.CellSize - depth * 0.5f);
                Chair(model, $"Chair {seat}", position, palette);
            }
        }

        // The cushion top is the seat height the customers sit at; the back stands on the side away from the table.
        private static void Chair(Transform model, string name, Vector3 position, GreyboxPalette palette)
        {
            Transform chair = Group(name, model);
            chair.localPosition = position;
            Vector3 away = new Vector3(position.x, 0f, position.z).normalized;
            chair.localRotation = Quaternion.LookRotation(away);
            float seatHeight = DiningBuilder.StoolHeight;
            Box("Frame", chair, new Vector3(0f, (seatHeight - 0.07f) * 0.5f, 0f), new Vector3(ChairWidth - 0.04f, seatHeight - 0.07f, ChairWidth - 0.04f),
                palette.TableWood);
            Box("Cushion", chair, new Vector3(0f, seatHeight - 0.035f, 0f), new Vector3(ChairWidth, 0.07f, ChairWidth), palette.CushionGreen);
            Box("Back", chair, new Vector3(0f, seatHeight + 0.12f, ChairWidth * 0.5f - 0.02f), new Vector3(ChairWidth, 0.24f, 0.05f), palette.TableWood);
        }

        private static void BuildBamboo(Transform model, GreyboxPalette palette)
        {
            Cylinder("Pot", model, new Vector3(0f, 0.13f, 0f), 0.32f, 0.26f, palette.Terracotta);
            Cylinder("Stalk 1", model, new Vector3(-0.05f, 0.62f, 0.02f), 0.045f, 0.9f, palette.Bamboo);
            Cylinder("Stalk 2", model, new Vector3(0.06f, 0.7f, -0.03f), 0.045f, 1.06f, palette.Bamboo);
            Cylinder("Stalk 3", model, new Vector3(0.01f, 0.52f, 0.07f), 0.045f, 0.7f, palette.Bamboo);
            Create(PrimitiveType.Sphere, "Leaves 1", model, new Vector3(-0.08f, 1.04f, 0f), new Vector3(0.26f, 0.12f, 0.18f), palette.Bamboo, keepCollider: false);
            Create(PrimitiveType.Sphere, "Leaves 2", model, new Vector3(0.1f, 1.2f, -0.02f), new Vector3(0.24f, 0.11f, 0.2f), palette.Bamboo, keepCollider: false);
        }

        private static void BuildLantern(Transform model, GreyboxPalette palette)
        {
            Box("Foot", model, new Vector3(0f, 0.03f, 0f), new Vector3(0.3f, 0.06f, 0.3f), palette.DarkWood);
            Cylinder("Post", model, new Vector3(0f, 0.4f, 0f), 0.06f, 0.7f, palette.DarkWood);
            Create(PrimitiveType.Sphere, "Paper", model, new Vector3(0f, 0.95f, 0f), new Vector3(0.34f, 0.42f, 0.34f), palette.LanternGlow, keepCollider: false);
            Cylinder("Cap", model, new Vector3(0f, 1.18f, 0f), 0.16f, 0.05f, palette.DarkWood);
        }

        private static void BuildBench(Transform model, float width, GreyboxPalette palette)
        {
            Box("Seat", model, new Vector3(0f, 0.32f, 0f), new Vector3(width - 0.12f, 0.07f, 0.34f), palette.TableWood);
            Box("Leg L", model, new Vector3(-width * 0.5f + 0.16f, 0.15f, 0f), new Vector3(0.08f, 0.3f, 0.28f), palette.DarkWood);
            Box("Leg R", model, new Vector3(width * 0.5f - 0.16f, 0.15f, 0f), new Vector3(0.08f, 0.3f, 0.28f), palette.DarkWood);
        }

        /// <summary>A white beckoning cat on a red cushion, facing the player. Returns the raised paw, which waves.</summary>
        internal static Transform BuildManekiNeko(Transform model, GreyboxPalette palette)
        {
            Material white = palette.FurWhite;
            Box("Cushion", model, new Vector3(0f, 0.05f, 0f), new Vector3(0.4f, 0.1f, 0.4f), palette.Collar);
            Create(PrimitiveType.Sphere, "Body", model, new Vector3(0f, 0.3f, 0f), new Vector3(0.32f, 0.4f, 0.28f), white, keepCollider: false);
            Create(PrimitiveType.Sphere, "Head", model, new Vector3(0f, 0.6f, -0.02f), new Vector3(0.3f, 0.27f, 0.27f), white, keepCollider: false);
            Box("Ear L", model, new Vector3(-0.09f, 0.75f, -0.02f), new Vector3(0.08f, 0.1f, 0.05f), white);
            Box("Ear R", model, new Vector3(0.09f, 0.75f, -0.02f), new Vector3(0.08f, 0.1f, 0.05f), white);
            Box("Collar", model, new Vector3(0f, 0.47f, -0.01f), new Vector3(0.24f, 0.04f, 0.22f), palette.Collar);
            Create(PrimitiveType.Sphere, "Bell", model, new Vector3(0f, 0.44f, -0.13f), new Vector3(0.06f, 0.06f, 0.06f), palette.Gold, keepCollider: false);
            Box("Eye L", model, new Vector3(-0.06f, 0.62f, -0.15f), new Vector3(0.06f, 0.016f, 0.02f), palette.CatEyes);
            Box("Eye R", model, new Vector3(0.06f, 0.62f, -0.15f), new Vector3(0.06f, 0.016f, 0.02f), palette.CatEyes);
            Box("Coin", model, new Vector3(-0.08f, 0.3f, -0.15f), new Vector3(0.12f, 0.16f, 0.03f), palette.Gold);

            // The pivot is the shoulder, so a turn about Z swings the paw like a beckoning wave.
            Transform paw = Group("Paw", model);
            paw.localPosition = new Vector3(0.14f, 0.45f, -0.04f);
            Box("Arm", paw, new Vector3(0f, 0.09f, 0f), new Vector3(0.08f, 0.18f, 0.08f), white);
            return paw;
        }
    }
}
