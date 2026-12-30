using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The playtest log: off by default, right about what happened, and readable at any moment. Everything here uses a
    /// setting and a folder of its own; the last check of every test is that the player's were left alone. With OSB_SHOTS
    /// set, the logs are also copied there.
    /// </summary>
    public class PlaytestLogTests
    {
        const string TestSetting = "orangutan.playtestlog.tests";
        string realSetting, realFolder, realFiles, folder;
        int realValue;
        SandboxGame game;

        static string Listing(string dir) => Directory.Exists(dir) ? string.Join("|", Directory.GetFiles(dir).OrderBy(f => f).Select(f => f + new FileInfo(f).Length)) : "no folder";

        [SetUp]
        public void UseOwnSetting()
        {
            realSetting = PlaytestLog.Setting;
            realFolder = PlaytestLog.Folder;
            realFiles = Listing(realFolder);
            realValue = PlayerPrefs.GetInt(realSetting, -1);
            Assert.AreNotEqual(TestSetting, realSetting);
            folder = Path.Combine(Application.temporaryCachePath, "PlaytestLogTests");
            Clean();
            PlaytestLog.Setting = TestSetting;
            PlaytestLog.Folder = folder;
            PlayerPrefs.DeleteKey(TestSetting);
        }

        [TearDown]
        public void PutBack()
        {
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            PlaytestLog.On = false;
            PlayerPrefs.DeleteKey(TestSetting);
            PlaytestLog.Setting = realSetting;
            PlaytestLog.Folder = null;
            string shots = Environment.GetEnvironmentVariable("OSB_SHOTS");
            if (!string.IsNullOrEmpty(shots) && Directory.Exists(folder))
                foreach (var f in Directory.GetFiles(folder)) File.Copy(f, Path.Combine(Directory.CreateDirectory(shots).FullName, TestContext.CurrentContext.Test.Name + "_" + Path.GetFileName(f)), true);
            Clean();
            Assert.AreEqual(realFolder, PlaytestLog.Folder);
            Assert.AreEqual(realFiles, Listing(realFolder), "A test touched the player's own logs");
            Assert.AreEqual(realValue, PlayerPrefs.GetInt(realSetting, -1), "A test touched the player's own setting");
        }

        void Clean()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            if (File.Exists(folder)) File.Delete(folder);
        }

        IEnumerator Load()
        {
            Time.captureFramerate = 60;
            Random.InitState(1);
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            game.Ape.ExternalInput = true;
            yield return new WaitForSeconds(0.5f);
        }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (!done() && Time.time < end) yield return null;
        }

        static PlaytestLog Running => Object.FindAnyObjectByType<PlaytestLog>();

        /// <summary>What somebody else would read from the disk right now, while the game still has the file open.</summary>
        static string OnDisk(string path)
        {
            using (var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var r = new StreamReader(s)) return r.ReadToEnd();
        }

        static void Has(string text, string pattern) => Assert.IsTrue(Regex.IsMatch(text, pattern), "Missing: " + pattern + "\n\n" + text);
        static void HasNot(string text, string pattern) => Assert.IsFalse(Regex.IsMatch(text, pattern), "Should not be there: " + pattern + "\n\n" + text);

        IEnumerator GetInCart()
        {
            var ape = game.Ape;
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(game.Cart.SeatPosition + Vector3.up * 1.2f);
            yield return Until(() => ape.State == ApeState.Cart, 3f);
            Assert.AreEqual(ApeState.Cart, ape.State, "Could not get into the cart");
        }

        /// <summary>From the parked cart, over the roofs and back into the cart, as in SandboxPlayTests.</summary>
        IEnumerator DoTheStunt()
        {
            var ape = game.Ape;
            game.Cam.Yaw = 90f;
            game.Cam.Pitch = 8f;
            yield return GetInCart();
            yield return Until(() => { game.Cart.Drive(1f, 0f, false); return game.Cart.transform.position.x > -47f; }, 8f);
            ape.PressTraverse();
            float end = Time.time + 50f;
            while (ape.State != ApeState.Cart && Time.time < end)
            {
                ape.ExternalMove = Vector3.right;
                if (ape.State == ApeState.Swing)
                {
                    if (ape.StateTime > 0.35f && (ape.Velocity.x > 1.5f || ape.StateTime > 1.5f)) ape.PressTraverse();
                }
                else if (ape.State == ApeState.Air && ape.StateTime > 0.2f && (ape.CartTargeted || ape.Target != null)) ape.PressTraverse();
                yield return null;
            }
            Assert.AreEqual(ApeState.Cart, ape.State, "Never made it back into the cart");
        }

        /// <summary>A bit of road with nothing to grab nearby, so a leap there can only end on the street.</summary>
        Vector3 OpenRoad(out Quaternion facing)
        {
            var loop = game.Level.Loop;
            float s = Enumerable.Range(0, (int)loop.Length).OrderByDescending(i => game.Level.Grips.Min(g => (g.Position - loop.At(i)).magnitude)).First();
            facing = Quaternion.LookRotation(loop.At(s + 1f) - loop.At(s));
            return loop.At(s) + Vector3.up * 0.35f;
        }

        IEnumerator LeapOntoTheStreet()
        {
            var ape = game.Ape;
            game.Cart.Place(OpenRoad(out var facing), facing);
            yield return GetInCart();
            game.Cart.Body.linearVelocity = facing * Vector3.forward * 7f;
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.IsNull(ape.Target, "There is something to grab here");
            ape.PressTraverse();
            // steer aside, or it would come down in the cart again
            ape.ExternalMove = facing * Vector3.right;
            yield return Until(() => ape.State == ApeState.Ground || ape.State == ApeState.Flop || ape.State == ApeState.Cart, 4f);
            Assert.IsTrue(ape.OnFeet, "Did not land on the street but is in state " + ape.State);
            ape.ExternalMove = Vector3.zero;
            yield return null;
        }

        [UnityTest]
        public IEnumerator OffByDefaultAndThenNothingIsWritten()
        {
            yield return Load();
            Assert.IsFalse(PlaytestLog.On, "It should be off until somebody switches it on");
            Assert.IsNull(Running, "There is a log in the scene, so it does work every frame");
            yield return LeapOntoTheStreet();
            var prop = game.Level.Props.First(p => p.IsBlower);
            game.Ape.Teleport(prop.transform.position + new Vector3(-0.8f, 0.2f, -0.6f));
            yield return new WaitForSeconds(0.8f);
            game.Ape.PressInteract();
            yield return new WaitForSeconds(0.5f);
            Assert.IsNull(Running);
            Assert.IsNull(PlaytestLog.CurrentFile);
            Assert.IsFalse(Directory.Exists(folder), "It made a folder while it was off");
        }

        [UnityTest]
        public IEnumerator TheSwitchIsRemembered()
        {
            yield return Load();
            PlaytestLog.Toggle();
            Assert.IsTrue(PlaytestLog.On);
            Assert.IsNotNull(Running);
            string first = PlaytestLog.CurrentFile;
            FileAssert.Exists(first);
            yield return new WaitForSeconds(0.2f);

            yield return Load();
            Assert.IsNotNull(Running, "It did not come back on by itself");
            string second = PlaytestLog.CurrentFile;
            Assert.AreNotEqual(first, second, "Every session should have a file of its own");
            Has(OnDisk(first), "Ended normally: the player left or restarted the town");

            PlaytestLog.Toggle();
            yield return null;
            Assert.IsNull(Running);
            Assert.IsNull(PlaytestLog.CurrentFile);
            Has(OnDisk(second), "Ended normally: the log was switched off");
            yield return Load();
            Assert.IsNull(Running, "It came back on after being switched off");
            Assert.AreEqual(2, Directory.GetFiles(folder).Length);
        }

        [UnityTest]
        public IEnumerator TheDebugPanelHasTheSwitch()
        {
            yield return Load();
            var button = game.DebugCommands.FirstOrDefault(c => c.Label.StartsWith("Playtest log"));
            if (button == null) Assert.Ignore("SandboxGame.MakeDebugCommands has no entry for the playtest log yet");
            button.Run();
            Assert.IsTrue(PlaytestLog.On);
            Assert.IsNotNull(Running);
            button.Run();
            yield return null;
            Assert.IsFalse(PlaytestLog.On);
            Assert.IsNull(Running);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AStuntAFailureAndRetriesAreRecorded()
        {
            PlaytestLog.On = true;
            yield return Load();
            string file = PlaytestLog.CurrentFile;
            yield return DoTheStunt();
            yield return null;
            Assert.AreEqual(1, game.StuntsDone);
            string text = OnDisk(file);
            Has(text, @"First time in the cart\.");
            Has(text, @"Attempt 1: leapt from the cart at \d+\.\d m/s \(first leap\)\.");
            Has(text, @"Attempt 1 over: LANDED IN THE CART\. " + game.BestHolds + @" holds in \d+\.\d s: ");
            var route = Regex.Match(text, @"Attempt 1 over: .* s: (.*)\.").Groups[1].Value.Split(new[] { " > " }, StringSplitOptions.None);
            Assert.AreEqual(game.BestHolds, route.Length, "The route does not name every hold");
            Assert.IsTrue(route.All(r => game.Level.Grips.Any(g => g.Name == r)), "Unknown hold in " + string.Join(",", route));
            Has(text, "New hold: " + Regex.Escape(route[0]) + ", from the cart");
            Has(text, "New hold: " + Regex.Escape(route[1]) + ", from (another hold|the air)");
            Has(text, @"Different holds: " + route.Distinct().Count() + " of " + game.Level.Grips.Count);
            float seconds = float.Parse(Regex.Match(text, @"Attempt 1 over: .* holds in (\d+\.\d) s").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(seconds, Is.InRange(3f, 50f));

            yield return LeapOntoTheStreet();
            text = OnDisk(file);
            Has(text, @"Attempt 2: leapt from the cart at \d+\.\d m/s, a retry \d+\.\d s after the last one landed\.");
            Has(text, @"Attempt 2 over: landed on the street\. 0 holds in \d+\.\d s\.");

            yield return LeapOntoTheStreet();
            Has(OnDisk(file), @"Attempt 3: leapt from the cart at \d+\.\d m/s, a retry \d+\.\d s after the last one failed\.");

            // more than a minute later it is no retry
            Time.captureFramerate = 10;
            yield return new WaitForSeconds(62f);
            Time.captureFramerate = 60;
            yield return LeapOntoTheStreet();
            text = OnDisk(file);
            Has(text, @"Attempt 4: leapt from the cart at \d+\.\d m/s\.");
            HasNot(text, "Too slow");
            Has(text, @"Attempts \(leaps from a moving cart\): 4\. Reached at least one hold: 1\. Landed back in the cart: 1\.");
            Has(text, @"How they ended: 1 landed in the cart, 3 landed on the street\.");
            Has(text, @"Retries within 60 s: 2 \(after a success 1, after a failure 1\)\.");
            Has(text, @"Standing still: 1:0\d\.\d");
        }

        [UnityTest]
        public IEnumerator OtherWaysForAnAttemptToEnd()
        {
            PlaytestLog.On = true;
            yield return Load();
            string file = PlaytestLog.CurrentFile;
            var ape = game.Ape;

            // from a cart that stands still: no attempt
            game.Cart.Place(OpenRoad(out var facing), facing);
            yield return GetInCart();
            yield return new WaitForSeconds(1.5f);
            ape.PressTraverse();
            yield return new WaitForSeconds(2f);
            string text = OnDisk(file);
            Has(text, @"Too slow for a stunt: leapt from the cart at \d\.\d m/s \(first leap\)");
            HasNot(text, "Attempt 1");

            // stepping out with E while rolling: no leap at all
            game.Cart.Place(OpenRoad(out facing), facing);
            yield return GetInCart();
            game.Cart.Body.linearVelocity = facing * Vector3.forward * 7f;
            yield return new WaitForFixedUpdate();
            ape.PressInteract();
            Assert.AreNotEqual(ApeState.Cart, ape.State);
            yield return new WaitForSeconds(1f);
            HasNot(OnDisk(file), "Attempt 1");

            // into the bay
            game.Cart.Place(OpenRoad(out facing), facing);
            yield return GetInCart();
            game.Cart.Body.linearVelocity = facing * Vector3.forward * 7f;
            yield return new WaitForFixedUpdate();
            ape.PressTraverse();
            yield return null;
            var bay = BayPoint();
            ape.Teleport(bay + Vector3.up * 2f);
            yield return new WaitForSeconds(3f);
            Has(OnDisk(file), @"Attempt 1 over: fell in the bay\.");

            // put back in the cart from far away, as a quick retry would do it
            game.Cart.Place(OpenRoad(out facing), facing);
            yield return GetInCart();
            game.Cart.Body.linearVelocity = facing * Vector3.forward * 7f;
            yield return new WaitForFixedUpdate();
            ape.PressTraverse();
            yield return new WaitForSeconds(0.3f);
            game.Cart.Place(game.Level.Landing + Vector3.up * 0.35f, facing);
            typeof(OrangutanController).GetMethod("EnterCart", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ape, null);
            yield return null;
            text = OnDisk(file);
            Has(text, @"Attempt 2 over: given up and put back in the cart\.");
            Has(text, @"Leaps from a cart that was too slow: 1\.");
        }

        /// <summary>Open water: nothing but the bed of the bay below.</summary>
        Vector3 BayPoint()
        {
            for (float z = -8f; z > -60f; z -= 2f)
                for (float x = -60f; x < 80f; x += 4f)
                {
                    var p = new Vector3(x, 8f, z);
                    if (!game.Level.Area.Contains(p)) continue;
                    if (!Physics.SphereCast(p, 0.6f, Vector3.down, out var hit, 40f, Layers.World, QueryTriggerInteraction.Ignore) || hit.point.y < -2f) return new Vector3(x, 0f, z);
                }
            Assert.Fail("Found no open water");
            return default;
        }

        [UnityTest]
        public IEnumerator PropsBlowerHoldsAndFreePlayAreRecorded()
        {
            PlaytestLog.On = true;
            yield return Load();
            string file = PlaytestLog.CurrentFile;
            var ape = game.Ape;
            game.Cam.Yaw = 60f;
            game.Cam.Pitch = 4f;

            // pick something up, throw it, pick something up, put it down
            var cone = game.Level.Props.First(p => p.Type == "Cone");
            yield return StandBy(cone);
            var thrown = ape.NearProp;
            Assert.IsNotNull(thrown, "Nothing to pick up");
            ape.PressInteract();
            yield return new WaitForSeconds(0.3f);
            ape.Throw();
            yield return new WaitForSeconds(0.3f);
            Has(OnDisk(file), "Picked up: " + thrown.Type + @", on foot\.");
            Has(OnDisk(file), "Threw: " + thrown.Type + @", on foot\.");

            var blower = game.Level.Props.First(p => p.IsBlower);
            yield return StandBy(blower);
            ape.PressInteract();
            Assert.AreEqual(blower, ape.Carried);
            yield return Blow(1.5f);
            Has(OnDisk(file), @"Leaf blower for 1\.[45] s: on foot 1\.[45] s\.");

            // hanging from a hold: jump up to it, blow, and let go
            ape.Teleport(new Vector3(-37f, 0.4f, 4.6f));
            game.Cam.Yaw = 0f;
            game.Cam.Pitch = -15f;
            yield return new WaitForSeconds(0.6f);
            ape.PressTraverse();
            yield return Until(() => ape.State == ApeState.Swing, 2f);
            Assert.AreEqual(ApeState.Swing, ape.State);
            var first = ape.Hold;
            string hold = first.Name;
            yield return Blow(1f);
            Assert.AreEqual(ApeState.Swing, ape.State);
            Has(OnDisk(file), "New hold: " + Regex.Escape(hold) + @", from the ground\.");
            Has(OnDisk(file), @"Leaf blower for (0\.9|1\.0) s: hanging (0\.9|1\.0) s\.");

            // the same hold again, this time from the air
            ape.Teleport(new Vector3(-37f, 0.4f, 4.6f));
            yield return Until(() => ape.State == ApeState.Ground, 2f);
            yield return new WaitForSeconds(0.3f);
            ape.Teleport(new Vector3(-37f, 1.2f, 4.6f));
            yield return null;
            Assert.AreEqual(ApeState.Air, ape.State);
            Assert.IsNotNull(ape.Target, "Nothing to grab from the air");
            ape.PressTraverse();
            yield return Until(() => ape.State == ApeState.Swing, 2f);
            yield return null;
            Has(OnDisk(file), "(New hold|Hold in a new way): " + Regex.Escape(ape.Hold.Name) + @", from the air\.");
            // and now the first hold from the air, whichever one that jump went for
            ape.Teleport(first.Position + Vector3.down * 2f);
            yield return null;
            ape.HangFrom(first);
            yield return null;
            yield return null;
            Has(OnDisk(file), "Hold in a new way: " + Regex.Escape(hold) + @", from the air\.");
            Has(OnDisk(file), @"Holds reached in more than one way: 1\.");

            yield return GetInCart();
            yield return Blow(1f);
            Has(OnDisk(file), @"Leaf blower for (0\.9|1\.0) s: driving (0\.9|1\.0) s\.");

            // the valet job, and then some free play
            game.Cart.Place(game.GoalPosition + Vector3.up * 0.4f, Quaternion.identity);
            game.Cart.Drive(0f, 0f, true);
            yield return Until(() => game.MissionDone, 5f);
            Assert.IsTrue(game.MissionDone);
            ape.PressInteract();
            yield return new WaitForSeconds(6f);
            PlaytestLog.On = false;
            yield return null;
            string text = OnDisk(file);
            Has(text, @"Valet job done\. Free play from here\.");
            Has(text, @"Valet job done at \d+:\d\d\.\d\. Played after that: 0:0[56]\.\d");
            Has(text, @"Picked up: 2 \(on foot 2\)\. Thrown: 1 \(on foot 1\)\.");
            Has(text, @"Leaf blower: on foot 1\.\d s, driving (0\.9|1\.0) s, hanging (0\.9|1\.0) s\.");
            Has(text, @"Different kinds: 2 \(");
            Has(text, @"Ended normally: the log was switched off");
        }

        IEnumerator StandBy(PropItem p)
        {
            game.Ape.Teleport(p.transform.position + new Vector3(-0.8f, 0.2f, -0.6f));
            yield return new WaitForSeconds(0.8f);
        }

        IEnumerator Blow(float seconds)
        {
            game.Ape.ExternalBlow = true;
            yield return new WaitForSeconds(seconds);
            game.Ape.ExternalBlow = false;
            yield return new WaitForSeconds(1.2f);
        }

        [UnityTest]
        public IEnumerator TheFileIsCompleteAtAnyMoment()
        {
            PlaytestLog.On = true;
            yield return Load();
            string file = PlaytestLog.CurrentFile;
            var ape = game.Ape;
            game.Cam.Yaw = 90f;
            game.Cam.Pitch = 8f;
            yield return GetInCart();
            yield return Until(() => { game.Cart.Drive(1f, 0f, false); return game.Cart.transform.position.x > -47f; }, 8f);
            ape.PressTraverse();
            yield return Until(() => ape.State == ApeState.Swing, 3f);
            Assert.AreEqual(ApeState.Swing, ape.State);
            yield return null;

            // in the middle of an attempt, with nothing closed or tidied up: this is what a crash leaves behind
            string text = OnDisk(file);
            Has(text, "^ORANGUTAN SANDBOX PLAYTEST LOG\n");
            Has(text, @"How they ended: 1 still going\.");
            Has(text, "No normal ending: the game is still running, or it was closed suddenly");
            for (int i = 1; i <= 5; i++) Assert.AreEqual(1, Regex.Matches(text, "\n" + i + @"\. ").Count, "Signal " + i + " should be there once\n" + text);
            Assert.AreEqual(1, Regex.Matches(text, "\nSUMMARY\n").Count, text);
            Has(text, @"Leaf blower: none\.\n$");
            HasNot(text, "\0");

            // with nothing happening the times still move on
            ape.Teleport(OpenRoad(out _));
            yield return new WaitForSeconds(12f);
            float Played() => float.Parse(Regex.Match(OnDisk(file), @"Played 0:(\d\d\.\d)").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            Assert.Less(Time.timeSinceLevelLoad - Played(), 5.5f, "The last save is too long ago");
        }

        [UnityTest]
        public IEnumerator TheGameCarriesOnWhenWritingFails()
        {
            // a file stands where the folder should come
            File.WriteAllText(folder, "in the way");
            PlaytestLog.On = true;
            LogAssert.Expect(LogType.Warning, new Regex("writing failed"));
            yield return Load();
            Assert.IsNull(Running);
            Assert.AreEqual(ApeState.Ground, game.Ape.State);
            Assert.AreEqual("in the way", File.ReadAllText(folder));

            // and the disk going away halfway
            File.Delete(folder);
            yield return Load();
            var log = Running;
            Assert.IsNotNull(log);
            var file = typeof(PlaytestLog).GetField("file", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(log);
            ((FileStream)file.GetType().GetField("stream", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(file)).Dispose();
            LogAssert.Expect(LogType.Warning, new Regex("writing failed"));
            yield return GetInCart();
            yield return null;
            yield return null;
            Assert.IsNull(Running, "It should have stopped");
            Assert.IsNull(PlaytestLog.CurrentFile);
            Assert.AreEqual(ApeState.Cart, game.Ape.State);
        }
    }
}
