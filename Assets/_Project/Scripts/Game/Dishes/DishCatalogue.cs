using System;
using System.Collections.Generic;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using UnityEngine;

namespace SushiPanic.Game.Dishes
{
    /// <summary>
    /// How dishes and ingredients look and what they are called (spec §6). Presentation only: the rules live in
    /// <see cref="Rules.RulesSettings"/>, and <see cref="Validate"/> checks that both describe the same chains.
    /// </summary>
    [CreateAssetMenu(menuName = "Sushi Panic/Dish Catalogue", fileName = "DishCatalogue")]
    public sealed class DishCatalogue : ScriptableObject
    {
        [SerializeField] private DishChain[] _chains =
        {
            new DishChain("sushi",
                "Salmon Sashimi", "Sashimi Trio", "Salmon Maki", "Maki Set", "Futomaki",
                "Tuna Nigiri", "Nigiri Pair", "Uramaki", "Dragon Roll", "Rainbow Roll",
                "Temaki Trio", "Chirashi Bowl", "Sushi Bento", "Sushi Boat", "Grand Omakase Platter"),
            new DishChain("noodle",
                "Fresh Noodles", "Zaru Soba", "Kake Udon", "Kitsune Udon", "Yakisoba",
                "Shoyu Ramen", "Miso Ramen", "Tonkotsu Ramen", "Chashu Ramen", "Tantanmen",
                "Tsukemen", "Seafood Ramen", "Ramen Set", "Noodle Feast", "Golden Ramen Pot"),
        };

        [SerializeField] private Ingredient[] _ingredients =
        {
            new Ingredient("nori", "Nori"),
            new Ingredient("tuna", "Tuna"),
            new Ingredient("unagi", "Unagi"),
            new Ingredient("ikura", "Ikura"),
            new Ingredient("dashi", "Dashi"),
            new Ingredient("ramen_egg", "Ramen Egg"),
            new Ingredient("chashu", "Chashu"),
            new Ingredient("shrimp", "Shrimp"),
        };

        [Header("Looks, set by the scene builder")]
        [Tooltip("Shared by every dish model: the colours are in the models.")]
        [SerializeField] private Material _dishMaterial;
        [Tooltip("One colour per level, shared by every chain: the menu chips and the new-dish banner.")]
        [SerializeField] private Color[] _levelColors = Array.Empty<Color>();

        public string DishName(Item item) => _chains[item.Chain].DishName(item.Level);

        /// <summary>How many dishes the chain has, which <see cref="Validate"/> checks against the rules.</summary>
        public int LevelCount(int chain) => _chains[chain].DishCount;

        /// <summary>The dish's model; a level past the modelled ones shows the last model (spec §6).</summary>
        public Mesh Model(Item item) => _chains[item.Chain].Model(item.Level);

        /// <summary>False for a level that borrows the last model: those show their level number.</summary>
        public bool HasOwnModel(Item item) => item.Level <= _chains[item.Chain].ModelCount;

        public Material DishMaterial => _dishMaterial;

        public Color LevelColor(Item item) => _levelColors[item.Level - 1];

        public string IngredientName(string ingredientId)
        {
            foreach (Ingredient ingredient in _ingredients)
            {
                if (string.Equals(ingredient.Id, ingredientId, StringComparison.Ordinal))
                {
                    return ingredient.DisplayName;
                }
            }

            throw new KeyNotFoundException($"{name} has no name for the ingredient '{ingredientId}'.");
        }

        /// <summary>Lists every mismatch with the rules. An empty list means the catalogue covers every dish.</summary>
        public IReadOnlyList<string> Validate(GameCatalogue rules)
        {
            var problems = new List<string>();
            if (_chains.Length != rules.Chains.Count)
            {
                problems.Add($"{_chains.Length} chains here, {rules.Chains.Count} in the rules.");
                return problems;
            }

            int longestChain = 0;
            for (int chain = 0; chain < _chains.Length; chain++)
            {
                ChainDefinition definition = rules.Chains[chain];
                longestChain = Math.Max(longestChain, definition.LevelCount);
                _chains[chain].Validate(definition, problems);

                foreach (GateDefinition gate in definition.Gates)
                {
                    if (Array.FindIndex(_ingredients, entry => string.Equals(entry.Id, gate.IngredientId, StringComparison.Ordinal)) < 0)
                    {
                        problems.Add($"No name for the ingredient '{gate.IngredientId}'.");
                    }
                }
            }

            if (_levelColors.Length < longestChain)
            {
                problems.Add($"Needs a colour for each of the {longestChain} levels. Rebuild the scene.");
            }

            if (_dishMaterial == null)
            {
                problems.Add("No dish material. Rebuild the scene.");
            }

            return problems;
        }

        [Serializable]
        private sealed class DishChain
        {
            [SerializeField] private string _id;
            [SerializeField] private string[] _dishNames;
            [Tooltip("Levels 1, 2... in order; the levels after the last share it.")]
            [SerializeField] private Mesh[] _models = Array.Empty<Mesh>();

            public DishChain(string id, params string[] dishNames)
            {
                _id = id;
                _dishNames = dishNames;
            }

            public int ModelCount => _models.Length;

            public Mesh Model(int level) => _models[Math.Min(level, _models.Length) - 1];

            public int DishCount => _dishNames.Length;

            public string DishName(int level) => _dishNames[level - 1];

            public void Validate(ChainDefinition rules, ICollection<string> problems)
            {
                if (!string.Equals(_id, rules.Id, StringComparison.Ordinal))
                {
                    problems.Add($"Chain '{_id}' is '{rules.Id}' in the rules: same order expected.");
                }

                if (_dishNames.Length != rules.LevelCount || Array.Exists(_dishNames, string.IsNullOrWhiteSpace))
                {
                    problems.Add($"Chain '{_id}' needs a name for each of its {rules.LevelCount} levels.");
                }

                if (_models.Length == 0 || Array.IndexOf(_models, null) >= 0)
                {
                    problems.Add($"Chain '{_id}' has no mesh for its dish models. Rebuild the scene.");
                }
            }
        }

        [Serializable]
        private sealed class Ingredient
        {
            [SerializeField] private string _id;
            [SerializeField] private string _displayName;

            public Ingredient(string id, string displayName)
            {
                _id = id;
                _displayName = displayName;
            }

            public string Id => _id;
            public string DisplayName => _displayName;
        }
    }
}
