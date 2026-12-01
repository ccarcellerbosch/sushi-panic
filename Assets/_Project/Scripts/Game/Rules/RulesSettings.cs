using System;
using System.Collections.Generic;
using System.Linq;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Orders;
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

        [Header("Floor (spec §9): 0.5 m cells, x across from the left edge, y from the front")]
        [SerializeField, Min(2)] private int _floorColumns = 14;
        [SerializeField, Min(2)] private int _floorRows = 19;
        [SerializeField] private Vector2Int _entrance = new Vector2Int(13, 12);
        [Tooltip("Fixed furniture customers walk around: the board counter, the stations and the sell bin.")]
        [SerializeField] private RectInt[] _obstacles =
        {
            new RectInt(3, 0, 8, 9),
            new RectInt(4, 8, 6, 4),
            new RectInt(11, 6, 2, 2),
        };
        [Tooltip("Walkable cells no furniture may cover: the kitchen side, the doorway and the station fronts. The entrance always is.")]
        [SerializeField] private RectInt[] _reserved =
        {
            new RectInt(0, 0, 14, 12),
            new RectInt(12, 12, 2, 2),
            new RectInt(4, 12, 6, 1),
        };

        [Header("Furniture and shop (spec §9). Seats are cells next to the piece, counted from its unturned corner")]
        [Tooltip("Seat 0 is in front of a table, seat 1 behind it: an order of two dishes brings two customers. No limit = 0.")]
        [SerializeField] private Furniture[] _furniture =
        {
            new Furniture("table", FurnitureKind.Table, new Vector2Int(3, 2), 250, 2, new Vector2Int(1, -1), new Vector2Int(1, 2)),
            new Furniture("potted_bamboo", FurnitureKind.Decoration, new Vector2Int(1, 1), 40, 0),
            new Furniture("paper_lantern", FurnitureKind.Decoration, new Vector2Int(1, 1), 60, 0),
            new Furniture("bench", FurnitureKind.Decoration, new Vector2Int(2, 1), 80, 0),
            new Furniture("maneki_neko", FurnitureKind.Decoration, new Vector2Int(1, 1), 150, 0),
        };
        [Tooltip("The furniture a new game starts with: index in the list above, corner cell and quarter turns.")]
        [SerializeField] private StartingPiece[] _startingLayout =
        {
            new StartingPiece(0, new Vector2Int(6, 14), 0),
            new StartingPiece(0, new Vector2Int(10, 14), 0),
        };

        [Header("Customers and orders (spec §7)")]
        [SerializeField, Min(0.1f)] private float _arrivalDelaySeconds = 4f;
        [Tooltip("Chances, in %, of asking for the best level discovered minus 1, the best, and the best plus 1.")]
        [SerializeField] private int[] _levelOffsetPercents = { 40, 45, 15 };
        [SerializeField, Min(1)] private int _minOrderLevel = 2;
        [SerializeField, Min(0)] private int _ordersBeforePairs = 5;
        [SerializeField, Range(0, 100)] private int _pairChancePercent = 25;
        [SerializeField, Min(100)] private int _pairRewardPercent = 120;
        [Tooltip("The scripted first order of the tutorial.")]
        [SerializeField, Min(0)] private int _firstOrderChain;
        [SerializeField, Min(1)] private int _firstOrderLevel = 2;

        [Header("VIP customers (spec §7)")]
        [SerializeField, Min(0)] private int _ordersBeforeVips = 3;
        [SerializeField, Range(0, 100)] private int _vipChancePercent = 15;
        [SerializeField, Min(100)] private int _vipRewardPercent = 300;
        [SerializeField, Min(1f)] private float _vipPatienceSeconds = 45f;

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
                _qualityCosts),
            new FloorPlan(
                _floorColumns,
                _floorRows,
                ToCell(_entrance),
                _obstacles.Select(ToRect),
                _reserved.Select(ToRect),
                _startingLayout.Select(piece => piece.ToPlacement())),
            _furniture.Select(piece => piece.ToDefinition()),
            new OrderTable(
                TimeSpan.FromSeconds(_arrivalDelaySeconds),
                _levelOffsetPercents,
                _minOrderLevel,
                _ordersBeforePairs,
                _pairChancePercent,
                _pairRewardPercent,
                new Item(_firstOrderChain, _firstOrderLevel),
                new VipRules(_ordersBeforeVips, _vipChancePercent, _vipRewardPercent, TimeSpan.FromSeconds(_vipPatienceSeconds))));

        // Whole milliseconds: a float such as 3.4 is not exact, and the recharge maths runs on exact ticks.
        private static TimeSpan ToChargeTime(float seconds) => TimeSpan.FromMilliseconds(Math.Round(seconds * 1000.0));

        private static FloorCell ToCell(Vector2Int cell) => new FloorCell(cell.x, cell.y);

        private static FloorRect ToRect(RectInt rect) => new FloorRect(rect.x, rect.y, rect.width, rect.height);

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
        private sealed class Furniture
        {
            [SerializeField] private string _id;
            [SerializeField] private FurnitureKind _kind;
            [SerializeField] private Vector2Int _size;
            [SerializeField, Min(0)] private int _price;
            [SerializeField, Min(0)] private int _maxBought;
            [Tooltip("Where customers sit; a table needs one seat per dish an order can hold.")]
            [SerializeField] private Vector2Int[] _seats;

            public Furniture(string id, FurnitureKind kind, Vector2Int size, int price, int maxBought, params Vector2Int[] seats)
            {
                _id = id;
                _kind = kind;
                _size = size;
                _price = price;
                _maxBought = maxBought;
                _seats = seats;
            }

            public FurnitureDefinition ToDefinition() =>
                new FurnitureDefinition(_id, _kind, _size.x, _size.y, _price, _maxBought, _seats.Select(ToCell));
        }

        [Serializable]
        private sealed class StartingPiece
        {
            [SerializeField, Min(0)] private int _furniture;
            [SerializeField] private Vector2Int _corner;
            [SerializeField, Range(0, 3)] private int _quarterTurns;

            public StartingPiece(int furniture, Vector2Int corner, int quarterTurns)
            {
                _furniture = furniture;
                _corner = corner;
                _quarterTurns = quarterTurns;
            }

            public FurniturePlacement ToPlacement() => new FurniturePlacement(_furniture, ToCell(_corner), _quarterTurns);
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
