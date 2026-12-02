using SushiPanic.Domain.Floor;
using SushiPanic.Game.Dining;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.UI;
using UnityEngine;
using static SushiPanic.Editor.GreyboxPrimitives;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the dining area from the rules' floor plan (spec §9): the floor grid, one order bubble per table slot,
    /// and the view that seats the customers. Tables are furniture (see <see cref="FurnitureBuilder"/>): the player
    /// moves them, so nothing here depends on where they stand.
    /// </summary>
    internal static class DiningBuilder
    {
        public const float CellSize = 0.5f;
        public const float StoolHeight = 0.32f;

        // High enough to clear the face of the customer seated behind the table.
        public const float BubbleHeight = 2.0f;

        /// <summary>The floor grid, centred on the diorama floor.</summary>
        public static DiningFloor CreateFloor(FloorPlan plan)
        {
            var floor = new GameObject("Dining Floor").AddComponent<DiningFloor>();
            floor.transform.position = new Vector3(-plan.Columns * CellSize * 0.5f, 0f, -plan.Rows * CellSize * 0.5f);
            floor.Configure(plan.Columns, plan.Rows, CellSize);
            return floor;
        }

        /// <summary>One bubble per table slot, in slot order. The view moves each above its table when customers come.</summary>
        public static OrderBubble[] CreateBubbles(int tableSlots, OrderBubbleBuilder.Looks looks)
        {
            Transform root = Group("Order Bubbles");
            var bubbles = new OrderBubble[tableSlots];
            for (int slot = 0; slot < tableSlots; slot++)
            {
                bubbles[slot] = OrderBubbleBuilder.Build(root, new Vector3(0f, BubbleHeight, 0f), looks);
                bubbles[slot].name = $"Order Bubble {slot}";
            }

            return bubbles;
        }

        public static DiningView CreateView(DiningFloor floor, CustomerView customerPrefab, OrderBubble[] bubbles, DishCatalogue dishes,
            FeelConfig feel, VfxPlayer vfx, MessageToastView toast, Camera camera, Mesh[] coats, Mesh vipCoat)
        {
            var view = new GameObject("Dining View").AddComponent<DiningView>();
            SerializedFields.Set(view, "_floor", floor);
            SerializedFields.Set(view, "_customerPrefab", customerPrefab);
            SerializedFields.Set(view, "_bubbles", bubbles);
            SerializedFields.Set(view, "_dishes", dishes);
            SerializedFields.Set(view, "_feel", feel);
            SerializedFields.Set(view, "_vfx", vfx);
            SerializedFields.Set(view, "_toast", toast);
            SerializedFields.Set(view, "_camera", camera);
            SerializedFields.Set(view, "_coats", coats);
            SerializedFields.Set(view, "_vipCoat", vipCoat);
            SerializedFields.Set(view, "_seatHeightMetres", StoolHeight);
            SerializedFields.Set(view, "_bubbleHeightMetres", BubbleHeight);
            return view;
        }
    }
}
