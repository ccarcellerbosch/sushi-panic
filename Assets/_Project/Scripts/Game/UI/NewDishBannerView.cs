using SushiPanic.Domain.Board;
using SushiPanic.Domain.Services;
using SushiPanic.Feel;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.Feedback;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SushiPanic.Game.UI
{
    /// <summary>
    /// The "New dish!" banner (spec §4): the first time a dish appears, it pops in with the dish and its bonus.
    /// Discoveries that come together wait their turn. Sleeps (disables Update) while hidden.
    /// </summary>
    public sealed class NewDishBannerView : MonoBehaviour
    {
        // A burst of discoveries can't outgrow this; the oldest waiting one gives way.
        private const int QueueCapacity = 8;

        // Centred, just above the top edge, a few metres in front of the camera.

        private static readonly Vector3 ConfettiViewportPoint = new Vector3(0.5f, 1.02f, 12f);


        [SerializeField] private RectTransform _panel;
        [SerializeField] private TMP_Text _dishName;
        [SerializeField] private TMP_Text _bonus;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _iconLevel;
        [SerializeField] private DishCatalogue _dishes;
        [SerializeField] private FeelConfig _feel;
        [SerializeField] private VfxPlayer _vfx;
        [Tooltip("Confetti falls from just above the top of its view.")]
        [SerializeField] private Camera _camera;

        private readonly LazyService<IBoardService> _board = new LazyService<IBoardService>();
        private readonly Item[] _waitingDishes = new Item[QueueCapacity];
        private readonly int[] _waitingBonuses = new int[QueueCapacity];

        private int _firstWaiting;
        private int _waitingCount;
        private float _remainingSeconds;
        private Spring _pop;

        private UiFeel Feel => _feel.Ui;

        private void Awake()
        {
            _board.Value.OnDishDiscovered += HandleDishDiscovered;
            Hide();
        }

        private void OnDestroy()
        {
            if (_board.IsResolved)
            {
                _board.Value.OnDishDiscovered -= HandleDishDiscovered;
            }
        }

        private void HandleDishDiscovered(Item dish, int bonus)
        {
            if (_waitingCount == QueueCapacity)
            {
                _firstWaiting = (_firstWaiting + 1) % QueueCapacity;
                _waitingCount--;
            }

            int slot = (_firstWaiting + _waitingCount) % QueueCapacity;
            _waitingDishes[slot] = dish;
            _waitingBonuses[slot] = bonus;
            _waitingCount++;

            if (!_panel.gameObject.activeSelf)
            {
                ShowNext();
            }
        }

        private void ShowNext()
        {
            Item dish = _waitingDishes[_firstWaiting];
            int bonus = _waitingBonuses[_firstWaiting];
            _firstWaiting = (_firstWaiting + 1) % QueueCapacity;
            _waitingCount--;

            _dishName.text = _dishes.DishName(dish);
            _bonus.SetText("+{0}", bonus);
            _icon.color = _dishes.LevelColor(dish);
            _iconLevel.SetText("{0}", dish.Level);

            _pop = new Spring(Feel.BannerPopStartScale);
            _panel.localScale = Vector3.one * _pop.Value;
            _remainingSeconds = Feel.BannerSeconds;
            _panel.gameObject.SetActive(true);
            enabled = true;
            _vfx.Play(VfxCue.Confetti, _camera.ViewportToWorldPoint(ConfettiViewportPoint));
        }

        private void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;
            _pop.Step(1f, Feel.BannerPop, deltaTime);
            _panel.localScale = Vector3.one * _pop.Value;

            _remainingSeconds -= deltaTime;
            if (_remainingSeconds > 0f)
            {
                return;
            }

            if (_waitingCount > 0)
            {
                ShowNext();
            }
            else
            {
                Hide();
            }
        }

        private void Hide()
        {
            _panel.gameObject.SetActive(false);
            enabled = false;
        }
    }
}
