using System.Collections;
using System.IO;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// A stolen camera takes real pictures: up, look round, click, away again, with the keys and with a controller. Whatever
    /// happens meanwhile, the player gets the ordinary view and the keys back at once.
    /// </summary>
    public class PhotoTests
    {
        public enum Interruption { Jump, Pushed, TakenBack, Paused, Backpack, Cart, Swing, CallCart, PutDown, Broken, Teleported }

        private InputStage stage;
        private Keyboard keys;
        private Mouse mouse;
        private UnityEngine.InputSystem.Gamepad pad;

        private SandboxGame Game => stage.Game;
        private OrangutanController Ape => stage.Ape;
        private Viewfinder Photos => stage.Game.Photos;

        [UnitySetUp]
        public IEnumerator Open()
        {
            CosmeticStage.Forget();
            stage = new InputStage();
            yield return stage.Open();
            keys = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            pad = InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
            Game.Options.StopSaving();
            Game.Options.Reset();
            Ape.Teleport(PhotoStage.Roof);
            yield return new WaitForSeconds(0.6f);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            yield return stage.Close();
            CosmeticStage.Forget();
        }

        private IEnumerator Raise()
        {
            PhotoStage.Give(Game);
            yield return stage.Tap(mouse.rightButton);
            Assert.IsTrue(Ape.IsPhotographing, "The camera does not come up");
            yield return PhotoStage.Until(() => Photos.Share >= 1f, 1f);
            Assert.AreEqual(1f, Photos.Share);
        }

        private void AssertOrdinaryView(string when)
        {
            Assert.IsFalse(Ape.IsPhotographing, when + ": still looks through it");
            Assert.IsTrue(Game.Cam.enabled, when + ": the camera behind it stands still");
        }

        private IEnumerator AssertAway(string when)
        {
            AssertOrdinaryView(when);
            float from = Time.realtimeSinceStartup;
            yield return PhotoStage.Until(() => !Photos.Lens.enabled, 1f);
            Assert.IsFalse(Photos.Lens.enabled, when + ": still shows the view through it");
            Assert.IsTrue(Game.Cam.Cam.enabled, when + ": nothing draws the ordinary view");
            Assert.Less(Time.realtimeSinceStartup - from, 0.3f + 2f * Time.unscaledDeltaTime, when + ": took too long");
        }

        [UnityTest]
        public IEnumerator AimClickAndAway()
        {
            PhotoStage.Give(Game);
            float yaw = Game.Cam.Yaw, from = Time.realtimeSinceStartup;
            yield return stage.Tap(mouse.rightButton);
            yield return PhotoStage.Until(() => Photos.Share >= 1f, 1f);
            Assert.Less(Time.realtimeSinceStartup - from, 0.3f + 2f * Time.unscaledDeltaTime, "Up took too long");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(yaw, Game.Cam.Yaw)), 6f, "It looks somewhere else");
            stage.Slide(mouse, new Vector2(300f, 0f));
            yield return null;
            yield return null;
            Assert.Greater(Mathf.DeltaAngle(yaw, Game.Cam.Yaw), 8f, "The mouse does not turn it");

            yield return stage.Tap(mouse.leftButton);
            yield return PhotoStage.Until(() => Photos.Taken == 1, 1f);
            Assert.AreEqual(1, Photos.Taken);
            Assert.IsNotNull(Photos.CardShown, "No picture in the corner");
            Assert.Greater(Photos.Whiteness, 0.2f, "No flash");
            Assert.IsNotNull(Ape.Carried, "It threw the camera");
            yield return PhotoStage.Until(() => Photos.Album.Files.Count == 1, 5f);
            Assert.AreEqual(1, Photos.Album.Files.Count, "Not on the disk");
            byte[] jpg = File.ReadAllBytes(Photos.Album.Files[0]);
            var picture = new Texture2D(2, 2);
            Assert.IsTrue(picture.LoadImage(jpg));
            Assert.AreEqual(Photos.Config.Size, new Vector2Int(picture.width, picture.height));
            Debug.Log("[Photo] file of " + jpg.Length / 1024 + " kB, " + Path.GetFileName(Photos.Album.Files[0]));
            Assert.Less(jpg.Length, 400 * 1024);
            Color32[] pixels = picture.GetPixels32();
            Assert.Greater(pixels.Select(p => p.r / 16 * 256 + p.g / 16 * 16 + p.b / 16).Distinct().Count(), 40, "An empty picture");
            Object.Destroy(picture);

            yield return stage.Tap(mouse.rightButton);
            yield return AssertAway("The same key");
            yield return PhotoStage.Until(() => Photos.CardShown == null, 4f);
            Assert.IsNull(Photos.CardShown, "The card stays");
        }

        [UnityTest]
        public IEnumerator TheThrowingKeyRaisesItAndEscapeOnlyLowersIt()
        {
            PhotoStage.Give(Game);
            yield return stage.Tap(mouse.leftButton);
            Assert.IsTrue(Ape.IsPhotographing);
            Assert.AreEqual(0, Photos.Taken);
            yield return PhotoStage.Until(() => Photos.Share >= 1f, 1f);
            yield return stage.Tap(keys.escapeKey);
            yield return AssertAway("Escape");
            Assert.IsFalse(Game.Menus.IsOpen || ConceptRuntime.Paused, "Escape opened the menu as well");
            yield return stage.Tap(keys.escapeKey);
            Assert.IsTrue(ConceptRuntime.Paused, "The next one does not");
        }

        [UnityTest]
        public IEnumerator ItWalksAndTurnsAroundWhileLooking()
        {
            yield return Raise();
            Vector3 from = Ape.transform.position;
            stage.Down(keys.wKey);
            yield return new WaitForSeconds(0.5f);
            stage.Up(keys.wKey);
            Vector3 went = Ape.transform.position - from;
            Assert.Greater(Vector3.Dot(went, Vector3.ProjectOnPlane(Ape.AimForward, Vector3.up).normalized), 0.3f, "It does not walk where it looks");
            Assert.Less(went.magnitude, 3f, "It runs");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(Ape.Facing, Game.Cam.Yaw)), 5f, "The body looks the other way");
            Vector3 aim = Ape.AimForward;
            yield return stage.Tap(keys.fKey);
            yield return null;
            Assert.IsTrue(Ape.IsSelfie);
            Assert.Less(Vector3.Dot(Photos.Lens.transform.forward, aim), -0.9f, "A selfie looks back");
            yield return stage.Tap(mouse.leftButton);
            yield return PhotoStage.Until(() => Photos.Taken == 1, 1f);
            Assert.AreEqual(Photos.Config.SelfieCaption, Photos.CardShown);
            yield return stage.Tap(keys.fKey);
            Assert.IsFalse(Ape.IsSelfie);
            Assert.IsTrue(Ape.IsPhotographing);
        }

        [UnityTest]
        public IEnumerator AControllerDoesItAll()
        {
            PhotoStage.Give(Game);
            yield return stage.Tap(pad.leftTrigger);
            Assert.IsTrue(Ape.IsPhotographing);
            yield return PhotoStage.Until(() => Photos.Share >= 1f, 1f);
            float yaw = Game.Cam.Yaw;
            stage.Tilt(pad.rightStick, Vector2.right);
            yield return new WaitForSeconds(0.4f);
            stage.Tilt(pad.rightStick, Vector2.zero);
            Assert.Greater(Mathf.DeltaAngle(yaw, Game.Cam.Yaw), 8f, "The stick does not turn it");
            yield return stage.Tap(pad.leftShoulder);
            Assert.IsTrue(Ape.IsSelfie);
            yield return stage.Tap(pad.rightTrigger);
            yield return PhotoStage.Until(() => Photos.Taken == 1, 1f);
            Assert.AreEqual(1, Photos.Taken);
            yield return stage.Tap(pad.leftTrigger);
            yield return AssertAway("The left trigger");
            yield return stage.Tap(pad.rightTrigger);
            Assert.IsTrue(Ape.IsPhotographing);
            yield return stage.Tap(pad.buttonEast);
            yield return AssertAway("The button for back");
            Assert.IsNotNull(Ape.Carried);
        }

        [UnityTest]
        public IEnumerator NothingKeepsItStuck([Values] Interruption what)
        {
            if (what == Interruption.Cart)
            {
                Ape.SitInCart();
                yield return null;
            }
            else if (what == Interruption.Swing)
            {
                Grip hold = Game.Level.Grips.First(g => g.Kind != GripKind.Branch && g.isActiveAndEnabled);
                Ape.HangFrom(hold);
                yield return new WaitForSeconds(0.5f);
                Assert.AreEqual(ApeState.Swing, Ape.State);
            }
            if (what == Interruption.Cart)
            {
                PhotoStage.Give(Game);
                yield return stage.Tap(mouse.leftButton);
                Assert.IsTrue(Ape.IsPhotographing, "Not in the cart");
                yield return PhotoStage.Until(() => Photos.Share >= 1f, 1f);
            }
            else
            {
                yield return Raise();
            }
            yield return stage.Tap(mouse.leftButton);
            yield return PhotoStage.Until(() => Photos.Taken == 1, 1f);
            Assert.AreEqual(1, Photos.Taken, "No picture");
            bool keepsLooking = false;
            switch (what)
            {
                case Interruption.Jump:
                    yield return stage.Tap(keys.spaceKey);
                    AssertOrdinaryView("Jump");
                    yield return PhotoStage.Until(() => Ape.State is ApeState.Air or ApeState.Reach, 0.3f);
                    Assert.AreNotEqual(ApeState.Ground, Ape.State, "The jump is lost");
                    break;
                case Interruption.Pushed:
                    Ape.Body.linearVelocity = new Vector3(6f, 4f, 0f);
                    yield return new WaitForSeconds(0.3f);
                    Assert.IsTrue(Ape.IsPhotographing || Ape.State == ApeState.Flop, "A push alone does not take the camera away");
                    keepsLooking = Ape.IsPhotographing;
                    break;
                case Interruption.TakenBack:
                    Ape.Forget(Ape.Carried);
                    yield return null;
                    break;
                case Interruption.Paused:
                    yield return stage.Tap(keys.escapeKey);
                    yield return null;
                    yield return stage.Tap(keys.escapeKey);
                    Assert.IsTrue(ConceptRuntime.Paused);
                    yield return AssertAway("Pause");
                    yield return stage.Tap(keys.escapeKey);
                    yield return null;
                    break;
                case Interruption.Backpack:
                    yield return stage.Tap(keys.bKey);
                    yield return null;
                    Assert.IsTrue(Game.Menus.IsOpen, "The backpack stays closed");
                    AssertOrdinaryViewOrMenu();
                    yield return stage.Tap(keys.bKey);
                    yield return new WaitForSeconds(0.5f);
                    break;
                case Interruption.Cart:
                    stage.Down(keys.wKey);
                    yield return new WaitForSeconds(0.6f);
                    stage.Up(keys.wKey);
                    Assert.Greater(Game.Cart.Speed, 0.5f, "It does not drive while it looks");
                    Assert.IsTrue(Ape.IsPhotographing);
                    yield return stage.Tap(keys.spaceKey);
                    yield return null;
                    Assert.AreNotEqual(ApeState.Cart, Ape.State, "It cannot jump out");
                    break;
                case Interruption.Swing:
                    yield return stage.Tap(keys.spaceKey);
                    yield return PhotoStage.Until(() => Ape.State != ApeState.Swing, 0.4f);
                    Assert.AreNotEqual(ApeState.Swing, Ape.State, "It cannot let go");
                    break;
                case Interruption.CallCart:
                    yield return stage.Tap(keys.rKey);
                    break;
                case Interruption.PutDown:
                    yield return stage.Tap(keys.eKey);
                    yield return null;
                    Assert.IsNull(Ape.Carried, "Not put down");
                    break;
                case Interruption.Broken:
                    Ape.Carried.Belonging.Break(Vector3.zero);
                    yield return null;
                    break;
                case Interruption.Teleported:
                    Ape.Teleport(Game.Level.Roofs);
                    yield return new WaitForSeconds(0.3f);
                    Assert.Less((Photos.Lens.transform.position - Ape.Centre).magnitude, 2f, "The view stayed behind");
                    keepsLooking = true;
                    break;
            }
            if (keepsLooking)
            {
                yield return stage.Tap(mouse.rightButton);
            }
            yield return AssertAway(what.ToString());
            // moving works at once
            Vector3 from = Ape.transform.position;
            yield return PhotoStage.Until(() => Ape.State is ApeState.Ground or ApeState.Swing or ApeState.Climb, 4f);
            stage.Down(keys.wKey);
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(Ape.MoveInput.magnitude, 0.9f, "It still walks as if it looked through the camera");
            stage.Up(keys.wKey);
        }

        private void AssertOrdinaryViewOrMenu()
        {
            Assert.IsFalse(Ape.IsPhotographing, "Still looks through it below the menu");
            Assert.IsFalse(Photos.Share >= 1f);
        }

        [UnityTest]
        public IEnumerator TheSceneTellsItsPartsWhichGameItIs()
        {
            foreach (MonoBehaviour part in Photos.GetComponents<MonoBehaviour>().Where(p => p is Viewfinder or PhotoSubjects))
            {
                var field = part.GetType().GetField("game", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.AreSame(Game, field.GetValue(part), part.GetType().Name + " in the scene has no game");
            }
            yield break;
        }

        [UnityTest]
        public IEnumerator NothingOfItIsSeenBeforeTheFirstTime()
        {
            VisualElement all = Photos.GetComponent<UIDocument>().rootVisualElement.Q("root");
            Assert.AreEqual(DisplayStyle.None, all.resolvedStyle.display, "The white of the flash covers the game");
            yield return Raise();
            Assert.AreEqual(DisplayStyle.Flex, all.resolvedStyle.display);
        }

        [UnityTest]
        public IEnumerator NoWhiteScreenWithReducedFlashing()
        {
            Game.Options.ReduceFlashes = true;
            yield return Raise();
            yield return stage.Tap(mouse.leftButton);
            for (int i = 0; i < 8; i++)
            {
                Assert.AreEqual(0f, Photos.Whiteness);
                Assert.IsFalse(Game.Fx.GetComponentsInChildren<Light>().Any(l => l.enabled && l.type == LightType.Point), "A flash in the street");
                yield return null;
            }
            Assert.AreEqual(1, Photos.Taken);
            Assert.IsNotNull(Photos.CardShown);
        }

        [UnityTest]
        public IEnumerator ReducedMotionIsThereAtOnce()
        {
            Game.Options.ReduceMotion = true;
            PhotoStage.Give(Game);
            stage.Down(mouse.rightButton);
            yield return null;
            yield return null;
            Assert.AreEqual(1f, Photos.Share);
            stage.Up(mouse.rightButton);
            yield return null;
            yield return stage.Tap(mouse.rightButton);
            yield return null;
            Assert.IsFalse(Photos.Lens.enabled);
        }

        [UnityTest]
        public IEnumerator ABrokenCameraIsThrownLikeBefore()
        {
            PropItem camera = PhotoStage.Give(Game);
            camera.Belonging.Break(Vector3.zero);
            Assert.IsFalse(Ape.HoldsCamera);
            yield return stage.Tap(mouse.rightButton);
            Assert.IsFalse(Ape.IsPhotographing);
            yield return stage.Tap(mouse.leftButton);
            Assert.IsNull(Ape.Carried);
        }

        [UnityTest]
        public IEnumerator AFullDiskDoesNotStopTheGame()
        {
            // a file where the folder has to be: nothing can be written there
            Directory.CreateDirectory(ProfileStore.Folder);
            File.WriteAllText(Path.Combine(ProfileStore.Folder, "Photos"), "");
            yield return Raise();
            yield return stage.Tap(mouse.leftButton);
            yield return PhotoStage.Until(() => Photos.Taken == 1 && !Photos.IsSaving, 5f);
            Assert.IsFalse(Photos.IsSaving);
            Assert.AreEqual(0, Photos.Album.Files.Count);
            Assert.IsNotNull(Photos.CardShown, "The picture is shown all the same");
            yield return new WaitForSeconds(0.7f);
            yield return stage.Tap(mouse.leftButton);
            yield return PhotoStage.Until(() => Photos.Taken == 2, 1f);
            Assert.AreEqual(2, Photos.Taken);
        }

        [Test]
        public void OnlyTheLastPicturesAreKept()
        {
            string folder = Path.Combine(TestProfiles.Folder, "Album");
            var album = new PhotoAlbum(folder, 24);
            for (int i = 0; i < 30; i++)
            {
                string file = album.NextFile();
                PhotoAlbum.Write(file, new byte[] { 1, 2, 3 });
                album.Add(file);
            }
            Assert.AreEqual(24, album.Files.Count);
            Assert.AreEqual(24, Directory.GetFiles(album.Folder).Length);
            Assert.AreEqual("photo_000007.jpg", Path.GetFileName(album.Files[0]));
            Assert.IsTrue(album.Delete(album.Files[3]));

            var again = new PhotoAlbum(folder, 24);
            CollectionAssert.AreEqual(album.Files, again.Files);
            Assert.AreEqual("photo_000031.jpg", Path.GetFileName(again.NextFile()), "A number is used twice");
            foreach (string file in again.Files)
            {
                StringAssert.IsMatch(@"^photo_\d{6}\.jpg$", Path.GetFileName(file), "Nothing about the player in the name");
            }
        }
    }
}
