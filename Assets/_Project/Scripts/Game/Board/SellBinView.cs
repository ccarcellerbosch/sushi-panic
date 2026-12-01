using SushiPanic.Feel;
using SushiPanic.Game.Feedback;
using UnityEngine;

namespace SushiPanic.Game.Board
{
    /// <summary>
    /// The 3D sell bin next to the board (spec §4). A drop counts as a sale when the finger is over the bin, because
    /// the dragged item itself never leaves the board. Sleeps (disables Update) whenever it is at rest.
    /// </summary>
    public sealed class SellBinView : MonoBehaviour
    {
        private const float SquashBulge = 0.5f;

        [SerializeField] private Renderer _body;
        [SerializeField] private FeelConfig _feel;

        private Bounds _dropArea;
        private Vector3 _baseScale;
        private Spring _scale = new Spring(1f);
        private float _scaleTarget = 1f;
        private Spring _squash;

        /// <summary>The middle of the bin's opening, where sold items fly to.</summary>
        public Vector3 Mouth { get; private set; }

        private SellBinFeel Feel => _feel.SellBin;

        private void Awake()
        {
            _baseScale = transform.localScale;
            Bounds body = _body.bounds;
            Mouth = new Vector3(body.center.x, body.max.y, body.center.z);
            body.Expand(Feel.DropMarginMetres * 2f);
            _dropArea = body;
            enabled = false;
        }

        /// <summary>True when the ray under the finger passes through the bin or its margin.</summary>
        public bool Contains(Ray ray) => _dropArea.IntersectRay(ray);

        public void SetHovered(bool hovered)
        {
            _scaleTarget = hovered ? Feel.HoverScale : 1f;
            enabled = true;
        }

        public void Swallow()
        {
            _squash.Impulse(Feel.SwallowImpulse);
            enabled = true;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _scale.Step(_scaleTarget, Feel.Scale, deltaTime);
            _squash.Step(0f, Feel.Scale, deltaTime);

            transform.localScale = Vector3.Scale(_baseScale, SquashStretch.Scale(_scale.Value, _squash.Value, SquashBulge));

            if (_scale.IsSettled(_scaleTarget) && _squash.IsSettled(0f))
            {
                _squash = default;
                transform.localScale = _baseScale * _scaleTarget;
                enabled = false;
            }
        }
    }
}
