using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>The night of a townsperson: to a door, indoors, and out again. TownNight decides who goes, when, and whether anybody is looking.</summary>
    public partial class Townsperson
    {
        private const float AtWaypoint = 0.35f, OffTheWay = 1.5f;       // m

        private readonly List<Vector3> way = new List<Vector3>();       // round what they got stuck at; empty while the straight way will do
        private int wayAt;
        private bool isLooking;
        private float doorTryAgain;
        private float doorTriedAt = -99f;
        private float strollUntil;

        /// <summary>Their own spot in the street.</summary>
        public Vector3 Home => home;
        /// <summary>Indoors for the night: not in the street, and nothing out there reaches them.</summary>
        public bool IsAway { get; private set; }
        /// <summary>The one they are on their way to. Null while they stay out.</summary>
        public HomeDoor Door { get; private set; }
        public bool IsAtDoor => Door != null && Flat(Door.Spot - transform.position).magnitude < Door.Reach;
        /// <summary>Calm, with everything they own on them and their corner in order. Nobody goes home without their hat.</summary>
        public bool CanLeave => !IsAway && State == TownState.Idle && !Posted.HasValue && Carrying == null && things.HasAll && NextToTidy() == null;

        /// <summary>From now on they walk to this door whenever they have nothing better to do. With none they stay out.</summary>
        public void HeadFor(HomeDoor door, float tryAgain)
        {
            Door = door;
            doorTryAgain = tryAgain;
            strollUntil = 0f;
            way.Clear();
            isLooking = false;
        }

        /// <summary>Gone for the night, with everything they carry.</summary>
        public void GoInside()
        {
            Door = null;
            IsAway = true;
            Awareness = 0f;
            gameObject.SetActive(false);
        }

        /// <summary>A new day: whatever was broken or eaten is new, and they walk to their own spot.</summary>
        public void ComeOut(Vector3 at)
        {
            IsAway = false;
            transform.position = at;
            gameObject.SetActive(true);
            StandUp(at);
            things.Renew();
            Enter(TownState.Idle);
            goal = home;
            wait = 0f;
            bestGap = float.MaxValue;
        }

        /// <summary>For a window that only follows: the host has them indoors, or out there. What they have on them is told apart.</summary>
        public void ShowAway(bool isAway, Vector3 at)
        {
            if (isAway)
            {
                GoInside();
                return;
            }
            IsAway = false;
            transform.position = at;
            gameObject.SetActive(true);
            body.position = mirrorPosition = at;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
        }

        private bool WantsHome => Door != null && Time.time >= strollUntil;

        private Vector3 GoHome(float dt)
        {
            if (NextToTidy() == null)
            {
                return WalkToDoor(dt);
            }
            // a last look round before they leave, also at what lies behind their back
            Recover();
            Next(Step.Choose);
            return Vector3.zero;
        }

        private Vector3 WalkToDoor(float dt)
        {
            if (Time.time - doorTriedAt > 0.2f)
            {
                bestGap = float.MaxValue;       // something came in between
            }
            doorTriedAt = Time.time;
            Vector3 to = Flat(Door.Spot - transform.position);
            if (IsAtDoor)
            {
                bestGap = float.MaxValue;
                yaw = Mathf.MoveTowardsAngle(yaw, YawTo(Door.Inwards), 240f * dt);
                return Vector3.zero;
            }
            if (isLooking)
            {
                return LookForWay();
            }
            if (way.Count > 0)
            {
                return FollowWay(dt);
            }
            isLooking = Stuck(to.magnitude);
            return Steer(to, config.HomeSpeed, 300f, dt);
        }

        private Vector3 LookForWay()
        {
            WayFinder.Answer answer = game.Ways.Find(this, transform.position, Door.Spot, Door.Reach * 0.8f, way);
            if (answer == WayFinder.Answer.Searching)
            {
                return Vector3.zero;
            }
            isLooking = false;
            wayAt = 0;
            bestGap = float.MaxValue;
            if (answer == WayFinder.Answer.None)
            {
                StrollFirst();
            }
            return Vector3.zero;
        }

        private Vector3 FollowWay(float dt)
        {
            Vector3 to = Flat(way[wayAt] - transform.position);
            if (to.magnitude < AtWaypoint && wayAt < way.Count - 1)
            {
                wayAt++;
                bestGap = float.MaxValue;
                to = Flat(way[wayAt] - transform.position);
            }
            if (to.magnitude > OffTheWay || Stuck(to.magnitude))
            {
                way.Clear();            // pushed off it, or something has been put there since
                bestGap = float.MaxValue;
                isLooking = true;
            }
            return Walk(YawTo(to), config.HomeSpeed, 300f, dt);         // known to be free, and close to a wall feeling ahead only confuses them
        }

        private void StrollFirst()
        {
            strollUntil = Time.time + doorTryAgain;
            goal = transform.position;
            wait = 0f;
        }
    }
}
