using SushiPanic.Domain.Board;
using SushiPanic.Domain.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SushiPanic.Game.UI
{
    /// <summary>
    /// The "Undo" toast after a sale (spec §4). It lasts as long as the domain lets a sale be undone, with a bar that
    /// runs out. Sleeps (disables Update) while hidden.
    /// </summary>
    public sealed class UndoToastView : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private Button _undo;
        [Tooltip("Bar that shrinks from the right as the undo window runs out.")]
        [SerializeField] private RectTransform _timeLeft;

        private readonly LazyService<IBoardService> _board = new LazyService<IBoardService>();

        private float _windowSeconds;
        private float _remainingSeconds;

        private void Awake()
        {
            _windowSeconds = (float)BoardService.SellUndoWindow.TotalSeconds;
            _undo.onClick.AddListener(Undo);
            _board.Value.OnItemSold += HandleItemSold;
            Hide();
        }

        private void OnDestroy()
        {
            _undo.onClick.RemoveListener(Undo);
            if (_board.IsResolved)
            {
                _board.Value.OnItemSold -= HandleItemSold;
            }
        }

        private void HandleItemSold(int cell, Item item, int coins)
        {
            _message.SetText("Sold for {0} coins", coins);
            _remainingSeconds = _windowSeconds;
            DrawTimeLeft(1f);
            _panel.SetActive(true);
            enabled = true;
        }

        private void Update()
        {
            _remainingSeconds -= Time.unscaledDeltaTime;
            if (_remainingSeconds <= 0f)
            {
                Hide();
                return;
            }

            DrawTimeLeft(_remainingSeconds / _windowSeconds);
        }

        private void DrawTimeLeft(float fraction) => _timeLeft.anchorMax = new Vector2(fraction, 1f);

        // Whether or not the domain still allows it (the coins may have been spent), the offer is over.
        private void Undo()
        {
            _board.Value.TryUndoLastSale();
            Hide();
        }

        private void Hide()
        {
            _panel.SetActive(false);
            enabled = false;
        }
    }
}
