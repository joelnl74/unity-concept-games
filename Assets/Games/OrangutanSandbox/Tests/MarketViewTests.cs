using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Pictures of the supermarket from the places of the three reference pictures, by day and at 20:00, and what they cost to draw.
    /// They are only made when OSB_SHOTS names a folder.
    /// </summary>
    public class MarketViewTests
    {
        private readonly MarketStage stage = new MarketStage();

        [TearDown]
        public void CleanUp() => Time.captureFramerate = 0;

        [UnityTest]
        public IEnumerator EndcapClimb([Values(false, true)] bool night)
        {
            yield return Begin(night);
            yield return stage.Stand(5.9f, 0f, 6.7f, stage.Way(0f, 1f));
            stage.Ape.ExternalMove = stage.Way(0f, 1f);
            yield return ClimbStage.Until(() => stage.Ape.Offer == TraverseOffer.Climb, 2f);
            stage.Ape.PressTraverse();
            yield return ClimbStage.Until(() => stage.Ape.State == ApeState.Climb, 0.5f);
            yield return ClimbStage.Up(stage.Ape, () => stage.Here.y > 0.7f, 3f);
            stage.Ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(0.4f);
            Shoot("endcap", night, new Vector3(10.4f, 2.3f, 4.75f), new Vector3(0f, 2.35f, 6.1f), 50f);
            yield return null;                      // the picture itself would be counted as well
            StyleCapture.Cost("endcap" + Name(night));
        }

        /// <summary>Swinging away over the aisle while below the trolley has just run into the crates.</summary>
        [UnityTest]
        public IEnumerator BarSwing([Values(false, true)] bool night)
        {
            yield return Begin(night);
            Shopper(3.1f, 6.7f, 1f, -0.4f);
            stage.Ape.HangFrom(stage.Market.Find("Crossbars/MarketCrossbar_1").GetComponentInChildren<Grip>(), stage.At(5.9f, 3.75f, 4.9f));
            stage.Ape.ExternalMove = stage.Way(-1f, 0f);
            yield return ClimbStage.Wait(1.5f);
            Shove();
            yield return ClimbStage.Until(() => Spilled >= 5, 2f);
            Assert.GreaterOrEqual(Spilled, 5, "The crate has not tipped, so the picture would not show it");
            yield return ClimbStage.Wait(0.3f);
            yield return ClimbStage.Until(() => Vector3.Dot(stage.Ape.Centre - stage.Ape.HoldPoint, stage.Way(-1f, 0f)) > 0.45f && Vector3.Dot(stage.Ape.Velocity, stage.Way(-1f, 0f)) > 0f, 2f);
            Shoot("swing", night, new Vector3(9.25f, 2.6f, 4.6f), new Vector3(0f, 1.55f, 5.6f), 60f);
            yield return null;                      // the picture itself would be counted as well
            StyleCapture.Cost("swing" + Name(night));
        }

        /// <summary>At a run through the aisle, past the fruit that has just come out of the crates.</summary>
        [UnityTest]
        public IEnumerator AisleBound([Values(false, true)] bool night)
        {
            yield return Begin(night);
            Shopper(4.3f, 6.8f, 0.5f, -1f);
            yield return stage.Stand(4.9f, 0f, 3.3f, stage.Way(0f, 1f));
            Shove();
            yield return ClimbStage.Until(() => Spilled >= 5, 2f);
            Assert.GreaterOrEqual(Spilled, 5, "The crate has not tipped, so the picture would not show it");
            yield return ClimbStage.Wait(0.35f);
            stage.Ape.ExternalMove = stage.Way(0f, 1f);
            yield return ClimbStage.Until(() => stage.Here.z > 3.93f, 3f);
            Shoot("aisle", night, new Vector3(7.8f, 1.05f, 4.6f), new Vector3(0f, 1.2f, 5.3f), 54f);
            yield return null;                      // the picture itself would be counted as well
            StyleCapture.Cost("aisle" + Name(night));
        }

        /// <summary>From outside, from above and from the upper floor, for the report.</summary>
        [UnityTest]
        public IEnumerator AroundTheHouse([Values(false, true)] bool night)
        {
            yield return Begin(night);
            yield return stage.Stand(9.9f, 0f, -3f, stage.Way(0f, 1f));
            Shoot("street", night, new Vector3(17f, 4.5f, -15f), new Vector3(1f, 3.6f, 4f), 48f);
            Shoot("front", night, new Vector3(-2f, 2.2f, -13f), new Vector3(1f, 3.4f, 4f), 55f);
            Shoot("above", night, new Vector3(34f, 34f, -34f), new Vector3(-2f, 0f, 8f), 45f);
            Shoot("upper", night, new Vector3(-10.8f, 5.7f, 12.5f), new Vector3(3f, 2.2f, 5f), 62f);
            Shoot("tills", night, new Vector3(7.4f, 2.0f, 9.7f), new Vector3(10.6f, 0.9f, 12.3f), 66f);
            Shoot("back_aisle", night, new Vector3(8.2f, 2.0f, 9.9f), new Vector3(-2f, 1.4f, 11.6f), 58f);
            Shoot("harbour", night, new Vector3(-3.5f, 2.0f, 6.9f), new Vector3(3f, 2.1f, -6f), 60f);
        }

        /// <summary>The same view with nothing of the supermarket in it: what the town behind it costs.</summary>
        [UnityTest]
        public IEnumerator TheTownWithoutIt([Values(false, true)] bool night)
        {
            yield return Begin(night);
            StyleCapture.Frame(stage.At(10.4f, 2.3f, 4.75f), stage.At(0f, 2.35f, 6.1f), 50f);
            foreach (Renderer r in stage.Market.GetComponentsInChildren<Renderer>())
            {
                r.enabled = false;
            }
            foreach (LODGroup g in stage.Market.GetComponentsInChildren<LODGroup>())
            {
                g.enabled = false;
            }
            yield return null;
            StyleCapture.Cost("without_the_market" + Name(night));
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

        /// <summary>Pieces of fruit from the crates that lie or roll on the floor.</summary>
        private int Spilled => stage.Market.Find("Loose").GetComponentsInChildren<PropItem>().Count(p => p.name.Contains("Apple") && stage.Seen(p.transform.position).y < 0.2f && Vector3.Distance(p.transform.position, p.Home) > 0.4f);

        /// <summary>Somebody pushes the trolley from the far side into the crates, so that the fruit rolls towards the picture.</summary>
        private void Shove()
        {
            PropItem[] loose = stage.Market.Find("Loose").GetComponentsInChildren<PropItem>();
            Vector3 was = loose.First(p => p.name.StartsWith("Trolley")).transform.position, from = stage.At(1.5f, 0.03f, 5.5f);
            Quaternion turn = Quaternion.Euler(0f, 180f, 0f);
            foreach (PropItem p in loose.Where(p => p.name.StartsWith("Trolley") || p.name.StartsWith("Orange")))
            {
                p.transform.SetPositionAndRotation(from + turn * (p.transform.position - was), turn * p.transform.rotation);
                p.Body.position = p.transform.position;
                p.Body.rotation = p.transform.rotation;
                p.Body.linearVelocity = stage.Way(1f, 0f) * 6f;
            }
        }

        /// <summary>Lets the first shopper stand where the picture wants somebody, and look that way.</summary>
        private void Shopper(float x, float z, float lookX, float lookZ)
        {
            Townsperson person = stage.Game.Level.People.First(p => p.name.StartsWith("PersonA"));
            Vector3 way = stage.Way(lookX, lookZ), at = stage.At(x, 0.03f, z);
            person.transform.position = at;
            person.GetComponent<Rigidbody>().position = at;
            person.Posted = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        }

        private static string Name(bool night) => night ? "_night" : "_day";

        private void Shoot(string name, bool night, Vector3 eye, Vector3 lookAt, float fov)
        {
            StyleCapture.Frame(stage.At(eye.x, eye.y, eye.z), stage.At(lookAt.x, lookAt.y, lookAt.z), fov);
            foreach (Light flash in stage.Game.Fx.GetComponentsInChildren<Light>())
            {
                flash.enabled = false;              // the shoppers take pictures too, and theirs would bleach this one
            }
            StyleCapture.Shot(name + Name(night), 1920, 1080, false);
        }
    }
}
