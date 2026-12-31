using System;
using System.Collections.Generic;
using ConceptGames;
using UnityEngine;

namespace OrangutanSandbox
{
    public enum Moment { Grab, Release, CartLanding, HardLanding, MissedGrab, CartImpact, Photo }
    public enum Feel { Body, Sound, Visual }

    /// <summary>
    /// Game feel for the key moments. Each has one short body reaction, one sound with a slightly random pitch and one
    /// particle burst or camera shake, and each of those can be switched off in the debug panel. Everything here is
    /// fire-and-forget: the controller reports what happened and never waits for, or asks about, any of it.
    /// </summary>
    public partial class SandboxFeedback : MonoBehaviour
    {
        [SerializeField] FeedbackConfig config;

        float Pitch => config.PitchVariation;

        static readonly string[] Names = { "Grab", "Release", "Land in cart", "Hard landing", "Missed grab", "Cart impact", "Photo" };
        static readonly string[] Visuals = { "Dust", "Dust", "Dust", "Dust", "Dust", "Shake", "Flash" };

        /// <summary>
        /// One of the moments happened, at this speed in m/s. Landing in the cart gives 1 when it completes the stunt and
        /// otherwise 0. A crash counts only with the player at the wheel.
        /// </summary>
        public event Action<Moment, float> Happened;

        /// <summary>The feet are on something again after a jump or fall, at this speed in m/s. Raised for soft landings too.</summary>
        public event Action<float> Landed;

        /// <summary>A loose coin (false) or something bigger that pays (true), for the controller. Not told to the other player.</summary>
        public event Action<bool> Rewarded;

        SandboxGame game;
        OrangutanPose pose;
        readonly bool[,] on = new bool[Names.Length, 3];
        readonly int[,] played = new int[Names.Length, 3];
        List<DebugToggleRow> rows;

        public void Init(SandboxGame g)
        {
            game = g;
            pose = g.Ape.GetComponent<OrangutanPose>();
            for (int m = 0; m < Names.Length; m++) for (int f = 0; f < 3; f++) on[m, f] = true;
        }

        public bool IsOn(Moment m, Feel f) => on[(int)m, (int)f];
        public void Set(Moment m, Feel f, bool value) => on[(int)m, (int)f] = value;
        /// <summary>How often an effect has played, for the tests.</summary>
        public int Played(Moment m, Feel f) => played[(int)m, (int)f];

        bool Use(Moment m, Feel f)
        {
            if (!IsOn(m, f)) return false;
            played[(int)m, (int)f]++;
            return true;
        }

        // ------------------------------------------------------------------ the moments
        public void Touchdown(float impact) => Landed?.Invoke(impact);

        public void Grab(Vector3 hand, Vector3 velocity, bool branch)
        {
            Happened?.Invoke(Moment.Grab, velocity.magnitude);
            Tell(Moment.Grab, hand, velocity, 0f, branch);
            if (Use(Moment.Grab, Feel.Body)) pose.ReactGrab(velocity);
            if (Use(Moment.Grab, Feel.Sound)) game.Audio.Play(branch ? config.Grab.OtherSound : config.Grab.Sound, config.Grab.Volume, Pitch);
            if (Use(Moment.Grab, Feel.Visual)) { if (branch) game.Fx.Leaves(hand); else game.Fx.Puff(hand, config.Grab.Dust, config.Grab.DustSize); }
        }

        /// <summary>A well-timed release gets the bigger whoosh.</summary>
        public void Release(Vector3 hand, Vector3 velocity, bool wellTimed)
        {
            Happened?.Invoke(Moment.Release, velocity.magnitude);
            Tell(Moment.Release, hand, velocity, 0f, wellTimed);
            if (Use(Moment.Release, Feel.Body)) pose.ReactRelease(velocity);
            if (Use(Moment.Release, Feel.Sound)) game.Audio.Play(wellTimed ? config.Release.OtherSound : config.Release.Sound, config.Release.Volume, Pitch);
            if (Use(Moment.Release, Feel.Visual)) game.Fx.Fling(hand, velocity, config.Release.Dust, config.Release.DustSize);
        }

        public void CartLanding(bool stunt)
        {
            Happened?.Invoke(Moment.CartLanding, stunt ? 1f : 0f);
            Tell(Moment.CartLanding, game.Cart.transform.position, Vector3.zero, 0f, stunt);
            if (Use(Moment.CartLanding, Feel.Body)) pose.ReactCartLanding();
            if (Use(Moment.CartLanding, Feel.Sound)) game.Audio.PlayAt(config.CartLanding.Sound, game.Cart.transform.position, config.CartLanding.Volume, Pitch);
            if (Use(Moment.CartLanding, Feel.Visual)) game.Fx.Ring(game.Cart.transform.position + Vector3.up * 0.15f, stunt ? config.StuntLandingDust : config.CartLanding.Dust, config.CartLanding.DustSize, 0.9f);
        }

        public void HardLanding(Vector3 ground, float impact, bool tumble)
        {
            Happened?.Invoke(Moment.HardLanding, impact);
            Tell(Moment.HardLanding, ground, Vector3.zero, impact, tumble);
            if (Use(Moment.HardLanding, Feel.Body)) pose.ReactHardLanding(tumble);
            if (Use(Moment.HardLanding, Feel.Sound)) game.Audio.PlayAt(config.HardLanding.Sound, ground, config.HardLanding.Volume * Mathf.Clamp(impact / 15f, 0.6f, 1f), Pitch);
            if (Use(Moment.HardLanding, Feel.Visual)) game.Fx.Ring(ground, tumble ? config.TumbleDust : config.HardLanding.Dust, config.HardLanding.DustSize, 0.3f);
        }

        public void MissedGrab(Vector3 hand)
        {
            Happened?.Invoke(Moment.MissedGrab, 0f);
            Tell(Moment.MissedGrab, hand, Vector3.zero, 0f, false);
            if (Use(Moment.MissedGrab, Feel.Body)) pose.ReactMiss();
            if (Use(Moment.MissedGrab, Feel.Sound)) game.Audio.Play(config.MissedGrab.Sound, config.MissedGrab.Volume, Pitch);
            if (Use(Moment.MissedGrab, Feel.Visual)) game.Fx.Puff(hand, config.MissedGrab.Dust, config.MissedGrab.DustSize);
        }

        /// <summary>Shakes the camera for the driver. An empty cart, or a player who turned shake off, gets dust instead.</summary>
        public void CartImpact(Vector3 point, Vector3 thrown, float speed, bool driving)
        {
            float hard = Mathf.Clamp01(speed / config.HardestCrash);
            if (driving) Happened?.Invoke(Moment.CartImpact, speed);
            Tell(Moment.CartImpact, point, thrown, hard, driving);
            if (driving && Use(Moment.CartImpact, Feel.Body)) pose.ReactCartImpact(thrown, hard);
            if (Use(Moment.CartImpact, Feel.Sound)) game.Audio.PlayAt(config.CartImpact.Sound, point, config.CartImpact.Volume * hard, Pitch);
            if (!Use(Moment.CartImpact, Feel.Visual)) return;
            if (driving && game.ShakeAllowed) game.Cam.Shake(Mathf.Lerp(config.Shake.x, config.Shake.y, hard));
            else game.Fx.Puff(point, config.CartImpact.Dust, config.CartImpact.DustSize);
        }

        /// <summary>A loose coin was taken. step counts the coins of one trail in a row, from 0: each sounds a little higher.</summary>
        public void Coin(Vector3 at, int step)
        {
            int note = config.CoinNotes.Length == 0 ? 0 : config.CoinNotes[Mathf.Min(step, config.CoinNotes.Length - 1)];
            game.Audio.PlayNote(config.CoinSound, config.CoinVolume, Mathf.Pow(2f, note / 12f));
            game.Fx.Coin(at, 1f);
            Rewarded?.Invoke(false);
        }

        /// <summary>The other player took a loose coin for both. It is heard over there, and nothing shakes here.</summary>
        public void CoinOfFriend(Vector3 at)
        {
            game.Audio.PlayAt(config.CoinSound, at, config.CoinVolume, Pitch);
            game.Fx.Coin(at, 1f);
        }

        /// <summary>Something that pays more than a coin. The wallet makes the sound.</summary>
        public void Reward(Vector3 at)
        {
            game.Fx.Coin(at, 2f);
            Rewarded?.Invoke(true);
        }

        /// <summary>It wanted to climb, but what it carries takes both hands.</summary>
        public void TooHeavy()
        {
            pose.ReactTooHeavy();
            game.Audio.Play(config.MissedGrab.Sound, config.MissedGrab.Volume * 0.6f, Pitch);
        }

        // ------------------------------------------------------------------ debug panel
        public IReadOnlyList<DebugToggleRow> Rows => rows ??= BuildRows();

        List<DebugToggleRow> BuildRows()
        {
            var list = new List<DebugToggleRow>();
            foreach (Moment m in Enum.GetValues(typeof(Moment)))
            {
                DebugToggle Switch(string label, Feel f) => new DebugToggle(label, () => IsOn(m, f), v => Set(m, f, v));
                list.Add(new DebugToggleRow(Names[(int)m], Switch("Body", Feel.Body), Switch("Sound", Feel.Sound), Switch(Visuals[(int)m], Feel.Visual)));
            }
            return list;
        }
    }
}
