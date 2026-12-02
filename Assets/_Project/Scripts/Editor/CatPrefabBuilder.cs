using System.IO;
using SushiPanic.Game.Dining;
using UnityEditor;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the customer cat that <see cref="DiningView"/> pools (spec §11) and the chef behind the sushi counter,
    /// from the meshes of <see cref="CatMeshBuilder"/>. No rig: <see cref="CatMotion"/> animates the whole body. The
    /// pivot sits at the feet, so squashes stay grounded.
    /// </summary>
    internal static class CatPrefabBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/Customer.prefab";

        // On the closed eyes, in front of the face of the cat meshes.
        private const float EyeHeight = 0.465f;
        private const float GlassesDepth = 0.225f;

        /// <param name="coat">Any coat: the view swaps it for each customer.</param>
        public static CustomerView Build(Mesh coat, Material material, Material sunglassesMaterial)
        {
            Mesh box = GreyboxMeshes.UnitOnBase(PrimitiveType.Cube);

            // Faces +Z: the walk turns the whole cat towards where it goes.
            var root = new GameObject("Customer");
            MeshFilter body = Model("Body", root.transform, coat, material);

            var sunglasses = new GameObject("Sunglasses");
            sunglasses.transform.SetParent(root.transform, false);
            Part("Lens L", sunglasses.transform, box, sunglassesMaterial, new Vector3(-0.09f, EyeHeight - 0.03f, GlassesDepth), new Vector3(0.11f, 0.07f, 0.02f));
            Part("Lens R", sunglasses.transform, box, sunglassesMaterial, new Vector3(0.09f, EyeHeight - 0.03f, GlassesDepth), new Vector3(0.11f, 0.07f, 0.02f));
            Part("Bridge", sunglasses.transform, box, sunglassesMaterial, new Vector3(0f, EyeHeight, GlassesDepth + 0.005f), new Vector3(0.07f, 0.015f, 0.02f));
            sunglasses.SetActive(false);

            var view = root.AddComponent<CustomerView>();
            SerializedFields.Set(view, "_body", body);
            SerializedFields.Set(view, "_sunglasses", sunglasses);

            EditorAssets.EnsureFolder(Path.GetDirectoryName(PrefabPath));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<CustomerView>();
        }

        /// <summary>The chef behind a counter, facing -Z (the board and the player). Decoration, with no view of its own.</summary>
        public static Transform BuildChef(Transform parent, Vector3 localPosition, float scale, Mesh chef, Material material)
        {
            Transform model = Model("Chef", parent, chef, material).transform;
            model.localPosition = localPosition;
            model.localRotation = Quaternion.Euler(0f, 180f, 0f);
            model.localScale = Vector3.one * scale;
            return model;
        }

        private static MeshFilter Model(string name, Transform parent, Mesh mesh, Material material)
        {
            var model = new GameObject(name);
            model.transform.SetParent(parent, false);
            var filter = model.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            model.AddComponent<MeshRenderer>().sharedMaterial = material;
            return filter;
        }

        private static void Part(string name, Transform parent, Mesh mesh, Material material, Vector3 position, Vector3 size)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
