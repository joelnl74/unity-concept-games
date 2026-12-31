using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>What the working pier does to the town around it: the ways out of the water, the railing and the people on the boardwalk. The line itself is in MarinaTests.</summary>
    public class MarinaTownTests
    {
        private readonly MarinaStage stage = new MarinaStage(true);

        [TearDown]
        public void CleanUp()
        {
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
        }

        /// <summary>Falls into the water on every side of the pier and is on its feet again soon after, not far from there.</summary>
        [UnityTest]
        public IEnumerator EverySideOfThePierHasAWayOutOfTheWater()
        {
            yield return stage.Load();
            List<string> wrong = new List<string>();
            foreach (Vector2 fall in new[] { new Vector2(-10f, -4f), new Vector2(-10f, -20f), new Vector2(0f, -22f), new Vector2(5f, -6f), new Vector2(4f, -12f), new Vector2(13f, -18f), new Vector2(22f, -8f), new Vector2(22f, -2f) })
            {
                stage.Ape.ExternalMove = Vector3.zero;
                stage.Ape.Teleport(stage.At(fall.x, -0.2f, fall.y));
                yield return ClimbStage.Until(() => stage.Ape.State == ApeState.Ground && stage.Ape.StateTime > 0.3f, 5f);
                float away = new Vector2(stage.Here.x - fall.x, stage.Here.z - fall.y).magnitude;
                Debug.Log("[Marina] fell in at " + fall + ", out after " + away.ToString("0.0") + " m: " + stage.Where);
                if (stage.Ape.State != ApeState.Ground || away > 13f)
                {
                    wrong.Add(fall + ": " + stage.Where);
                }
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        /// <summary>Along the whole boardwalk the railing is open at the three docks, the gangway and the two stairs, and nowhere else.</summary>
        [UnityTest]
        public IEnumerator TheRailingIsOpenOnlyWhereAWayBegins()
        {
            yield return stage.Load();
            List<float> open = new List<float>();
            for (float x = -73.5f; x < 94f; x += 0.25f)
            {
                if (!Physics.CheckBox(new Vector3(x, 0.8f, -9.7f), new Vector3(0.1f, 0.3f, 0.4f), Quaternion.identity, Layers.World, QueryTriggerInteraction.Ignore))
                {
                    open.Add(x);
                }
            }
            float[] ways = { -40f, 2f, 44f, 57.2f, 60f, 74.2f };     // the docks, the gangway, the stairs of the pier and those of the service deck
            Assert.IsEmpty(open.Where(x => ways.All(w => Mathf.Abs(w - x) > 2f)), "Gaps in the railing: " + string.Join(", ", open));
            foreach (float way in ways)
            {
                Assert.IsTrue(open.Any(x => Mathf.Abs(way - x) < 0.6f), "Closed at " + way + ", open: " + string.Join(", ", open));
            }
        }

        [UnityTest]
        public IEnumerator PeopleOnTheBoardwalkGetAboutAndStayDry()
        {
            yield return stage.Load();
            stage.Ape.Teleport(new Vector3(-20f, 9.5f, 14f));
            Townsperson[] near = stage.Game.Level.People.Where(p => p.Home.z < -4f && p.Home.y > 0f).ToArray();
            Assert.GreaterOrEqual(near.Length, 4, "Somebody at every dock and at the pier");
            float[] lowest = near.Select(p => p.transform.position.y).ToArray(), furthest = new float[near.Length];
            Time.timeScale = 4f;
            for (float end = Time.time + 120f; Time.time < end;)
            {
                yield return null;
                for (int i = 0; i < near.Length; i++)
                {
                    lowest[i] = Mathf.Min(lowest[i], near[i].transform.position.y);
                    furthest[i] = Mathf.Max(furthest[i], Vector3.Distance(near[i].transform.position, near[i].Home));
                }
            }
            string report = string.Join("\n", near.Select((p, i) => p.name + " at most " + furthest[i].ToString("0.0") + " m from home, lowest " + lowest[i].ToString("0.00") + ", " + p.Describe()));
            Debug.Log("[Marina] " + report);
            for (int i = 0; i < near.Length; i++)
            {
                Assert.Greater(lowest[i], -0.2f, report);
                Assert.Less(furthest[i], near[i].Config.StrollRange + 4f, report);
            }
        }

        /// <summary>From the main street towards the pier, with and without it.</summary>
        [UnityTest]
        public IEnumerator FromTheMainStreet([Values(false, true)] bool night)
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("Pictures only: set OSB_SHOTS");
            }
            yield return stage.Load();
            stage.Game.Day.Hold(night ? 20f : stage.Game.Day.Config.StartHour);
            yield return ClimbStage.Wait(1f);
            string name = "town_marina_from_the_street" + (night ? "_night" : "_day");
            StyleCapture.Frame(new Vector3(36f, 3f, -2.5f), new Vector3(68f, 2.6f, -16f), 50f);
            StyleCapture.Shot(name, false);
            yield return null;                      // the picture itself would be counted as well
            StyleCapture.Cost(name);
            stage.Marina.gameObject.SetActive(false);
            yield return null;
            StyleCapture.Cost(name + "_without");
        }
    }
}
