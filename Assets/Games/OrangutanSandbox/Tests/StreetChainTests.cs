using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Sets off each Main Street chain reaction several times, slightly differently, through the calls the player's
    /// buttons make. Logs a "[Chain]" line per run. Set OSB_SHOTS to a folder to also save pictures.
    /// </summary>
    public class StreetChainTests
    {
        const float LongestRun = 14f;
        static readonly float[] ShotTimes = { 0f, 0.35f, 0.7f, 1.1f, 1.6f, 2.4f, 99f };
        static string ShotDir => System.Environment.GetEnvironmentVariable("OSB_SHOTS");
        SandboxGame game;
        StreetChain chain;
        readonly Dictionary<PropItem, float> moved = new Dictionary<PropItem, float>();
        readonly Dictionary<PropItem, Pose> start = new Dictionary<PropItem, Pose>();

        IEnumerator Load(string name)
        {
            Time.captureFramerate = 50;     // one frame per physics step, as fast as the computer can go
            Random.InitState(3);
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            game.Ape.ExternalInput = true;
            chain = game.Level.Chains.First(c => c.Name == name);
            yield return Wait(2.2f);
        }

        [TearDown]
        public void Restore() { Time.captureFramerate = 0; Time.timeScale = 1f; }

        static IEnumerator Wait(float s) { for (float end = Time.time + s; Time.time < end;) yield return null; }

        static void Shot(string name, Vector3 from, Vector3 at)
        {
            if (string.IsNullOrEmpty(ShotDir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var cam = new GameObject("Shot").AddComponent<Camera>();
            cam.transform.position = from;
            cam.transform.LookAt(at);
            cam.fieldOfView = 50f;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory(ShotDir);
            File.WriteAllBytes(Path.Combine(ShotDir, name + ".png"), t.EncodeToPNG());
            Object.Destroy(t);
            Object.Destroy(cam.gameObject);
            rt.Release();
        }

        void Begin()
        {
            chain.PutBack(game);
            moved.Clear();
            start.Clear();
            foreach (var i in chain.Items) start[i] = new Pose(i.transform.position, i.transform.rotation);
        }

        void Watch()
        {
            foreach (var i in chain.Items)
                if (!moved.ContainsKey(i) && !i.Held && ((i.transform.position - start[i].position).magnitude > 0.1f || Quaternion.Angle(i.transform.rotation, start[i].rotation) > 15f))
                    moved[i] = Time.time;
        }

        IEnumerator UntilAsleep(System.Action eachFrame, List<string> problems, string shots, Vector3 from, Vector3 at)
        {
            float t0 = Time.time, asleepAt = -1f;
            int shot = 0;
            while (Time.time - t0 < LongestRun)
            {
                eachFrame?.Invoke();
                Watch();
                float age = Time.time - t0;
                if (shots != null && age >= ShotTimes[shot]) Shot(shots + "_" + shot++, from, at);
                if (age > 2.6f && chain.Items.All(i => !i.Held && i.Body.IsSleeping())) { asleepAt = age; break; }
                yield return null;
            }
            if (shots != null) Shot(shots + "_end", from, at);
            foreach (var i in chain.Items.Where(i => !i.Held && !i.Body.IsSleeping()))
                problems.Add(i.Type + " still awake, v " + i.Body.linearVelocity.magnitude.ToString("0.00") + " spin " + i.Body.angularVelocity.magnitude.ToString("0.00") + " at " + i.transform.position);
            var order = moved.OrderBy(m => m.Value).Select(m => m.Key.Type + " " + (m.Value - t0).ToString("0.00"));
            Debug.Log("[Chain] " + chain.Name + ": " + string.Join(" > ", order) + " | asleep " + asleepAt.ToString("0.0") + " s");
        }

        /// <summary>Each named type starts to move, and only after the one before it.</summary>
        void InOrder(List<string> problems, string run, params string[] types)
        {
            float last = -1f;
            foreach (var t in types)
            {
                var times = moved.Where(m => t.Split('|').Contains(m.Key.Type)).Select(m => m.Value).ToList();
                if (times.Count == 0) { problems.Add(run + ": the " + t + " never moved"); return; }
                if (times.Min() <= last) problems.Add(run + ": the " + t + " moved too early");
                last = times.Min();
            }
        }

        void CheckReset(List<string> problems)
        {
            chain.PutBack(game);
            foreach (var i in chain.Items)
                if ((i.transform.position - i.Home).magnitude > 0.01f || !i.Body.IsSleeping() || i.Held) problems.Add("Reset left the " + i.Type + " at " + i.transform.position);
        }

        static void Report(List<string> problems) => Assert.IsEmpty(problems, string.Join("\n", problems));

        [UnityTest]
        public IEnumerator NothingStartsByItself()
        {
            yield return Load("cart");
            Assert.AreEqual(4, game.Level.Chains.Length);
            Assert.AreEqual(6 + 16 + 6, game.Level.Chains.Where(c => c.Name != "market").Sum(c => c.Items.Count), "A chain did not find its props");
            Assert.Greater(game.Level.Chains.Single(c => c.Name == "market").Items.Count, 8, "The supermarket did not find its props");
            yield return Wait(25f);
            foreach (var c in game.Level.Chains)
            {
                var m = c.Items[c.Items.Count / 2].Home;
                Shot("layout_" + c.Name, m + new Vector3(-3f, 2.6f, -6f), m);
                foreach (var i in c.Items)
                    Assert.Less((i.transform.position - i.Home).magnitude, 0.05f, c.Name + ": the " + i.Type + " moved by itself");
            }
        }

        [UnityTest]
        public IEnumerator EveryPropTypeHasItsOwnSound()
        {
            yield return Load("cart");
            var seen = new HashSet<string>();
            foreach (var type in game.Level.Props.Select(p => p.Type).Distinct())
            {
                var clip = game.Level.Props.First(p => p.Type == type).Definition.HitSound;
                Assert.IsNotNull(clip, type + " has no sound");
                var data = new float[clip.samples];
                clip.GetData(data, 0);
                Assert.IsTrue(seen.Add(clip.samples + ":" + data.Skip(200).Take(50).Sum()), type + " sounds like another prop");
            }
        }

        [UnityTest]
        public IEnumerator DebugMenuResetsEachChain()
        {
            yield return Load("throw");
            foreach (var c in game.Level.Chains)
            {
                foreach (var i in c.Items) i.Body.AddForce(new Vector3(2f, 4f, -1f), ForceMode.VelocityChange);
                yield return Wait(1f);
                Assert.IsTrue(c.Items.All(i => (i.transform.position - i.Home).magnitude > 0.05f));
                game.DebugCommands.Single(d => d.Label == "Reset " + c.Name + " chain").Run();
                yield return Wait(1f);
                foreach (var i in c.Items)
                {
                    Assert.Less((i.transform.position - i.Home).magnitude, 0.03f, i.Type);
                    Assert.IsTrue(i.Body.IsSleeping(), i.Type + " is awake after the reset");
                }
            }
        }

        [UnityTest]
        public IEnumerator CartClipsTheBin()
        {
            yield return Load("cart");
            var problems = new List<string>();
            var cart = game.Cart;
            game.Ape.Teleport(cart.SeatPosition + Vector3.up * 1.2f);
            for (float end = Time.time + 3f; game.Ape.State != ApeState.Cart && Time.time < end;) yield return null;
            Assert.AreEqual(ApeState.Cart, game.Ape.State);
            int n = 0;
            foreach (var (x, z, left) in new[] { (24f, 3.85f, 0f), (24f, 3.95f, 0f), (24f, 3.7f, 5f), (24f, 3.6f, 8f), (24f, 3.9f, 8f), (24f, 3.7f, 12f), (29f, 3.7f, 6f), (16f, 3.7f, 8f), (30f, 3.7f, 15f) })
            {
                // drifting left towards the kerb, with the middle of the cart at z when it reaches the bin
                cart.Place(new Vector3(x, 0.3f, z - (35.6f - x) * Mathf.Tan(left * Mathf.Deg2Rad)), Quaternion.Euler(0f, 90f - left, 0f));
                Begin();
                yield return Wait(0.3f);
                for (float end = Time.time + 6f; cart.transform.position.x < 35.2f && Time.time < end;) { cart.Drive(1f, 0f, false); yield return null; }
                string run = "from x " + x + " z " + z + " drifting " + left + " at " + cart.Speed.ToString("0.0") + " m/s";
                Debug.Log("[Chain] cart " + run);
                yield return UntilAsleep(() => cart.Drive(cart.Speed > 0.5f ? -1f : 0f, 0f, cart.Speed <= 0.5f), problems, n++ == 0 ? "cart" : null, new Vector3(34f, 3.6f, -2.5f), new Vector3(40.5f, 0.4f, 5f));
                InOrder(problems, run, "Bin", "Sign|Chair");
                if (moved.Count < 3) problems.Add(run + ": only " + moved.Count + " props moved");
            }
            CheckReset(problems);
            Report(problems);
        }

        [UnityTest]
        public IEnumerator ThrownConeSendsApplesIntoTheRoad()
        {
            yield return Load("throw");
            var problems = new List<string>();
            var ape = game.Ape;
            int n = 0, dry = 0;
            var noSign = new List<string>();
            foreach (var (x, z, turn, pitch) in new[] { (10.2f, 7f, 0f, 9f), (10.2f, 6.6f, 0f, 9f), (9.8f, 7.4f, 0f, 8f), (10.4f, 7.2f, 2f, 10f), (10.2f, 7f, -2f, 11f), (8.2f, 7.6f, 0f, 6f), (11f, 6.8f, 0f, 9f), (10.6f, 7.8f, 0f, 9f) })
            {
                Begin();
                ape.Teleport(new Vector3(9.6f, 0.3f, 7.2f));
                yield return Wait(0.5f);
                ape.PressInteract();
                Assert.AreEqual("Cone", ape.Carried?.Type, "Could not pick up the cone");
                ape.Teleport(new Vector3(x, 0.25f, z));
                yield return Wait(0.6f);
                var to = chain.Items.First(i => i.Type == "Crate").Home - ape.transform.position;
                game.Cam.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + turn;
                game.Cam.Pitch = pitch;
                game.Cam.Snap();
                yield return null;
                ape.Throw();
                string run = "from " + x + ", " + z + " turned " + turn;
                Debug.Log("[Chain] throw " + run);
                yield return UntilAsleep(null, problems, n++ == 0 ? "throw" : null, new Vector3(11.5f, 2.8f, -0.5f), new Vector3(13.8f, 0.4f, 4.6f));
                InOrder(problems, run, "Crate");
                InOrder(noSign, run, "Crate", "Sign");
                int road = chain.Items.Count(i => i.Type == "Apple" && i.transform.position.y < 0.1f);
                Debug.Log("[Chain] apples in the road: " + road);
                if (road == 0) dry++;
            }
            // the crates never tumble the same way twice: now and then the sign stops short of the apples
            // or the crates reach the apples past the sign: 12 of 384 measured throws, because the cone's spin is random
            if (noSign.Count > 2) problems.AddRange(noSign);
            if (dry > 2) problems.Add(dry + " of " + n + " throws put no apple in the road");
            CheckReset(problems);
            Report(problems);
        }

        [UnityTest]
        public IEnumerator BlowerTipsTheUmbrella()
        {
            yield return Load("blower");
            var problems = new List<string>();
            var ape = game.Ape;
            var blower = game.Level.Props.First(p => p.IsBlower);
            ape.Teleport(blower.transform.position + new Vector3(-0.8f, 0.2f, 0f));
            yield return Wait(0.8f);
            ape.PressInteract();
            Assert.AreSame(blower, ape.Carried);
            int n = 0, missed = 0;
            foreach (var (x, z, turn, pitch) in new[] { (-26.3f, 6.4f, 0f, 8f), (-26.3f, 6.4f, 7f, 8f), (-26.3f, 6.4f, -7f, 8f), (-26.6f, 6.6f, 0f, 4f), (-26.6f, 6.9f, 0f, 12f), (-26.2f, 6.2f, 4f, 8f), (-26f, 6.8f, -4f, 8f), (-26.8f, 6.6f, 5f, 2f) })
            {
                ape.Teleport(new Vector3(x, 0.25f, z));
                Begin();
                yield return Wait(0.6f);
                var to = chain.Items[0].transform.position - ape.transform.position;
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + turn;
                string run = "from " + x + ", " + z + " turned " + turn;
                Debug.Log("[Chain] blower " + run);
                float t0 = Time.time;
                yield return UntilAsleep(() =>
                {
                    game.Cam.Yaw = yaw;
                    game.Cam.Pitch = pitch;
                    ape.ExternalBlow = Time.time - t0 < 2.5f;
                }, problems, n++ == 0 ? "blower" : null, new Vector3(-23.5f, 3f, -2f), new Vector3(-20.8f, 0.8f, 4f));
                InOrder(problems, run, "Umbrella", "Box");
                if (!moved.Keys.Any(i => i.Type == "Bucket" || i.Type == "Cone")) missed++;
            }
            if (missed > 2) problems.Add(missed + " of " + n + " times the boxes fell short of the bucket and the cone");
            CheckReset(problems);
            Report(problems);
        }
    }
}
