using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Pictures of the golf course from the places of the three reference pictures, by day and at 20:00, and what they cost to draw.
    /// They are only made when OSB_SHOTS names a folder.
    /// </summary>
    [TestFixture(false)]
    [TestFixture(true)]
    public class GolfViewTests
    {
        private readonly GolfStage stage;

        /// <summary>Everything here has to work in the town as well as in the test scene of the place.</summary>
        public GolfViewTests(bool isInTown) => stage = new GolfStage(isInTown);

        [TearDown]
        public void CleanUp() => Time.captureFramerate = 0;

        /// <summary>The new pieces where they stand, for the report.</summary>
        [UnityTest]
        public IEnumerator AroundTheLine([Values(false, true)] bool night)
        {
            yield return Begin(night);
            yield return stage.Stand(GolfStage.Ground(-156f, 9f), GolfStage.North);
            Shoot("above", night, new Vector3(-146f, 32f, -16f), new Vector3(-146f, 0f, 7f), 50f);
            Shoot("steps", night, new Vector3(-158.5f, 3.6f, 5.5f), new Vector3(-151f, 3f, 12f), 55f);
            Shoot("crossbeam_0", night, new Vector3(-155.5f, 3.2f, 3.5f), new Vector3(-150f, 3.6f, 11f), 55f);
            Shoot("crossbeam_1", night, new Vector3(-144.5f, 2.8f, -5.5f), new Vector3(-138f, 3f, 1.5f), 55f);
            Shoot("lookout", night, new Vector3(-131f, 3f, -6.5f), new Vector3(-137f, 2.4f, 1f), 55f);
            Shoot("low_fence", night, new Vector3(-158f, 3f, -5f), new Vector3(-151f, 1f, 1f), 55f);
            Shoot("holds", night, new Vector3(-150.5f, 3.4f, 13.5f), new Vector3(-143f, 4.6f, 5f), 60f);
        }

        /// <summary>First target: over a timber fence with the shelter, the path and the cart behind it. Seen from the other side, because here the shelter lies east of the path.</summary>
        [UnityTest]
        public IEnumerator BankVault([Values(false, true)] bool night)
        {
            yield return Begin(night);
            Park(new Vector3(-149.2f, 0f, 16.6f), -1f);
            yield return stage.Stand(GolfStage.Ground(-152.6f, 5.8f), -GolfStage.West);
            stage.Ape.ExternalMove = -GolfStage.West;
            yield return ClimbStage.Until(() => stage.Ape.Offer == TraverseOffer.Vault, 3f);
            stage.Ape.PressTraverse();
            yield return ClimbStage.Until(() => stage.Ape.State == ApeState.Vault && stage.Ape.MoveShare > 0.45f, 1f);
            Assert.AreEqual(ApeState.Vault, stage.Ape.State, stage.Where);
            Shoot("t1_vault", night, new Vector3(-146.9f, 2.9f, 3.0f), new Vector3(-149.6f, 2.9f, 8.2f), 62f);
            yield return null;                      // the picture itself would be counted as well
            StyleCapture.Cost(Place + "t1_vault" + Name(night));
        }

        /// <summary>The same target at the stone bank: over the rail and down to the path.</summary>
        [UnityTest]
        public IEnumerator BankJump([Values(false, true)] bool night)
        {
            yield return Begin(night);
            Park(new Vector3(-147.9f, 0f, 11.6f), 1f);
            yield return stage.Stand(GolfStage.Ground(-155.2f, 17.7f), -GolfStage.West);
            stage.Ape.ExternalMove = -GolfStage.West;
            yield return ClimbStage.Until(() => stage.Ape.transform.position.x > -153.75f, 3f);
            stage.Ape.PressTraverse();
            yield return ClimbStage.Until(() => stage.Ape.transform.position.x > -153.1f, 1f);
            Shoot("t1_bank", night, new Vector3(-150.9f, 6.5f, 22.4f), new Vector3(-151.4f, 5.3f, 15f), 58f);
        }

        /// <summary>Second target: hanging from the end of the shelter beam, the bough ahead and the cart below.</summary>
        [UnityTest]
        public IEnumerator ShelterSwing([Values(false, true)] bool night)
        {
            yield return Begin(night);
            Park(new Vector3(-146.0f, 0f, 4.0f), 1f);
            stage.Ape.HangFrom(stage.Hold("ShelterBeam_South"), new Vector3(-144.7f, 4.66f, 8.6f));
            Vector3 way = GolfStage.Towards(stage.Ape.HoldPoint, stage.Hold("Bough_0").Position);
            stage.Ape.ExternalMove = way;
            yield return ClimbStage.Wait(1.4f);
            yield return ClimbStage.Until(() => Vector3.Dot(stage.Ape.Centre - stage.Ape.HoldPoint, way) > 0.35f && Vector3.Dot(stage.Ape.Velocity, way) > 0f, 3f);
            Shoot("t2_swing", night, new Vector3(-147.2f, 3.7f, 12.0f), new Vector3(-145.9f, 3.5f, 5f), 56f);
            yield return null;
            StyleCapture.Cost(Place + "t2_swing" + Name(night));
        }

        /// <summary>Third target: at the wheel in the bend, seen from ahead, on both sides of the shelter.</summary>
        [UnityTest]
        public IEnumerator CartDrive([Values(false, true)] bool night)
        {
            yield return Begin(night);
            yield return stage.Drive(new Vector3(-146.9f, 0f, 7f), true, 8f);
            yield return ClimbStage.Until(() => { stage.Steer(true, 9f); return stage.Cart.transform.position.z > 18.2f; }, 4f);
            Shoot("t3_drive", night, Ahead(4.6f, 1.6f, 0.6f), stage.Cart.transform.position + Vector3.up * 1.35f, 58f);
            yield return null;
            StyleCapture.Cost(Place + "t3_drive" + Name(night));
            StyleCapture.Release();
            yield return stage.Drive(new Vector3(-147.9f, 0f, 11f), false, 8f);
            yield return ClimbStage.Until(() => { stage.Steer(false, 9f); return stage.Cart.transform.position.z < 1.6f; }, 4f);
            Shoot("t3_drive_south", night, Ahead(4.6f, 1.6f, -0.6f), stage.Cart.transform.position + Vector3.up * 1.35f, 58f);
        }

        /// <summary>How it steers and leans: straight on, full left and full right at two speeds, from ahead and through the camera of the player.</summary>
        [UnityTest]
        public IEnumerator SteeringAndLean([Values(5f, 11f)] float speed)
        {
            yield return Begin(false);
            foreach (float turn in new[] { 0f, -1f, 1f })
            {
                yield return stage.Drive(new Vector3(-147.4f, 0f, 9.3f), true, speed);
                float until = Time.time + 0.45f;
                yield return ClimbStage.Until(() => { stage.Cart.Drive(1f, turn, false); return Time.time > until; }, 1f);
                OrangutanPose pose = stage.Ape.GetComponent<OrangutanPose>();
                string name = "lean_" + speed.ToString("0") + (turn < 0f ? "_left" : turn > 0f ? "_right" : "_straight");
                float body = Vector3.SignedAngle(stage.Cart.transform.up, Vector3.ProjectOnPlane(pose.BodyUp, stage.Cart.transform.forward), stage.Cart.transform.forward);
                float cart = Vector3.SignedAngle(Vector3.up, Vector3.ProjectOnPlane(stage.Cart.transform.up, stage.Cart.transform.forward), stage.Cart.transform.forward);
                Debug.Log("[Golf] " + name + ": " + stage.Cart.Speed.ToString("0.0") + " m/s, body leans " + body.ToString("0.0") + " degrees in the seat, the cart itself " + cart.ToString("0.0") + ", turning " + (stage.Cart.Body.angularVelocity.y * Mathf.Rad2Deg).ToString("0") + " degrees a second");
                Shoot(name, false, Ahead(3.6f, 1.7f, 0.5f), stage.Cart.transform.position + Vector3.up * 1.15f, 50f);
                StyleCapture.Release();
                yield return null;
                StyleCapture.Shot(Place + name + "_player", 1280, 720, false);
            }
        }

        /// <summary>The first view with nothing of the new line in it: what the town behind it costs.</summary>
        [UnityTest]
        public IEnumerator TheCourseWithoutTheLine([Values(false, true)] bool night)
        {
            yield return Begin(night);
            (string name, Vector3 eye, Vector3 at, float fov)[] views = { ("view_north", new Vector3(-150.9f, 6.5f, 22.4f), new Vector3(-151.0f, 4.9f, 15f), 58f), ("view_south", new Vector3(-141.5f, 3.2f, -6.5f), new Vector3(-144f, 3f, 6f), 62f) };
            foreach (bool without in new[] { false, true })
            {
                stage.Line.gameObject.SetActive(!without);
                foreach ((string name, Vector3 eye, Vector3 at, float fov) in views)
                {
                    StyleCapture.Frame(eye, at, fov);
                    yield return null;
                    StyleCapture.Cost(Place + name + (without ? "_without" : "_with") + Name(night));
                    StyleCapture.Shot(Place + name + (without ? "_without" : "_with") + Name(night), 1280, 720, false);
                }
            }
        }

        private Vector3 Ahead(float far, float up, float beside)
        {
            Vector3 way = GolfStage.Flat(stage.Cart.transform.forward).normalized;
            return stage.Cart.transform.position + way * far + Vector3.Cross(Vector3.up, way) * beside + Vector3.up * up;
        }

        /// <summary>The empty cart stands on the path where the picture wants it.</summary>
        private void Park(Vector3 near, float way)
        {
            LoopPath loop = stage.Path;
            float s = loop.Closest(near, out _);
            stage.Cart.Place(loop.At(s) + Vector3.up * 0.2f, Quaternion.LookRotation((loop.At(s + 1f) - loop.At(s)) * way));
        }

        private IEnumerator Begin(bool night)
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("Pictures only: set OSB_SHOTS");
            }
            yield return stage.Load();
            stage.Game.Highlight.gameObject.SetActive(false);      // the targets show no ring
            stage.Game.Day.Hold(night ? 20f : stage.Game.Day.Config.StartHour);
            yield return ClimbStage.Wait(1f);
        }

        private string Place => stage.IsInTown ? "town_" : "";

        private static string Name(bool night) => night ? "_20h" : "_day";

        private void Shoot(string name, bool night, Vector3 eye, Vector3 at, float fov)
        {
            StyleCapture.Frame(eye, at, fov);
            StyleCapture.Shot(Place + name + Name(night), 1280, 720, false);
        }
    }
}
