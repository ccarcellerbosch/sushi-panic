using UnityEngine;
using static SushiPanic.Editor.GreyboxPrimitives;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the restaurant room around the floor plan, after the M8 mockup: plank floor, cream walls in a vermilion
    /// timber frame, glowing chochin lanterns with a paw print, a hanging scroll, a shelf, a lit lattice window, a noren in
    /// the doorway, and a small garden with a stone lantern outside. Decoration only: nothing here collides or takes
    /// floor cells, so the gameplay floor stays free.
    /// </summary>
    /// <remarks>Metres. X runs left to right; Z from the front of the diorama to the back wall.</remarks>
    internal static class RoomBuilder
    {
        public static readonly Vector2 FloorSize = new Vector2(7.2f, 9.6f);

        private const float WallHeight = 2.4f;
        private const float WallThickness = 0.2f;
        private const float DoorwayWidth = 1.2f;
        private const float PostSize = 0.14f;
        private const float BeamHeight = 0.16f;

        private static float HalfX => FloorSize.x * 0.5f;
        private static float HalfZ => FloorSize.y * 0.5f;

        /// <param name="doorwayZ">Middle of the doorway in the right wall, in front of the floor plan's entrance.</param>
        public static void Build(GreyboxPalette palette, float doorwayZ)
        {
            Transform root = Group("Environment");
            CreateShell(root, palette, doorwayZ);
            CreateTimber(root, palette, doorwayZ);
            CreateBackWall(root, palette);
            CreateRightWall(root, palette, doorwayZ);
            CreateGarden(root, palette);

            // Some 120 parts, one draw call: nothing in the room moves.
            MeshBaker.Bake(root, "Environment", palette);
        }

        private static void CreateShell(Transform root, GreyboxPalette palette, float doorwayZ)
        {
            Box("Diorama Base", root, new Vector3(0f, -0.3f, 0f), new Vector3(FloorSize.x + 0.8f, 0.5f, FloorSize.y + 0.8f), palette.Base);

            palette.Floor.SetTexture("_BaseMap", GreyboxTextures.FloorPlanks());
            palette.Floor.SetTextureScale("_BaseMap", new Vector2(FloorSize.x / GreyboxTextures.PlankTextureLengthMetres,
                FloorSize.y / GreyboxTextures.PlankTextureWidthMetres));
            Box("Floor", root, new Vector3(0f, -0.05f, 0f), new Vector3(FloorSize.x, 0.1f, FloorSize.y), palette.Floor);

            // Cut-away: walls only on the far sides (+Z back, +X right), so the camera always sees in.
            float wallY = WallHeight * 0.5f;
            Box("Back Wall", root, new Vector3(0f, wallY, HalfZ + WallThickness * 0.5f),
                new Vector3(FloorSize.x + WallThickness * 2f, WallHeight, WallThickness), palette.Wall);

            float rightX = HalfX + WallThickness * 0.5f;
            float doorwayMinZ = doorwayZ - DoorwayWidth * 0.5f;
            float doorwayMaxZ = doorwayZ + DoorwayWidth * 0.5f;
            float frontLength = doorwayMinZ + HalfZ;
            float backLength = HalfZ - doorwayMaxZ;
            Box("Right Wall", root, new Vector3(rightX, wallY, -HalfZ + frontLength * 0.5f),
                new Vector3(WallThickness, WallHeight, frontLength), palette.Wall);
            Box("Right Wall (Back)", root, new Vector3(rightX, wallY, doorwayMaxZ + backLength * 0.5f),
                new Vector3(WallThickness, WallHeight, backLength), palette.Wall);
            Box("Doorway Lintel", root, new Vector3(rightX, WallHeight - 0.25f, doorwayZ),
                new Vector3(WallThickness, 0.5f, DoorwayWidth), palette.Wall);
        }

        // Posts, top beams, wall caps and skirting, in the vermilion wood of the mockup.
        private static void CreateTimber(Transform root, GreyboxPalette palette, float doorwayZ)
        {
            Transform timber = Group("Timber", root);
            float backZ = HalfZ - 0.04f;
            float rightX = HalfX - 0.04f;
            float postY = WallHeight * 0.5f;

            foreach (float x in new[] { -HalfX + 0.05f, -2.1f, 1.6f, HalfX - 0.05f })
            {
                Box("Back Post", timber, new Vector3(x, postY, backZ), new Vector3(PostSize, WallHeight, 0.1f), palette.Timber);
            }

            float doorwayHalf = DoorwayWidth * 0.5f + PostSize * 0.5f;
            foreach (float z in new[] { -HalfZ + 0.05f, -2.2f, doorwayZ - doorwayHalf, doorwayZ + doorwayHalf })
            {
                Box("Right Post", timber, new Vector3(rightX, postY, z), new Vector3(0.1f, WallHeight, PostSize), palette.Timber);
            }

            float beamY = WallHeight - BeamHeight * 0.5f;
            Box("Back Beam", timber, new Vector3(0f, beamY, backZ), new Vector3(FloorSize.x, BeamHeight, 0.12f), palette.Timber);
            Box("Right Beam", timber, new Vector3(rightX, beamY, 0f), new Vector3(0.12f, BeamHeight, FloorSize.y), palette.Timber);
            Box("Back Cap", timber, new Vector3(0f, WallHeight + 0.03f, HalfZ + WallThickness * 0.5f),
                new Vector3(FloorSize.x + WallThickness * 2f + 0.04f, 0.06f, WallThickness + 0.04f), palette.DarkWood);
            Box("Right Cap", timber, new Vector3(HalfX + WallThickness * 0.5f, WallHeight + 0.03f, 0f),
                new Vector3(WallThickness + 0.04f, 0.06f, FloorSize.y + 0.04f), palette.DarkWood);
            Box("Back Skirting", timber, new Vector3(0f, 0.05f, backZ), new Vector3(FloorSize.x, 0.1f, 0.06f), palette.DarkWood);
        }

        private static void CreateBackWall(Transform root, GreyboxPalette palette)
        {
            Transform wall = Group("Back Wall Decor", root);
            float z = HalfZ - 0.18f;
            Lantern(wall, new Vector3(-1.4f, 1.85f, z), Quaternion.identity, palette);
            Lantern(wall, new Vector3(2.55f, 1.85f, z), Quaternion.identity, palette);
            Shelf(wall, new Vector3(-0.4f, 1.3f, HalfZ - 0.12f), palette);
            Scroll(wall, new Vector3(0.75f, 1.45f, HalfZ - 0.02f), palette);
        }

        private static void CreateRightWall(Transform root, GreyboxPalette palette, float doorwayZ)
        {
            Transform wall = Group("Right Wall Decor", root);

            // Turned so their fronts face into the room, like the ones on the back wall.
            Quaternion facingRoom = Quaternion.Euler(0f, 90f, 0f);
            float x = HalfX - 0.18f;
            Lantern(wall, new Vector3(x, 1.75f, doorwayZ - 1f), facingRoom, palette);
            Lantern(wall, new Vector3(x, 1.75f, doorwayZ + 1f), facingRoom, palette);
            LatticeWindow(wall, new Vector3(HalfX - 0.02f, 1.3f, doorwayZ + 2.2f), palette);
            Noren(wall, new Vector3(HalfX + 0.02f, WallHeight - 0.5f, doorwayZ), palette);
        }

        /// <summary>A glowing cream chochin with a red paw print on its front (local -Z faces the room).</summary>
        private static void Lantern(Transform parent, Vector3 position, Quaternion rotation, GreyboxPalette palette)
        {
            Transform lantern = Group("Lantern", parent);
            lantern.localPosition = position;
            lantern.localRotation = rotation;
            Cylinder("Cord", lantern, new Vector3(0f, 0.36f, 0f), 0.02f, 0.3f, palette.DarkWood);
            Cylinder("Cap", lantern, new Vector3(0f, 0.21f, 0f), 0.2f, 0.05f, palette.DarkWood);
            Create(PrimitiveType.Sphere, "Paper", lantern, Vector3.zero, new Vector3(0.38f, 0.42f, 0.38f), palette.LanternGlow, keepCollider: false);
            Cylinder("Base", lantern, new Vector3(0f, -0.21f, 0f), 0.2f, 0.05f, palette.DarkWood);

            Transform paw = Group("Paw", lantern);
            paw.localPosition = new Vector3(0f, -0.02f, -0.185f);
            Create(PrimitiveType.Sphere, "Pad", paw, Vector3.zero, new Vector3(0.09f, 0.075f, 0.02f), palette.Paw, keepCollider: false);
            Create(PrimitiveType.Sphere, "Toe L", paw, new Vector3(-0.05f, 0.065f, 0.004f), new Vector3(0.035f, 0.04f, 0.02f), palette.Paw, keepCollider: false);
            Create(PrimitiveType.Sphere, "Toe M", paw, new Vector3(0f, 0.085f, 0.006f), new Vector3(0.035f, 0.04f, 0.02f), palette.Paw, keepCollider: false);
            Create(PrimitiveType.Sphere, "Toe R", paw, new Vector3(0.05f, 0.065f, 0.004f), new Vector3(0.035f, 0.04f, 0.02f), palette.Paw, keepCollider: false);
        }

        // A wall shelf with a little maneki-neko, a stack of bowls and a blossom vase.
        private static void Shelf(Transform parent, Vector3 position, GreyboxPalette palette)
        {
            Transform shelf = Group("Shelf", parent);
            shelf.localPosition = position;
            Box("Board", shelf, Vector3.zero, new Vector3(0.95f, 0.05f, 0.22f), palette.Timber);
            Box("Bracket L", shelf, new Vector3(-0.36f, -0.09f, 0.06f), new Vector3(0.04f, 0.14f, 0.1f), palette.DarkWood);
            Box("Bracket R", shelf, new Vector3(0.36f, -0.09f, 0.06f), new Vector3(0.04f, 0.14f, 0.1f), palette.DarkWood);

            Transform maneki = Group("Mini Maneki", shelf);
            maneki.localPosition = new Vector3(-0.28f, 0.025f, 0f);
            maneki.localScale = Vector3.one * 0.38f;
            FurnitureBuilder.BuildManekiNeko(maneki, palette);

            Cylinder("Bowl 1", shelf, new Vector3(0.05f, 0.05f, 0f), 0.16f, 0.05f, palette.Celadon);
            Cylinder("Bowl 2", shelf, new Vector3(0.05f, 0.1f, 0f), 0.15f, 0.05f, palette.Celadon);
            Cylinder("Vase", shelf, new Vector3(0.3f, 0.1f, 0f), 0.1f, 0.15f, palette.Wall);
            Cylinder("Twig", shelf, new Vector3(0.3f, 0.26f, 0f), 0.015f, 0.2f, palette.DarkWood);
            Create(PrimitiveType.Sphere, "Blossom 1", shelf, new Vector3(0.26f, 0.33f, 0f), Vector3.one * 0.07f, palette.Blossom, keepCollider: false);
            Create(PrimitiveType.Sphere, "Blossom 2", shelf, new Vector3(0.34f, 0.37f, 0f), Vector3.one * 0.06f, palette.Blossom, keepCollider: false);
            Create(PrimitiveType.Sphere, "Blossom 3", shelf, new Vector3(0.31f, 0.28f, -0.02f), Vector3.one * 0.05f, palette.Blossom, keepCollider: false);
        }

        // A hanging scroll: sage mount, cream panel, a dark branch with blossoms.
        private static void Scroll(Transform parent, Vector3 position, GreyboxPalette palette)
        {
            Transform scroll = Group("Scroll", parent);
            scroll.localPosition = position;
            Box("Rod Top", scroll, new Vector3(0f, 0.44f, -0.02f), new Vector3(0.58f, 0.035f, 0.035f), palette.DarkWood);
            Box("Mount", scroll, new Vector3(0f, 0f, 0f), new Vector3(0.48f, 0.84f, 0.012f), palette.Sage);
            Box("Panel", scroll, new Vector3(0f, 0.02f, -0.008f), new Vector3(0.38f, 0.64f, 0.01f), palette.Wall);
            Box("Branch", scroll, new Vector3(-0.02f, 0.04f, -0.015f), new Vector3(0.025f, 0.42f, 0.006f), palette.DarkWood).localRotation = Quaternion.Euler(0f, 0f, -25f);
            Create(PrimitiveType.Sphere, "Blossom 1", scroll, new Vector3(0.06f, 0.18f, -0.018f), new Vector3(0.06f, 0.06f, 0.01f), palette.Blossom, keepCollider: false);
            Create(PrimitiveType.Sphere, "Blossom 2", scroll, new Vector3(-0.06f, -0.06f, -0.018f), new Vector3(0.05f, 0.05f, 0.01f), palette.Blossom, keepCollider: false);
            Create(PrimitiveType.Sphere, "Blossom 3", scroll, new Vector3(0.02f, 0.06f, -0.018f), new Vector3(0.045f, 0.045f, 0.01f), palette.Blossom, keepCollider: false);
            Box("Rod Bottom", scroll, new Vector3(0f, -0.44f, -0.02f), new Vector3(0.54f, 0.04f, 0.04f), palette.DarkWood);
        }

        // Shoji lattice over warm light, as if a lamp burned in the next room.
        private static void LatticeWindow(Transform parent, Vector3 position, GreyboxPalette palette)
        {
            Transform window = Group("Lattice Window", parent);
            window.localPosition = position;
            Box("Light", window, Vector3.zero, new Vector3(0.02f, 0.9f, 1.0f), palette.WindowGlow);
            Box("Frame Top", window, new Vector3(-0.03f, 0.47f, 0f), new Vector3(0.06f, 0.06f, 1.1f), palette.Timber);
            Box("Frame Bottom", window, new Vector3(-0.03f, -0.47f, 0f), new Vector3(0.06f, 0.06f, 1.1f), palette.Timber);
            Box("Frame Front", window, new Vector3(-0.03f, 0f, -0.52f), new Vector3(0.06f, 1f, 0.06f), palette.Timber);
            Box("Frame Back", window, new Vector3(-0.03f, 0f, 0.52f), new Vector3(0.06f, 1f, 0.06f), palette.Timber);
            for (int bar = 1; bar <= 3; bar++)
            {
                float offset = bar / 4f;
                Box("Bar V", window, new Vector3(-0.025f, 0f, -0.5f + offset), new Vector3(0.025f, 0.9f, 0.025f), palette.Timber);
                Box("Bar H", window, new Vector3(-0.025f, -0.45f + offset * 0.9f, 0f), new Vector3(0.025f, 0.025f, 1f), palette.Timber);
            }
        }

        // Three green panels hanging in the doorway, with a cream circle on the middle one, high above the cats.
        private static void Noren(Transform parent, Vector3 top, GreyboxPalette palette)
        {
            Transform noren = Group("Noren", parent);
            noren.localPosition = top;
            const float panelHeight = 0.62f;
            const float panelWidth = 0.38f;
            for (int panel = -1; panel <= 1; panel++)
            {
                Box($"Panel {panel + 1}", noren, new Vector3(0f, -panelHeight * 0.5f, panel * (panelWidth + 0.02f)),
                    new Vector3(0.02f, panelHeight, panelWidth), palette.Noren);
            }

            GameObject emblem = Create(PrimitiveType.Cylinder, "Emblem", noren, new Vector3(-0.015f, -panelHeight * 0.45f, 0f),
                new Vector3(0.2f, 0.005f, 0.2f), palette.Wall, keepCollider: false);
            emblem.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        // Outside the front-left corner: bushes and a glowing stone lantern, like the mockup's garden.
        private static void CreateGarden(Transform root, GreyboxPalette palette)
        {
            Transform garden = Group("Garden", root);
            garden.localPosition = new Vector3(-HalfX - 0.75f, 0f, -HalfZ + 1.3f);
            Box("Ground", garden, new Vector3(0f, -0.15f, 0f), new Vector3(1.4f, 0.3f, 2.8f), palette.Moss);
            Create(PrimitiveType.Sphere, "Bush 1", garden, new Vector3(0.1f, 0.18f, -0.9f), new Vector3(0.7f, 0.5f, 0.6f), palette.Leaf, keepCollider: false);
            Create(PrimitiveType.Sphere, "Bush 2", garden, new Vector3(-0.2f, 0.22f, 0.8f), new Vector3(0.8f, 0.6f, 0.7f), palette.Leaf, keepCollider: false);
            Create(PrimitiveType.Sphere, "Bush 3", garden, new Vector3(0.25f, 0.14f, 1.2f), new Vector3(0.5f, 0.38f, 0.5f), palette.Leaf, keepCollider: false);

            Transform toro = Group("Stone Lantern", garden);
            toro.localPosition = new Vector3(0.15f, 0f, -0.1f);
            Box("Foot", toro, new Vector3(0f, 0.06f, 0f), new Vector3(0.32f, 0.12f, 0.32f), palette.Stone);
            Cylinder("Pillar", toro, new Vector3(0f, 0.3f, 0f), 0.14f, 0.36f, palette.Stone);
            Box("Light", toro, new Vector3(0f, 0.58f, 0f), new Vector3(0.24f, 0.2f, 0.24f), palette.WindowGlow);
            Box("Roof", toro, new Vector3(0f, 0.72f, 0f), new Vector3(0.42f, 0.08f, 0.42f), palette.Stone);
            Create(PrimitiveType.Sphere, "Finial", toro, new Vector3(0f, 0.8f, 0f), Vector3.one * 0.09f, palette.Stone, keepCollider: false);
        }
    }
}
