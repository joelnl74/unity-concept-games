using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>The way of the sun or the moon over the town: up in the east, highest in the south, down in the west.</summary>
    [Serializable]
    public struct SkyPath
    {
        [Tooltip("Hour at which it comes over the horizon in the east.")]
        [Range(0f, 24f)] public float RiseHour;
        [Tooltip("Hour at which it goes down in the west.")]
        [Range(0f, 24f)] public float SetHour;
        [Tooltip("How far south of straight overhead it stands at its highest, degrees.")]
        [Range(0f, 80f)] public float Tilt;

        /// <summary>The line it turns about. Shadows lined up with it only creep one way over their grid.</summary>
        public Vector3 Axis => Quaternion.AngleAxis(-Tilt, Vector3.right) * Vector3.forward;

        /// <summary>From the town towards it. Below the horizon the y is negative.</summary>
        public Vector3 Towards(float hour)
        {
            float up = Mathf.Repeat(SetHour - RiseHour, DayCycle.HoursPerDay), since = Mathf.Repeat(hour - RiseHour, DayCycle.HoursPerDay);
            float turn = since <= up ? since / up * 180f : 180f + (since - up) / (DayCycle.HoursPerDay - up) * 180f;
            float tilt = Tilt * Mathf.Deg2Rad;
            var highest = new Vector3(0f, Mathf.Cos(tilt), -Mathf.Sin(tilt));
            return Mathf.Cos(turn * Mathf.Deg2Rad) * Vector3.right + Mathf.Sin(turn * Mathf.Deg2Rad) * highest;
        }
    }
}
