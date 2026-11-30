using UnityEngine;

namespace SushiPanic.Game
{
    /// <summary>
    /// Composition root: the one place where services are built and wired together by hand.
    /// It grows milestone by milestone; for now it only applies mobile runtime defaults.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField, Min(30)] private int _targetFrameRate = 60;

        private void Awake()
        {
            // Android ignores vSyncCount, but the editor does not: keep both in sync so profiling matches the device.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = _targetFrameRate;
        }
    }
}
