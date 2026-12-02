using System;
using System.Collections.Generic;
using SushiPanic.Domain.Board;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Core;
using SushiPanic.Domain.Economy;
using SushiPanic.Domain.Floor;
using SushiPanic.Domain.Gates;
using SushiPanic.Domain.Orders;
using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;
using SushiPanic.Domain.Tutorial;
using SushiPanic.Game.Board;
using SushiPanic.Game.CameraControl;
using SushiPanic.Game.Debugging;
using SushiPanic.Game.Dishes;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.Furniture;
using SushiPanic.Game.Interaction;
using SushiPanic.Game.Platform;
using SushiPanic.Game.Rules;
using SushiPanic.Game.Save;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

namespace SushiPanic.Game
{
    /// <summary>
    /// Entry point of the Main scene. It checks the data, registers the game services, loads the save, then wires
    /// camera and input. It runs before every other script, so views find their services ready, and the saved game
    /// already in them, when they wake up.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const string RebuildHint = "Rebuild the scene: Sushi Panic/Scene/Rebuild Main Scene.";

        [SerializeField, Min(30)] private int _targetFrameRate = 60;

        [Header("Scene")]
        [SerializeField] private Camera _camera;
        [SerializeField] private CameraRig _cameraRig;
        [SerializeField] private PointerInput _pointerInput;
        [SerializeField] private EventSystem _eventSystem;
        [SerializeField] private BoardGrid _board;

        [Header("Config")]
        [SerializeField] private RulesSettings _rules;
        [SerializeField] private DishCatalogue _dishes;
        [SerializeField] private FurnitureCatalogue _furniture;
        [SerializeField] private GestureSettings _gestureSettings;

        [SerializeField] private AutosaveDriver _autosave;
        [SerializeField] private FeedbackDirector _feedback;

        [Header("Development")]
        [SerializeField] private DebugHud _debugHud;

        private void Awake()
        {
            RequireReferences();

            // Android ignores vSyncCount, but the editor does not: keep both in sync so profiling matches the device.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = _targetFrameRate;

            RegisterServices();
            var saves = new SaveStore(Application.persistentDataPath);
            LoadSave(saves);
            _autosave.Initialize(saves);

            _cameraRig.Initialize(_camera, _board.Center);

            var picker = new PhysicsWorldPicker(_camera, GameLayers.InteractableMask);
            float dragThresholdPixels = ScreenDensity.MillimetresToPixels(_gestureSettings.DragThresholdMillimetres, ScreenDensity.Dpi);
            var gestures = new GestureDispatcher(picker, _cameraRig, dragThresholdPixels, _gestureSettings.TapMaxDurationSeconds);
            _pointerInput.Initialize(gestures, _eventSystem, _gestureSettings.MouseWheelZoomStep);

            if (Debug.isDebugBuild)
            {
                _debugHud.Initialize(_camera, _cameraRig, _board, _autosave, _feedback);
            }
            else
            {
                Destroy(_debugHud.gameObject);
            }
        }

        private void OnDestroy()
        {
            ServiceLocator.Clear();
        }

        // With domain reload off, the registry would otherwise keep the services of the previous play session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearServicesOnLoad()
        {
            ServiceLocator.Clear();
        }

        // A save that can't be read never blocks the game: it is set aside for a bug report and a new game starts.
        private void LoadSave(SaveStore saves)
        {
            try
            {
                if (saves.TryLoad(out SaveData save))
                {
                    ServiceLocator.GetService<ISaveService>().Restore(save);
                }
            }
            catch (SaveDataException exception)
            {
                Debug.LogWarning("[GameBootstrap] Starting a new game; the save couldn't be loaded.");
                Debug.LogException(exception);
                saves.SetAside();

                // The services may be half loaded, so they are replaced by new ones.
                ServiceLocator.Clear();
                RegisterServices();
            }
        }

        private void RegisterServices()
        {
            GameCatalogue catalogue = _rules.ToCatalogue();
            ThrowIfInvalid(nameof(RulesSettings), catalogue.Validate());
            ThrowIfInvalid(nameof(DishCatalogue), _dishes.Validate(catalogue));
            ThrowIfInvalid(nameof(FurnitureCatalogue), _furniture.Validate(catalogue));
            if (_board.Columns != catalogue.BoardColumns || _board.Rows != catalogue.BoardRows)
            {
                throw new InvalidOperationException(
                    $"The scene's board is {_board.Columns}x{_board.Rows}, the rules want {catalogue.BoardColumns}x{catalogue.BoardRows}. {RebuildHint}");
            }

            var clock = new SystemClock();
            var random = new Pcg32Random(unchecked((ulong)clock.UtcNow.Ticks));

            ServiceLocator.Register<IWalletService>(new WalletService());
            ServiceLocator.Register<IGateService>(new GateService(catalogue.Chains));
            ServiceLocator.Register<IBoardService>(
                new BoardService(catalogue, new MergeBoard(catalogue.BoardColumns, catalogue.BoardRows), clock));
            ServiceLocator.Register<IStationService>(new StationService(catalogue, clock, random));
            ServiceLocator.Register<IFloorService>(new FloorService(catalogue.Floor, catalogue.Furniture));
            ServiceLocator.Register<IOrderService>(new OrderService(catalogue, clock, random));
            ServiceLocator.Register<ITutorialService>(new TutorialService());
            ServiceLocator.Register<ISaveService>(new SaveService(clock));
            ServiceLocator.InitializeAll();
        }

        private void RequireReferences()
        {
            Require(_rules, nameof(_rules));
            Require(_dishes, nameof(_dishes));
            Require(_furniture, nameof(_furniture));
            Require(_camera, nameof(_camera));
            Require(_cameraRig, nameof(_cameraRig));
            Require(_pointerInput, nameof(_pointerInput));
            Require(_eventSystem, nameof(_eventSystem));
            Require(_board, nameof(_board));
            Require(_gestureSettings, nameof(_gestureSettings));
            Require(_autosave, nameof(_autosave));
            Require(_feedback, nameof(_feedback));
            Require(_debugHud, nameof(_debugHud));
        }

        private static void Require(Object reference, string field)
        {
            if (reference == null)
            {
                throw new InvalidOperationException($"{nameof(GameBootstrap)}.{field} is not assigned. {RebuildHint}");
            }
        }

        private static void ThrowIfInvalid(string asset, IReadOnlyList<string> problems)
        {
            if (problems.Count > 0)
            {
                throw new InvalidOperationException($"{asset} is invalid:\n- " + string.Join("\n- ", problems));
            }
        }
    }
}
