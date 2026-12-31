using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The golf line where it stands in the town: the loops of the level and the view from the street. The line itself is played in GolfTests, the cart in CartLoopTests.</summary>
    public class GolfTownTests
    {
        private readonly GolfStage stage = new GolfStage(true);

        [TearDown]
        public void CleanUp() => Time.captureFramerate = 0;

        /// <summary>The street stays the first loop: laps and the start of the cart belong to it.</summary>
        [UnityTest]
        public IEnumerator TheStreetIsTheFirstLoopAndTheGolfPathTheSecond()
        {
            yield return stage.Load();
            Assert.AreEqual(2, stage.Game.Level.Loops.Count);
            Assert.AreSame(stage.Game.Level.Loop, stage.Game.Level.Loops[0]);
            Assert.AreSame(stage.Path, stage.Game.Level.Loops[1]);
        }

        /// <summary>From the west end of the main street towards the course, with and without the line.</summary>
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
            string name = "town_golf_from_the_street" + (night ? "_night" : "_day");
            StyleCapture.Frame(new Vector3(-80f, 3f, 0f), new Vector3(-146f, 3f, 6f), 40f);
            StyleCapture.Shot(name, false);
            yield return null;                      // the picture itself would be counted as well
            StyleCapture.Cost(name);
            stage.Line.gameObject.SetActive(false);
            yield return null;
            StyleCapture.Cost(name + "_without");
        }
    }
}
