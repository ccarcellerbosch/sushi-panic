using System;
using System.Collections.Generic;
using SushiPanic.Domain.Catalogue;
using UnityEngine;

namespace SushiPanic.Game.Furniture
{
    /// <summary>
    /// How the shop's furniture looks and what it is called (spec §9). Presentation only: sizes, prices and seats live
    /// in <see cref="Rules.RulesSettings"/>, and <see cref="Validate"/> checks that both list the same pieces.
    /// </summary>
    [CreateAssetMenu(menuName = "Sushi Panic/Furniture Catalogue", fileName = "FurnitureCatalogue")]
    public sealed class FurnitureCatalogue : ScriptableObject
    {
        [SerializeField] private Piece[] _pieces =
        {
            new Piece("table", "Table"),
            new Piece("potted_bamboo", "Potted Bamboo"),
            new Piece("paper_lantern", "Paper Lantern"),
            new Piece("bench", "Bench"),
            new Piece("maneki_neko", "Maneki-neko"),
        };

        public int Count => _pieces.Length;

        public string DisplayName(int furniture) => _pieces[furniture].DisplayName;

        public FurnitureView Prefab(int furniture) => _pieces[furniture].Prefab;

        /// <summary>Lists every mismatch with the rules. An empty list means every piece has a name and a prefab.</summary>
        public IReadOnlyList<string> Validate(GameCatalogue rules)
        {
            var problems = new List<string>();
            if (_pieces.Length != rules.Furniture.Count)
            {
                problems.Add($"{_pieces.Length} pieces here, {rules.Furniture.Count} in the rules.");
                return problems;
            }

            for (int furniture = 0; furniture < _pieces.Length; furniture++)
            {
                Piece piece = _pieces[furniture];
                string id = rules.Furniture[furniture].Id;
                if (!string.Equals(piece.Id, id, StringComparison.Ordinal))
                {
                    problems.Add($"Piece '{piece.Id}' is '{id}' in the rules: same order expected.");
                }

                if (string.IsNullOrWhiteSpace(piece.DisplayName))
                {
                    problems.Add($"Piece '{piece.Id}' has no name.");
                }

                if (piece.Prefab == null)
                {
                    problems.Add($"Piece '{piece.Id}' has no prefab. Rebuild the scene.");
                }
            }

            return problems;
        }

        [Serializable]
        private sealed class Piece
        {
            [SerializeField] private string _id;
            [SerializeField] private string _displayName;
            [Tooltip("Set by the scene builder.")]
            [SerializeField] private FurnitureView _prefab;

            public Piece(string id, string displayName)
            {
                _id = id;
                _displayName = displayName;
            }

            public string Id => _id;
            public string DisplayName => _displayName;
            public FurnitureView Prefab => _prefab;
        }
    }
}
