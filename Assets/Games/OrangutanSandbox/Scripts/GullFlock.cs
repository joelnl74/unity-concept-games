using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// What gulls do together: one that is frightened takes its neighbours along, and one at a time goes for food. At
    /// nightfall it sends most of them to a roost, in the morning back. SandboxLife runs it; the numbers are in the Gull Config.
    /// </summary>
    public class GullFlock
    {
        /// <summary>Elbow: two gulls nearer than this would stand in each other, m.</summary>
        const float LookEvery = 0.4f, OpenSky = 14f, Elbow = 0.6f;

        readonly SandboxGame game;
        readonly Gull[] gulls;
        readonly GullRoost[] roosts;
        readonly GullConfig config;
        float lookAt, stealAt, snackAt, lyingFor;
        PropItem candidate;
        bool isNight, started, following;

        /// <summary>True when the flock of another window decides, see Gull.Shared.</summary>
        public bool IsMirror { get; set; }

        /// <summary>The one that is stealing or has something in its beak.</summary>
        public Gull Thief { get; private set; }
        /// <summary>In the order of the scene, so a place in this list names the same roost in every window.</summary>
        public IReadOnlyList<GullRoost> Roosts => roosts;
        /// <summary>Its place in that list, or -1.</summary>
        public int NumberOf(GullRoost roost) => roost == null ? -1 : System.Array.IndexOf(roosts, roost);
        public GullRoost RoostAt(int number) => number >= 0 && number < roosts.Length ? roosts[number] : null;

        public GullFlock(SandboxGame g, Gull[] all, GullRoost[] beds)
        {
            game = g;
            gulls = all;
            roosts = beds;
            if (all.Length == 0) return;
            config = all[0].Config;
            snackAt = Time.time + Random.Range(config.SnackEvery.x, config.SnackEvery.y);
        }

        public void Tick()
        {
            if (gulls.Length == 0) return;
            if (IsMirror) { following = true; return; }
            if (following) TakeOver();
            FollowTheClock();
            foreach (var g in gulls)
            {
                bool low = g.Now == Gull.Mode.Sit || g.Now == Gull.Mode.Sleep || g.Now == Gull.Mode.Eat && g.Perches || g.Now == Gull.Mode.Swoop;
                if (low && Danger(g.transform.position, g)) Scatter(g, Nearest(g.transform.position));
            }
            foreach (var p in game.Level.Props)
            {
                if (p == null || p.Held || p.Body.isKinematic || p.Body.IsSleeping()) continue;
                var v = p.Body.linearVelocity;
                if (v.sqrMagnitude < config.ThrowSpeed * config.ThrowSpeed) continue;
                var at = p.Centre;
                foreach (var g in gulls)
                {
                    float d = (g.transform.position + Vector3.up * 0.25f - at).sqrMagnitude;
                    float near = g.Now == Gull.Mode.Sleep ? config.SleepThrowScare : config.ThrowScare;
                    if (d > near * near) continue;
                    if (d < config.HitRadius * config.HitRadius && !(g.Now == Gull.Mode.Burst && g.Loot == null)) { g.Hit(v); Scatter(g, at); }
                    else if (g.Now != Gull.Mode.Burst && g.Now != Gull.Mode.Round) Scatter(g, at);
                }
            }
            if (Time.time < lookAt) return;
            lookAt = Time.time + LookEvery;
            LookForFood();
        }

        // ------------------------------------------------------------------ night and morning
        /// <summary>Looks at the clock instead of waiting for its event, so a start at night and a jump of the clock need nothing extra.</summary>
        void FollowTheClock()
        {
            bool night = game.Day != null && game.Day.IsNight, first = !started;
            started = true;
            if (night == isNight) return;
            isNight = night;
            if (night) SendToRoost(first);
            else WakeAll();
        }

        void WakeAll()
        {
            foreach (var g in gulls) g.MoveTo(null, Random.Range(config.WakeTime.x, config.WakeTime.y));
        }

        /// <summary>The flock of the host is gone. Whoever sleeps goes on sleeping, and only who still has no roost tonight gets one.</summary>
        void TakeOver()
        {
            following = false;
            started = true;
            isNight = game.Day != null && game.Day.IsNight;
            if (isNight) SendToRoost(false, true);
            else WakeAll();
        }

        /// <summary>
        /// Picks who sleeps tonight and where. The shortest way goes first, so one that lives on a roost stays there. Where one
        /// that stays up has its own place, nobody else goes.
        /// </summary>
        void SendToRoost(bool atOnce, bool keep = false)
        {
            int sleepers = Mathf.Min(Mathf.RoundToInt(gulls.Length * config.NightSleepers), roosts.Length);
            var tired = new List<Gull>(gulls);
            var free = new List<GullRoost>(roosts);
            if (keep)
                foreach (var g in gulls)
                {
                    if (g.Roost == null) continue;
                    tired.Remove(g);
                    free.Remove(g.Roost);
                    sleepers--;
                }
            while (tired.Count > Mathf.Max(0, sleepers))
            {
                int i = Random.Range(0, tired.Count);
                var up = tired[i];
                tired.RemoveAt(i);
                if (up.Perches) free.RemoveAll(r => Near(r.transform.position, up.DayPlace));
            }
            while (tired.Count > 0 && free.Count > 0)
            {
                Gull who = null;
                GullRoost pick = null;
                float best = float.MaxValue;
                foreach (var g in tired)
                    foreach (var r in free)
                    {
                        float d = (r.transform.position - g.transform.position).sqrMagnitude;
                        if (d >= best) continue;
                        best = d;
                        who = g;
                        pick = r;
                    }
                tired.Remove(who);
                free.Remove(pick);
                if (atOnce) who.WakeUpOn(pick);
                else who.MoveTo(pick, Random.Range(config.BedTime.x, config.BedTime.y));
            }
        }

        static bool Near(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < Elbow * Elbow;

        /// <summary>Another gull still sits or sleeps there. Wait for it to leave.</summary>
        public bool IsTaken(Vector3 at, Gull by)
        {
            if (IsMirror) return false;
            foreach (var g in gulls)
                if (g != by && (g.Now == Gull.Mode.Sit || g.Now == Gull.Mode.Sleep || g.Now == Gull.Mode.Eat && g.Perches) && Near(g.transform.position, at)) return true;
            return false;
        }

        /// <summary>Too close for a gull that sits there, or wants to. One that sleeps there minds less.</summary>
        public bool Danger(Vector3 at, Gull g)
        {
            if (IsMirror) return false;
            var all = game.Everyone;
            bool abed = g.Roost != null && g.Now != Gull.Mode.Swoop;
            float walk = abed ? config.SleepScare : g.Shyness, run = Mathf.Max(walk, abed ? config.SleepRunScare : config.RunScare);
            for (int i = 0; i < all.Count; i++)
            {
                float near = all[i].Velocity.magnitude > config.RunSpeed ? run : walk;
                if (g.Now == Gull.Mode.Swoop) near = config.KeepAway;
                if ((all[i].transform.position - at).sqrMagnitude < near * near) return true;
            }
            var cart = game.Cart;
            float cartScare = abed ? config.SleepCartScare : config.CartScare;
            return cart.Body.linearVelocity.sqrMagnitude > 1f && (cart.transform.position - at).sqrMagnitude < cartScare * cartScare;
        }

        /// <summary>The middle of the orangutan nearest to this place; far away when there is none yet.</summary>
        Vector3 Nearest(Vector3 at)
        {
            var ape = game.NearestOrangutan(at);
            return ape != null ? ape.Centre : at + Vector3.up * 1000f;
        }

        /// <summary>This one is off, and whoever sits near it follows.</summary>
        public void Scatter(Gull first, Vector3 from)
        {
            first.Fright(from);
            foreach (var g in gulls)
            {
                if (g == first || g.Now != Gull.Mode.Sit && g.Now != Gull.Mode.Sleep) continue;
                float near = g.Now == Gull.Mode.Sleep ? config.SleepPanic : config.Panic;
                if ((g.transform.position - first.transform.position).sqrMagnitude < near * near) g.Fright(from, Random.Range(0.05f, config.PanicDelay));
            }
        }

        // ------------------------------------------------------------------ stealing
        void LookForFood()
        {
            if (Thief != null)
            {
                if (Thief.Prey != null || Thief.Loot != null) return;
                Thief = null;
                stealAt = Time.time + config.StealAgain;
            }
            if (Time.time < stealAt) return;
            var food = Lying();
            lyingFor = food != null && food == candidate ? lyingFor + LookEvery : 0f;
            candidate = food;
            if (food != null) { if (lyingFor >= config.LyingTime) Send(food); return; }
            if (Time.time < snackAt) return;
            snackAt = Time.time + Random.Range(config.SnackEvery.x, config.SnackEvery.y);
            food = Snack();
            if (food != null) Send(food);
        }

        void Send(PropItem food)
        {
            Gull pick = null;
            float best = config.Range * config.Range;
            foreach (var g in gulls)
            {
                float d = (g.transform.position - food.transform.position).sqrMagnitude;
                if (!g.Free || d >= best) continue;
                best = d;
                pick = g;
            }
            if (pick == null) return;
            Thief = pick;
            pick.Steal(food);
        }

        /// <summary>Food somebody carried off and left on the ground, in the open and near the orangutan.</summary>
        PropItem Lying()
        {
            PropItem pick = null;
            float best = config.NearPlayer * config.NearPlayer;
            foreach (var p in game.Level.Props)
            {
                if (p == null || !p.Definition.Food || !p.Handled || !StillFood(p)) continue;
                float d = (p.Centre - Nearest(p.Centre)).sqrMagnitude;
                if (d >= best || Physics.Raycast(p.Centre + Vector3.up * 0.3f, Vector3.up, OpenSky, Layers.World, QueryTriggerInteraction.Ignore)) continue;
                best = d;
                pick = p;
            }
            return pick;
        }

        PropItem Snack()
        {
            foreach (var who in game.Level.People)
            {
                var snack = who.Things.Snack;
                if (snack == null || who.IsAway || who.State != TownState.Idle || (who.transform.position - Nearest(who.transform.position)).sqrMagnitude > config.SnackNearPlayer * config.SnackNearPlayer) continue;
                if (StillFood(snack.Item) && !Physics.Raycast(snack.Position + Vector3.up * 0.3f, Vector3.up, OpenSky, Layers.World, QueryTriggerInteraction.Ignore)) return snack.Item;
            }
            return null;
        }

        /// <summary>Still there for the taking: nobody has it and the orangutan keeps its distance.</summary>
        public bool StillFood(PropItem p)
        {
            if (p == null || (p.Centre - Nearest(p.Centre)).sqrMagnitude < config.KeepAway * config.KeepAway) return false;
            if (p.Belonging != null && p.Belonging.Worn) return p.Belonging.Visible && p.Belonging.Owner.Snack == p.Belonging && p.Belonging.Owner.isActiveAndEnabled;
            return !p.Held && !p.Afloat && p.Body.linearVelocity.sqrMagnitude < 0.5f;
        }
    }
}
