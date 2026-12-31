using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OrangutanSandbox;
using OrangutanSandbox.Coop;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Orangutan.Playtest.Tests
{
    /// <summary>
    /// Waving, cheering, sitting down: the other window shows what the orangutan does in the window of its player, and nothing else.
    /// The own orangutan reports the way CoopOrangutan does, packed and unpacked, and a second one shows what arrives.
    /// </summary>
    public sealed class CoopIdleTests : CoopTownFixture
    {
        private const float Soon = 0.3f;            // s; 0.1 of it is the usual delay of everything the other one does
        private const float RestInterval = 0.2f, SendInterval = 1f / 30f;
        private const int StandingBytes = 18;

        private struct Seen
        {
            public IdleAct Act;
            public int Hand;
            public float From, Until;
            public float Down;          // when it was half way down or up, 0 for never

            public override string ToString() => $"{Act} arm {Hand} from {From:0.00} to {Until:0.00}, half way {Down:0.00}";
        }

        private OrangutanPose own, shown;
        private RemoteOrangutan partner;
        private OrangutanSnapshot sent;
        private float sentAt;
        private int reports, extra;
        private readonly List<Seen> did = new List<Seen>(), saw = new List<Seen>();

        private static OrangutanSnapshot Send(in OrangutanSnapshot snapshot, ushort clock, out int bytes)
        {
            using (var writer = new FastBufferWriter(256, Allocator.Temp))
            {
                writer.WriteNetworkSerializable(snapshot);
                bytes = writer.Length;
                writer.Seek(0);
                writer.WriteValueSafe(clock);       // comes first
                writer.Seek(bytes);
                using (var reader = new FastBufferReader(writer, Allocator.Temp))
                {
                    reader.ReadNetworkSerializable(out OrangutanSnapshot received);
                    return received;
                }
            }
        }

        private IEnumerator Open()
        {
            yield return OpenTown();
            Town.Ape.ExternalInput = true;
            own = Town.Ape.GetComponent<OrangutanPose>();
            did.Clear();
            saw.Clear();
            sentAt = -1f;
            reports = extra = 0;
            yield return WaitFor(() => Town.Ape.State == ApeState.Ground);
        }

        private void MakePartner(Vector3 at)
        {
            NetworkObject made = Object.Instantiate(OrangutanPrefab(), at, Quaternion.identity);
            partner = made.GetComponent<RemoteOrangutan>();
            shown = made.GetComponent<OrangutanPose>();
            shown.enabled = partner.enabled = true;
            partner.Begin(Town, 2);
            partner.PassThrough(Town.Ape.GetComponent<CapsuleCollider>());      // it is shown where the own one is
        }

        /// <summary>As CoopOrangutan does: at once when something is new, else five times a second.</summary>
        private void Report(Func<int, bool> isLost = null)
        {
            var now = OrangutanSnapshot.Take(Town.Ape, own, Town.Level, CoopTime.Clock);
            float since = Time.unscaledTime - sentAt;
            bool isNew = !now.ShowsTheSame(sent);
            if (since < SendInterval - Time.unscaledDeltaTime * 0.5f || !isNew && since < RestInterval)
            {
                return;
            }
            extra += isNew && now.Act != IdleAct.None ? 1 : 0;
            sent = now;
            sentAt = Time.unscaledTime;
            if (isLost == null || !isLost(reports++))
            {
                partner.Receive(Send(now, now.Clock, out _));
            }
        }

        private static void Note(List<Seen> list, OrangutanPose pose)
        {
            bool isOn = list.Count > 0 && list[^1].Until < 0f;
            if (isOn && list[^1].Act != pose.Act)
            {
                Seen last = list[^1];
                last.Until = Time.unscaledTime;
                list[^1] = last;
                isOn = false;
            }
            if (!isOn && pose.Act != IdleAct.None)
            {
                list.Add(new Seen { Act = pose.Act, Hand = pose.ActHand, From = Time.unscaledTime, Until = -1f });
            }
            if (list.Count > 0 && list[^1].Down <= 0f && Mathf.Max(pose.Seated, pose.Upright) > 0.5f)
            {
                Seen last = list[^1];
                last.Down = Time.unscaledTime;
                list[^1] = last;
            }
        }

        private IEnumerator Watch(float seconds, Func<bool> done = null, Func<int, bool> isLost = null)
        {
            for (float end = Time.unscaledTime + seconds; Time.unscaledTime < end && (done == null || !done());)
            {
                yield return null;       // without a window the end of a frame never comes
                Report(isLost);
                Note(did, own);
                Note(saw, shown);
            }
        }

        private void AssertSame(float soon)
        {
            string both = "\ndid " + string.Join(", ", did) + "\nsaw " + string.Join(", ", saw);
            Debug.Log("[CoopIdle]" + both);
            CollectionAssert.AreEqual(did.Select(d => d.Act + " " + d.Hand), saw.Select(s => s.Act + " " + s.Hand), both);
            for (int i = 0; i < did.Count; i++)
            {
                Assert.That(saw[i].From - did[i].From, Is.InRange(0f, soon), "starts late: " + did[i].Act + both);
                Assert.That(saw[i].Down - did[i].Down, Is.InRange(-0.05f, soon), "sits down or gets up at another time: " + did[i].Act + both);
                Assert.That(saw[i].Until - did[i].Until, Is.InRange(-0.1f, soon), "ends at another time: " + did[i].Act + both);
            }
        }

        /// <summary>Without drinking, which goes with a can in the hand: CoopDrinkTests.</summary>
        private static IEnumerable<IdleAct> Acts => Enum.GetValues(typeof(IdleAct)).Cast<IdleAct>().Where(a => a != IdleAct.None && a != IdleAct.Drink);

        private IEnumerator PlayAll(IEnumerable<IdleAct> acts, Func<int, bool> isLost)
        {
            int n = 0;
            foreach (IdleAct act in acts)
            {
                yield return Watch(5f, () => own.Act == IdleAct.None && own.Seated <= 0f && own.Upright <= 0f, isLost);
                yield return Watch(0.3f, null, isLost);
                own.Play(act, n++ % 2);
                yield return Watch(15f, () => own.Act != act, isLost);
            }
            yield return Watch(0.6f, () => own.Act != IdleAct.None, isLost);
        }

        [UnityTest]
        public IEnumerator EverythingItDoesIsSeenWithTheSameArmAtTheSameTime()
        {
            yield return Open();
            MakePartner(Town.Ape.transform.position);
            yield return Watch(1f);
            yield return PlayAll(Acts, null);
            Assert.IsTrue(Acts.All(a => did.Any(d => d.Act == a)), "not everything was tried");
            AssertSame(Soon);
            Debug.Log("[CoopIdle] reports because of " + did.Count + " acts: " + extra);
            Assert.LessOrEqual(extra, did.Count * 10, "something is sent every frame");
        }

        [UnityTest]
        public IEnumerator LostReportsDelayAnActButNeverSkipOrRepeatIt()
        {
            yield return Open();
            MakePartner(Town.Ape.transform.position);
            yield return Watch(1f);
            yield return PlayAll(new[] { IdleAct.Wave, IdleAct.Cheer, IdleAct.ScratchSide, IdleAct.Wave }, i => i % 3 != 0);     // two of three are lost
            AssertSame(Soon + 2f * RestInterval);
        }

        [UnityTest]
        public IEnumerator WalkingOffEndsItInBothWindows()
        {
            yield return Open();
            MakePartner(Town.Ape.transform.position);
            foreach (IdleAct act in new[] { IdleAct.Sit, IdleAct.Wave })
            {
                yield return Watch(1f);
                own.Play(act, 0);
                yield return Watch(2.2f);
                Assert.AreEqual(act, shown.Act);
                Assert.Greater(act == IdleAct.Sit ? shown.Seated : shown.Upright, 0.95f);
                Town.Ape.ExternalMove = act == IdleAct.Sit ? Vector3.right : Vector3.left;
                yield return Watch(0.1f + Soon);
                Assert.AreEqual(IdleAct.None, shown.Act, act + " goes on while it walks");
                yield return Watch(0.4f);
                Assert.Less(Mathf.Max(shown.Seated, shown.Upright), 0.01f, "it slides along in the pose of " + act);
                Town.Ape.ExternalMove = Vector3.zero;
                yield return Watch(0.6f);
            }
            AssertSame(Soon);
        }

        /// <summary>
        /// Nothing is sent about it: both windows count how long it has been standing there, and work out the same rounds. What is calculated
        /// in between is told as ever, and holds up the rounds in both.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator BothWindowsShowTheSameScratchAtTheSameMomentWhileItWaits()
        {
            yield return Open();
            MakePartner(Town.Ape.transform.position);
            var scratches = new HashSet<string>();
            foreach (Vector3 way in new[] { Vector3.right, new Vector3(-0.8f, 0f, 0.3f), new Vector3(-0.2f, 0f, -0.7f) })
            {
                Town.Ape.ExternalMove = way;
                yield return Watch(0.8f);
                Assert.IsNull(own.Playing);
                Assert.IsNull(shown.Playing, "it waits while it walks");
                Town.Ape.ExternalMove = Vector3.zero;
                yield return Watch(14f, () => own.Playing != null && shown.Playing != null);
                float apart = 0f;
                int same = 0, other = 0;
                string order = "";
                yield return Watch(45f, () =>
                {
                    ActClip mine = own.Playing, theirs = shown.Playing;
                    if (mine == theirs)
                    {
                        if (mine != null)
                        {
                            float off = Mathf.Abs(own.PlayingAge - shown.PlayingAge);
                            apart = Mathf.Max(apart, mine == own.Clips.Idle ? Mathf.Min(off, mine.Seconds - off) : off);
                            if (mine != own.Clips.Idle && !order.EndsWith(mine.name))
                            {
                                order += " " + mine.name;
                                scratches.Add(mine.name);
                            }
                        }
                        same++;
                    }
                    else
                    {
                        other++;
                    }
                    return false;
                });
                Debug.Log($"[CoopIdle] while it waits: {apart:0.00} s apart, the same in {same} frames and something else in {other};{order}");
                Assert.Less(apart, Soon);
                Assert.Less(other, same * 0.1f);
            }
            Assert.Greater(scratches.Count, 1, "it always does the same");
        }

        [UnityTest]
        public IEnumerator WhoComesLateSeesItSitting()
        {
            yield return Open();
            yield return new WaitForSeconds(0.5f);
            own.Play(IdleAct.Sit, 0);
            yield return new WaitForSeconds(4f);
            Assert.Greater(own.Seated, 0.95f);
            MakePartner(Town.Ape.transform.position);
            yield return Watch(1f, () => partner.State == ApeState.Ground && shown.Act != IdleAct.None);
            Assert.AreEqual(IdleAct.Sit, shown.Act);
            Assert.AreEqual(0, shown.ActHand);
            Assert.AreEqual(1f, shown.Seated, "it sits down again before the eyes of the new one");
            yield return Watch(2.5f);
            Assert.AreEqual(own.ActAge, shown.ActAge, 0.5f, "after a step of the age it is at the same point");
            Assert.Greater(shown.Seated, 0.95f);
            yield return Watch(12f, () => own.Act == IdleAct.None);
            yield return Watch(Soon);
            Assert.AreEqual(IdleAct.None, shown.Act);
            Assert.Less(shown.Seated, 0.01f);
        }

        [UnityTest]
        public IEnumerator ItNeverDoesAnythingByItself()
        {
            yield return Open();
            MakePartner(Town.Ape.transform.position);
            own.enabled = false;            // reports that it stands there and does nothing
            Town.Level.People[0].transform.position = Town.Ape.transform.position + new Vector3(1.5f, 0f, 1f);
            var seen = new HashSet<IdleAct>();
            Time.timeScale = 4f;
            try
            {
                for (int i = 0; i < 4; i++)
                {
                    yield return Watch(3f, () => shown.Act != IdleAct.None && seen.Add(shown.Act));
                    Town.Level.People[0].KnockOver(new Vector3(2f, 1f, 0f));
                    shown.ReactHardLanding(false);
                }
            }
            finally
            {
                Time.timeScale = 1f;
            }
            Assert.IsEmpty(seen.Select(s => s.ToString()).ToArray());
        }

        // Two in one town: the own one greets whoever arrives, and that is its own decision. The other one waits for news from its window.
        [UnityTest]
        public IEnumerator TheOwnOneWavesAtWhoArrivesAndTheOtherOneWaitsForItsWindow()
        {
            yield return Open();
            Vector3 there = Town.Ape.transform.position;
            Vector3 ahead = Quaternion.Euler(0f, Town.Ape.Facing, 0f) * Vector3.forward;
            Town.Ape.Teleport(there + ahead * 3f);
            yield return WaitFor(() => Town.Ape.State == ApeState.Ground);
            yield return new WaitForSeconds(0.3f);
            own.Play(IdleAct.None);
            var standing = OrangutanSnapshot.Take(Town.Ape, own, Town.Level, 0);
            Town.Ape.Teleport(there);
            MakePartner(there + ahead * 3f);
            Town.Join(partner);
            bool hasWaved = false;
            for (float end = Time.time + 12f; Time.time < end && !hasWaved;)
            {
                partner.Receive(Send(standing, CoopTime.Clock, out _));
                yield return new WaitForSeconds(0.1f);
                hasWaved = own.Act == IdleAct.Wave;
                Assert.AreEqual(IdleAct.None, shown.Act);
            }
            Assert.IsTrue(hasWaved, "it does not greet");
            Assert.AreSame(partner.transform, own.Interest);
            Town.Leave(partner);
        }

        [UnityTest]
        public IEnumerator AnActCostsNoBytes()
        {
            yield return Open();
            yield return new WaitForSeconds(0.5f);
            foreach (IdleAct act in Acts)
            {
                for (int hand = 0; hand < 2; hand++)
                {
                    own.Play(act, hand);
                    var got = Send(OrangutanSnapshot.Take(Town.Ape, own, Town.Level, 1), 1, out int bytes);
                    Assert.AreEqual(StandingBytes, bytes);
                    Assert.IsTrue(got.IsValid(Town.Level.Grips.Count));
                    Assert.AreEqual(act, got.Act);
                    Assert.AreEqual(hand, got.ActHand);
                    Assert.AreEqual(0f, got.ActAge);
                    Assert.AreEqual(Town.Ape.Facing, got.Facing, 0.2f);
                    Assert.AreEqual(0f, got.MoveShare);
                    Assert.IsFalse(got.IsHeldBack);
                }
            }
        }
    }
}
