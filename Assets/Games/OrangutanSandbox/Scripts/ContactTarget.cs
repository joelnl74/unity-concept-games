using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Where a hand or foot goes, in world space in metres. Leave Hint at zero for the usual elbow or knee.</summary>
    public struct ContactTarget
    {
        /// <summary>The contact moves and turns with this. Null when it stands in the world.</summary>
        public Transform Support;
        /// <summary>Under the palm, the knuckles or the ball of the foot. For a grip: the middle of the bar.</summary>
        public Vector3 Point;
        /// <summary>Points out of the surface, towards the orangutan. A grip only uses it when the shoulder is in line with the bar.</summary>
        public Vector3 Normal;
        /// <summary>Along the surface: where fingers, toes or the back of a curled hand point. For a grip: along the bar, either way.</summary>
        public Vector3 Direction;
        /// <summary>Side the elbow or knee bends to, in the space of the model (x right, y up the spine, z out of the chest).</summary>
        public Vector3 Hint;
        public HandUse Use;
        /// <summary>Feet only: how far the heel is off the ground, degrees. The foot rolls over its toes.</summary>
        public float HeelDegrees;
        /// <summary>Hands only: how far the arm may stretch, times its length. 0 and 1 both mean not at all.</summary>
        public float MaxStretch;
    }
}
