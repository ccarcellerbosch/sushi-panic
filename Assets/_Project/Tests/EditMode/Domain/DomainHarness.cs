using System;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Core;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;

namespace SushiPanic.Tests.EditMode.Domain
{
    /// <summary>
    /// The real domain services on the spec catalogue, registered the way the bootstrap does it.
    /// Tests clear the <see cref="ServiceLocator"/> in their TearDown.
    /// </summary>
    internal sealed class DomainHarness
    {
        public static readonly DateTime Start = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        public DomainHarness(IRandom random = null)
        {
            Catalogue = SpecCatalogue.Create();
            Clock = new FakeClock(Start);
            Grid = new MergeBoard(Catalogue.BoardColumns, Catalogue.BoardRows);
            Wallet = new WalletService();
            Gates = new GateService(Catalogue.Chains);
            Board = new BoardService(Catalogue, Grid, Clock);
            Stations = new StationService(Catalogue, Clock, random ?? new Pcg32Random(2026UL));

            ServiceLocator.Register<IWalletService>(Wallet);
            ServiceLocator.Register<IGateService>(Gates);
            ServiceLocator.Register<IBoardService>(Board);
            ServiceLocator.Register<IStationService>(Stations);
            ServiceLocator.InitializeAll();
        }

        public GameCatalogue Catalogue { get; }
        public FakeClock Clock { get; }

        /// <summary>The board's cells, for setting up a position directly.</summary>
        public MergeBoard Grid { get; }

        public WalletService Wallet { get; }
        public GateService Gates { get; }
        public BoardService Board { get; }
        public StationService Stations { get; }

        public void Place(int cell, int chain, int level) => Grid.Place(cell, new Item(chain, level));

        public void FillBoard(int chain, int level)
        {
            for (int cell = 0; cell < Grid.CellCount; cell++)
            {
                if (!Grid.TryGetItem(cell, out _))
                {
                    Grid.Place(cell, new Item(chain, level));
                }
            }
        }

        public Item ItemAt(int cell)
        {
            if (!Grid.TryGetItem(cell, out Item item))
            {
                throw new InvalidOperationException($"Cell {cell} is empty.");
            }

            return item;
        }

        public void BuyAllGates(int chain)
        {
            Wallet.Add(20000);
            while (Gates.TryGetNextGate(chain, out GateDefinition gate))
            {
                Gates.Buy(chain, gate.Level);
            }
        }
    }
}
