using System;
using SushiPanic.Domain.Floor;

namespace SushiPanic.Game.Furniture
{
    /// <summary>Why a piece can't go where the player put it, in the words of the toast (spec §9).</summary>
    public static class PlacementMessages
    {
        public const string NoRoom = "No room left on the floor!";

        public static string Reason(PlacementCheck check)
        {
            switch (check)
            {
                case PlacementCheck.OffFloor:
                    return "That's outside the restaurant!";
                case PlacementCheck.Overlaps:
                    return "Something is already there!";
                case PlacementCheck.CoversReserved:
                    return "Keep the doorway and the stations clear!";
                case PlacementCheck.BlocksPath:
                    return "Customers couldn't reach their seats!";
                case PlacementCheck.TableInUse:
                    return "Customers are sitting there!";
                case PlacementCheck.LastTable:
                    return "The restaurant needs a table!";
                default:
                    throw new ArgumentOutOfRangeException(nameof(check), check, "An allowed placement has no reason to refuse.");
            }
        }
    }
}
