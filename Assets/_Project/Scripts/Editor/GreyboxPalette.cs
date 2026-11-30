using System;
using UnityEditor;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Greybox materials: one shared URP Lit material per colour (SRP Batcher friendly). Created on first use and
    /// recoloured on every rebuild, so tweaking a colour here is enough.
    /// </summary>
    internal sealed class GreyboxPalette
    {
        private const string Folder = "Assets/_Project/Materials/Greybox";
        private const float Smoothness = 0.12f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        public readonly Material Base = Get("Base", new Color32(74, 68, 84, 255));
        public readonly Material Floor = Get("Floor", new Color32(201, 138, 85, 255));
        public readonly Material Wall = Get("Wall", new Color32(234, 219, 196, 255));
        public readonly Material BoardFrame = Get("BoardFrame", new Color32(200, 85, 58, 255));
        public readonly Material TileLight = Get("TileLight", new Color32(242, 210, 160, 255));
        public readonly Material TileDark = Get("TileDark", new Color32(229, 190, 133, 255));
        public readonly Material SushiStation = Get("SushiStation", new Color32(217, 71, 58, 255));
        public readonly Material NoodleStation = Get("NoodleStation", new Color32(47, 93, 140, 255));
        public readonly Material TableWood = Get("TableWood", new Color32(138, 75, 46, 255));
        public readonly Material Cushion = Get("Cushion", new Color32(232, 178, 58, 255));
        public readonly Material TokenSalmon = Get("TokenSalmon", new Color32(240, 138, 108, 255));
        public readonly Material TokenCream = Get("TokenCream", new Color32(245, 230, 200, 255));
        public readonly Material SellBin = Get("SellBin", new Color32(107, 122, 85, 255));

        private static Material Get(string name, Color color)
        {
            EditorAssets.EnsureFolder(Folder);
            string path = $"{Folder}/GB_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                                ?? throw new InvalidOperationException("URP Lit shader not found.");
                material = new Material(shader) { name = $"GB_{name}" };
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor(BaseColorId, color);
            material.SetFloat(SmoothnessId, Smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
