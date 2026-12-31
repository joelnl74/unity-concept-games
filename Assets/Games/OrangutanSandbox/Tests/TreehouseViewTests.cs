using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Pictures of the treehouse from the places of the three reference pictures, by day and at 20:00, and what they cost to draw.
    /// They are only made when OSB_SHOTS names a folder.
    /// </summary>
    public class TreehouseViewTests
    {
        private static readonly Vector3 CanopyEye = new Vector3(-16.6f, 0.5f, -9.5f), CanopyLook = new Vector3(-7.4f, 0.5f, -0.9f);

        private readonly TreehouseStage stage = new TreehouseStage();

        [TearDown]
        public void CleanUp() => Time.captureFramerate = 0;

        [UnityTest]
        public IEnumerator TrunkClimb([Values(false, true)] bool night)
        {
            yield return Begin(night);
            yield return stage.Stand(1.2f, -4.2f, -3.6f, TreehouseStage.Way(-0.3f, 1f));
            yield return stage.OnTheWall(stage.Towards(Vector3.zero));
            yield return ClimbStage.Up(stage.Ape, () => stage.Here.y > -3.2f, 3f);
            Assert.AreEqual(ApeState.Climb, stage.Ape.State, stage.Where);
            Shoot("trunk_wide", night, new Vector3(0.5f, -3.4f, -17.5f), new Vector3(1.3f, -0.6f, 0f), 34f);
            Shoot("trunk", night, new Vector3(2.7f, -3.7f, -4.6f), new Vector3(0.4f, -1.9f, -0.4f), 62f);
            yield return null;                      // the picture itself would be counted as well
            StyleCapture.Cost("trunk" + Name(night));
        }

        /// <summary>Just off the low bough, with the free hand out towards the home rail.</summary>
        [UnityTest]
        public IEnumerator CanopySwing([Values(false, true)] bool night)
        {
            yield return Begin(night);
            Grip bough = stage.Hold("LowBough");
            stage.Ape.HangFrom(bough, bough.Position);
            yield return stage.Leap(stage.Towards(new Vector3(-8.6f, 0f, -0.8f)), 0.5f, "HomeRail");
            yield return ClimbStage.Until(() => stage.Ape.State == ApeState.Reach && stage.Ape.StateTime > 0.16f, 1f);
            Shoot("swing", night, CanopyEye, CanopyLook, 50f);
            yield return null;
            StyleCapture.Cost("swing" + Name(night));
        }

        /// <summary>Slowly over the broad branch, seen from the low deck.</summary>
        [UnityTest]
        public IEnumerator BranchWalk([Values(false, true)] bool night)
        {
            yield return Begin(night);
            yield return stage.Stand(-14.2f, -1.7f, -3.95f, TreehouseStage.Way(1f, 0.22f));
            stage.Ape.ExternalMove = TreehouseStage.Way(1f, 0.22f) * 0.35f;
            yield return ClimbStage.Until(() => stage.Here.x > -12.4f, 4f);
            Assert.Greater(stage.Here.y, -2.05f, "It fell off: " + stage.Where);
            Shoot("branch", night, new Vector3(-10.6f, 0.0f, 1.9f), new Vector3(-12.2f, -1.5f, -5f), 62f);
            yield return null;
            StyleCapture.Cost("branch" + Name(night));
        }

        /// <summary>From further away, for the report.</summary>
        [UnityTest]
        public IEnumerator AroundTheTree([Values(false, true)] bool night)
        {
            yield return Begin(night);
            yield return stage.Stand(-6.8f, TreehouseStage.Low, -1.6f, TreehouseStage.Way(-1f, 0f));
            Shoot("south", night, new Vector3(-8f, 2.5f, -21f), new Vector3(-8f, -0.5f, 0f), 58f);
            Shoot("west", night, new Vector3(-27f, 4f, -1f), new Vector3(-8f, -0.8f, -1f), 50f);
            Shoot("above", night, new Vector3(-24f, 15f, -18f), new Vector3(-8f, -1f, -1f), 50f);
            Shoot("low_deck", night, new Vector3(-10.4f, -0.2f, -5.6f), new Vector3(-5f, -1.6f, 0.5f), 62f);
            Shoot("ladder", night, new Vector3(-8.2f, -0.4f, -0.2f), new Vector3(-4.8f, -1.0f, -0.4f), 62f);
            Shoot("shelves", night, new Vector3(4.2f, -1.3f, 3.6f), new Vector3(0f, -1.6f, 0f), 60f);
            Shoot("other_tree", night, new Vector3(-12.5f, -3.0f, -11.5f), new Vector3(-18f, -1f, -5f), 62f);
        }

        /// <summary>The same view with nothing of the new line in it: what the town behind it costs.</summary>
        [UnityTest]
        public IEnumerator TheTownWithoutIt([Values(false, true)] bool night)
        {
            yield return Begin(night);
            foreach (Renderer r in stage.Tree.GetComponentsInChildren<Renderer>())
            {
                r.enabled = false;
            }
            foreach (LODGroup g in stage.Tree.GetComponentsInChildren<LODGroup>())
            {
                g.enabled = false;
            }
            StyleCapture.Frame(stage.At(CanopyEye), stage.At(CanopyLook), 50f);
            yield return null;
            StyleCapture.Cost("without_the_line" + Name(night));
        }

        private IEnumerator Begin(bool night)
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("Pictures only: set OSB_SHOTS");
            }
            yield return stage.Load();
            stage.Game.Day.Hold(night ? 20f : stage.Game.Day.Config.StartHour);
            yield return ClimbStage.Wait(1f);
        }

        private static string Name(bool night) => night ? "_night" : "_day";

        private void Shoot(string name, bool night, Vector3 eye, Vector3 lookAt, float fov)
        {
            StyleCapture.Frame(stage.At(eye), stage.At(lookAt), fov);
            foreach (Light flash in stage.Game.Fx.GetComponentsInChildren<Light>())
            {
                flash.enabled = false;              // somebody taking a picture nearby would bleach this one
            }
            StyleCapture.Shot(name + Name(night), 1672, 941, false);
        }
    }
}
