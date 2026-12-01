using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;
using UnityEngine;

namespace SushiPanic.Game
{
    /// <summary>
    /// Moves the time-based rules on while the game runs: station recharge and customer arrivals. The domain has no
    /// clock of its own to wake it up; both ticks only compare timestamps, so calling them every frame is cheap.
    /// </summary>
    public sealed class RulesTicker : MonoBehaviour
    {
        private readonly LazyService<IStationService> _stations = new LazyService<IStationService>();
        private readonly LazyService<IOrderService> _orders = new LazyService<IOrderService>();

        private void Update()
        {
            _stations.Value.Tick();
            _orders.Value.Tick();
        }
    }
}
