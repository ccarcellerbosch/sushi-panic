using System;
using SushiPanic.Game.Board;
using SushiPanic.Game.CameraControl;
using SushiPanic.Game.Debugging;
using SushiPanic.Game.Greybox;
using SushiPanic.Game.Interaction;
using UnityEngine;

namespace SushiPanic.Game
{
    /// <summary>
    /// Composition root: the only object that holds scene references. It builds and wires everything by hand
    /// (method injection through Initialize), so dependencies are explicit and there is no global lookup.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField, Min(30)] private int _targetFrameRate = 60;

        [Header("Scene")]
        [SerializeField] private Camera _camera;
        [SerializeField] private CameraRig _cameraRig;
        [SerializeField] private InputRouter _inputRouter;
        [SerializeField] private BoardGrid _board;

        [Header("Greybox test harness (M2)")]
        [SerializeField] private DragTestToken[] _testTokens = Array.Empty<DragTestToken>();

        [Header("Development")]
        [SerializeField] private DebugHud _debugHud;

        private void Awake()
        {
            // Android ignores vSyncCount, but the editor does not: keep both in sync so profiling matches the device.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = _targetFrameRate;

            _cameraRig.Initialize(_camera, _board.Center);
            _inputRouter.Initialize(_camera, _cameraRig);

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
    }
}
