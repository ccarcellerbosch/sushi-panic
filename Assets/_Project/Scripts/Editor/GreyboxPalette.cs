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
        private const string ParticleShader = "Universal Render Pipeline/Particles/Unlit";

        public readonly Material Base = Get("Base", new Color32(62, 48, 58, 255));
        /// <summary>White: the plank texture the room builder gives it carries the colour.</summary>
        public readonly Material Floor = Get("Floor", Color.white);
        public readonly Material Wall = Get("Wall", new Color32(246, 233, 210, 255));
        public readonly Material BoardFrame = Get("BoardFrame", new Color32(196, 70, 52, 255));
        public readonly Material TileLight = Get("TileLight", new Color32(250, 240, 220, 255));
        public readonly Material TileDark = Get("TileDark", new Color32(238, 222, 194, 255));
        public readonly Material SushiStation = Get("SushiStation", new Color32(196, 62, 48, 255));
        public readonly Material NoodleStation = Get("NoodleStation", new Color32(110, 142, 88, 255));
        public readonly Material TableWood = Get("TableWood", new Color32(124, 72, 46, 255));
        public readonly Material Cushion = Get("Cushion", new Color32(232, 178, 58, 255));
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

        // The room of the M8 mockup.
        public readonly Material Timber = Get("Timber", new Color32(182, 70, 46, 255));
        public readonly Material Paw = Get("Paw", new Color32(196, 52, 40, 255));
        public readonly Material Celadon = Get("Celadon", new Color32(150, 186, 150, 255));
        public readonly Material Blossom = Get("Blossom", new Color32(244, 176, 196, 255));
        public readonly Material Sage = Get("Sage", new Color32(120, 138, 108, 255));
        public readonly Material Noren = Get("Noren", new Color32(66, 104, 76, 255));
        public readonly Material Moss = Get("Moss", new Color32(52, 70, 50, 255));
        public readonly Material Leaf = Get("Leaf", new Color32(64, 104, 66, 255));
        public readonly Material Stone = Get("Stone", new Color32(150, 146, 140, 255));
        public readonly Material CushionGreen = Get("CushionGreen", new Color32(112, 146, 86, 255));
        public readonly Material Salmon = Get("Salmon", new Color32(246, 138, 96, 255));
        public readonly Material LightWood = Get("LightWood", new Color32(222, 176, 124, 255));

        /// <summary>Paper with a lamp behind it: the lattice window and the stone lantern.</summary>
        public readonly Material WindowGlow = Glowing("WindowGlow", new Color32(255, 222, 160, 255), 1.25f);

        /// <summary>Warm paper that glows on its own, so the lantern reads as lit at night.</summary>
        public readonly Material LanternGlow = Glowing("LanternGlow", new Color32(255, 190, 110, 255), 1.6f);


        /// <summary>Every model whose colours are in its vertex colours: the dishes and the cats.</summary>
        public readonly Material VertexColour = Load("VertexColour", "SushiPanic/Vertex Colour Lit");

        /// <summary>Baked glowing parts: unlit, their HDR colours in the vertex colours, so they bloom.</summary>
        public readonly Material VertexGlow = VertexColoured("VertexGlow");

        /// <summary>The stations' progress rings; each sets its own fill.</summary>
        public readonly Material RingFill = Load("RingFill", "SushiPanic/Ring Fill");

        /// <summary>Unlit, coloured by the backdrop mesh's vertices.</summary>
        public readonly Material Backdrop = VertexColoured("NightBackdrop");

        /// <summary>The footprint under a selected piece: where it may stand, and where it may not.</summary>
        public readonly Material FootprintAllowed = Get("FootprintAllowed", new Color32(96, 200, 110, 255));
        public readonly Material FootprintRefused = Get("FootprintRefused", new Color32(226, 76, 64, 255));

        /// <summary>The maneki-neko's white.</summary>
        public readonly Material FurWhite = Get("FurWhite", new Color32(246, 242, 234, 255));

        /// <summary>
        /// One colour per dish level, walking round the colour wheel so neighbouring levels never look alike. Every
        /// chain shares them; the UI uses them for the menu chips and the new-dish banner.
        /// </summary>
        public static Color[] LevelColors(int count)
        {
            var colors = new Color[count];
            for (int level = 1; level <= count; level++)
            {
                float hue = (level - 1) * LevelHueStep % 1f;
                colors[level - 1] = Color.HSVToRGB(hue, LevelSaturation, LevelValue);
            }

            return colors;
        }

        /// <summary>
        /// A particle material: the texture's shape, tinted by each particle's colour. Additive for light (flashes,
        /// sparkles), blended for things (puffs, hearts, coins, confetti).
        /// </summary>
        public static Material ParticleMaterial(string name, Texture2D texture, bool isAdditive)
        {
            Material material = Load(name, ParticleShader);
            material.SetColor(BaseColorId, Color.white);
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", isAdditive ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)(isAdditive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        // The particle shader multiplies by vertex colour, which the backdrop gradient is painted with.
        private static Material VertexColoured(string name)
        {
            Material material = Load(name, ParticleShader);
            material.SetColor(BaseColorId, Color.white);
            EditorUtility.SetDirty(material);
            return material;
        }

        public bool IsGlow(Material material) => material == LanternGlow || material == WindowGlow;

        // Unlit with an HDR colour: paper lit from inside needs no shading, and anything over 1 blooms. No emission
        // keyword to keep in sync, which a material reimport can silently turn off.
        private static Material Glowing(string name, Color color, float intensity)
        {
            Material material = Load(name, "Universal Render Pipeline/Unlit");
            // SetColor takes the colour as the inspector shows it and converts it to linear itself.
            material.SetColor(BaseColorId, color * intensity);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Get(string name, Color color)
        {
            Material material = Load(name, "Universal Render Pipeline/Lit");
            material.SetColor(BaseColorId, color);
            material.SetFloat(SmoothnessId, Smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Load(string name, string shaderName)
        {
            EditorAssets.EnsureFolder(Folder);
            string path = $"{Folder}/GB_{name}.mat";
            Shader shader = Shader.Find(shaderName) ?? throw new InvalidOperationException($"Shader '{shaderName}' not found.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = $"GB_{name}" };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            return material;
        }
    }
}
