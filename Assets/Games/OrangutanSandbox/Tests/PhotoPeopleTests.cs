using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// People in front of a stolen camera do something for the picture, its owner is cross, and all of it costs little. With
    /// OSB_SHOTS set it also saves what the player sees and the pictures themselves.
    /// </summary>
    public class PhotoPeopleTests
    {
        private const string Model = "PersonB_008", Owner = "PersonC_007";

        private readonly CosmeticStage stage = new();
        private GarbageWatch watch;

        private SandboxGame Game => stage.Game;
        private OrangutanController Ape => stage.Ape;
        private Viewfinder Photos => stage.Game.Photos;

        [UnitySetUp]
        public IEnumerator Open()
        {
            yield return stage.Open();
            watch = new GarbageWatch();
            if (StyleCapture.Active)
            {
                PanelShot.Stay(1920, 1080);
                yield return null;
                yield return null;
            }
        }

        [TearDown]
        public void Close()
        {
            watch.Dispose();
            stage.Close();
        }

        private Townsperson Person(string name) => Game.Level.People.First(p => p.name == name);

        /// <summary>Looks at somebody from here with the camera of somebody else, once it is up.</summary>
        private IEnumerator LookAt(Townsperson who, Vector3 from, float up = 1.15f)
        {
            Ape.Teleport(who.transform.position + from);
            yield return StyleCapture.Wait(0.3f);
            if (!Ape.HoldsCamera)
            {
                PhotoStage.Give(Game, Game.Level.People.First(p => p != who && p.Things.Slots.Any(s => s.Item.Item.IsCamera) && (p.transform.position - who.transform.position).magnitude > 12f));
            }
            Aim(who.transform.position + Vector3.up * up);
            Game.Cam.Snap();
            Ape.RaiseCamera();
            yield return PhotoStage.Until(() => Photos.Share >= 1f, 2f);
            Assert.AreEqual(1f, Photos.Share);
        }

        private void Aim(Vector3 at)
        {
            Vector3 to = at - (Ape.IsPhotographing ? Photos.Lens.transform.position : Ape.Centre + Vector3.up * 0.4f);
            float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            if (Ape.IsPhotographing)
            {
                Game.Cam.ExternalLook = new Vector2(Mathf.DeltaAngle(Game.Cam.Yaw, yaw), Game.Cam.Pitch - pitch) / Photos.Config.LookSpeed;
            }
            else
            {
                Game.Cam.Yaw = yaw;
                Game.Cam.Pitch = pitch;
            }
        }

        private IEnumerator Click(string name = null)
        {
            Game.Cam.ExternalLook = Vector2.zero;
            int before = Photos.Taken;
            Assert.IsTrue(Photos.Shoot(), "The button does nothing");
            yield return PhotoStage.Until(() => Photos.Taken > before, 1f);
            if (name != null)
            {
                yield return null;
                StyleCapture.Shot(name + "_flash", 1920, 1080);
                yield return StyleCapture.Wait(0.5f);
                StyleCapture.Shot(name + "_card", 1920, 1080);
            }
            yield return PhotoStage.Until(() => !Photos.IsSaving, 5f);
            if (name != null && StyleCapture.Active)
            {
                System.IO.File.Copy(Photos.Album.Files[^1], System.IO.Path.Combine(StyleCapture.Folder, name + "_photo.jpg"), true);
            }
            yield return StyleCapture.Wait(0.4f);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator PeopleDoSomethingForThePicture()
        {
            Townsperson who = Person(Model);
            who.Posted = 270f;
            yield return LookAt(who, new Vector3(-3.6f, 0.02f, 0.3f));
            Game.Cam.ExternalLook = Vector2.zero;
            var seen = new HashSet<Reaction>();
            yield return PhotoStage.Until(() => who.IsPosing, 4f);
            Assert.IsTrue(who.IsPosing, "Does nothing: " + who.Describe());
            for (float end = Time.time + 13f; Time.time < end;)
            {
                Aim(who.transform.position + Vector3.up * 1.15f);
                bool isNew = who.IsPosing && who.StateTime > 0.6f && seen.Add(who.Reaction);
                if (isNew)
                {
                    Assert.AreEqual(who.Reaction == Reaction.HideFace, Mathf.Abs(Mathf.DeltaAngle(who.HeadYaw, 270f)) > 30f, "Only who hides looks away, and " + who.Reaction + " looks to " + who.HeadYaw);
                    yield return Click("person_" + who.Reaction);
                }
                yield return null;
            }
            Debug.Log("[Photo] for the picture: " + string.Join(", ", seen));
            Assert.GreaterOrEqual(seen.Count, 2, "Always the same");
            Ape.LowerCamera();
            yield return StyleCapture.Wait(1.6f);
            Assert.IsFalse(who.Reaction is Reaction.Pose or Reaction.HideFace, "Still stands like that: " + who.Describe());
        }

        [UnityTest]
        public IEnumerator TheOwnerIsNotAmused()
        {
            Townsperson who = Game.Level.People.First(p => p.Things.Slots.Any(s => s.Item.Item.IsCamera));
            who.Posted = 270f;
            Ape.Teleport(who.transform.position + new Vector3(-3.5f, 0.02f, 0.2f));
            yield return StyleCapture.Wait(0.3f);
            Belonging camera = who.Things.Slots.First(s => s.Item.Item.IsCamera).Item;
            Assert.IsTrue(Ape.Receive(who.Things.Snatch(camera, Ape.transform).Item));
            Aim(who.transform.position + Vector3.up);
            Ape.RaiseCamera();
            for (float end = Time.time + 3f; Time.time < end;)
            {
                Assert.IsFalse(who.IsPosing, "Smiles for the thief");
                yield return null;
            }
            Assert.IsTrue(who.Reaction is Reaction.Protest or Reaction.Complain || who.Things.Chasing, who.Describe());
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ASelfieAndTheView()
        {
            Townsperson who = Person(Model);
            who.Posted = 270f;
            yield return LookAt(who, new Vector3(-3.6f, 0.02f, 1.2f));
            Game.Cam.ExternalLook = Vector2.zero;
            StyleCapture.Shot("viewfinder", 1920, 1080);
            Ape.LowerCamera();
            yield return StyleCapture.Wait(0.5f);
            // the back to somebody, who is then in the picture as well
            Ape.Teleport(who.transform.position + new Vector3(-2.4f, 0.02f, -0.7f));
            yield return StyleCapture.Wait(0.2f);
            Game.Cam.Yaw = 270f;
            Game.Cam.Pitch = 0f;
            Ape.RaiseCamera(true);
            yield return PhotoStage.Until(() => Photos.Share >= 1f, 2f);
            yield return StyleCapture.Wait(1.5f);
            Assert.IsTrue(Ape.IsSelfie);
            StyleCapture.Shot("viewfinder_selfie", 1920, 1080);
            yield return Click("selfie");
            // from the side: what the other player sees
            Camera view = StyleCapture.Frame(Ape.Centre + new Vector3(-0.6f, 0.5f, -2.6f), Ape.Centre + Vector3.up * 0.2f, 45f);
            Assert.IsNotNull(view);
            StyleCapture.Shot("holding_selfie", 1280, 800, false);
        }

        /// <summary>Four pictures one after the other: the frames in which they are drawn and copied stay short.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator TakingOneCostsLittle()
        {
            yield return LookAt(Person(Model), new Vector3(-3.6f, 0.02f, 0.3f));
            Game.Cam.ExternalLook = Vector2.zero;
            yield return Click();       // the first one makes the buffers
            yield return new WaitForSecondsRealtime(0.8f);
            using var draw = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "Photo.Draw", 64);
            using var copy = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "Photo.Copy", 64);
            int drawn = 0;
            void Count(UnityEngine.Rendering.ScriptableRenderContext _, Camera c) => drawn += c == Photos.Lens && c.targetTexture != null ? 1 : 0;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += Count;
            double longestDraw = 0d, longestCopy = 0d;
            for (int i = 0; i < 4; i++)
            {
                int before = Photos.Taken;
                Assert.IsTrue(Photos.Shoot());
                for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end || Photos.IsSaving;)
                {
                    yield return null;
                    longestDraw = System.Math.Max(longestDraw, draw.LastValue * 1e-6);
                    longestCopy = System.Math.Max(longestCopy, copy.LastValue * 1e-6);
                }
                Assert.AreEqual(before + 1, Photos.Taken);
            }
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= Count;
            Debug.Log("[Photo] drawn in place of the screen: " + drawn + " of 4");
            Debug.Log("[Photo] draw " + longestDraw.ToString("0.00") + " ms, copy " + longestCopy.ToString("0.00") + " ms at the most");
            Assert.Greater(longestDraw, 0d, "Nothing was measured");
            Assert.Less(longestDraw, 5d);
            Assert.Less(longestCopy, 5d);

            // and nothing at all while only looking
            float turn = 0f;
            yield return StyleCapture.Wait(2.5f);
            yield return watch.Run(300, () => Game.Cam.ExternalLook = new Vector2(Mathf.Sin(turn += 0.05f), 0f));
            Debug.Log("[Photo] while looking: " + watch.Describe());
            Assert.Greater(watch.Seen, 0);
            CollectionAssert.IsEmpty(watch.Habits, watch.Describe());
        }
    }
}
