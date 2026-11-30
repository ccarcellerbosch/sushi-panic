using System;
using UnityEngine;

namespace SushiPanic.Game.CameraControl
{
    /// <summary>Camera angle and zoom range. Orthographic size is half the visible height, in metres.</summary>
    [Serializable]
    public struct CameraFraming
    {
        [SerializeField, Range(15f, 89f)] private float _pitch;
        [SerializeField, Range(-180f, 180f)] private float _yaw;
        [SerializeField, Min(0.5f)] private float _defaultSize;
        [SerializeField, Min(0.5f)] private float _minSize;
        [SerializeField, Min(0.5f)] private float _maxSize;

        public CameraFraming(float pitch, float yaw, float defaultSize, float minSize, float maxSize)
        {
            _pitch = pitch;
            _yaw = yaw;
            _defaultSize = defaultSize;
            _minSize = minSize;
            _maxSize = maxSize;
        }

        public float Pitch => _pitch;
        public float Yaw => _yaw;
        public float DefaultSize => _defaultSize;
        public float MinSize => _minSize;
        public float MaxSize => _maxSize;
        public Quaternion Rotation => Quaternion.Euler(_pitch, _yaw, 0f);
    }
}
