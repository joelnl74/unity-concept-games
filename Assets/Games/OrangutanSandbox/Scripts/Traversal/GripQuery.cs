using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>One question: which holds can this player go for at this tick? Plain unmanaged data, metres and seconds.</summary>
    public struct GripQuery
    {
        public int PlayerId, Tick;
        /// <summary>Path of the shoulders: now, and where they are expected in a moment. The end picks the spot on a long bar.</summary>
        public Vector3 ShoulderNow, ShoulderSoon;
        public Vector3 BodyCentre, Velocity;
        /// <summary>Where the player wants to go, flat, unit length.</summary>
        public Vector3 Direction;
        /// <summary>How far a hold may be, and the distance that is most comfortable.</summary>
        public float Reach, IdealReach;
        /// <summary>How far above and below the shoulders.</summary>
        public float MaxRise, MaxDrop;
        /// <summary>Hands that do not carry anything.</summary>
        public HandMask FreeHands;
        public bool HasHeldItem;
        public GripActions NeededActions;
        /// <summary>Some holds are no way up from the cart.</summary>
        public bool IsFromCart;
        /// <summary>The hold in the hand: never an answer. None when not hanging.</summary>
        public GripId Holding;
        /// <summary>Where that hand is.</summary>
        public Vector3 HoldingPoint;
        /// <summary>The hold that was just let go: left out until it is clear.</summary>
        public GripId OutgoingGuard;
        /// <summary>The target so far, which is kept unless another one is clearly better.</summary>
        public GripId CurrentTarget;
        public GripScoreRules Rules;
    }
}
