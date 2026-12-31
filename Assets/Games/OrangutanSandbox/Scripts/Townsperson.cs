using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    public enum TownState { Idle, Notice, React, Recover }
    public enum Reaction
    {
        None, Startled, Dodge, Complain, Film, Tumble, Tidy,
        Look, Wave, StepAside, Nudge, Clutch, Selfie, Applaud,      // TownspersonRemarks
        Gasp, Retrieve, Inspect, Protest, Thank,                    // TownspersonThings
        Pose, HideFace                                              // Townsperson.Photo
    }

    /// <summary>
    /// A pedestrian with eyes and ears. Idle > Notice > React > Recover, and round again.
    /// They only know what they saw or heard, never chase further than a few metres, and always end by putting their corner
    /// of town back in order, which sets up the next joke. Each reaction is one big pose, one turn of the head and one sound.
    /// At night TownNight sends most of them home: they walk to a door, go in when nobody looks and come out in the morning.
    /// This is the brain. The small talk is in TownspersonRemarks, pictures in TownspersonPhotos, what they carry in
    /// TownspersonThings and how it all looks in TownspersonPose.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public partial class Townsperson : MonoBehaviour
    {
        const float SurpriseTime = 2.5f;
        const float BesideGoal = 1.2f;      // m; closer to where they are going they squeeze past whoever stands there

        enum Step { GetUp, Breathe, Choose, Fetch, Lift, Carry, Place, Admire, GoHome }

        [Tooltip("Senses, temper and walking speed.")]
        [SerializeField] TownspersonConfig config;

        [Tooltip("What they carry while tidying up hangs on this.")]
        [SerializeField] Transform hands;

        [Header("The rest of them")]
        [SerializeField] TownspersonPose pose;
        [SerializeField] TownspersonThings things;
        [SerializeField] TownspersonRemarks remarks;
        [SerializeField] TownspersonPhotos photos;

        public TownState State { get; private set; }
        public Reaction Reaction { get; private set; }
        public PropItem Carrying { get; private set; }
        /// <summary>0 is unaware, 1 is certain. Shown in the debug panel.</summary>
        public float Awareness { get; private set; }
        public bool SeesApe { get; private set; }
        public string LastSound { get; private set; }
        public int SoundsPlayed { get; private set; }
        public float StateTime => Time.time - stateAt;
        public float HeadYaw => yaw + pose.HeadYaw;
        public TownspersonConfig Config => config;
        public TownspersonThings Things => things;
        public TownspersonRemarks Remarks => remarks;
        public TownspersonPhotos Photos => photos;
        /// <summary>Tests: stand still and look this way while idle.</summary>
        public float? Posted;

        public bool Tumbling => State == TownState.React && Reaction == Reaction.Tumble;

        // what the other parts of this person need to know, and what they may ask for
        internal Vector3 Look { get => look; set => look = value; }
        internal float Yaw => yaw;
        internal float Stride => stride;
        internal Vector3 WalkVelocity => Flat(body.linearVelocity);
        internal Vector3 DodgeDirection => dodge;
        internal bool Stares => State != TownState.Idle || Awareness > 0.15f;
        internal bool AboutToTidy => State == TownState.Notice && pending == Reaction.Tidy;
        internal bool GettingUp => State == TownState.Recover && step == Step.GetUp;
        internal bool Breathing => State == TownState.Recover && step == Step.Breathe;
        internal bool GoingToFetch => State == TownState.Recover && step == Step.Fetch;
        internal bool Lifting => State == TownState.Recover && step == Step.Lift;
        internal bool Hauling => State == TownState.Recover && step == Step.Carry;
        internal bool Placing => State == TownState.Recover && step == Step.Place;
        internal bool Admiring => State == TownState.Recover && step == Step.Admire;
        /// <summary>On their feet with nothing urgent going on, so they can be nudged or handed something.</summary>
        public bool Approachable => !IsAway && !down && !Tumbling && Reaction != Reaction.Dodge && Carrying == null;

        SandboxGame game;
        IOrangutan watched;
        Rigidbody body;
        Vector3 home, goal;
        float stride, yaw, wait, street;       // street: the way that faces the road from here
        readonly List<PropItem> mine = new List<PropItem>();
        readonly Dictionary<PropItem, float> skipUntil = new Dictionary<PropItem, float>();

        Step step;
        Reaction pending;
        PropItem target;
        Vector3 look, dodge, placeFrom;
        Quaternion placeRot, upFrom;
        float stateAt, stepAt, pendingAt, noticedFrom, lastSeen = -99f, lastHeard = -99f;
        float startleAt = -99f, filmAt = -99f, complainAt = -99f, boredUntil, deafUntil, blownAt = -99f;
        float scanYaw, bestGap, gapAt, movedAt, turnAside, asideUntil, sightBegan = -99f;
        bool down;

        // ------------------------------------------------------------------ setting up
        public void Init(SandboxGame g)
        {
            game = g;
            body = GetComponent<Rigidbody>();
            home = goal = transform.position;
            transform.rotation = Quaternion.identity;       // yaw is kept apart; everyone starts by facing the road
            things.Init(g, this);
            remarks.Init(g, this);
            photos.Init(g, this);
            pose.Init(this);
            var loop = g.Level.Loop;
            yaw = scanYaw = street = YawTo(loop.At(loop.Closest(home, out _)) - home);
            wait = Random.Range(1f, 4f);
        }

        /// <summary>
        /// Everything that lives near their spot, except the chain reactions, which only the debug menu resets.
        /// Read once the level has finished arranging its props.
        /// </summary>
        void Start()
        {
            foreach (var p in game.Level.Props)
                if (p != null && !p.IsBlower && p.Chain == null && p.Belonging == null && !p.IsShopStock && Mathf.Abs(p.Home.y - home.y) < 1.5f && Flat(p.Home - home).magnitude < config.Patch && LivesNearest(p)) mine.Add(p);
        }

        /// <summary>One caretaker per prop, so two people never pull at the same chair.</summary>
        bool LivesNearest(PropItem p)
        {
            foreach (var other in game.Level.People)
                if (other != this && Flat(p.Home - other.home).sqrMagnitude < Flat(p.Home - home).sqrMagnitude) return false;
            return true;
        }

        public bool LooksAfter(PropItem p) => mine.Contains(p);

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        static float YawTo(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;

        // ------------------------------------------------------------------ changing state
        void Enter(TownState s, Reaction r = Reaction.None)
        {
            if (!IsMirror)
            {
                if (things.Up != null && s != TownState.Notice) photos.End();      // a fright takes it out of their hands a moment later
                things.Settle(r);
            }
            State = s;
            Reaction = r;
            stateAt = Time.time;
            pending = Reaction.None;
            pose.Pop();
        }

        void Next(Step s)
        {
            step = s;
            stepAt = Time.time;
            bestGap = float.MaxValue;
            gapAt = Time.time;
            if (State == TownState.Recover) Reaction = s >= Step.Fetch && s <= Step.Admire ? Reaction.Tidy : Reaction.None;
        }

        void Sound(string clip, float volume = 0.85f)
        {
            LastSound = clip;
            SoundsPlayed++;
            game.Audio.PlayAt(clip, transform.position + Vector3.up * 1.4f, volume, 0.06f);
        }

        void Notice(Vector3 at, Reaction then = Reaction.None, float delay = 0f)
        {
            if (State != TownState.Notice)
            {
                Enter(TownState.Notice);
                noticedFrom = Flat(Watched.Centre - transform.position).magnitude;
                if (then == Reaction.None) Sound("voice_hm", 0.6f);
            }
            if (pending != Reaction.Dodge) look = at;
            if (then == Reaction.None || pending == then || pending == Reaction.Dodge) return;     // nothing is more urgent than a cart
            pending = then;
            pendingAt = Time.time + delay;
        }

        internal void React(Reaction r)
        {
            // a fright, a tumble or a dive is more than their grip on a camera can take
            if (things.Up != null && (r == Reaction.Startled || r == Reaction.Tumble || r == Reaction.Dodge)) photos.Fumble(r == Reaction.Tumble ? body.linearVelocity : transform.position - look);
            if (Carrying != null) Drop(Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 2f, 1.5f));
            target = null;
            Enter(TownState.React, r);
            bestGap = float.MaxValue;
            gapAt = Time.time;
            switch (r)
            {
                case Reaction.Startled: startleAt = Time.time; Sound("folk_gasp"); break;
                case Reaction.Dodge: dodge = DodgeWay(); Sound("folk_whoa"); break;
                case Reaction.Complain: complainAt = Time.time; Sound("folk_grumble"); break;
                case Reaction.Film: filmAt = Time.time; Sound("folk_film", 0.7f); photos.Begin(); break;
                case Reaction.Tumble: Sound("folk_boing"); break;
                case Reaction.Selfie: Sound("folk_film", 0.7f); photos.Begin(); break;
                case Reaction.Wave: Sound("folk_hello", 0.8f); break;
                case Reaction.Applaud: Sound("folk_clap", 0.9f); break;
                case Reaction.Gasp: Sound("folk_gasp"); break;
                case Reaction.Protest: Sound("folk_hey"); break;
                case Reaction.Thank: Sound("folk_thanks", 0.8f); break;
                case Reaction.Pose: Sound("folk_hello", 0.6f); break;
                case Reaction.HideFace: Sound("folk_gasp", 0.5f); break;
            }
        }

        /// <summary>Done with it, and on to whatever is out of place.</summary>
        internal void Finish() => Recover();

        /// <summary>That was all. Their eyes follow the orangutan for a while.</summary>
        internal void Calm(float seconds)
        {
            Shrug();
            boredUntil = Time.time + seconds;
        }

        internal void Say(string clip) => Sound(clip);

        /// <summary>A friend pokes them: look at that!</summary>
        public void Nudged(Vector3 at)
        {
            if (State != TownState.Idle) return;
            boredUntil = 0f;
            Awareness = Mathf.Max(Awareness, 0.9f);
            Notice(at);
        }

        void Recover(bool fallen = false)
        {
            boredUntil = Time.time + config.Bored;
            Awareness = 0f;
            Enter(TownState.Recover);
            Next(fallen ? Step.GetUp : Step.Breathe);
        }

        /// <summary>Nothing to react to: carry on, and only follow the orangutan with their eyes for a while.</summary>
        void Shrug()
        {
            boredUntil = Time.time + config.Bored;
            Enter(TownState.Idle);
        }

        /// <summary>Steady enough to be surprised by something new.</summary>
        bool CanBeSurprised => !down && !(State == TownState.React && (Reaction == Reaction.Tumble || Reaction == Reaction.Dodge || Reaction == Reaction.Startled))
                               && Time.time - startleAt > config.StartleAgain;

        // ------------------------------------------------------------------ what happens to them
        public void Scare(Vector3 from)
        {
            if (IsAway) return;
            if (IsMirror) Startled?.Invoke(this, from);
            else if (CanBeSurprised) Notice(from, Reaction.Startled, 0.05f);
        }

        public void Blow(Vector3 dir, float k)
        {
            if (IsMirror || IsAway || Tumbling || down) return;
            blownAt = Time.time;
            photos.Wind(dir, k);
            body.linearVelocity += Vector3.ProjectOnPlane(dir, Vector3.up) * (k * 22f * Time.deltaTime);
            Scare(transform.position - dir * 3f);
            if (k > 0.75f && Random.value < Time.deltaTime * 0.8f) KnockOver(dir * 4f + Vector3.up * 2f);
        }

        /// <summary>A soft, bouncy roll. The only consequence is an untidy pavement.</summary>
        public void KnockOver(Vector3 v)
        {
            if (Tumbling || down || IsAway) return;
            if (IsMirror) FallAhead(v);
            React(Reaction.Tumble);
            down = true;
            v = Vector3.ClampMagnitude(v, config.KnockMax);
            body.constraints = RigidbodyConstraints.None;
            body.linearVelocity = v;
            var way = Flat(v).sqrMagnitude > 0.1f ? Flat(v).normalized : transform.forward;
            body.angularVelocity = Vector3.Cross(Vector3.up, way) * 6f;
            game.Fx.Puff(transform.position + Vector3.up * 0.5f, 7, 0.28f);
            game.OnPersonKnocked();
        }

        void OnCollisionEnter(Collision c)
        {
            if (game == null || c.rigidbody == null || down) return;
            float hit = c.relativeVelocity.magnitude;
            var v = c.rigidbody.linearVelocity;
            int layer = c.gameObject.layer;
            if (layer == Layers.Prop && photos.Struck(hit, -c.relativeVelocity) && !(hit > config.KnockedByProp && c.rigidbody.mass > 2f)) return;
            if (layer == Layers.Cart && hit > config.KnockedByCart) KnockOver(v * 0.8f + Vector3.up * 3.5f);
            else if (layer == Layers.Ape && hit > config.KnockedByApe) KnockOver(v * 0.5f + Vector3.up * 2f);
            else if (layer == Layers.Prop && State == TownState.React && Reaction == Reaction.Dodge) return;      // they dived into it: it falls over, they do not
            else if (layer == Layers.Prop && hit > config.KnockedByProp && c.rigidbody.mass > 2f) KnockOver(v * 0.5f + Vector3.up * 2.5f);
            else if (layer == Layers.Ape || layer == Layers.Prop && hit > config.KnockedByProp) Scare(c.GetContact(0).point);
        }

        /// <summary>A sound that carries this many metres.</summary>
        public void Hear(Vector3 at, float reach)
        {
            float d = (at - transform.position).magnitude;
            if (d > reach || Time.time < deafUntil || down || IsAway) return;
            lastHeard = Time.time;
            if (reach > 5f && d < reach * 0.55f) Scare(at);         // a crash right behind them
            else if (State == TownState.Idle || State == TownState.Notice && pending == Reaction.None) Notice(at);
        }

        // ------------------------------------------------------------------ senses
        internal Vector3 Eye => transform.position + Vector3.up * 1.5f;

        /// <summary>In front of the face, near enough, not overhead, and nothing solid in between.</summary>
        public bool CanSee(Vector3 p)
        {
            var to = p - Eye;
            var flat = Flat(to);
            if (flat.magnitude > config.SightRange || Mathf.Atan2(to.y, flat.magnitude) * Mathf.Rad2Deg > config.LooksUp) return false;
            if (flat.magnitude > 0.4f && Mathf.Abs(Mathf.DeltaAngle(HeadYaw, YawTo(flat))) > config.SightAngle) return false;
            return !Physics.Linecast(Eye, p, Layers.World, QueryTriggerInteraction.Ignore);
        }

        /// <summary>The orangutan they have on their mind: one they can see before one they cannot, and then the nearest.</summary>
        internal IOrangutan Watched
        {
            get
            {
                if (watched == null || !game.IsHere(watched)) watched = game.NearestOrangutan(transform.position) ?? game.Ape;
                return watched;
            }
        }

        /// <summary>Also says whether that one is in sight, so that nobody has to look a second time.</summary>
        bool PickWatched()
        {
            var all = game.Everyone;
            if (all.Count < 2) return Sees(Watched);
            float best = float.MaxValue;
            bool isSeen = false;
            for (int i = 0; i < all.Count; i++)
            {
                bool sees = Sees(all[i]);
                float d = (all[i].Centre - transform.position).magnitude + (sees ? 0f : 1000f);
                if (d >= best) continue;
                best = d;
                watched = all[i];
                isSeen = sees;
            }
            return isSeen;
        }

        bool Sees(IOrangutan ape) => CanSee(ape.Centre) || CanSee(ape.Centre + Vector3.up * 0.45f);

        void Sense(float dt)
        {
            SeesApe = false;
            if (game.Everyone.Count == 0) return;       // a shared town that waits for its players
            bool isSeen = PickWatched();
            var ape = Watched;
            float d = (ape.Centre - transform.position).magnitude;
            SeesApe = isSeen;
            bool steps = ape.State == ApeState.Ground && d < Flat(ape.Velocity).magnitude * config.StepNoise || ape.Blowing && d < config.BlowerNoise;
            if (SeesApe)
            {
                if (Time.time - lastSeen > things.Config.ForgetAfter) sightBegan = Time.time;
                lastSeen = Time.time;
            }
            if (steps) lastHeard = Time.time;
            float rate = SeesApe ? 1f / Mathf.Lerp(0.3f, 1.2f, Mathf.InverseLerp(2f, config.SightRange, d)) : steps ? 1f / 0.45f : -0.5f;
            Awareness = Mathf.Clamp01(Awareness + rate * dt);
        }

        bool CartComing()
        {
            var cart = game.Cart;
            var rel = transform.position - cart.transform.position;
            var v = Flat(cart.Body.linearVelocity);
            if (v.magnitude < 3f || Mathf.Abs(rel.y) > 1.5f) return false;
            float t = Vector3.Dot(Flat(rel), v) / v.sqrMagnitude;
            if (t < 0f || t > 1.1f || (Flat(rel) - v * t).magnitude > 1.35f) return false;
            return rel.magnitude < 3.5f + v.magnitude * 0.35f || CanSee(cart.transform.position + Vector3.up * 0.8f);
        }

        Vector3 DodgeWay()
        {
            var v = Flat(game.Cart.Body.linearVelocity);
            var side = Vector3.Cross(Vector3.up, v.sqrMagnitude > 0.1f ? v.normalized : transform.forward);
            if (Vector3.Dot(side, transform.position - game.Cart.transform.position) < 0f) side = -side;
            return Room(side) || !Room(-side) ? side : -side;
        }

        /// <summary>Space to land in, with ground under it: nobody dives into a shop window or the bay.</summary>
        internal bool Room(Vector3 dir, float far = 2f)
        {
            var from = transform.position + Vector3.up * 0.8f;
            return !Physics.CapsuleCast(transform.position + Vector3.up * 0.42f, transform.position + Vector3.up * 1.2f, 0.22f, dir, out _, far, Layers.World | (1 << Layers.Prop), QueryTriggerInteraction.Ignore)
                   && Physics.Raycast(from + dir * far, Vector3.down, 1.5f, Layers.World, QueryTriggerInteraction.Ignore);
        }

        bool Wronged()
        {
            if (!SeesApe || Time.time - complainAt < config.ComplainAgain) return false;
            var held = Watched.Carried;
            if (held != null) return mine.Contains(held) || things.Owns(held);
            foreach (var p in mine) if (!p.Held && p.Body.linearVelocity.sqrMagnitude > 4f && CanSee(p.Centre)) return true;
            return false;
        }

        // ------------------------------------------------------------------ thinking
        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (IsMirror) { FollowReal(); return; }
            if (transform.position.y < -1.6f) { FallInBay(); return; }
            Sense(dt);
            bool busy = State == TownState.React && (Reaction == Reaction.Tumble || Reaction == Reaction.Dodge) || down;
            if (!busy && pending != Reaction.Dodge && CartComing()) Notice(game.Cart.transform.position, Reaction.Dodge, 0.08f);

            var walk = Vector3.zero;
            float grip = 14f;
            switch (State)
            {
                case TownState.Idle: walk = Idle(dt); break;
                case TownState.Notice: DoNotice(dt); break;
                case TownState.React: walk = DoReact(dt, ref grip); break;
                case TownState.Recover: walk = DoRecover(dt); break;
            }
            if (Tumbling || down) return;
            var v = body.linearVelocity;
            if (Time.time - blownAt < 0.1f) grip = 3f;
            walk = AlongWall(walk, out bool blocked);
            if (blocked || walk.sqrMagnitude < 0.2f || Flat(v).sqrMagnitude > 0.02f) movedAt = Time.time;
            bool held = Time.time - movedAt > 0.3f;        // the edge of a kerb under their feet does that
            var flat = Vector3.MoveTowards(Flat(v), walk, grip * dt);
            body.linearVelocity = new Vector3(flat.x, held || StepUp(walk) ? Mathf.Max(v.y, 1.8f) : v.y, flat.z);
            body.MoveRotation(Quaternion.Euler(0f, yaw, 0f));
            stride += flat.magnitude * dt * 3.4f;
        }

        Vector3 Idle(float dt)
        {
            if (remarks.WantsToApplaud) { React(Reaction.Applaud); return Vector3.zero; }
            var lost = things.Missing();
            if (lost != null) { things.Fetch(lost); return Vector3.zero; }
            if (Awareness > 0.15f)
            {
                if (Time.time > boredUntil || Wronged()) { Notice(Watched.Centre); return Vector3.zero; }
                look = Watched.Centre;
            }
            // something is out of place: an empty spot or the thing itself is enough to see
            foreach (var p in mine)
                if (Misplaced(p) && (CanSee(p.Centre) || CanSee(p.Home + Vector3.up * 0.3f))) { Notice(p.Centre, Reaction.Tidy, 0.7f); return Vector3.zero; }

            if (Posted.HasValue) { yaw = Mathf.MoveTowardsAngle(yaw, Posted.Value, 240f * dt); return Vector3.zero; }
            if (WantsHome) return GoHome(dt);
            if (wait > 0f)
            {
                wait -= dt;
                yaw = Mathf.MoveTowardsAngle(yaw, scanYaw, 120f * dt);
                return Vector3.zero;
            }
            var to = Flat(goal - transform.position);
            if (to.magnitude < 0.5f || Stuck(to.magnitude))
            {
                // stand a while with their back to something, then wander on: that is the player's chance
                goal = home + new Vector3(Random.Range(-config.StrollRange, config.StrollRange), 0f, Random.Range(-0.4f, 0.4f));
                wait = Random.Range(3f, 6f);
                scanYaw = Random.Range(0, 4) * 90f + Random.Range(-20f, 20f);
                bestGap = float.MaxValue;
                return Vector3.zero;
            }
            return Steer(to, config.StrollSpeed, 240f, dt);
        }

        void DoNotice(float dt)
        {
            if (pending == Reaction.None && remarks.WantsToApplaud) { React(Reaction.Applaud); return; }
            if (pending != Reaction.None)
            {
                if (pending == Reaction.Tidy) TurnTo(look, 160f, dt);
                if (Time.time < pendingAt) return;
                if (pending == Reaction.Tidy) { Recover(); Next(Step.Choose); }
                else React(pending);
                return;
            }
            if (SeesApe) look = Watched.Centre;
            if (StateTime > 0.2f) TurnTo(look, 200f, dt);       // the head goes first, the body follows
            if (Awareness >= 1f && SeesApe)
            {
                if (noticedFrom < config.TooClose && Time.time - sightBegan < SurpriseTime && Time.time - startleAt > config.StartleAgain) React(Reaction.Startled);
                else if (Wronged()) React(Reaction.Complain);
                else
                {
                    var remark = remarks.Choose(Time.time - filmAt > config.FilmAgain);
                    if (remark == Reaction.None) { Shrug(); return; }
                    remarks.Begin(remark);
                    React(remark);
                }
            }
            else if (StateTime > 1.4f && Time.time - Mathf.Max(lastSeen, lastHeard) > 0.9f) Shrug();        // must have been the wind
        }

        Vector3 DoReact(float dt, ref float grip)
        {
            float age = StateTime;
            var ape = Watched;
            switch (Reaction)
            {
                case Reaction.Startled:
                    if (age > 1.1f && Time.time - blownAt > 0.3f) Recover();
                    break;
                case Reaction.Dodge:
                    look = game.Cart.transform.position;
                    if (age > 0.95f) Recover();
                    if (age < 0.40f) { grip = 90f; return dodge * config.DodgeSpeed; }
                    grip = 22f;
                    break;
                case Reaction.Complain:
                    if (SeesApe) look = ape.Centre;
                    TurnTo(look, 260f, dt);
                    if (age > 2.4f) Recover();
                    break;
                case Reaction.Film:
                    if (Time.time - lastSeen < 0.5f) look = ape.Centre;
                    TurnTo(look, 220f, dt);
                    if (Wronged()) React(Reaction.Complain);
                    else if (age > 5f || age > 1.5f && Time.time - lastSeen > 1.2f) Recover();
                    break;
                case Reaction.Tumble:
                    if (age > 1.5f && body.linearVelocity.magnitude < 1.2f || age > 4f) { upFrom = body.rotation; Recover(true); }
                    break;
                default:
                    if (IsForLens) return ActForLens(age, dt);
                    if (!TownspersonRemarks.IsRemark(Reaction)) return things.Act(Reaction, age, dt);
                    if (remarks.WantsToApplaud && Reaction != Reaction.Applaud) { React(Reaction.Applaud); break; }
                    if (Wronged()) { React(Reaction.Complain); break; }
                    grip = 20f;
                    return remarks.Act(Reaction, age, dt);
            }
            return Vector3.zero;
        }

        // ------------------------------------------------------------------ recovering: tidy first, then go home
        bool Misplaced(PropItem p) => p.Moved && p.Settled && !p.Afloat && !(skipUntil.TryGetValue(p, out float t) && Time.time < t)
                                      && Mathf.Abs(p.Centre.y - transform.position.y) < 1.7f && Flat(p.Centre - home).magnitude < config.Patch + 8f;

        /// <summary>The next thing of their corner that is out of place.</summary>
        public PropItem NextToTidy()
        {
            PropItem pick = null;
            float best = float.MaxValue;
            foreach (var p in mine)
            {
                if (!Misplaced(p)) continue;
                // from the ground up: furniture before the things that stand on it, the bottom of a stack first. Then whatever is closest
                float score = Flat(p.Centre - transform.position).magnitude + 100f * Mathf.Round(Mathf.Max(0f, p.Home.y - home.y) / 0.3f);
                if (score < best) { best = score; pick = p; }
            }
            return pick;
        }

        Vector3 DoRecover(float dt)
        {
            float age = Time.time - stepAt;
            if (step != Step.GetUp && step != Step.Lift && step != Step.Place && Wronged()) { Notice(Watched.Centre, Reaction.Complain, 0.2f); return Vector3.zero; }
            switch (step)
            {
                case Step.GetUp:
                    float t = Mathf.SmoothStep(0f, 1f, age / 0.7f);
                    body.angularVelocity = Vector3.zero;
                    body.MoveRotation(Quaternion.Slerp(upFrom, Quaternion.Euler(0f, yaw, 0f), t));
                    if (age > 0.7f) { StandUp(transform.position + Vector3.up * 0.02f); Next(Step.Breathe); }
                    break;
                case Step.Breathe:
                    if (age > 0.8f) Next(Step.Choose);
                    break;
                case Step.Choose:
                    var lost = things.Missing();
                    if (lost != null) { things.Fetch(lost); break; }
                    target = NextToTidy();
                    Next(target != null ? Step.Fetch : Step.GoHome);
                    break;
                case Step.Fetch:
                    if (target == null || target.Held || !target.Moved) { Next(Step.Choose); break; }
                    look = target.Centre;
                    var to = Flat(target.Centre - transform.position);
                    if (to.magnitude < 0.6f + target.Reach && target.Settled) { TurnTo(look, 400f, dt); if (Facing(look, 25f) || age > 12f) Lift(); break; }
                    if (Stuck(to.magnitude)) { GiveUp(target); break; }
                    return Steer(to, config.FetchSpeed, 360f, dt);
                case Step.Lift:
                    if (age > 0.4f) Next(Step.Carry);
                    break;
                case Step.Carry:
                    look = Carrying.Home + Vector3.up * 0.4f;
                    var back = Flat(Carrying.Home - transform.position);
                    if (back.magnitude < 0.75f + Carrying.Reach || back.magnitude < 2.2f && Stuck(back.magnitude))
                    {
                        placeFrom = Carrying.transform.position;
                        placeRot = Carrying.transform.rotation;
                        Next(Step.Place);
                        break;
                    }
                    if (Stuck(back.magnitude)) { var p = Carrying; Drop(Vector3.zero); GiveUp(p); break; }
                    return Steer(back, config.CarrySpeed, 300f, dt);
                case Step.Place:
                    look = Carrying.Home + Vector3.up * 0.2f;
                    TurnTo(look, 300f, dt);
                    float done = age / 0.5f;
                    deafUntil = Time.time + 1f;
                    Carrying.PutBack(placeFrom, placeRot, done);
                    if (done < 1f) break;
                    Carrying = null;
                    Next(Step.Admire);
                    break;
                case Step.Admire:
                    if (age > 0.8f) Next(Step.Choose);
                    break;
                case Step.GoHome:
                    var way = Flat(home - transform.position);
                    if (way.magnitude < 0.6f || age > 10f || Stuck(way.magnitude)) { goal = transform.position; wait = 3f; scanYaw = street; Enter(TownState.Idle); break; }
                    look = home + Vector3.up * 1.4f;
                    return Steer(way, config.HomeSpeed, 300f, dt);
            }
            return Vector3.zero;
        }

        void Lift()
        {
            Carrying = target;
            target = null;
            hands.localPosition = CarryPlace(Carrying);
            Carrying.PickUp(hands);
            Sound("folk_hum", 0.75f);
            Next(Step.Lift);
        }

        static Vector3 CarryPlace(PropItem p) => new Vector3(0f, 1.02f, 0.20f + p.Reach);

        void Drop(Vector3 v)
        {
            deafUntil = Time.time + 1.5f;       // not frightened by the clatter they made
            Carrying.Release(hands.position, v);
            Carrying = null;
        }

        void GiveUp(PropItem p)
        {
            skipUntil[p] = Time.time + 20f;
            target = null;
            Next(Step.Choose);
        }

        void StandUp(Vector3 p)
        {
            down = false;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.position = p;
            body.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        void FallInBay()
        {
            game.Fx.Splash(transform.position);
            game.Audio.PlayAt("splash", transform.position, 0.8f);
            if (Carrying != null) Drop(Vector3.zero);
            StandUp(home + Vector3.up * 0.1f);
            Recover();
        }

        // ------------------------------------------------------------------ walking
        internal bool StuckAt(float gap) => Stuck(gap);

        /// <summary>Walks somewhere with everything in the way in mind, except what they are walking to.</summary>
        internal Vector3 WalkTo(Vector3 to, float speed, PropItem goal)
        {
            target = goal;
            var walk = Steer(to, speed, 420f, Time.fixedDeltaTime);
            target = null;
            return walk;
        }

        internal void TurnTo(Vector3 p, float rate, float dt)
        {
            var to = Flat(p - transform.position);
            if (to.sqrMagnitude > 0.05f) yaw = Mathf.MoveTowardsAngle(yaw, YawTo(to), rate * dt);
        }

        bool Facing(Vector3 p, float within) => Mathf.Abs(Mathf.DeltaAngle(yaw, YawTo(p - transform.position))) < within;

        /// <summary>No closer than before for a few seconds.</summary>
        bool Stuck(float gap)
        {
            if (gap < bestGap - 0.25f) { bestGap = gap; gapAt = Time.time; }
            return Time.time - gapAt > 4f;
        }

        Vector3 Steer(Vector3 to, float speed, float turn, float dt)
        {
            float want = YawTo(to);
            // round an orangutan as well, unless they are after it or it stands where they are going
            int others = Reaction == Reaction.Protest || to.magnitude < BesideGoal ? 0 : 1 << Layers.Ape;
            if (!Free(want, to.magnitude, others))
            {
                // keep going round the same side for a moment, or two chairs become a trap
                float side = Time.time < asideUntil && turnAside < 0f ? -1f : 1f, found = 0f;
                for (float a = 30f; a <= 120f && found == 0f; a += 30f)
                    found = Free(want + a * side, 1f, others) ? a * side : Free(want - a * side, 1f, others) ? -a * side : 0f;
                if (found != 0f) { turnAside = found; asideUntil = Time.time + 1.2f; }
                want += found;
            }
            return Walk(want, speed, turn, dt);
        }

        /// <summary>That way, whatever stands there. They turn first and walk once they face it.</summary>
        Vector3 Walk(float want, float speed, float turn, float dt)
        {
            yaw = Mathf.MoveTowardsAngle(yaw, want, turn * dt);
            float off = Mathf.Abs(Mathf.DeltaAngle(yaw, want));
            return Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (speed * Mathf.Clamp01(1.3f - off / 60f));
        }

        bool Free(float dir, float far, int others)
        {
            var d = Quaternion.Euler(0f, dir, 0f) * Vector3.forward;
            var feet = transform.position - d * 0.1f;
            far = Mathf.Min(1f, far);
            // at the waist, and at the ankles for cones and buckets
            if (Physics.SphereCast(feet + Vector3.up * 0.55f, 0.24f, d, out var hit, far, Layers.World | (1 << Layers.Prop) | (1 << Layers.Cart) | others, QueryTriggerInteraction.Ignore) && !IsTarget(hit)) return false;
            if (Physics.SphereCast(feet + Vector3.up * 0.24f, 0.18f, d, out hit, far, 1 << Layers.Prop, QueryTriggerInteraction.Ignore) && !IsTarget(hit)) return false;
            return Physics.Raycast(feet + d * (far + 0.3f) + Vector3.up * 0.8f, Vector3.down, 1.6f, Layers.World, QueryTriggerInteraction.Ignore);     // not off the edge of the quay
        }

        /// <summary>Whoever touches a wall, a bin or somebody else walks along it, but not along an orangutan or what they came for: pressing into it at a slant, the friction would hold them there for good.</summary>
        Vector3 AlongWall(Vector3 walk, out bool blocked)
        {
            const float Radius = 0.2f, Touch = 0.1f;
            var feet = transform.position;
            RaycastHit touched = default;
            blocked = walk.sqrMagnitude > 0.01f && Physics.CapsuleCast(feet + Vector3.up * 0.55f, feet + Vector3.up * 1.4f, Radius, walk, out touched, Touch, Layers.Everything | (1 << Layers.Ape), QueryTriggerInteraction.Ignore);
            if (!blocked || touched.collider.gameObject.layer == Layers.Ape || IsTarget(touched)) return walk;
            var wall = Flat(touched.normal);
            float into = Vector3.Dot(walk, wall.normalized);
            if (wall.sqrMagnitude < 0.3f || into >= 0f) return walk;
            walk -= wall.normalized * into;
            blocked = walk.sqrMagnitude < 0.2f;
            return walk;
        }

        bool IsTarget(RaycastHit hit) => target != null && hit.rigidbody == target.Body;

        /// <summary>A kerb in the way: low enough to step onto, with nothing above it.</summary>
        bool StepUp(Vector3 walk)
        {
            if (walk.sqrMagnitude < 0.2f) return false;
            var d = walk.normalized;
            return Physics.Raycast(transform.position + Vector3.up * 0.04f, d, out var hit, 0.42f, Layers.World, QueryTriggerInteraction.Ignore) && hit.normal.y < 0.5f
                   && !Physics.Raycast(transform.position + Vector3.up * 0.32f, d, 0.5f, Layers.World, QueryTriggerInteraction.Ignore);
        }

        public string Describe()
        {
            if (IsAway) return "Indoors for the night";
            string s = State.ToString() + (Door != null ? IsAtDoor ? ", at the door" : ", going home" : "");
            if (Reaction != Reaction.None) s += " / " + Reaction;
            if (State == TownState.Recover) s += " (" + step + (Carrying != null ? " " + Carrying.Type : target != null ? " " + target.Type : "") + ")";
            int n = 0;
            foreach (var p in mine) if (p.Moved) n++;
            return s + "   Aware " + Mathf.RoundToInt(Awareness * 100f) + "%" + (SeesApe ? " (sees you)" : "") + "   Out of place " + n + " of " + mine.Count;
        }
    }
}
