using System.IO;
using SushiPanic.Game;
using SushiPanic.Game.Board;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the prefab that <see cref="BoardView"/> pools: the dish model, a level number above it for dishes that
    /// borrow a model, a badge for dishes a customer wants, and a collider for touch. The pivot sits on the board surface, so squashes
    /// stay grounded.
    /// </summary>
    internal static class ItemPrefabBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/ItemView.prefab";
        private const float LabelHeight = 0.3f;
        private const float LabelFontSize = 3.3f;

        // Chunkier than modelled, as in the mockup: a little wider, a lot taller.
        private static readonly Vector3 DishScale = new Vector3(1.12f, 1.45f, 1.12f);

        private static readonly Vector3 BadgePosition = new Vector3(0.2f, 0.26f, 0f);
        private static readonly Vector3 BadgeSize = new Vector3(0.12f, 0.12f, 0.12f);

        // Wider than the dish, almost the whole cell: a finger should catch the item anywhere on its cell.
        private static readonly Vector3 TouchSize = new Vector3(0.56f, 0.32f, 0.56f);

        private static readonly Color LabelColor = new Color32(58, 34, 26, 255);
        private const string OutlinedLabelPath = "Assets/_Project/Materials/UI/LevelLabelOutlined.mat";
        private const float LabelOutlineWidth = 0.28f;

        public static ItemView Build(Mesh placeholderMesh, Material placeholderMaterial, Material badgeMaterial)
        {
            var root = new GameObject("Item") { layer = GameLayers.Interactable };
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, TouchSize.y * 0.5f, 0f);
            collider.size = TouchSize;

            var dish = new GameObject("Dish");
            dish.transform.SetParent(root.transform, false);
            dish.transform.localScale = DishScale;
            var meshFilter = dish.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = placeholderMesh;
            var meshRenderer = dish.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = placeholderMaterial;

            // The dish models carry their own contact shadow: a board of real shadow casters costs twice the draws.
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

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
            label.fontSharedMaterial = OutlinedLabel(label.fontSharedMaterial);
            labelObject.SetActive(false);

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

        // A copy of the font's material with a white outline, so a number stays readable over a dark bowl. Shared by
        // every label that uses it, so it doesn't break batching.
        internal static Material OutlinedLabel(Material fontMaterial)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(OutlinedLabelPath);
            if (material == null)
            {
                material = new Material(fontMaterial) { name = Path.GetFileNameWithoutExtension(OutlinedLabelPath) };
                EditorAssets.EnsureFolder(Path.GetDirectoryName(OutlinedLabelPath));
                AssetDatabase.CreateAsset(material, OutlinedLabelPath);
            }

            material.CopyPropertiesFromMaterial(fontMaterial);
            material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, LabelOutlineWidth);
            material.SetColor(ShaderUtilities.ID_OutlineColor, Color.white);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
