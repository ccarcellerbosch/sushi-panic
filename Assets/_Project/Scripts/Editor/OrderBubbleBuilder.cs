using SushiPanic.Domain.Orders;
using SushiPanic.Game;
using SushiPanic.Game.Dining;
using TMPro;
using UnityEngine;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the order bubble that floats above a table (spec §7): a slot per dish with its colour, level and tick,
    /// the VIP timer bar, and a collider so the player can tap it. The bubble's axes are the camera's (the view turns
    /// it that way), so -Z faces the player.
    /// </summary>
    internal static class OrderBubbleBuilder
    {
        private const float LevelFontSize = 2.2f;

        // Dishes are modelled 0.4-0.5 m wide; in a slot they shrink to the bubble's scale.
        private const float IconScale = 0.5f;
        private static readonly Vector3 IconPosition = new Vector3(0f, -0.04f, -0.12f);

        // Bigger than the bubble, so a finger catches it easily.
        private static readonly Vector3 TouchSize = new Vector3(0.72f, 0.5f, 0.12f);
        private static readonly Color TextColor = new Color32(58, 34, 26, 255);

        /// <summary>The materials of the bubble.</summary>
        public readonly struct Looks
        {
            public Looks(Material waiting, Material ready, Material tick, Material timer, Material timerTrack)
            {
                Waiting = waiting;
                Ready = ready;
                Tick = tick;
                Timer = timer;
                TimerTrack = timerTrack;
            }

            public Material Waiting { get; }
            public Material Ready { get; }
            public Material Tick { get; }
            public Material Timer { get; }
            public Material TimerTrack { get; }
        }

        public static OrderBubble Build(Transform parent, Vector3 localPosition, Looks looks)
        {
            var root = new GameObject("Order Bubble") { layer = GameLayers.Interactable };
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPosition;
            root.AddComponent<BoxCollider>().size = TouchSize;

            GameObject background = Flat(PrimitiveType.Sphere, "Background", root.transform, Vector3.zero, new Vector3(0.66f, 0.4f, 0.04f), looks.Waiting);

            var slots = new Object[Order.MaxDishes];
            var icons = new Object[Order.MaxDishes];
            var iconMeshes = new Object[Order.MaxDishes];
            var levels = new Object[Order.MaxDishes];
            var ticks = new Object[Order.MaxDishes];
            for (int index = 0; index < Order.MaxDishes; index++)
            {
                var slot = new GameObject($"Dish {index}");
                slot.transform.SetParent(root.transform, false);
                // A small copy of the dish, in front of the bubble; the view sets its model and keeps it upright.
                var icon = new GameObject("Icon");
                icon.transform.SetParent(slot.transform, false);
                icon.transform.localPosition = IconPosition;
                icon.transform.localScale = Vector3.one * IconScale;
                var iconMesh = icon.AddComponent<MeshFilter>();
                var iconRenderer = icon.AddComponent<MeshRenderer>();
                iconRenderer.sharedMaterial = looks.Waiting;
                iconRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                var labelObject = new GameObject("Level");
                labelObject.transform.SetParent(slot.transform, false);
                labelObject.transform.localPosition = new Vector3(0f, 0.02f, -0.05f);
                var label = labelObject.AddComponent<TextMeshPro>();
                label.rectTransform.sizeDelta = new Vector2(0.22f, 0.22f);
                label.fontSize = LevelFontSize;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.color = TextColor;
                label.text = "2";
                label.fontSharedMaterial = ItemPrefabBuilder.OutlinedLabel(label.fontSharedMaterial);

                // A check mark from two strokes, at the icon's top right.
                var tick = new GameObject("Tick");
                tick.transform.SetParent(slot.transform, false);
                tick.transform.localPosition = new Vector3(0.1f, 0.11f, -0.06f);
                Flat(PrimitiveType.Cube, "Short", tick.transform, new Vector3(-0.03f, -0.01f, 0f), new Vector3(0.06f, 0.025f, 0.01f), looks.Tick, -45f);
                Flat(PrimitiveType.Cube, "Long", tick.transform, new Vector3(0.02f, 0.015f, 0f), new Vector3(0.12f, 0.025f, 0.01f), looks.Tick, 50f);
                tick.SetActive(false);

                slots[index] = slot;
                icons[index] = iconRenderer;
                iconMeshes[index] = iconMesh;
                levels[index] = label;
                ticks[index] = tick;
            }

            var timer = new GameObject("Timer");
            timer.transform.SetParent(root.transform, false);
            timer.transform.localPosition = new Vector3(0f, -0.15f, -0.04f);
            Flat(PrimitiveType.Cube, "Track", timer.transform, Vector3.zero, new Vector3(0.44f, 0.04f, 0.01f), looks.TimerTrack);
            GameObject fill = Flat(PrimitiveType.Cube, "Fill", timer.transform, new Vector3(0f, 0f, -0.006f), new Vector3(0.42f, 0.028f, 0.01f), looks.Timer);
            timer.SetActive(false);

            GreyboxPrimitives.WithoutShadows(root.transform);
            var view = root.AddComponent<OrderBubble>();
            SerializedFields.Set(view, "_background", background.GetComponent<MeshRenderer>());
            SerializedFields.Set(view, "_waitingMaterial", looks.Waiting);
            SerializedFields.Set(view, "_readyMaterial", looks.Ready);
            SerializedFields.Set(view, "_slots", slots);
            SerializedFields.Set(view, "_icons", icons);
            SerializedFields.Set(view, "_iconMeshes", iconMeshes);
            SerializedFields.Set(view, "_levels", levels);
            SerializedFields.Set(view, "_ticks", ticks);
            SerializedFields.Set(view, "_timer", timer);
            SerializedFields.Set(view, "_timerFill", fill.transform);
            root.SetActive(false);
            return view;
        }

        private static GameObject Flat(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 size, Material material,
            float roll = 0f)
        {
            GameObject part = GreyboxPrimitives.Create(type, name, parent, position, size, material, keepCollider: false);
            part.transform.localRotation = Quaternion.Euler(0f, 0f, roll);
            return part;
        }
    }
}
