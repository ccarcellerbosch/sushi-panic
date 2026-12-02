using UnityEngine;

namespace SushiPanic.Game.Feedback
{
    /// <summary>
    /// Every game-feel number in one asset (spec §12), so motion is tuned without touching code. Feedback only reads
    /// it; nothing here can change the outcome of an action.
    /// </summary>
    [CreateAssetMenu(menuName = "Sushi Panic/Feel Config", fileName = "FeelConfig")]
    public sealed class FeelConfig : ScriptableObject
    {
        [SerializeField] private ItemFeel _item = new ItemFeel();
        [SerializeField] private StationFeel _station = new StationFeel();
        [SerializeField] private SellBinFeel _sellBin = new SellBinFeel();
        [SerializeField] private UiFeel _ui = new UiFeel();
        [SerializeField] private CatFeel _cat = new CatFeel();
        [SerializeField] private FurnitureFeel _furniture = new FurnitureFeel();

        [System.NonSerialized] private bool _isCalm;

        public ItemFeel Item => _item;
        public StationFeel Station => _station;
        public SellBinFeel SellBin => _sellBin;
        public UiFeel Ui => _ui;
        public CatFeel Cat => _cat;
        public FurnitureFeel Furniture => _furniture;

        /// <summary>The juice toggle of spec §12: off, every group goes calm. Starts on in every session.</summary>
        public bool IsJuiceOn
        {
            get => !_isCalm;
            set
            {
                _isCalm = !value;
                foreach (FeelGroup group in new FeelGroup[] { _item, _station, _sellBin, _ui, _cat, _furniture })
                {
                    group.SetCalm(_isCalm);
                }
            }
        }
    }
}
