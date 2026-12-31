using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// What everyone may read about an orangutan: the pose that draws it, people, gulls and the partner marker. The one played
    /// in this window is an OrangutanController; the one of the other player only repeats what that player's window reports.
    /// </summary>
    public interface IOrangutan
    {
        Transform transform { get; }

        ApeState State { get; }
        /// <summary>Seconds since the state began.</summary>
        float StateTime { get; }
        Vector3 Centre { get; }
        Vector3 Velocity { get; }
        /// <summary>How fast the ground it stands on moves itself, m/s.</summary>
        Vector3 GroundVelocity => Vector3.zero;
        /// <summary>False while something else, such as a test, moves it.</summary>
        bool enabled { get; }
        /// <summary>Where its player wants to go, at most 1 long.</summary>
        Vector3 MoveInput { get; }
        /// <summary>Fastest it runs with what it carries, m/s.</summary>
        float RunLimit { get; }
        bool CarriesHeavy { get; }
        /// <summary>Where it will be after some seconds if nothing changes. The gait puts hands and feet there.</summary>
        void Foresee(float seconds, out Vector3 moved, out Vector3 velocity, out float facing);
        /// <summary>Direction the body faces, degrees.</summary>
        float Facing { get; }
        /// <summary>Where its own player looks.</summary>
        Vector3 AimForward { get; }
        bool LandedHard { get; }

        Grip Hold { get; }
        Vector3 HoldPoint { get; }
        /// <summary>1 is right, -1 left.</summary>
        int HandSide { get; }
        Vector3 SwingUp { get; }
        Grip Target { get; }
        Vector3 TargetPoint { get; }
        bool CartTargeted { get; }
        bool ReachingCart { get; }
        /// <summary>While climbing: away from the wall, smoothed. What the wall is, is felt with casts.</summary>
        Vector3 WallNormal { get; }
        /// <summary>How fast that wall moves itself, m/s.</summary>
        Vector3 WallVelocity { get; }
        /// <summary>It pushes on up or sideways there, but something stops it.</summary>
        bool IsHeldBack { get; }
        /// <summary>Where the hands go on the way over a lip or a low obstacle.</summary>
        Vector3 LedgePoint { get; }
        /// <summary>0 to 1 through that.</summary>
        float MoveShare { get; }
        Vector3 ReachPoint { get; }
        /// <summary>In the cart, beside the one who drives.</summary>
        bool RidesAlong { get; }

        PropItem Carried { get; }
        bool Blowing { get; }
        /// <summary>It looks through the camera it carries.</summary>
        bool IsPhotographing => false;
        /// <summary>It holds that camera out and looks into it.</summary>
        bool IsSelfie => false;
        OrangutanTuning Tuning { get; }
    }
}
