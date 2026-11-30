using System;
using UnityEngine;

namespace SushiPanic.Game.Interaction
{
    /// <summary>
    /// Turns raw pointer events into one gesture at a time: tap, item drag, camera pan or pinch.
    /// Plain C# with no engine callbacks, so every routing rule is covered by EditMode tests.
    /// </summary>
    /// <remarks>
    /// Routing rules (spec §10):
    /// <list type="bullet">
    /// <item>A touch that starts on a draggable item can only drag that item; extra fingers are ignored.</item>
    /// <item>A touch that starts anywhere else becomes a pan once it moves past the drag threshold.</item>
    /// <item>A second finger turns a pending press or a pan into a pinch.</item>
    /// <item>When a gesture ends with fingers still down, those fingers are ignored until all are lifted.</item>
    /// </list>
    /// </remarks>
    public sealed class GestureRecognizer
    {
        private const int MaxPointers = 10;
        private const float MinPinchDistance = 1f;

        private enum State
        {
            Idle,
            Pressed,
            Dragging,
            Panning,
            Pinching,
            WaitingForRelease,
        }

        private readonly IGestureListener _listener;
        private readonly float _dragThresholdSqr;
        private readonly double _tapMaxDuration;
        private readonly int[] _downPointers = new int[MaxPointers];
        private int _downCount;

        private State _state;
        private int _primaryId;
        private int _secondaryId;
        private PointerTargetKind _primaryKind;
        private Vector2 _primaryStart;
        private Vector2 _primaryPosition;
        private Vector2 _secondaryPosition;
        private double _primaryStartTime;
        private double _lastMoveTime;

        public GestureRecognizer(IGestureListener listener, float dragThresholdPixels, double tapMaxDuration)
        {
            _listener = listener ?? throw new ArgumentNullException(nameof(listener));
            _dragThresholdSqr = dragThresholdPixels * dragThresholdPixels;
            _tapMaxDuration = tapMaxDuration;
        }

        public bool IsIdle => _state == State.Idle;

        public void Press(int pointerId, Vector2 position, double time, PointerTargetKind kind)
        {
            if (!TryAddPointer(pointerId))
            {
                return;
            }

            switch (_state)
            {
                case State.Idle:
                    _state = State.Pressed;
                    _primaryId = pointerId;
                    _primaryKind = kind;
                    _primaryStart = position;
                    _primaryPosition = position;
                    _primaryStartTime = time;
                    _lastMoveTime = time;
                    _listener.OnPress(pointerId, position, kind);
                    break;

                case State.Pressed when _primaryKind != PointerTargetKind.Draggable:
                    _listener.OnPressCancelled(_primaryId);
                    BeginPinch(pointerId, position);
                    break;

                case State.Panning:
                    _listener.OnPanEnd();
                    BeginPinch(pointerId, position);
                    break;

                // A held or dragged item keeps priority, and a pinch uses only two fingers:
                // any other finger is ignored until it is lifted.
            }
        }

        public void Move(int pointerId, Vector2 position, double time)
        {
            if (!IsDown(pointerId))
            {
                return;
            }

            switch (_state)
            {
                case State.Pressed when pointerId == _primaryId:
                    _primaryPosition = position;
                    if ((position - _primaryStart).sqrMagnitude < _dragThresholdSqr)
                    {
                        return;
                    }

                    if (_primaryKind == PointerTargetKind.Draggable)
                    {
                        _state = State.Dragging;
                        _listener.OnDragBegin(pointerId, _primaryStart);
                        _listener.OnDrag(pointerId, position);
                    }
                    else
                    {
                        _listener.OnPressCancelled(pointerId);
                        _state = State.Panning;
                        _listener.OnPanBegin(_primaryStart);
                        _listener.OnPan(_primaryStart, position, (float)(time - _lastMoveTime));
                    }

                    _lastMoveTime = time;
                    break;

                case State.Dragging when pointerId == _primaryId:
                    _primaryPosition = position;
                    _listener.OnDrag(pointerId, position);
                    break;

                case State.Panning when pointerId == _primaryId:
                    Vector2 previous = _primaryPosition;
                    _primaryPosition = position;
                    _listener.OnPan(previous, position, (float)(time - _lastMoveTime));
                    _lastMoveTime = time;
                    break;

                case State.Pinching when pointerId == _primaryId || pointerId == _secondaryId:
                    Vector2 previousCenter = PinchCenter;
                    float previousDistance = PinchDistance;
                    if (pointerId == _primaryId)
                    {
                        _primaryPosition = position;
                    }
                    else
                    {
                        _secondaryPosition = position;
                    }

                    float scale = previousDistance > MinPinchDistance ? PinchDistance / previousDistance : 1f;
                    _listener.OnPinch(previousCenter, PinchCenter, scale);
                    break;
            }
        }

        public void Release(int pointerId, Vector2 position, double time) => EndPointer(pointerId, position, time, cancelled: false);

        /// <summary>The system took the pointer away (app paused, call incoming...). Nothing is committed.</summary>
        public void Cancel(int pointerId) => EndPointer(pointerId, _primaryPosition, 0d, cancelled: true);

        /// <summary>Ends whatever is in progress and forgets every pointer.</summary>
        public void CancelAll()
        {
            switch (_state)
            {
                case State.Pressed:
                    _listener.OnPressCancelled(_primaryId);
                    break;
                case State.Dragging:
                    _listener.OnDragEnd(_primaryId, _primaryPosition, cancelled: true);
                    break;
                case State.Panning:
                    _listener.OnPanEnd();
                    break;
                case State.Pinching:
                    _listener.OnPinchEnd();
                    break;
            }

            _downCount = 0;
            _state = State.Idle;
        }

        private void EndPointer(int pointerId, Vector2 position, double time, bool cancelled)
        {
            if (!TryRemovePointer(pointerId))
            {
                return;
            }

            bool isPinchPointer = pointerId == _primaryId || pointerId == _secondaryId;

            switch (_state)
            {
                case State.Pressed when pointerId == _primaryId:
                    bool isQuick = time - _primaryStartTime <= _tapMaxDuration;
                    bool isStill = (position - _primaryStart).sqrMagnitude < _dragThresholdSqr;
                    if (!cancelled && isQuick && isStill)
                    {
                        _listener.OnTap(pointerId, position);
                    }
                    else
                    {
                        _listener.OnPressCancelled(pointerId);
                    }

                    FinishGesture();
                    break;

                case State.Dragging when pointerId == _primaryId:
                    _listener.OnDragEnd(pointerId, cancelled ? _primaryPosition : position, cancelled);
                    FinishGesture();
                    break;

                case State.Panning when pointerId == _primaryId:
                    _listener.OnPanEnd();
                    FinishGesture();
                    break;

                case State.Pinching when isPinchPointer:
                    _listener.OnPinchEnd();
                    FinishGesture();
                    break;

                case State.WaitingForRelease when _downCount == 0:
                    _state = State.Idle;
                    break;
            }
        }

        private void BeginPinch(int secondaryId, Vector2 position)
        {
            _secondaryId = secondaryId;
            _secondaryPosition = position;
            _state = State.Pinching;
            _listener.OnPinchBegin(PinchCenter);
        }

        private void FinishGesture() => _state = _downCount == 0 ? State.Idle : State.WaitingForRelease;

        private Vector2 PinchCenter => (_primaryPosition + _secondaryPosition) * 0.5f;

        private float PinchDistance => Vector2.Distance(_primaryPosition, _secondaryPosition);

        private bool IsDown(int pointerId)
        {
            for (int i = 0; i < _downCount; i++)
            {
                if (_downPointers[i] == pointerId)
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryAddPointer(int pointerId)
        {
            if (_downCount >= MaxPointers || IsDown(pointerId))
            {
                return false;
            }

            _downPointers[_downCount++] = pointerId;
            return true;
        }

        private bool TryRemovePointer(int pointerId)
        {
            for (int i = 0; i < _downCount; i++)
            {
                if (_downPointers[i] == pointerId)
                {
                    _downPointers[i] = _downPointers[--_downCount];
                    return true;
                }
            }

            return false;
        }
    }
}
