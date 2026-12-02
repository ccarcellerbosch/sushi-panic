using System;
using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Core;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;

namespace SushiPanic.Tests.EditMode.Domain
{
    public sealed class StationServiceTests
    {
        private const int Sushi = SpecCatalogue.Sushi;
        private const int SushiStation = SpecCatalogue.SushiStation;
        private const int NoodleStation = SpecCatalogue.NoodleStation;
        private const int CellNextToSushiStation = 31;

        private DomainHarness _game;

        [SetUp]
        public void SetUp() => ServiceLocator.Clear();

        [TearDown]
        public void TearDown() => ServiceLocator.Clear();

        [Test]
        public void AtStart_SushiIsOpenAndFull_AndNoodleIsLocked()
        {
            Start();

            Assert.That(_game.Stations.IsUnlocked(SushiStation), Is.True);
            Assert.That(_game.Stations.Charges(SushiStation), Is.EqualTo(15));
            Assert.That(_game.Stations.Capacity(SushiStation), Is.EqualTo(15));
            Assert.That(_game.Stations.IsUnlocked(NoodleStation), Is.False);
            Assert.That(_game.Stations.Charges(NoodleStation), Is.Zero);
        }

        [Test]
        public void Tap_UsesOneCharge_AndSpawnsInTheCellNextToTheStation()
        {
            var random = new ScriptedRandom(0);
            Start(random);

            Assert.That(_game.Stations.Tap(SushiStation), Is.EqualTo(TapOutcome.Spawned));
            Assert.That(_game.Stations.Charges(SushiStation), Is.EqualTo(14));
            Assert.That(_game.ItemAt(CellNextToSushiStation), Is.EqualTo(new Item(Sushi, 1)));
            Assert.That(random.Remaining, Is.Zero, "At quantity level 1 there is no bonus roll.");
        }

        [Test]
        public void Tap_OnAFullBoard_IsRejected_AndKeepsItsCharge()
        {
            Start();
            var rejections = new List<(int, TapOutcome)>();
            _game.Stations.OnTapRejected += (station, reason) => rejections.Add((station, reason));
            _game.FillBoard(SpecCatalogue.Noodle, 1);

            Assert.That(_game.Stations.Tap(SushiStation), Is.EqualTo(TapOutcome.BoardFull));
            Assert.That(_game.Stations.Charges(SushiStation), Is.EqualTo(15));
            Assert.That(rejections, Is.EqualTo(new[] { (SushiStation, TapOutcome.BoardFull) }));
        }

        [Test]
        public void Tap_WithNoChargesLeft_IsRejected()
        {
            Start();
            for (int tap = 0; tap < 15; tap++)
            {
                Assert.That(_game.Stations.Tap(SushiStation), Is.EqualTo(TapOutcome.Spawned));
            }

            Assert.That(_game.Stations.Tap(SushiStation), Is.EqualTo(TapOutcome.NoCharges));
        }

        [Test]
        public void Tap_OnALockedStation_IsRejected()
        {
            Start();

            Assert.That(_game.Stations.Tap(NoodleStation), Is.EqualTo(TapOutcome.Locked));
        }

        [Test]
        public void Recharge_AddsOneChargePerChargeTime()
        {
            Start();
            var changes = new List<int>();
            TapTimes(3);
            _game.Stations.OnChargesChanged += (station, charges) => changes.Add(charges);

            AdvanceAndTick(4.0);
            AdvanceAndTick(3.9);
            AdvanceAndTick(0.1);

            Assert.That(changes, Is.EqualTo(new[] { 13, 14 }));
        }

        [Test]
        public void Recharge_WhileTheAppIsClosed_StopsAtCapacity()
        {
            Start();
            TapTimes(5);

            _game.Clock.Advance(TimeSpan.FromDays(1));
            _game.Stations.Tick();

            Assert.That(_game.Stations.Charges(SushiStation), Is.EqualTo(15));
        }

        [Test]
        public void AFullStation_BanksNoTime()
        {
            Start();
            _game.Clock.Advance(TimeSpan.FromHours(1));
            TapTimes(1);

            AdvanceAndTick(3.9);
            Assert.That(_game.Stations.Charges(SushiStation), Is.EqualTo(14), "The hour spent full must not count.");

            AdvanceAndTick(0.1);
            Assert.That(_game.Stations.Charges(SushiStation), Is.EqualTo(15));
        }

        [Test]
        public void TheClockGoingBack_GrantsNothing_AndRestartsTheCurrentCharge()
        {
            Start();
            TapTimes(1);

            _game.Clock.Advance(TimeSpan.FromHours(-1));
            _game.Stations.Tick();
            AdvanceAndTick(3.9);
            Assert.That(_game.Stations.Charges(SushiStation), Is.EqualTo(14));

            AdvanceAndTick(0.1);
            Assert.That(_game.Stations.Charges(SushiStation), Is.EqualTo(15));
        }

        [Test]
        public void Unlock_CostsItsPrice_AndOpensTheStationFull()
        {
            Start();

            Assert.That(_game.Stations.Unlock(NoodleStation), Is.EqualTo(UnlockOutcome.NotEnoughCoins));

            _game.Wallet.Add(150);
            Assert.That(_game.Stations.Unlock(NoodleStation), Is.EqualTo(UnlockOutcome.Unlocked));
            Assert.That(_game.Wallet.Coins, Is.Zero);
            Assert.That(_game.Stations.IsUnlocked(NoodleStation), Is.True);
            Assert.That(_game.Stations.Charges(NoodleStation), Is.EqualTo(15));
            Assert.That(_game.Stations.Unlock(NoodleStation), Is.EqualTo(UnlockOutcome.AlreadyUnlocked));
        }

        [Test]
        public void SpeedUpgrade_ShortensTheChargeTime()
        {
            Start();
            _game.Wallet.Add(40);

            Assert.That(_game.Stations.Upgrade(SushiStation, UpgradeKind.Speed), Is.EqualTo(UpgradeOutcome.Upgraded));
            Assert.That(_game.Stations.UpgradeLevel(SushiStation, UpgradeKind.Speed), Is.EqualTo(2));
            Assert.That(_game.Wallet.Coins, Is.Zero);

            TapTimes(1);
            AdvanceAndTick(3.4);
            Assert.That(_game.Stations.Charges(SushiStation), Is.EqualTo(15));
        }

        [Test]
        public void CapacityUpgrade_LetsAFullStationKeepRecharging()
        {
            Start();
            _game.Wallet.Add(30);

            _game.Stations.Upgrade(SushiStation, UpgradeKind.Capacity);
            AdvanceAndTick(4.0);

            Assert.That(_game.Stations.Capacity(SushiStation), Is.EqualTo(20));
            Assert.That(_game.Stations.Charges(SushiStation), Is.EqualTo(16));
        }

        [Test]
        public void Upgrade_PastTheTopLevel_IsRefused()
        {
            Start();
            _game.Wallet.Add(30 + 70 + 160 + 360);

            for (int level = 2; level <= 5; level++)
            {
                Assert.That(_game.Stations.Upgrade(SushiStation, UpgradeKind.Capacity), Is.EqualTo(UpgradeOutcome.Upgraded));
            }

            Assert.That(_game.Stations.Upgrade(SushiStation, UpgradeKind.Capacity), Is.EqualTo(UpgradeOutcome.MaxLevel));
            Assert.That(_game.Stations.Capacity(SushiStation), Is.EqualTo(40));
            Assert.That(_game.Wallet.Coins, Is.Zero);
        }

        [Test]
        public void Upgrade_WithoutTheCoins_OrOnALockedStation_ChangesNothing()
        {
            Start();
            _game.Wallet.Add(99);

            Assert.That(_game.Stations.Upgrade(SushiStation, UpgradeKind.Quality), Is.EqualTo(UpgradeOutcome.NotEnoughCoins));
            Assert.That(_game.Stations.Upgrade(NoodleStation, UpgradeKind.Speed), Is.EqualTo(UpgradeOutcome.Locked));
            Assert.That(_game.Stations.UpgradeLevel(SushiStation, UpgradeKind.Quality), Is.EqualTo(1));
            Assert.That(_game.Wallet.Coins, Is.EqualTo(99));
        }

        [Test]
        public void TopQuality_NeverSpawnsLevelsBehindAnUnboughtGate()
        {
            Start(new Pcg32Random(11UL));
            _game.Wallet.Add(100 + 250 + 600 + 1400);
            for (int level = 2; level <= 5; level++)
            {
                _game.Stations.Upgrade(SushiStation, UpgradeKind.Quality);
            }

            var spawned = new List<(int Cell, Item Item)>();
            _game.Board.OnItemSpawned += (cell, item, origin) => spawned.Add((cell, item));
            var levelsSeen = new HashSet<int>();

            for (int tap = 0; tap < 300; tap++)
            {
                if (_game.Stations.Charges(SushiStation) == 0)
                {
                    _game.Clock.Advance(TimeSpan.FromDays(1));
                    _game.Stations.Tick();
                }

                _game.Stations.Tap(SushiStation);
                foreach ((int cell, Item item) in spawned)
                {
                    levelsSeen.Add(item.Level);
                    _game.Grid.Remove(cell);
                }

                spawned.Clear();
            }

            Assert.That(levelsSeen, Is.EquivalentTo(new[] { 1, 2 }), "Without Nori, Q5 folds L3–L5 into L2.");
        }

        [Test]
        public void QuantityBonus_SpawnsASecondItemForFree()
        {
            // Level roll, bonus roll (5 < 10 %), level roll of the bonus item.
            var random = new ScriptedRandom(0, 5, 0);
            Start(random);
            _game.Wallet.Add(60);
            _game.Stations.Upgrade(SushiStation, UpgradeKind.Quantity);

            Assert.That(_game.Stations.Tap(SushiStation), Is.EqualTo(TapOutcome.Spawned));
            Assert.That(_game.Stations.Charges(SushiStation), Is.EqualTo(14));
            Assert.That(_game.ItemAt(31), Is.EqualTo(new Item(Sushi, 1)));
            Assert.That(_game.ItemAt(30), Is.EqualTo(new Item(Sushi, 1)));
            Assert.That(random.Remaining, Is.Zero);
        }

        [Test]
        public void QuantityBonus_IsSkippedWhenTheBoardHasNoRoomLeft()
        {
            Start(new ScriptedRandom(0, 0, 0));
            _game.Wallet.Add(60);
            _game.Stations.Upgrade(SushiStation, UpgradeKind.Quantity);
            _game.FillBoard(SpecCatalogue.Noodle, 1);
            _game.Grid.Remove(CellNextToSushiStation);

            Assert.That(_game.Stations.Tap(SushiStation), Is.EqualTo(TapOutcome.Spawned));
            Assert.That(_game.ItemAt(CellNextToSushiStation), Is.EqualTo(new Item(Sushi, 1)));
            Assert.That(_game.Grid.EmptyCellCount, Is.Zero);
        }

        [Test]
        public void TappingAndTicking_AllocateNothing()
        {
            Start();
            _game.Stations.OnChargesChanged += IgnoreCharges;
            _game.Board.OnItemSpawned += IgnoreSpawn;

            NoAllocation.Assert(() =>
            {
                _game.Stations.Tap(SushiStation);
                AdvanceAndTick(10);
                ClearBoard();
            });
        }

        private void Start(IRandom random = null) => _game = new DomainHarness(random);

        private void TapTimes(int taps)
        {
            for (int tap = 0; tap < taps; tap++)
            {
                _game.Stations.Tap(SushiStation);
            }
        }

        private void AdvanceAndTick(double seconds)
        {
            _game.Clock.AdvanceSeconds(seconds);
            _game.Stations.Tick();
        }

        private void ClearBoard()
        {
            for (int cell = 0; cell < _game.Grid.CellCount; cell++)
            {
                if (_game.Grid.TryGetItem(cell, out _))
                {
                    _game.Grid.Remove(cell);
                }
            }
        }

        private static void IgnoreCharges(int station, int charges)
        {
        }

        [Test]
        public void RechargeProgress_FillsOverAChargeTime_AndIsZeroWhenFullOrLocked()
        {
            Start();
            Assert.That(_game.Stations.RechargeProgress(SushiStation), Is.Zero, "full: nothing charges");
            Assert.That(_game.Stations.RechargeProgress(NoodleStation), Is.Zero, "locked");

            _game.Stations.Tap(SushiStation);
            _game.Clock.AdvanceSeconds(2);

            Assert.That(_game.Stations.RechargeProgress(SushiStation), Is.EqualTo(0.5f).Within(1e-4f), "half of a 4 s charge");
        }

        [Test]
        public void ReadingRechargeProgress_AllocatesNothing()
        {
            Start();
            _game.Stations.Tap(SushiStation);

            NoAllocation.Assert(() => _game.Stations.RechargeProgress(SushiStation));
        }

        private static void IgnoreSpawn(int cell, Item item, BoardPoint origin)
        {
        }
    }
}
