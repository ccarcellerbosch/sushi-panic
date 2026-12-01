using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;
using UnityEngine;

namespace SushiPanic.Game.Stations
{
    /// <summary>
    /// Lets the stations recharge while the game runs: the domain has no clock of its own to wake it up.
    /// <see cref="IStationService.Tick"/> only compares timestamps, so calling it every frame is cheap.
    /// </summary>
    public sealed class StationTicker : MonoBehaviour
    {
        private readonly LazyService<IStationService> _stations = new LazyService<IStationService>();

        private void Update() => _stations.Value.Tick();
    }
}
