using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds one mesh out of simple low-poly shapes, each with its own colour baked into the vertex colours. One mesh
    /// and one shared vertex-colour material per model means one draw call, however many parts it has. Shapes are
    /// unit sized and centred on the origin; <see cref="Add"/> places them.
    /// </summary>
    internal sealed class MeshComposer
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();

        /// <summary>A shape: vertices, normals and triangles, in unit size around the origin.</summary>
        public sealed class Shape
        {
            public Shape(Vector3[] vertices, Vector3[] normals, int[] triangles)
            {
                Vertices = vertices;
                Normals = normals;
                Triangles = triangles;
            }

            public Vector3[] Vertices { get; }
            public Vector3[] Normals { get; }
            public int[] Triangles { get; }
        }

        public static readonly Shape Sphere = BuildSphere(12, 8);
        public static readonly Shape Cylinder = BuildCylinder(16);
        public static readonly Shape Box = BuildBox();

        /// <summary>Base of radius 0.5 at y = -0.5, tip at y = 0.5.</summary>
        public static readonly Shape Cone = BuildCone(10);

        /// <summary>A bowl one unit wide at the rim and one unit tall, its base on y = 0, open at the top.</summary>
        public static readonly Shape Bowl = BuildBowl(16, bottomRatio: 0.55f, wall: 0.08f);

        /// <summary>A ring of radius 0.5 around Y, its tube 0.25 thick: coiled noodles.</summary>
        public static readonly Shape Ring = BuildRing(16, 6, tube: 0.25f);

        public int TriangleCount => _triangles.Count / 3;

        /// <param name="rotation">Degrees.</param>
        public MeshComposer Add(Shape shape, Vector3 position, Vector3 scale, Color color, Vector3 rotation = default)
        {
            Matrix4x4 transform = Matrix4x4.TRS(position, Quaternion.Euler(rotation), scale);
            Matrix4x4 normalTransform = transform.inverse.transpose;

            // Vertex colours reach the shader as they are: in a linear project they must be linear already.
            Color linear = color.linear;
            int first = _vertices.Count;
            for (int index = 0; index < shape.Vertices.Length; index++)
            {
                _vertices.Add(transform.MultiplyPoint3x4(shape.Vertices[index]));
                _normals.Add(normalTransform.MultiplyVector(shape.Normals[index]).normalized);
                _colors.Add(linear);
            }

            foreach (int vertex in shape.Triangles)
            {
                _triangles.Add(first + vertex);
            }

            return this;
        }

        /// <summary>
        /// Appends an existing mesh, placed by <paramref name="transform"/>. Its own vertex colours, if any, are kept
        /// and tinted; otherwise the tint is its colour.
        /// </summary>
        public void Add(Mesh mesh, Matrix4x4 transform, Color tint)
        {
            Matrix4x4 normalTransform = transform.inverse.transpose;
            Color linearTint = tint.linear;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            mesh.GetVertices(vertices);
            mesh.GetNormals(normals);
            mesh.GetColors(colors);
            bool hasColors = colors.Count == vertices.Count;

            int first = _vertices.Count;
            for (int index = 0; index < vertices.Count; index++)
            {
                _vertices.Add(transform.MultiplyPoint3x4(vertices[index]));
                _normals.Add(normalTransform.MultiplyVector(normals[index]).normalized);
                _colors.Add(hasColors ? colors[index] * linearTint : linearTint);
            }

            for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
            {
                foreach (int vertex in mesh.GetTriangles(subMesh))
                {
                    _triangles.Add(first + vertex);
                }
            }
        }

        public bool IsEmpty => _vertices.Count == 0;

        public void WriteTo(Mesh mesh)
        {
            mesh.indexFormat = _vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_triangles, 0);
        }

        private static Shape BuildSphere(int segments, int rings)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int ring = 0; ring <= rings; ring++)
            {
                float polar = Mathf.PI * ring / rings;
                for (int segment = 0; segment <= segments; segment++)
                {
                    float azimuth = 2f * Mathf.PI * segment / segments;
                    vertices.Add(new Vector3(Mathf.Sin(polar) * Mathf.Cos(azimuth), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(azimuth)) * 0.5f);
                }
            }

            int row = segments + 1;
            for (int ring = 0; ring < rings; ring++)
            {
                for (int segment = 0; segment < segments; segment++)
                {
                    int a = ring * row + segment;
                    int b = a + row;
                    triangles.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                }
            }

            Vector3[] positions = vertices.ToArray();
            var normals = new Vector3[positions.Length];
            for (int index = 0; index < positions.Length; index++)
            {
                normals[index] = positions[index].normalized;
            }

            return new Shape(positions, normals, triangles.ToArray());
        }

        private static Shape BuildCylinder(int segments)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();

            // Side: smooth around, so it reads round with few segments.
            for (int segment = 0; segment <= segments; segment++)
            {
                float angle = 2f * Mathf.PI * segment / segments;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices.Add(direction * 0.5f + Vector3.down * 0.5f);
                vertices.Add(direction * 0.5f + Vector3.up * 0.5f);
                normals.Add(direction);
                normals.Add(direction);
            }

            for (int segment = 0; segment < segments; segment++)
            {
                int a = segment * 2;
                triangles.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 });
            }

            AddCap(vertices, normals, triangles, segments, 0.5f, 0.5f, up: true);
            AddCap(vertices, normals, triangles, segments, -0.5f, 0.5f, up: false);
            return new Shape(vertices.ToArray(), normals.ToArray(), triangles.ToArray());
        }

        private static Shape BuildBowl(int segments, float bottomRatio, float wall)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            float top = 0.5f;
            float bottom = 0.5f * bottomRatio;
            float slope = (top - bottom) / 1f;

            // Outer wall, from the base to the rim, normals tilted out by the slope.
            AddWall(vertices, normals, triangles, segments, bottom, top, 0f, 1f, slope, inward: false);

            // Inner wall, a little smaller, facing in, so the bowl reads hollow from above.
            AddWall(vertices, normals, triangles, segments, bottom - wall, top - wall, wall, 1f, slope, inward: true);

            // The rim between the two walls.
            int rimStart = vertices.Count;
            for (int segment = 0; segment <= segments; segment++)
            {
                float angle = 2f * Mathf.PI * segment / segments;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices.Add(direction * top + Vector3.up);
                vertices.Add(direction * (top - wall) + Vector3.up);
                normals.Add(Vector3.up);
                normals.Add(Vector3.up);
            }

            for (int segment = 0; segment < segments; segment++)
            {
                int a = rimStart + segment * 2;
                triangles.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 });
            }

            AddCap(vertices, normals, triangles, segments, 0f, bottom, up: false);
            AddCap(vertices, normals, triangles, segments, wall, bottom - wall, up: true);
            return new Shape(vertices.ToArray(), normals.ToArray(), triangles.ToArray());
        }

        private static void AddWall(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, int segments,
            float bottomRadius, float topRadius, float bottomY, float topY, float slope, bool inward)
        {
            int start = vertices.Count;
            for (int segment = 0; segment <= segments; segment++)
            {
                float angle = 2f * Mathf.PI * segment / segments;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 normal = (direction - Vector3.up * slope * 0.5f).normalized * (inward ? -1f : 1f);
                vertices.Add(direction * bottomRadius + Vector3.up * bottomY);
                vertices.Add(direction * topRadius + Vector3.up * topY);
                normals.Add(normal);
                normals.Add(normal);
            }

            for (int segment = 0; segment < segments; segment++)
            {
                int a = start + segment * 2;
                if (inward)
                {
                    triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
                else
                {
                    triangles.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 });
                }
            }
        }

        private static void AddCap(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, int segments, float y, float radius, bool up)
        {
            int center = vertices.Count;
            Vector3 normal = up ? Vector3.up : Vector3.down;
            vertices.Add(new Vector3(0f, y, 0f));
            normals.Add(normal);
            for (int segment = 0; segment <= segments; segment++)
            {
                float angle = 2f * Mathf.PI * segment / segments;
                vertices.Add(new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius));
                normals.Add(normal);
            }

            for (int segment = 0; segment < segments; segment++)
            {
                int a = center + 1 + segment;
                if (up)
                {
                    triangles.AddRange(new[] { center, a + 1, a });
                }
                else
                {
                    triangles.AddRange(new[] { center, a, a + 1 });
                }
            }
        }

        private static Shape BuildRing(int segments, int sides, float tube)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            float radius = 0.5f;
            float tubeRadius = tube * 0.5f;
            for (int segment = 0; segment <= segments; segment++)
            {
                float around = 2f * Mathf.PI * segment / segments;
                var direction = new Vector3(Mathf.Cos(around), 0f, Mathf.Sin(around));
                for (int side = 0; side <= sides; side++)
                {
                    float tubeAngle = 2f * Mathf.PI * side / sides;
                    Vector3 normal = direction * Mathf.Cos(tubeAngle) + Vector3.up * Mathf.Sin(tubeAngle);
                    vertices.Add(direction * radius + normal * tubeRadius);
                    normals.Add(normal);
                }
            }

            int row = sides + 1;
            for (int segment = 0; segment < segments; segment++)
            {
                for (int side = 0; side < sides; side++)
                {
                    int a = segment * row + side;
                    int b = a + row;
                    triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            }

            return new Shape(vertices.ToArray(), normals.ToArray(), triangles.ToArray());
        }

        private static Shape BuildCone(int segments)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            for (int segment = 0; segment < segments; segment++)
            {
                float from = 2f * Mathf.PI * segment / segments;
                float to = 2f * Mathf.PI * (segment + 1) / segments;
                float middle = (from + to) * 0.5f;
                var a = new Vector3(Mathf.Cos(from) * 0.5f, -0.5f, Mathf.Sin(from) * 0.5f);
                var b = new Vector3(Mathf.Cos(to) * 0.5f, -0.5f, Mathf.Sin(to) * 0.5f);
                Vector3 normal = new Vector3(Mathf.Cos(middle), 0.5f, Mathf.Sin(middle)).normalized;
                int start = vertices.Count;
                vertices.Add(a);
                vertices.Add(new Vector3(0f, 0.5f, 0f));
                vertices.Add(b);
                normals.Add(new Vector3(a.x * 2f, 0.5f, a.z * 2f).normalized);
                normals.Add(normal);
                normals.Add(new Vector3(b.x * 2f, 0.5f, b.z * 2f).normalized);
                triangles.AddRange(new[] { start, start + 1, start + 2 });
            }

            AddCap(vertices, normals, triangles, segments, -0.5f, 0.5f, up: false);
            return new Shape(vertices.ToArray(), normals.ToArray(), triangles.ToArray());
        }

        private static Shape BuildBox()
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            Vector3[] faces = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            foreach (Vector3 normal in faces)
            {
                Vector3 tangent = Mathf.Abs(normal.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 bitangent = Vector3.Cross(normal, tangent);
                int start = vertices.Count;
                Vector3 center = normal * 0.5f;
                vertices.Add(center + (-tangent - bitangent) * 0.5f);
                vertices.Add(center + (tangent - bitangent) * 0.5f);
                vertices.Add(center + (tangent + bitangent) * 0.5f);
                vertices.Add(center + (-tangent + bitangent) * 0.5f);
                for (int corner = 0; corner < 4; corner++)
                {
                    normals.Add(normal);
                }

                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            return new Shape(vertices.ToArray(), normals.ToArray(), triangles.ToArray());
        }
    }
}
