using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What one hand or foot is doing on a wall: holding on, or on its way to the next place.</summary>
    public sealed class ClimbLimb
    {
        /// <summary>Goes up when it is planted; -1 while it is on its way.</summary>
        public int Planting = -1;
        /// <summary>Wrist or ankle and its rotation at the start of the way, seen from the middle of the body.</summary>
        public Vector3 From;
        public Quaternion FromTurn;
        public float Progress, Left, Age;

        // where it goes, in the space of the thing it will hold on to
        private Transform space;
        private Vector3 point, normal, direction;
        private HandUse use;
        private float lookAgain;

        public bool IsHolding => Planting >= 0;
        /// <summary>There is something to hold on to at the end of the way.</summary>
        public bool HasPlace => space != null;
        /// <summary>It holds on to an edge, not to the flat of a wall.</summary>
        public bool IsOnEdge { get; private set; }

        public void Hold(int planting)
        {
            Planting = planting;
            Age = 0f;
        }

        public void Go(Vector3 joint, Quaternion turn, float seconds)
        {
            Planting = -1;
            From = joint;
            FromTurn = turn;
            Progress = Age = lookAgain = 0f;
            Left = seconds;
            space = null;
        }

        /// <summary>True the first time and then every so many seconds. For questions that cost casts.</summary>
        public bool MayLook(float every)
        {
            if (Age < lookAgain)
            {
                return false;
            }
            lookAgain = Age + every;
            return true;
        }

        public void Aim(in WallHold at, Vector3 along, HandUse with)
        {
            space = at.Space;
            Quaternion back = Quaternion.Inverse(space.rotation);
            point = ContactSupport.ToLocal(space, at.Point);
            normal = back * at.Normal;
            direction = back * along;
            use = with;
            IsOnEdge = at.IsEdge;
        }

        public void NoPlace()
        {
            space = null;
        }

        /// <summary>Only with a place.</summary>
        public ContactTarget Target(Vector3 hint, float stretch)
        {
            Quaternion turn = space.rotation;
            return new ContactTarget { Support = space, Point = ContactSupport.ToWorld(space, point), Normal = turn * normal, Direction = turn * direction, Hint = hint, Use = use, MaxStretch = stretch };
        }
    }
}
