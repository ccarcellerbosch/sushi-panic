using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;
using SushiPanic.Domain.Tutorial;
using SushiPanic.Game.Board;
using SushiPanic.Game.Dining;
using SushiPanic.Game.Furniture;
using SushiPanic.Game.UI;
using TutorialKit;
using UnityEngine;

namespace SushiPanic.Game.Tutorial
{
    /// <summary>
    /// Sushi Panic's tutorial (spec §8, §15 DoD 1), played by the Tutorial Kit. Mochi the chef shows a new player how
    /// to cook, merge and serve, then how to upgrade and decorate once they can pay for it. Every step lets only its
    /// target take touches, and the upgrade signs, the shop and the edit button stay hidden until their chapter. This
    /// class gives the kit what it can't know: the targets, the conditions, the events and the save.
    /// </summary>
    public sealed class SushiTutorial : MonoBehaviour
    {
        // Saved chapter ids: renaming one would show it again to players who have done it.
        private const string CookChapter = "cook";
        private const string MergeChapter = "merge";
        private const string ServeChapter = "serve";
        private const string UpgradeChapter = "upgrade";
        private const string DecorateChapter = "decorate";

        private const int SushiCounter = 0;

        [SerializeField] private TutorialDirector _director;
        [SerializeField] private TutorialSpeaker _chef = new TutorialSpeaker("Mochi", null);
        [SerializeField] private Camera _camera;

        [Header("World")]
        [SerializeField] private BoardGrid _board;
        [SerializeField] private DiningView _dining;
        [SerializeField] private Transform _sushiCounter;
        [Tooltip("The + sign over the sushi counter, which opens its panel.")]
        [SerializeField] private Transform _sushiCounterSign;

        [Header("UI")]
        [SerializeField] private StationPanelView _stationPanel;
        [Tooltip("The station panel's Buy buttons, in UpgradeKind order.")]
        [SerializeField] private RectTransform[] _upgradeButtons = System.Array.Empty<RectTransform>();
        [SerializeField] private RectTransform _stationPanelClose;
        [SerializeField] private ShopPanelView _shopPanel;
        [SerializeField] private RectTransform _shopButton;
        [Tooltip("The shop's Buy buttons, in the rules' furniture order.")]
        [SerializeField] private RectTransform[] _shopBuyButtons = System.Array.Empty<RectTransform>();
        [SerializeField] private EditModeView _editMode;
        [SerializeField] private RectTransform _editButton;
        [SerializeField] private GatePromptView _gatePrompt;
        [SerializeField] private CoinFlightView _coinFlight;

        [Header("Touch areas, in metres")]
        [SerializeField, Min(0.1f)] private float _counterRadius = 0.7f;
        [Tooltip("From the counter's pivot, on the floor, to the middle of what the player sees.")]
        [SerializeField] private Vector3 _counterCentre = new Vector3(0f, 0.6f, 0f);
        [SerializeField, Min(0.1f)] private float _signRadius = 0.3f;
        [SerializeField, Min(0.1f)] private float _bubbleRadius = 0.4f;

        private readonly LazyService<ITutorialService> _tutorial = new LazyService<ITutorialService>();
        private readonly LazyService<IBoardService> _boardService = new LazyService<IBoardService>();
        private readonly LazyService<IOrderService> _orders = new LazyService<IOrderService>();
        private readonly LazyService<IStationService> _stations = new LazyService<IStationService>();
        private readonly LazyService<IFloorService> _floor = new LazyService<IFloorService>();

        private readonly TutorialTrigger _merged = new TutorialTrigger();
        private readonly TutorialTrigger _served = new TutorialTrigger();
        private readonly TutorialTrigger _upgraded = new TutorialTrigger();
        private readonly TutorialTrigger _bought = new TutorialTrigger();

        private RectTransformTarget[] _upgradeTargets;
        private RectTransformTarget[] _shopBuyTargets;

        private void Awake()
        {
            _boardService.Value.OnItemsMerged += HandleItemsMerged;
            _orders.Value.OnOrderServed += HandleOrderServed;
            _stations.Value.OnStationUpgraded += HandleStationUpgraded;
            _floor.Value.OnFurnitureBought += HandleFurnitureBought;
        }

        private void Start() => _director.Play(BuildScript(), new TutorialProgressAdapter(_tutorial.Value));

        private void OnDestroy()
        {
            if (_boardService.IsResolved)
            {
                _boardService.Value.OnItemsMerged -= HandleItemsMerged;
            }

            if (_orders.IsResolved)
            {
                _orders.Value.OnOrderServed -= HandleOrderServed;
            }

            if (_stations.IsResolved)
            {
                _stations.Value.OnStationUpgraded -= HandleStationUpgraded;
            }

            if (_floor.IsResolved)
            {
                _floor.Value.OnFurnitureBought -= HandleFurnitureBought;
            }
        }

        private TutorialScript BuildScript()
        {
            _upgradeTargets = Targets(_upgradeButtons);
            _shopBuyTargets = Targets(_shopBuyButtons);
            float cellRadius = _board.CellSize * 0.5f;
            var counter = new WorldTarget(_camera, _sushiCounter, _counterRadius, _counterCentre);
            var counterSign = new WorldTarget(_camera, _sushiCounterSign, _signRadius);
            var pairFrom = new WorldTarget(_camera, FirstOfPair, cellRadius);
            var pairInto = new WorldTarget(_camera, SecondOfPair, cellRadius);
            var bubble = new WorldTarget(_camera, ServableBubble, _bubbleRadius);
            var upgrade = new CustomTarget(AffordableUpgradeButton);
            var decoration = new CustomTarget(AffordableDecorationButton);

            var script = new TutorialScript();
            script.Chapter(CookChapter)
                .Dialogue("Welcome to Sushi Panic! I'm Mochi, the chef of this little restaurant.", _chef)
                .Dialogue("Hungry cats are on their way, so let's cook!", _chef)
                .Point(counter, HasMergePair, "Tap the sushi counter to make sushi. Make two!", _chef);

            script.Chapter(MergeChapter)
                .Drag(pairFrom, pairInto, _merged, "Drag a sushi onto its twin to merge them into a better dish.", _chef);

            script.Chapter(ServeChapter)
                .WaitFor(HasServableOrder, "A customer is coming. Let's wait for their order...")
                .Point(bubble, _served, "Their order is ready! Tap the bubble to serve it.", _chef)
                .Add(new WaitStep(new StepGoal(AreCoinsHome)) { Input = InputPolicy.BlockAll })
                .Dialogue("Purr-fect! Every order pays. Keep cooking, merging and serving.", _chef);

            script.Chapter(UpgradeChapter, startsWhen: CanTeachUpgrading)
                .Reveal(TutorialFeatures.StationPanels)
                .Dialogue("You've earned enough for an upgrade! Upgrades make a counter faster and better.", _chef)
                .Point(counterSign, IsStationPanelOpen, "Tap the + above the sushi counter.", _chef)
                .Point(upgrade, _upgraded, "Buy this upgrade.", _chef)
                .Point(new RectTransformTarget(_stationPanelClose), IsStationPanelClosed, "Done! Close the panel.", _chef);

            script.Chapter(DecorateChapter, startsWhen: CanTeachDecorating)
                .Reveal(TutorialFeatures.Shop)
                .Dialogue("Cats love a cosy restaurant. Let's buy a decoration!", _chef)
                .Point(new RectTransformTarget(_shopButton), IsShopOpen, "Open the shop.", _chef)
                .Point(decoration, _bought, "Buy this one.", _chef)
                .Reveal(TutorialFeatures.Edit)
                .Add(new PointerStep(new RectTransformTarget(_editButton), new StepGoal(IsNotEditing))
                {
                    // The player needs the floor to move the piece, so nothing is held back.
                    Caption = "Drag it where you like, then tap the tick to finish.",
                    Speaker = _chef,
                    Input = InputPolicy.Free,
                })
                .Dialogue("Lovely! The restaurant is all yours now. Have fun!", _chef);
            return script;
        }

        private bool HasMergePair() => _tutorial.Value.TryGetMergePair(out _, out _);

        private bool HasServableOrder() => _tutorial.Value.TryGetServableTable(out _);

        private bool AreCoinsHome() => !_coinFlight.IsFlying;

        private bool IsStationPanelOpen() => _stationPanel.IsOpen;

        private bool IsStationPanelClosed() => !_stationPanel.IsOpen;

        private bool IsShopOpen() => _shopPanel.IsOpen;

        private bool IsNotEditing() => !_editMode.IsEditing;

        // A chapter waits for the player to be free: no panel open, no furniture being moved, no coins in the air.
        private bool IsPlayerFree() =>
            !_stationPanel.IsOpen && !_shopPanel.IsOpen && !_gatePrompt.IsOpen && !_editMode.IsEditing && !_coinFlight.IsFlying;

        private bool CanTeachUpgrading() => IsPlayerFree() && _tutorial.Value.TryGetAffordableUpgrade(SushiCounter, out _);

        private bool CanTeachDecorating() => IsPlayerFree() && _tutorial.Value.TryGetAffordableDecoration(out _);

        private bool FirstOfPair(out Vector3 point) => CellOfPair(isFirst: true, out point);

        private bool SecondOfPair(out Vector3 point) => CellOfPair(isFirst: false, out point);

        private bool CellOfPair(bool isFirst, out Vector3 point)
        {
            point = default;
            if (!_tutorial.Value.TryGetMergePair(out int from, out int into))
            {
                return false;
            }

            point = _board.GetCellCenter(isFirst ? from : into);
            return true;
        }

        private bool ServableBubble(out Vector3 point)
        {
            point = default;
            if (!_tutorial.Value.TryGetServableTable(out int table))
            {
                return false;
            }

            point = _dining.BubblePosition(table);
            return true;
        }

        private bool AffordableUpgradeButton(out Rect rect)
        {
            rect = default;
            return _tutorial.Value.TryGetAffordableUpgrade(SushiCounter, out UpgradeKind kind) &&
                   _upgradeTargets[(int)kind].TryGetScreenRect(out rect);
        }

        private bool AffordableDecorationButton(out Rect rect)
        {
            rect = default;
            return _tutorial.Value.TryGetAffordableDecoration(out int furniture) && _shopBuyTargets[furniture].TryGetScreenRect(out rect);
        }

        private void HandleItemsMerged(int from, int into, Item result) => _merged.Fire();

        private void HandleOrderServed(int table, Order order, int coins) => _served.Fire();

        private void HandleStationUpgraded(int station, UpgradeKind kind, int level) => _upgraded.Fire();

        private void HandleFurnitureBought(int furniture) => _bought.Fire();

        private static RectTransformTarget[] Targets(RectTransform[] rects)
        {
            var targets = new RectTransformTarget[rects.Length];
            for (int i = 0; i < rects.Length; i++)
            {
                targets[i] = new RectTransformTarget(rects[i]);
            }

            return targets;
        }
    }
}
