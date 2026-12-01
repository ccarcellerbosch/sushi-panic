using SushiPanic.Domain.Board;
using SushiPanic.Domain.Orders;
using SushiPanic.Game.Dishes;
using TMPro;
using UnityEngine;

namespace SushiPanic.Game.Dining
{
    /// <summary>The bubble above a seated customer: one icon per item of their order, with its level (spec §7).</summary>
    public sealed class OrderBubble : MonoBehaviour
    {
        [Tooltip("One slot per item an order can hold: the dish colour and its level.")]
        [SerializeField] private GameObject[] _slots;
        [SerializeField] private MeshRenderer[] _icons;
        [SerializeField] private TMP_Text[] _levels;
        [Tooltip("Distance between the two icons of a two-item order.")]
        [SerializeField] private float _pairSpacingMetres = 0.24f;

        public void Show(Order order, DishCatalogue dishes)
        {
            float firstX = order.Count == 1 ? 0f : -_pairSpacingMetres * 0.5f;
            for (int slot = 0; slot < _slots.Length; slot++)
            {
                bool isUsed = slot < order.Count;
                _slots[slot].SetActive(isUsed);
                if (!isUsed)
                {
                    continue;
                }

                Item item = order[slot];
                _slots[slot].transform.localPosition = new Vector3(firstX + slot * _pairSpacingMetres, 0f, 0f);
                _icons[slot].sharedMaterial = dishes.Material(item);
                _levels[slot].SetText("{0}", item.Level);
            }

            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
