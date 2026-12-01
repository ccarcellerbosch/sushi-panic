using System;
using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Core;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;

namespace SushiPanic.Tests.EditMode.Domain
{
    public sealed class OrderServiceTests
    {
        private const int Sushi = SpecCatalogue.Sushi;
        private const int Noodle = SpecCatalogue.Noodle;
        private const int Table = 0;
        private const int SecondTable = 1;
        private const double DelaySeconds = 4;

        private DomainHarness _game;
        private List<string> _events;

        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Clear();
            _events = new List<string>();
        }

        [TearDown]
        public void TearDown() => ServiceLocator.Clear();

        [Test]
        public void NobodyComes_BeforeTheArrivalDelay()
        {
            StartOneTable();

            AdvanceAndTick(DelaySeconds - 0.1);

            Assert.That(_game.Orders.TryGetOrder(Table, out _), Is.False);
            Assert.That(_events, Is.Empty);
        }

        [Test]
        public void TheFirstCustomer_PlacesTheScriptedTutorialOrder()
        {
            StartOneTable();

            AdvanceAndTick(DelaySeconds);

            Assert.That(_game.Orders.TryGetOrder(Table, out Order order), Is.True);
            Assert.That(order.Count, Is.EqualTo(1));
            Assert.That(order[0], Is.EqualTo(new Item(Sushi, 2)));
            Assert.That(order.Reward, Is.EqualTo(17));
            Assert.That(_events, Is.EqualTo(new[] { "arrived 0" }));
        }

        [Test]
        public void TwoTables_FillOneAfterTheOther()
        {
            _game = new DomainHarness();
            Listen();

            AdvanceAndTick(DelaySeconds);
            Assert.That(_game.Orders.TryGetOrder(SecondTable, out _), Is.False);

            AdvanceAndTick(DelaySeconds);
            Assert.That(_game.Orders.TryGetOrder(SecondTable, out _), Is.True);
            Assert.That(_events, Is.EqualTo(new[] { "arrived 0", "arrived 1" }));
        }

        [Test]
        public void ASlotWithoutATable_NeverGetsCustomers()
        {
            _game = new DomainHarness();

            AdvanceAndTick(DelaySeconds * 10);

            Assert.That(_game.Orders.TableCount, Is.EqualTo(4), "two starting tables and two for sale");
            Assert.That(_game.Orders.TryGetOrder(2, out _), Is.False);
            Assert.That(_game.Orders.TryGetOrder(3, out _), Is.False);
        }

        [Test]
        public void ABoughtTable_GetsCustomers_AfterTheUsualWait()
        {
            _game = new DomainHarness();
            AdvanceAndTick(DelaySeconds * 10);
            _game.Wallet.Add(SpecCatalogue.TablePrice);
            _game.Floor.Buy(SpecCatalogue.Table);
            _game.Floor.Place(SpecCatalogue.TableAt(1, 16), out PlacedFurniture table);
            Listen();

            AdvanceAndTick(DelaySeconds - 0.1);
            Assert.That(_game.Orders.TryGetOrder(table.TableSlot, out _), Is.False);

            AdvanceAndTick(0.1);
            Assert.That(_events, Is.EqualTo(new[] { "arrived 2" }));
        }

        // Best discovered sushi is 4 and Nori is bought, so levels up to 5 are reachable.
        [TestCase(0, 3)]
        [TestCase(39, 3)]
        [TestCase(40, 4)]
        [TestCase(84, 4)]
        [TestCase(85, 5)]
        [TestCase(99, 5)]
        public void GeneratedOrders_AskAroundTheBestDishDiscovered(int roll, int expectedLevel)
        {
            StartAfterTheTutorialOrder(new ScriptedRandom(roll));
            Discover(Sushi, 4);
            BuyNori();

            AdvanceAndTick(DelaySeconds);

            Assert.That(OrderAt(Table)[0], Is.EqualTo(new Item(Sushi, expectedLevel)));
        }

        [Test]
        public void GeneratedOrders_NeverAskForADishBehindAnUnboughtGate()
        {
            StartAfterTheTutorialOrder(new ScriptedRandom(99));
            Discover(Sushi, 2);

            AdvanceAndTick(DelaySeconds);

            Assert.That(OrderAt(Table)[0], Is.EqualTo(new Item(Sushi, 2)));
        }

        [Test]
        public void GeneratedOrders_NeverAskForLessThanLevel2()
        {
            StartAfterTheTutorialOrder(new ScriptedRandom(0));

            AdvanceAndTick(DelaySeconds);

            Assert.That(OrderAt(Table)[0], Is.EqualTo(new Item(Sushi, 2)));
        }

        [Test]
        public void Customers_OnlyAskForWhatAnOpenStationMakes()
        {
            // Roll 1 picks the second open chain, noodle; roll 40 keeps the best level.
            StartAfterTheTutorialOrder(new ScriptedRandom(1, 40));
            _game.Wallet.Add(150);
            _game.Stations.Unlock(SpecCatalogue.NoodleStation);

            AdvanceAndTick(DelaySeconds);

            Assert.That(OrderAt(Table)[0].Chain, Is.EqualTo(Noodle));
        }

        [Test]
        public void TwoItemOrders_PayTheirRewardsPlus20Percent()
        {
            // The first draw keeps level 2, the second asks for two items, the third keeps level 2 again.
            StartAfterTheTutorialOrder(new ScriptedRandom(40, 24, 40), ordersBeforePairs: 1);

            AdvanceAndTick(DelaySeconds);

            Order order = OrderAt(Table);
            Assert.That(order.Count, Is.EqualTo(2));
            Assert.That(order[1], Is.EqualTo(new Item(Sushi, 2)));
            Assert.That(order.Reward, Is.EqualTo(41), "round((17 + 17) x 1.2)");
        }

        [Test]
        public void AFailedPairRoll_KeepsOneItem()
        {
            StartAfterTheTutorialOrder(new ScriptedRandom(40, 25), ordersBeforePairs: 1);

            AdvanceAndTick(DelaySeconds);

            Assert.That(OrderAt(Table).Count, Is.EqualTo(1));
        }

        [Test]
        public void AfterSomeOrders_AVipMayComeAlone_AndPaysTriple()
        {
            // The first draw calls a VIP, the second keeps level 2.
            StartAfterTheTutorialOrder(new ScriptedRandom(0, 40), vip: SpecCatalogue.Vip(ordersBefore: 1));

            AdvanceAndTick(DelaySeconds);

            Order order = OrderAt(Table);
            Assert.That(order.IsVip, Is.True);
            Assert.That(order.Count, Is.EqualTo(1));
            Assert.That(order.Reward, Is.EqualTo(51), "17 x 3");
            Assert.That(_game.Orders.TryGetTimeLeft(Table, out TimeSpan timeLeft), Is.True);
            Assert.That(timeLeft, Is.EqualTo(SpecCatalogue.VipPatience));
        }

        [Test]
        public void AFailedVipRoll_BringsAnOrdinaryCustomer()
        {
            StartAfterTheTutorialOrder(new ScriptedRandom(15, 40), vip: SpecCatalogue.Vip(ordersBefore: 1));

            AdvanceAndTick(DelaySeconds);

            Assert.That(OrderAt(Table).IsVip, Is.False);
            Assert.That(_game.Orders.TryGetTimeLeft(Table, out _), Is.False);
        }

        [Test]
        public void AVipWhoRunsOutOfTime_LeavesWithoutPaying()
        {
            StartAfterTheTutorialOrder(new ScriptedRandom(0, 40), vip: SpecCatalogue.Vip(ordersBefore: 1));
            AdvanceAndTick(DelaySeconds);
            _game.Place(0, Sushi, 2);

            AdvanceAndTick(SpecCatalogue.VipPatience.TotalSeconds - 0.1);
            Assert.That(_game.Orders.TryGetOrder(Table, out _), Is.True);

            AdvanceAndTick(0.1);
            Assert.That(_game.Orders.TryGetOrder(Table, out _), Is.False);
            Assert.That(_game.Wallet.Coins, Is.Zero);
            Assert.That(_game.ItemAt(0), Is.EqualTo(new Item(Sushi, 2)), "the dish stays on the board");
            Assert.That(_events, Is.EqualTo(new[] { "arrived 0", "left 0" }));
        }

        [Test]
        public void AVipServedInTime_PaysTheVipReward()
        {
            StartAfterTheTutorialOrder(new ScriptedRandom(0, 40), vip: SpecCatalogue.Vip(ordersBefore: 1));
            AdvanceAndTick(DelaySeconds);
            _game.Place(0, Sushi, 2);
            AdvanceAndTick(SpecCatalogue.VipPatience.TotalSeconds - 1);

            Assert.That(_game.Orders.Serve(Table), Is.EqualTo(ServeOutcome.Served));
            Assert.That(_game.Wallet.Coins, Is.EqualTo(51));
        }

        [Test]
        public void EachDish_IsReadyOnItsOwn()
        {
            StartAfterTheTutorialOrder(new ScriptedRandom(40, 0, 40), ordersBeforePairs: 1);
            AdvanceAndTick(DelaySeconds);

            _game.Place(4, Sushi, 2);
            Assert.That(_game.Orders.IsDishReady(Table, 0), Is.True);
            Assert.That(_game.Orders.IsDishReady(Table, 1), Is.False, "the same dish twice needs two of them");

            _game.Place(9, Sushi, 2);
            Assert.That(_game.Orders.IsDishReady(Table, 1), Is.True);
        }

        [Test]
        public void Serving_TakesTheItems_PaysAndFreesTheTable()
        {
            StartOneTable();
            AdvanceAndTick(DelaySeconds);
            _game.Place(3, Sushi, 2);
            _game.Place(8, Sushi, 2);
            int coins = _game.Wallet.Coins;

            Assert.That(_game.Orders.Serve(Table), Is.EqualTo(ServeOutcome.Served));

            Assert.That(_game.Grid.TryGetItem(3, out _), Is.False, "the lowest matching cell goes first");
            Assert.That(_game.ItemAt(8), Is.EqualTo(new Item(Sushi, 2)));
            Assert.That(_game.Wallet.Coins, Is.EqualTo(coins + 17));
            Assert.That(_game.Orders.TryGetOrder(Table, out _), Is.False);
            Assert.That(_events, Is.EqualTo(new[] { "arrived 0", "item 3 to table 0 dish 0", "served 0 for 17" }));
        }

        [Test]
        public void AfterServing_TheNextCustomerComesAfterTheDelay()
        {
            StartOneTable();
            AdvanceAndTick(DelaySeconds);
            _game.Place(0, Sushi, 2);
            _game.Orders.Serve(Table);

            AdvanceAndTick(DelaySeconds - 0.1);
            Assert.That(_game.Orders.TryGetOrder(Table, out _), Is.False);

            AdvanceAndTick(0.1);
            Assert.That(_game.Orders.TryGetOrder(Table, out _), Is.True);
        }

        [Test]
        public void ATwoItemOrderOfTheSameDish_NeedsTwoOfThem()
        {
            StartAfterTheTutorialOrder(new ScriptedRandom(40, 0, 40), ordersBeforePairs: 1);
            AdvanceAndTick(DelaySeconds);
            _game.Place(0, Sushi, 2);

            Assert.That(_game.Orders.CanServe(Table), Is.False);
            Assert.That(_game.Orders.Serve(Table), Is.EqualTo(ServeOutcome.MissingItems));
            Assert.That(_game.ItemAt(0), Is.EqualTo(new Item(Sushi, 2)));

            _game.Place(5, Sushi, 2);
            Assert.That(_game.Orders.CanServe(Table), Is.True);
            Assert.That(_game.Orders.Serve(Table), Is.EqualTo(ServeOutcome.Served));
            Assert.That(_game.Grid.EmptyCellCount, Is.EqualTo(_game.Grid.CellCount));
        }

        [Test]
        public void ServingWithoutTheItems_ChangesNothing()
        {
            StartOneTable();
            AdvanceAndTick(DelaySeconds);
            _game.Place(0, Sushi, 1);

            Assert.That(_game.Orders.Serve(Table), Is.EqualTo(ServeOutcome.MissingItems));
            Assert.That(_game.Wallet.Coins, Is.Zero);
            Assert.That(_game.Orders.TryGetOrder(Table, out _), Is.True);
        }

        [Test]
        public void AnEmptyTable_HasNothingToServe()
        {
            StartOneTable();

            Assert.That(_game.Orders.Serve(Table), Is.EqualTo(ServeOutcome.NoCustomer));
            Assert.That(_game.Orders.CanServe(Table), Is.False);
            Assert.That(_game.Orders.IsDishReady(Table, 0), Is.False);
            Assert.That(_game.Orders.TryGetTimeLeft(Table, out _), Is.False);
        }

        [Test]
        public void OrdinaryCustomers_WaitForever()
        {
            StartOneTable();
            AdvanceAndTick(DelaySeconds);

            AdvanceAndTick(3600);

            Assert.That(_game.Orders.TryGetOrder(Table, out _), Is.True);
        }

        [Test]
        public void OnlyItemsSomeoneOrdered_AreWanted()
        {
            StartOneTable();
            Assert.That(_game.Orders.IsWanted(new Item(Sushi, 2)), Is.False);

            AdvanceAndTick(DelaySeconds);

            Assert.That(_game.Orders.IsWanted(new Item(Sushi, 2)), Is.True);
            Assert.That(_game.Orders.IsWanted(new Item(Sushi, 3)), Is.False);
            Assert.That(_game.Orders.IsWanted(new Item(Noodle, 2)), Is.False);
        }

        [Test]
        public void ServingAndSeatingCustomers_AllocatesNothing()
        {
            // No listeners: the test's own logging would allocate.
            StartOneTable(listen: false);
            AdvanceAndTick(DelaySeconds);

            NoAllocation.Assert(() =>
            {
                _game.Orders.TryGetOrder(Table, out Order order);
                for (int index = 0; index < order.Count; index++)
                {
                    _game.Grid.Place(index, order[index]);
                }

                _game.Orders.IsWanted(order[0]);
                _game.Orders.CanServe(Table);
                _game.Orders.Serve(Table);
                _game.Clock.AdvanceSeconds(DelaySeconds);
                _game.Orders.Tick();
            });
        }

        private void StartOneTable(IRandom orderRandom = null, int ordersBeforePairs = 5, bool listen = true, VipRules vip = null)
        {
            GameCatalogue catalogue = SpecCatalogue.Create(SpecCatalogue.OneTableFloor(), SpecCatalogue.Orders(ordersBeforePairs, vip));
            _game = new DomainHarness(orderRandom: orderRandom, catalogue: catalogue);
            if (listen)
            {
                Listen();
            }
        }

        /// <summary>Serves the scripted first order, so the next customer gets a generated one.</summary>
        private void StartAfterTheTutorialOrder(IRandom orderRandom, int ordersBeforePairs = 5, VipRules vip = null)
        {
            StartOneTable(orderRandom, ordersBeforePairs, vip: vip);
            AdvanceAndTick(DelaySeconds);
            _game.Place(0, Sushi, 2);
            _game.Orders.Serve(Table);
            _game.Wallet.TrySpend(_game.Wallet.Coins);
            _events.Clear();
        }

        private void Listen()
        {
            _game.Orders.OnCustomerArrived += (table, order) => _events.Add($"arrived {table}");
            _game.Orders.OnOrderServed += (table, order, coins) => _events.Add($"served {table} for {coins}");
            _game.Orders.OnCustomerLeft += table => _events.Add($"left {table}");
            _game.Board.OnItemServed += (cell, item, destination) =>
                _events.Add($"item {cell} to table {destination.Table} dish {destination.Dish}");
        }

        // A spawn counts as a discovery; Grid.Place would not.
        private void Discover(int chain, int level)
        {
            _game.Board.TrySpawn(new Item(chain, level), SpecCatalogue.SushiOutput, out int cell);
            _game.Grid.Remove(cell);
        }

        private void BuyNori()
        {
            _game.Wallet.Add(60);
            _game.Gates.Buy(Sushi, 3);
        }

        private Order OrderAt(int table)
        {
            Assert.That(_game.Orders.TryGetOrder(table, out Order order), Is.True, $"Nobody sits at table {table}.");
            return order;
        }

        private void AdvanceAndTick(double seconds)
        {
            _game.Clock.AdvanceSeconds(seconds);
            _game.Orders.Tick();
        }
    }
}
