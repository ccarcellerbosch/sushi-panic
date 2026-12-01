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

        // The golden ratio spreads any number of hues evenly without a fixed palette size.
        private const float LevelHueStep = 0.618034f;
        private const float LevelSaturation = 0.55f;
        private const float LevelValue = 0.95f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private const string EmissionKeyword = "_EMISSION";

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
        public readonly Material SellBin = Get("SellBin", new Color32(107, 122, 85, 255));
        public readonly Material CatEyes = Get("CatEyes", new Color32(40, 30, 36, 255));
        public readonly Material Bubble = Get("Bubble", new Color32(255, 250, 238, 255));
        public readonly Material BubbleReady = Get("BubbleReady", new Color32(150, 226, 140, 255));
        public readonly Material Tick = Get("Tick", new Color32(46, 160, 70, 255));
        public readonly Material VipTimer = Get("VipTimer", new Color32(255, 190, 30, 255));
        public readonly Material TimerTrack = Get("TimerTrack", new Color32(70, 60, 70, 255));
        public readonly Material Sunglasses = Get("Sunglasses", new Color32(20, 20, 26, 255));
        public readonly Material WantedBadge = Get("WantedBadge", new Color32(255, 196, 40, 255));
        public readonly Material Bamboo = Get("Bamboo", new Color32(104, 158, 74, 255));
        public readonly Material Terracotta = Get("Terracotta", new Color32(186, 98, 62, 255));
        public readonly Material DarkWood = Get("DarkWood", new Color32(82, 50, 38, 255));
        public readonly Material Gold = Get("Gold", new Color32(240, 190, 60, 255));
        public readonly Material Collar = Get("Collar", new Color32(208, 52, 48, 255));

        /// <summary>Warm paper that glows on its own, so the lantern reads as lit at night.</summary>
        public readonly Material LanternGlow = Glowing(Get("LanternGlow", new Color32(255, 214, 150, 255)), new Color(1.4f, 0.85f, 0.4f));

        /// <summary>The footprint under a selected piece: where it may stand, and where it may not.</summary>
        public readonly Material FootprintAllowed = Get("FootprintAllowed", new Color32(96, 200, 110, 255));
        public readonly Material FootprintRefused = Get("FootprintRefused", new Color32(226, 76, 64, 255));

        /// <summary>VIP fur: always white, so their dark sunglasses show.</summary>
        public Material FurWhite => Furs[2];

        /// <summary>Customer fur colours (spec §11): black, ginger, white, calico and grey.</summary>
        public readonly Material[] Furs =
        {
            Get("FurBlack", new Color32(52, 50, 58, 255)),
            Get("FurGinger", new Color32(232, 140, 62, 255)),
            Get("FurWhite", new Color32(246, 242, 234, 255)),
            Get("FurCalico", new Color32(226, 190, 140, 255)),
            Get("FurGrey", new Color32(150, 150, 162, 255)),
        };

        /// <summary>
        /// One colour per dish level, walking round the colour wheel so neighbouring levels never look alike.
        /// Every chain shares them; the chain shows in the shape.
        /// </summary>
        public static Material[] Levels(int count)
        {
            var materials = new Material[count];
            for (int level = 1; level <= count; level++)
            {
                float hue = (level - 1) * LevelHueStep % 1f;
                Color color = Color.HSVToRGB(hue, LevelSaturation, LevelValue);
                materials[level - 1] = Get($"Level{level:00}", color);
            }

            return materials;
        }

        private static Material Glowing(Material material, Color emission)
        {
            material.EnableKeyword(EmissionKeyword);
            material.SetColor(EmissionColorId, emission);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(material);
            return material;
        }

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
