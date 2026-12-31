using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The same moments for a second player: this window tells what happened to its own orangutan, and repeats what happened to
    /// the other one, with the sound coming from where that one is.
    /// </summary>
    public partial class SandboxFeedback
    {
        /// <summary>One key moment. What Velocity, Strength and IsSpecial mean differs per moment, see the methods with its name.</summary>
        public readonly struct Report
        {
            public readonly Moment Moment;
            public readonly Vector3 Point, Velocity;
            public readonly float Strength;
            public readonly bool IsSpecial;

            public Report(Moment moment, Vector3 point, Vector3 velocity, float strength, bool isSpecial)
            {
                Moment = moment;
                Point = point;
                Velocity = velocity;
                Strength = strength;
                IsSpecial = isSpecial;
            }
        }

        /// <summary>Raised for the orangutan of this window only.</summary>
        public event Action<Report> Reported;

        public void Follow(OrangutanController ape) => pose = ape.GetComponent<OrangutanPose>();

        private void Tell(Moment moment, Vector3 point, Vector3 velocity, float strength, bool isSpecial)
        {
            Reported?.Invoke(new Report(moment, point, velocity, strength, isSpecial));
        }

        /// <summary>Shows a moment of the other orangutan. No camera shake: it did not happen to this player.</summary>
        public void Repeat(in Report r, OrangutanPose who)
        {
            bool body = IsOn(r.Moment, Feel.Body), sound = IsOn(r.Moment, Feel.Sound), visual = IsOn(r.Moment, Feel.Visual);
            switch (r.Moment)
            {
                case Moment.Grab:
                    if (body) { who.ReactGrab(r.Velocity); }
                    if (sound) { game.Audio.PlayAt(r.IsSpecial ? config.Grab.OtherSound : config.Grab.Sound, r.Point, config.Grab.Volume, Pitch); }
                    if (visual && r.IsSpecial) { game.Fx.Leaves(r.Point); }
                    else if (visual) { game.Fx.Puff(r.Point, config.Grab.Dust, config.Grab.DustSize); }
                    break;
                case Moment.Release:
                    if (body) { who.ReactRelease(r.Velocity); }
                    if (sound) { game.Audio.PlayAt(r.IsSpecial ? config.Release.OtherSound : config.Release.Sound, r.Point, config.Release.Volume, Pitch); }
                    if (visual) { game.Fx.Fling(r.Point, r.Velocity, config.Release.Dust, config.Release.DustSize); }
                    break;
                case Moment.CartLanding:
                    if (body) { who.ReactCartLanding(); }
                    if (sound) { game.Audio.PlayAt(config.CartLanding.Sound, game.Cart.transform.position, config.CartLanding.Volume, Pitch); }
                    if (visual) { game.Fx.Ring(game.Cart.transform.position + Vector3.up * 0.15f, r.IsSpecial ? config.StuntLandingDust : config.CartLanding.Dust, config.CartLanding.DustSize, 0.9f); }
                    break;
                case Moment.HardLanding:
                    if (body) { who.ReactHardLanding(r.IsSpecial); }
                    if (sound) { game.Audio.PlayAt(config.HardLanding.Sound, r.Point, config.HardLanding.Volume * Mathf.Clamp(r.Strength / 15f, 0.6f, 1f), Pitch); }
                    if (visual) { game.Fx.Ring(r.Point, r.IsSpecial ? config.TumbleDust : config.HardLanding.Dust, config.HardLanding.DustSize, 0.3f); }
                    break;
                case Moment.MissedGrab:
                    if (body) { who.ReactMiss(); }
                    if (sound) { game.Audio.PlayAt(config.MissedGrab.Sound, r.Point, config.MissedGrab.Volume, Pitch); }
                    if (visual) { game.Fx.Puff(r.Point, config.MissedGrab.Dust, config.MissedGrab.DustSize); }
                    break;
                case Moment.CartImpact:     // only the window that moves the cart knows how hard it hit
                    bool isIn = game.Ape.State == ApeState.Cart;
                    if (body && r.IsSpecial) { who.ReactCartImpact(r.Velocity, r.Strength); }
                    if (body && isIn) { pose.ReactCartImpact(r.Velocity, r.Strength); }
                    if (sound) { game.Audio.PlayAt(config.CartImpact.Sound, r.Point, config.CartImpact.Volume * r.Strength, Pitch); }
                    if (visual && isIn && game.ShakeAllowed) { game.Cam.Shake(Mathf.Lerp(config.Shake.x, config.Shake.y, r.Strength)); }
                    else if (visual) { game.Fx.Puff(r.Point, config.CartImpact.Dust, config.CartImpact.DustSize); }
                    game.Noise(r.Point, Mathf.Min(game.Cart.Config.NoiseMax, r.Strength * config.HardestCrash * game.Cart.Config.NoisePerSpeed));
                    break;
                case Moment.Photo:
                    RepeatPhoto(r);
                    break;
            }
        }
    }
}
