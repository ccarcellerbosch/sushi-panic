using System;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;

namespace SushiPanic.Domain.Stations
{
    /// <summary>
    /// Stations: charges, recharge over time (also while the app is closed), spawning on tap, unlocks and upgrades (spec §5).
    /// Stations are identified by their index in <see cref="GameCatalogue.Stations"/>.
    /// </summary>
    public interface IStationService : IService, ISaveParticipant
    {
        /// <summary>Args: station, charges now.</summary>
        event Action<int, int> OnChargesChanged;

        /// <summary>Args: station.</summary>
        event Action<int> OnStationUnlocked;

        /// <summary>Args: station, upgrade, new level.</summary>
        event Action<int, UpgradeKind, int> OnStationUpgraded;

        /// <summary>A tap did nothing, for the "nope" feedback. Args: station, reason.</summary>
        event Action<int, TapOutcome> OnTapRejected;

        /// <summary>The number of stations, identified by their index.</summary>
        int StationCount { get; }

        /// <summary>The authored station: its chain and unlock cost.</summary>
        StationDefinition Definition(int station);

        /// <summary>What each upgrade level does and costs, for the station panel.</summary>
        UpgradeTable Upgrades { get; }

        bool IsUnlocked(int station);

        /// <summary>Charges as of the last <see cref="Tick"/> or action on the station.</summary>
        int Charges(int station);

        int Capacity(int station);

        /// <summary>
        /// How far the next charge has come, from 0 to 1, for the station's progress ring. 0 when the station is
        /// full or locked, since nothing is charging.
        /// </summary>
        float RechargeProgress(int station);

        int UpgradeLevel(int station, UpgradeKind kind);

        /// <summary>Uses a charge to spawn an item into the empty cell closest to the station, plus a possible bonus item.</summary>
        TapOutcome Tap(int station);

        /// <summary>Adds the charges earned since the last call. Cheap enough to call every frame.</summary>
        void Tick();

        UnlockOutcome Unlock(int station);

        UpgradeOutcome Upgrade(int station, UpgradeKind kind);
    }
}
