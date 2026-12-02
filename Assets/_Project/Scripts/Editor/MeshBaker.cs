using System.Collections.Generic;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Turns a group built from many primitives into one mesh, so it costs one draw call instead of one per part
    /// (spec §14: at most 100 batches). Each part's colour goes into the vertex colours: lit parts become one mesh
    /// drawn with the shared vertex-colour shader, glowing parts one more with the glow material. Parts under a
    /// <c>keep</c> transform, and parts with a texture, stay as they are.
    /// </summary>
    internal static class MeshBaker
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        /// <param name="name">The saved meshes' name; must be unique in the project.</param>
        public static void Bake(Transform group, string name, GreyboxPalette palette, params Transform[] keep)
        {
            var lit = new MeshComposer();
            var glow = new MeshComposer();
            var baked = new List<GameObject>();
            Matrix4x4 toGroup = group.worldToLocalMatrix;

            foreach (MeshRenderer renderer in group.GetComponentsInChildren<MeshRenderer>(includeInactive: false))
            {
                Material material = renderer.sharedMaterial;
                var filter = renderer.GetComponent<MeshFilter>();

                // Text draws through a mesh renderer too, with a mesh it rebuilds itself: never bake it.
                if (filter == null || filter.sharedMesh == null || IsKept(renderer.transform, keep) || HasTexture(material) ||
                    renderer.GetComponent<TMPro.TMP_Text>() != null)
                {
                    continue;
                }

                Matrix4x4 placement = toGroup * renderer.transform.localToWorldMatrix;
                Color colour = material.HasProperty(BaseColorId) ? material.GetColor(BaseColorId) : Color.white;
                (palette.IsGlow(material) ? glow : lit).Add(filter.sharedMesh, placement, colour);
                baked.Add(renderer.gameObject);
            }

            foreach (GameObject part in baked)
            {
                Object.DestroyImmediate(part);
            }

            RemoveEmptyGroups(group, keep);
            AddModel(group, $"Baked_{name}", lit, palette.VertexColour);
            AddModel(group, $"Baked_{name}_Glow", glow, palette.VertexGlow);
        }

        private static void AddModel(Transform group, string meshName, MeshComposer composer, Material material)
        {
            if (composer.IsEmpty)
            {
                return;
            }

            var model = new GameObject(meshName);
            model.transform.SetParent(group, false);
            model.AddComponent<MeshFilter>().sharedMesh = GreyboxMeshes.Store(meshName, composer.WriteTo);
            model.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static bool IsKept(Transform part, Transform[] keep)
        {
            foreach (Transform kept in keep)
            {
                if (kept != null && part.IsChildOf(kept))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasTexture(Material material) => material.HasProperty(BaseMapId) && material.GetTexture(BaseMapId) != null;

        // Groups whose parts were all baked are left empty: remove them, deepest first, but never a kept one.
        private static void RemoveEmptyGroups(Transform group, Transform[] keep)
        {
            for (int index = group.childCount - 1; index >= 0; index--)
            {
                Transform child = group.GetChild(index);
                RemoveEmptyGroups(child, keep);
                if (child.childCount == 0 && child.GetComponents<Component>().Length == 1 && !IsKept(child, keep))
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }
        }
    }
}
