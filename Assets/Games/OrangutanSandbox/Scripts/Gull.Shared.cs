using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The same gull in both windows of a shared town. The host's flock decides what each one does. The other window is told when a
    /// gull changes its mind and where it is at that moment, and from there flies it by the same rules, so a gull costs next to nothing.
    /// </summary>
    public partial class Gull
    {
        private const float CorrectionPull = 5f;    // 1/s
        private const float LargestCorrection = 6f; // m; further off it is simply put there

        private Vector3 off;

        /// <summary>True when another window decides what it does.</summary>
        public bool IsMirror { get; private set; }
        /// <summary>Something that was thrown has just struck it.</summary>
        public bool IsStruck => tumble > 0.99f;
        /// <summary>It does something else from now on.</summary>
        public event Action<Gull> Changed;

        public void BeginMirror()
        {
            IsMirror = true;
            flock.IsMirror = true;
            stayUntil = stoleAt = float.MaxValue;       // it goes on with what it does until the host says otherwise
        }

        /// <summary>The host is gone and the flock of this window decides from now on.</summary>
        public void EndMirror()
        {
            IsMirror = flock.IsMirror = false;
            stayUntil = Time.time + timeAway;
            stoleAt = Time.time;
            off = Vector3.zero;
        }

        /// <summary>What the host's gull does, and from where.</summary>
        public void Follow(Mode mode, Vector3 position, Vector3 speed, PropItem prey, bool isStruck)
        {
            off = transform.position - position;
            if (off.sqrMagnitude > LargestCorrection * LargestCorrection)
            {
                transform.position = position;
                off = Vector3.zero;
            }
            Velocity = speed;
            Prey = prey;
            if (mode == Now)
            {
                return;
            }
            Announce(mode, isStruck);
            away = new Vector3(speed.x, 0f, speed.z).normalized;
            tumble = isStruck ? 1f : tumble;
            Enter(mode);
        }

        /// <summary>The host's gull has this in its beak, or (null) no longer.</summary>
        public void ShowLoot(PropItem item)
        {
            Loot = item;
            if (item != null)
            {
                item.PickUp(beak);
            }
        }

        /// <summary>The feathers and cries that go with it, as in TakeOff, Hit, Steal, Grab and SetOff.</summary>
        private void Announce(Mode mode, bool isStruck)
        {
            var at = transform.position;
            if (mode == Mode.Swoop)
            {
                game.Audio.PlayAt("gull_cry", at, 0.8f, 0.1f);
            }
            if (mode == Mode.Round && (Now == Mode.Sit || Now == Mode.Sleep))
            {
                game.Audio.PlayAt("gull_flap", at, 0.4f, 0.2f);
            }
            if (mode != Mode.Burst)
            {
                return;
            }
            bool isGrab = Now == Mode.Swoop && !isStruck;
            game.Fx.Fling(at + (isStruck ? Vector3.up * 0.2f : Vector3.zero), Vector3.up * (isGrab ? 2f : 3f), isStruck ? 7 : 3, 0.1f);
            game.Audio.PlayAt("gull_flap", at, 0.6f, 0.2f);
            if (!isGrab)
            {
                game.Audio.PlayAt("gull_cry", at, 0.7f, 0.2f);
            }
        }

        private void FollowReal(float dt)
        {
            switch (Now)
            {
                case Mode.Burst: Fly((away * 0.8f + Vector3.up).normalized * config.BurstSpeed, 1f, dt); break;
                case Mode.Round: Round(dt); break;
                case Mode.Land: Land(dt); break;
                case Mode.Swoop: Chase(dt); break;
                case Mode.Eat: if (!perches) Round(dt); break;
            }
            var step = off * (1f - Mathf.Exp(-CorrectionPull * dt));
            off -= step;
            transform.position -= step;
        }

        /// <summary>Swoop without the decision to grab.</summary>
        private void Chase(float dt)
        {
            if (Prey == null)
            {
                Fly(Velocity, 0f, dt);
                return;
            }
            var to = Prey.transform.position - beak.position;
            float flat = new Vector2(to.x, to.z).magnitude;
            var way = to + Vector3.up * (Mathf.Clamp(flat - 1.2f, 0f, 6f) * 0.75f);
            Fly(way.normalized * Mathf.Lerp(4f, config.DiveSpeed, flat / 5f), 2.2f, dt);
        }
    }
}
