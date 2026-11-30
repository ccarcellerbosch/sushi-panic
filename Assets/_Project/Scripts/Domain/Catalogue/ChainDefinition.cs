using System;
using System.Collections.Generic;
using System.Linq;

namespace SushiPanic.Domain.Catalogue
{
    /// <summary>A merge chain: its levels and the gates on the way up (spec §6).</summary>
    public sealed class ChainDefinition
    {
        private readonly GateDefinition[] _gates;

        public ChainDefinition(string id, int levelCount, IEnumerable<GateDefinition> gates)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            LevelCount = levelCount;
            _gates = gates?.ToArray() ?? throw new ArgumentNullException(nameof(gates));
        }

        public string Id { get; }
        public int LevelCount { get; }

        /// <summary>Gates in the order the player buys them, lowest level first.</summary>
        public IReadOnlyList<GateDefinition> Gates => _gates;
    }
}
