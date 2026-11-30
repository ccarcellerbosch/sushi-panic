using System;
using SushiPanic.Domain.Board;

namespace SushiPanic.Domain.Catalogue
{
    /// <summary>A station that spawns items of one chain onto the board (spec §5).</summary>
    public sealed class StationDefinition
    {
        public StationDefinition(string id, int chain, int unlockCost, BoardPoint output)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Chain = chain;
            UnlockCost = unlockCost;
            Output = output;
        }

        public string Id { get; }

        /// <summary>Index of the chain in <see cref="GameCatalogue.Chains"/>.</summary>
        public int Chain { get; }

        /// <summary>Coins to unlock the station. Zero means it is open from the start.</summary>
        public int UnlockCost { get; }

        /// <summary>Where items leave the station, in board cell coordinates. New items land in the empty cell closest to it.</summary>
        public BoardPoint Output { get; }
    }
}
