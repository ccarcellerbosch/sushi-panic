using UnityEngine;
using static SushiPanic.Editor.MeshComposer;

namespace SushiPanic.Editor
{
    /// <summary>
    /// The cats of the M8 mockup as single low-poly meshes, one per coat (spec §11: black, ginger, white, calico,
    /// grey), plus the chef in a hat. Chibi proportions: a head wider than the body, pink inner ears, a white muzzle,
    /// blush, and closed happy eyes. Facing +Z, feet on y = 0. One mesh per cat keeps a full room at one draw call a cat.
    /// </summary>
    internal static class CatMeshBuilder
    {
        private const int TriangleBudget = 8000;

        private static readonly Color Cream = new Color32(252, 248, 238, 255);
        private static readonly Color Pink = new Color32(244, 150, 160, 255);
        private static readonly Color Blush = new Color32(248, 170, 170, 255);
        private static readonly Color Eye = new Color32(52, 36, 36, 255);
        private static readonly Color HatWhite = new Color32(252, 252, 248, 255);

        private static readonly Coat[] Coats =
        {
            new Coat("Black", new Color32(64, 62, 72, 255)),
            new Coat("Ginger", new Color32(238, 152, 74, 255)),
            new Coat("White", new Color32(250, 246, 238, 255)),
            new Coat("Calico", new Color32(250, 246, 238, 255), new Color32(236, 146, 70, 255), new Color32(70, 64, 70, 255)),
            new Coat("Grey", new Color32(160, 160, 172, 255)),
        };

        /// <summary>The coat of a VIP: white, so their dark sunglasses show.</summary>
        public const int WhiteCoat = 2;

        /// <summary>Builds and saves one mesh per coat, in the order of spec §11.</summary>
        public static Mesh[] BuildCoats()
        {
            var meshes = new Mesh[Coats.Length];
            for (int index = 0; index < Coats.Length; index++)
            {
                Coat coat = Coats[index];
                meshes[index] = Save($"Cat_{coat.Name}", cat => Body(cat, coat));
            }

            return meshes;
        }

        public const int CalicoCoat = 3;
        public const int GreyCoat = 4;

        /// <summary>A chef: a cat of the given coat in a tall white hat.</summary>
        public static Mesh BuildChef(int coat) => Save($"Cat_Chef_{Coats[coat].Name}", cat =>
        {
            Body(cat, Coats[coat]);
            cat.Add(Cylinder, new Vector3(0f, 0.63f, 0.01f), new Vector3(0.3f, 0.1f, 0.3f), HatWhite);
            cat.Add(Sphere, new Vector3(0f, 0.74f, 0.01f), new Vector3(0.38f, 0.22f, 0.36f), HatWhite);
            cat.Add(Sphere, new Vector3(-0.09f, 0.76f, 0.03f), new Vector3(0.2f, 0.18f, 0.2f), HatWhite);
            cat.Add(Sphere, new Vector3(0.09f, 0.77f, -0.01f), new Vector3(0.2f, 0.18f, 0.2f), HatWhite);
        });

        private static Mesh Save(string name, System.Action<MeshComposer> build)
        {
            var cat = new MeshComposer();
            build(cat);
            if (cat.TriangleCount > TriangleBudget)
            {
                throw new System.InvalidOperationException($"{name} has {cat.TriangleCount} triangles; spec §11 allows {TriangleBudget}.");
            }

            return GreyboxMeshes.Store(name, cat.WriteTo);
        }

        private static void Body(MeshComposer cat, Coat coat)
        {
            Color fur = coat.Fur;

            // Body, belly and paws.
            cat.Add(Sphere, new Vector3(0f, 0.17f, 0f), new Vector3(0.36f, 0.34f, 0.32f), fur);
            cat.Add(Sphere, new Vector3(0f, 0.15f, 0.07f), new Vector3(0.24f, 0.24f, 0.2f), Cream);
            cat.Add(Sphere, new Vector3(-0.08f, 0.04f, 0.13f), new Vector3(0.09f, 0.07f, 0.1f), Cream);
            cat.Add(Sphere, new Vector3(0.08f, 0.04f, 0.13f), new Vector3(0.09f, 0.07f, 0.1f), Cream);

            // Tail, curling up behind.
            cat.Add(Cylinder, new Vector3(0f, 0.1f, -0.18f), new Vector3(0.06f, 0.16f, 0.06f), fur, new Vector3(-60f, 0f, 0f));
            cat.Add(Cylinder, new Vector3(0f, 0.2f, -0.25f), new Vector3(0.06f, 0.14f, 0.06f), fur, new Vector3(-15f, 0f, 0f));
            cat.Add(Sphere, new Vector3(0f, 0.27f, -0.26f), new Vector3(0.07f, 0.07f, 0.07f), coat.HasPatches ? coat.Dark : fur);

            // Head: wider than the body.
            cat.Add(Sphere, new Vector3(0f, 0.44f, 0.02f), new Vector3(0.46f, 0.38f, 0.4f), fur);
            Ear(cat, -1f, fur);
            Ear(cat, 1f, fur);

            if (coat.HasPatches)
            {
                cat.Add(Sphere, new Vector3(-0.11f, 0.53f, 0.03f), new Vector3(0.24f, 0.17f, 0.32f), coat.Bright);
                cat.Add(Sphere, new Vector3(0.12f, 0.55f, -0.02f), new Vector3(0.2f, 0.14f, 0.28f), coat.Dark);
                cat.Add(Sphere, new Vector3(0.06f, 0.22f, -0.07f), new Vector3(0.26f, 0.22f, 0.24f), coat.Bright);
            }

            // Face, on the front of the head.
            cat.Add(Sphere, new Vector3(0f, 0.39f, 0.18f), new Vector3(0.17f, 0.1f, 0.1f), Cream);
            cat.Add(Sphere, new Vector3(0f, 0.425f, 0.23f), new Vector3(0.04f, 0.028f, 0.02f), Pink);
            cat.Add(Sphere, new Vector3(-0.14f, 0.4f, 0.17f), new Vector3(0.07f, 0.04f, 0.03f), Blush);
            cat.Add(Sphere, new Vector3(0.14f, 0.4f, 0.17f), new Vector3(0.07f, 0.04f, 0.03f), Blush);
            ClosedEye(cat, -0.09f);
            ClosedEye(cat, 0.09f);
        }

        private static void Ear(MeshComposer cat, float side, Color fur)
        {
            var rotation = new Vector3(0f, 0f, -side * 18f);
            cat.Add(Cone, new Vector3(side * 0.13f, 0.63f, 0.02f), new Vector3(0.14f, 0.15f, 0.1f), fur, rotation);
            cat.Add(Cone, new Vector3(side * 0.128f, 0.62f, 0.045f), new Vector3(0.08f, 0.1f, 0.05f), Pink, rotation);
        }

        // A happy closed eye: two short strokes meeting in an upturned arc.
        private static void ClosedEye(MeshComposer cat, float x)
        {
            cat.Add(Box, new Vector3(x - 0.017f, 0.465f, 0.2f), new Vector3(0.04f, 0.013f, 0.02f), Eye, new Vector3(0f, 0f, 28f));
            cat.Add(Box, new Vector3(x + 0.017f, 0.465f, 0.2f), new Vector3(0.04f, 0.013f, 0.02f), Eye, new Vector3(0f, 0f, -28f));
        }

        private readonly struct Coat
        {
            public Coat(string name, Color fur)
                : this(name, fur, fur, fur)
            {
                HasPatches = false;
            }

            public Coat(string name, Color fur, Color bright, Color dark)
            {
                Name = name;
                Fur = fur;
                Bright = bright;
                Dark = dark;
                HasPatches = true;
            }

            public string Name { get; }
            public Color Fur { get; }
            public Color Bright { get; }
            public Color Dark { get; }
            public bool HasPatches { get; }
        }
    }
}
