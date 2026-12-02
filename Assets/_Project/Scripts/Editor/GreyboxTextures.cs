using System.IO;
using UnityEditor;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Small textures painted by code and saved as PNG assets, so the look stays reproducible and reviewable like the
    /// rest of the greybox kit. Each is rebuilt on every scene rebuild.
    /// </summary>
    internal static class GreyboxTextures
    {
        private const string Folder = "Assets/_Project/Textures/Greybox";

        // Two metres along the planks by one metre across: 256 pixels a metre.
        public const float PlankTextureLengthMetres = 2f;
        public const float PlankTextureWidthMetres = 1f;
        private const int PlankTextureWidth = 512;
        private const int PlankTextureHeight = 256;
        private const int PlankRows = 4;
        private const int SeamPixels = 2;

        private static readonly Color PlankBase = new Color32(212, 152, 98, 255);
        private static readonly Color PlankSeam = new Color32(150, 96, 60, 255);

        /// <summary>
        /// Two metres by one of floor: four rows of honey-coloured planks, one or two metres long with staggered
        /// joints, a slight tone change per plank and a faint grain. Tiles seamlessly.
        /// </summary>
        public static Texture2D FloorPlanks()
        {
            var random = new System.Random(2026);
            var pixels = new Color32[PlankTextureWidth * PlankTextureHeight];
            int rowHeight = PlankTextureHeight / PlankRows;
            for (int row = 0; row < PlankRows; row++)
            {
                // Joints at different places on each row; a whole number of planks per row keeps the tiling seamless.
                int planks = 1 + row % 2;
                int plankLength = PlankTextureWidth / planks;
                int offset = random.Next(plankLength);
                for (int plank = 0; plank < planks; plank++)
                {
                    float tone = 0.93f + (float)random.NextDouble() * 0.12f;
                    float grainPhase = (float)random.NextDouble() * 10f;
                    int start = plank * plankLength + offset;
                    for (int x = start; x < start + plankLength; x++)
                    {
                        bool isJoint = x - start < SeamPixels;
                        for (int y = row * rowHeight; y < (row + 1) * rowHeight; y++)
                        {
                            bool isSeam = y - row * rowHeight < SeamPixels || isJoint;
                            float grain = 1f + 0.035f * Mathf.Sin(y * 0.9f + grainPhase + Mathf.Sin(x * 0.03f + grainPhase) * 2f);
                            Color color = isSeam ? PlankSeam : PlankBase * tone * grain;
                            color.a = 1f;
                            pixels[y * PlankTextureWidth + x % PlankTextureWidth] = color;
                        }
                    }
                }
            }

            return Save("GB_FloorPlanks", PlankTextureWidth, PlankTextureHeight, pixels);
        }

        private static Texture2D Save(string name, int width, int height, Color32[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false);
            texture.SetPixels32(pixels);
            texture.Apply();
            byte[] png = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);

            EditorAssets.EnsureFolder(Folder);
            string path = $"{Folder}/{name}.png";
            File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = Mathf.Max(width, height);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
