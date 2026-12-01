using System;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Game.Feedback;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SushiPanic.Game.UI
{
    /// <summary>One upgrade in the station panel (spec §5): its level, what the next level does, and its price.</summary>
    public sealed class UpgradeRowView : MonoBehaviour
    {
        private const string MaxLevelText = "MAX";

        [SerializeField] private TMP_Text _level;
        [SerializeField] private TMP_Text _effect;
        [SerializeField] private Button _buy;
        [SerializeField] private TMP_Text _price;
        [SerializeField] private ButtonShake _shake;

        private UpgradeKind _kind;
        private Action<UpgradeKind> _onBuy;

        public void Setup(UpgradeKind kind, Action<UpgradeKind> onBuy)
        {
            _kind = kind;
            _onBuy = onBuy;
            _buy.onClick.AddListener(Buy);
        }

        public void ShowLevel(int level, bool isMax, int nextCost)
        {
            _level.SetText("Lv {0}", level);
            _buy.interactable = !isMax;
            if (isMax)
            {
                _price.SetText(MaxLevelText);
            }
            else
            {
                _price.SetText("{0}", nextCost);
            }
        }

        /// <summary>What the upgrade does now and at the next level, such as "3.4 s → 2.9 s".</summary>
        public void ShowEffect(string format, float now, float next) => _effect.SetText(format, now, next);

        public void ShowEffect(string format, float now) => _effect.SetText(format, now);

        public void Refuse(UiFeel feel) => _shake.Play(feel.ButtonNo);

        private void OnDestroy() => _buy.onClick.RemoveListener(Buy);

        private void Buy() => _onBuy(_kind);
    }
}
