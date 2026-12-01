using System;
using System.Collections.Generic;
using SushiPanic.Feel;
using SushiPanic.Game.Feedback;
using UnityEngine;

namespace SushiPanic.Game.Dining
{
    /// <summary>
    /// Procedural animation of one customer cat (spec §11), with no rig: a hopping walk along waypoints, idle
    /// breathing, eating and a happy bounce. Plain C#, so it is tested without a scene; <see cref="CustomerView"/>
    /// applies the result. Allocates nothing after construction.
    /// </summary>
    public sealed class CatMotion
    {
        private const float ArrivedDistance = 1e-3f;
        private const float SquashBulge = 0.5f;

        private readonly CatFeel _feel;
        private readonly Vector3[] _waypoints;

        private Mode _mode;
        private int _waypointCount;
        private int _nextWaypoint;
        private Vector3 _position;
        private float _yaw;
        private float _targetYaw;
        private float _finalYaw;
        private float _walked;
        private float _startDelay;
        private float _time;
        private Tween _action;

        /// <param name="maxWaypoints">The longest path the cat may walk, in points.</param>
        public CatMotion(CatFeel feel, int maxWaypoints)
        {
            _feel = feel ?? throw new ArgumentNullException(nameof(feel));
            _waypoints = new Vector3[maxWaypoints];
        }

        private enum Mode
        {
            Idle,
            Walking,
            Eating,
            Cheering,
        }

        public bool IsWalking => _mode == Mode.Walking;

        /// <summary>Busy eating or cheering; the cat is idle again once both are over.</summary>
        public bool IsActing => _mode == Mode.Eating || _mode == Mode.Cheering;

        public Vector3 Position => _position + Vector3.up * Lift;

        public Quaternion Rotation => Quaternion.Euler(0f, _yaw, 0f);

        public Vector3 Scale => SquashStretch.Scale(1f, Squash, SquashBulge);

        private float Lift
        {
            get
            {
                switch (_mode)
                {
                    case Mode.Walking:
                        return _feel.HopHeightMetres * HopArc;
                    case Mode.Cheering:
                        return _feel.CheerHeightMetres * Mathf.Abs(Mathf.Sin(Mathf.PI * _feel.CheerHops * _action.Progress));
                    default:
                        return 0f;
                }
            }
        }

        // Positive squashes, negative stretches.
        private float Squash
        {
            get
            {
                switch (_mode)
                {
                    case Mode.Walking:
                        return _feel.HopSquash * (1f - 2f * HopArc);
                    case Mode.Eating:
                        return _feel.EatBob * Mathf.Abs(Mathf.Sin(Mathf.PI * _feel.EatBitesPerSecond * _time));
                    default:
                        return _feel.Breathe * Mathf.Sin(2f * Mathf.PI * _time / _feel.BreathePeriodSeconds);
                }
            }
        }

        // 0 on the ground between hops, 1 at the top of a hop.
        private float HopArc => Mathf.Sin(Mathf.PI * Mathf.Repeat(_walked / _feel.StepLengthMetres, 1f));

        public void Place(Vector3 position, float yaw)
        {
            _mode = Mode.Idle;
            _position = position;
            _yaw = yaw;
            _targetYaw = yaw;
            _waypointCount = 0;
        }

        /// <summary>
        /// Waits <paramref name="startDelaySeconds"/> at the first point, walks through the rest in order, then turns
        /// to <paramref name="finalYaw"/>.
        /// </summary>
        public void WalkAlong(List<Vector3> points, float finalYaw, float startDelaySeconds = 0f)
        {
            if (points.Count > _waypoints.Length)
            {
                throw new ArgumentException($"The path has {points.Count} points; this cat walks at most {_waypoints.Length}.", nameof(points));
            }

            for (int index = 0; index < points.Count; index++)
            {
                _waypoints[index] = points[index];
            }

            _waypointCount = points.Count;
            _nextWaypoint = 0;
            _finalYaw = finalYaw;
            _walked = 0f;
            _startDelay = startDelaySeconds;
            _mode = _waypointCount > 0 ? Mode.Walking : Mode.Idle;
        }

        /// <summary>Eats, then bounces happily, then sits idle.</summary>
        public void Eat()
        {
            _mode = Mode.Eating;
            _action = Tween.Start(_feel.EatSeconds);
        }

        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            _time += deltaTime;
            switch (_mode)
            {
                case Mode.Walking:
                    StepWalk(deltaTime);
                    break;

                case Mode.Eating:
                    if (!IsRunning(deltaTime))
                    {
                        _mode = Mode.Cheering;
                        _action = Tween.Start(_feel.CheerSeconds);
                    }

                    break;

                case Mode.Cheering:
                    if (!IsRunning(deltaTime))
                    {
                        _mode = Mode.Idle;
                    }

                    break;
            }

            _yaw = Mathf.LerpAngle(_yaw, _targetYaw, Damp.Factor(_feel.TurnSharpness, deltaTime));
        }

        private bool IsRunning(float deltaTime)
        {
            _action.Step(deltaTime);
            return _action.IsRunning;
        }

        private void StepWalk(float deltaTime)
        {
            if (_startDelay > 0f)
            {
                _startDelay -= deltaTime;
                return;
            }

            float remaining = _feel.WalkSpeedMetresPerSecond * deltaTime;
            while (remaining > 0f && _nextWaypoint < _waypointCount)
            {
                Vector3 target = _waypoints[_nextWaypoint];
                Vector3 toTarget = target - _position;
                float distance = toTarget.magnitude;
                if (distance <= remaining || distance < ArrivedDistance)
                {
                    _position = target;
                    _walked += distance;
                    remaining -= distance;
                    _nextWaypoint++;
                    continue;
                }

                _position += toTarget * (remaining / distance);
                _walked += remaining;
                remaining = 0f;
                FaceAlong(toTarget);
            }

            if (_nextWaypoint >= _waypointCount)
            {
                _mode = Mode.Idle;
                _targetYaw = _finalYaw;
            }
        }

        private void FaceAlong(Vector3 direction)
        {
            if (direction.x * direction.x + direction.z * direction.z > ArrivedDistance * ArrivedDistance)
            {
                _targetYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            }
        }
    }
}
