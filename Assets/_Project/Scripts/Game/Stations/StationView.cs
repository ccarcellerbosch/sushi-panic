using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Stations;
using SushiPanic.Feel;
using SushiPanic.Game.Feedback;
using SushiPanic.Game.Interaction;
using SushiPanic.Game.UI;
using TMPro;
using UnityEngine;

namespace SushiPanic.Game.Stations
{
    /// <summary>
    /// A station in the diorama (spec §5). A tap asks <see cref="IStationService"/> for an item; the station squashes
    /// when one comes out, shakes when the tap is refused, and bounces when it is upgraded or unlocked. A locked
    /// station opens its panel instead, where it can be unlocked. Its pivot sits at the base, so the squash stays
    /// grounded. Sleeps (disables Update) whenever it is at rest.
    /// </summary>
    public sealed class StationView : MonoBehaviour, ITappable
    {
        [Tooltip("Index of the station in the rules (Rules Settings > Stations).")]
        [SerializeField, Min(0)] private int _station;
        [Tooltip("The number of charges, or the unlock price of a locked station.")]
        [SerializeField] private TMP_Text _charges;
        [Tooltip("Charges against capacity, as in the mockup's station bubble; hidden while the station is locked.")]
        [SerializeField] private GameObject _chargeBar;
        [SerializeField] private Transform _chargeFill;
        [SerializeField] private StationPanelView _panel;
        [SerializeField] private FeelConfig _feel;
        [Tooltip("Refusals shake along its horizontal.")]
        [SerializeField] private Camera _camera;
        [SerializeField] private VfxPlayer _vfx;

        [Header("While charging")]
        [Tooltip("Fills once per charge: how close the next dish is.")]
        [SerializeField] private Renderer _progressRing;
        [Tooltip("Works while the station charges.")]
        [SerializeField] private Transform _chef;

        private readonly LazyService<IStationService> _stations = new LazyService<IStationService>();

        private Vector3 _restPosition;
        private Vector3 _baseScale;
        private Vector3 _shakeAxis;
        private Spring _squash;
        private Shake _shake;
        private BarFill _chargeBarFill;
        private MaterialPropertyBlock _ringBlock;
        private Vector3 _chefRestPosition;
        private Quaternion _chefRestRotation;
        private bool _isCharging;
        private float _workTime;

        // Where puffs and flashes appear: about the counter's top.
        private const float EffectHeightMetres = 0.9f;

        private static readonly int FillId = Shader.PropertyToID("_Fill");

        private StationFeel Feel => _feel.Station;

        private void Awake()
        {
            _restPosition = transform.localPosition;
            _baseScale = transform.localScale;
            _shakeAxis = Vector3.ProjectOnPlane(_camera.transform.right, Vector3.up).normalized;
            _chargeBarFill = new BarFill(_chargeFill);
            _ringBlock = new MaterialPropertyBlock();
            _chefRestPosition = _chef.localPosition;
            _chefRestRotation = _chef.localRotation;

            IStationService stations = _stations.Value;
            stations.OnChargesChanged += HandleChargesChanged;
            stations.OnStationUnlocked += HandleStationUnlocked;
            stations.OnStationUpgraded += HandleStationUpgraded;
            stations.OnTapRejected += HandleTapRejected;
            DrawCharges();
            enabled = false;
        }

        private void OnDestroy()
        {
            if (!_stations.IsResolved)
            {
                return;
            }

            IStationService stations = _stations.Value;
            stations.OnChargesChanged -= HandleChargesChanged;
            stations.OnStationUnlocked -= HandleStationUnlocked;
            stations.OnStationUpgraded -= HandleStationUpgraded;
            stations.OnTapRejected -= HandleTapRejected;
        }

        public void OnTapped()
        {
            if (!_stations.Value.IsUnlocked(_station))
            {
                _panel.Open(_station);
                return;
            }

            if (_stations.Value.Tap(_station) == TapOutcome.Spawned)
            {
                Bounce();
                _vfx.Play(VfxCue.Puff, transform.position + Vector3.up * EffectHeightMetres);
            }
        }

        // Spec §12, "Upgrade": rings rise round the station as it bounces.
        private void Celebrate()
        {
            Bounce();
            _vfx.Play(VfxCue.LevelUp, transform.position);
        }

        private void Bounce()
        {
            _squash.Impulse(Feel.SquashImpulse);
            enabled = true;
        }

        private void HandleTapRejected(int station, TapOutcome reason)
        {
            if (station == _station)
            {
                _shake = Feel.No.Start();
                enabled = true;
                _vfx.Play(VfxCue.Refusal, transform.position + Vector3.up * EffectHeightMetres);
            }
        }

        private void HandleChargesChanged(int station, int charges)
        {
            if (station == _station)
            {
                DrawCharges();
            }
        }

        private void HandleStationUnlocked(int station)
        {
            if (station == _station)
            {
                DrawCharges();
                Celebrate();
            }
        }

        // Spec §12, "Upgrade": the station bounces. The glow and rings come with the full feedback matrix.
        private void HandleStationUpgraded(int station, UpgradeKind kind, int level)
        {
            if (station == _station)
            {
                DrawCharges();
                Celebrate();
            }
        }

        private void DrawCharges()
        {
            IStationService stations = _stations.Value;
            bool isUnlocked = stations.IsUnlocked(_station);
            _chargeBar.SetActive(isUnlocked);
            SetCharging(isUnlocked && stations.Charges(_station) < stations.Capacity(_station));
            if (isUnlocked)
            {
                int charges = stations.Charges(_station);
                _chargeBarFill.Show((float)charges / stations.Capacity(_station));
                _charges.SetText("{0}", charges);
            }
            else
            {
                _charges.SetText("Unlock {0}", stations.Definition(_station).UnlockCost);
            }
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _squash.Step(0f, Feel.Squash, deltaTime);
            float offset = _shake.Step(deltaTime);

            transform.localScale = Vector3.Scale(_baseScale, SquashStretch.Scale(1f, _squash.Value, Feel.SquashBulge));
            transform.localPosition = _restPosition + _shakeAxis * offset;

            if (_isCharging)
            {
                ShowCharging(deltaTime);
            }

            if (_squash.IsSettled(0f) && !_shake.IsRunning)
            {
                _squash = default;
                transform.localScale = _baseScale;
                transform.localPosition = _restPosition;

                // A charging station stays awake for its ring and its chef.
                enabled = _isCharging;
            }
        }

        // The ring shows the next charge coming; the chef chops away until the counter is full.
        private void ShowCharging(float deltaTime)
        {
            _ringBlock.SetFloat(FillId, _stations.Value.RechargeProgress(_station));
            _progressRing.SetPropertyBlock(_ringBlock);

            _workTime += deltaTime;
            float beat = Mathf.Sin(_workTime * Feel.ChefWorkHz * 2f * Mathf.PI);
            _chef.localPosition = _chefRestPosition + Vector3.up * (Mathf.Abs(beat) * Feel.ChefBobMetres);
            _chef.localRotation = _chefRestRotation * Quaternion.Euler(beat * Feel.ChefNodDegrees, 0f, 0f);
        }

        private void SetCharging(bool isCharging)
        {
            if (isCharging == _isCharging)
            {
                return;
            }

            _isCharging = isCharging;
            _progressRing.gameObject.SetActive(isCharging);
            if (isCharging)
            {
                enabled = true;
            }
            else
            {
                _chef.localPosition = _chefRestPosition;
                _chef.localRotation = _chefRestRotation;
            }
        }
    }
}
