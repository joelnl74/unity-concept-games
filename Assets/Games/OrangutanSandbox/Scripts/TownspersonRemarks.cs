using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The small things people do when an orangutan walks by: they stare, wave, step aside, nudge a friend, hug their bag or
    /// take a selfie, and applaud a landing they saw. Which one depends on their character and on what the orangutan is
    /// doing, and it is never the same one twice in a row.
    /// </summary>
    public class TownspersonRemarks : MonoBehaviour
    {
        static readonly Reaction[] All = { Reaction.Look, Reaction.Wave, Reaction.StepAside, Reaction.Nudge, Reaction.Clutch, Reaction.Selfie, Reaction.Film };

        [SerializeField] MischiefConfig config;
        [Tooltip("What this person is like.")]
        [SerializeField] TownCharacter character;

        public Reaction Last { get; private set; }
        public Townsperson Friend { get; private set; }
        public TownCharacter Character => character;

        SandboxGame game;
        Townsperson who;
        TownspersonThings things;
        readonly float[] weights = new float[All.Length];
        Vector3 aside, stage;
        Reaction before;
        float applaudAt = -1f;

        public void Init(SandboxGame g, Townsperson owner)
        {
            game = g;
            who = owner;
            things = GetComponent<TownspersonThings>();
            g.StuntLanded += SawLanding;
        }

        void OnDestroy() { if (game != null) game.StuntLanded -= SawLanding; }

        /// <summary>Everything short enough to be interrupted by the next thing that happens.</summary>
        public static bool IsRemark(Reaction r) => r == Reaction.Look || r == Reaction.Wave || r == Reaction.StepAside || r == Reaction.Nudge || r == Reaction.Clutch || r == Reaction.Selfie || r == Reaction.Applaud;

        // ------------------------------------------------------------------ applause
        void SawLanding(Vector3 at)
        {
            var eye = who.transform.position + Vector3.up * 1.5f;
            if (who.IsAway || (at - eye).magnitude > config.ApplaudRange || Physics.Linecast(eye, at + Vector3.up * 1.6f, Layers.World, QueryTriggerInteraction.Ignore)) return;
            stage = at;
            applaudAt = Time.time + Random.Range(0.1f, 0.6f);
        }

        /// <summary>Whether it is time to clap. Forgotten when they were busy.</summary>
        public bool WantsToApplaud
        {
            get
            {
                if (applaudAt < 0f || Time.time < applaudAt) return false;
                bool fresh = Time.time - applaudAt < 1f;
                applaudAt = -1f;
                return fresh;
            }
        }

        // ------------------------------------------------------------------ choosing
        /// <summary>What they do about the orangutan they see. None when nothing fits.</summary>
        public Reaction Choose(bool filmReady)
        {
            var ape = who.Watched;
            var to = ape.Centre - who.transform.position;
            to.y = 0f;
            float d = to.magnitude;
            var v = ape.Velocity;
            v.y = 0f;
            bool still = v.magnitude < config.StandingSpeed, camera = things.Camera != null;
            if (still && filmReady && camera && Last != Reaction.Film) return Pick(Reaction.Film);

            Friend = FindFriend();
            bool comes = v.magnitude > config.StandingSpeed && Vector3.Dot(v.normalized, -to.normalized) > 0.6f && d < config.StepAsideRange && FindRoom(v);
            float sum = 0f;
            for (int i = 0; i < All.Length; i++)
            {
                float w = 0f;
                switch (All[i])
                {
                    case Reaction.Look: w = character.Look; break;
                    case Reaction.Wave: w = d > 2f ? character.Wave : 0f; break;
                    case Reaction.StepAside: w = comes ? character.StepAside * 3f : 0f; break;
                    case Reaction.Nudge: w = Friend != null ? character.Nudge * 2f : 0f; break;
                    case Reaction.Clutch: w = things.Precious != null && d < config.ClutchRange ? character.Clutch : 0f; break;
                    case Reaction.Selfie: w = camera && d > 1.8f ? character.Selfie : 0f; break;
                    case Reaction.Film: w = camera && filmReady ? character.Film : 0f; break;
                }
                if (All[i] == Last) w = 0f;
                else if (All[i] == before) w *= 0.3f;
                weights[i] = w;
                sum += w;
            }
            if (sum <= 0f) return Reaction.None;
            float pick = Random.value * sum;
            for (int i = 0; i < All.Length; i++) if (weights[i] > 0f && (pick -= weights[i]) <= 0f) return Pick(All[i]);
            return Reaction.None;
        }

        Reaction Pick(Reaction r)
        {
            before = Last;
            return Last = r;
        }

        Townsperson FindFriend()
        {
            foreach (var p in game.Level.People)
                if (p != who && p.Approachable && (p.transform.position - who.transform.position).sqrMagnitude < config.FriendRange * config.FriendRange) return p;
            return null;
        }

        /// <summary>Which side to step to: out of the orangutan's way, onto something solid.</summary>
        bool FindRoom(Vector3 v)
        {
            var side = Vector3.Cross(Vector3.up, v.normalized);
            if (Vector3.Dot(side, who.transform.position - who.Watched.Centre) < 0f) side = -side;
            if (!who.Room(side, 1f)) side = -side;
            aside = side;
            return who.Room(side, 1f);
        }

        // ------------------------------------------------------------------ doing it
        public void Begin(Reaction r)
        {
            if (r == Reaction.Nudge && Friend != null) Friend.Nudged(who.Watched.Centre);
        }

        public Vector3 Act(Reaction r, float age, float dt)
        {
            var ape = who.Watched.Centre;
            who.Look = ape;
            float time = r == Reaction.Applaud ? config.ApplaudTime : r == Reaction.Selfie ? config.FirstPicture + 0.9f : config.RemarkTime;
            if (age > time || r == Reaction.Nudge && Friend == null) { who.Calm(config.RemarkAgain); return Vector3.zero; }
            switch (r)
            {
                case Reaction.StepAside:
                    who.TurnTo(ape, 200f, dt);
                    return age < 0.5f ? aside * config.StepAsideSpeed : Vector3.zero;
                case Reaction.Nudge:
                    who.TurnTo(age < 0.8f ? Friend.transform.position : ape, 320f, dt);
                    if (age < 0.8f) who.Look = Friend.transform.position + Vector3.up * 1.4f;
                    break;
                case Reaction.Selfie:
                    who.TurnTo(who.transform.position * 2f - ape, 420f, dt);
                    who.Look = things.Raised.position;
                    break;
                case Reaction.Applaud:
                    who.Look = stage + Vector3.up;
                    who.TurnTo(stage, 260f, dt);
                    break;
                default: who.TurnTo(ape, 120f, dt); break;
            }
            return Vector3.zero;
        }
    }
}
