using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Clips made by hand, laid over the calculated pose: they can be broken off at any moment without a jump, are the same at every frame
    /// rate and in a mirror, turn no arm once round, and cost no memory per frame. The can at the lips is in DrinkContactTests, everything
    /// that ends a drink in DrinkStopTests.
    /// </summary>
    public class ClipTests
    {
        private const float MostPlace = 0.12f, MostHead = 12f, MostBend = 56f;      // in one frame at 60 a second: m, degrees, degrees; as in DrinkStopTests and LifeTests
        private const float GoneAfter = 0.25f;          // s
        private const float Margin = 1.15f;             // of what the same move does without a clip
        private const float SameAtAnyRate = 3f;         // degrees
        private const float MostLeftOver = 60f, MostRoll = 30f;       // degrees, as in ArmRollTests
        private const int Moments = 10, Ages = 6;
        private const float LooksFirst = 0.8f;          // s on two feet before a scratch
        private const int Chest = 1, UpperArmL = 3, LastArm = 6, HandL = 7, HandR = 8;     // in MotionProbe.Names

        private readonly List<GameObject> made = new List<GameObject>();
        private ClimbStage stage;
        private MotionProbe probe;
        private (float place, float turn, float bend, float gone, string said) last;       // what BreakOff measured

        private OrangutanController Ape => stage.Ape;
        private OrangutanPose Pose => stage.Pose;
        private OrangutanClips Clips => Pose.Clips;

        [TearDown]
        public void CleanUp()
        {
            foreach (GameObject thing in made)
            {
                Object.Destroy(thing);
            }
            made.Clear();
            stage?.CleanUp();
            stage = null;
        }

        private IEnumerator Load(int fps = 60)
        {
            stage = new ClimbStage();
            yield return stage.Load(fps);
            probe = MotionProbe.On(Ape);
            stage.Game.ClipChoice.Drink = stage.Game.ClipChoice.Idle = true;
            Assert.IsNotNull(Clips, "The orangutan has no clips");
        }

        private void TakeCan()
        {
            GameObject can = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Games/OrangutanSandbox/Prefabs/Props/BeerCanLook.prefab"));
            made.Add(can);
            Pose.HoldInHand(can.GetComponent<DrinkCan>());
        }

        /// <summary>Stands still until it is at this moment of this clip.</summary>
        private IEnumerator Play(ActClip clip, float age, Vector3 at = default)
        {
            Pose.HoldInHand(null);
            yield return stage.Stand(at, 0f);
            if (clip == Clips.Drink)
            {
                TakeCan();
                yield return ClimbStage.Wait(0.6f);
                Assert.IsTrue(Pose.Drink());
            }
            else
            {
                yield return Wait(clip, false);
            }
            yield return ClimbStage.Until(() => Pose.Playing == clip && Pose.PlayingAge >= age, 14f);
            Assert.AreSame(clip, Pose.Playing);
        }

        /// <summary>It gets up and does this next: looking round for a while, or a scratch.</summary>
        private IEnumerator Wait(ActClip clip, bool isOtherHand)
        {
            Pose.Play(IdleAct.None);
            Pose.WaitNow(clip == Clips.Idle ? null : clip, isOtherHand, clip == Clips.Idle ? 3f * clip.Seconds : LooksFirst);
            yield return ClimbStage.Until(() => Pose.Playing == Clips.Idle, 1f);
        }

        private IEnumerable<ActClip> All
        {
            get
            {
                yield return Clips.Drink;
                yield return Clips.Idle;
                foreach (ActClip one in Clips.IdleMoments)
                {
                    yield return one;
                }
            }
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator BrokenOffAtAnyMomentNothingJumps()
        {
            yield return Load();
            var wrong = new List<string>();
            var ways = new (string name, Action how)[]
            {
                ("walking", () => Ape.ExternalMove = Vector3.forward),
                ("walking back", () => Ape.ExternalMove = Vector3.back),
                ("jumping", () => Ape.PressTraverse()),
                ("a push", () => Ape.Body.linearVelocity = Vector3.right * 5f),
                ("sitting down", () => Pose.Play(IdleAct.Sit)),
                ("switched off", () => stage.Game.ClipChoice.Drink = stage.Game.ClipChoice.Idle = false),
            };
            // the same without a clip, from all fours and from two feet: that much is not because of the clip
            stage.Game.ClipChoice.Drink = stage.Game.ClipChoice.Idle = false;
            var usual = new Dictionary<string, (float place, float turn, float bend)>();
            foreach ((string name, Action how) in ways)
            {
                (float place, float turn, float bend) most = default;
                foreach (IdleAct act in new[] { IdleAct.None, IdleAct.Scratch, IdleAct.LookOut })
                {
                    yield return stage.Stand(Vector3.zero, 0f);
                    Pose.Play(act);
                    yield return ClimbStage.Wait(1.2f);
                    yield return BreakOff("without a clip: " + act + " by " + name, how);
                    most = (Mathf.Max(most.place, last.place), Mathf.Max(most.turn, last.turn), Mathf.Max(most.bend, last.bend));
                }
                usual[name] = most;
            }
            foreach (ActClip clip in All)
            {
                // a scratch takes a hand far from where it walks: every way at every moment
                int moments = clip == Clips.Drink || clip == Clips.Idle ? Moments : ways.Length * Ages;
                for (int m = 0; m < moments; m++)
                {
                    (string name, Action how) = ways[m % ways.Length];
                    float age = clip.Seconds * (moments == Moments ? (m + 0.5f) / Moments : (m / ways.Length + 0.5f) / Ages);
                    stage.Game.ClipChoice.Drink = stage.Game.ClipChoice.Idle = true;
                    yield return Play(clip, age);
                    string what = clip.name + " at " + age.ToString("0.0") + " s by " + name;
                    yield return BreakOff(what, how);
                    // a drink goes on as it began; what nobody is in a hurry for goes slower
                    bool goesOn = clip == Clips.Drink && (name == "switched off" || name == "sitting down");
                    if (!goesOn && (last.gone < 0f || last.gone > (name == "switched off" || name == "sitting down" ? 0.5f : GoneAfter)))
                    {
                        wrong.Add(what + ": the clip is gone after " + last.gone.ToString("0.00") + " s");
                    }
                    if (last.place > Mathf.Max(MostPlace, usual[name].place * Margin) || last.turn > Mathf.Max(MostHead, usual[name].turn * Margin) || last.bend > Mathf.Max(MostBend, usual[name].bend * Margin))
                    {
                        wrong.Add(what + " jumps: " + last.said);
                    }
                }
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        private IEnumerator BreakOff(string what, Action how)
        {
            float place = 0f, turn = 0f, bend = 0f, gone = -1f, began = Time.time;
            bool isUsual = Pose.ClipShare <= 0f;        // without a clip
            string placeAt = "", bendAt = "", turnAt = "";
            Vector3[] handsWere = { Seen(HandL), Seen(HandR) };
            float[] bentWas = { Bent(0), Bent(1) }, sharesWere = { 1f, 1f };
            Quaternion headWas = Quaternion.Euler(0f, -Ape.Facing, 0f) * HeadTurn();
            how();
            while (Time.time - began < 0.6f)
            {
                yield return null;
                float t = Time.time - began;
                for (int i = 0; i < 2; i++)
                {
                    Vector3 hand = Seen(HandL + i);
                    float bent = Bent(i), moved = (hand - handsWere[i]).magnitude, opened = Mathf.Abs(bent - bentWas[i]);
                    if (moved > place)
                    {
                        place = moved;
                        placeAt = "LR"[i] + " after " + t.ToString("0.00") + " s";
                    }
                    // a frame later, or once nothing of the clip is left in this arm, it is the gait alone: it stretches the arm to land and bends it
                    // while the body turns over it, up to 59 degrees
                    bool isGait = !isUsual && (gone >= 0f && t - gone >= 0.02f || sharesWere[i] < 0.02f && Pose.ClipShareOf(i) < 0.02f);
                    if (opened > bend && !isGait)
                    {
                        bend = opened;
                        bendAt = "LR"[i] + " after " + t.ToString("0.00") + " s";
                    }
                    handsWere[i] = hand;
                    bentWas[i] = bent;
                    sharesWere[i] = Pose.ClipShareOf(i);
                }
                Quaternion head = Quaternion.Euler(0f, -Ape.Facing, 0f) * HeadTurn();
                if (Quaternion.Angle(headWas, head) > turn)
                {
                    turn = Quaternion.Angle(headWas, head);
                    turnAt = "after " + t.ToString("0.00") + " s";
                }
                headWas = head;
                gone = gone < 0f && Pose.ClipShare <= 0f ? t : gone;
            }
            Ape.ExternalMove = Vector3.zero;
            string said = "in one frame a hand moves " + (place * 1000f).ToString("0") + " mm (" + placeAt + "), the head turns " + turn.ToString("0.0") + " (" + turnAt + "), an elbow " + bend.ToString("0") + " degrees (" + bendAt + ")";
            Debug.Log("[Clip] " + what + ": gone after " + gone.ToString("0.00") + " s; " + said);
            last = (place, turn, bend, gone, said);
        }

        private Quaternion HeadTurn() => Quaternion.LookRotation(Pose.HeadSocket.forward, Pose.HeadSocket.up);

        private Vector3 Seen(int part) => Quaternion.Euler(0f, -Ape.Facing, 0f) * (probe.Place(part) - Pose.transform.position);

        private float Bent(int arm) => Vector3.Angle(probe.Place(UpperArmL + arm) - probe.Place(UpperArmL + 2 + arm), probe.Place(HandL + arm) - probe.Place(UpperArmL + 2 + arm));

        [UnityTest, Timeout(900000)]
        public IEnumerator TheSameAtEveryFrameRate()
        {
            var first = new Dictionary<string, List<(float age, Quaternion[] turns)>>();
            var wrong = new List<string>();
            foreach (int fps in new[] { 144, 60, 30 })
            {
                yield return Load(fps);
                foreach (ActClip clip in All)
                {
                    var seen = new List<(float, Quaternion[])>();
                    yield return Play(clip, 0f);
                    while (Pose.Playing == clip && Pose.PlayingAge < clip.Seconds - 0.05f)
                    {
                        if (Pose.ClipShare >= 1f)
                        {
                            var turns = new Quaternion[MotionProbe.Names.Length];
                            for (int i = 0; i < turns.Length; i++)
                            {
                                turns[i] = Quaternion.Inverse(Quaternion.Euler(0f, Ape.Facing, 0f)) * Pose.Visual.rotation * probe.Turn(i);
                            }
                            seen.Add((Pose.PlayingAge, turns));
                        }
                        yield return null;
                    }
                    Assert.Greater(seen.Count, fps);
                    if (fps == 144)
                    {
                        first[clip.name] = seen;
                        continue;
                    }
                    float most = 0f;
                    string mostAt = "";
                    foreach ((float age, Quaternion[] turns) in seen)
                    {
                        (float before, float after, Quaternion[] a, Quaternion[] b) = Around(first[clip.name], age);
                        for (int i = 0; i <= HandR; i++)
                        {
                            float off = Quaternion.Angle(turns[i], Quaternion.Slerp(a[i], b[i], Mathf.InverseLerp(before, after, age)));
                            if (off > most)
                            {
                                most = off;
                                mostAt = MotionProbe.Names[i] + " at " + age.ToString("0.00") + " s";
                            }
                        }
                    }
                    Debug.Log("[Clip] " + clip.name + " at " + fps + " against 144 frames a second: " + most.ToString("0.00") + " degrees, " + mostAt);
                    if (most > SameAtAnyRate)
                    {
                        wrong.Add(clip.name + " at " + fps + ": " + most.ToString("0.0") + " degrees, " + mostAt);
                    }
                }
                stage.CleanUp();
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        private static (float, float, Quaternion[], Quaternion[]) Around(List<(float age, Quaternion[] turns)> all, float age)
        {
            for (int i = 1; i < all.Count; i++)
            {
                if (all[i].age >= age)
                {
                    return (all[i - 1].age, all[i].age, all[i - 1].turns, all[i].turns);
                }
            }
            return (age - 1f, age, all[^1].turns, all[^1].turns);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator NoArmGoesRound()
        {
            yield return Load();
            foreach ((ActClip clip, bool isOtherHand) in All.SelectMany(c => c == Clips.Drink || c == Clips.Idle ? new[] { (c, false) } : new[] { (c, false), (c, true) }))
            {
                yield return Play(clip, 0f);
                yield return clip == Clips.Drink ? null : Wait(clip, isOtherHand);
                var before = new Quaternion[LastArm + 1];
                var rolled = new float[LastArm + 1];
                var ways = new float[LastArm + 1];
                float most = 0f;
                for (int i = UpperArmL; i <= LastArm; i++)
                {
                    before[i] = FromChest(i);
                }
                float seconds = clip == Clips.Drink ? clip.Seconds + 1f : clip == Clips.Idle ? clip.Seconds : LooksFirst + clip.Seconds;
                for (float began = Time.time; Time.time - began < seconds;)
                {
                    yield return null;
                    for (int i = UpperArmL; i <= LastArm; i++)
                    {
                        Quaternion now = FromChest(i), step = now * Quaternion.Inverse(before[i]);
                        step.ToAngleAxis(out float angle, out Vector3 axis);
                        angle = angle > 180f ? angle - 360f : angle;
                        float roll = Mathf.Abs(angle) < 1e-3f ? 0f : angle * Vector3.Dot(axis, now * Vector3.down);
                        rolled[i] += roll;
                        ways[i] += Mathf.Abs(angle);
                        most = Mathf.Max(most, Mathf.Abs(roll));
                        before[i] = now;
                    }
                }
                string what = clip.name + (isOtherHand ? ", other hand" : "");
                for (int i = UpperArmL; i <= LastArm; i++)
                {
                    Debug.Log("[Clip] " + what + ": " + MotionProbe.Names[i] + " turned " + ways[i].ToString("0") + " degrees there and back, rolled " + rolled[i].ToString("0") + " in all");
                    Assert.Less(Mathf.Abs(rolled[i]), MostLeftOver, what + ": " + MotionProbe.Names[i] + " went round");
                }
                Debug.Log("[Clip] " + what + ": rolls at most " + most.ToString("0") + " degrees in one frame");
                Assert.Less(most, MostRoll);
            }
        }

        private Quaternion FromChest(int part) => Quaternion.Inverse(probe.Turn(Chest)) * probe.Turn(part);

        [UnityTest, Timeout(600000)]
        public IEnumerator TheOtherHandDoesTheSameAsInAMirror()
        {
            yield return Load();
            foreach (ActClip clip in Clips.IdleMoments)
            {
                foreach (float share in new[] { 0.3f, 0.55f, 0.75f })
                {
                    float at = clip.Seconds * share;
                    yield return Play(clip, at);
                    Vector3 right = Seen(HandR), left = Seen(HandL);
                    Quaternion bent = probe.Turn(UpperArmL + 1);
                    yield return stage.Stand(Vector3.zero, 0f);
                    yield return Wait(clip, true);
                    yield return ClimbStage.Until(() => Pose.Playing == clip && Pose.PlayingAge >= at, 14f);
                    Vector3 otherRight = Seen(HandR), otherLeft = Seen(HandL);
                    Quaternion otherBent = probe.Turn(UpperArmL);
                    float off = Mathf.Max((new Vector3(-otherRight.x, otherRight.y, otherRight.z) - left).magnitude, (new Vector3(-otherLeft.x, otherLeft.y, otherLeft.z) - right).magnitude);
                    float turned = Quaternion.Angle(bent, new Quaternion(otherBent.x, -otherBent.y, -otherBent.z, otherBent.w));
                    string what = clip.name + " at " + at.ToString("0.0", CultureInfo.InvariantCulture) + " s mirrored: hands " + (off * 1000f).ToString("0.0") + " mm and the upper arm " + turned.ToString("0.0") + " degrees from the mirror image";
                    Debug.Log("[Clip] " + what);
                    Assert.Less(off, 0.02f, what);
                    Assert.Less(turned, 5f, what);
                }
            }
        }

        /// <summary>Hands and knuckles above the ground, both feet on it.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ItStandsOnItsFeetAndNothingGoesIntoTheGround()
        {
            yield return Load();
            foreach (ActClip clip in All)
            {
                yield return Play(clip, clip == Clips.Drink || clip == Clips.Idle ? 0.6f : 0f);
                float lowest = 9f, slip = 0f;
                string lowestAt = "";
                MeshFilter[] hands = Array.FindAll(Pose.GetComponentsInChildren<MeshFilter>(true), m => m.name.StartsWith("Hand"));
                Vector3 left = Pose.Read(Limb.FootL).Drawn, right = Pose.Read(Limb.FootR).Drawn;
                float seconds = clip == Clips.Drink ? 2f : clip.Seconds - 0.05f;
                for (float began = Time.time; Time.time - began < seconds;)
                {
                    yield return null;
                    foreach (MeshFilter hand in hands)
                    {
                        if (hand.GetComponent<Renderer>().enabled && hand.gameObject.activeInHierarchy)
                        {
                            float low = Lowest(hand) - ClimbStage.Far.y;
                            if (low < lowest)
                            {
                                lowest = low;
                                lowestAt = hand.name + " at " + Pose.PlayingAge.ToString("0.00", CultureInfo.InvariantCulture) + " s of " + Pose.Playing.name;
                            }
                        }
                    }
                    slip = Mathf.Max(slip, Mathf.Max((Pose.Read(Limb.FootL).Drawn - left).magnitude, (Pose.Read(Limb.FootR).Drawn - right).magnitude));
                }
                Debug.Log("[Clip] " + clip.name + ": a hand is at least " + (lowest * 1000f).ToString("0") + " mm above the ground (" + lowestAt + "), the feet move " + (slip * 1000f).ToString("0") + " mm");
                Assert.Greater(lowest, 0.005f, lowestAt);
                Assert.Less(slip, 0.03f, "a foot slides");
            }
        }

        private static float Lowest(MeshFilter part)
        {
            float low = float.MaxValue;
            Matrix4x4 toWorld = part.transform.localToWorldMatrix;
            foreach (Vector3 point in part.sharedMesh.vertices)
            {
                low = Mathf.Min(low, toWorld.MultiplyPoint3x4(point).y);
            }
            return low;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator NoGarbage()
        {
            yield return Load();
            using var watch = new GarbageWatch();
            foreach (ActClip clip in Clips.IdleMoments)
            {
                yield return Play(clip, clip.Seconds * 0.5f);        // once through everything
            }
            yield return ClimbStage.Until(() => Pose.Playing == null, 5f);
            Pose.WaitNow(Clips.IdleMoments[^1], true, 7f);
            yield return watch.Run(540);
            Assert.IsNotNull(Pose.Playing);
            Debug.Log("[Clip] garbage while it waits: " + watch.Describe());
            CollectionAssert.IsEmpty(watch.Habits, watch.Describe());
            Assert.Greater(watch.Seen, 0, "this measures nothing");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator SwitchedWhileItRuns()
        {
            yield return Load();
            stage.Game.ClipChoice.Drink = stage.Game.ClipChoice.Idle = null;
            yield return ClimbStage.Until(() => Pose.Playing != null, 14f);
            Assert.AreEqual(Clips.IsIdleClip, Pose.Playing != null, "It does not do what the Orangutan Clips say");
            Assert.IsTrue(Clips.IsIdleClip && Clips.IsDrinkClip, "The clips are what everybody plays with");
            DebugToggleRow row = null;
            foreach (DebugToggleRow one in stage.Game.DebugToggles)
            {
                row = one.Label == ClipChoice.Label ? one : row;
            }
            Assert.IsNotNull(row, "The debug panel has no switches for it");
            foreach (bool isOn in new[] { true, false, true })
            {
                yield return stage.Stand(Vector3.zero, 0f);
                foreach (DebugToggle toggle in row.Toggles)
                {
                    toggle.Set(isOn);
                    Assert.AreEqual(isOn, toggle.Get());
                }
                yield return ClimbStage.Wait(1.5f);
                Assert.IsNull(Pose.Playing, "It first rests on all fours");
                Assert.AreEqual(4, Pose.Supports);
                if (isOn)
                {
                    Pose.WaitNow(null, false, 6f);
                }
                yield return ClimbStage.Wait(1f);
                Assert.AreEqual(isOn, Pose.Playing == Clips.Idle);
                Assert.AreEqual(isOn ? 2 : 4, Pose.Supports);
                TakeCan();
                yield return ClimbStage.Wait(0.5f);
                Assert.IsTrue(Pose.Drink());
                yield return ClimbStage.Wait(0.5f);
                Assert.IsTrue(Pose.IsDrinking);
                Assert.AreEqual(isOn, Pose.Playing == Clips.Drink);
                Pose.StopDrinking();
                Pose.HoldInHand(null);
            }
        }
    }
}
