using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Pictures of the working pier from the places of the three reference pictures, by day and at 20:00, and what they cost to draw.
    /// They are only made when OSB_SHOTS names a folder.
    /// </summary>
    [TestFixture(false)]
    [TestFixture(true)]
    public class MarinaViewTests
    {
        private readonly MarinaStage stage;

        /// <summary>Everything here has to work in the town as well as in the test scene of the place.</summary>
        public MarinaViewTests(bool isInTown) => stage = new MarinaStage(isInTown);

        [TearDown]
        public void CleanUp() => Time.captureFramerate = 0;

        /// <summary>On the seaward side of the pier, one hand on the cap.</summary>
        [UnityTest]
        public IEnumerator DockClimb([Values(false, true)] bool night)
        {
            yield return Begin(night);
            yield return stage.Stand(-1.9f, MarinaStage.DockTop, -15.6f, MarinaStage.North);
            stage.Ape.ExternalMove = MarinaStage.North;
            yield return ClimbStage.Until(() => stage.Here.z > -14.75f, 1f);
            stage.Ape.PressTraverse();
            yield return ClimbStage.Until(() => stage.Ape.State == ApeState.Air && stage.Ape.Offer == TraverseOffer.Climb || stage.Ape.State == ApeState.Climb, 1f);
            stage.Ape.PressTraverse();
            yield return ClimbStage.Until(() => stage.Ape.State == ApeState.Climb, 0.6f);
            Assert.AreEqual(ApeState.Climb, stage.Ape.State, stage.Where);
            yield return ClimbStage.Up(stage.Ape, () => stage.Here.y > 0.35f, 3f);
            stage.Ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(0.4f);
            Shoot("1_dock_climb", night, new Vector3(-4.9f, 0.8f, -16.6f), new Vector3(1.6f, 1.5f, -9.6f), 52f);
            yield return null;                      // the picture itself would be counted as well
            StyleCapture.Cost(Place + "1_dock_climb" + Name(night));
        }

        /// <summary>On the jib over the water, on the way to the shed.</summary>
        [UnityTest]
        public IEnumerator DavitSwing([Values(false, true)] bool night)
        {
            yield return Begin(night);
            stage.Hang(4.7f);
            stage.Ape.ExternalMove = MarinaStage.East;
            yield return ClimbStage.Wait(1.5f);
            yield return ClimbStage.Until(() => Mathf.Abs(stage.Ape.Centre.x - stage.Ape.HoldPoint.x) < 0.15f && stage.Ape.Velocity.x > 0f, 3f);
            Shoot("2_davit_swing", night, new Vector3(1.0f, 4.8f, -12.6f), new Vector3(6.8f, 3.9f, -6.2f), 58f);
            yield return null;
            StyleCapture.Cost(Place + "2_davit_swing" + Name(night));
        }

        /// <summary>Just down from the pier, on hands and feet on the low dock.</summary>
        [UnityTest]
        public IEnumerator DockLanding([Values(false, true)] bool night)
        {
            yield return Begin(night);
            yield return stage.Stand(2.4f, MarinaStage.DeckTop, -11.4f, stage.At(1f, 0f, -0.6f) - stage.At(0f, 0f, 0f));
            stage.Ape.ExternalMove = new Vector3(0.62f, 0f, -0.78f);
            yield return ClimbStage.Until(() => stage.Here.z < -12.25f, 2f);
            stage.Ape.PressTraverse();
            yield return stage.Land(5.3f, -15.4f, new Vector3(0.75f, 0f, -0.65f));
            yield return ClimbStage.Wait(0.1f);
            Debug.Log("[Marina] landed " + stage.Where);
            Vector3 at = stage.Here;
            Shoot("3_dock_landing", night, new Vector3(at.x - 0.5f, 0.5f, at.z - 3.5f), new Vector3(at.x + 0.45f, 0.4f, at.z), 52f);
            yield return null;
            StyleCapture.Cost(Place + "3_dock_landing" + Name(night));
        }

        /// <summary>From outside and from above, for the report and for placing it in the town.</summary>
        [UnityTest]
        public IEnumerator AroundThePier([Values(false, true)] bool night)
        {
            yield return Begin(night);
            yield return stage.Stand(-5.8f, 0.14f, 1.5f, MarinaStage.South);
            Shoot("over_the_water", night, new Vector3(-9f, 9f, -30f), new Vector3(7f, 1.5f, -8f), 48f);
            Shoot("from_the_boardwalk", night, new Vector3(-7.5f, 2.2f, 6f), new Vector3(4f, 1.4f, -9f), 58f);
            Shoot("shed_front", night, new Vector3(6.2f, 4.6f, -9.6f), new Vector3(13f, 3.7f, -7.6f), 60f);
            Shoot("from_the_shed", night, new Vector3(13.4f, 3.7f, -9.6f), new Vector3(2f, 3.6f, -7.4f), 60f);
            Shoot("above", night, new Vector3(-16f, 30f, -44f), new Vector3(8f, 0f, -3f), 45f);
        }

        /// <summary>The same view without the pier: what the town behind it costs.</summary>
        [UnityTest]
        public IEnumerator TheTownWithoutIt([Values(false, true)] bool night)
        {
            yield return Begin(night);
            StyleCapture.Frame(stage.At(-9f, 9f, -30f), stage.At(7f, 1.5f, -8f), 48f);
            yield return null;
            StyleCapture.Cost(Place + "with_the_pier" + Name(night));
            stage.Marina.gameObject.SetActive(false);
            yield return null;
            StyleCapture.Cost(Place + "without_the_pier" + Name(night));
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

        private string Place => stage.IsInTown ? "town_" : "";

        private static string Name(bool night) => night ? "_night" : "_day";

        private void Shoot(string name, bool night, Vector3 eye, Vector3 lookAt, float fov)
        {
            StyleCapture.Frame(stage.At(eye.x, eye.y, eye.z), stage.At(lookAt.x, lookAt.y, lookAt.z), fov);
            foreach (Light flash in stage.Game.Fx.GetComponentsInChildren<Light>())
            {
                flash.enabled = false;              // people take pictures too, and theirs would bleach this one
            }
            StyleCapture.Shot(Place + name + Name(night), false);
        }
    }
}
