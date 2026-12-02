using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Paints the HUD icons of the M8 mockup and the particle textures of the feedback effects from simple shapes
    /// (circles, rounded boxes, triangles, strokes, glows) with anti-aliased edges: a shop, a chair, a check mark, a
    /// paw-print coin and the tutorial's paw and chef as sprites; dots, rings, sparkles, hearts, squares and coins as textures.
    /// </summary>
    internal static class IconPainter
    {
        private const string Folder = "Assets/_Project/Textures/UI";
        private const int Size = 128;
        private const int PortraitSize = 256;

        private static readonly Color Glyph = Color.white;
        private static readonly Color Gold = new Color32(244, 190, 64, 255);
        private static readonly Color GoldRim = new Color32(214, 148, 40, 255);
        private static readonly Color PawBrown = new Color32(150, 92, 34, 255);
        private static readonly Color Cream = new Color32(255, 246, 228, 255);
        private static readonly Color Outline = new Color32(74, 44, 32, 255);
        private static readonly Color Ginger = new Color32(226, 140, 64, 255);
        private static readonly Color Blush = new Color32(240, 150, 150, 255);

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

        public static Sprite PawCoin() => Paint("Icon_PawCoin", PaintPawCoin);

        /// <summary>The tutorial's pointer: a cream paw with a dark outline, which reads on wood, cream and night.</summary>
        public static Sprite Pointer() => Paint("Icon_Pointer", canvas =>
        {
            Paw(canvas, PawBrown, grow: 6f);
            Paw(canvas, Cream, grow: 0f);
        });

        private static void Paw(Canvas canvas, Color color, float grow)
        {
            canvas.Circle(64, 82, 24 + grow, color);
            canvas.Circle(32, 58, 12 + grow, color);
            canvas.Circle(50, 36, 13 + grow, color);
            canvas.Circle(78, 36, 13 + grow, color);
            canvas.Circle(96, 58, 12 + grow, color);
        }

        /// <summary>Mochi, the chef who hosts the tutorial: a calico cat in a chef's hat, painted at twice the icons' size.</summary>
        public static Sprite ChefPortrait() => Paint("Portrait_Chef", PaintChef, PortraitSize);

        private static void PaintChef(Canvas canvas)
        {
            // Ears behind the head, then the head, its calico patches and the face, then the hat over the brow.
            canvas.Triangle(new Vector2(52, 150), new Vector2(60, 70), new Vector2(112, 112), Outline);
            canvas.Triangle(new Vector2(204, 150), new Vector2(196, 70), new Vector2(144, 112), Outline);
            canvas.Triangle(new Vector2(64, 142), new Vector2(68, 86), new Vector2(104, 116), Cream);
            canvas.Triangle(new Vector2(192, 142), new Vector2(188, 86), new Vector2(152, 116), Cream);
            canvas.Triangle(new Vector2(74, 132), new Vector2(76, 100), new Vector2(98, 118), Blush);
            canvas.Triangle(new Vector2(182, 132), new Vector2(180, 100), new Vector2(158, 118), Blush);

            canvas.Circle(128, 164, 78, Outline);
            canvas.Circle(128, 164, 72, Cream);
            canvas.Circle(94, 142, 30, Ginger);
            canvas.Circle(166, 138, 26, Outline);

            canvas.Circle(102, 168, 9, Outline);
            canvas.Circle(154, 168, 9, Outline);
            canvas.Circle(105, 164, 3, Color.white);
            canvas.Circle(157, 164, 3, Color.white);
            canvas.Circle(84, 194, 11, Blush);
            canvas.Circle(172, 194, 11, Blush);
            canvas.Triangle(new Vector2(119, 186), new Vector2(137, 186), new Vector2(128, 196), Blush);
            canvas.Stroke(new Vector2(128, 196), new Vector2(117, 206), 4, Outline);
            canvas.Stroke(new Vector2(128, 196), new Vector2(139, 206), 4, Outline);
            canvas.Stroke(new Vector2(66, 188), new Vector2(34, 180), 3, Outline);
            canvas.Stroke(new Vector2(66, 198), new Vector2(34, 204), 3, Outline);
            canvas.Stroke(new Vector2(190, 188), new Vector2(222, 180), 3, Outline);
            canvas.Stroke(new Vector2(190, 198), new Vector2(222, 204), 3, Outline);

            Hat(canvas, Outline, grow: 5f);
            Hat(canvas, Color.white, grow: 0f);
        }

        private static void Hat(Canvas canvas, Color color, float grow)
        {
            canvas.Circle(96, 58, 30 + grow, color);
            canvas.Circle(160, 58, 30 + grow, color);
            canvas.Circle(128, 44, 36 + grow, color);
            canvas.RoundedBox(128, 92, 56 + grow, 18 + grow, 8, color);
        }

        private static void PaintPawCoin(Canvas canvas)
        {
            canvas.Circle(64, 64, 60, GoldRim);
            canvas.Circle(64, 62, 52, Gold);
            canvas.Circle(64, 76, 17, PawBrown);
            canvas.Circle(40, 54, 9, PawBrown);
            canvas.Circle(54, 40, 9.5f, PawBrown);
            canvas.Circle(74, 40, 9.5f, PawBrown);
            canvas.Circle(88, 54, 9, PawBrown);
        }

        /// <summary>The particle textures of the feedback effects: white, so the particles' colours tint them.</summary>
        public static Texture2D SoftDot() => PaintTexture("Particle_SoftDot", canvas => canvas.Glow(64, 64, 60, Glyph));

        public static Texture2D Ring() => PaintTexture("Particle_Ring", canvas =>
        {
            canvas.Circle(64, 64, 58, Glyph);
            canvas.Circle(64, 64, 46, Color.clear, erase: true);
        });

        // A four-pointed sparkle: two thin diamonds crossed, with a soft core.
        public static Texture2D Sparkle() => PaintTexture("Particle_Sparkle", canvas =>
        {
            canvas.Triangle(new Vector2(64, 4), new Vector2(76, 64), new Vector2(52, 64), Glyph);
            canvas.Triangle(new Vector2(64, 124), new Vector2(52, 64), new Vector2(76, 64), Glyph);
            canvas.Triangle(new Vector2(4, 64), new Vector2(64, 52), new Vector2(64, 76), Glyph);
            canvas.Triangle(new Vector2(124, 64), new Vector2(64, 76), new Vector2(64, 52), Glyph);
            canvas.Glow(64, 64, 26, Glyph);
        });

        public static Texture2D Heart() => PaintTexture("Particle_Heart", canvas =>
        {
            canvas.Circle(44, 48, 27, Glyph);
            canvas.Circle(84, 48, 27, Glyph);
            canvas.Triangle(new Vector2(19, 58), new Vector2(109, 58), new Vector2(64, 112), Glyph);
        });

        public static Texture2D Square() => PaintTexture("Particle_Square", canvas => canvas.RoundedBox(64, 64, 54, 54, 8, Glyph));

        public static Texture2D Coin() => PaintTexture("Particle_Coin", PaintPawCoin);

        private static Sprite Paint(string name, Action<Canvas> draw, int size = Size)
        {
            string path = Save(name, draw, size);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = size;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Texture2D PaintTexture(string name, Action<Canvas> draw)
        {
            string path = Save(name, draw, Size);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = Size;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static string Save(string name, Action<Canvas> draw, int size)
        {
            var canvas = new Canvas(size);
            draw(canvas);

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false);
            texture.SetPixels(canvas.Pixels);
            texture.Apply();
            byte[] png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);

            EditorAssets.EnsureFolder(Folder);
            string path = $"{Folder}/{name}.png";
            File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return path;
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

            public void Circle(float x, float y, float radius, Color color, bool erase = false) =>
                Fill(color, erase, (px, py) => radius - Vector2.Distance(new Vector2(px, py), new Vector2(x, y)));

            /// <summary>A soft round glow: full at the centre, fading out to the radius.</summary>
            public void Glow(float x, float y, float radius, Color color)
            {
                for (int py = 0; py < _size; py++)
                {
                    for (int px = 0; px < _size; px++)
                    {
                        float distance = Vector2.Distance(new Vector2(px + 0.5f, py + 0.5f), new Vector2(x, y)) / radius;
                        float alpha = Mathf.Clamp01(1f - distance);
                        Blend((_size - 1 - py) * _size + px, color, alpha * alpha);
                    }
                }
            }

            /// <summary>A filled triangle; the corners may come in either order.</summary>
            public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color) =>
                Fill(color, false, (px, py) =>
                {
                    var p = new Vector2(px, py);
                    float sign = Mathf.Sign(Cross(b - a, c - a));
                    return Mathf.Min(Mathf.Min(Edge(a, b, p, sign), Edge(b, c, p, sign)), Edge(c, a, p, sign));
                });

            private static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;

            // Signed distance inside one edge of a triangle.
            private static float Edge(Vector2 from, Vector2 to, Vector2 point, float sign) =>
                sign * Cross(to - from, point - from) / (to - from).magnitude;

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
                        if (erase)
                        {
                            Color below = Pixels[index];
                            below.a *= 1f - coverage;
                            Pixels[index] = below;
                            continue;
                        }

                        Blend(index, color, coverage);
                    }
                }
            }

            private void Blend(int index, Color color, float coverage)
            {
                Color below = Pixels[index];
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
