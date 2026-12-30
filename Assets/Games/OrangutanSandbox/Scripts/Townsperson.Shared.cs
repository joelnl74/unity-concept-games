using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The same townsperson in a shared town. They think in the host's window only. In the other one they are a puppet that shows
    /// what the host reports, with the ordinary poses. When something of this window knocks them over they fall at once and the
    /// host is asked; its answer takes over from there.
    /// </summary>
    public partial class Townsperson
    {
        private const float LongestCorrection = 2f;     // m
        private const float FastestSpin = 40f;          // rad/s
        private const float AheadTime = 0.9f;           // s; the answer of the host needs a round trip and the time everything is shown late

        private Vector3 mirrorPosition;
        private Quaternion mirrorRotation = Quaternion.identity;
        private float aheadUntil = -1f, aheadSince = -99f, usualSpin;

        /// <summary>True when another window decides what they do.</summary>
        public bool IsMirror { get; private set; }
        /// <summary>They fell over here and the host has not shown it yet.</summary>
        public bool IsAhead => IsMirror && Time.time < aheadUntil;
        public Rigidbody Body => body;

        /// <summary>In a puppet only: something here bowled them over (with this speed), or startled them (from there).</summary>
        public event Action<Townsperson, Vector3> Bowled, Startled;

        public TownView View => new TownView
        {
            State = State,
            Reaction = Reaction,
            Step = (int)step,
            IsAboutToTidy = State == TownState.Notice && pending == Reaction.Tidy,
            Stares = State != TownState.Idle || Awareness > 0.15f,
            IsDown = down,
            Yaw = yaw,
            IsChasing = things.Chasing,
            HasGivenUp = things.GaveUp,
            HasLifted = Reaction == Reaction.Retrieve && !things.Fetching,
            Glance = pose.Glance,
            Look = look,
            Dodge = dodge,
        };

        public void BeginMirror()
        {
            if (!IsMirror)
            {
                usualSpin = body.maxAngularVelocity;
            }
            IsMirror = true;
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.None;
            body.maxAngularVelocity = FastestSpin;
            mirrorPosition = body.position;
            mirrorRotation = body.rotation;
        }

        /// <summary>The host is gone and this window decides from now on. They pull themselves together and think for themselves again.</summary>
        public void EndMirror()
        {
            if (!IsMirror)
            {
                return;
            }
            bool hasFallen = down || Tumbling;
            IsMirror = false;
            aheadUntil = -1f;
            body.useGravity = true;
            body.maxAngularVelocity = usualSpin;
            if (Carrying != null)
            {
                Drop(Vector3.up);
            }
            target = null;
            watched = null;
            things.TakeOver();
            if (IsAway)
            {
                return;             // they come out in the morning, see TownNight
            }
            if (hasFallen)
            {
                down = true;
                upFrom = body.rotation;
            }
            else
            {
                StandUp(transform.position);
            }
            Recover(hasFallen);
        }

        /// <summary>Call every physics step with what the host reported.</summary>
        public void Show(in TownView view, Vector3 position, Quaternion rotation)
        {
            aheadUntil = -1f;
            body.useGravity = false;
            mirrorPosition = position;
            mirrorRotation = rotation;
            if (view.State != State || view.Reaction != Reaction)
            {
                Enter(view.State, view.Reaction);
            }
            if ((int)step != view.Step)
            {
                step = (Step)view.Step;
                stepAt = Time.time;
                if (step == Step.Place && Carrying != null)
                {
                    placeFrom = Carrying.transform.position;
                    placeRot = Carrying.transform.rotation;
                }
            }
            pending = view.IsAboutToTidy ? Reaction.Tidy : Reaction.None;
            Awareness = view.Stares ? 1f : 0f;
            down = view.IsDown;
            yaw = view.Yaw;
            pose.Glance = view.Glance;
            things.ShowMood(view.IsChasing, view.HasGivenUp, view.HasLifted);
            look = view.Look;
            dodge = view.Dodge;
        }

        /// <summary>The host's townsperson took this, or (null) let go of it.</summary>
        public void ShowCarrying(PropItem item)
        {
            Carrying = item;
            if (item == null)
            {
                return;
            }
            hands.localPosition = CarryPlace(item);
            item.PickUp(hands);
        }

        /// <summary>The host's townsperson made this sound.</summary>
        public void Repeat(string clip)
        {
            if (LastSound == clip && Time.time - aheadSince < AheadTime)
            {
                return;             // heard already, when they fell here
            }
            Sound(clip);
        }

        /// <summary>They fall in this window at once.</summary>
        private void FallAhead(Vector3 speed)
        {
            aheadSince = Time.time;
            aheadUntil = Time.time + AheadTime;
            body.useGravity = true;
            Bowled?.Invoke(this, speed);
        }

        private void FollowReal()
        {
            if (IsAhead)
            {
                return;
            }
            float dt = Time.fixedDeltaTime;
            BodyFollow.Steer(body, mirrorPosition, mirrorRotation, LongestCorrection, dt);
            stride += Flat(body.linearVelocity).magnitude * dt * 3.4f;
            if (State == TownState.Recover && step == Step.Place && Carrying != null)
            {
                float done = (Time.time - stepAt) / 0.5f;
                Carrying.PutBack(placeFrom, placeRot, Mathf.Min(done, 0.999f));     // the host says when it stands
            }
        }
    }
}
