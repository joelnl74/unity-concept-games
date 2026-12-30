using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>The night of a gull: on its way to a roost, asleep there, and back again. GullFlock decides who sleeps where and when.</summary>
    public partial class Gull
    {
        private const float Settled = 0.3f;

        private GullRoost nextRoost;
        private float moveAt = -1f;

        /// <summary>Where it spends the night. Null by day, and for one that stays up.</summary>
        public GullRoost Roost { get; private set; }
        /// <summary>Where one that perches lives by day.</summary>
        public Vector3 DayPlace => perch;
        public bool IsAsleep => Now == Mode.Sleep;

        private bool Lands => perches || Roost != null;
        private Vector3 Place => Roost != null ? Roost.transform.position + Vector3.up * (standing * transform.lossyScale.y) : perch;
        /// <summary>Middle of its round. Over a roost that is straight above it, clear of the roofs.</summary>
        private Vector3 Centre => Roost != null ? Roost.transform.position + Vector3.up * config.RoostRound : perch + middle;

        /// <summary>From then on it belongs on this roost, or, with none, where it lives by day. It goes there by itself.</summary>
        public void MoveTo(GullRoost roost, float delay)
        {
            nextRoost = roost;
            moveAt = Time.time + delay;
        }

        /// <summary>It has been asleep there for hours: for a town that starts at night.</summary>
        public void WakeUpOn(GullRoost roost)
        {
            Roost = roost;
            transform.position = Place;
            Velocity = Vector3.zero;
            Enter(Mode.Sleep);
        }

        /// <summary>For a window that only follows: this is where it belongs from now on, and what it does there is told apart.</summary>
        public void ShowRoost(GullRoost roost)
        {
            Roost = roost;
            moveAt = -1f;
        }

        private void MoveWhenDue()
        {
            if (moveAt < 0f || Time.time < moveAt)
            {
                return;
            }
            moveAt = -1f;
            Roost = nextRoost;
            stayUntil = Time.time;
            Changed?.Invoke(this);      // one in the air flies round another place from now on
        }

        /// <summary>On its feet: is this still the right place, and is it time to sleep?</summary>
        private void Rest()
        {
            if (!Lands || (transform.position - Place).sqrMagnitude > Settled * Settled)
            {
                SetOff();
            }
            else if (Now == Mode.Sit && Roost != null && Age > config.DozeOff)
            {
                Enter(Mode.Sleep);
            }
            else if (Now == Mode.Sleep && Roost == null)
            {
                Enter(Mode.Sit);
            }
        }

        /// <summary>Up and away in peace.</summary>
        private void SetOff()
        {
            game.Audio.PlayAt("gull_flap", transform.position, 0.4f, 0.2f);
            Velocity = Vector3.up * 3f;
            stayUntil = Time.time;
            Enter(Mode.Round);
        }

        /// <summary>The head lies turned round on its back, one leg is pulled up, and it breathes slowly.</summary>
        private void PoseAsleep(float t, float dt)
        {
            float k = 1f - Mathf.Exp(-3f * dt);
            float breath = Mathf.Sin(t * 1.3f + seed);
            float way = Roost != null ? Roost.transform.eulerAngles.y : transform.eulerAngles.y;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(breath * 1.5f, way, 0f), k);
            head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(tucked.x + breath * 2f, tucked.y, tucked.z), k);
            for (int i = 0; i < legs.Length; i++)
            {
                legs[i].localRotation = Quaternion.Slerp(legs[i].localRotation, Quaternion.Euler(i == 0 ? 78f : 0f, 0f, 0f), k);
            }
        }
    }
}
