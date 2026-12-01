using System.IO;
using SushiPanic.Game;
using SushiPanic.Game.Dining;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the greybox customer cat that <see cref="DiningView"/> pools (spec §11): round and chubby, closed happy
    /// eyes, no rig, since <see cref="CatMotion"/> animates the whole body. The order bubble floats above it.
    /// The pivot sits at the feet, so squashes stay grounded.
    /// </summary>
    internal static class CatPrefabBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/Customer.prefab";

        private const int BubbleSlots = 2;
        private const float BubbleHeight = 0.95f;
        private const float BubbleIconFontSize = 2.2f;

        private static readonly Vector3 TouchCenter = new Vector3(0f, 0.3f, 0f);
        private static readonly Vector3 TouchSize = new Vector3(0.5f, 0.6f, 0.5f);
        private static readonly Color BubbleTextColor = new Color32(58, 34, 26, 255);

        public static CustomerView Build(Material placeholderFur, Material eyes, Material bubble)
        {
            Mesh round = GreyboxMeshes.UnitOnBase(PrimitiveType.Sphere);
            Mesh box = GreyboxMeshes.UnitOnBase(PrimitiveType.Cube);
            Mesh stick = GreyboxMeshes.UnitOnBase(PrimitiveType.Cylinder);

            var root = new GameObject("Customer") { layer = GameLayers.Interactable };
            var collider = root.AddComponent<BoxCollider>();
            collider.center = TouchCenter;
            collider.size = TouchSize;

            // Faces +Z: the walk turns the whole cat towards where it goes.
            Renderer[] fur =
            {
                Part("Body", root.transform, round, placeholderFur, new Vector3(0f, 0f, 0f), new Vector3(0.44f, 0.36f, 0.4f)),
                Part("Head", root.transform, round, placeholderFur, new Vector3(0f, 0.28f, 0.05f), new Vector3(0.34f, 0.3f, 0.32f)),
                Part("Ear L", root.transform, box, placeholderFur, new Vector3(-0.09f, 0.52f, 0.05f), new Vector3(0.09f, 0.1f, 0.05f), 20f),
                Part("Ear R", root.transform, box, placeholderFur, new Vector3(0.09f, 0.52f, 0.05f), new Vector3(0.09f, 0.1f, 0.05f), -20f),
                Part("Tail", root.transform, stick, placeholderFur, new Vector3(0f, 0.08f, -0.18f), new Vector3(0.06f, 0.26f, 0.06f), pitch: -35f),
            };

            // Closed, happy eyes: two flat dashes.
            Part("Eye L", root.transform, box, eyes, new Vector3(-0.075f, 0.44f, 0.2f), new Vector3(0.07f, 0.018f, 0.02f));
            Part("Eye R", root.transform, box, eyes, new Vector3(0.075f, 0.44f, 0.2f), new Vector3(0.07f, 0.018f, 0.02f));

            OrderBubble orderBubble = BuildBubble(root.transform, bubble);

            var view = root.AddComponent<CustomerView>();
            SerializedFields.Set(view, "_fur", fur);
            SerializedFields.Set(view, "_bubble", orderBubble);
            SerializedFields.Set(view, "_collider", collider);

            EditorAssets.EnsureFolder(Path.GetDirectoryName(PrefabPath));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<CustomerView>();
        }

        // The bubble's own axes are the camera's (the view keeps it turned that way), so -Z faces the player.
        private static OrderBubble BuildBubble(Transform parent, Material bubble)
        {
            var root = new GameObject("Bubble");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(0f, BubbleHeight, 0f);
            GreyboxPrimitives.Create(PrimitiveType.Sphere, "Background", root.transform, Vector3.zero, new Vector3(0.56f, 0.32f, 0.04f),
                bubble, keepCollider: false);

            var slots = new Object[BubbleSlots];
            var icons = new Object[BubbleSlots];
            var levels = new Object[BubbleSlots];
            for (int index = 0; index < BubbleSlots; index++)
            {
                var slot = new GameObject($"Slot {index}");
                slot.transform.SetParent(root.transform, false);
                GameObject icon = GreyboxPrimitives.Create(PrimitiveType.Sphere, "Icon", slot.transform, new Vector3(0f, 0f, -0.03f),
                    new Vector3(0.2f, 0.2f, 0.02f), bubble, keepCollider: false);

                var labelObject = new GameObject("Level");
                labelObject.transform.SetParent(slot.transform, false);
                labelObject.transform.localPosition = new Vector3(0f, 0f, -0.05f);
                var label = labelObject.AddComponent<TextMeshPro>();
                label.rectTransform.sizeDelta = new Vector2(0.2f, 0.2f);
                label.fontSize = BubbleIconFontSize;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.color = BubbleTextColor;
                label.text = "2";

                slots[index] = slot;
                icons[index] = icon.GetComponent<MeshRenderer>();
                levels[index] = label;
            }

            var view = root.AddComponent<OrderBubble>();
            SerializedFields.Set(view, "_slots", slots);
            SerializedFields.Set(view, "_icons", icons);
            SerializedFields.Set(view, "_levels", levels);
            root.SetActive(false);
            return view;
        }

        private static Renderer Part(string name, Transform parent, Mesh mesh, Material material, Vector3 position, Vector3 size,
            float roll = 0f, float pitch = 0f)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(pitch, 0f, roll);
            part.transform.localScale = size;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }
    }
}
