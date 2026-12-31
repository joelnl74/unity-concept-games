using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The way of the feet over a lip: straight up in front of it, then in over it; or first out and round something that hangs over
    /// it. Kept in the space of what the lip is on, so it still ends on that when it moves.
    /// </summary>
    public sealed class MantlePath
    {
        private const float UsualRise = 1.2f;       // m
        private const float RoundHold = 0.55f;      // share of the way out and up after which the hands are on the eave
        private const float RoundBend = 0.7f;       // and after which the head is past it, so that the body can bend over it
        private const float BentAtHold = 0.08f, BentAtTurn = 0.4f;      // how far into the ordinary climb it looks there

        private Transform space;
        private Vector3 from, up, over, to, lip, inward;
        private Vector3 beside, edge;       // the turning point of the way round, and what the hands take after it
        private bool isRound;
        private float seconds, age;

        /// <summary>0 when it hangs below the lip, 1 when it stands above it. On a way round, that is about the outer edge.</summary>
        public float Share
        {
            get
            {
                if (!isRound)
                {
                    return Progress;
                }
                float t = Eased(Progress), first = 2f * t, second = first - 1f;
                return second > 0f ? Mathf.Lerp(BentAtTurn, 1f, second)
                    : first < RoundBend ? BentAtHold * first / RoundBend
                    : Mathf.Lerp(BentAtHold, BentAtTurn, (first - RoundBend) / (1f - RoundBend));
            }
        }
        /// <summary>The same way backwards, from standing to hanging.</summary>
        public bool IsDown { get; private set; }
        public bool IsDone => age >= seconds;
        /// <summary>What it climbs onto is still there.</summary>
        public bool IsAlive => space != null && space.gameObject.activeInHierarchy;
        /// <summary>Where the hands are.</summary>
        public Vector3 Lip => ContactSupport.ToWorld(space, isRound && 2f * Eased(Progress) > RoundHold ? edge : lip);
        /// <summary>Flat, away from the drop.</summary>
        public Vector3 Inward => space.rotation * inward;
        public Vector3 Feet => At(Progress);
        private float Progress
        {
            get
            {
                float share = seconds > 0f ? Mathf.Clamp01(age / seconds) : 0f;
                return IsDown ? 1f - share : share;
            }
        }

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
            float farther = Mathf.Abs(Mathf.Abs(end.y - feet.y) - UsualRise);
            isRound = found.WayOut != Vector3.zero;
            if (isRound)
            {
                Vector3 outside = hands + found.WayOut;
                outside.y = Mathf.Lerp(feet.y, height, 0.2f);
                up = ContactSupport.ToLocal(space, outside);
                outside.y = found.Eave.y + 0.06f;
                beside = ContactSupport.ToLocal(space, outside);
                outside.y = end.y + 0.45f;
                over = ContactSupport.ToLocal(space, outside);
                edge = ContactSupport.ToLocal(space, found.Eave);
                farther += 2f * found.WayOut.magnitude;
            }
            seconds = config.MantleSeconds + config.MantlePerMetre * farther;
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
            isRound = false;
        }

        public void Advance(float dt)
        {
            age += dt;
        }

        /// <summary>It pulls hard at once and is still moving when it stands, so nothing waits at either end.</summary>
        private static float Eased(float share)
        {
            return share * (1.25f - 0.25f * share);
        }

        private Vector3 At(float share)
        {
            float t = Eased(share), s = 1f - t;
            if (isRound)
            {
                float u = t < 0.5f ? 2f * t : 2f * t - 1f, v = 1f - u;
                return ContactSupport.ToWorld(space, t < 0.5f ? from * (v * v) + up * (2f * u * v) + beside * (u * u) : beside * (v * v) + over * (2f * u * v) + to * (u * u));
            }
            return ContactSupport.ToWorld(space, from * (s * s * s) + up * (3f * s * s * t) + over * (3f * s * t * t) + to * (t * t * t));
        }
    }
}
