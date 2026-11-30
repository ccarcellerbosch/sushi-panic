using System;
using UnityEngine;

namespace SushiPanic.Game.CameraControl
{
    /// <summary>One camera angle and its zoom range. Orthographic size is half the visible height in metres.</summary>
    [Serializable]
    public struct CameraFraming
    {
        public string Name;
        [Range(15f, 89f)] public float Pitch;
        [Range(-180f, 180f)] public float Yaw;
        [Min(0.5f)] public float DefaultSize;
        [Min(0.5f)] public float MinSize;
        [Min(0.5f)] public float MaxSize;

        public CameraFraming(string name, float pitch, float yaw, float defaultSize, float minSize, float maxSize)
        {
            Name = name;
            Pitch = pitch;
            Yaw = yaw;
            DefaultSize = defaultSize;
            MinSize = minSize;
            MaxSize = maxSize;
        }
    }
}
