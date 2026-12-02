using UnityEditor;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Greybox meshes saved as assets: built-in primitives refitted to a 1 m cube with their pivot at the base, so
    /// every shape takes the same scale and sits on the surface it is placed on, and a gradient quad for backdrops.
    /// </summary>
    internal static class GreyboxMeshes
    {
        private const string Folder = "Assets/_Project/Meshes/Greybox";

        public static Mesh UnitOnBase(PrimitiveType type)
        {
            GameObject primitive = GameObject.CreatePrimitive(type);
            Mesh source = primitive.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(primitive);

            return Store($"GB_{type}OnBase", mesh =>
            {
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
            });
        }

        /// <summary>
        /// A 1 x 1 quad facing -Z, coloured top to bottom through the vertex colours (three rows, so the middle
        /// colour sits halfway). Drawn with a shader that multiplies vertex colours, such as the particle shaders.
        /// </summary>
        public static Mesh VerticalGradient(string name, Color top, Color middle, Color bottom)
        {
            return Store(name, mesh =>
            {
                mesh.vertices = new[]
                {
                    new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f),
                    new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f),
                    new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                };
                // Vertex colours reach the shader as they are: in a linear project they must be linear already.
                Color topLinear = top.linear;
                Color middleLinear = middle.linear;
                Color bottomLinear = bottom.linear;
                mesh.colors = new[] { topLinear, topLinear, middleLinear, middleLinear, bottomLinear, bottomLinear };
                mesh.triangles = new[] { 0, 1, 2, 2, 1, 3, 2, 3, 4, 4, 3, 5 };
                mesh.RecalculateNormals();
            });
        }

        // Rebuilt in place when it exists, so scenes and prefabs keep their reference.
        internal static Mesh Store(string name, System.Action<Mesh> fill)
        {
            string path = $"{Folder}/{name}.asset";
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

            fill(mesh);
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
