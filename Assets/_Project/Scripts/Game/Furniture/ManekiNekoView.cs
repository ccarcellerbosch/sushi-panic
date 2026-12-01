using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Services;
using SushiPanic.Feel;
using SushiPanic.Game.Feedback;
using UnityEngine;

namespace SushiPanic.Game.Furniture
{
    /// <summary>
    /// The maneki-neko waves its raised paw at every new customer (spec §9). Sleeps (disables Update) while the paw
    /// is still; a piece in the inventory doesn't wave.
    /// </summary>
    public sealed class ManekiNekoView : MonoBehaviour
    {
        [Tooltip("Turns about its local Z to wave; its pivot is the shoulder.")]
        [SerializeField] private Transform _paw;
        [SerializeField] private FeelConfig _feel;

        private readonly LazyService<IOrderService> _orders = new LazyService<IOrderService>();

        private Quaternion _rest;
        private Spring _swing;

        private void Awake()
        {
            _rest = _paw.localRotation;
            _orders.Value.OnCustomerArrived += HandleCustomerArrived;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (_orders.IsResolved)
            {
                _orders.Value.OnCustomerArrived -= HandleCustomerArrived;
            }
        }

        private void HandleCustomerArrived(int table, Order order)
        {
            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            _swing.Impulse(_feel.Furniture.WaveImpulse);
            enabled = true;
        }

        private void Update()
        {
            _swing.Step(0f, _feel.Furniture.Wave, Time.deltaTime);
            _paw.localRotation = _rest * Quaternion.Euler(0f, 0f, _swing.Value);
            if (_swing.IsSettled(0f, 0.05f))
            {
                _swing = default;
                _paw.localRotation = _rest;
                enabled = false;
            }
        }
    }
}
