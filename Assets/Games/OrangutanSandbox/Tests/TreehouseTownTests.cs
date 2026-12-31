using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The treehouse where it stands in the town: the things of the town on its decks and the view from the street. The line itself is played in TreehouseTests.</summary>
    public class TreehouseTownTests
    {
        private const float TreeWidth = 17f;            // from the trunk to the lookout behind the rope bridge, m

        private readonly TreehouseStage stage = new TreehouseStage(true);

        [TearDown]
        public void CleanUp() => Time.captureFramerate = 0;

        /// <summary>What lies or stands about up there has its feet on something and stays where it was put.</summary>
        [UnityTest]
        public IEnumerator ThingsOnTheDecksStayWhereTheyWerePut()
        {
            yield return stage.Load();
            PropItem[] things = stage.Game.Level.Props.Where(p => (p.transform.position - stage.Tree.position).magnitude < TreeWidth).ToArray();
            Assert.GreaterOrEqual(things.Length, 2);
            Vector3[] before = things.Select(p => p.transform.position).ToArray();
            yield return ClimbStage.Wait(3f);
            string report = string.Join("\n", things.Select((p, i) => p.name + " moved " + (p.transform.position - before[i]).ToString("0.00") + " from " + before[i].ToString("0.00")));
            Debug.Log("[Treehouse] " + report);
            for (int i = 0; i < things.Length; i++)
            {
                Assert.Less((things[i].transform.position - before[i]).magnitude, 0.25f, report);
            }
        }

        /// <summary>The house of before is gone from the model of the town, or two of them would stand in each other.</summary>
        [UnityTest]
        public IEnumerator OnlyOneTreehouseStandsThere()
        {
            yield return stage.Load();
            string[] others = Object.FindObjectsByType<MeshFilter>()
                .Where(m => m.name.Contains("Treehouse") && !m.transform.IsChildOf(stage.Tree))
                .Select(m => m.name).ToArray();
            Assert.IsEmpty(others, string.Join(", ", others));
        }

        /// <summary>From the square at the west end of the main street up to the tree, with and without it.</summary>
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
            string name = "town_treehouse_from_the_street" + (night ? "_night" : "_day");
            StyleCapture.Frame(new Vector3(-66f, 3f, -3f), stage.At(0f, 1.5f, 0f), 40f);
            StyleCapture.Shot(name, false);
            yield return null;                      // the picture itself would be counted as well
            StyleCapture.Cost(name);
            stage.Tree.gameObject.SetActive(false);
            yield return null;
            StyleCapture.Cost(name + "_without");
        }
    }
}
