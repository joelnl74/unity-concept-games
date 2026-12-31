using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Drives the orangutan through what it can do and writes every part in every frame to OSB_SHOTS/motion, at several frame rates.
    /// Checks nothing by itself and only runs with OSB_MOTION set. OSB_ONLY picks moves by name, OSB_FPS frame rates, OSB_FRAMES names a file with the moments to
    /// photograph: "move|rate|frame,frame,...", and OSB_CLOSE a part to look at from close by: "number,field of view".
    /// With OSB_ONLY set too, the moves in between run as well, so that every frame is the same as in the run without pictures.
    /// </summary>
    public partial class MotionSurvey
    {
        private const string Prefabs = "Assets/Games/OrangutanSandbox/Prefabs/";
        /// <summary>Frame times of a computer that is busy with something else, seconds. 0 as a frame rate means these.</summary>
        private static readonly float[] Uneven = { 0.0167f, 0.0167f, 0.033f, 0.0167f, 0.008f, 0.05f, 0.012f, 0.0167f, 0.024f, 0.009f, 0.07f, 0.0167f };

        private readonly List<GameObject> made = new List<GameObject>();
        private ClimbStage stage;
        private MotionProbe probe;

        private OrangutanController Ape => stage.Ape;
        private OrangutanPose Pose => stage.Pose;

        private readonly struct Move
        {
            public readonly string Name;
            public readonly Func<IEnumerator> Before, During;

            public Move(string name, Func<IEnumerator> before, Func<IEnumerator> during)
            {
                Name = name;
                Before = before;
                During = during;
            }
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Time.captureDeltaTime = 0f;
            foreach (GameObject thing in made.Where(m => m != null))
            {
                Object.Destroy(thing);
            }
            made.Clear();
            stage?.CleanUp();
            yield return null;
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator IdleAndDrinking() => Record("idle", IdleMoves());

        private IEnumerator Record(string group, IEnumerable<Move> moves)
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("OSB_MOTION")))
            {
                Assert.Ignore("A tool, not a check: set OSB_MOTION and OSB_SHOTS");
            }
            stage = new ClimbStage();
            yield return stage.Load();
            probe = MotionProbe.On(Ape);
            string only = Environment.GetEnvironmentVariable("OSB_ONLY"), rates = Environment.GetEnvironmentVariable("OSB_FPS");
            Dictionary<string, int[]> wanted = Wanted();
            string[] close = (Environment.GetEnvironmentVariable("OSB_CLOSE") ?? "").Split(',');
            int middle = close.Length == 2 ? int.Parse(close[0]) : 1;
            float fov = close.Length == 2 ? float.Parse(close[1], System.Globalization.CultureInfo.InvariantCulture) : 34f;
            foreach (Move move in moves.ToArray())
            {
                if (!string.IsNullOrEmpty(only) && !System.Text.RegularExpressions.Regex.IsMatch(move.Name, only))
                {
                    continue;
                }
                foreach (int rate in (string.IsNullOrEmpty(rates) ? "30,60,144,0" : rates).Split(',').Select(int.Parse))
                {
                    string key = move.Name + "|" + rate;
                    int[] frames = null;
                    if (wanted != null && !wanted.TryGetValue(key, out frames) && string.IsNullOrEmpty(only))
                    {
                        continue;
                    }
                    UnityEngine.Random.InitState(7);
                    Time.captureDeltaTime = 1f / 60f;
                    yield return move.Before();
                    var sheet = new MotionSheet(new Vector3(0.9f, 0.25f, 2.5f), new Vector3(2.7f, 0.1f, 0.2f), new Vector3(-0.6f, 0.9f, -2.6f));
                    probe.Begin();
                    int shown = 0;
                    var steps = new Stack<IEnumerator>();
                    steps.Push(move.During());
                    // walks through the move by hand, so that every single frame can be timed and photographed
                    while (steps.Count > 0)
                    {
                        IEnumerator step = steps.Peek();
                        if (!step.MoveNext())
                        {
                            steps.Pop();
                            continue;
                        }
                        if (step.Current is IEnumerator inner)
                        {
                            steps.Push(inner);
                            continue;
                        }
                        Time.captureDeltaTime = rate > 0 ? 1f / rate : Uneven[probe.Frame % Uneven.Length];
                        yield return null;
                        if (frames != null && shown < probe.Frame)
                        {
                            shown = probe.Frame;
                            if (frames.Contains(shown - 1))
                            {
                                sheet.Take(probe.Place(middle), Ape.Facing, fov);
                            }
                        }
                    }
                    string name = Path.Combine(StyleCapture.Folder, "motion", group, move.Name.Replace(' ', '_') + "@" + rate + ".bin");
                    probe.Save(name);
                    sheet.Save("sheets/" + move.Name.Replace(' ', '_') + "@" + rate);
                }
            }
        }

        private static Dictionary<string, int[]> Wanted()
        {
            string file = Environment.GetEnvironmentVariable("OSB_FRAMES");
            return string.IsNullOrEmpty(file) ? null : File.ReadAllLines(file).Select(line => line.Trim().Split('|')).Where(line => line.Length == 3)
                .ToDictionary(line => line[0] + "|" + line[1], line => line[2].Split(',').Select(int.Parse).ToArray());
        }

        private static IEnumerator For(float seconds) => ClimbStage.Wait(seconds);

        private T Make<T>(string prefab, Vector3 at) where T : Component
        {
            GameObject thing = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefab), ClimbStage.Far + at, Quaternion.identity);
            made.Add(thing);
            return thing.GetComponent<T>();
        }

        // ------------------------------------------------------------------ waiting and drinking
        private IEnumerator StandStill()
        {
            Pose.LieIn(null);
            Pose.HoldInHand(null);
            yield return stage.Stand(Vector3.zero, 0f);
            yield return For(0.9f);
        }

        private IEnumerator StandWithCan()
        {
            yield return StandStill();
            Pose.HoldInHand(Make<DrinkCan>("Props/BeerCanLook.prefab", Vector3.zero));
            yield return For(0.9f);
        }

        private IEnumerator LieDown()
        {
            yield return StandStill();
            var chair = Make<BeachChair>("Beach/BeachChair.prefab", new Vector3(0f, 0f, 6f));
            var can = Make<DrinkCan>("Props/BeerCanLook.prefab", Vector3.zero);
            can.transform.SetParent(Pose.CarryHand, false);
            can.transform.localPosition = Vector3.zero;
            Pose.LieIn(chair);
            yield return For(0.9f);
        }

        private IEnumerator Act(IdleAct act, int hand, float breakOffAfter = -1f)
        {
            yield return For(0.1f);
            Pose.Play(act, hand);
            yield return null;
            if (breakOffAfter < 0f)
            {
                yield return ClimbStage.Until(() => Pose.Act != act, 16f);
            }
            else
            {
                yield return For(breakOffAfter);
                Ape.ExternalMove = Vector3.forward;
            }
            yield return For(1f);
            Ape.ExternalMove = Vector3.zero;
        }

        private IEnumerable<Move> IdleMoves()
        {
            foreach (IdleAct act in Enum.GetValues(typeof(IdleAct)))
            {
                if (act == IdleAct.None || act == IdleAct.Drink)
                {
                    continue;
                }
                bool isEither = act == IdleAct.ScratchSide || act == IdleAct.Wave || act == IdleAct.Swat || act == IdleAct.Sit;
                for (int hand = isEither ? 0 : 1; hand < 2; hand++)
                {
                    int with = hand;
                    IdleAct now = act;
                    string name = act + (hand == 0 ? " left" : "");
                    yield return new Move(name, StandStill, () => Act(now, with));
                    yield return new Move(name + " broken off", StandStill, () => Act(now, with, now == IdleAct.Sit ? 3f : 1f));
                }
            }
            yield return new Move("Drink", StandWithCan, () => Act(IdleAct.Drink, 1));
            foreach (float after in new[] { 0.4f, 0.8f, 1.6f, 2.9f, 3.6f })
            {
                float at = after;
                yield return new Move("Drink broken off " + after.ToString("0.0"), StandWithCan, () => Act(IdleAct.Drink, 1, at));
            }
            yield return new Move("Carry can walking", StandWithCan, CarryAbout);
            yield return new Move("Drink looking about", StandWithCan, DrinkLookingAbout);
            foreach (IdleAct act in new[] { IdleAct.None, IdleAct.Drink, IdleAct.ScratchSide, IdleAct.Cheer, IdleAct.Wave })
            {
                IdleAct now = act;
                yield return new Move("Chair " + act, LieDown, () => InChair(now));
            }
        }

        private IEnumerator CarryAbout()
        {
            foreach (Vector3 way in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
            {
                Ape.ExternalMove = way * 0.4f;
                yield return For(0.8f);
                Ape.ExternalMove = way;
                yield return For(0.8f);
            }
            Ape.ExternalMove = Vector3.zero;
            yield return For(1f);
        }

        private IEnumerator DrinkLookingAbout()
        {
            stage.Game.Cam.enabled = false;
            Pose.Play(IdleAct.Drink);
            for (float begin = Time.time; Time.time - begin < 5f;)
            {
                stage.Game.Cam.Yaw = Ape.Facing + 70f * Mathf.Sin(2f * (Time.time - begin));
                stage.Game.Cam.Pitch = 30f * Mathf.Sin(1.3f * (Time.time - begin));
                yield return null;
            }
            stage.Game.Cam.enabled = true;
        }

        private IEnumerator InChair(IdleAct act)
        {
            Pose.Play(act);
            yield return For(0.1f);
            yield return ClimbStage.Until(() => act != IdleAct.None && Pose.Act != act, act == IdleAct.None ? 3f : 14f);
            yield return For(0.8f);
        }
    }
}
