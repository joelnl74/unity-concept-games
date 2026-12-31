using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>What the orangutan does by itself: idle moves, noticing people and food, and playful jumps. It never gets in the player's way.</summary>
    public class LifeTests
    {
        private const float AllowedSnap = 38f, AllowedSnapInterrupted = 56f;      // degrees a frame at an elbow or knee, as in GroundGaitTests
        private const string CanPath = "Assets/Games/OrangutanSandbox/Prefabs/Props/BeerCanLook.prefab";
        private static readonly Vector3 Far = new Vector3(600f, 20f, 600f);
        private static readonly string[] Upper = { "UpperArmL", "UpperArmR", "ThighL", "ThighR" }, Middle = { "ForearmL", "ForearmR", "ShinL", "ShinR" }, End = { "HandL", "HandR", "FootL", "FootR" };

        private static readonly System.Reflection.MethodInfo facing = typeof(OrangutanController).GetProperty("Facing").GetSetMethod(true);

        private readonly List<Object> made = new List<Object>();
        private readonly float[] last = new float[4];
        private SandboxGame game;
        private OrangutanController ape;
        private OrangutanPose pose;
        private Transform[] upper, middle, end;
        private float worst;
        private string worstAt;

        [TearDown]
        public void CleanUp()
        {
            Time.captureFramerate = 0;
            foreach (Object thing in made.Where(m => m != null))
            {
                Object.Destroy(thing);
            }
            made.Clear();
        }

        private IEnumerator Load(int fps = 60)
        {
            yield return StyleCapture.Load(fps);
            game = SandboxGame.Instance;
            game.Level.Area.enabled = false;        // it would fetch the orangutan back
            ape = game.Ape;
            pose = ape.GetComponent<OrangutanPose>();
            Transform[] parts = pose.GetComponentsInChildren<Transform>(true);
            Transform[] Find(string[] names) => names.Select(n => parts.First(p => p.name == n)).ToArray();
            upper = Find(Upper);
            middle = Find(Middle);
            end = Find(End);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = Far + Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(160f, 1f, 160f);
            made.Add(floor);
            yield return Stand(Far);
        }

        private IEnumerator Stand(Vector3 at)
        {
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(at + Vector3.up * 0.05f);
            game.Cam.Snap();
            yield return StyleCapture.Wait(0.8f);
            ResetWatch();
        }

        /// <summary>Drinking is the one move that needs something: a full can.</summary>
        private void HoldFor(IdleAct act)
        {
            if (act != IdleAct.Drink)
            {
                pose.HoldInHand(null);
                return;
            }
            GameObject can = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CanPath));
            made.Add(can);
            pose.HoldInHand(can.GetComponent<DrinkCan>());
        }

        private void ResetWatch()
        {
            worst = 0f;
            worstAt = "";
            for (int i = 0; i < 4; i++)
            {
                last[i] = float.NaN;
            }
        }

        /// <summary>Goes on one frame and measures how far elbows and knees jumped in it.</summary>
        private IEnumerator Frame()
        {
            yield return null;
            for (int i = 0; i < 4; i++)
            {
                float now = Vector3.Angle(upper[i].position - middle[i].position, end[i].position - middle[i].position), jump = Mathf.Abs(now - last[i]);
                if (jump > worst)
                {
                    worst = jump;
                    worstAt = End[i] + " " + last[i].ToString("0") + " > " + now.ToString("0") + " in " + pose.Act + ", standing up " + pose.Upright.ToString("0.0") + ", sitting " + pose.Seated.ToString("0.0");
                }
                last[i] = now;
            }
        }

        private static IEnumerable<IdleAct> Acts => System.Enum.GetValues(typeof(IdleAct)).Cast<IdleAct>().Where(a => a != IdleAct.None);

        [UnityTest]
        public IEnumerator EveryIdleMoveEndsByItselfOnAllFours()
        {
            yield return Load();
            foreach (IdleAct act in Acts)
            {
                yield return Stand(Far);
                HoldFor(act);
                pose.Play(act);
                float from = Time.time, tallest = 0f, lowest = 9f;
                string lowestAt = "";
                while (pose.Act == act && Time.time - from < 14f)
                {
                    yield return Frame();
                    tallest = Mathf.Max(tallest, pose.Upright);
                    foreach (Transform hand in end)
                    {
                        if (hand.position.y - Far.y < lowest)
                        {
                            lowest = hand.position.y - Far.y;
                            lowestAt = hand.name + " after " + (Time.time - from).ToString("0.00") + " s";
                        }
                    }
                }
                float seconds = Time.time - from;
                pose.HoldInHand(null);
                for (int i = 0; i < 40; i++)
                {
                    yield return Frame();
                }
                Debug.Log("[Gait] idle " + act + ": " + seconds.ToString("0.0") + " s, on two feet " + tallest.ToString("0.0") + ", joints at most " + worst.ToString("0.0") + " degrees a frame (" + worstAt + "), wrist or ankle at least " + lowest.ToString("0.000") + " m up (" + lowestAt + ")");
                Assert.AreEqual(IdleAct.None, pose.Act, act + " goes on for ever");
                Assert.AreEqual(4, pose.Supports, "It is not back on all fours after " + act);
                Assert.Less(worst, AllowedSnap, act + " jerks: " + worstAt);
                Assert.Greater(lowest, 0.02f, "A hand or foot goes into the ground in " + act + ": " + lowestAt);
            }
        }

        [UnityTest]
        public IEnumerator AnyIdleMoveStopsAtOnceWhenThePlayerMoves()
        {
            yield return Load();
            foreach (IdleAct act in Acts)
            {
                yield return Stand(Far);
                HoldFor(act);
                pose.Play(act);
                yield return StyleCapture.Wait(act == IdleAct.Shake ? 0.4f : 1.4f);
                Assert.AreEqual(act, pose.Act);
                ResetWatch();
                float from = Time.time, moved = -1f, down = -1f;
                ape.ExternalMove = Vector3.forward;
                while (Time.time - from < 0.6f)
                {
                    yield return Frame();
                    moved = moved < 0f && ape.Velocity.magnitude > 1f ? Time.time - from : moved;
                    down = down < 0f && pose.Upright < 0.05f && pose.Seated < 0.05f ? Time.time - from : down;
                }
                Debug.Log("[Gait] " + act + " interrupted: moving after " + moved.ToString("0.000") + " s, down after " + down.ToString("0.000") + " s, joints at most " + worst.ToString("0.0") + " (" + worstAt + ")");
                Assert.AreEqual(IdleAct.None, pose.Act);
                Assert.That(moved, Is.InRange(0f, 0.1f), "It holds the player up");
                Assert.That(down, Is.InRange(0f, 0.25f));
                Assert.Less(worst, AllowedSnapInterrupted, "It jerks out of " + act + ": " + worstAt);
            }
        }

        [UnityTest]
        public IEnumerator DoesDifferentThingsWhileItWaits([Values(true, false)] bool isByClip)
        {
            yield return Load(30);
            game.ClipChoice.Idle = isByClip ? (bool?)null : false;      // as it ships, and the calculated fallback
            var seen = new List<string>();
            string before = null;
            for (float until = Time.time + 90f; Time.time < until;)
            {
                yield return null;
                string now = pose.Playing != null && pose.Playing != pose.Clips.Idle ? pose.Playing.name : pose.Act != IdleAct.None ? pose.Act.ToString() : null;
                if (now != before && now != null)
                {
                    seen.Add(now);
                }
                before = now;
            }
            Debug.Log("[Gait] in 90 s: " + string.Join(", ", seen));
            Assert.GreaterOrEqual(seen.Distinct().Count(), 5);
            Assert.AreEqual(isByClip, seen.Any(what => what.StartsWith("ActIdle")));
            Assert.Contains(nameof(IdleAct.Sit), seen);
            for (int i = 1; i < seen.Count; i++)
            {
                Assert.AreNotEqual(seen[i - 1], seen[i], "The same twice in a row");
            }
        }

        [UnityTest]
        public IEnumerator WavesAtSomebodyAndLaughsWhenTheyFall()
        {
            yield return Load();
            Townsperson person = game.Nearest(new Vector3(-50f, 0f, 2f));
            Vector3 ahead = Vector3.ProjectOnPlane(person.transform.forward, Vector3.up).normalized;
            ape.Teleport(person.transform.position + ahead * 2.6f + Vector3.up * 0.1f);
            bool hasWaved = false;
            for (float until = Time.time + 9f; Time.time < until && !hasWaved;)
            {
                facing.Invoke(ape, new object[] { Quaternion.LookRotation(-ahead).eulerAngles.y });
                yield return null;
                hasWaved = pose.Act == IdleAct.Wave;
            }
            Assert.IsTrue(hasWaved, "It does not greet anybody");
            Assert.AreSame(person.transform, pose.Interest);
            while (pose.Act != IdleAct.None)
            {
                yield return null;
            }
            person.KnockOver(ahead * -4f + Vector3.up * 2f);
            bool hasLaughed = false;
            for (float until = Time.time + 3f; Time.time < until && !hasLaughed;)
            {
                yield return null;
                hasLaughed = pose.Act == IdleAct.Cheer;
            }
            Assert.IsTrue(hasLaughed, "It does not notice that somebody falls over");
        }

        [UnityTest]
        public IEnumerator GivesItsHandToWhoeverPlantsIt()
        {
            yield return Load();
            foreach (IdleAct act in new[] { IdleAct.Wave, IdleAct.ScratchSide, IdleAct.Sit })
            {
                yield return Stand(Far);
                pose.Play(act);
                yield return StyleCapture.Wait(1f);
                pose.Plant(Limb.HandR, new ContactTarget { Support = pose.HeadSocket, Point = pose.HeadSocket.position, Normal = Vector3.up, Direction = ape.transform.forward, Use = HandUse.Grip }, 0.3f);
                yield return StyleCapture.Wait(0.6f);
                Assert.AreEqual(IdleAct.None, pose.Act, act + " goes on");
                Assert.IsTrue(pose.Read(Limb.HandR).IsPlanted, act + " took the hand away again");
                pose.Release(Limb.HandR, 0.3f);
                yield return StyleCapture.Wait(1f);
                Assert.AreEqual(4, pose.Supports);
            }
        }

        [UnityTest]
        public IEnumerator HoldsFruitToItsMouthWhileItStandsStill()
        {
            yield return Load();
            PropItem fruit = game.Level.Props.First(p => p.Definition.Food && !p.Held);
            fruit.transform.position = fruit.Body.position = ape.transform.position + Quaternion.Euler(0f, ape.Facing, 0f) * new Vector3(0f, 0.4f, 0.6f);
            Physics.SyncTransforms();
            for (float until = Time.time + 1f; ape.NearProp == null && Time.time < until;)
            {
                yield return null;
            }
            ape.PressInteract();
            float nearest = 9f;
            for (float until = Time.time + 4f; Time.time < until;)
            {
                yield return null;
                nearest = Mathf.Min(nearest, (pose.CarryHand.position - pose.HeadSocket.position).magnitude);
            }
            Assert.IsNotNull(ape.Carried, "The fruit is not used up");
            Assert.Less(nearest, 0.4f, "The fruit does not get near its mouth");
            ape.ExternalMove = Vector3.forward;
            yield return StyleCapture.Wait(0.5f);
            Assert.Greater((pose.CarryHand.position - pose.HeadSocket.position).magnitude, 0.3f, "It keeps nibbling while it runs");
        }

        [UnityTest]
        public IEnumerator PlayfulJumpsLandOnTheirFeet([Values(0, 1, 2, 3)] int style)
        {
            yield return Load();
            pose.ExternalLeap = style;
            ape.ExternalMove = Vector3.forward;
            yield return StyleCapture.Wait(0.8f);
            ape.PressTraverse();
            float mostTilted = 0f;
            for (float until = Time.time + 2f; ape.State != ApeState.Ground && Time.time < until;)
            {
                yield return null;
                mostTilted = Mathf.Max(mostTilted, Vector3.Angle(Vector3.up, pose.BodyUp));
            }
            float tilt = Vector3.Angle(Vector3.up, pose.BodyUp);
            Debug.Log("[Gait] leap " + style + ": tilted at most " + mostTilted.ToString("0") + ", " + tilt.ToString("0") + " degrees at touchdown");
            Assert.AreEqual(ApeState.Ground, ape.State);
            Assert.Less(tilt, 90f, "It lands on its head");
            if (style == 3)
            {
                Assert.Greater(mostTilted, 150f, "That was no somersault");
            }
            yield return StyleCapture.Wait(0.3f);
            Assert.Greater(pose.Supports + (pose.IsBounding ? 1 : 0), 0);
            Assert.Greater(ape.Velocity.magnitude, 5.5f, "The jump slows it down");
        }
    }
}
