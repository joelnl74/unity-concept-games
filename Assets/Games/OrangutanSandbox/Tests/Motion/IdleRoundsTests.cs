using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>What the orangutan does while nobody touches anything: in which order, how often, and with what on.</summary>
    public class IdleRoundsTests
    {
        private const float Step = 0.05f;

        private ClimbStage stage;

        private static OrangutanClips Clips => AssetDatabase.LoadAssetAtPath<OrangutanClips>("Assets/Games/OrangutanSandbox/Config/Motion/OrangutanClips.asset");

        [TearDown]
        public void CleanUp()
        {
            stage?.CleanUp();
            stage = null;
        }

        /// <summary>The scratches of the first ten minutes: which, with the other hand or not, from when.</summary>
        private static List<(ActClip clip, bool isOther, float from)> Scratches(int seed, BodyCover covered, out float low, out float up)
        {
            OrangutanClips clips = Clips;
            var rounds = new IdleRounds();
            var found = new List<(ActClip, bool, float)>();
            ActClip before = null;
            low = up = 0f;
            rounds.Begin(seed, clips, covered);
            for (int i = 0; i < 600f / Step; i++)
            {
                ActClip now = rounds.At(i * Step, clips, covered, out float age, out bool isMirrored);
                if (now != null && now != clips.Idle && now != before)
                {
                    Assert.Less(age, Step * 1.01f, "it does not begin at its start");
                    found.Add((now, isMirrored, i * Step));
                }
                low += now == null ? Step : 0f;
                up += now == clips.Idle ? Step : 0f;
                before = now;
            }
            return found;
        }

        [Test]
        public void NeverTheSameTwiceInARowAndEveryEightToTwentySeconds()
        {
            OrangutanClips clips = Clips;
            var firsts = new HashSet<string>();
            int others = 0, all = 0;
            for (int seed = 0; seed < 2048; seed += 64)
            {
                List<(ActClip clip, bool isOther, float from)> found = Scratches(seed, BodyCover.None, out float low, out float up);
                CollectionAssert.AreEqual(found, Scratches(seed, BodyCover.None, out _, out _), "another window shows something else");
                firsts.Add(found[0].clip.name);
                Assert.AreEqual(clips.EverySeconds.x, found[0].from, Step * 1.01f, "the first one");
                for (int i = 1; i < found.Count; i++)
                {
                    Assert.AreNotSame(found[i - 1].clip, found[i].clip, "twice in a row");
                    Assert.That(found[i].from - found[i - 1].from - found[i - 1].clip.Seconds, Is.InRange(clips.EverySeconds.x - Step, clips.EverySeconds.y + Step));
                }
                Assert.AreEqual(clips.IdleMoments.Count, found.Select(f => f.clip).Distinct().Count(), "one of them never comes");
                Assert.AreEqual(clips.StandingShare, up / (low + up), 0.03f);
                others += found.Count(f => f.isOther);
                all += found.Count;
            }
            Assert.AreEqual(clips.OtherHandShare, others / (float)all, 0.08f);
            Assert.AreEqual(clips.IdleMoments.Count, firsts.Count, "it always begins with the same one");
        }

        [Test]
        public void NotThroughAHatOrACape()
        {
            foreach ((BodyCover covered, int left) in new[] { (BodyCover.Crown, 2), (BodyCover.Seat, 2), (BodyCover.Crown | BodyCover.Seat, 1) })
            {
                List<(ActClip clip, bool isOther, float from)> found = Scratches(7, covered, out _, out _);
                Assert.IsFalse(found.Any(f => (f.clip.NotWhenCovered & covered) != 0));
                Assert.AreEqual(left, found.Select(f => f.clip).Distinct().Count());
                Assert.Greater(found.Count, 10);
                for (int i = 1; i < found.Count && left == 1; i++)
                {
                    Assert.Greater(found[i].from - found[i - 1].from, 2f * Clips.EverySeconds.x, "the only one left comes twice in a row");
                }
            }
        }

        /// <summary>As everybody has it: down first, then up, then a scratch, and what was always there still comes in between.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator WaitingForTwoMinutes()
        {
            stage = new ClimbStage();
            yield return stage.Load();
            OrangutanPose pose = stage.Pose;
            yield return stage.Stand(Vector3.zero, 100f);
            yield return ClimbStage.Wait(1.5f);
            Assert.IsNull(pose.Playing, "it begins on all fours");
            Assert.AreEqual(4, pose.Supports);
            var order = new List<string>();
            var acts = new HashSet<IdleAct>();
            float low = 0f, up = 0f;
            for (float began = Time.time; Time.time - began < 120f;)
            {
                yield return null;
                string now = pose.Act != IdleAct.None ? "(" + pose.Act + ")" : pose.Playing != null ? pose.Playing.name : "";
                if (now.Length > 0 && (order.Count == 0 || order[^1] != now))
                {
                    order.Add(now);
                }
                acts.Add(pose.Act);
                low += pose.Supports == 4 ? Time.deltaTime : 0f;
                up += pose.Upright > 0.5f ? Time.deltaTime : 0f;
            }
            Debug.Log("[Clip] two minutes of waiting: on all fours " + low.ToString("0") + " s, on two feet " + up.ToString("0") + " s: " + string.Join(", ", order));
            foreach (ActClip one in pose.Clips.IdleMoments)
            {
                CollectionAssert.Contains(order, one.name);
            }
            Assert.IsFalse(acts.Contains(IdleAct.Scratch), "the calculated scratch comes as well");
            Assert.Greater(acts.Count, 2, "nothing calculated comes any more");
            Assert.Greater(low, 25f);
            Assert.Greater(up, 25f);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheHairGoesAlongAndLiesAsBeforeAfterwards()
        {
            stage = new ClimbStage();
            yield return stage.Load();
            OrangutanPose pose = stage.Pose;
            Transform hair = pose.HeadCrown.transform;
            Quaternion rest = hair.localRotation;
            ActClip onHead = pose.Clips.IdleMoments.First(c => c.Ruffles);
            foreach (bool isBrokenOff in new[] { false, true })
            {
                yield return stage.Stand(Vector3.zero, 0f);
                pose.WaitNow(onHead, isBrokenOff, 0.8f);
                float most = 0f, step = 0f;
                Quaternion before = hair.localRotation;
                yield return ClimbStage.Until(() =>
                {
                    most = Mathf.Max(most, Quaternion.Angle(rest, hair.localRotation));
                    step = Mathf.Max(step, Quaternion.Angle(before, hair.localRotation));
                    before = hair.localRotation;
                    return isBrokenOff && pose.Playing == onHead && pose.PlayingAge > 1.1f;
                }, 1f + onHead.Seconds);
                stage.Ape.ExternalMove = isBrokenOff ? Vector3.forward : Vector3.zero;
                yield return ClimbStage.Wait(0.6f);
                stage.Ape.ExternalMove = Vector3.zero;
                Debug.Log("[Clip] the hair turns " + most.ToString("0.0") + " degrees, at most " + step.ToString("0.0") + " in one frame");
                Assert.That(most, Is.InRange(1f, 4f));
                Assert.Less(step, 2.5f);
                Assert.Less(Quaternion.Angle(rest, hair.localRotation), 0.05f, "it stays ruffled");
            }
        }
    }
}
