using System.Collections;
using System.Linq;
using NUnit.Framework;
using OrangutanSandbox;
using OrangutanSandbox.Coop;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace Orangutan.Playtest.Tests
{
    /// <summary>
    /// A stolen camera in a shared town. The own orangutan takes the picture and its reports, packed and unpacked, go to a second
    /// one with another camera: that one shows what the other window would show. People there pose for it as well.
    /// </summary>
    public sealed class CoopPhotoTests : CoopTownFixture
    {
        private const float SendInterval = 1f / 30f;

        private CoopItems items;
        private OrangutanPose own, shown;
        private RemoteOrangutan partner;
        private SharedItem mine, theirs;
        private float sentAt;

        private static double Now() => CoopTime.Partner.Hear(CoopTime.Clock, CoopTime.Now);

        private IEnumerator Open()
        {
            yield return OpenTown();
            Town.Ape.ExternalInput = true;
            own = Town.Ape.GetComponent<OrangutanPose>();
            items = Object.FindAnyObjectByType<CoopItems>();
            SharedItem[] cameras = items.Items.Where(i => i.Prop.IsCamera).ToArray();
            mine = cameras[0];
            theirs = cameras[1];
            yield return WaitFor(() => Town.Ape.State == ApeState.Ground);
            Assert.IsTrue(Town.Ape.Receive(mine.Prop));

            NetworkObject made = Object.Instantiate(OrangutanPrefab(), Town.Ape.transform.position, Quaternion.identity);
            partner = made.GetComponent<RemoteOrangutan>();
            shown = made.GetComponent<OrangutanPose>();
            shown.enabled = partner.enabled = true;
            partner.Begin(Town, 2);
            partner.PassThrough(Town.Ape.GetComponent<CapsuleCollider>());
            foreach (KeepDistance one in Object.FindObjectsByType<KeepDistance>(FindObjectsInactive.Include))
            {
                one.enabled = false;        // it is shown where the own one is, and would push it away
            }
            Town.Join(partner);
            items.Receive(new ItemEvent(theirs.Index, (byte)(theirs.Turn + 1), ItemEvent.Orangutan, theirs.Prop.transform.position, theirs.Prop.transform.rotation, CoopTime.Clock), Now());
            yield return Watch(2f, () => partner.Carried == theirs.Prop);
            Assert.AreSame(theirs.Prop, partner.Carried);
            Town.Feedback.Reported += Tell;
        }

        private static T Sent<T>(T value) where T : INetworkSerializable, new()
        {
            using var writer = new FastBufferWriter(256, Allocator.Temp);
            writer.WriteNetworkSerializable(value);
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadNetworkSerializable(out T received);
            return received;
        }

        private void Tell(SandboxFeedback.Report moment)
        {
            MomentReport received = Sent(new MomentReport(moment, CoopTime.Clock));
            Assert.IsTrue(received.IsValid, "the other window throws it away");
            Assert.AreEqual(Moment.Photo, received.Read().Moment);
            partner.Receive(received);
        }

        private IEnumerator Watch(float seconds, System.Func<bool> done = null)
        {
            for (float end = Time.unscaledTime + seconds; Time.unscaledTime < end && (done == null || !done());)
            {
                yield return null;
                if (Time.unscaledTime - sentAt >= SendInterval - Time.unscaledDeltaTime * 0.5f)
                {
                    sentAt = Time.unscaledTime;
                    partner.Receive(Sent(OrangutanSnapshot.Take(Town.Ape, own, Town.Level, CoopTime.Clock)));
                }
            }
        }

        [UnityTest]
        public IEnumerator TheOtherWindowSeesTheCameraGoUpAndTheFlash()
        {
            yield return Open();
            yield return Watch(0.5f);
            Assert.IsFalse(partner.IsPhotographing);
            Town.Ape.RaiseCamera();
            yield return Watch(1f, () => partner.IsPhotographing);
            Assert.IsTrue(partner.IsPhotographing, "it does not see the camera go up");
            Assert.IsFalse(partner.Blowing);
            yield return Watch(0.4f);
            float gap = Vector3.Distance(theirs.Prop.transform.position, shown.HeadSocket.position);
            Assert.Less(gap, 0.6f, "not in front of its face");

            Light flash = Town.Fx.GetComponentsInChildren<Light>(true).First();
            yield return Watch(1f, () => Town.Photos.Share >= 1f);
            flash.enabled = false;
            Assert.IsTrue(Town.Photos.Shoot());
            flash.enabled = false;      // the own one is not what is looked for
            yield return Watch(1f, () => flash.enabled);
            Assert.IsTrue(flash.enabled, "no flash in the other window");
            Assert.AreEqual(1, Town.Photos.Taken, "the picture of the other one lands here as well");

            Town.Ape.RaiseCamera(true);
            yield return Watch(1f, () => partner.IsSelfie);
            Assert.IsTrue(partner.IsSelfie);
            Assert.IsFalse(partner.ReachingCart, "the same bit means something else there");
            Town.Ape.LowerCamera();
            yield return Watch(1f, () => !partner.IsPhotographing);
            Assert.IsFalse(partner.IsPhotographing);
            Town.Feedback.Reported -= Tell;
        }

        [UnityTest]
        public IEnumerator PeoplePoseForTheOtherOneToo()
        {
            yield return Open();
            Townsperson who = Town.Level.People.First(p => p.name == "PersonB_008" && !p.Things.Owns(mine.Prop) && !p.Things.Owns(theirs.Prop));
            who.Posted = 270f;
            Town.Ape.Teleport(who.transform.position + new Vector3(-3.6f, 0.05f, 0.3f));
            yield return Watch(0.5f);
            Vector3 to = who.transform.position + Vector3.up * 1.2f - (Town.Ape.Centre + Vector3.up * 0.4f);
            Town.Cam.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            Town.Cam.Pitch = 0f;
            Town.Ape.RaiseCamera();
            yield return Watch(1f, () => partner.IsPhotographing);
            Town.Leave(Town.Ape);       // only the one of the other window is left to pose for
            yield return Watch(5f, () => who.IsPosing);
            Assert.IsTrue(who.IsPosing, who.Describe());
            Town.Feedback.Reported -= Tell;
        }
    }
}
