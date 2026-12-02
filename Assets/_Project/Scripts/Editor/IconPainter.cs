using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Paints the HUD icons of the M8 mockup from simple shapes (circles, rounded boxes, strokes) with anti-aliased
    /// edges, and saves them as sprites: a shop, a chair, a check mark and a paw-print coin. White glyphs sit on the
    /// coloured buttons; the coin carries its own colours.
    /// </summary>
    internal static class IconPainter
    {
        private const string Folder = "Assets/_Project/Textures/UI";
        private const int Size = 128;

        private static readonly Color Glyph = Color.white;
        private static readonly Color Gold = new Color32(244, 190, 64, 255);
        private static readonly Color GoldRim = new Color32(214, 148, 40, 255);
        private static readonly Color PawBrown = new Color32(150, 92, 34, 255);

        public static Sprite Shop() => Paint("Icon_Shop", canvas =>
        {
            // Roof, a scalloped awning, then the shop front with its door left open.
            canvas.RoundedBox(64, 30, 46, 8, 5, Glyph);
            for (int scallop = 0; scallop < 4; scallop++)
            {
                canvas.Circle(29 + scallop * 23, 42, 11.5f, Glyph);
            }

            canvas.RoundedBox(64, 82, 38, 28, 6, Glyph);
            canvas.RoundedBox(64, 92, 11, 18, 3, Color.clear, erase: true);
        });

        public static Sprite Chair() => Paint("Icon_Chair", canvas =>
        {
            canvas.RoundedBox(46, 50, 10, 34, 5, Glyph);
            canvas.RoundedBox(64, 74, 30, 8, 5, Glyph);
            canvas.RoundedBox(42, 98, 6, 18, 3, Glyph);
            canvas.RoundedBox(86, 98, 6, 18, 3, Glyph);
        });

        public static Sprite Check() => Paint("Icon_Check", canvas =>
        {
            canvas.Stroke(new Vector2(30, 66), new Vector2(54, 90), 10, Glyph);
            canvas.Stroke(new Vector2(54, 90), new Vector2(100, 40), 10, Glyph);
        });

        public static Sprite PawCoin() => Paint("Icon_PawCoin", canvas =>
        {
            canvas.Circle(64, 64, 60, GoldRim);
            canvas.Circle(64, 62, 52, Gold);
            canvas.Circle(64, 76, 17, PawBrown);
            canvas.Circle(40, 54, 9, PawBrown);
            canvas.Circle(54, 40, 9.5f, PawBrown);
            canvas.Circle(74, 40, 9.5f, PawBrown);
            canvas.Circle(88, 54, 9, PawBrown);
        });

        private static Sprite Paint(string name, Action<Canvas> draw)
        {
            var canvas = new Canvas(Size);
            draw(canvas);

            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, mipChain: false);
            texture.SetPixels(canvas.Pixels);
            texture.Apply();
            byte[] png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);

            EditorAssets.EnsureFolder(Folder);
            string path = $"{Folder}/{name}.png";
            File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = Size;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>
        /// Pixels in a top-down coordinate frame (y grows downwards, as when drawing on paper). Each shape covers a
        /// pixel by how far its centre lies inside the edge, which gives a one-pixel anti-aliased rim.
        /// </summary>
        private sealed class Canvas
        {
            private readonly int _size;

            public Canvas(int size)
            {
                _size = size;
                Pixels = new Color[size * size];
            }

            public Color[] Pixels { get; }

            public void Circle(float x, float y, float radius, Color color) =>
                Fill(color, false, (px, py) => radius - Vector2.Distance(new Vector2(px, py), new Vector2(x, y)));

            /// <param name="halfWidth">Half the box's width, corner radius included.</param>
            public void RoundedBox(float x, float y, float halfWidth, float halfHeight, float radius, Color color, bool erase = false) =>
                Fill(color, erase, (px, py) =>
                {
                    float dx = Mathf.Abs(px - x) - (halfWidth - radius);
                    float dy = Mathf.Abs(py - y) - (halfHeight - radius);
                    float outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0f);
                    return radius - outside;
                });

            public void Stroke(Vector2 from, Vector2 to, float width, Color color) =>
                Fill(color, false, (px, py) =>
                {
                    var point = new Vector2(px, py);
                    Vector2 along = to - from;
                    float t = Mathf.Clamp01(Vector2.Dot(point - from, along) / along.sqrMagnitude);
                    return width * 0.5f - Vector2.Distance(point, from + along * t);
                });

            private void Fill(Color color, bool erase, Func<float, float, float> inside)
            {
                for (int y = 0; y < _size; y++)
                {
                    for (int x = 0; x < _size; x++)
                    {
                        float coverage = Mathf.Clamp01(inside(x + 0.5f, y + 0.5f) + 0.5f);
                        if (coverage <= 0f)
                        {
                            continue;
                        }

                        // Textures store rows bottom-up.
                        int index = (_size - 1 - y) * _size + x;
                        Color below = Pixels[index];
                        if (erase)
                        {
                            below.a *= 1f - coverage;
                            Pixels[index] = below;
                            continue;
                        }

                        float alpha = color.a * coverage;
                        float outAlpha = alpha + below.a * (1f - alpha);
                        Color blended = outAlpha > 0f
                            ? (color * alpha + below * below.a * (1f - alpha)) / outAlpha
                            : Color.clear;
                        blended.a = outAlpha;
                        Pixels[index] = blended;
                    }
                }
            }
        }
    }
}
