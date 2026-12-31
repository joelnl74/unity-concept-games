using System.Collections;
using System.Collections.Generic;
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
    /// The feedback for the six key moments: it plays once per moment, each part can be switched off, it respects the
    /// screen shake setting, and it never changes what the player can do or when. OSB_SHOTS saves pictures.
    /// </summary>
    public class SandboxFeedbackTests
    {
        SandboxGame game;
        OrangutanPose pose;
        CameraProbe probe;
        GameObject wall;
        bool shakeSetting;

        [SetUp]
        public void Remember() => shakeSetting = ConceptSettings.ScreenShake;

        [TearDown]
        public void Restore()
        {
            Time.captureFramerate = 0;
            ConceptSettings.ScreenShake = shakeSetting;
            if (SandboxGame.Instance != null && SandboxGame.Instance.Menus.IsDebugOpen) SandboxGame.Instance.ToggleDebug();
        }

        IEnumerator Load()
        {
            Time.captureFramerate = 60;
            ConceptSettings.ScreenShake = true;
            Random.InitState(1);
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            game.Ape.ExternalInput = true;
            pose = game.Ape.GetComponent<OrangutanPose>();
            probe = new GameObject("Probe").AddComponent<CameraProbe>();
            probe.Game = game;
            probe.Folder = System.Environment.GetEnvironmentVariable("OSB_SHOTS");
            yield return new WaitForSeconds(0.5f);
        }

        static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (!done() && Time.time < end) yield return null;
        }

        int[] Counts(Moment m) => new[] { game.Feedback.Played(m, Feel.Body), game.Feedback.Played(m, Feel.Sound), game.Feedback.Played(m, Feel.Visual) };

        /// <summary>Photographs a few frames from the side, starting now.</summary>
        void Film(string name, params int[] frames)
        {
            int n = 0;
            probe.EachFrame = p =>
            {
                if (frames.Contains(n))
                {
                    var cam = game.Cam.transform;
                    var fwd = Quaternion.Euler(0f, game.Ape.Facing, 0f) * Vector3.forward;
                    var side = Vector3.Cross(Vector3.up, fwd);
                    cam.position = game.Ape.Centre - side * 3.2f + fwd * 1.6f + Vector3.up * 0.5f;
                    if (Physics.Linecast(game.Ape.Centre, cam.position, Layers.World)) cam.position = game.Ape.Centre + side * 3.2f + fwd * 1.2f + Vector3.up * 0.5f;
                    cam.LookAt(game.Ape.Centre + Vector3.up * 0.2f);
                    p.Shot("feel_" + name + (game.Feedback.Rows.All(r => r.Toggles.All(t => t.Get())) ? "" : "_off") + "_" + n.ToString("00"));
                }
                n++;
            };
        }

        /// <summary>A bit of road with nothing to grab and no cart nearby.</summary>
        Vector3 Open()
        {
            var loop = game.Level.Loop;
            float Room(Vector3 p) => Mathf.Min(game.Level.Grips.Min(g => (g.Position - p).magnitude), (game.Cart.transform.position - p).magnitude);
            return Enumerable.Range(0, (int)loop.Length).Select(i => loop.At(i)).OrderByDescending(Room).First();
        }

        void StandUnderAwning()
        {
            game.Ape.Teleport(new Vector3(-37f, 0.4f, 4.6f));
            game.Cam.Yaw = 0f;
            game.Cam.Pitch = -15f;
            game.Ape.ExternalMove = Vector3.zero;
        }

        /// <summary>Makes one moment happen the way a player would.</summary>
        IEnumerator Cause(Moment m)
        {
            var ape = game.Ape;
            var open = Open();
            ape.ExternalMove = Vector3.zero;
            switch (m)
            {
                case Moment.Grab:
                case Moment.Release:
                    StandUnderAwning();
                    yield return new WaitForSeconds(0.6f);
                    ape.PressTraverse();
                    if (m == Moment.Grab) Film("1_grab", 5, 9, 13, 15, 17, 19, 21, 24, 30, 40);
                    yield return Until(() => ape.State == ApeState.Swing, 2f);
                    Assert.AreEqual(ApeState.Swing, ape.State);
                    yield return new WaitForSeconds(0.4f);
                    if (m == Moment.Grab) break;
                    ape.PressTraverse();
                    Film("2_release", 1, 4, 8, 12);
                    yield return new WaitForSeconds(0.25f);
                    break;
                case Moment.CartLanding:
                    ape.Teleport(game.Cart.SeatPosition + Vector3.up * 2.5f);
                    yield return Until(() => ape.State == ApeState.Cart, 3f);
                    Film("3_cart", 1, 4, 8, 14, 30);
                    yield return new WaitForSeconds(0.6f);
                    break;
                case Moment.HardLanding:
                    ape.Teleport(open + Vector3.up * 4.5f);
                    yield return Until(() => ape.OnFeet, 3f);
                    Film("4_hard", 1, 4, 8, 14, 30);
                    yield return new WaitForSeconds(0.6f);
                    break;
                case Moment.MissedGrab:
                    ape.Teleport(open + Vector3.up * 2.5f);
                    game.Cam.Yaw = 200f;
                    yield return Until(() => ape.Target == null && !ape.CartTargeted, 0.2f);
                    Assert.IsNull(ape.Target, "This was meant to be a spot without holds");
                    ape.PressTraverse();
                    yield return Until(() => Counts(m).Sum() > 0, 0.25f);
                    Film("5_miss", 1, 4, 8, 14, 22);
                    yield return new WaitForSeconds(0.5f);
                    break;
                case Moment.Photo:
                    ape.Teleport(open);
                    PhotoStage.Give(game);
                    ape.RaiseCamera();
                    yield return Until(() => game.Photos.Shoot(), 3f);
                    yield return new WaitForSeconds(0.4f);
                    ape.LowerCamera();
                    break;
                case Moment.CartImpact:
                    ape.Teleport(game.Cart.SeatPosition + Vector3.up * 1.2f);
                    yield return Until(() => ape.State == ApeState.Cart, 3f);
                    game.Cart.Place(new Vector3(-47f, 0.4f, 1.5f), Quaternion.identity);
                    yield return new WaitForSeconds(0.3f);
                    int before = game.Feedback.Played(m, Feel.Sound), other = game.Feedback.Played(m, Feel.Visual);
                    game.Cart.Body.linearVelocity = Vector3.forward * 9f;
                    yield return Until(() => game.Feedback.Played(m, Feel.Sound) > before || game.Feedback.Played(m, Feel.Visual) > other, 1f);
                    Film("6_impact", 1, 4, 8, 14, 30);
                    yield return new WaitForSeconds(0.25f);
                    break;
            }
            probe.EachFrame = null;
        }

        [UnityTest]
        public IEnumerator EveryMomentPlaysOnceAndCanBeSwitchedOff([Values] Moment m)
        {
            yield return Load();
            yield return Cause(m);
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, Counts(m), m + " should have one body reaction, one sound and one visual");
            for (int f = 0; f < 3; f++) game.Feedback.Set(m, (Feel)f, false);
            yield return Load();
            for (int f = 0; f < 3; f++) game.Feedback.Set(m, (Feel)f, false);
            yield return Cause(m);
            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, Counts(m), m + " still plays although it is switched off");
        }

        [UnityTest]
        public IEnumerator ArmStretchesAndBodyTrailsTheHand()
        {
            foreach (bool on in new[] { true, false })
            {
                yield return Load();
                game.Feedback.Set(Moment.Grab, Feel.Body, on);
                StandUnderAwning();
                yield return new WaitForSeconds(0.6f);
                float longest = 1f, carrying = 1f, trail = 0f, settled = 0f;
                game.Ape.PressTraverse();
                probe.EachFrame = _ =>
                {
                    longest = Mathf.Max(longest, pose.Stretch);
                    if (game.Ape.State == ApeState.Swing) carrying = Mathf.Max(carrying, pose.HoldingStretch);
                    trail = Mathf.Max(trail, pose.Trail.magnitude);
                    if (game.Ape.State == ApeState.Swing && game.Ape.StateTime > 0.45f) settled = Mathf.Max(settled, pose.Trail.magnitude);
                };
                yield return new WaitForSeconds(1.4f);
                Debug.Log("[Feel] grab body " + on + ": stretch " + longest.ToString("0.00") + ", carrying arm " + carrying.ToString("0.00") + ", trail " + trail.ToString("0.00") + " m, after 0.45 s " + settled.ToString("0.000"));
                if (!on)
                {
                    // the awning is a two-handed hold: the second hand may still stretch a little to lie on the bar
                    Assert.Less(carrying, 1.01f, "The arm that carries the weight stretches without the effect");
                    Assert.LessOrEqual(longest, OrangutanPose.SecondHandStretch + 0.001f, "The second arm stretches too far");
                    Assert.Less(trail, 0.001f);
                    continue;
                }
                Assert.Greater(longest, 1.15f, "The arm does not stretch");
                Assert.Greater(trail, 0.08f, "The body does not trail");
                Assert.Less(settled, 0.03f, "The body takes too long to catch up");
            }
        }

        /// <summary>
        /// The same presses give the same grabs, releases and landings at the same moment with every effect on or off, so
        /// nothing waits for an effect. Two runs can differ by a frame because the clock starts at another fraction.
        /// </summary>
        [UnityTest]
        public IEnumerator FeedbackNeverChangesWhatHappensOrWhen()
        {
            var runs = new List<List<(string What, int Frame)>>();
            foreach (bool on in new[] { true, false })
            {
                yield return Load();
                Time.captureFramerate = 50;         // one frame per physics step
                yield return new WaitForSeconds(0.5f);
                foreach (var row in game.Feedback.Rows) foreach (var t in row.Toggles) t.Set(on);
                var run = new List<(string, int)>();
                string last = null;
                var ape = game.Ape;
                void Watch(int frame)
                {
                    string now = ape.State + (ape.Hold != null ? " " + ape.Hold.Name : "");
                    if (now != last) run.Add((now, frame));
                    last = now;
                }
                StandUnderAwning();
                yield return new WaitForSeconds(0.6f);
                for (int i = 0; i < 160; i++)
                {
                    ape.ExternalMove = Vector3.forward;
                    if (i == 5 || i == 60) ape.PressTraverse();
                    Watch(i);
                    yield return null;
                }
                ape.ExternalMove = Vector3.zero;
                ape.Teleport(Open() + Vector3.up * 8.5f);
                for (int i = 200; i < 360; i++)
                {
                    if (i == 270) ape.ExternalMove = Vector3.right;
                    Watch(i);
                    yield return null;
                }
                runs.Add(run);
                Debug.Log("[Feel] effects " + on + ": " + string.Join(", ", run.Select(r => r.Item2 + " " + r.Item1)));
            }
            CollectionAssert.AreEqual(runs[0].Select(r => r.What), runs[1].Select(r => r.What));
            Assert.LessOrEqual(runs[0].Zip(runs[1], (a, b) => Mathf.Abs(a.Frame - b.Frame)).Max(), 2);
        }

        [UnityTest]
        public IEnumerator ControlIsBackAtOnceAfterATumble([Values("move", "jump")] string input)
        {
            yield return Load();
            var ape = game.Ape;
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(Open() + Vector3.up * 8.5f);
            yield return Until(() => ape.State == ApeState.Flop, 3f);
            Assert.AreEqual(ApeState.Flop, ape.State, "at " + ape.transform.position);
            yield return null;
            if (input == "jump")
            {
                ape.PressTraverse();
                Assert.AreEqual(ApeState.Air, ape.State, "Space waited for the tumble");
                Assert.Greater(ape.Velocity.y, 5f);
                yield break;
            }
            ape.ExternalMove = Vector3.right;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(ApeState.Ground, ape.State, "Running waited for the tumble");
            yield return new WaitForSeconds(0.25f);
            Assert.Greater(ape.Velocity.x, 5f);
        }

        [UnityTest]
        public IEnumerator ABlockedReachMissesQuicklyAndCanTryAgain()
        {
            yield return Load();
            var ape = game.Ape;
            StandUnderAwning();
            yield return new WaitForSeconds(0.6f);
            Assert.IsNotNull(ape.Target);
            ape.PressTraverse();
            Assert.AreEqual(ApeState.Reach, ape.State);
            wall = GameObject.CreatePrimitive(PrimitiveType.Cube);      // drops into the way after the leap
            wall.layer = Enumerable.Range(0, 32).First(i => (Layers.World & (1 << i)) != 0);
            wall.transform.position = ape.transform.position + Vector3.up * 1.1f;
            wall.transform.localScale = new Vector3(4f, 0.2f, 4f);
            float from = Time.time;
            yield return Until(() => ape.State != ApeState.Reach, 2f);
            float took = Time.time - from;
            Debug.Log("[Feel] blocked at " + ape.Centre + ", hold " + ape.Target?.Name + " " + ape.Hold?.Position);
            Debug.Log("[Feel] blocked reach gave up after " + took.ToString("0.00") + " s, now " + ape.State);
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, Counts(Moment.MissedGrab));
            Assert.Less(took, 0.35f, "Control came back too slowly");
            Object.Destroy(wall);
            yield return null;
            yield return null;
            Assert.IsNotNull(ape.Target);
            ape.PressTraverse();
            Assert.AreEqual(ApeState.Reach, ape.State, "The gag blocked the next try");
        }

        [UnityTest]
        public IEnumerator ScreenShakeSettingIsRespected()
        {
            var moved = new List<float>();
            foreach (bool on in new[] { true, false })
            {
                yield return Load();
                ConceptSettings.ScreenShake = on;
                yield return new WaitForSeconds(1.5f);
                float worst = 0f;
                var rest = game.Cam.transform.position;
                game.Feedback.CartImpact(game.Cart.transform.position, Vector3.forward, 12f, true);
                probe.EachFrame = _ => worst = Mathf.Max(worst, (game.Cam.transform.position - rest).magnitude);
                yield return new WaitForSeconds(0.4f);
                moved.Add(worst);
            }
            Debug.Log("[Feel] camera moved " + moved[0].ToString("0.000") + " m with shake, " + moved[1].ToString("0.000") + " m without");
            Assert.Greater(moved[0], 0.03f);
            Assert.Less(moved[1], 0.01f);
        }

        [UnityTest]
        public IEnumerator SoundsVaryALittleInPitch()
        {
            yield return Load();
            foreach (var n in new[] { "release", "cart_land", "land_hard", "grab_miss" })
                Assert.IsTrue(game.Audio.Library.TryGet(n, out _), n);
            var pitches = new List<float>();
            for (int i = 0; i < 12; i++)
            {
                game.Feedback.MissedGrab(game.Ape.Centre);
                pitches.Add(game.Audio.GetComponentsInChildren<AudioSource>().Where(s => s.clip != null && s.clip.name == "grab_miss").Select(s => s.pitch).Last());
            }
            Assert.Greater(pitches.Max() - pitches.Min(), 0.02f);
            Assert.IsTrue(pitches.All(p => p > 0.9f && p < 1.1f));
        }

        [UnityTest]
        public IEnumerator DebugPanelSwitchesEveryEffect()
        {
            yield return Load();
            game.ToggleDebug();
            Assert.IsTrue(game.InputBlocked);
            yield return null;
            yield return null;
            Assert.AreEqual(7, game.Feedback.Rows.Count);
            var panel = game.Menus.GetComponent<UIDocument>().rootVisualElement.Q("debug");
            Assert.AreEqual(DisplayStyle.Flex, panel.resolvedStyle.display);
            foreach (var row in game.Feedback.Rows)
                foreach (var t in row.Toggles)
                {
                    var button = panel.Q<Button>("toggle_" + row.Label + "_" + t.Label);
                    UiPress.Submit(button);
                    Assert.IsFalse(t.Get(), row.Label + " " + t.Label);
                    StringAssert.EndsWith("off", button.text);
                }
            UiPress.Submit(panel.Q("row_Grab"));
            Assert.IsTrue(game.Feedback.IsOn(Moment.Grab, Feel.Body) && game.Feedback.IsOn(Moment.Grab, Feel.Visual));
            probe.Shot("feel_panel");
        }
    }
}
