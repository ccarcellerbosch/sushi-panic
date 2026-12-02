using System;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Core;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;
using SushiPanic.Domain.Tutorial;

namespace SushiPanic.Tests.EditMode.Domain
{
    /// <summary>
    /// The real domain services on the spec catalogue, registered the way the bootstrap does it.
    /// Tests clear the <see cref="ServiceLocator"/> in their TearDown.
    /// </summary>
    internal sealed class DomainHarness
    {
        public static readonly DateTime Start = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        /// <param name="random">Draws of the stations.</param>
        /// <param name="orderRandom">Draws of the orders, apart so a scripted test of one isn't shifted by the other.</param>
        /// <param name="catalogue">Replaces the spec catalogue.</param>
        public DomainHarness(IRandom random = null, IRandom orderRandom = null, GameCatalogue catalogue = null)
        {
            Catalogue = catalogue ?? SpecCatalogue.Create();
            Clock = new FakeClock(Start);
            Grid = new MergeBoard(Catalogue.BoardColumns, Catalogue.BoardRows);
            Wallet = new WalletService();
            Gates = new GateService(Catalogue.Chains);
            Board = new BoardService(Catalogue, Grid, Clock);
            Stations = new StationService(Catalogue, Clock, random ?? new Pcg32Random(2026UL));
            Floor = new FloorService(Catalogue.Floor, Catalogue.Furniture);
            Orders = new OrderService(Catalogue, Clock, orderRandom ?? new Pcg32Random(2027UL));
            Tutorial = new TutorialService();
            Saves = new SaveService(Clock);

            ServiceLocator.Register<IWalletService>(Wallet);
            ServiceLocator.Register<IGateService>(Gates);
            ServiceLocator.Register<IBoardService>(Board);
            ServiceLocator.Register<IStationService>(Stations);
            ServiceLocator.Register<IFloorService>(Floor);
            ServiceLocator.Register<IOrderService>(Orders);
            ServiceLocator.Register<ITutorialService>(Tutorial);
            ServiceLocator.Register<ISaveService>(Saves);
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
        public FloorService Floor { get; }
        public OrderService Orders { get; }
        public TutorialService Tutorial { get; }
        public SaveService Saves { get; }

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
