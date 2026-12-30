using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>A second player for tests: it stands, falls and flies exactly as the test says.</summary>
    public class StubOrangutan : MonoBehaviour, IOrangutan
    {
        public ApeState State { get; set; } = ApeState.Ground;
        public Vector3 Velocity { get; set; }
        public Vector3 Centre => transform.position + Vector3.up * 0.5f;
        public float StateTime => 1f;
        public Vector3 MoveInput => Vector3.zero;
        public float RunLimit => 6f;
        public bool CarriesHeavy => false;
        public bool RidesAlong => false;
        public float Facing => 0f;
        public Vector3 AimForward => Vector3.forward;
        public bool LandedHard => false;
        public Grip Hold => null;
        public Vector3 HoldPoint => Centre;
        public int HandSide => 1;
        public Vector3 SwingUp => Vector3.up;
        public Grip Target => null;
        public Vector3 TargetPoint => Centre;
        public bool CartTargeted => false;
        public bool ReachingCart => false;
        public Vector3 ReachPoint => Centre;
        public Vector3 WallNormal => Vector3.back;
        public Vector3 WallVelocity => Vector3.zero;
        public bool IsHeldBack => false;
        public Vector3 LedgePoint => Centre;
        public float MoveShare => 0f;
        public PropItem Carried => null;
        public bool Blowing => false;
        public OrangutanTuning Tuning => null;

        public void Foresee(float seconds, out Vector3 moved, out Vector3 velocity, out float facing)
        {
            moved = Velocity * seconds;
            velocity = Velocity;
            facing = 0f;
        }
    }
}
