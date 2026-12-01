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
    /// Builds the dining area from the rules' floor plan (spec §9): the floor grid, every table with a stool at each of
    /// its seats and its order bubble, and the view that seats the customers. Moving a table is a data change, not a
    /// scene edit.
    /// </summary>
    internal static class DiningBuilder
    {
        private const float CellSize = 0.5f;
        private const float TableHeight = 0.62f;
        private const float TableTopThickness = 0.08f;
        private const float TableInset = 0.2f;
        public const float StoolHeight = 0.32f;
        private const float StoolDiameter = 0.36f;

        // High enough to clear the face of the customer seated behind the table.
        private const float BubbleHeight = 2.0f;

        /// <summary>The floor grid, centred on the diorama floor.</summary>
        public static DiningFloor CreateFloor(FloorPlan plan)
        {
            var floor = new GameObject("Dining Floor").AddComponent<DiningFloor>();
            floor.transform.position = new Vector3(-plan.Columns * CellSize * 0.5f, 0f, -plan.Rows * CellSize * 0.5f);
            floor.Configure(plan.Columns, plan.Rows, CellSize);
            return floor;
        }

        /// <summary>Builds every table and returns their order bubbles, in table order.</summary>
        public static OrderBubble[] CreateTables(FloorPlan plan, DiningFloor floor, GreyboxPalette palette, OrderBubbleBuilder.Looks bubbleLooks)
        {
            var bubbles = new OrderBubble[plan.Tables.Count];
            Transform root = Group("Dining Area");
            for (int index = 0; index < plan.Tables.Count; index++)
            {
                TableDefinition definition = plan.Tables[index];
                Transform table = Group($"Table {index}", root);
                table.localPosition = floor.AreaCenter(definition.Footprint);

                float width = definition.Footprint.Width * CellSize - TableInset;
                float depth = definition.Footprint.Height * CellSize - TableInset;
                Box("Top", table, new Vector3(0f, TableHeight, 0f), new Vector3(width, TableTopThickness, depth), palette.TableWood);
                Box("Leg", table, new Vector3(0f, TableHeight * 0.5f, 0f), new Vector3(0.16f, TableHeight, 0.16f), palette.TableWood);

                for (int seat = 0; seat < definition.Seats.Count; seat++)
                {
                    Vector3 position = floor.CellCenter(definition.Seats[seat]) - table.localPosition;
                    Cylinder($"Stool {seat}", table, position + new Vector3(0f, StoolHeight * 0.5f, 0f), StoolDiameter, StoolHeight, palette.Cushion);
                }

                bubbles[index] = OrderBubbleBuilder.Build(table, new Vector3(0f, BubbleHeight, 0f), bubbleLooks);
            }

            return bubbles;
        }

        public static DiningView CreateView(DiningFloor floor, CustomerView customerPrefab, OrderBubble[] bubbles, DishCatalogue dishes,
            FeelConfig feel, MessageToastView toast, Camera camera, Material[] furs, Material vipFur)
        {
            var view = new GameObject("Dining View").AddComponent<DiningView>();
            SerializedFields.Set(view, "_floor", floor);
            SerializedFields.Set(view, "_customerPrefab", customerPrefab);
            SerializedFields.Set(view, "_bubbles", bubbles);
            SerializedFields.Set(view, "_dishes", dishes);
            SerializedFields.Set(view, "_feel", feel);
            SerializedFields.Set(view, "_toast", toast);
            SerializedFields.Set(view, "_camera", camera);
            SerializedFields.Set(view, "_furs", furs);
            SerializedFields.Set(view, "_vipFur", vipFur);
            SerializedFields.Set(view, "_seatHeightMetres", StoolHeight);
            return view;
        }
    }
}
