using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// No part of an arm rolls about itself: not half a turn in one frame when the elbow passes the way it bends, and not once round
    /// while it lifts a can and puts it down again. Measured on what is drawn, seen from the chest.
    /// </summary>
    public class ArmRollTests
    {
        private const float MostInAStride = 60f, MostStandingStill = 30f;       // degrees in one frame at 60 frames a second
        private const float MostLeftOver = 60f;         // degrees that are left of all the rolling when the arm is back where it was
        private const int Chest = 1, FirstArm = 3, LastArm = 6;     // in MotionProbe.Names: upper arms, then forearms

        private readonly List<GameObject> made = new List<GameObject>();
        private readonly Quaternion[] last = new Quaternion[LastArm + 1];
        private readonly float[] rolled = new float[LastArm + 1];
        private ClimbStage stage;
        private MotionProbe probe;
        private float most;
        private string mostAt;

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

        [Test]
        public void ABoneDoesNotTurnOverWhereItPassesTheWayItBends()
        {
            Vector3 bend = new Vector3(1f, -0.6f, -0.3f), rest = new Vector3(0.26f, -0.2f, 0.27f), mouth = new Vector3(-0.18f, 0.03f, 0.42f);
            Quaternion beforeFirst = default, beforeSecond = default;
            for (int i = 0; i <= 200; i++)
            {
                Vector3 to = Vector3.Lerp(rest, mouth, i / 200f), along = to.normalized;
                LimbIk.Solve(to, bend, 0.3f, 0.42f, 0f, false, out Vector3 first, out Vector3 second);
                Quaternion firstTurn = LimbIk.Hanging(first, LimbIk.InsideOf(first, along, bend)), secondTurn = LimbIk.Hanging(second, LimbIk.InsideOf(second, along, bend));
                if (i > 0)
                {
                    Assert.Less(Quaternion.Angle(beforeFirst, firstTurn), 3f, "upper arm, step " + i);
                    Assert.Less(Quaternion.Angle(beforeSecond, secondTurn), 3f, "forearm, step " + i);
                }
                Assert.AreEqual(0f, Vector3.Dot(firstTurn * Vector3.forward, secondTurn * Vector3.right), 1e-3f, "Both halves of an arm turn about the same hinge");
                beforeFirst = firstTurn;
                beforeSecond = secondTurn;
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheArmDoesNotGoRoundWhileItDrinks([Values(false, true)] bool inTheChair)
        {
            yield return Load();
            var can = Make<DrinkCan>("Props/BeerCanLook.prefab", Vector3.zero);
            stage.Pose.HoldInHand(can);
            if (inTheChair)
            {
                stage.Pose.LieIn(Make<BeachChair>("Beach/BeachChair.prefab", new Vector3(0f, 0f, 6f)));
            }
            yield return ClimbStage.Wait(0.9f);
            stage.Pose.Play(IdleAct.Drink);
            yield return null;
            Begin();
            yield return Watch(() => stage.Pose.Act != IdleAct.Drink, 14f);
            yield return Watch(() => false, 1.2f);
            Check(inTheChair ? "drinking in the chair" : "drinking");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheArmDoesNotGoRoundInAnIdleMove()
        {
            yield return Load();
            foreach (IdleAct act in Enum.GetValues(typeof(IdleAct)))
            {
                if (act == IdleAct.None || act == IdleAct.Drink)
                {
                    continue;
                }
                yield return stage.Stand(Vector3.zero, 0f);
                yield return ClimbStage.Wait(0.8f);
                stage.Pose.Play(act);
                Begin();
                yield return Watch(() => stage.Pose.Act != act, 16f);
                yield return Watch(() => false, 0.8f);
                Check(act.ToString());
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator NoForearmTurnsOverInAStride()
        {
            yield return Load();
            Begin();
            foreach (float much in new[] { 0.4f, 1f })
            {
                foreach (Vector3 way in new[] { Vector3.forward, Vector3.right, Vector3.back })
                {
                    stage.Ape.ExternalMove = way * much;
                    yield return Watch(() => false, 1f);
                }
            }
            stage.Ape.ExternalMove = Vector3.zero;
            yield return Watch(() => false, 0.6f);
            Debug.Log("[Roll] on the ground: at most " + most.ToString("0") + " degrees in one frame, " + mostAt);
            Assert.Less(most, MostInAStride, mostAt);
        }

        private IEnumerator Load()
        {
            stage = new ClimbStage();
            yield return stage.Load();
            probe = MotionProbe.On(stage.Ape);
            yield return ClimbStage.Wait(0.5f);
        }

        private T Make<T>(string prefab, Vector3 at) where T : Component
        {
            GameObject thing = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Games/OrangutanSandbox/Prefabs/" + prefab), ClimbStage.Far + at, Quaternion.identity);
            made.Add(thing);
            return thing.GetComponent<T>();
        }

        private void Begin()
        {
            most = 0f;
            mostAt = "";
            for (int i = FirstArm; i <= LastArm; i++)
            {
                rolled[i] = 0f;
                last[i] = FromChest(i);
            }
        }

        private Quaternion FromChest(int part) => Quaternion.Inverse(probe.Turn(Chest)) * probe.Turn(part);

        private IEnumerator Watch(Func<bool> done, float seconds)
        {
            for (float begin = Time.time; !done() && Time.time - begin < seconds;)
            {
                yield return null;
                for (int i = FirstArm; i <= LastArm; i++)
                {
                    Quaternion now = FromChest(i), step = now * Quaternion.Inverse(last[i]);
                    step.ToAngleAxis(out float angle, out Vector3 axis);
                    angle = angle > 180f ? angle - 360f : angle;
                    float roll = Mathf.Abs(angle) < 1e-3f ? 0f : angle * Vector3.Dot(axis, now * Vector3.down);
                    rolled[i] += roll;
                    last[i] = now;
                    if (Mathf.Abs(roll) > most)
                    {
                        most = Mathf.Abs(roll);
                        mostAt = MotionProbe.Names[i] + " after " + (Time.time - begin).ToString("0.00") + " s";
                    }
                }
            }
        }

        private void Check(string what)
        {
            Debug.Log("[Roll] " + what + ": at most " + most.ToString("0") + " degrees in one frame, " + mostAt);
            for (int i = FirstArm; i <= LastArm; i++)
            {
                Debug.Log("[Roll] " + what + ": " + MotionProbe.Names[i] + " rolled " + rolled[i].ToString("0") + " degrees in all");
                Assert.Less(Mathf.Abs(rolled[i]), MostLeftOver, what + ": " + MotionProbe.Names[i] + " went round, degrees");
            }
            Assert.Less(most, MostStandingStill, what + ": " + mostAt + ", degrees in one frame");
        }
    }
}
