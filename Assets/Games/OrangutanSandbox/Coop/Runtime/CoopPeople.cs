using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// The townspeople and gulls of a shared town. They think in the host's window, with both orangutans in mind; in the guest's they
    /// repeat what the host reports. When the guest runs into one, that one falls in the guest's window at once and the host is
    /// asked, so nobody is knocked over twice. What they carry and own, and what a gull has in its beak, is told by CoopItems. Somebody
    /// who only stands there is not reported, and a gull only when it does something else.
    /// Who goes home for the night is the host's word too, see CoopNight.
    /// </summary>
    [DefaultExecutionOrder(42)]
    public sealed class CoopPeople : NetworkBehaviour
    {
        private const float StartleAgain = 0.5f;    // s; the host is not asked more often about one person
        private const int DustOfAFall = 7;
        private const float DustSize = 0.28f;

        private struct Shown
        {
            public SnapshotTrack<PersonSnapshot> Track;
            public Handover Handover;
            public bool IsOddSound, IsStarted, WasAhead;
            public TownState State;
            public Reaction Reaction;
        }

        private struct Told
        {
            public GullReport Report;
            public double At;
        }

        [SerializeField] private CoopConfig config;

        private PersonSnapshot[] sent = new PersonSnapshot[0];
        private bool[] isAtRest = new bool[0];
        private Shown[] shown = new Shown[0];
        private float[] startledAt = new float[0];
        private readonly Queue<Told> gullNews = new Queue<Told>();
        private bool[] hasNews = new bool[0];
        private SandboxGame game;
        private CoopNight night;
        private float sinceSent = float.MaxValue, sinceGulls;

        public override void OnNetworkSpawn()
        {
            game = SandboxGame.Instance;
            night = new CoopNight(game.Level.GetComponentInChildren<TownNight>().Sight);
            var people = game.Level.People;
            sent = new PersonSnapshot[people.Count];
            isAtRest = new bool[people.Count];
            if (IsServer)
            {
                hasNews = new bool[game.Life.Gulls.Count];
                foreach (var gull in game.Life.Gulls)
                {
                    gull.Changed += OnGull;
                }
                return;
            }
            shown = new Shown[people.Count];
            startledAt = new float[people.Count];
            for (int i = 0; i < people.Count; i++)
            {
                shown[i].Track = new SnapshotTrack<PersonSnapshot>(CoopTime.Partner);
                people[i].BeginMirror();
                people[i].ShowAway(true, people[i].transform.position);      // until the host has said where they are
                people[i].Bowled += OnBowled;
                people[i].Startled += OnStartled;
            }
            foreach (var gull in game.Life.Gulls)
            {
                gull.BeginMirror();
            }
            ArrivedRpc();
        }

        public override void OnNetworkDespawn()
        {
            if (game == null)
            {
                return;
            }
            foreach (var gull in game.Life.Gulls)
            {
                gull.Changed -= OnGull;
            }
            foreach (var person in game.Level.People)
            {
                person.Bowled -= OnBowled;
                person.Startled -= OnStartled;
            }
            if (!IsServer)
            {
                // nobody thinks for them any more, so they do it themselves again
                foreach (var person in game.Level.People)
                {
                    person.EndMirror();
                }
                foreach (var gull in game.Life.Gulls)
                {
                    gull.EndMirror();
                }
            }
            game = null;
        }

        // ------------------------------------------------------------------ host
        /// <summary>A player stands in the town now and knows nothing about anybody in it.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void ArrivedRpc()
        {
            if (game == null)
            {
                return;
            }
            var batch = new Batch<PersonSnapshot>(CoopTime.Clock);
            for (int i = 0; i < sent.Length; i++)
            {
                sent[i] = PersonSnapshot.Take(i, game.Level.People[i], batch.Clock);
                Add(ref batch, sent[i], true);
            }
            Send(batch, true);
            TellGulls(Which.All);
        }

        private void LateUpdate()
        {
            if (IsSpawned && !IsServer && game != null && !game.IsWaiting && night.IsViewDue(game.Cam.Cam, config.ViewInterval, Time.unscaledDeltaTime, out var view))
            {
                CameraRpc(view);
            }
            if (!IsSpawned || !IsServer || game == null || game.Everyone.Count < 2)
            {
                return;
            }
            TellGulls(Which.News);
            sinceGulls += Time.unscaledDeltaTime;
            if (sinceGulls > config.GullInterval)
            {
                sinceGulls = 0f;
                TellGulls(Which.Flying);
            }
            sinceSent += Time.unscaledDeltaTime;
            if (sinceSent < config.PeopleInterval - Time.unscaledDeltaTime * 0.5f)
            {
                return;
            }
            sinceSent = 0f;
            Tell(true);
            Tell(false);
        }

        /// <summary>First whoever does something new or has come to rest, which must arrive, then whoever just goes on.</summary>
        private void Tell(bool isSure)
        {
            var batch = new Batch<PersonSnapshot>(CoopTime.Clock);
            for (int i = 0; i < sent.Length; i++)
            {
                var now = PersonSnapshot.Take(i, game.Level.People[i], batch.Clock);
                bool isSame = now.ShowsTheSame(sent[i]);
                bool isDue = isSure ? !now.ActsLike(sent[i]) || (isSame && !isAtRest[i]) : !isSame && sent[i].Clock != now.Clock;
                if (!isDue)
                {
                    continue;
                }
                isAtRest[i] = isSame;
                sent[i] = now;
                Add(ref batch, now, isSure);
            }
            Send(batch, isSure);
        }

        /// <summary>A large town needs more than one message.</summary>
        private void Add(ref Batch<PersonSnapshot> batch, in PersonSnapshot one, bool isSure)
        {
            batch.Add(one);
            if (batch.IsFull)
            {
                Send(batch, isSure);
                batch = new Batch<PersonSnapshot>(batch.Clock);
            }
        }

        private void Send(in Batch<PersonSnapshot> batch, bool isSure)
        {
            if (batch.Count == 0)
            {
                return;
            }
            if (isSure)
            {
                PeopleSurelyRpc(batch);
            }
            else
            {
                PeopleRpc(batch);
            }
        }

        private enum Which { News, Flying, All }

        private void OnGull(Gull gull)
        {
            var gulls = game.Life.Gulls;
            for (int i = 0; i < gulls.Count; i++)
            {
                hasNews[i] |= gulls[i] == gull;
            }
        }

        /// <summary>At the end of the frame, when a gull has made up its mind.</summary>
        private void TellGulls(Which which)
        {
            var batch = new Batch<GullReport>(CoopTime.Clock);
            var gulls = game.Life.Gulls;
            for (int i = 0; i < gulls.Count; i++)
            {
                bool isSitting = gulls[i].Now == Gull.Mode.Sit || gulls[i].Now == Gull.Mode.Sleep || (gulls[i].Now == Gull.Mode.Eat && gulls[i].Perches);
                if (which == Which.All || (which == Which.News ? hasNews[i] : !isSitting))
                {
                    batch.Add(new GullReport(i, gulls[i], gulls[i].Prey != null ? game.Level.Props.IndexOf(gulls[i].Prey) : -1, game.Life.Flock.NumberOf(gulls[i].Roost)));
                    hasNews[i] = false;
                }
                if (batch.IsFull)
                {
                    GullsRpc(batch);
                    batch = new Batch<GullReport>(batch.Clock);
                }
            }
            if (batch.Count > 0)
            {
                GullsRpc(batch);
            }
        }

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Everyone)]
        private void CameraRpc(CameraReport report)
        {
            if (game != null)
            {
                night.Hear(report);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void BowledRpc(byte index, Vector3 speed) => Bowl(index, speed);

        /// <summary>The guest ran into somebody. They fall once, also when they lie there already.</summary>
        public void Bowl(int index, Vector3 speed)
        {
            if (game != null && index < game.Level.People.Count)
            {
                game.Level.People[index].KnockOver(speed);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void StartledRpc(byte index, Vector3 from)
        {
            if (game != null && index < game.Level.People.Count)
            {
                game.Level.People[index].Scare(from);
            }
        }

        // ------------------------------------------------------------------ guest
        private void OnBowled(Townsperson person, Vector3 speed) => BowledRpc((byte)game.Level.People.IndexOf(person), speed);

        private void OnStartled(Townsperson person, Vector3 from)
        {
            int i = game.Level.People.IndexOf(person);
            if (Time.time - startledAt[i] < StartleAgain)
            {
                return;
            }
            startledAt[i] = Time.time;
            StartledRpc((byte)i, from);
        }

        [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Server)]
        private void PeopleRpc(Batch<PersonSnapshot> batch) => Receive(batch);

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void PeopleSurelyRpc(Batch<PersonSnapshot> batch) => Receive(batch);

        private void Receive(in Batch<PersonSnapshot> batch)
        {
            if (game == null)
            {
                return;
            }
            double at = CoopTime.Partner.Hear(batch.Clock, CoopTime.Heard);
            for (int i = 0; i < batch.Count; i++)
            {
                if (batch[i].Index < shown.Length)
                {
                    shown[batch[i].Index].Track.AddAt(batch[i], at);
                }
            }
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void GullsRpc(Batch<GullReport> batch)
        {
            if (game == null)
            {
                return;
            }
            double at = CoopTime.Partner.Hear(batch.Clock, CoopTime.Heard);
            for (int i = 0; i < batch.Count; i++)
            {
                if (batch[i].Index < game.Life.Gulls.Count)
                {
                    gullNews.Enqueue(new Told { Report = batch[i], At = at });
                }
            }
        }

        /// <summary>Shown at the same moment as everything else, so that a gull grabs a snack that is still there.</summary>
        private void Update()
        {
            if (game == null || IsServer || gullNews.Count == 0)
            {
                return;
            }
            double shown = CoopTime.Partner.PlayTime(CoopTime.Now, config.InterpolationDelay);
            while (gullNews.Count > 0 && gullNews.Peek().At <= shown)
            {
                var report = gullNews.Dequeue().Report;
                var prey = report.Prey >= 0 && report.Prey < game.Level.Props.Count ? game.Level.Props[report.Prey] : null;
                game.Life.Gulls[report.Index].ShowRoost(game.Life.Flock.RoostAt(report.Roost));
                game.Life.Gulls[report.Index].Follow(report.Mode, report.Position, report.Velocity, prey, report.IsStruck);
            }
        }

        private void FixedUpdate()
        {
            if (game == null || IsServer)
            {
                return;
            }
            double now = CoopTime.NextStep;
            for (int i = 0; i < shown.Length; i++)
            {
                Show(ref shown[i], game.Level.People[i], now);
            }
        }

        private void Show(ref Shown one, Townsperson person, double now)
        {
            if (!one.Track.Sample(now, config.InterpolationDelay, config.MaxExtrapolation, config.JumpDistance, out var from, out var to, out float blend, out var position))
            {
                return;
            }
            var view = from.View;
            bool isFalling = view.State == TownState.React && view.Reaction == Reaction.Tumble;
            if (person.IsAhead && !isFalling)
            {
                one.WasAhead = true;        // fell here a moment before the host heard of it
                return;
            }
            if (!night.Follows(person, from.IsAway, from.Position, !one.IsStarted))
            {
                one.IsStarted = true;
                one.IsOddSound = from.IsOddSound;
                return;
            }
            var rotation = from.IsDown && !to.IsDown ? from.Rotation : Quaternion.Slerp(from.Rotation, to.Rotation, blend);
            if (one.WasAhead)
            {
                one.WasAhead = false;
                one.Handover.Begin(now, person.transform.position, person.transform.rotation, position, rotation, config.HandoverLimit);
            }
            else if (isFalling && (one.State != view.State || one.Reaction != view.Reaction))
            {
                game.Fx.Puff(position + Vector3.up * 0.5f, DustOfAFall, DustSize);
            }
            one.State = view.State;
            one.Reaction = view.Reaction;
            one.Handover.Apply(now, config.HandoverTime, ref position, ref rotation);
            view.Yaw = Mathf.LerpAngle(from.Yaw, to.Yaw, blend);
            person.Show(view, position, rotation);
            if (one.IsStarted && one.IsOddSound != from.IsOddSound && from.Sound != null)
            {
                person.Repeat(from.Sound);
            }
            one.IsStarted = true;
            one.IsOddSound = from.IsOddSound;
        }
    }
}
