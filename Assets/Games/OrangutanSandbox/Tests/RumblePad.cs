using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>A controller that remembers what its motors were told.</summary>
    public sealed class RumblePad : UnityEngine.InputSystem.Gamepad
    {
        public float Low { get; private set; }
        public float High { get; private set; }
        public int Calls { get; private set; }
        public bool IsStill => Low == 0f && High == 0f;

        public override void SetMotorSpeeds(float lowFrequency, float highFrequency)
        {
            Low = lowFrequency;
            High = highFrequency;
            Calls++;
        }
    }
}
