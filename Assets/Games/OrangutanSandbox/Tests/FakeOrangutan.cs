using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>Another player's orangutan that only stands somewhere, for the rules a host checks.</summary>
    public sealed class FakeOrangutan : MonoBehaviour, IOrangutan
    {
        public ApeState State { get; set; } = ApeState.Ground;
        public float StateTime { get; set; } = 1f;
        public float Facing { get; set; }
        public Vector3 Centre => transform.position;
        public Vector3 Velocity => Vector3.zero;
        public Vector3 MoveInput => Vector3.zero;
        public float RunLimit => 0f;
        public bool CarriesHeavy => false;
        public bool RidesAlong => false;
        public Vector3 AimForward => Vector3.forward;
        public bool LandedHard => false;
        public Grip Hold => null;
        public Vector3 HoldPoint => Vector3.zero;
        public int HandSide => 1;
        public Vector3 SwingUp => Vector3.up;
        public Grip Target => null;
        public Vector3 TargetPoint => Vector3.zero;
        public bool CartTargeted => false;
        public bool ReachingCart => false;
        public Vector3 ReachPoint => Vector3.zero;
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
            moved = velocity = Vector3.zero;
            facing = Facing;
        }
    }
}
