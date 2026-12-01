using UnityEditor;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Greybox meshes saved as assets. Each one is a built-in primitive refitted to a 1 m cube with its pivot at the
    /// base, so every shape takes the same scale and sits on the surface it is placed on.
    /// </summary>
    internal static class GreyboxMeshes
    {
        private const string Folder = "Assets/_Project/Meshes/Greybox";

        public static Mesh UnitOnBase(PrimitiveType type)
        {
            string name = $"GB_{type}OnBase";
            string path = $"{Folder}/{name}.asset";

            GameObject primitive = GameObject.CreatePrimitive(type);
            Mesh source = primitive.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(primitive);

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew)
            {
                mesh = new Mesh { name = name };
            }
            else
            {
                mesh.Clear();
            }

            Bounds bounds = source.bounds;
            Vector3 inverseSize = new Vector3(1f / bounds.size.x, 1f / bounds.size.y, 1f / bounds.size.z);
            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = Vector3.Scale(vertices[i] - bounds.center, inverseSize) + new Vector3(0f, 0.5f, 0f);

                // Normals scale by the inverse of the vertex scale, or a squashed shape would light wrongly.
                normals[i] = Vector3.Scale(normals[i], bounds.size).normalized;
            }

            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = source.uv;
            mesh.triangles = source.triangles;
            mesh.RecalculateBounds();

            if (isNew)
            {
                EditorAssets.EnsureFolder(Folder);
                AssetDatabase.CreateAsset(mesh, path);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }

            return mesh;
        }
    }
}
