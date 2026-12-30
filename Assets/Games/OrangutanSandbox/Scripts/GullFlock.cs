using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// What gulls do together: one that is frightened takes its neighbours along, and one at a time goes for food. SandboxLife
    /// runs it; the numbers are in the Gull Config.
    /// </summary>
    public class GullFlock
    {
        const float LookEvery = 0.4f, OpenSky = 14f;

        readonly SandboxGame game;
        readonly Gull[] gulls;
        readonly GullConfig config;
        float lookAt, stealAt, snackAt, lyingFor;
        PropItem candidate;

        /// <summary>True when the flock of another window decides, see Gull.Shared.</summary>
        public bool IsMirror { get; set; }

        /// <summary>The one that is stealing or has something in its beak.</summary>
        public Gull Thief { get; private set; }

        public GullFlock(SandboxGame g, Gull[] all)
        {
            game = g;
            gulls = all;
            if (all.Length == 0) return;
            config = all[0].Config;
            snackAt = Time.time + Random.Range(config.SnackEvery.x, config.SnackEvery.y);
        }

        public void Tick()
        {
            if (gulls.Length == 0 || IsMirror) return;
            foreach (var g in gulls)
            {
                bool low = g.Now == Gull.Mode.Sit || g.Now == Gull.Mode.Eat && g.Perches || g.Now == Gull.Mode.Swoop;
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
                    if (d > config.ThrowScare * config.ThrowScare) continue;
                    if (d < config.HitRadius * config.HitRadius && !(g.Now == Gull.Mode.Burst && g.Loot == null)) { g.Hit(v); Scatter(g, at); }
                    else if (g.Now != Gull.Mode.Burst && g.Now != Gull.Mode.Round) Scatter(g, at);
                }
            }
            if (Time.time < lookAt) return;
            lookAt = Time.time + LookEvery;
            LookForFood();
        }

        /// <summary>Too close for a gull that sits there, or wants to.</summary>
        public bool Danger(Vector3 at, Gull g)
        {
            if (IsMirror) return false;
            var all = game.Everyone;
            for (int i = 0; i < all.Count; i++)
            {
                float near = all[i].Velocity.magnitude > config.RunSpeed ? Mathf.Max(g.Shyness, config.RunScare) : g.Shyness;
                if (g.Now == Gull.Mode.Swoop) near = config.KeepAway;
                if ((all[i].transform.position - at).sqrMagnitude < near * near) return true;
            }
            var cart = game.Cart;
            return cart.Body.linearVelocity.sqrMagnitude > 1f && (cart.transform.position - at).sqrMagnitude < config.CartScare * config.CartScare;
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
                if (g != first && g.Now == Gull.Mode.Sit && (g.transform.position - first.transform.position).sqrMagnitude < config.Panic * config.Panic) g.Fright(from, Random.Range(0.05f, config.PanicDelay));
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
                if (snack == null || who.State != TownState.Idle || (who.transform.position - Nearest(who.transform.position)).sqrMagnitude > config.SnackNearPlayer * config.SnackNearPlayer) continue;
                if (StillFood(snack.Item) && !Physics.Raycast(snack.Position + Vector3.up * 0.3f, Vector3.up, OpenSky, Layers.World, QueryTriggerInteraction.Ignore)) return snack.Item;
            }
            return null;
        }

        /// <summary>Still there for the taking: nobody has it and the orangutan keeps its distance.</summary>
        public bool StillFood(PropItem p)
        {
            if (p == null || (p.Centre - Nearest(p.Centre)).sqrMagnitude < config.KeepAway * config.KeepAway) return false;
            if (p.Belonging != null && p.Belonging.Worn) return p.Belonging.Visible && p.Belonging.Owner.Snack == p.Belonging;
            return !p.Held && !p.Afloat && p.Body.linearVelocity.sqrMagnitude < 0.5f;
        }
    }
}
