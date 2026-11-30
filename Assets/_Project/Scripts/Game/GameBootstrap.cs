using System;
using SushiPanic.Game.Board;
using SushiPanic.Game.CameraControl;
using SushiPanic.Game.Debugging;
using SushiPanic.Game.Greybox;
using SushiPanic.Game.Interaction;
using SushiPanic.Game.Platform;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

namespace SushiPanic.Game
{
    /// <summary>
    /// Composition root: the only object that holds scene references. It builds the object graph by hand
    /// (constructor injection for plain C#, Initialize for MonoBehaviours), so every dependency is explicit.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField, Min(30)] private int _targetFrameRate = 60;

        [Header("Scene")]
        [SerializeField] private Camera _camera;
        [SerializeField] private CameraRig _cameraRig;
        [SerializeField] private PointerInput _pointerInput;
        [SerializeField] private EventSystem _eventSystem;
        [SerializeField] private BoardGrid _board;

        [Header("Config")]
        [SerializeField] private GestureSettings _gestureSettings;

        [Header("Greybox test harness (M2)")]
        [SerializeField] private DragTestToken[] _testTokens = Array.Empty<DragTestToken>();

        [Header("Development")]
        [SerializeField] private DebugHud _debugHud;

        private void Awake()
        {
            RequireReferences();

            // Android ignores vSyncCount, but the editor does not: keep both in sync so profiling matches the device.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = _targetFrameRate;

            _cameraRig.Initialize(_camera, _board.Center);

            var picker = new PhysicsWorldPicker(_camera, GameLayers.InteractableMask);
            float dragThresholdPixels = ScreenDensity.MillimetresToPixels(_gestureSettings.DragThresholdMillimetres, ScreenDensity.Dpi);
            var gestures = new GestureDispatcher(picker, _cameraRig, dragThresholdPixels, _gestureSettings.TapMaxDurationSeconds);
            _pointerInput.Initialize(gestures, _eventSystem, _gestureSettings.MouseWheelZoomStep);

            foreach (DragTestToken token in _testTokens)
            {
                token.Initialize(_board);
            }

            if (Debug.isDebugBuild)
            {
                _debugHud.Initialize(_camera, _cameraRig, _board);
            }
            else
            {
                Destroy(_debugHud.gameObject);
            }
        }

        private void RequireReferences()
        {
            Require(_camera, nameof(_camera));
            Require(_cameraRig, nameof(_cameraRig));
            Require(_pointerInput, nameof(_pointerInput));
            Require(_eventSystem, nameof(_eventSystem));
            Require(_board, nameof(_board));
            Require(_gestureSettings, nameof(_gestureSettings));
            Require(_debugHud, nameof(_debugHud));
        }

        private static void Require(Object reference, string field)
        {
            if (reference == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(GameBootstrap)}.{field} is not assigned. Rebuild the scene: Sushi Panic/Scene/Rebuild Main Scene.");
            }
        }
    }
}
