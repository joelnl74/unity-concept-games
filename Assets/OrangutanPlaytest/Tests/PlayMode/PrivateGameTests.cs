using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ConceptGames;
using ConceptGames.Tests;
using NUnit.Framework;
using OrangutanSandbox;
using Unity.Netcode;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Orangutan.Playtest.Tests
{
    /// <summary>Hosting and joining with a code, by keyboard and by controller. The services are never contacted; see FakeGames.</summary>
    public sealed class PrivateGameTests : CoopTownFixture
    {
        private const string Build = "editor";      // what the panel calls itself in the Editor

        private readonly List<string> logged = new List<string>();
        private Hands hands;
        private FakeGames games;

        private VisualElement Root => panel.GetComponent<UIDocument>().rootVisualElement;
        private VisualElement Focused => Root.focusController.focusedElement as VisualElement;

        [SetUp]
        public void Prepare()
        {
            logged.Clear();
            Application.logMessageReceived += Listen;
            hands = new Hands();
        }

        [TearDown]
        public void PutBack()
        {
            hands.Dispose();
            Application.logMessageReceived -= Listen;
            Assert.AreEqual(ServicesInitializationState.Uninitialized, UnityServices.State, "a test went online");
            Assert.IsFalse(logged.Any(line => line.Contains(FakeGames.Code)), "a code is in the log");
        }

        private void Listen(string text, string trace, LogType type) => logged.Add(text);

        private IEnumerator OpenRoom()
        {
            yield return SceneManager.LoadSceneAsync("OrangutanPlaytest");
            yield return null;
            yield return null;
            panel = Object.FindAnyObjectByType<PlaytestPanel>();
            games = new FakeGames(FreePort.GiveTo(panel));
            panel.Use(games);
            panel.Options.StopSaving();         // the player's own settings stay as they are
            panel.Options.Reset();
            yield return null;
        }

        private bool IsShown(string part)
        {
            for (var e = Root.Q(part); e != null; e = e.parent)
            {
                if (e.resolvedStyle.display == DisplayStyle.None)
                {
                    return false;
                }
            }
            return true;
        }

        [UnityTest]
        public IEnumerator ABuildWithoutOnlinePlaySaysSoAndSoloIsStillFirst()
        {
            yield return OpenRoom();
            panel.Use(null);
            yield return null;
            Assert.AreEqual("solo", Focused.name);
            Assert.IsFalse(Control("host").enabledInHierarchy);
            Assert.IsFalse(Control("openJoin").enabledInHierarchy);
            StringAssert.Contains("not set up in this build", Root.Q<Label>("onlineHint").text);
            StringAssert.Contains("solo only", Root.Q<Label>("build").text);
            panel.Use(games);
            StringAssert.Contains("online ready", Root.Q<Label>("build").text);
            panel.Use(null);
            yield return hands.Tap(Key.DownArrow);
            Assert.AreEqual("hostLocal", Focused.name, "the focus goes round what cannot be pressed");
        }

        [UnityTest]
        public IEnumerator HostingWithAControllerGivesACodeToReadAndToCopy()
        {
            hands.PlugIn();
            yield return OpenRoom();
            Assert.AreEqual("solo", Focused.name);
            yield return hands.Tap(GamepadButton.DpadDown);
            Assert.AreEqual("host", Focused.name);
            yield return hands.Tap(GamepadButton.South);
            yield return WaitFor(() => IsShown("codeBox"));
            Assert.AreEqual("K7M 2QX", Root.Q<Label>("code").text);
            Assert.IsTrue(NetworkManager.Singleton.IsHost);
            Assert.AreEqual("copy", Focused.name);
            yield return hands.Tap(GamepadButton.South);
            Assert.AreEqual(PlaytestInvite.Format(Build, "playtest", FakeGames.Code), ConceptClipboard.Text);
            Assert.AreEqual("start", Focused.name, "the next thing to do");
            StringAssert.DoesNotContain(FakeGames.Code, panel.StatusText);

            yield return hands.Tap(GamepadButton.East);
            Assert.AreEqual("leave", Focused.name, "one press of Back shows the way out but does not take it");
            Assert.IsTrue(NetworkManager.Singleton.IsHost);
            yield return hands.Tap(GamepadButton.South);
            yield return WaitFor(() => panel.IsIdle && IsShown("solo"));
            Assert.AreEqual(1, games.Closed);
            Assert.AreEqual("", Root.Q<Label>("code").text);
        }

        [UnityTest]
        public IEnumerator ACodeIsTypedOnTheKeyboard()
        {
            yield return OpenRoom();
            yield return hands.Tap(Key.DownArrow);
            yield return hands.Tap(Key.DownArrow);
            yield return hands.Tap(Key.Enter);
            Assert.IsTrue(IsShown("typed"));
            Assert.IsFalse(Control("join").enabledSelf);
            // W, A, S and D are letters here, although they move through every other menu
            foreach (var (c, key) in new[] { ('w', Key.W), ('a', Key.A), ('s', Key.S), ('d', Key.D) })
            {
                yield return hands.Hold(key);
                Type(c, KeyCode.None);
                yield return hands.Hold();
            }
            Assert.AreEqual("WAS D··", Root.Q<Label>("typed").text);
            Assert.AreEqual("erase", Focused.name, "the letters moved the focus");
            for (int i = 0; i < 5; i++)
            {
                Type('\0', KeyCode.Backspace);
            }
            Assert.AreEqual("··· ···", Root.Q<Label>("typed").text);
            foreach (char c in "k7m2qx!z")
            {
                Type(c, KeyCode.None);
                yield return null;
            }
            Assert.AreEqual("K7M 2QX", Root.Q<Label>("typed").text);
            Assert.AreEqual("join", Focused.name);
            yield return hands.Tap(Key.Enter);
            yield return WaitFor(() => games.JoinedWith != null && panel.IsIdle);
            Assert.AreEqual(FakeGames.Code, games.JoinedWith);
        }

        // Typed characters come from the window itself and not from a device, and a run without a window has none. This is what UI Toolkit makes of them.
        private void Type(char c, KeyCode key)
        {
            using (var typed = KeyDownEvent.GetPooled(c, key, EventModifiers.None))
            {
                typed.target = Focused;
                Focused.SendEvent(typed);
            }
        }

        [UnityTest]
        public IEnumerator ACodeIsPickedWithAController()
        {
            hands.PlugIn();
            yield return OpenRoom();
            yield return hands.Tap(GamepadButton.DpadDown);
            yield return hands.Tap(GamepadButton.DpadDown);
            yield return hands.Tap(GamepadButton.South);
            foreach (char c in FakeGames.Code)
            {
                yield return MoveTo(c.ToString());
                yield return hands.Tap(GamepadButton.South);
            }
            Assert.AreEqual("K7M 2QX", Root.Q<Label>("typed").text);
            Assert.AreEqual("join", Focused.name);
            yield return hands.Tap(GamepadButton.South);
            yield return WaitFor(() => games.JoinedWith != null && panel.IsIdle);
            Assert.AreEqual(FakeGames.Code, games.JoinedWith);
            yield return hands.Tap(GamepadButton.East);
            Assert.IsTrue(IsShown("solo"));
            Assert.AreEqual("openJoin", Focused.name, "back where the player came from");
        }

        // Row by row down to the right one, then along it, as a player does.
        private IEnumerator MoveTo(string key)
        {
            var target = Root.Query<Button>(className: "key").ToList().Single(b => b.text == key);
            for (int i = 0; i < 8 && Focused.parent != target.parent; i++)
            {
                yield return hands.Tap(GamepadButton.DpadDown);
            }
            for (int i = 0; i < 9 && Focused != target; i++)
            {
                yield return hands.Tap(GamepadButton.DpadRight);
            }
            Assert.AreSame(target, Focused, key);
        }

        [UnityTest]
        public IEnumerator PastingTellsMixUpsApartBeforeAnybodyIsAsked()
        {
            yield return OpenRoom();
            Click("openJoin");
            foreach (var (text, words) in new[]
            {
                (PlaytestInvite.Format("0123456789ab", "playtest", FakeGames.Code), "different versions"),
                (PlaytestInvite.Format(Build, "elsewhere", FakeGames.Code), "another test environment"),
                ("see you at eight", "no game code to paste")
            })
            {
                ConceptClipboard.Text = text;
                Click("paste");
                yield return null;
                StringAssert.Contains(words, panel.StatusText);
                Assert.IsFalse(Control("join").enabledSelf, words);
            }
            ConceptClipboard.Text = PlaytestInvite.Format(Build, "playtest", FakeGames.Code);
            Click("paste");
            yield return null;
            Assert.AreEqual("join", Focused.name);
            Assert.IsNull(games.JoinedWith);
        }

        [UnityTest]
        public IEnumerator WhatGoesWrongIsSaidAndCanBeTriedAgain()
        {
            yield return OpenRoom();
            Click("openJoin");
            panel.EnterCode(FakeGames.Code);
            foreach (var problem in new[] { PrivateGameProblem.WrongCode, PrivateGameProblem.Full, PrivateGameProblem.OtherVersion, PrivateGameProblem.NoInternet, PrivateGameProblem.TooManyTries, PrivateGameProblem.Unknown })
            {
                games.Failure = new PrivateGameException(problem);
                Click("join");
                yield return WaitFor(() => panel.IsIdle);
                Assert.AreEqual(PrivateGameFault.TextOf(problem), panel.StatusText);
                Assert.AreEqual("K7M 2QX", Root.Q<Label>("typed").text, "nobody types it twice");
                Assert.AreEqual("join", Focused.name);
            }
            Click("joinBack");
            games.Failure = new RequestFailedException(CommonErrorCodes.TransportError, "");
            Click("host");
            yield return WaitFor(() => panel.IsIdle);
            StringAssert.Contains("No internet", panel.StatusText);
            Assert.IsTrue(Control("solo").enabledInHierarchy && IsShown("solo"));
        }

        [UnityTest]
        public IEnumerator WaitingCanBeCancelled()
        {
            yield return OpenRoom();
            games.TakesForever = true;
            Click("host");
            yield return null;
            Assert.IsTrue(IsShown("leave"));
            Assert.AreEqual("Cancel", Control("leave").text);
            Assert.AreEqual("leave", Focused.name);
            yield return hands.Tap(Key.Enter);
            yield return WaitFor(() => panel.IsIdle);
            StringAssert.Contains("Cancelled", panel.StatusText);
            Assert.AreEqual("solo", Focused.name);
        }

        [UnityTest]
        public IEnumerator OnePressOfBackCancelsWhileConnecting([Values(true, false)] bool answersAnyway)
        {
            hands.PlugIn();
            yield return OpenRoom();
            games.TakesForever = true;
            games.AnswersAnyway = answersAnyway;
            yield return hands.Tap(GamepadButton.DpadDown);
            yield return hands.Tap(GamepadButton.South);
            Assert.AreEqual("leave", Focused.name);
            Assert.AreEqual("Cancel", Root.Q<Label>("backHelp").text);
            yield return hands.Tap(GamepadButton.East);
            yield return WaitFor(() => panel.IsIdle);
            Assert.AreEqual("Cancelled.", panel.StatusText);
            Assert.AreEqual(answersAnyway ? 1 : 0, games.Closed, "the game that opened after all stays open");
            Assert.IsFalse(NetworkManager.Singleton.IsListening);
            Assert.IsNull(panel.InviteText, "the code of a game that is gone");
            Assert.AreEqual("", Root.Q<Label>("code").text);
            Assert.AreEqual("host", Focused.name);

            // and the next one works
            games.TakesForever = games.AnswersAnyway = false;
            yield return hands.Tap(GamepadButton.South);
            yield return WaitFor(() => IsShown("codeBox"));
            Assert.IsTrue(NetworkManager.Singleton.IsHost);
            Assert.AreEqual("Back", Root.Q<Label>("backHelp").text);
        }

        [UnityTest]
        public IEnumerator OnePressOfBackAlsoStopsLookingOnThisComputer()
        {
            hands.PlugIn();
            yield return OpenRoom();
            Click("joinLocal");
            yield return null;
            Assert.IsFalse(panel.IsIdle);
            yield return hands.Tap(GamepadButton.East);
            yield return WaitFor(() => panel.IsIdle);
            Assert.AreEqual("Cancelled.", panel.StatusText);
            Assert.IsTrue(IsShown("solo"));
        }

        [UnityTest]
        public IEnumerator SettingsAndQuitAreOnTheFirstScreen()
        {
            hands.PlugIn();
            yield return OpenRoom();
            yield return hands.Tap(GamepadButton.DpadUp);
            Assert.AreEqual("quit", Focused.name);
            yield return hands.Tap(GamepadButton.DpadUp);
            Assert.AreEqual("openSettings", Focused.name);
            yield return hands.Tap(GamepadButton.South);
            Assert.IsTrue(panel.Settings.IsOpen && IsShown("settings"));
            Assert.IsFalse(IsShown("solo"));
            Assert.AreEqual("soundTab", Focused.name);
            Assert.IsFalse(IsShown("cameraTab") || IsShown("controlsTab"), "pages for a player who is not here");
            Assert.IsNull(Town, "the town was loaded for it");

            yield return hands.Tap(GamepadButton.DpadDown);
            Assert.AreEqual("master", Focused.name);
            yield return hands.Tap(GamepadButton.RightShoulder);
            Assert.AreEqual("displayTab", Focused.name);
            yield return hands.Tap(GamepadButton.LeftShoulder);
            Assert.AreEqual("soundTab", Focused.name);
            yield return hands.Tap(GamepadButton.DpadRight);
            yield return hands.Tap(GamepadButton.DpadRight);
            Assert.AreEqual("accessTab", Focused.name);
            yield return hands.Tap(GamepadButton.DpadDown);
            yield return hands.Tap(GamepadButton.DpadRight);
            Assert.AreEqual(110, panel.Options.TextSize);
            Assert.IsTrue(Root.ClassListContains("osb-text-110"));
            yield return hands.Tap(GamepadButton.DpadDown);
            yield return hands.Tap(GamepadButton.South);
            Assert.IsTrue(panel.Options.HighContrast && Root.ClassListContains("osb-high-contrast"));
            yield return hands.Tap(GamepadButton.East);
            Assert.IsFalse(panel.Settings.IsOpen);
            Assert.IsTrue(IsShown("solo"));
            Assert.AreEqual("openSettings", Focused.name);
            Assert.IsFalse(IsShown("backPart"), "back leads nowhere from here");
        }

        // Reads what is saved and writes nothing: these are the settings of whoever uses this computer.
        [UnityTest]
        public IEnumerator TheFirstScreenStartsWithWhatIsSaved()
        {
            yield return SceneManager.LoadSceneAsync("OrangutanPlaytest");
            yield return null;
            panel = Object.FindAnyObjectByType<PlaytestPanel>();
            var saved = new SandboxOptions();
            Assert.IsTrue(Root.ClassListContains("osb-text-" + saved.TextSize));
            Assert.AreEqual(saved.HighContrast, Root.ClassListContains("osb-high-contrast"));
            Assert.AreEqual(saved.ScreenEdge, Root.Q("safe").style.left.value.value);
            panel.Options.StopSaving();
            panel.Options.Reset();
            panel.Options.TextSize = 130;
            yield return null;
            yield return null;
            Assert.AreEqual(39f, Control("solo").resolvedStyle.fontSize, 0.1f, "the setting changes nothing here");
        }

        [UnityTest]
        public IEnumerator AButtonOfTheControllerDeletesTheLastCharacter([Values(true, false)] bool isXbox)
        {
            if (isXbox)
            {
                hands.PlugIn();
            }
            else
            {
                hands.PlugInPlayStation();
            }
            yield return OpenRoom();
            Assert.IsFalse(IsShown("erasePart"));
            yield return hands.Tap(GamepadButton.DpadDown);
            yield return hands.Tap(GamepadButton.DpadDown);
            yield return hands.Tap(GamepadButton.South);
            Assert.IsTrue(IsShown("erasePart"));
            var chip = Root.Q<KeyChip>("eraseKey");
            Assert.AreEqual(isXbox ? "X" : "Square", chip.Text);
            Assert.AreEqual(isXbox ? VectorShapeKind.None : VectorShapeKind.Square, chip.Q<VectorShape>().Kind);
            yield return hands.Tap(GamepadButton.South);
            yield return hands.Tap(GamepadButton.DpadRight);
            yield return hands.Tap(GamepadButton.South);
            Assert.AreEqual("12· ···", Root.Q<Label>("typed").text);
            var before = Focused;
            yield return hands.Tap(GamepadButton.West);
            Assert.AreEqual("1·· ···", Root.Q<Label>("typed").text);
            Assert.AreSame(before, Focused, "deleting moves the focus");
            yield return hands.Tap(GamepadButton.West);
            yield return hands.Tap(GamepadButton.West);
            Assert.AreEqual("··· ···", Root.Q<Label>("typed").text);
            // the keyboard has Backspace, and the button does nothing on another page
            yield return hands.Tap(Key.LeftArrow);
            Assert.IsFalse(IsShown("erasePart"));
            yield return hands.Tap(GamepadButton.East);
            Assert.IsFalse(IsShown("typed") || IsShown("erasePart"));
        }

        [UnityTest]
        public IEnumerator TheGameStaysOpenInTheTownAndThePauseMenuKnowsTheCode()
        {
            yield return OpenRoom();
            Click("host");
            yield return WaitFor(() => IsShown("codeBox"));
            Click("start");
            yield return WaitFor(() => Town != null && !Town.IsWaiting, 90f);
            yield return null;
            Assert.AreEqual(0, games.Closed, "going into the town ended the session");
            Town.Menus.Open();
            yield return null;
            var line = Control("invite");
            Assert.AreEqual(DisplayStyle.Flex, line.resolvedStyle.display);
            StringAssert.Contains("K7M 2QX", line.text);
            ConceptClipboard.Text = "";
            Click("invite");
            Assert.AreEqual(PlaytestInvite.Format(Build, "playtest", FakeGames.Code), ConceptClipboard.Text);

            // up from Resume is Quit, and that takes the friend along
            var menus = Town.Menus.GetComponent<UIDocument>().rootVisualElement;
            yield return hands.Tap(Key.UpArrow);
            Assert.AreEqual("quit", (menus.focusController.focusedElement as VisualElement).name);
            yield return hands.Tap(Key.Enter);
            Assert.AreEqual("askFirst", (menus.focusController.focusedElement as VisualElement).name);
            StringAssert.Contains("ends the game for both", menus.Q("leaveAsk").Q<Label>("askText").text);
            yield return hands.Tap(Key.Escape);
            Assert.IsTrue(Town.Menus.IsOpen && NetworkManager.Singleton.IsHost);
        }

        [UnityTest]
        public IEnumerator AHostWhoseConnectionBreaksPlaysOnAlone()
        {
            yield return OpenRoom();
            Click("host");
            yield return WaitFor(() => IsShown("codeBox"));
            Click("start");
            yield return WaitFor(() => Town != null && !Town.IsWaiting, 90f);
            yield return new WaitForSeconds(0.5f);
            var at = Town.Ape.transform.position;
            NetworkManager.Singleton.Shutdown();        // what the transport does when the relay is gone
            yield return WaitFor(() => Town != null && !Town.IsShared);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("OrangutanSandbox", SceneManager.GetActiveScene().name);
            Assert.IsFalse(Town.IsWaiting);
            Assert.IsTrue(Town.DecidesWorld);
            Assert.Less(Flat(Town.Ape.transform.position - at), 0.3f);
            Assert.AreEqual(1, Enabled<OrangutanController>());
            Assert.AreEqual(DisplayStyle.None, Control("invite").resolvedStyle.display, "the code is worth nothing any more");
            StringAssert.Contains("broke", Town.Hud.Toasts.History[Town.Hud.Toasts.History.Count - 1].Text);
        }

        [UnityTest]
        public IEnumerator AnAutomatedRunNeverGetsAsFarAsTheServices()
        {
            yield return OpenRoom();
            var config = ScriptableObject.CreateInstance<PlaytestCloudConfig>();
            var real = new RelayGames(NetworkManager.Singleton, NetworkManager.Singleton.GetComponent<OrangutanSandbox.Coop.CoopSession>(), config, "", 1f);
            var attempt = real.HostAsync(default);
            yield return WaitFor(() => attempt.IsCompleted);
            Assert.AreEqual(PrivateGameProblem.NotSetUp, PrivateGameFault.Of(attempt.Exception, false));
            Object.Destroy(config);
        }
    }
}
