using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TutorialKit
{
    /// <summary>
    /// An invisible graphic over the whole screen that takes the touches the tutorial holds back. Inside the hole over
    /// a step's target it lets them fall through to whatever lies below: UI, or the world for any input that ignores
    /// touches on UI. A tap on it is what moves a dialogue on.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TutorialBlocker : Graphic, ICanvasRaycastFilter, IPointerClickHandler
    {
        private bool _isBlocking;
        private bool _hasHole;
        private Rect _hole;

        public event Action OnTapped;

        /// <param name="hole">In screen pixels; touches inside it go through.</param>
        public void Configure(bool isBlocking, bool hasHole, Rect hole)
        {
            _isBlocking = isBlocking;
            _hasHole = hasHole;
            _hole = hole;
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera) =>
            _isBlocking && !(_hasHole && _hole.Contains(screenPoint));

        public void OnPointerClick(PointerEventData eventData) => OnTapped?.Invoke();

        // Draws nothing: it only catches touches.
        protected override void OnPopulateMesh(VertexHelper vertices) => vertices.Clear();
    }
}
