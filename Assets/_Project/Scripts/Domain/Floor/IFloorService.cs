using System;
using System.Collections.Generic;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;

namespace SushiPanic.Domain.Floor
{
    /// <summary>
    /// The restaurant floor (spec §9): its plan, the furniture on it and in the inventory, the furniture shop, and
    /// paths across it for customers. One grid drives both placement and pathfinding.
    /// </summary>
    public interface IFloorService : IService, ISaveParticipant
    {
        /// <summary>A piece was bought and went to the inventory. Args: furniture index.</summary>
        event Action<int> OnFurnitureBought;

        event Action<PlacedFurniture> OnFurniturePlaced;
        event Action<PlacedFurniture> OnFurnitureMoved;

        /// <summary>A piece went back to the inventory.</summary>
        event Action<PlacedFurniture> OnFurnitureStored;

        FloorPlan Plan { get; }

        IReadOnlyList<FurnitureDefinition> Furniture { get; }

        IReadOnlyList<PlacedFurniture> Placed { get; }

        /// <summary>The most tables the floor can ever hold: the ones it starts with plus every one the shop sells.</summary>
        int TableSlotCount { get; }

        /// <summary>The table in this slot, if one stands on the floor.</summary>
        bool TryGetTable(int tableSlot, out TableLayout table);

        /// <summary>The placed piece with this id, if it is on the floor. Allocates nothing.</summary>
        bool TryFindPlaced(int id, out PlacedFurniture placed);

        /// <summary>Pieces in the inventory, bought but not placed.</summary>
        int Owned(int furniture);

        /// <summary>Pieces of this kind the shop has sold.</summary>
        int Bought(int furniture);

        ShopOutcome Buy(int furniture);

        /// <summary>Checks a placement for a piece from the inventory, without placing it.</summary>
        PlacementCheck CheckPlace(FurniturePlacement placement);

        /// <summary>Places a piece from the inventory, if the placement is allowed; <paramref name="placed"/> is null otherwise.</summary>
        PlacementCheck Place(FurniturePlacement placement, out PlacedFurniture placed);

        /// <summary>Checks moving or turning a placed piece, without doing it.</summary>
        PlacementCheck CheckMove(int id, FurniturePlacement placement);

        PlacementCheck Move(int id, FurniturePlacement placement);

        /// <summary>Puts a placed piece back in the inventory.</summary>
        PlacementCheck Store(int id);

        /// <summary>
        /// Finds the allowed place for an unturned piece whose middle is nearest <paramref name="near"/>, such as where
        /// the player is looking. False when the floor has no room for it.
        /// </summary>
        bool TryFindSpot(int furniture, FloorCell near, out FurniturePlacement placement);

        /// <summary>
        /// Writes the shortest walkable path into <paramref name="path"/>, both ends included, reusing the list.
        /// False, with an empty list, when there is none.
        /// </summary>
        bool TryFindPath(FloorCell from, FloorCell to, List<FloorCell> path);

        /// <summary>Registers who knows which tables have customers; the floor won't move or store those.</summary>
        void WatchTables(ITableOccupancy occupancy);
    }
}
