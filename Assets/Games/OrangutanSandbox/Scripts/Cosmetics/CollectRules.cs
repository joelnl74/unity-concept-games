using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Whether an orangutan stands so that it can take something: with its feet on the ground for a moment, in range, turned
    /// towards it and with nothing in between. Swinging, jumping, climbing or driving past never counts, because only
    /// ApeState.Ground does. The host uses the same rules with a little slack.
    /// </summary>
    public static class CollectRules
    {
        /// <summary>Closer than this to the side, the body cannot face the item any better.</summary>
        private const float Above = 0.35f;
        private const float EyeHeight = 0.35f;
        /// <summary>The crate the item lies on may be this close to it.</summary>
        private const float Rest = 0.15f;

        private static readonly RaycastHit[] Hits = new RaycastHit[8];

        public static CollectVerdict Check(IOrangutan who, CosmeticPickup pickup, CollectConfig config, float slack = 0f)
        {
            if (pickup == null)
            {
                return CollectVerdict.UnknownPlacement;
            }
            if (who == null || who.State != ApeState.Ground || who.StateTime < config.SettleTime)
            {
                return CollectVerdict.NotOnGround;
            }
            Vector3 to = pickup.Point - who.Centre;
            if (to.magnitude > config.Range + slack)
            {
                return CollectVerdict.TooFar;
            }
            Vector3 flat = new Vector3(to.x, 0f, to.z);
            Vector3 facing = Quaternion.Euler(0f, who.Facing, 0f) * Vector3.forward;
            if (flat.magnitude > Above && Vector3.Angle(facing, flat) > config.FacingAngle)
            {
                return CollectVerdict.LooksAway;
            }
            return CanSee(who.Centre + Vector3.up * EyeHeight, pickup.Point) ? CollectVerdict.Granted : CollectVerdict.Blocked;
        }

        /// <summary>No wall in between. What the thing lies on does not count.</summary>
        public static bool CanSee(Vector3 eye, Vector3 point)
        {
            Vector3 way = point - eye;
            float length = way.magnitude - Rest;
            // loose props do not hide it, walls do
            return length <= 0f || Physics.RaycastNonAlloc(eye, way.normalized, Hits, length, Layers.World, QueryTriggerInteraction.Ignore) == 0;
        }
    }
}
