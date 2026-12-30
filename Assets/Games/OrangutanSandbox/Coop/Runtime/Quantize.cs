using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>Numbers of the town in few bytes. Everything is clamped, so no message can carry an endless or invalid place.</summary>
    public static class Quantize
    {
        private const float PlaceStep = 0.005f;     // m; the town is well within 327 m
        private const float SpeedLimit = 32f;       // m/s
        private const int SpeedSteps = 1023;        // 10 bits per axis, 6 cm/s apart

        public static readonly Vector3 PlaceMin = new Vector3(-150f, -40f, -160f);

        public static void Place(Vector3 p, out ushort x, out ushort y, out ushort z)
        {
            p = (p - PlaceMin) / PlaceStep;
            x = Whole(p.x);
            y = Whole(p.y);
            z = Whole(p.z);
        }

        public static Vector3 Place(ushort x, ushort y, ushort z) => PlaceMin + new Vector3(x, y, z) * PlaceStep;

        private static ushort Whole(float v) => (ushort)Mathf.RoundToInt(Mathf.Clamp(v, 0f, ushort.MaxValue));

        /// <summary>30 bits.</summary>
        public static uint Speed(Vector3 v) => Axis(v.x) | Axis(v.y) << 10 | Axis(v.z) << 20;

        public static Vector3 Speed(uint bits) => new Vector3(Axis(bits), Axis(bits >> 10), Axis(bits >> 20));

        // an even number of steps, so that standing still is exactly zero
        private static uint Axis(float v) => (uint)(Mathf.RoundToInt(Mathf.Clamp(v / SpeedLimit, -1f, 1f) * (SpeedSteps / 2)) + SpeedSteps / 2);

        private static float Axis(uint bits) => ((int)(bits & SpeedSteps) - SpeedSteps / 2) * SpeedLimit / (SpeedSteps / 2);

        /// <summary>A full turn in this many bits.</summary>
        public static uint Turn(float degrees, int bits) => (uint)Mathf.RoundToInt(Mathf.Repeat(degrees, 360f) / 360f * (1 << bits)) & (uint)((1 << bits) - 1);

        public static float Turn(uint value, int bits) => value * 360f / (1 << bits);
    }
}
