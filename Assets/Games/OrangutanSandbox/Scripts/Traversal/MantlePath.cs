using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The way of the feet over a lip: straight up in front of it, then in over it. Kept in the space of what the lip is on,
    /// so it still ends on that when it moves.
    /// </summary>
    public sealed class MantlePath
    {
        private const float UsualRise = 1.2f;       // m

        private Transform space;
        private Vector3 from, up, over, to, lip, inward;
        private float seconds, age;

        /// <summary>0 when it hangs below the lip, 1 when it stands above it.</summary>
        public float Share
        {
            get
            {
                float share = seconds > 0f ? Mathf.Clamp01(age / seconds) : 0f;
                return IsDown ? 1f - share : share;
            }
        }
        /// <summary>The same way backwards, from standing to hanging.</summary>
        public bool IsDown { get; private set; }
        public bool IsDone => age >= seconds;
        /// <summary>What it climbs onto is still there.</summary>
        public bool IsAlive => space != null && space.gameObject.activeInHierarchy;
        /// <summary>Where the hands are.</summary>
        public Vector3 Lip => ContactSupport.ToWorld(space, lip);
        /// <summary>Flat, away from the drop.</summary>
        public Vector3 Inward => space.rotation * inward;
        public Vector3 Feet => At(Share);

        public void Begin(Transform support, Vector3 feet, Vector3 hands, in ObstacleInfo found, ClimbConfig config)
        {
            space = support;
            Vector3 end = found.Top.IsFree ? found.Top.Feet : found.Behind.Feet;
            float height = Mathf.Max(hands.y, found.Edge.y) + 0.06f;
            Vector3 turning = feet;
            turning.y = height;
            Vector3 above = Vector3.Lerp(found.Edge, end, 0.3f);
            above.y = Mathf.Max(height, end.y) + 0.12f;
            from = ContactSupport.ToLocal(space, feet);
            up = ContactSupport.ToLocal(space, turning);
            over = ContactSupport.ToLocal(space, above);
            to = ContactSupport.ToLocal(space, end);
            lip = ContactSupport.ToLocal(space, hands);
            inward = Quaternion.Inverse(space.rotation) * found.Over;
            IsDown = false;
            seconds = config.MantleSeconds + config.MantlePerMetre * Mathf.Abs(Mathf.Abs(end.y - feet.y) - UsualRise);
            age = 0f;
        }

        /// <summary>From standing at an edge to hanging below it.</summary>
        public void BeginDown(Transform support, Vector3 standing, Vector3 hanging, Vector3 edge, Vector3 way, ClimbConfig config)
        {
            space = support;
            Vector3 turning = hanging;
            turning.y = Mathf.Max(edge.y, standing.y) + 0.06f;
            Vector3 above = Vector3.Lerp(edge, standing, 0.4f);
            above.y = turning.y + 0.12f;
            from = ContactSupport.ToLocal(space, hanging);
            up = ContactSupport.ToLocal(space, turning);
            over = ContactSupport.ToLocal(space, above);
            to = ContactSupport.ToLocal(space, standing);
            lip = ContactSupport.ToLocal(space, edge);
            inward = Quaternion.Inverse(space.rotation) * way;
            seconds = config.DownSeconds;
            age = 0f;
            IsDown = true;
        }

        public void Advance(float dt)
        {
            age += dt;
        }

        private Vector3 At(float share)
        {
            // it pulls hard at once and is still moving when it stands, so nothing waits at either end
            float t = share * (1.25f - 0.25f * share), s = 1f - t;
            return ContactSupport.ToWorld(space, from * (s * s * s) + up * (3f * s * s * t) + over * (3f * s * t * t) + to * (t * t * t));
        }
    }
}
