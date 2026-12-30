using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Taking a picture: up goes the camera, a red light blinks faster and faster, flash. While it is up, anything that
    /// comes flying, a gust of wind or an orangutan landing next to them knocks it out of their hands.
    /// </summary>
    public class TownspersonPhotos : MonoBehaviour
    {
        [SerializeField] MischiefConfig config;
        [Tooltip("The red light. Blinks while a picture is coming.")]
        [SerializeField] GameObject warning;

        public int Taken { get; private set; }

        readonly Collider[] near = new Collider[12];
        SandboxGame game;
        Townsperson who;
        TownspersonThings things;
        float nextAt;
        readonly List<Flight> flights = new List<Flight>(2);

        /// <summary>How one orangutan has been falling since the camera went up.</summary>
        sealed class Flight
        {
            public IOrangutan Ape;
            public bool WasInAir;
            public float Fall;
        }

        public void Init(SandboxGame g, Townsperson owner)
        {
            game = g;
            who = owner;
            things = GetComponent<TownspersonThings>();
            warning.SetActive(false);
        }

        public void Begin() => Begin(things.Camera);

        internal void Begin(TownspersonThings.Slot camera)
        {
            things.Raise(camera);
            nextAt = Time.time + config.FirstPicture;
            flights.Clear();
        }

        internal void Darken() => warning.SetActive(false);

        public void End()
        {
            things.Lower();
            warning.SetActive(false);
        }

        /// <summary>Out of their hands; the rest is up to whoever knocked it.</summary>
        public void Fumble(Vector3 along)
        {
            if (who.IsMirror) return;
            things.KnockCamera(along);
            warning.SetActive(false);
        }

        /// <summary>Knocks the camera away and has them mourn it.</summary>
        public void Knock(Vector3 along)
        {
            if (things.Up == null || who.IsMirror) return;
            Fumble(along);
            who.React(Reaction.Gasp);
        }

        /// <summary>Something hit them this hard. True when it cost them the camera.</summary>
        public bool Struck(float speed, Vector3 along)
        {
            if (things.Up == null || speed < config.KnockSpeed) return false;
            Knock(along);
            return true;
        }

        public void Wind(Vector3 dir, float k)
        {
            if (k > config.KnockWind) Knock(dir);
        }

        void Update()
        {
            if (game == null || things.Up == null) return;
            float left = nextAt - Time.time;
            warning.SetActive(Mathf.Repeat(Time.time, left < config.Warning ? 0.12f : 0.6f) < (left < config.Warning ? 0.06f : 0.3f));
            if (left > 0f) return;
            nextAt = Time.time + config.PictureEvery;
            Taken++;
            var lens = things.Raised;
            game.Fx.Flash(lens.position + lens.forward * 0.14f, 1f);
            game.Audio.PlayAt("camera_shutter", lens.position, 0.7f);
        }

        void FixedUpdate()
        {
            if (game == null || who.IsMirror || things.Up == null) return;
            var at = things.Raised.position;
            int n = Physics.OverlapSphereNonAlloc(at, config.KnockRadius, near, 1 << Layers.Prop, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var b = near[i].attachedRigidbody;
                if (b == null || b.isKinematic || b.linearVelocity.magnitude < config.KnockSpeed) continue;
                var v = b.linearVelocity;
                b.linearVelocity = v * -0.2f + Vector3.up * 1.5f;
                Knock(v);
                return;
            }
            for (int i = flights.Count - 1; i >= 0; i--) if (!game.IsHere(flights[i].Ape)) flights.RemoveAt(i);
            var all = game.Everyone;
            for (int i = 0; i < all.Count; i++) if (Disturbs(all[i], out var along)) { Knock(along); return; }
        }

        /// <summary>Lands next to them, or comes swinging past. Whoever they look at: every orangutan counts, each with its own fall.</summary>
        bool Disturbs(IOrangutan ape, out Vector3 along)
        {
            var f = FlightOf(ape);
            bool inAir = ape.State == ApeState.Air || ape.State == ApeState.Swing || ape.State == ApeState.Reach;
            var to = who.transform.position + Vector3.up * 0.9f - ape.Centre;
            if (inAir) f.Fall = Mathf.Max(f.WasInAir ? f.Fall : 0f, -ape.Velocity.y);
            bool landed = f.WasInAir && (ape.State == ApeState.Ground || ape.State == ApeState.Flop) && f.Fall > config.KnockFallSpeed;       // stepping off a kerb is no landing
            f.WasInAir = inAir;
            along = landed ? to : ape.Velocity;
            return to.magnitude < config.KnockLanding && (landed || inAir && ape.Velocity.magnitude > config.KnockSwingSpeed);
        }

        Flight FlightOf(IOrangutan ape)
        {
            for (int i = 0; i < flights.Count; i++) if (flights[i].Ape == ape) return flights[i];
            var fresh = new Flight { Ape = ape };
            flights.Add(fresh);
            return fresh;
        }
    }
}
