using System.Collections;
using System.IO;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Plays the slice through the same calls the keyboard makes. Set OSB_SHOTS to a folder to also save pictures.
    /// </summary>
    public class SandboxPlayTests
    {
        static string ShotDir => System.Environment.GetEnvironmentVariable("OSB_SHOTS");
        SandboxGame game;

        static void Shot(string name)
        {
            if (string.IsNullOrEmpty(ShotDir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            var canvases = Object.FindObjectsByType<Canvas>().Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            var rt = new RenderTexture(StyleCapture.Width, StyleCapture.Height, 24);
            foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 0.2f + 0.001f * (200 - c.sortingOrder); }
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            PanelShot.DrawOver(rt);
            RenderTexture.active = rt;
            var t = new Texture2D(StyleCapture.Width, StyleCapture.Height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, StyleCapture.Width, StyleCapture.Height), 0, 0);
            t.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            foreach (var c in canvases) c.renderMode = RenderMode.ScreenSpaceOverlay;
            Directory.CreateDirectory(ShotDir);
            File.WriteAllBytes(Path.Combine(ShotDir, name + ".png"), t.EncodeToPNG());
            Object.Destroy(t);
            rt.Release();
        }

        IEnumerator Load()
        {
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            Assert.IsNotNull(game, "The scene did not start the game");
            game.Ape.ExternalInput = true;
            yield return new WaitForSeconds(0.5f);
        }

        static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (!done() && Time.time < end) yield return null;
        }

        [UnityTest]
        public IEnumerator MainMenuButtonLoadsTheScene()
        {
            SceneManager.LoadScene("Hub");
            yield return null;
            yield return null;
            var hub = GameObject.Find("UI").GetComponent<UIDocument>().rootVisualElement;
            var card = hub.Q("Card_orangutan-sandbox");
            Assert.IsNotNull(card, "The hub has no Orangutan Sandbox card");
            using (var click = ClickEvent.GetPooled())
            {
                click.target = card;
                card.SendEvent(click);
            }
            yield return null;
            Shot("hub");
            UiPress.Submit(hub.Q("play"));
            yield return null;
            yield return null;
            Assert.AreEqual("OrangutanSandbox", SceneManager.GetActiveScene().name);
            Assert.IsNotNull(SandboxGame.Instance);
        }

        [UnityTest]
        public IEnumerator BlockIsComplete()
        {
            yield return Load();
            // holds are for swinging. Walls, balconies and the edges of the awnings are climbed, so none of those has points of its own
            Assert.GreaterOrEqual(game.Level.Grips.Count, 35);
            CollectionAssert.IsEmpty(game.Level.Grips.Select(g => g.Name).Where(n => n.StartsWith("awning_") || n.StartsWith("balcony_bakery")));
            Assert.Greater(game.Level.Loop.Length, 300f);
            Assert.Greater(game.Level.Props.Count, 40);
            Assert.AreEqual(25, game.Level.People.Count);
            Assert.AreEqual(4, game.Cart.WheelsDown, "The cart does not rest on its wheels");
            Assert.AreEqual(ApeState.Ground, game.Ape.State);
            foreach (var r in game.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials)
                    Assert.IsTrue(m != null && m.shader.name != "Hidden/InternalErrorShader", r.name + " has a broken material");
            Shot("start");
            var map = Copy(game.Hud.GetComponentInChildren<UIDocument>().rootVisualElement.Q("mapPicture").resolvedStyle.backgroundImage.texture, 1024);
            if (!string.IsNullOrEmpty(ShotDir)) File.WriteAllBytes(Path.Combine(ShotDir, "map.png"), map.EncodeToPNG());
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Greater(map.GetPixels32().Where((_, i) => i % 97 == 0).Select(c => c.r / 16 * 256 + c.g / 16 * 16 + c.b / 16).Distinct().Count(), 20, "The map is blank");
            game.Ape.transform.Find("Visual").rotation = Quaternion.identity;
            var cam = game.Cam.Cam.transform; cam.position = game.Ape.transform.position + new Vector3(2.2f, 1.1f, 1.1f); cam.LookAt(game.Ape.Centre); Shot("face");
        }

        /// <summary>The map is only on the graphics card, so its picture is drawn once more to read it.</summary>
        static Texture2D Copy(Texture picture, int size)
        {
            var target = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(picture, target);
            var before = RenderTexture.active;
            RenderTexture.active = target;
            var copy = new Texture2D(size, size, TextureFormat.RGB24, false);
            copy.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            copy.Apply();
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);
            return copy;
        }

        [UnityTest]
        public IEnumerator TheOtherGamesStillLoad()
        {
            foreach (var g in ConceptCatalog.Games)
            {
                SceneManager.LoadScene(g.Scene);
                yield return null;
                yield return new WaitForSeconds(1f);
                Assert.AreEqual(g.Scene, SceneManager.GetActiveScene().name);
                Assert.IsNotNull(Object.FindAnyObjectByType<Camera>(), g.Scene + " has no camera");
            }
        }

        [UnityTest]
        public IEnumerator CartToRooftopToCart()
        {
            yield return Load();
            var ape = game.Ape;
            game.Cam.Yaw = 90f;
            game.Cam.Pitch = 8f;
            ape.Teleport(game.Cart.SeatPosition + Vector3.up * 1.2f);
            yield return Until(() => ape.State == ApeState.Cart, 3f);
            Assert.AreEqual(ApeState.Cart, ape.State, "Could not get into the cart");

            // drive east until the cafe awning is alongside
            yield return Until(() => { game.Cart.Drive(1f, 0f, false); return game.Cart.transform.position.x > -47f; }, 8f);
            Shot("drive");
            Assert.Greater(game.Cart.Speed, 5f, "The cart does not pick up speed");
            string route = "";
            ape.PressTraverse();
            Assert.AreEqual(ApeState.Reach, ape.State, "The leap from the cart did not go for a hold");
            float end = Time.time + 50f;
            Grip last = null;
            int n = 0;
            while (ape.State != ApeState.Cart && Time.time < end)
            {
                ape.ExternalMove = Vector3.right;
                if (ape.State == ApeState.Swing)
                {
                    if (ape.Hold != last) { last = ape.Hold; route += " > " + last.Name; n++; }
                    var v = ape.Velocity;
                    if (ape.StateTime > 0.3f && n % 4 == 1 && ape.StateTime < 0.33f) Shot("swing" + n);
                    if (ape.StateTime > 0.35f && (v.x > 1.5f || ape.StateTime > 1.5f)) ape.PressTraverse();
                }
                else if (ape.State == ApeState.Air && ape.StateTime > 0.2f && (ape.CartTargeted || ape.Target != null)) ape.PressTraverse();
                yield return null;
            }
            Debug.Log("[SandboxTest] route" + route + " | cart x " + game.Cart.transform.position.x.ToString("0") + " | stunts " + game.StuntsDone + " | " + game.DebugStatus().Replace("\n", " ; "));
            yield return new WaitForSeconds(0.35f);
            Shot("landed");
            Assert.AreEqual(ApeState.Cart, ape.State, "Never made it back into the cart. Route:" + route);
            Assert.AreEqual(1, game.StuntsDone, "The stunt was not recognised. Route:" + route);
            Assert.GreaterOrEqual(game.LastHolds, 4);
        }

        [UnityTest]
        public IEnumerator CartDrivesTheLoopByItself()
        {
            yield return Load();
            var ape = game.Ape;
            ape.Teleport(game.Cart.SeatPosition + Vector3.up * 1.2f);
            yield return Until(() => ape.State == ApeState.Cart, 3f);
            yield return Until(() => { game.Cart.Drive(1f, 0f, false); return game.Cart.Speed > 6f; }, 6f);
            ape.LeaveCart(Vector3.up * 9f, true);
            float worst = 0f, start = game.Level.Loop.Closest(game.Cart.transform.position, out _), travelled = 0f, prev = start;
            Time.timeScale = 4f;
            float end = Time.time + 60f;
            while (Time.time < end)
            {
                // keep the orangutan out of the way, always a little ahead and in the air
                float s = game.Level.Loop.Closest(game.Cart.transform.position, out float off);
                worst = Mathf.Max(worst, off);
                travelled += game.Level.Loop.Gap(prev, s);
                prev = s;
                if (ape.State != ApeState.Air || ape.transform.position.y < 25f) ape.Teleport(game.Level.Loop.At(s + 12f) + Vector3.up * 40f);
                if (travelled > game.Level.Loop.Length) break;
                yield return null;
            }
            Time.timeScale = 1f;
            Debug.Log("[SandboxTest] cruise travelled " + travelled.ToString("0") + " of " + game.Level.Loop.Length.ToString("0") + ", worst offset " + worst.ToString("0.0"));
            Assert.Greater(travelled, game.Level.Loop.Length * 0.95f, "The cart got stuck");
            Assert.Less(worst, 4f, "The cart wandered off the road");
        }

        [UnityTest]
        public IEnumerator PropsPeopleAndBlower()
        {
            yield return Load();
            var ape = game.Ape;
            var blower = game.Level.Props.First(p => p.IsBlower);
            ape.Teleport(blower.transform.position + new Vector3(-0.8f, 0.2f, -0.6f));
            game.Cam.Yaw = 60f;
            game.Cam.Pitch = 4f;
            yield return new WaitForSeconds(0.8f);
            Assert.IsNotNull(ape.NearProp);
            ape.PressInteract();
            Assert.IsNotNull(ape.Carried);
            yield return new WaitForSeconds(0.6f);
            Shot("blower");
            if (ape.Carried.IsBlower == false) ape.PressInteract();
            else ape.PressInteract();
            yield return new WaitForSeconds(0.3f);
            Assert.IsNull(ape.Carried);

            var person = game.Level.People[0];
            person.KnockOver(new Vector3(3f, 3f, 0f));
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(person.Tumbling);
            ape.Teleport(person.transform.position + new Vector3(-3f, 0.5f, 1f));
            game.Cam.Yaw = 100f;
            yield return new WaitForSeconds(0.7f);
            Shot("people");
            yield return new WaitForSeconds(7f);
            Assert.IsFalse(person.Tumbling, "The townsperson never got up");
            Assert.Greater(Vector3.Dot(person.transform.up, Vector3.up), 0.95f);
        }

        [UnityTest]
        public IEnumerator ClimbFromStreetToRoofAndTreehouse()
        {
            yield return Load();
            var ape = game.Ape;
            ape.Teleport(new Vector3(-37f, 0.4f, 4.6f));
            game.Cam.Yaw = 0f;
            game.Cam.Pitch = -15f;
            ape.ExternalMove = Vector3.zero;
            yield return new WaitForSeconds(0.6f);
            string route = "";
            float end = Time.time + 14f;
            while (Time.time < end && !(ape.State == ApeState.Ground && ape.transform.position.y > 7f))
            {
                ape.ExternalMove = ape.State == ApeState.Ground && ape.transform.position.y < 2f ? Vector3.zero : Vector3.forward;
                if (ape.State == ApeState.Swing && ape.StateTime > 0.5f || ape.State == ApeState.Ground && ape.StateTime > 0.3f || ape.State == ApeState.Air && ape.Target != null && ape.StateTime > 0.4f && ape.transform.position.y < 7.8f)
                {
                    route += " " + ape.State + ":" + (ape.Target?.Name ?? "hop");
                    ape.PressTraverse();
                }
                yield return null;
            }
            Debug.Log("[SandboxTest] climb" + route + " ended at " + ape.transform.position);
            Assert.Greater(ape.transform.position.y, 7f, "Could not climb the cafe:" + route);
            Shot("roof");

            // walk the last of the track and up the stairs
            var house = game.Level.Treehouse;
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(house + new Vector3(0f, 1.5f, 0f));
            game.Cam.Yaw = 165f;
            game.Cam.Pitch = 12f;
            game.Cam.Snap();
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(ApeState.Ground, ape.State);
            Shot("treehouse");
        }

        [UnityTest]
        public IEnumerator CartClimbsToTheTreehouseAndParks()
        {
            yield return Load();
            var ape = game.Ape;
            var trail = game.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("TRAIL_")).OrderBy(t => t.name).Select(t => t.position).ToList();
            Assert.Greater(trail.Count, 10);
            game.Cart.Place(trail[2] + Vector3.up * 0.6f, Quaternion.LookRotation(Vector3.ProjectOnPlane(trail[5] - trail[2], Vector3.up)));
            ape.Teleport(game.Cart.SeatPosition + Vector3.up * 1.2f);
            yield return Until(() => ape.State == ApeState.Cart, 3f);
            int i = 4;
            float end = Time.time + 30f;
            while (i < trail.Count - 1 && Time.time < end)
            {
                var cart = game.Cart.transform;
                var to = cart.InverseTransformPoint(trail[i]);
                if (new Vector2(to.x, to.z).magnitude < 3.5f) { i++; continue; }
                game.Cart.Drive(game.Cart.Speed < 7f ? 1f : 0f, Mathf.Clamp(Mathf.Atan2(to.x, to.z) * 2.5f, -1f, 1f), false);
                yield return null;
            }
            Shot("trail");
            Assert.Greater(game.Cart.transform.position.y, 8f, "The cart could not climb the track");

            game.Cart.Place(game.GoalPosition + Vector3.up * 0.4f, Quaternion.identity);
            game.Cart.Drive(0f, 0f, true);
            yield return new WaitForSeconds(2.5f);
            Shot("parked");
            Assert.IsTrue(game.MissionDone, "Parking the cart did not finish the valet job");
        }
    }
}
