using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One skeleton or training dummy. A struct in a fixed array, because there are a hundred of them.</summary>
    public struct Enemy
    {
        public bool IsAlive;
        public EnemyKind Kind;
        public Vector2 Position;
        public Vector2 PreviousPosition;
        public Vector2 PushVelocity;
        public float Radius;
        public float Health;
        public float Speed;
        public float SpeedShare;
        public float WarningSeconds;
        public float AttackWaitSeconds;
        public float HurtSeconds;
        public int TargetSlot;
        public int ChainId;
        public ElementMark Mark;

        /// <summary>Its mark went into a combo during this step.</summary>
        public bool HasJustUsedMark;

        /// <summary>Goes up every time the place in the array is used again, so an old target is never mistaken for a new one.</summary>
        public int Generation;

        public bool IsDummy => Kind == EnemyKind.Dummy;
    }
}
