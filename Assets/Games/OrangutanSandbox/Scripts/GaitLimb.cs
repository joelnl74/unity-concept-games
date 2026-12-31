using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>One hand or foot between two contacts. Places are relative to the capsule and the way it faces.</summary>
    public sealed class GaitLimb
    {
        public GaitStep Step;
        /// <summary>Seconds since it was planted or lifted.</summary>
        public float Age;
        /// <summary>0 when it leaves the ground, 1 when it lands.</summary>
        public float Progress;
        /// <summary>Seconds until it lands.</summary>
        public float Left;
        /// <summary>It was pulled off the ground early, so it sits out the rest of this stance.</summary>
        public bool IsEarly;
        public float Heel;
        /// <summary>The contact it made itself, see LimbContact.Planting.</summary>
        public int Planting;
        /// <summary>Where it is going to land, in the world. Follows the wish, so that an edge or a step under it makes no jump.</summary>
        public Vector3 Land;
        public Vector3 LandNormal;
        public bool HasLand;
        /// <summary>Wrist or ankle where the swing began.</summary>
        public Vector3 From;
        /// <summary>Hand or foot space where the swing began.</summary>
        public Quaternion FromTurn;
        /// <summary>Way the elbow or knee points, in the space of the model.</summary>
        public Vector3 Hint;
        /// <summary>Degrees the limb still has to turn to point where it should. It does not land before it is there.</summary>
        public float Behind;

        public void Go(GaitStep step)
        {
            Step = step;
            Age = 0f;
            Progress = 0f;
            HasLand = false;
            Behind = 0f;
            Left = float.MaxValue;
        }
    }
}
