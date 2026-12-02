using SushiPanic.Feel;
using SushiPanic.Game.Feedback;
using UnityEngine;

namespace SushiPanic.Game.Board
{
    /// <summary>
    /// The motion of one merge item: resting, following the finger, settling with a spring, flying in an arc, plus
    /// scale, squash, tilt and shake on top. Plain C#, so it is tested without a scene; <see cref="ItemView"/> applies
    /// the result to its transform. Allocates nothing after construction.
    /// </summary>
    public sealed class ItemMotion
    {
        private const float SettledTiltDegrees = 0.05f;

        private readonly ItemFeel _feel;
        private readonly Vector3 _shakeAxis;

        private Mode _mode;
        private Vector3 _position;
        private Vector3 _target;
        private Vector3 _velocity;
        private Spring _x;
        private Spring _y;
        private Spring _z;

        private Vector3 _arcFrom;
        private ArcTuning _arc;
        private Tween _arcTimer;
        private ArcEnding _arcEnding;

        private const float MinShrink = 0.01f;


        private Spring _scale = new Spring(1f);
        private float _scaleTarget = 1f;
        private SpringTuning _scaleTuning;
        private Spring _squash;
        private Shake _shake;
        private float _shakeOffset;
        private float _tiltX;
        private float _tiltZ;

        /// <param name="shakeAxis">Direction of the "no" shake: the camera's right, so it reads as horizontal.</param>
        public ItemMotion(ItemFeel feel, Vector3 shakeAxis)
        {
            _feel = feel;
            _shakeAxis = shakeAxis;
            _scaleTuning = feel.Scale;
        }

        private enum Mode
        {
            Resting,
            Following,
            Settling,
            Arcing,
        }

        public Vector3 Position => _position + _shakeAxis * _shakeOffset;

        public Quaternion Rotation => Quaternion.Euler(_tiltX, 0f, _tiltZ);

        public Vector3 Scale => SquashStretch.Scale(_scale.Value * ArcShrink, _squash.Value, _feel.SquashBulge);

        public bool IsArcing => _mode == Mode.Arcing;

        /// <summary>At rest with every effect finished: the view can stop updating.</summary>
        public bool IsSettled =>
            _mode == Mode.Resting &&
            _scale.IsSettled(_scaleTarget) &&
            _squash.IsSettled(0f) &&
            !_shake.IsRunning &&
            Mathf.Abs(_tiltX) < SettledTiltDegrees &&
            Mathf.Abs(_tiltZ) < SettledTiltDegrees;

        // Never quite zero: a zero scale makes the object's inverse matrix infinite, its normals NaN, and bloom
        // spreads a NaN pixel into a black square for a few frames.
        private float ArcShrink => _mode == Mode.Arcing && _arcEnding == ArcEnding.Shrink
            ? Mathf.Max(MinShrink, 1f - _arcTimer.Eased(_arc.Ease))
            : 1f;

        /// <summary>Jumps to a position at rest, at full size, with every effect stopped.</summary>
        public void Snap(Vector3 position)
        {
            _mode = Mode.Resting;
            _position = position;
            _target = position;
            _velocity = Vector3.zero;
            _scale = new Spring(1f);
            _scaleTarget = 1f;
            _scaleTuning = _feel.Scale;
            _squash = default;
            _shake = default;
            _shakeOffset = 0f;
            _tiltX = 0f;
            _tiltZ = 0f;
        }

        /// <summary>Springs to a position, keeping the current speed: moves between cells and elastic returns.</summary>
        public void SettleAt(Vector3 target)
        {
            if (_mode != Mode.Settling)
            {
                _x = new Spring(_position.x) { Velocity = _velocity.x };
                _y = new Spring(_position.y) { Velocity = _velocity.y };
                _z = new Spring(_position.z) { Velocity = _velocity.z };
            }

            _mode = Mode.Settling;
            _target = target;
        }

        /// <summary>Glides toward a target that moves every frame, such as the point under the finger.</summary>
        public void Follow(Vector3 target)
        {
            _mode = Mode.Following;
            _target = target;
        }

        /// <summary>Flies from the current position to <paramref name="to"/>, then lands or vanishes.</summary>
        public void ArcTo(Vector3 to, ArcTuning arc, ArcEnding ending)
        {
            _mode = Mode.Arcing;
            _arcFrom = _position;
            _target = to;
            _arc = arc;
            _arcTimer = Tween.Start(arc.DurationSeconds);
            _arcEnding = ending;
        }

        public void ScaleTo(float scale)
        {
            _scaleTarget = scale;
            _scaleTuning = _feel.Scale;
        }

        /// <summary>Grows from a smaller size with an overshoot: the new item after a merge.</summary>
        public void PopFrom(float startScale)
        {
            _scale = new Spring(startScale);
            _scaleTarget = 1f;
            _scaleTuning = _feel.MergePop;
        }

        /// <summary>A quick scale punch that springs back: hints and wobbles.</summary>
        public void Punch(float impulse) => _scale.Impulse(impulse);

        public void Squash(float impulse) => _squash.Impulse(impulse);

        public void ShakeNo() => _shake = _feel.No.Start();

        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            Vector3 previous = _position;
            switch (_mode)
            {
                case Mode.Following:
                    _position = Damp.Toward(_position, _target, _feel.FollowSharpness, deltaTime);
                    break;

                case Mode.Settling:
                    StepSettling(deltaTime);
                    break;

                case Mode.Arcing:
                    StepArc(deltaTime);
                    break;
            }

            _velocity = (_position - previous) / deltaTime;
            StepTilt(deltaTime);
            _scale.Step(_scaleTarget, _scaleTuning, deltaTime);
            _squash.Step(0f, _feel.Squash, deltaTime);
            _shakeOffset = _shake.Step(deltaTime);
        }

        private void StepSettling(float deltaTime)
        {
            SpringTuning tuning = _feel.Settle;
            _x.Step(_target.x, tuning, deltaTime);
            _y.Step(_target.y, tuning, deltaTime);
            _z.Step(_target.z, tuning, deltaTime);
            _position = new Vector3(_x.Value, _y.Value, _z.Value);

            if (_x.IsSettled(_target.x) && _y.IsSettled(_target.y) && _z.IsSettled(_target.z))
            {
                _position = _target;
                _mode = Mode.Resting;
            }
        }

        private void StepArc(float deltaTime)
        {
            float progress = _arcTimer.Step(deltaTime);
            _position = Arc.Evaluate(_arcFrom, _target, _arc.HeightMetres, Ease.Evaluate(_arc.Ease, progress));
            if (_arcTimer.IsRunning)
            {
                return;
            }

            _position = _target;
            _mode = Mode.Resting;
            if (_arcEnding == ArcEnding.Land)
            {
                _squash.Impulse(_feel.LandSquashImpulse);
            }
        }

        // Leans into horizontal movement, like a plate carried by a hurried waiter, and straightens up at rest.
        private void StepTilt(float deltaTime)
        {
            float maxTilt = _feel.MaxTiltDegrees;
            float perSpeed = _feel.TiltDegreesPerMetrePerSecond;
            float targetX = Mathf.Clamp(_velocity.z * perSpeed, -maxTilt, maxTilt);
            float targetZ = Mathf.Clamp(-_velocity.x * perSpeed, -maxTilt, maxTilt);
            _tiltX = Damp.Toward(_tiltX, targetX, _feel.TiltSharpness, deltaTime);
            _tiltZ = Damp.Toward(_tiltZ, targetZ, _feel.TiltSharpness, deltaTime);
        }
    }
}
