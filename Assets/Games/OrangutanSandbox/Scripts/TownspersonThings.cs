using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// What somebody carries and wears, and how they get it back: they gasp, fetch it, stare at the cracks; or run after the
    /// orangutan for a few metres and give up. Whatever stays away is replaced after a while.
    /// </summary>
    public partial class TownspersonThings : MonoBehaviour
    {
        [System.Serializable]
        public class Slot
        {
            public Belonging Item;
            [Tooltip("Where it hangs. Move this in the prefab to change how it is worn.")]
            public Transform Spot;
            [Tooltip("In a pocket until it is used, as a phone is.")]
            public bool Pocket;
            [Tooltip("The hand that holds it: -1 left, 1 right, 0 none.")]
            [Range(-1, 1)] public int Hand;
            [Tooltip("Hangs or stands straight, however the arm moves.")]
            public bool Upright;
            [Tooltip("Shown only while it hangs there, such as the strap of a camera. Can be empty.")]
            [OptionalReference("Most things hang on nothing that shows.")]
            public GameObject With;

            [System.NonSerialized] public float NewOneAt = -1f;       // broken or eaten: when they have another
            [System.NonSerialized] public float SkipUntil;
            /// <summary>On them and in working order.</summary>
            public bool Has => Item.Worn && !Item.Broken && NewOneAt < 0f;
            /// <summary>The spot is the one named Chest. Read once, because reading a name makes garbage.</summary>
            public bool IsOnChest { get; set; }
        }

        const float Arm = 0.62f;

        [SerializeField] MischiefConfig config;
        [Tooltip("The first one is taken first.")]
        [SerializeField] Slot[] slots = new Slot[0];
        [Tooltip("The camera or phone goes here for a picture. The hands follow.")]
        [SerializeField] Transform raised;
        [Tooltip("Where they hold something to look at it closely.")]
        [SerializeField] Transform close;

        public MischiefConfig Config => config;
        public Slot[] Slots => slots;
        public Transform Raised => raised;
        public Transform Close => close;
        /// <summary>What they are after, look at or shout about.</summary>
        public Slot Current { get; private set; }
        /// <summary>Out for a picture.</summary>
        public Slot Up { get; private set; }
        public bool Chasing { get; private set; }
        public bool Fetching => who.Reaction == Reaction.Retrieve && liftAt < 0f;

        SandboxGame game;
        Townsperson who;
        TownspersonPhotos photos;
        Transform thief;
        Vector3 from;
        float chaseAt, gaveUpAt, liftAt, nextCheck;
        bool grumbled;

        public void Init(SandboxGame g, Townsperson owner)
        {
            game = g;
            who = owner;
            photos = owner.Photos;
            foreach (var s in slots) { s.IsOnChest = s.Spot.name == "Chest"; s.Item.Init(g, this); PutOn(s); }
        }

        void PutOn(Slot s)
        {
            s.Item.Wear(s.Spot, !s.Pocket);
            if (s.With != null) s.With.SetActive(true);
            if (Current == s) Current = null;
        }

        internal void Left(Belonging b)
        {
            var s = SlotOf(b);
            if (s.With != null) s.With.SetActive(false);
        }

        public bool Owns(PropItem p) => p != null && p.Belonging != null && p.Belonging.Owner == this;

        Slot SlotOf(Belonging b)
        {
            foreach (var s in slots) if (s.Item == b) return s;
            return null;
        }

        /// <summary>A phone or camera that works.</summary>
        public Slot Camera
        {
            get
            {
                foreach (var s in slots) if (s.Item.Kind == BelongingKind.Camera && s.Has) return s;
                return null;
            }
        }

        /// <summary>Something in their hands or round their neck to hold on to.</summary>
        public Slot Precious
        {
            get
            {
                foreach (var s in slots) if (s.Has && !s.Pocket && s.Item.Kind != BelongingKind.Hat) return s;
                return null;
            }
        }

        /// <summary>A snack a gull would like.</summary>
        public Belonging Snack
        {
            get
            {
                foreach (var s in slots) if (s.Has && s.Item.Item.Definition.Food) return s.Item;
                return null;
            }
        }

        /// <summary>What the orangutan can take from them now: what they hold up first, then the slots in their order.</summary>
        public Belonging Loot
        {
            get
            {
                if (Up != null) return Up.Item;
                foreach (var s in slots) if (s.Item.Worn && s.Item.Visible && s.NewOneAt < 0f) return s.Item;
                return null;
            }
        }

        /// <summary>Everything is on them, broken or not, and no camera is out.</summary>
        public bool HasAll
        {
            get
            {
                foreach (var s in slots) if (!s.Item.Worn) return false;
                return Up == null;
            }
        }

        /// <summary>What was broken or eaten is as good as new.</summary>
        public void Renew()
        {
            foreach (var s in slots) if (s.Item.Worn && s.NewOneAt >= 0f) Replace(s.Item);
        }

        // ------------------------------------------------------------------ pictures
        public void Raise(Slot s)
        {
            Up = s;
            s.Item.Wear(raised, true);
            if (s.With != null) s.With.SetActive(false);
        }

        public void Lower()
        {
            if (Up == null) return;
            var s = Up;
            Up = null;
            PutOn(s);
        }

        /// <summary>The camera flies out of their hands.</summary>
        public void KnockCamera(Vector3 along)
        {
            if (Up == null) return;
            var s = Up;
            Up = null;
            along.y = 0f;
            s.Item.KnockAway(along.normalized * config.KnockAway.x + Vector3.up * config.KnockAway.y);
            Current = s;
        }

        // ------------------------------------------------------------------ taking and giving
        /// <summary>Whom the orangutan can take something from, or give it back to. A prop that lies nearer comes first.</summary>
        public static Townsperson WithinReach(SandboxLevel level, OrangutanController ape)
        {
            var held = ape.Carried;
            if (held != null && held.Belonging == null) return null;
            Townsperson pick = null;
            float best = float.MaxValue;
            foreach (var p in level.People)
            {
                var to = p.transform.position - ape.transform.position;
                if (Mathf.Abs(to.y) > 1.2f || !p.Approachable) continue;
                to.y = 0f;
                float d = to.magnitude;
                bool fits = held != null ? p.Things.Owns(held) && d < p.Things.config.GiveBackReach : d < p.Things.config.SnatchReach && p.Things.Loot != null && p.Reaction != Reaction.Thank;
                if (!fits || d >= best) continue;
                best = d;
                pick = p;
            }
            if (pick == null || held != null || ape.NearProp == null) return pick;
            var prop = ape.NearProp.Centre - ape.transform.position;
            prop.y = 0f;
            return prop.magnitude < best ? null : pick;
        }

        /// <summary>The orangutan, or a gull, takes something off them.</summary>
        public Belonging Snatch(Belonging b, Transform by)
        {
            if (Up != null) GetComponent<TownspersonPhotos>().End();
            if (who.IsMirror) return b;
            Current = SlotOf(b);
            thief = by;
            Chasing = false;
            gaveUpAt = -1f;
            from = who.transform.position;
            who.React(Reaction.Protest);
            return b;
        }

        public void TakeBack(Belonging b)
        {
            Current = SlotOf(b);
            b.Wear(Current.Hand != 0 || b.Kind == BelongingKind.Camera ? close : Current.Spot, true);
            if (!who.IsMirror) who.React(Reaction.Thank);
        }

        /// <summary>Eaten by a gull.</summary>
        public void Consumed(Belonging b)
        {
            var s = SlotOf(b);
            PutOn(s);
            b.Hide();
            s.NewOneAt = Time.time + b.Definition.ReplaceAfter;
        }

        /// <summary>A new one, or the old one that turned up again.</summary>
        public void Replace(Belonging b)
        {
            var s = SlotOf(b);
            if (!b.Worn) game.Fx.Puff(b.Position, 4, 0.12f);
            b.Repair();
            s.NewOneAt = -1f;
            if (s != Up) PutOn(s);
        }

        void FixedUpdate()
        {
            if (game == null || who.IsMirror || Time.time < nextCheck) return;
            nextCheck = Time.time + 0.25f;
            foreach (var s in slots)
            {
                if (s.Item.Worn) { if (s.NewOneAt >= 0f && Time.time > s.NewOneAt && s != Current) Replace(s.Item); }
                else if (!s.Item.Item.Held && !(Current == s && who.Reaction == Reaction.Retrieve) && Time.time - s.Item.LostAt > s.Item.Definition.ReplaceAfter) Replace(s.Item);
            }
        }

        // ------------------------------------------------------------------ getting it back
        /// <summary>Something of theirs lies about within reach.</summary>
        public Slot Missing()
        {
            foreach (var s in slots)
            {
                var p = s.Item.Item;
                if (s.Item.Worn || p.Held || p.Afloat || Time.time < s.SkipUntil) continue;
                var to = p.Centre - who.transform.position;
                if (Mathf.Abs(to.y) < 1.7f && new Vector2(to.x, to.z).magnitude < config.FetchRange) return s;
            }
            return null;
        }

        public void Fetch(Slot s)
        {
            Current = s;
            liftAt = -1f;
            who.React(Reaction.Retrieve);
        }

        /// <summary>Plays the reactions about their things. Returns where they walk.</summary>
        public Vector3 Act(Reaction r, float age, float dt)
        {
            if (Current == null) { who.Finish(); return Vector3.zero; }
            var item = Current.Item;
            switch (r)
            {
                case Reaction.Gasp:
                    who.Look = item.Position;
                    who.TurnTo(who.Look, 200f, dt);
                    if (age > config.GaspTime) Fetch(Current);
                    return Vector3.zero;
                case Reaction.Retrieve: return Retrieve(item, dt);
                case Reaction.Inspect:
                    who.Look = close.position;
                    if (!grumbled && age > config.InspectTime * 0.45f) { grumbled = true; who.Say("folk_grumble"); }
                    if (age < config.InspectTime) return Vector3.zero;
                    Current.NewOneAt = Time.time + item.Definition.ReplaceAfter;
                    PutOn(Current);
                    who.Finish();
                    return Vector3.zero;
                case Reaction.Protest: return Protest(item, age, dt);
                case Reaction.Thank:
                    who.Look = who.Watched.Centre;
                    who.TurnTo(who.Look, 300f, dt);
                    if (age < config.ThankTime) return Vector3.zero;
                    if (item.Broken) StartInspecting();
                    else { PutOn(Current); who.Finish(); }
                    return Vector3.zero;
            }
            return Vector3.zero;
        }

        /// <summary>Interrupted while holding it: away with it.</summary>
        public void Settle(Reaction next)
        {
            if (Current == null || !Current.Item.Worn || next == Reaction.Protest || next == Reaction.Retrieve || next == Reaction.Inspect || next == Reaction.Thank) return;
            if (Current.Item.Broken && Current.NewOneAt < 0f) Current.NewOneAt = Time.time + Current.Item.Definition.ReplaceAfter;
            PutOn(Current);
        }

        void StartInspecting()
        {
            grumbled = false;
            Current.Item.Wear(close, true);
            who.React(Reaction.Inspect);
        }

        Vector3 Retrieve(Belonging item, float dt)
        {
            var p = item.Item;
            if (item.Worn && liftAt < 0f) { who.Finish(); return Vector3.zero; }
            if (liftAt >= 0f)
            {
                if (Time.time - liftAt < 0.45f) return Vector3.zero;
                liftAt = -1f;
                if (item.Broken) StartInspecting();
                else { PutOn(Current); who.Finish(); }
                return Vector3.zero;
            }
            if (p.Held) { Snatched(); return Vector3.zero; }          // the orangutan was faster
            who.Look = p.Centre;
            var to = p.Centre - who.transform.position;
            to.y = 0f;
            if (p.Afloat || Mathf.Abs(p.Centre.y - who.transform.position.y) > 2.2f || who.StuckAt(to.magnitude)) { Current.SkipUntil = Time.time + 20f; who.Finish(); return Vector3.zero; }
            if (to.magnitude > Arm) return who.WalkTo(to, who.Config.FetchSpeed, p);
            if (p.Body.linearVelocity.sqrMagnitude > 1f) return Vector3.zero;
            item.Wear(close, true);
            liftAt = Time.time;
            return Vector3.zero;
        }

        void Snatched()
        {
            foreach (var ape in game.Everyone)
            {
                if (!Current.Item.transform.IsChildOf(ape.transform)) continue;
                Snatch(Current.Item, ape.transform);
                return;
            }
            who.Finish();
        }

        Vector3 Protest(Belonging item, float age, float dt)
        {
            if (thief == null) { who.Finish(); return Vector3.zero; }       // the other player left the town
            who.Look = thief.position + Vector3.up * 0.5f;
            if (!item.Item.Held && !item.Worn && age > config.ProtestTime && Missing() == Current) { Fetch(Current); return Vector3.zero; }
            if (gaveUpAt >= 0f)
            {
                who.TurnTo(who.Look, 300f, dt);
                if (Time.time - gaveUpAt > config.GiveUpTime) who.Finish();
                return Vector3.zero;
            }
            if (age < config.ProtestTime) { who.TurnTo(who.Look, 420f, dt); return Vector3.zero; }
            if (!Chasing) { Chasing = true; chaseAt = Time.time; }
            var to = thief.position - who.transform.position;
            float up = to.y;
            to.y = 0f;
            if ((who.transform.position - from).magnitude > config.ChaseDistance || Time.time - chaseAt > config.ChaseTime || up > 2f || !item.Item.Held || who.StuckAt(to.magnitude))
            {
                Chasing = false;
                gaveUpAt = Time.time;
                who.Say("folk_grumble");
                return Vector3.zero;
            }
            if (to.magnitude < 1.1f) { who.TurnTo(who.Look, 420f, dt); return Vector3.zero; }
            return who.WalkTo(to, config.ChaseSpeed, null);
        }
        public bool GaveUp => who.Reaction == Reaction.Protest && gaveUpAt >= 0f;
    }
}
