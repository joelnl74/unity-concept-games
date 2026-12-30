using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What one limb is doing right now, for tests and for drawing contacts. World space, metres.</summary>
    public readonly struct LimbState
    {
        public readonly bool IsPlanted;
        /// <summary>0 when the limb is free, 1 when it is all the way on its contact.</summary>
        public readonly float Weight;
        /// <summary>Where the contact should be. The same as Drawn while the limb is free.</summary>
        public readonly Vector3 Target;
        /// <summary>Where the palm, knuckles, grip or sole is drawn.</summary>
        public readonly Vector3 Drawn;
        public readonly Vector3 Normal;
        /// <summary>Shoulder to wrist or hip to ankle, as a share of the straight limb. Above 1 the arm is stretched.</summary>
        public readonly float Extension;

        public LimbState(bool isPlanted, float weight, Vector3 target, Vector3 drawn, Vector3 normal, float extension)
        {
            IsPlanted = isPlanted;
            Weight = weight;
            Target = target;
            Drawn = drawn;
            Normal = normal;
            Extension = extension;
        }

        /// <summary>How far the drawn contact is from where it should be, metres.</summary>
        public float Error => (Drawn - Target).magnitude;
    }
}
