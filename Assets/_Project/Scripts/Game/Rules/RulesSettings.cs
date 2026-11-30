using System;
using System.Collections.Generic;
using System.Linq;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using UnityEngine;

namespace SushiPanic.Game.Rules
{
    /// <summary>
    /// Every rules number from the spec, editable in the inspector. The defaults are the spec values.
    /// At start-up it becomes an immutable <see cref="GameCatalogue"/>, which the domain validates.
    /// </summary>
    [CreateAssetMenu(menuName = "Sushi Panic/Rules Settings", fileName = "RulesSettings")]
    public sealed class RulesSettings : ScriptableObject
    {
        [Header("Board (spec §4)")]
        [SerializeField, Min(2)] private int _boardColumns = 6;
        [SerializeField, Min(2)] private int _boardRows = 6;

        [Header("Chains and gates (spec §6)")]
        [SerializeField] private Chain[] _chains =
        {
            new Chain("sushi", "nori", "tuna", "unagi", "ikura"),
            new Chain("noodle", "dashi", "ramen_egg", "chashu", "shrimp"),
        };

        [Header("Stations (spec §5). Output is in board cells: x across, y from the front row")]
        [SerializeField] private Station[] _stations =
        {
            new Station("sushi", 0, 0, new Vector2(1f, 6f)),
            new Station("noodle", 1, 150, new Vector2(4f, 6f)),
        };

        [Header("Spawn table: % per item level, one row per quality level (spec §5)")]
        [SerializeField] private SpawnRow[] _spawnTable =
        {
            new SpawnRow(85, 15, 0, 0, 0),
            new SpawnRow(70, 25, 5, 0, 0),
            new SpawnRow(55, 32, 10, 3, 0),
            new SpawnRow(42, 35, 15, 6, 2),
            new SpawnRow(30, 38, 20, 9, 3),
        };

        [Header("Station upgrades, levels 1 to 5 (spec §5)")]
        [SerializeField] private float[] _secondsPerCharge = { 4.0f, 3.4f, 2.9f, 2.5f, 2.1f };
        [SerializeField] private int[] _capacity = { 15, 20, 25, 30, 40 };
        [SerializeField] private int[] _bonusItemChancePercent = { 0, 10, 20, 30, 40 };

        [Header("Upgrade costs to reach levels 2 to 5")]
        [SerializeField] private int[] _speedCosts = { 40, 90, 200, 450 };
        [SerializeField] private int[] _capacityCosts = { 30, 70, 160, 360 };
        [SerializeField] private int[] _quantityCosts = { 60, 140, 320, 700 };
        [SerializeField] private int[] _qualityCosts = { 100, 250, 600, 1400 };

        public GameCatalogue ToCatalogue() => new GameCatalogue(
            _boardColumns,
            _boardRows,
            _chains.Select(chain => chain.ToDefinition()),
            _stations.Select(station => station.ToDefinition()),
            new SpawnTable(_spawnTable.Select(row => row.Percents)),
            new UpgradeTable(
                _secondsPerCharge.Select(ToChargeTime),
                _capacity,
                _bonusItemChancePercent,
                _speedCosts,
                _capacityCosts,
                _quantityCosts,
                _qualityCosts));

        // Whole milliseconds: a float such as 3.4 is not exact, and the recharge maths runs on exact ticks.
        private static TimeSpan ToChargeTime(float seconds) => TimeSpan.FromMilliseconds(Math.Round(seconds * 1000.0));

        [Serializable]
        private sealed class Chain
        {
            private const int SliceLevelCount = 15;
            private static readonly int[] SliceGateLevels = { 3, 6, 9, 12 };
            private static readonly int[] SliceGateCosts = { 60, 400, 2500, 15000 };

            [SerializeField] private string _id;
            [SerializeField, Min(2)] private int _levelCount = SliceLevelCount;
            [SerializeField] private Gate[] _gates;

            public Chain(string id, params string[] ingredients)
            {
                _id = id;
                _gates = ingredients
                    .Select((ingredient, index) => new Gate(SliceGateLevels[index], SliceGateCosts[index], ingredient))
                    .ToArray();
            }

            public ChainDefinition ToDefinition() =>
                new ChainDefinition(_id, _levelCount, _gates.Select(gate => gate.ToDefinition()));
        }

        [Serializable]
        private sealed class Gate
        {
            [SerializeField] private int _level;
            [SerializeField] private int _cost;
            [SerializeField] private string _ingredientId;

            public Gate(int level, int cost, string ingredientId)
            {
                _level = level;
                _cost = cost;
                _ingredientId = ingredientId;
            }

            public GateDefinition ToDefinition() => new GateDefinition(_level, _cost, _ingredientId);
        }

        [Serializable]
        private sealed class Station
        {
            [SerializeField] private string _id;
            [SerializeField, Min(0)] private int _chain;
            [SerializeField, Min(0)] private int _unlockCost;
            [SerializeField] private Vector2 _outputCell;

            public Station(string id, int chain, int unlockCost, Vector2 outputCell)
            {
                _id = id;
                _chain = chain;
                _unlockCost = unlockCost;
                _outputCell = outputCell;
            }

            public StationDefinition ToDefinition() =>
                new StationDefinition(_id, _chain, _unlockCost, new BoardPoint(_outputCell.x, _outputCell.y));
        }

        [Serializable]
        private sealed class SpawnRow
        {
            [SerializeField] private int[] _percentByLevel;

            public SpawnRow(params int[] percentByLevel)
            {
                _percentByLevel = percentByLevel;
            }

            public IEnumerable<int> Percents => _percentByLevel;
        }
    }
}
