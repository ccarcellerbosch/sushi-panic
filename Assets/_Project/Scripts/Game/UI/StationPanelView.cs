using System;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.Feedback;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SushiPanic.Game.UI
{
    /// <summary>
    /// The station panel (spec §5 and §6): unlock a locked station, buy its four upgrades and the chain's next
    /// ingredient, and see the chain's menu. It shows what the services say and asks them to act; refusals shake the
    /// button. Modal: its backdrop takes every touch while it is open.
    /// </summary>
    public sealed class StationPanelView : MonoBehaviour
    {
        private const int NoStation = -1;

        // Levels from here on have no model in the slice and show as silhouettes in the menu (spec §6).
        private const int FirstSilhouetteLevel = 9;

        private static readonly Color UndiscoveredChip = new Color32(206, 196, 180, 255);
        private static readonly Color SilhouetteChip = new Color32(92, 80, 84, 255);

        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _charges;
        [SerializeField] private Button _close;

        [Header("Locked station")]
        [SerializeField] private GameObject _lockedSection;
        [SerializeField] private Button _unlock;
        [SerializeField] private TMP_Text _unlockLabel;
        [SerializeField] private ButtonShake _unlockShake;

        [Header("Open station")]
        [SerializeField] private GameObject _openSection;
        [Tooltip("One row per upgrade, in UpgradeKind order: speed, capacity, quantity, quality.")]
        [SerializeField] private UpgradeRowView[] _upgrades = Array.Empty<UpgradeRowView>();
        [SerializeField] private Button _ingredient;
        [SerializeField] private TMP_Text _ingredientLabel;
        [SerializeField] private ButtonShake _ingredientShake;

        [Header("Menu")]
        [SerializeField] private Image[] _menuChips = Array.Empty<Image>();
        [SerializeField] private TMP_Text[] _menuLevels = Array.Empty<TMP_Text>();

        [SerializeField] private DishCatalogue _dishes;
        [SerializeField] private FeelConfig _feel;

        private readonly LazyService<IStationService> _stations = new LazyService<IStationService>();
        private readonly LazyService<IGateService> _gates = new LazyService<IGateService>();
        private readonly LazyService<IBoardService> _board = new LazyService<IBoardService>();

        private int _station = NoStation;

        public bool IsOpen => _panel.activeSelf;

        public void Open(int station)
        {
            _station = station;
            Refresh();
            _panel.SetActive(true);
        }

        private void Awake()
        {
            _close.onClick.AddListener(Close);
            _unlock.onClick.AddListener(Unlock);
            _ingredient.onClick.AddListener(BuyIngredient);
            Action<UpgradeKind> upgrade = Upgrade;
            for (int row = 0; row < _upgrades.Length; row++)
            {
                _upgrades[row].Setup((UpgradeKind)row, upgrade);
            }

            IStationService stations = _stations.Value;
            stations.OnChargesChanged += HandleChargesChanged;
            stations.OnStationUnlocked += HandleStationChanged;
            stations.OnStationUpgraded += HandleStationUpgraded;
            _gates.Value.OnGateBought += HandleGateBought;
            _panel.SetActive(false);
        }

        private void OnDestroy()
        {
            _close.onClick.RemoveListener(Close);
            _unlock.onClick.RemoveListener(Unlock);
            _ingredient.onClick.RemoveListener(BuyIngredient);
            if (_stations.IsResolved)
            {
                IStationService stations = _stations.Value;
                stations.OnChargesChanged -= HandleChargesChanged;
                stations.OnStationUnlocked -= HandleStationChanged;
                stations.OnStationUpgraded -= HandleStationUpgraded;
            }

            if (_gates.IsResolved)
            {
                _gates.Value.OnGateBought -= HandleGateBought;
            }
        }

        private void Close()
        {
            _panel.SetActive(false);
            _station = NoStation;
        }

        private void Unlock()
        {
            if (_stations.Value.Unlock(_station) == UnlockOutcome.NotEnoughCoins)
            {
                _unlockShake.Play(_feel.Ui.ButtonNo);
            }
        }

        private void Upgrade(UpgradeKind kind)
        {
            if (_stations.Value.Upgrade(_station, kind) == UpgradeOutcome.NotEnoughCoins)
            {
                _upgrades[(int)kind].Refuse(_feel.Ui);
            }
        }

        private void BuyIngredient()
        {
            int chain = _stations.Value.Definition(_station).Chain;
            if (_gates.Value.TryGetNextGate(chain, out GateDefinition gate) &&
                _gates.Value.Buy(chain, gate.Level) == GatePurchase.NotEnoughCoins)
            {
                _ingredientShake.Play(_feel.Ui.ButtonNo);
            }
        }

        private void HandleChargesChanged(int station, int charges) => RefreshIfShowing(station);

        private void HandleStationChanged(int station) => RefreshIfShowing(station);

        private void HandleStationUpgraded(int station, UpgradeKind kind, int level) => RefreshIfShowing(station);

        private void HandleGateBought(int chain, GateDefinition gate) => RefreshIfShowing(_station);

        private void RefreshIfShowing(int station)
        {
            if (_station != NoStation && station == _station)
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            IStationService stations = _stations.Value;
            StationDefinition station = stations.Definition(_station);
            bool isUnlocked = stations.IsUnlocked(_station);

            _title.text = char.ToUpperInvariant(station.Id[0]) + station.Id.Substring(1) + " Station";
            _lockedSection.SetActive(!isUnlocked);
            _openSection.SetActive(isUnlocked);
            if (isUnlocked)
            {
                _charges.SetText("Charges {0}/{1}", stations.Charges(_station), stations.Capacity(_station));
                ShowUpgrades(stations);
                ShowIngredient(station.Chain);
            }
            else
            {
                _charges.SetText("Not open yet");
                _unlockLabel.SetText("Unlock for {0}", station.UnlockCost);
            }

            ShowMenu(station.Chain);
        }

        private void ShowUpgrades(IStationService stations)
        {
            UpgradeTable table = stations.Upgrades;
            for (int row = 0; row < _upgrades.Length; row++)
            {
                var kind = (UpgradeKind)row;
                int level = stations.UpgradeLevel(_station, kind);
                bool isMax = level >= table.MaxLevel;
                int next = isMax ? level : level + 1;
                UpgradeRowView view = _upgrades[row];
                view.ShowLevel(level, isMax, isMax ? 0 : table.CostToReach(kind, next));

                switch (kind)
                {
                    case UpgradeKind.Speed:
                        ShowEffect(view, isMax, "Charge every {0:0.0} s", "{0:0.0} s → {1:0.0} s",
                            (float)table.ChargeTime(level).TotalSeconds, (float)table.ChargeTime(next).TotalSeconds);
                        break;
                    case UpgradeKind.Capacity:
                        ShowEffect(view, isMax, "Holds {0} charges", "Holds {0} → {1}", table.Capacity(level), table.Capacity(next));
                        break;
                    case UpgradeKind.Quantity:
                        ShowEffect(view, isMax, "{0}% bonus dish", "Bonus {0}% → {1}%", table.BonusChancePercent(level), table.BonusChancePercent(next));
                        break;
                    default:
                        ShowEffect(view, isMax, "Dishes quality {0}", "Quality {0} → {1}", level, next);
                        break;
                }
            }
        }

        private static void ShowEffect(UpgradeRowView view, bool isMax, string maxFormat, string format, float now, float next)
        {
            if (isMax)
            {
                view.ShowEffect(maxFormat, now);
            }
            else
            {
                view.ShowEffect(format, now, next);
            }
        }

        private void ShowIngredient(int chain)
        {
            bool hasNext = _gates.Value.TryGetNextGate(chain, out GateDefinition gate);
            _ingredient.interactable = hasNext;
            _ingredientLabel.text = hasNext
                ? $"Buy {_dishes.IngredientName(gate.IngredientId)}  ·  {gate.Cost}"
                : "Every ingredient bought";
        }

        // The chain's dishes in order: discovered ones in colour, the rest hidden, the model-less ones as silhouettes.
        private void ShowMenu(int chain)
        {
            int levels = _dishes.LevelCount(chain);
            IBoardService board = _board.Value;
            for (int chip = 0; chip < _menuChips.Length; chip++)
            {
                int level = chip + 1;
                bool isUsed = level <= levels;
                _menuChips[chip].gameObject.SetActive(isUsed);
                if (!isUsed)
                {
                    continue;
                }

                var item = new Item(chain, level);
                if (level >= FirstSilhouetteLevel)
                {
                    _menuChips[chip].color = SilhouetteChip;
                    _menuLevels[chip].SetText("{0}", level);
                }
                else if (board.IsDiscovered(item))
                {
                    _menuChips[chip].color = _dishes.LevelColor(item);
                    _menuLevels[chip].SetText("{0}", level);
                }
                else
                {
                    _menuChips[chip].color = UndiscoveredChip;
                    _menuLevels[chip].SetText("?");
                }
            }
        }
    }
}
