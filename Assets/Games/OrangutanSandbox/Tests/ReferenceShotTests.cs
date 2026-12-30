using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Photographs the running game from the angle of the design document's gameplay image: hanging from the café
    /// awning, the golf cart below, the marina behind. Set OSB_SHOTS to a folder to get the pictures.
    /// </summary>
    public class ReferenceShotTests
    {
        static readonly Vector3 Eye = new Vector3(-34.1f, 3.05f, 4.35f), LookAt = new Vector3(-26f, 1.75f, 4.15f);

        [TearDown]
        public void Restore() => Time.captureFramerate = 0;

        [UnityTest]
        public IEnumerator HangingFromTheCafeAwning()
        {
            Random.InitState(7);
            Time.captureFramerate = 60;     // the same pose and picture every run
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            var game = SandboxGame.Instance;
            var ape = game.Ape;
            ape.ExternalInput = true;
            yield return new WaitForSeconds(0.5f);

            var hold = game.Level.Grips.First(g => g.Name == "awning_cafe_4");
            ape.Teleport(hold.Position + new Vector3(-0.5f, -1.7f, 0f));
            game.Cam.Yaw = 90f;
            typeof(OrangutanController).GetMethod("StartReach", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ape, new object[] { hold, 0f });
            var face = typeof(OrangutanController).GetProperty("Facing").GetSetMethod(true);
            var hand = typeof(OrangutanController).GetProperty("HandSide").GetSetMethod(true);
            float end = Time.time + 5f;     // long enough for the swing to die down
            while (Time.time < end)
            {
                face.Invoke(ape, new object[] { 80f });
                hand.Invoke(ape, new object[] { -1 });       // left hand up, right arm free, as in the image
                game.Cart.Place(new Vector3(-24.3f, 0.05f, 0.2f), Quaternion.Euler(0f, 84f, 0f));
                yield return null;
            }
            Assert.AreEqual(ApeState.Swing, ape.State);
            Assert.AreEqual(hold, ape.Hold);

            var cam = game.Cam.Cam;
            cam.aspect = 16f / 9f;
            Shot(cam, "chase");             // what the player's own camera shows at this moment
            game.Cam.enabled = false;
            cam.fieldOfView = 58f;
            cam.transform.position = Eye;
            cam.transform.LookAt(LookAt);
            yield return null;
            Shot(cam, "reference");
            cam.fieldOfView = 40f;
            cam.transform.position = ape.Centre + new Vector3(-2.2f, 0.5f, -1.2f);
            cam.transform.LookAt(ape.Centre);
            Shot(cam, "fur");
            cam.fieldOfView = 60f;
            cam.transform.position = new Vector3(-30f, 3.2f, -3.5f);
            cam.transform.LookAt(new Vector3(0f, 3.2f, 2f));
            Shot(cam, "street");
        }

        static void Shot(Camera cam, string name)
        {
            string dir = System.Environment.GetEnvironmentVariable("OSB_SHOTS");
            if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            const int w = 1672, h = 941;    // the size of the design image
            var canvases = Object.FindObjectsByType<Canvas>().Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            var rt = new RenderTexture(w, h, 24);
            foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 0.2f + 0.001f * (200 - c.sortingOrder); }
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            foreach (var c in canvases) c.renderMode = RenderMode.ScreenSpaceOverlay;
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG());
            Object.Destroy(t);
            rt.Release();
        }
    }
}
