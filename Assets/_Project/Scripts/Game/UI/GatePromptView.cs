using System;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Services;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.Feedback;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SushiPanic.Game.UI
{
    /// <summary>
    /// The gate prompt (spec §6): two items would merge into a dish whose ingredient isn't bought yet. It names the
    /// ingredient, the dish and the price, and buying completes the merge. Modal: its backdrop takes every touch.
    /// </summary>
    public sealed class GatePromptView : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private TMP_Text _price;
        [SerializeField] private TMP_Text _coins;
        [SerializeField] private Button _buy;
        [SerializeField] private ButtonShake _buyShake;
        [SerializeField] private Button _cancel;
        [SerializeField] private DishCatalogue _dishes;
        [SerializeField] private FeelConfig _feel;

        private readonly LazyService<IBoardService> _board = new LazyService<IBoardService>();
        private readonly LazyService<IGateService> _gates = new LazyService<IGateService>();
        private readonly LazyService<IWalletService> _wallet = new LazyService<IWalletService>();

        private int _fromCell;
        private int _intoCell;

        public bool IsOpen => _panel.activeSelf;

        private void Awake()
        {
            _buy.onClick.AddListener(Buy);
            _cancel.onClick.AddListener(Close);
            _wallet.Value.OnCoinsChanged += DrawCoins;
            _panel.SetActive(false);
        }

        private void OnDestroy()
        {
            _buy.onClick.RemoveListener(Buy);
            _cancel.onClick.RemoveListener(Close);
            if (_wallet.IsResolved)
            {
                _wallet.Value.OnCoinsChanged -= DrawCoins;
            }
        }

        /// <summary>Asks to buy the ingredient that merging these two cells needs.</summary>
        public void Open(int fromCell, int intoCell)
        {
            if (!_board.Value.Board.TryGetItem(fromCell, out Item item) || !_gates.Value.TryGetNextGate(item.Chain, out GateDefinition gate))
            {
                throw new InvalidOperationException($"Cells {fromCell} and {intoCell} need no ingredient.");
            }

            _fromCell = fromCell;
            _intoCell = intoCell;

            // Strings are built once per opening, not per frame.
            string ingredient = _dishes.IngredientName(gate.IngredientId);
            _title.text = $"Unlock {ingredient}?";
            _body.text = $"{_dishes.DishName(new Item(item.Chain, gate.Level))} needs {ingredient}. You buy it once, for good.";
            _price.SetText("Buy for {0}", gate.Cost);
            DrawCoins(_wallet.Value.Coins);
            _panel.SetActive(true);
        }

        private void Buy()
        {
            if (_board.Value.BuyGateAndMerge(_fromCell, _intoCell) == GatePurchase.NotEnoughCoins)
            {
                _buyShake.Play(_feel.Ui.ButtonNo);
                return;
            }

            Close();
        }

        private void Close() => _panel.SetActive(false);

        private void DrawCoins(int coins) => _coins.SetText("You have {0} coins", coins);
    }
}
