using System.IO;
using SushiPanic.Game.Dining;
using UnityEditor;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the greybox customer cat that <see cref="DiningView"/> pools (spec §11): round and chubby, closed happy
    /// eyes, sunglasses for VIPs, no rig, since <see cref="CatMotion"/> animates the whole body. Orders show on the
    /// table, not on the cat. The pivot sits at the feet, so squashes stay grounded.
    /// </summary>
    internal static class CatPrefabBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/Customer.prefab";

        public static CustomerView Build(Material placeholderFur, Material eyes, Material sunglassesMaterial)
        {
            Mesh round = GreyboxMeshes.UnitOnBase(PrimitiveType.Sphere);
            Mesh box = GreyboxMeshes.UnitOnBase(PrimitiveType.Cube);
            Mesh stick = GreyboxMeshes.UnitOnBase(PrimitiveType.Cylinder);

            // Faces +Z: the walk turns the whole cat towards where it goes.
            var root = new GameObject("Customer");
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

            var sunglasses = new GameObject("Sunglasses");
            sunglasses.transform.SetParent(root.transform, false);
            Part("Lens L", sunglasses.transform, box, sunglassesMaterial, new Vector3(-0.075f, 0.41f, 0.205f), new Vector3(0.1f, 0.065f, 0.02f));
            Part("Lens R", sunglasses.transform, box, sunglassesMaterial, new Vector3(0.075f, 0.41f, 0.205f), new Vector3(0.1f, 0.065f, 0.02f));
            Part("Bridge", sunglasses.transform, box, sunglassesMaterial, new Vector3(0f, 0.44f, 0.21f), new Vector3(0.06f, 0.015f, 0.02f));
            sunglasses.SetActive(false);

            var view = root.AddComponent<CustomerView>();
            SerializedFields.Set(view, "_fur", fur);
            SerializedFields.Set(view, "_sunglasses", sunglasses);

            EditorAssets.EnsureFolder(Path.GetDirectoryName(PrefabPath));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<CustomerView>();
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
