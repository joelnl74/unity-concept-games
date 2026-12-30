using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Sends most of the townspeople home at nightfall and brings them back in the morning. Who, when, and whether anybody is
    /// looking is all decided here; Townsperson only walks, goes in and comes out. In a shared game this belongs on the host:
    /// switched off, it changes nothing. The doors are the HomeDoor objects below this one.
    /// </summary>
    public sealed class TownNight : MonoBehaviour
    {
        private const float LookEvery = 0.2f, BodyHeight = 1.9f, PropSize = 1f, RoomRadius = 0.35f;

        [SerializeField] private SandboxGame game;
        [SerializeField] private TownNightConfig config;
        [Tooltip("Stay out first, in this order, as many as the config allows. If it allows more, chance picks the rest.")]
        [SerializeField] private Townsperson[] nightOwls = new Townsperson[0];

        private readonly List<Townsperson> leaving = new List<Townsperson>();
        private HomeDoor[] doors;
        private PlayerSight sight;
        private Plan[] plans;
        private float lookAt;
        private bool isNight;
        private bool hasStarted;
        private bool isFollowing;

        private struct Plan
        {
            public HomeDoor Door;
            public float At;
            public float SeenAt;
        }

        public TownNightConfig Config => config;
        public PlayerSight Sight => sight ??= new PlayerSight(game, config);
        /// <summary>First to stay out, in this order.</summary>
        public IReadOnlyList<Townsperson> NightOwls => nightOwls;

        private void Start()
        {
            doors = GetComponentsInChildren<HomeDoor>();
            plans = new Plan[game.Level.People.Count];
        }

        private void Update()
        {
            // In a two-player town the host decides; the guest is told who has gone home.
            if (game != null && !game.DecidesWorld)
            {
                isFollowing = true;
                return;
            }
            if (isFollowing)
            {
                isFollowing = false;
                TakeOver();
            }
            if (Time.time < lookAt)
            {
                return;
            }
            lookAt = Time.time + LookEvery;
            FollowTheClock();
            bool hasComeOut = false;
            for (int i = 0; i < plans.Length; i++)
            {
                Townsperson who = game.Level.People[i];
                if (who.IsAway)
                {
                    // one at a time, so that two never step out onto the same spot
                    if (!isNight && !hasComeOut && Time.time >= plans[i].At)
                    {
                        hasComeOut = TryComeOut(who, plans[i].Door);
                    }
                    else
                    {
                        TidyFor(who);
                    }
                }
                else if (isNight && plans[i].Door != null)
                {
                    TryGoIn(who, i);
                }
            }
        }

        /// <summary>Looks at the clock instead of waiting for its event, so a start at night and a jump of the clock need nothing extra.</summary>
        private void FollowTheClock()
        {
            bool isNightNow = game.Day != null && game.Day.IsNight;
            bool isFirst = !hasStarted;
            hasStarted = true;
            if (isNightNow == isNight)
            {
                return;
            }
            isNight = isNightNow;
            if (isNight)
            {
                PlanTheNight(isFirst);
            }
            else
            {
                PlanTheMorning();
            }
        }

        /// <summary>
        /// The host is gone and this window decides from now on. Whoever is indoors stays there until the morning, and nobody else
        /// is put to bed at once: this is not the beginning of a town, and somebody is looking.
        /// </summary>
        private void TakeOver()
        {
            hasStarted = true;
            isNight = false;
            for (int i = 0; i < plans.Length; i++)
            {
                if (game.Level.People[i].IsAway)
                {
                    plans[i].Door = NearestDoor(game.Level.People[i].Home);
                    plans[i].At = Time.time + Random.Range(config.ReturnWithin.x, config.ReturnWithin.y);
                }
            }
        }

        private void PlanTheNight(bool atOnce)
        {
            PickWhoLeaves();
            for (int i = 0; i < plans.Length; i++)
            {
                Townsperson who = game.Level.People[i];
                HomeDoor door = leaving.Contains(who) ? NearestDoor(who.Home) : null;
                // somebody who is still inside from the night before stays there
                if (who.IsAway)
                {
                    continue;
                }
                plans[i].Door = door;
                plans[i].At = Time.time + Random.Range(config.LeaveWithin.x, config.LeaveWithin.y);
                plans[i].SeenAt = Time.time;
                if (atOnce && door != null)
                {
                    who.GoInside();
                }
            }
        }

        private void PlanTheMorning()
        {
            for (int i = 0; i < plans.Length; i++)
            {
                plans[i].At = Time.time + Random.Range(config.ReturnWithin.x, config.ReturnWithin.y);
                if (!game.Level.People[i].IsAway)
                {
                    plans[i].Door = null;
                    game.Level.People[i].HeadFor(null, 0f);
                }
            }
        }

        private void PickWhoLeaves()
        {
            leaving.Clear();
            leaving.AddRange(game.Level.People);
            int staying = 0;
            for (int i = 0; i < nightOwls.Length && staying < config.StayOut; i++)
            {
                if (leaving.Remove(nightOwls[i]))
                {
                    staying++;
                }
            }
            for (; staying < config.StayOut && leaving.Count > 0; staying++)
            {
                leaving.RemoveAt(Random.Range(0, leaving.Count));
            }
        }

        private HomeDoor NearestDoor(Vector3 home)
        {
            HomeDoor best = null;
            float bestGap = float.MaxValue;
            foreach (HomeDoor door in doors)
            {
                float gap = (door.Spot - home).sqrMagnitude;
                if (gap < bestGap)
                {
                    bestGap = gap;
                    best = door;
                }
            }
            return best;
        }

        private void TryGoIn(Townsperson who, int i)
        {
            if (Time.time < plans[i].At)
            {
                return;
            }
            if (who.Door == null)
            {
                who.HeadFor(plans[i].Door, config.TryAgain);
            }
            Vector3 at = who.transform.position;
            if (!who.CanLeave || Sight.SeesPerson(at))
            {
                plans[i].SeenAt = Time.time;
                return;
            }
            float unseen = Time.time - plans[i].SeenAt;
            bool isAtDoor = who.IsAtDoor;
            if (unseen >= (isAtDoor ? config.DoorUnseen : config.StreetUnseen) && IsFar(at, isAtDoor ? config.DoorGap : config.StreetGap))
            {
                who.GoInside();
            }
        }

        /// <summary>Straight to their own spot when nobody can tell, otherwise out of the door.</summary>
        private bool TryComeOut(Townsperson who, HomeDoor door)
        {
            if (CanAppear(who.Home, config.StreetGap))
            {
                who.ComeOut(who.Home);
                return true;
            }
            if (door != null && CanAppear(door.Spot, config.DoorGap))
            {
                who.ComeOut(door.Spot);
                return true;
            }
            return false;
        }

        private bool CanAppear(Vector3 at, float gap)
        {
            const int Solid = (1 << Layers.Person) | (1 << Layers.Prop) | (1 << Layers.Cart);
            return IsFar(at, gap) && !Sight.SeesPerson(at)
                && !Physics.CheckCapsule(at + Vector3.up * RoomRadius, at + Vector3.up * (BodyHeight - RoomRadius), RoomRadius, Solid, QueryTriggerInteraction.Ignore);
        }

        private bool IsFar(Vector3 at, float gap)
        {
            IOrangutan near = game.NearestOrangutan(at);
            return near == null || (near.transform.position - at).sqrMagnitude > gap * gap;
        }

        /// <summary>What they would have put back goes back by itself, once nobody sees it lie there or sees its place empty.</summary>
        private void TidyFor(Townsperson who)
        {
            PropItem prop = who.NextToTidy();
            if (prop != null && !IsWatched(prop.transform.position) && !IsWatched(prop.Home))
            {
                prop.SendHome();
            }
        }

        private bool IsWatched(Vector3 at)
        {
            return !IsFar(at, config.StreetGap) || Sight.Sees(at, PropSize, PropSize);
        }
    }
}
