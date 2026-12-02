using UnityEngine;
using Object = UnityEngine.Object;

namespace SushiPanic.Editor
{
    /// <summary>Primitive-shape helpers for the greybox scene builder.</summary>
    internal static class GreyboxPrimitives
    {
        /// <summary>
        /// Floating signs and bubbles: no shadow cast or received, since a shadow on the floor far below would only
        /// confuse, and each caster costs another draw call in the shadow pass.
        /// </summary>
        public static void WithoutShadows(Transform root)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(includeInactive: true))
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        public static Transform Group(string name, Transform parent = null)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        public static Transform Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material) =>
            Create(PrimitiveType.Cube, name, parent, localPosition, size, material, keepCollider: false).transform;

        public static Transform Cylinder(string name, Transform parent, Vector3 localPosition, float diameter, float height, Material material) =>
            Create(PrimitiveType.Cylinder, name, parent, localPosition, new Vector3(diameter, height * 0.5f, diameter), material, keepCollider: false).transform;

        /// <param name="keepCollider">Only interactive objects keep colliders, so input raycasts never hit scenery.</param>
        public static GameObject Create(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale,
            Material material, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;

            if (!keepCollider)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }

            return go;
        }
    }
}
