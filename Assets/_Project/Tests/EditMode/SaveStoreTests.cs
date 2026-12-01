using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;
using SushiPanic.Game.Save;
using SushiPanic.Tests.EditMode.Domain;
using UnityEngine;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>The save file on disk: the JSON round trip, a missing file, a damaged one, and a kill mid-write.</summary>
    public sealed class SaveStoreTests
    {
        private string _folder;
        private SaveStore _store;

        private string SavePath => Path.Combine(_folder, "save.json");

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "SushiPanicSaveTests", Guid.NewGuid().ToString("N"));
            _store = new SaveStore(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            ServiceLocator.Clear();
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, recursive: true);
            }
        }

        [Test]
        public void WithNoFile_ThereIsNoSave()
        {
            Assert.That(_store.TryLoad(out _), Is.False);
        }

        [Test]
        public void AFileFromBeforeTheShop_LoadsWithTheStartingFurniture()
        {
            // What the previous build wrote: version 1, no furniture. JsonUtility fills in an empty one on reading.
            ServiceLocator.Clear();
            SaveData save = new DomainHarness().Saves.Capture();
            save.Version = 1;
            string json = Regex.Replace(JsonUtility.ToJson(save), @",""Furniture"":.*\}$", "}");
            Assume.That(json, Does.Not.Contain("Furniture"));
            Directory.CreateDirectory(_folder);
            File.WriteAllText(SavePath, json);
            ServiceLocator.Clear();
            var reopened = new DomainHarness();

            Assert.That(_store.TryLoad(out SaveData read), Is.True);
            Assert.That(() => reopened.Saves.Restore(read), Throws.Nothing);
            Assert.That(reopened.Floor.Placed.Count, Is.EqualTo(2));
        }

        [Test]
        public void EveryField_SurvivesTheJsonRoundTrip()
        {
            SaveData written = Sample();
            _store.Write(written);

            Assert.That(_store.TryLoad(out SaveData read), Is.True);
            Assert.That(read.Version, Is.EqualTo(written.Version));
            Assert.That(read.SavedAtUtcTicks, Is.EqualTo(written.SavedAtUtcTicks));
            Assert.That(read.Coins, Is.EqualTo(1234));
            Assert.That(read.BoughtGates, Is.EqualTo(new[] { 1, 0 }));
            Assert.That(read.Cells[1].Cell, Is.EqualTo(7));
            Assert.That(read.Cells[1].Level, Is.EqualTo(3));
            Assert.That(read.DiscoveredLevels, Is.EqualTo(new[] { 0b111, 0b1 }));
            Assert.That(read.Stations[0].RechargeStartUtcTicks, Is.EqualTo(written.Stations[0].RechargeStartUtcTicks));
            Assert.That(read.Stations[0].UpgradeLevels, Is.EqualTo(new[] { 2, 1, 1, 3 }));
            Assert.That(read.Orders.IsFirstOrderPending, Is.False);
            Assert.That(read.Orders.Tables[0].DishLevels, Is.EqualTo(new[] { 2, 4 }));
            Assert.That(read.Orders.Tables[0].PatienceTicks, Is.EqualTo(written.Orders.Tables[0].PatienceTicks));
        }

        [Test]
        public void WritingAgain_ReplacesTheSave_AndLeavesNoTemporaryFile()
        {
            _store.Write(Sample());
            SaveData second = Sample();
            second.Coins = 7;

            _store.Write(second);

            Assert.That(_store.TryLoad(out SaveData read), Is.True);
            Assert.That(read.Coins, Is.EqualTo(7));
            Assert.That(Directory.GetFiles(_folder), Is.EqualTo(new[] { SavePath }));
        }

        [Test]
        public void AKillBeforeTheReplace_StillLoadsTheNewSave()
        {
            _store.Write(Sample());
            File.Move(SavePath, SavePath + ".tmp");

            Assert.That(_store.TryLoad(out SaveData read), Is.True);
            Assert.That(read.Coins, Is.EqualTo(1234));
        }

        [Test]
        public void ADamagedFile_IsReported_AndCanBeSetAside()
        {
            File.WriteAllText(SavePath, "{ \"Coins\": 12, \"Cells\": [");

            Assert.Throws<SaveDataException>(() => _store.TryLoad(out _));

            _store.SetAside();
            Assert.That(_store.TryLoad(out _), Is.False, "a set-aside save is not loaded again");
            Assert.That(File.Exists(SavePath + ".bad"), Is.True, "it is kept for a bug report");
        }

        [Test]
        public void Delete_RemovesTheSave()
        {
            _store.Write(Sample());

            _store.Delete();

            Assert.That(_store.TryLoad(out _), Is.False);
        }

        private static SaveData Sample() => new SaveData
        {
            SavedAtUtcTicks = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc).Ticks,
            Coins = 1234,
            BoughtGates = new[] { 1, 0 },
            Cells = new[]
            {
                new CellSave { Cell = 0, Chain = 0, Level = 1 },
                new CellSave { Cell = 7, Chain = 1, Level = 3 },
            },
            DiscoveredLevels = new[] { 0b111, 0b1 },
            Stations = new[]
            {
                new StationSave
                {
                    Unlocked = true,
                    Charges = 9,
                    RechargeStartUtcTicks = new DateTime(2026, 12, 1, 9, 59, 30, DateTimeKind.Utc).Ticks,
                    UpgradeLevels = new[] { 2, 1, 1, 3 },
                },
            },
            Orders = new OrderProgressSave
            {
                CompletedOrders = 6,
                IsFirstOrderPending = false,
                Tables = new[]
                {
                    new TableSave
                    {
                        HasOrder = true,
                        DishChains = new[] { 0, 0 },
                        DishLevels = new[] { 2, 4 },
                        Reward = 109,
                        PatienceTicks = TimeSpan.FromSeconds(45).Ticks,
                    },
                },
            },
        };
    }
}
