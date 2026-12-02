using System;
using System.Collections.Generic;
using System.Globalization;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Core;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;
using SushiPanic.Domain.Tutorial;

namespace SushiPanic.Domain.Save
{
    public sealed class SaveService : ISaveService
    {
        private static readonly Type[] DependsOn =
        {
            typeof(IWalletService), typeof(IGateService), typeof(IBoardService), typeof(IStationService), typeof(IFloorService),
            typeof(IOrderService), typeof(ITutorialService),
        };

        private readonly IClock _clock;
        private ISaveParticipant[] _participants = Array.Empty<ISaveParticipant>();

        public SaveService(IClock clock)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        public IReadOnlyList<Type> Dependencies => DependsOn;

        public void Initialize() => _participants = new ISaveParticipant[]
        {
            ServiceLocator.GetService<IWalletService>(),
            ServiceLocator.GetService<IGateService>(),
            ServiceLocator.GetService<IBoardService>(),
            ServiceLocator.GetService<IStationService>(),

            // The floor before the orders: customers sit at tables that must already stand.
            ServiceLocator.GetService<IFloorService>(),
            ServiceLocator.GetService<IOrderService>(),

            // Last: it asks the board and the orders what the player can do next.
            ServiceLocator.GetService<ITutorialService>(),
        };

        public SaveData Capture()
        {
            var save = new SaveData { SavedAtUtcTicks = _clock.UtcNow.Ticks };
            foreach (ISaveParticipant participant in _participants)
            {
                participant.WriteTo(save);
            }

            return save;
        }

        public void Restore(SaveData save)
        {
            if (save == null)
            {
                throw new ArgumentNullException(nameof(save));
            }

            SaveDataException.Require(save.Version >= 1 && save.Version <= SaveData.CurrentVersion,
                "The save has version " + save.Version.ToString(CultureInfo.InvariantCulture) + "; this build reads versions 1 to " +
                SaveData.CurrentVersion.ToString(CultureInfo.InvariantCulture) + ".");

            foreach (ISaveParticipant participant in _participants)
            {
                participant.ReadFrom(save);
            }
        }

        public void Dispose()
        {
        }
    }
}
