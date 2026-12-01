using System;
using System.Linq;
using NUnit.Framework;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Orders;
using SushiPanic.Game.Rules;
using UnityEditor;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>Checks the rules asset that ships, not the code defaults (spec §15, Definition of Done 4).</summary>
    public sealed class RulesSettingsDataTests
    {
        private const string AssetPath = "Assets/_Project/Settings/RulesSettings.asset";
        private static readonly int[] GateLevels = { 3, 6, 9, 12 };
        private static readonly int[] GateCosts = { 60, 400, 2500, 15000 };

        private GameCatalogue _catalogue;

        [OneTimeSetUp]
        public void LoadShippedRules()
        {
            var settings = AssetDatabase.LoadAssetAtPath<RulesSettings>(AssetPath);
            Assert.That(settings, Is.Not.Null, $"Missing {AssetPath}. Rebuild the scene: Sushi Panic/Scene/Rebuild Main Scene.");
            _catalogue = settings.ToCatalogue();
        }

        [Test]
        public void ShippedRules_AreValid()
        {
            Assert.That(_catalogue.Validate(), Is.Empty);
        }

        [Test]
        public void EveryChain_Has15Levels_AndGatesAt3_6_9And12()
        {
            Assert.That(_catalogue.Chains.Select(chain => chain.Id), Is.EqualTo(new[] { "sushi", "noodle" }));
            foreach (ChainDefinition chain in _catalogue.Chains)
            {
                Assert.That(chain.LevelCount, Is.EqualTo(15), chain.Id);
                Assert.That(chain.Gates.Select(gate => gate.Level), Is.EqualTo(GateLevels), chain.Id);
                Assert.That(chain.Gates.Select(gate => gate.Cost), Is.EqualTo(GateCosts), chain.Id);
            }
        }

        [Test]
        public void EverySpawnRow_SumsTo100_AndLockedLevelsFoldToZero()
        {
            SpawnTable table = _catalogue.SpawnTable;
            foreach (int reach in new[] { 2, 5, 8, 11, 15 })
            {
                for (int quality = 1; quality <= table.QualityCount; quality++)
                {
                    int sum = 0;
                    for (int level = 1; level <= table.LevelCount; level++)
                    {
                        int percent = table.EffectivePercent(quality, level, reach);
                        sum += percent;
                        if (level > reach)
                        {
                            Assert.That(percent, Is.Zero, $"Q{quality}, reach L{reach}, L{level}");
                        }
                    }

                    Assert.That(sum, Is.EqualTo(SpawnTable.PercentTotal), $"Q{quality}, reach L{reach}");
                }
            }
        }

        [Test]
        public void SushiIsFree_AndNoodleCosts150()
        {
            Assert.That(_catalogue.Stations.Select(station => station.UnlockCost), Is.EqualTo(new[] { 0, 150 }));
        }

        [Test]
        public void ShippedFloorAndOrders_FollowTheSpec()
        {
            OrderTable orders = _catalogue.Orders;

            Assert.That(_catalogue.Floor.StartingLayout.Select(piece => _catalogue.Furniture[piece.Furniture].Id),
                Is.EqualTo(new[] { "table", "table" }), "two tables at the start (spec §7)");
            Assert.That(_catalogue.Furniture[0].Seats.Count, Is.EqualTo(2), "one seat per dish");
            Assert.That(orders.Vip.OrdersBefore, Is.EqualTo(3));
            Assert.That(orders.Vip.ChancePercent, Is.EqualTo(15));
            Assert.That(orders.Vip.RewardPercent, Is.EqualTo(300));
            Assert.That(orders.Vip.Patience, Is.EqualTo(TimeSpan.FromSeconds(45)));
            Assert.That(orders.ArrivalDelay, Is.EqualTo(TimeSpan.FromSeconds(4)));
            Assert.That(orders.MinLevel, Is.EqualTo(2));
            Assert.That(orders.OrdersBeforePairs, Is.EqualTo(5));
            Assert.That(orders.PairChancePercent, Is.EqualTo(25));
            Assert.That(orders.PairRewardPercent, Is.EqualTo(120));
            Assert.That(orders.FirstOrder, Is.EqualTo(new Item(0, 2)));
            Assert.That(new[] { orders.LevelOffset(39), orders.LevelOffset(40), orders.LevelOffset(84), orders.LevelOffset(85) },
                Is.EqualTo(new[] { -1, 0, 0, 1 }), "40 % below, 45 % at, 15 % above the best dish");
        }

        [Test]
        public void ShippedShop_FollowsTheSpec()
        {
            Assert.That(_catalogue.Furniture.Select(piece => piece.Id),
                Is.EqualTo(new[] { "table", "potted_bamboo", "paper_lantern", "bench", "maneki_neko" }));
            Assert.That(_catalogue.Furniture.Select(piece => piece.Price), Is.EqualTo(new[] { 250, 40, 60, 80, 150 }));
            Assert.That(_catalogue.Furniture.Select(piece => piece.MaxBought), Is.EqualTo(new[] { 2, 0, 0, 0, 0 }), "Extra Table (max 2)");
            Assert.That(_catalogue.TableSlotCount, Is.EqualTo(4), "a customer slot per table, bought ones included");
        }
    }
}
