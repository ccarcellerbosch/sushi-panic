using System;
using UnityEngine;
using static SushiPanic.Editor.MeshComposer;

namespace SushiPanic.Editor
{
    /// <summary>
    /// The dishes of spec §6 as low-poly models, after the M8 mockup: eight per chain, each one mesh with its colours
    /// in the vertex colours, so a board full of dishes stays one draw call per item. Sizes in metres; a dish stands on
    /// y = 0 and fits a 0.6 m board cell. Levels past the modelled ones reuse the last model (see DishCatalogue).
    /// </summary>
    internal static class DishMeshBuilder
    {
        private const int TriangleBudget = 2000;

        // A soft dark patch under every dish, part of its mesh: it grounds the dish like a shadow, for free. Real
        // shadows from a full board of dishes would double their draw calls.
        private static readonly Color ContactShadow = new Color32(196, 168, 136, 255);
        private const float ContactShadowDiameter = 0.44f;

        private static readonly Color Rice = new Color32(252, 250, 242, 255);
        private static readonly Color Salmon = new Color32(252, 142, 92, 255);
        private static readonly Color SalmonStripe = new Color32(255, 214, 190, 255);
        private static readonly Color Tuna = new Color32(214, 56, 66, 255);
        private static readonly Color Nori = new Color32(38, 50, 42, 255);
        private static readonly Color Leaf = new Color32(112, 172, 92, 255);
        private static readonly Color Plate = new Color32(248, 242, 230, 255);
        private static readonly Color PlateRim = new Color32(96, 128, 176, 255);
        private static readonly Color Celadon = new Color32(170, 204, 170, 255);
        private static readonly Color Board = new Color32(214, 164, 108, 255);
        private static readonly Color Bamboo = new Color32(206, 178, 116, 255);
        private static readonly Color BambooSlat = new Color32(170, 138, 82, 255);
        private static readonly Color Egg = new Color32(252, 214, 84, 255);
        private static readonly Color Yolk = new Color32(250, 150, 40, 255);
        private static readonly Color EggWhite = new Color32(252, 250, 244, 255);
        private static readonly Color Cucumber = new Color32(120, 182, 92, 255);
        private static readonly Color Tobiko = new Color32(250, 120, 50, 255);
        private static readonly Color Noodle = new Color32(246, 220, 140, 255);
        private static readonly Color Udon = new Color32(250, 244, 222, 255);
        private static readonly Color Soba = new Color32(150, 122, 96, 255);
        private static readonly Color FriedNoodle = new Color32(184, 114, 60, 255);
        private static readonly Color Onion = new Color32(112, 176, 80, 255);
        private static readonly Color Tofu = new Color32(228, 164, 72, 255);
        private static readonly Color Kamaboko = new Color32(244, 150, 170, 255);
        private static readonly Color Ginger = new Color32(226, 72, 84, 255);
        private static readonly Color Corn = new Color32(252, 210, 72, 255);
        private static readonly Color Chashu = new Color32(212, 148, 124, 255);
        private static readonly Color ChashuRim = new Color32(146, 82, 58, 255);
        private static readonly Color BowlRed = new Color32(196, 58, 44, 255);
        private static readonly Color BowlCream = new Color32(244, 236, 220, 255);
        private static readonly Color BowlBlack = new Color32(52, 40, 40, 255);
        private static readonly Color BowlBrown = new Color32(112, 64, 44, 255);
        private static readonly Color Dashi = new Color32(214, 160, 96, 255);
        private static readonly Color Shoyu = new Color32(168, 96, 48, 255);
        private static readonly Color Miso = new Color32(222, 146, 70, 255);
        private static readonly Color Tonkotsu = new Color32(244, 230, 204, 255);

        /// <summary>Builds and saves the models of a chain, in level order. Chain 0 is sushi, chain 1 noodles.</summary>
        public static Mesh[] Build(int chain)
        {
            Action<MeshComposer>[] recipes = chain % 2 == 0 ? SushiRecipes : NoodleRecipes;
            var meshes = new Mesh[recipes.Length];
            for (int level = 0; level < recipes.Length; level++)
            {
                var composer = new MeshComposer();
                composer.Add(Cylinder, new Vector3(0f, 0.001f, 0f), new Vector3(ContactShadowDiameter, 0.002f, ContactShadowDiameter), ContactShadow);
                recipes[level](composer);
                if (composer.TriangleCount > TriangleBudget)
                {
                    throw new InvalidOperationException(
                        $"Dish {chain}-{level + 1} has {composer.TriangleCount} triangles; spec §11 allows {TriangleBudget}.");
                }

                meshes[level] = GreyboxMeshes.Store($"Dish_{chain}_{level + 1:00}", composer.WriteTo);
            }

            return meshes;
        }

        private static readonly Action<MeshComposer>[] SushiRecipes =
        {
            // 1 Salmon Sashimi: a slice on a leaf.
            dish =>
            {
                dish.Add(Sphere, new Vector3(0f, 0.015f, 0f), new Vector3(0.38f, 0.03f, 0.26f), Leaf);
                SalmonSlice(dish, new Vector3(0f, 0.05f, 0f), 0f, 1f);
            },

            // 2 Sashimi Trio: three slices fanned on a plate.
            dish =>
            {
                RoundPlate(dish, 0.42f);
                SalmonSlice(dish, new Vector3(-0.09f, 0.06f, 0.03f), 25f, 0.85f);
                SalmonSlice(dish, new Vector3(0f, 0.065f, -0.02f), 0f, 0.85f);
                SalmonSlice(dish, new Vector3(0.09f, 0.06f, 0.03f), -25f, 0.85f);
            },

            // 3 Salmon Maki: one piece.
            dish => MakiPiece(dish, Vector3.zero, 0.22f, 0.15f, Salmon),

            // 4 Maki Set: three pieces on a wooden board.
            dish =>
            {
                dish.Add(Box, new Vector3(0f, 0.02f, 0f), new Vector3(0.46f, 0.04f, 0.22f), Board);
                for (int piece = -1; piece <= 1; piece++)
                {
                    MakiPiece(dish, new Vector3(piece * 0.14f, 0.04f, 0f), 0.13f, 0.1f, piece == 0 ? Cucumber : Salmon);
                }
            },

            // 5 Futomaki: two thick slices with a colourful filling.
            dish =>
            {
                RoundPlate(dish, 0.44f);
                for (int piece = 0; piece < 2; piece++)
                {
                    float x = piece == 0 ? -0.09f : 0.09f;
                    dish.Add(Cylinder, new Vector3(x, 0.09f, 0f), new Vector3(0.17f, 0.12f, 0.17f), Nori);
                    dish.Add(Cylinder, new Vector3(x, 0.151f, 0f), new Vector3(0.15f, 0.005f, 0.15f), Rice);
                    dish.Add(Box, new Vector3(x - 0.025f, 0.156f, 0f), new Vector3(0.035f, 0.01f, 0.05f), Egg);
                    dish.Add(Box, new Vector3(x + 0.025f, 0.156f, 0f), new Vector3(0.035f, 0.01f, 0.05f), Cucumber);
                    dish.Add(Box, new Vector3(x, 0.157f, 0.03f), new Vector3(0.05f, 0.01f, 0.03f), Salmon);
                }
            },

            // 6 Tuna Nigiri.
            dish => Nigiri(dish, Vector3.zero, Tuna, 1.1f),

            // 7 Nigiri Pair: salmon and tuna on a celadon plate.
            dish =>
            {
                dish.Add(Box, new Vector3(0f, 0.015f, 0f), new Vector3(0.46f, 0.03f, 0.26f), Celadon);
                Nigiri(dish, new Vector3(-0.1f, 0.03f, 0f), Salmon, 0.85f);
                Nigiri(dish, new Vector3(0.1f, 0.03f, 0f), Tuna, 0.85f);
            },

            // 8 Uramaki: rice outside, fish roe on top, on a long plate.
            dish =>
            {
                dish.Add(Box, new Vector3(0f, 0.015f, 0f), new Vector3(0.48f, 0.03f, 0.22f), Plate);
                for (int piece = -1; piece <= 1; piece++)
                {
                    float x = piece * 0.14f;
                    dish.Add(Cylinder, new Vector3(x, 0.08f, 0f), new Vector3(0.13f, 0.1f, 0.13f), Rice);
                    dish.Add(Cylinder, new Vector3(x, 0.132f, 0f), new Vector3(0.13f, 0.006f, 0.13f), Tobiko);
                    dish.Add(Cylinder, new Vector3(x, 0.136f, 0f), new Vector3(0.07f, 0.006f, 0.07f), Nori);
                    dish.Add(Cylinder, new Vector3(x, 0.14f, 0f), new Vector3(0.04f, 0.006f, 0.04f), Salmon);
                }
            },
        };

        private static readonly Action<MeshComposer>[] NoodleRecipes =
        {
            // 1 Fresh Noodles: a nest on a wooden tray.
            dish =>
            {
                dish.Add(Box, new Vector3(0f, 0.015f, 0f), new Vector3(0.4f, 0.03f, 0.3f), Board);
                Nest(dish, new Vector3(0f, 0.03f, 0f), 0.2f, Noodle, 3);
            },

            // 2 Zaru Soba: a heap on a slatted bamboo tray, with nori strips.
            dish =>
            {
                dish.Add(Box, new Vector3(0f, 0.02f, 0f), new Vector3(0.42f, 0.04f, 0.42f), Bamboo);
                for (int slat = -2; slat <= 2; slat++)
                {
                    dish.Add(Box, new Vector3(slat * 0.08f, 0.042f, 0f), new Vector3(0.015f, 0.006f, 0.4f), BambooSlat);
                }

                Nest(dish, new Vector3(0f, 0.045f, 0f), 0.22f, Soba, 3);
                dish.Add(Box, new Vector3(-0.02f, 0.13f, 0f), new Vector3(0.09f, 0.008f, 0.02f), Nori, new Vector3(0f, 30f, 0f));
                dish.Add(Box, new Vector3(0.03f, 0.13f, 0.02f), new Vector3(0.09f, 0.008f, 0.02f), Nori, new Vector3(0f, -40f, 0f));
            },

            // 3 Kake Udon: thick noodles in dashi.
            dish =>
            {
                Bowl(dish, BowlBrown, Dashi);
                Noodles(dish, Udon, 0.07f);
                Scallions(dish);
            },

            // 4 Kitsune Udon: with a fried tofu pocket and fish cake.
            dish =>
            {
                Bowl(dish, BowlBrown, Dashi);
                Noodles(dish, Udon, 0.07f);
                dish.Add(Box, new Vector3(-0.04f, 0.165f, 0.02f), new Vector3(0.17f, 0.03f, 0.12f), Tofu, new Vector3(0f, 20f, 0f));
                dish.Add(Cylinder, new Vector3(0.08f, 0.162f, -0.05f), new Vector3(0.07f, 0.02f, 0.07f), Kamaboko);
                Scallions(dish);
            },

            // 5 Yakisoba: fried noodles heaped on a plate, with pickled ginger.
            dish =>
            {
                dish.Add(Cylinder, new Vector3(0f, 0.0125f, 0f), new Vector3(0.44f, 0.025f, 0.32f), Plate);
                dish.Add(Sphere, new Vector3(0f, 0.06f, 0f), new Vector3(0.3f, 0.11f, 0.22f), FriedNoodle);
                Nest(dish, new Vector3(0f, 0.07f, 0f), 0.18f, FriedNoodle, 2);
                dish.Add(Box, new Vector3(0.05f, 0.125f, -0.02f), new Vector3(0.05f, 0.012f, 0.04f), Ginger, new Vector3(0f, 30f, 0f));
                dish.Add(Box, new Vector3(-0.05f, 0.12f, 0.03f), new Vector3(0.05f, 0.012f, 0.04f), Cucumber, new Vector3(0f, -20f, 0f));
            },

            // 6 Shoyu Ramen: soy broth, an egg, a sheet of nori.
            dish =>
            {
                Bowl(dish, BowlRed, Shoyu);
                Noodles(dish, Noodle, 0.05f);
                RamenEgg(dish, new Vector3(0.07f, 0.16f, -0.03f));
                NoriSheet(dish);
                Scallions(dish);
            },

            // 7 Miso Ramen: miso broth, corn, an egg and butter.
            dish =>
            {
                Bowl(dish, BowlCream, Miso);
                Noodles(dish, Noodle, 0.05f);
                for (int kernel = 0; kernel < 6; kernel++)
                {
                    float angle = kernel * 1.05f;
                    dish.Add(Box, new Vector3(-0.07f + Mathf.Cos(angle) * 0.035f, 0.165f, 0.02f + Mathf.Sin(angle) * 0.035f),
                        new Vector3(0.025f, 0.02f, 0.025f), Corn);
                }

                dish.Add(Box, new Vector3(0f, 0.17f, -0.07f), new Vector3(0.05f, 0.03f, 0.05f), Egg);
                RamenEgg(dish, new Vector3(0.08f, 0.16f, 0.02f));
                Scallions(dish);
            },

            // 8 Tonkotsu Ramen: creamy pork broth, chashu, egg and nori.
            dish =>
            {
                Bowl(dish, BowlBlack, Tonkotsu);
                Noodles(dish, Noodle, 0.05f);
                for (int slice = 0; slice < 2; slice++)
                {
                    var position = new Vector3(-0.06f + slice * 0.05f, 0.162f + slice * 0.006f, 0.03f - slice * 0.04f);
                    dish.Add(Cylinder, position, new Vector3(0.1f, 0.02f, 0.1f), ChashuRim, new Vector3(0f, 0f, slice * 8f));
                    dish.Add(Cylinder, position + Vector3.up * 0.011f, new Vector3(0.085f, 0.004f, 0.085f), Chashu);
                }

                RamenEgg(dish, new Vector3(0.08f, 0.16f, -0.02f));
                NoriSheet(dish);
                Scallions(dish);
            },
        };

        private static void RoundPlate(MeshComposer dish, float diameter)
        {
            dish.Add(Cylinder, new Vector3(0f, 0.0125f, 0f), new Vector3(diameter, 0.025f, diameter), PlateRim);
            dish.Add(Cylinder, new Vector3(0f, 0.026f, 0f), new Vector3(diameter - 0.05f, 0.004f, diameter - 0.05f), Plate);
        }

        // A slab of salmon with two pale fat stripes across its top.
        private static void SalmonSlice(MeshComposer dish, Vector3 position, float yaw, float size)
        {
            var rotation = new Vector3(0f, yaw, 0f);
            Quaternion turn = Quaternion.Euler(rotation);
            dish.Add(Box, position, new Vector3(0.22f, 0.05f, 0.11f) * size, Salmon, rotation);
            for (int stripe = -1; stripe <= 1; stripe += 2)
            {
                Vector3 offset = turn * new Vector3(stripe * 0.04f * size, 0.026f * size, 0f);
                dish.Add(Box, position + offset, new Vector3(0.012f, 0.004f, 0.1f) * size, SalmonStripe, rotation + new Vector3(0f, 25f, 0f));
            }
        }

        // Nori wrap, rice top, the filling in the middle.
        private static void MakiPiece(MeshComposer dish, Vector3 position, float diameter, float height, Color filling)
        {
            dish.Add(Cylinder, position + Vector3.up * (height * 0.5f), new Vector3(diameter, height, diameter), Nori);
            dish.Add(Cylinder, position + Vector3.up * (height + 0.002f), new Vector3(diameter * 0.86f, 0.004f, diameter * 0.86f), Rice);
            dish.Add(Cylinder, position + Vector3.up * (height + 0.005f), new Vector3(diameter * 0.36f, 0.006f, diameter * 0.36f), filling);
        }

        // A mound of rice with a slice of fish draped over it.
        private static void Nigiri(MeshComposer dish, Vector3 position, Color fish, float size)
        {
            dish.Add(Sphere, position + new Vector3(0f, 0.045f, 0f) * size, new Vector3(0.2f, 0.09f, 0.11f) * size, Rice);
            dish.Add(Sphere, position + new Vector3(0f, 0.08f, 0f) * size, new Vector3(0.24f, 0.05f, 0.13f) * size, fish);
            if (fish == Salmon)
            {
                dish.Add(Box, position + new Vector3(-0.03f, 0.104f, 0f) * size, new Vector3(0.012f, 0.004f, 0.1f) * size, SalmonStripe,
                    new Vector3(0f, 25f, 0f));
                dish.Add(Box, position + new Vector3(0.03f, 0.104f, 0f) * size, new Vector3(0.012f, 0.004f, 0.1f) * size, SalmonStripe,
                    new Vector3(0f, 25f, 0f));
            }
        }

        // Coiled noodles: rings of shrinking size stacked into a nest.
        private static void Nest(MeshComposer dish, Vector3 position, float diameter, Color colour, int layers)
        {
            for (int layer = 0; layer < layers; layer++)
            {
                float size = diameter * (1f - layer * 0.22f);
                dish.Add(Ring, position + Vector3.up * (0.02f + layer * 0.025f), new Vector3(size, size * 0.7f, size), colour,
                    new Vector3(0f, layer * 40f, 0f));
            }

            dish.Add(Sphere, position + Vector3.up * (0.02f + layers * 0.02f), new Vector3(diameter * 0.5f, 0.05f, diameter * 0.5f), colour);
        }

        private static void Bowl(MeshComposer dish, Color bowl, Color broth)
        {
            dish.Add(MeshComposer.Bowl, Vector3.zero, new Vector3(0.42f, 0.17f, 0.42f), bowl);
            dish.Add(Cylinder, new Vector3(0f, 0.004f, 0f), new Vector3(0.24f, 0.008f, 0.24f), bowl);
            dish.Add(Cylinder, new Vector3(0f, 0.14f, 0f), new Vector3(0.37f, 0.006f, 0.37f), broth);
        }

        private static void Noodles(MeshComposer dish, Color colour, float tube)
        {
            dish.Add(Ring, new Vector3(-0.02f, 0.148f, 0.04f), new Vector3(0.16f, tube * 2f, 0.12f), colour, new Vector3(0f, 20f, 0f));
            dish.Add(Ring, new Vector3(0.01f, 0.15f, 0.02f), new Vector3(0.11f, tube * 2f, 0.09f), colour, new Vector3(0f, -30f, 0f));
        }

        // Half an egg: white with an orange yolk, lying cut side up.
        private static void RamenEgg(MeshComposer dish, Vector3 position)
        {
            dish.Add(Sphere, position, new Vector3(0.09f, 0.045f, 0.07f), EggWhite);
            dish.Add(Cylinder, position + Vector3.up * 0.022f, new Vector3(0.045f, 0.004f, 0.035f), Yolk);
        }

        // A sheet of nori leaning on the back of the bowl.
        private static void NoriSheet(MeshComposer dish) =>
            dish.Add(Box, new Vector3(-0.02f, 0.2f, 0.13f), new Vector3(0.12f, 0.12f, 0.008f), Nori, new Vector3(-20f, 0f, 0f));

        private static void Scallions(MeshComposer dish)
        {
            for (int bit = 0; bit < 5; bit++)
            {
                float angle = bit * 1.3f;
                dish.Add(Cylinder, new Vector3(Mathf.Cos(angle) * 0.1f, 0.152f, Mathf.Sin(angle) * 0.1f - 0.02f),
                    new Vector3(0.025f, 0.008f, 0.025f), Onion);
            }
        }
    }
}
