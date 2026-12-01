using System.IO;
using SushiPanic.Game;
using SushiPanic.Game.Board;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the greybox prefab that <see cref="BoardView"/> pools: a shape for the dish, a level number above it, a
    /// badge for dishes a customer wants, and a collider for touch. The pivot sits on the board surface, so squashes
    /// stay grounded.
    /// </summary>
    internal static class ItemPrefabBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/ItemView.prefab";
        private const float LabelHeight = 0.3f;
        private const float LabelFontSize = 3.3f;

        private static readonly Vector3 DishSize = new Vector3(0.42f, 0.2f, 0.42f);
        private static readonly Vector3 BadgePosition = new Vector3(0.2f, 0.26f, 0f);
        private static readonly Vector3 BadgeSize = new Vector3(0.12f, 0.12f, 0.12f);

        // Wider than the dish, almost the whole cell: a finger should catch the item anywhere on its cell.
        private static readonly Vector3 TouchSize = new Vector3(0.56f, 0.32f, 0.56f);

        private static readonly Color LabelColor = new Color32(58, 34, 26, 255);

        public static ItemView Build(Mesh placeholderMesh, Material placeholderMaterial, Material badgeMaterial)
        {
            var root = new GameObject("Item") { layer = GameLayers.Interactable };
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, TouchSize.y * 0.5f, 0f);
            collider.size = TouchSize;

            var dish = new GameObject("Dish");
            dish.transform.SetParent(root.transform, false);
            dish.transform.localScale = DishSize;
            var meshFilter = dish.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = placeholderMesh;
            var meshRenderer = dish.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = placeholderMaterial;

            var labelObject = new GameObject("Level");
            labelObject.transform.SetParent(root.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, LabelHeight, 0f);
            var label = labelObject.AddComponent<TextMeshPro>();
            label.rectTransform.sizeDelta = new Vector2(0.6f, 0.4f);
            label.fontSize = LabelFontSize;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.color = LabelColor;
            label.text = "1";

            GameObject badge = GreyboxPrimitives.Create(PrimitiveType.Sphere, "Wanted Badge", root.transform, BadgePosition, BadgeSize,
                badgeMaterial, keepCollider: false);
            badge.SetActive(false);

            var view = root.AddComponent<ItemView>();
            SerializedFields.Set(view, "_meshFilter", meshFilter);
            SerializedFields.Set(view, "_renderer", meshRenderer);
            SerializedFields.Set(view, "_collider", collider);
            SerializedFields.Set(view, "_label", label);
            SerializedFields.Set(view, "_wantedBadge", badge);

            EditorAssets.EnsureFolder(Path.GetDirectoryName(PrefabPath));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<ItemView>();
        }
    }
}
