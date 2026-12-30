using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// What makes the signature stunt worth doing again: a result to beat, timing that pays off, a quick retry, a clear
    /// finish and a reason when it fails. OSB_SHOTS saves screenshots of the banner, a failed attempt and the retry hint.
    /// </summary>
    public class StuntLoopTests
    {
        const float CueX = -47f;        // the leap is on time when the cart gets here, just before the cafe awning

        SandboxGame game;
        OrangutanController ape;
        GolfCart cart;
        float toastsFrom, lastAlong;
        Grip lastHold;

        static string ShotDir => System.Environment.GetEnvironmentVariable("OSB_SHOTS");

        [SetUp]
        public void Fresh() => StuntBests.Forget();

        [TearDown]
        public void RestoreClock() => Time.captureFramerate = 0;

        IEnumerator Load()
        {
            Time.captureFramerate = 60;
            Random.InitState(1);
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            ape = game.Ape;
            cart = game.Cart;
            ape.ExternalInput = true;
            game.Cam.Yaw = 90f;
            game.Cam.Pitch = 8f;
            toastsFrom = Time.unscaledTime;
        }

        IEnumerator Until(System.Func<bool> done, float seconds, string otherwise)
        {
            float end = Time.time + seconds;
            while (!done())
            {
                Assert.Less(Time.time, end, otherwise);
                yield return null;
            }
        }

        IEnumerator GetIn()
        {
            ape.Teleport(cart.SeatPosition + Vector3.up * 1.2f);
            yield return Until(() => ape.State == ApeState.Cart, 4f, "Could not get into the cart");
        }

        /// <summary>Drives up Main Street and leaps at the cafe awning, with the stick towards it.</summary>
        IEnumerator Leap(float speed = 9f, float cue = CueX)
        {
            if (ape.State != ApeState.Cart) yield return GetIn();
            yield return Until(() =>
            {
                cart.Drive(Mathf.Clamp((speed - cart.Speed) * 1.5f + speed / 13.5f * 0.2f, -1f, 1f), 0f, false);
                if (cart.transform.position.x > cue - 0.4f * speed) ape.ExternalMove = new Vector3(1f, 0f, 1f).normalized;
                return cart.transform.position.x >= cue;
            }, 12f, "The cart never reached the cafe");
            toastsFrom = Time.unscaledTime;
            ape.PressTraverse();
            Assert.AreEqual(ApeState.Reach, ape.State, "The leap did not go for a hold");
        }

        List<string> Toasts() => ConceptServices.Toasts.History.Where(t => t.Time >= toastsFrom).Select(t => t.Text).ToList();

        /// <summary>Toasts go by the real clock, so before a screenshot the ones of the test before have to go.</summary>
        IEnumerator OldToastsGone()
        {
            if (!string.IsNullOrEmpty(ShotDir)) yield return new WaitForSecondsRealtime(4.5f);
        }

        IEnumerator Shot(string name)
        {
            if (string.IsNullOrEmpty(ShotDir)) yield break;
            yield return new WaitForSecondsRealtime(0.3f);
            Directory.CreateDirectory(ShotDir);
            var canvas = Object.FindObjectsByType<Canvas>().Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
            var rt = new RenderTexture(1600, 900, 24);
            var cam = game.Cam.Cam;
            foreach (var c in canvas) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 0.5f; }
            Canvas.ForceUpdateCanvases();
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            foreach (var c in canvas) c.renderMode = RenderMode.ScreenSpaceOverlay;
            RenderTexture.active = rt;
            var t = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(ShotDir, name + ".png"), t.EncodeToPNG());
            Object.Destroy(t);
            rt.Release();
        }

        // ------------------------------------------------------------------ 1: a result to beat
        /// <summary>Goes through the stunt as the game sees it: leap, grab, drop in.</summary>
        IEnumerator Finish(int holds, float seconds)
        {
            yield return Until(() => ape.State == ApeState.Ground, 3f, "Never landed");
            game.OnLeapFromCart(9f);
            for (int i = 0; i < holds; i++) game.OnGrab(game.Level.Grips[0], Vector3.right);
            yield return new WaitForSeconds(seconds);
            Assert.IsTrue(game.OnEnterCart(true), "This does not count as a stunt");
        }

        string Expect(string versus, int bestHolds, float bestSeconds) =>
            string.Format(CultureInfo.InvariantCulture, game.Rules.ResultText + versus, game.LastHolds, game.LastSeconds, bestHolds, bestSeconds);

        [UnityTest]
        public IEnumerator TheBannerShowsTheRunAndNamesTheBestItBeat()
        {
            yield return Load();
            yield return OldToastsGone();
            var r = game.Rules;
            yield return Finish(12, 3f);
            Assert.AreEqual(12, game.LastHolds);
            Assert.AreEqual(3f, game.LastSeconds, 0.11f);
            Assert.AreEqual(Expect(r.FirstResultText, 0, 0f), game.Hud.BannerShown);
            float first = game.BestSeconds;

            yield return Finish(2, 2f);         // faster with fewer holds: this used to get no praise
            Assert.AreEqual(Expect(r.BestTimeText, 12, first), game.Hud.BannerShown);
            Assert.AreEqual(12, game.BestHolds, "A faster run took the best number of holds away");
            float second = game.BestSeconds;
            Assert.Less(second, first);
            yield return Shot("banner_best_time");

            yield return Finish(13, 2.5f);      // slower with more holds
            Assert.AreEqual(Expect(r.BestHoldsText, 12, second), game.Hud.BannerShown);
            Assert.AreEqual(second, game.BestSeconds, "More holds took the best time away");

            yield return Finish(5, 2.5f);       // neither
            Assert.AreEqual(Expect(r.NoBestText, 13, second), game.Hud.BannerShown);

            yield return Finish(14, 1f);        // both
            Assert.AreEqual(Expect(r.BestBothText, 13, second), game.Hud.BannerShown);
            Assert.AreEqual(14, game.BestHolds);
            yield return Shot("banner_best_both");
            Assert.AreEqual(5, new[] { r.FirstResultText, r.BestTimeText, r.BestHoldsText, r.BestBothText, r.NoBestText }.Distinct().Count());
        }

        [UnityTest]
        public IEnumerator BestsAreSavedAwayFromThePlayers()
        {
            const string Player = "concept.orangutan-sandbox.";
            string Stored(string prefix) => PlayerPrefs.GetInt(prefix + "stunt-holds", -1) + " holds, " + PlayerPrefs.GetFloat(prefix + "stunt-seconds", -1f) + " s";
            string mine = Stored(Player);
            yield return Load();
            yield return Finish(7, 1.5f);
            float seconds = game.BestSeconds;
            Assert.AreEqual(1.5f, seconds, 0.11f);
            Assert.AreEqual("7 holds, " + seconds + " s", Stored(TestBests.Prefix), "The bests are not in PlayerPrefs");
            yield return Load();
            Assert.AreEqual(0, game.StuntsDone);
            Assert.AreEqual(7, game.BestHolds, "The best holds did not survive a restart of the game");
            Assert.AreEqual(seconds, game.BestSeconds, "The best time did not survive a restart of the game");
            Assert.AreEqual(mine, Stored(Player), "A test changed the bests of whoever plays on this computer");
        }

        // ------------------------------------------------------------------ 2: timing that matters
        /// <summary>
        /// The same player twice, once letting go when it moves fastest towards the next hold and once when it moves
        /// fastest away from it. "waits" lets the first pass go by, like someone who first looks where to go.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator WellTimedReleasesAreClearlyFaster([Values(false, true)] bool waits)
        {
            var mean = new float[2];
            string log = "";
            int runs = 0;
            foreach (float speed in new[] { 6f, 9f, 12f })
                foreach (float cue in new[] { -47.6f, -47f, -46.4f })
                {
                    runs++;
                    for (int poor = 0; poor < 2; poor++)
                    {
                        yield return Load();
                        yield return Leap(speed, cue);
                        float leapt = Time.time;
                        yield return Swing(poor == 0 ? 1f : -1f, waits ? 0.35f : 0.12f);
                        mean[poor] += Time.time - leapt;
                        log += "\n" + speed + " m/s from " + cue + (poor == 0 ? " good " : " poor ") + (Time.time - leapt).ToString("0.0", CultureInfo.InvariantCulture) + " s, " + game.LastHolds + " holds";
                    }
                }
            float faster = 1f - mean[0] / mean[1];
            log = "[Timing] " + (waits ? "waiting" : "quick") + " player: good " + (mean[0] / runs).ToString("0.0", CultureInfo.InvariantCulture) + " s, poor " + (mean[1] / runs).ToString("0.0", CultureInfo.InvariantCulture) + " s, " + (faster * 100f).ToString("0") + "% faster" + log;
            Debug.Log(log);
            Assert.Greater(faster, waits ? 0.1f : 0.15f, log);
        }

        /// <summary>Swings all the way and drops into the cart. "way" is 1 to let go towards the next hold and -1 to let go away from it.</summary>
        IEnumerator Swing(float way, float notBefore)
        {
            lastHold = null;
            float end = Time.time + 60f;
            while (ape.State != ApeState.Cart)
            {
                Assert.Less(Time.time, end, "Never got back into the cart, " + Where());
                if (OfferedAtTheFinish) { if (ape.StateTime > 0.2f) ape.PressTraverse(); }
                else Onward(way, notBefore);
                yield return null;
            }
            Assert.AreEqual(1, game.StuntsDone, "The stunt was not recognised");
        }

        bool OfferedAtTheFinish => ape.State == ApeState.Swing && ape.CartTargeted && game.AtFinish(ape.Centre, game.HoldsThisStunt);
        string Where() => ape.State + " on " + ape.Hold?.Name + " at " + ape.transform.position + " after " + game.HoldsThisStunt + " holds, cart at " + cart.transform.position;

        /// <summary>One frame of a player who goes from hold to hold.</summary>
        void Onward(float way, float notBefore)
        {
            Assert.IsFalse(ape.State == ApeState.Ground && ape.transform.position.y < game.Rules.StreetHeight, "Fell on the street");
            ape.ExternalMove = Vector3.right;
            if (ape.State == ApeState.Swing)
            {
                if (ape.Hold != lastHold) { lastHold = ape.Hold; lastAlong = -99f; }
                float along = ape.Target != null ? way * Vector3.Dot(ape.Velocity, (ape.Target.Position - lastHold.Position).normalized) : 0f;
                bool best = ape.StateTime > notBefore && along > 0.5f && along < lastAlong;
                lastAlong = along;
                if (ape.Target != null && !ape.CartTargeted && (best || ape.StateTime > 2.5f)) ape.PressTraverse();
            }
            else if (ape.State == ApeState.Air && ape.StateTime > 0.2f && (ape.Target != null || ape.CartTargeted)) ape.PressTraverse();
            else if (ape.State == ApeState.Ground && ape.StateTime > (ape.Target != null ? 0.2f : 0.6f)) ape.PressTraverse();
        }

        // ------------------------------------------------------------------ 3: quick retry
        void AssertAtTheStart(Vector3 at, string when)
        {
            Assert.AreEqual(ApeState.Cart, ape.State, "R " + when + " did not put it in the driver's seat");
            Assert.Less((cart.transform.position - at).magnitude, 0.3f, "R " + when + " did not put the cart at its start");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(cart.transform.eulerAngles.y, 90f)), 3f, "The cart does not face down Main Street");
            Assert.Less(cart.Body.linearVelocity.magnitude, 0.5f, "The cart is still rolling");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(game.Cam.Yaw, 90f)), 3f, "The camera does not look down Main Street");
            Assert.IsFalse(game.AttemptLive);
            Assert.AreEqual(0, game.HoldsThisStunt);
        }

        [UnityTest]
        public IEnumerator RStartsAgainDuringAnAttempt([Values("flying", "swinging", "falling", "on a roof")] string when)
        {
            yield return Load();
            var start = cart.transform.position;
            yield return Leap();
            if (when != "flying") yield return Until(() => ape.State == ApeState.Swing, 3f, "Missed the first hold");
            if (when == "falling") ape.Teleport(ape.transform.position + Vector3.up * 3f);
            if (when == "on a roof")
            {
                ape.ExternalMove = Vector3.zero;
                ape.Teleport(game.Level.Roofs);
                yield return Until(() => ape.State == ApeState.Ground, 4f, "Never landed on the roof");
            }
            Assert.IsTrue(game.AttemptLive);
            ape.ExternalMove = Vector3.zero;
            game.CallCart();
            AssertAtTheStart(start, when);
            yield return new WaitForSeconds(0.6f);
            cart.Drive(0f, 0f, false);
            AssertAtTheStart(start, when);
            // and the next try works
            yield return Leap();
            yield return Swing(1f, 0.12f);
        }

        [UnityTest]
        public IEnumerator RStartsAgainShortlyAfterAnAttemptAndThenCallsTheCartAgain()
        {
            yield return Load();
            var start = cart.transform.position;
            var street = new Vector3(-20f, 0.4f, 1.5f);
            Assert.IsNull(StartsWith(game.Hud.HintShown, "R "), "There is nothing to try again yet");

            // before any attempt R brings the cart
            ape.Teleport(street);
            yield return Until(() => ape.State == ApeState.Ground, 3f, "Never landed");
            game.CallCart();
            AssertCalled(start, "before an attempt");

            yield return Load();
            yield return OldToastsGone();
            yield return Leap();
            yield return Until(() => ape.State == ApeState.Swing, 3f, "Missed the first hold");
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(street);
            yield return Until(() => !game.AttemptLive, 3f, "Landing on the street did not end the attempt");
            float ended = Time.time;
            Assert.AreEqual(game.Rules.RetryHint, game.Hud.HintShown, "Nothing says that R tries again");
            yield return Shot("failed_street_and_retry");
            while (Time.time < ended + game.Rules.RetryTime - 1f) yield return null;
            Assert.AreEqual(game.Rules.RetryHint, game.Hud.HintShown);
            game.CallCart();
            AssertAtTheStart(start, "just in time");
            Assert.IsNull(StartsWith(game.Hud.HintShown, "R "), "The hint stays after R was used");

            yield return new WaitForSeconds(1.1f);
            Assert.IsFalse(game.CanRetry, "The retry never ends");
            Assert.IsNull(StartsWith(game.Hud.HintShown, "R "));
            ape.Teleport(street);
            yield return Until(() => ape.State == ApeState.Ground, 3f, "Never landed");
            game.CallCart();
            AssertCalled(start, "after the retry time");
        }

        static string StartsWith(string text, string start) => text != null && text.StartsWith(start) ? text : null;

        void AssertCalled(Vector3 start, string when)
        {
            Assert.AreEqual(ApeState.Ground, ape.State, "R " + when + " moved the orangutan");
            Assert.Less((cart.transform.position - ape.transform.position).magnitude, 9f, "R " + when + " did not bring the cart");
            Assert.Greater((cart.transform.position - start).magnitude, 10f);
        }

        // ------------------------------------------------------------------ 4: a clear finish
        /// <summary>The hoist hangs over the street just before the landing. Whoever reads the prompt first must still be able to use it.</summary>
        [UnityTest]
        public IEnumerator DropInStaysOnOfferNearTheLanding([Values(6f, 9f, 12f)] float speed, [Values(false, true)] bool waits)
        {
            foreach (float cue in new[] { -47.6f, CueX, -46.4f }) yield return WaitForTheEndOfTheOffer(speed, cue, waits);
        }

        IEnumerator WaitForTheEndOfTheOffer(float speed, float cue, bool waits)
        {
            yield return Load();
            yield return Leap(speed, cue);
            lastHold = null;
            float end = Time.time + 60f;
            while (!OfferedAtTheFinish)
            {
                Assert.Less(Time.time, end, "Never got an offer to drop in, " + Where());
                if (!(ape.State == ApeState.Swing && ape.Hold.Name == "hoist")) Onward(1f, waits ? 0.35f : 0.12f);
                yield return null;
            }
            float offered = Time.time;
            while (Time.time < offered + 0.78f)
            {
                Assert.IsTrue(ape.CartTargeted, "The offer went after " + (Time.time - offered).ToString("0.00", CultureInfo.InvariantCulture) + " s for " + ape.Target?.Name);
                if (Time.time > offered + 0.05f) Assert.AreEqual("[Space]  Drop in", game.Hud.PromptShown);
                yield return null;
            }
            string from = Where();
            ape.PressTraverse();
            Assert.IsTrue(ape.ReachingCart, "Space did not go for the cart");
            yield return Until(() => ape.State != ApeState.Reach && ape.State != ApeState.Air, 3f, "Never came down");
            Assert.AreEqual(ApeState.Cart, ape.State, "Dropping in at the end of the offer missed the cart, from " + from + " to " + Where());
            Assert.AreEqual(1, game.StuntsDone);
        }

        // ------------------------------------------------------------------ 5: why it failed
        [UnityTest]
        public IEnumerator AFailedAttemptSaysWhy()
        {
            yield return Load();
            yield return Leap();
            yield return Until(() => ape.State == ApeState.Swing, 3f, "Missed the first hold");
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(new Vector3(-30f, 0.6f, 1.5f));
            yield return Until(() => !game.AttemptLive, 3f, "Landing on the street did not end the attempt");
            CollectionAssert.AreEqual(new[] { game.Rules.FailedOnStreetText }, Toasts());

            yield return Load();
            yield return OldToastsGone();
            yield return Leap();
            yield return Until(() => ape.State == ApeState.Swing, 3f, "Missed the first hold");
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(cart.SeatPosition + Vector3.up * 1.2f);
            ape.Body.linearVelocity = cart.Body.linearVelocity;
            yield return Until(() => ape.State == ApeState.Cart, 3f, "Never fell into the cart");
            CollectionAssert.AreEqual(new[] { string.Format(game.Rules.FailedTooFewText, 1, game.Rules.StuntMinHolds) }, Toasts());
            Assert.AreEqual(0, game.StuntsDone);
            yield return Shot("failed_one_hold");
        }

        [UnityTest]
        public IEnumerator WhatWasNeverAnAttemptStaysSilent()
        {
            // a jump on the street, and a fall from a hold nobody leapt to from the cart
            yield return Load();
            ape.Teleport(new Vector3(-30f, 0.4f, 1.5f));
            yield return Until(() => ape.State == ApeState.Ground, 3f, "Never landed");
            game.Cam.Yaw = 180f;
            ape.Teleport(new Vector3(-30f, 1.8f, 1.5f));
            yield return Until(() => ape.State == ApeState.Ground, 3f, "Never landed");
            ape.HangFrom(game.Level.Grips.First(g => g.Name == "awning_books_1"));
            yield return new WaitForSeconds(0.2f);
            ape.Teleport(new Vector3(-20f, 1.8f, 1.5f));
            yield return Until(() => ape.State == ApeState.Ground, 3f, "Never landed");
            Assert.IsFalse(game.CanRetry);
            CollectionAssert.IsEmpty(Toasts());

            // hopping out of a cart that hardly moves, and out of a fast one with no hold in reach
            yield return Load();
            yield return GetIn();
            ape.PressTraverse();
            Assert.AreNotEqual(ApeState.Cart, ape.State);
            Assert.IsFalse(game.AttemptLive);
            ape.Teleport(new Vector3(-20f, 0.6f, 1.5f));
            yield return Until(() => ape.State == ApeState.Ground, 6f, "Never came down");
            Assert.IsFalse(game.CanRetry);
            CollectionAssert.IsEmpty(Toasts());

            yield return Load();
            yield return GetIn();
            cart.Place(new Vector3(95f, 0.3f, 20f), Quaternion.identity);
            game.Cam.Yaw = 90f;
            yield return Until(() => { cart.Drive(1f, 0f, false); return cart.Speed > 5f; }, 5f, "The cart does not drive");
            Assert.IsNull(ape.Target, "This spot has a hold in reach after all");
            ape.PressTraverse();
            yield return Until(() => ape.State != ApeState.Cart && ape.State != ApeState.Air, 6f, "Never came down");
            Assert.IsFalse(game.CanRetry);
            CollectionAssert.IsEmpty(Toasts());
        }

        // ------------------------------------------------------------------ 6: what E does
        [UnityTest]
        public IEnumerator TheEPromptSaysWhatEDoes()
        {
            yield return Load();
            var prop = game.Level.Props.First(p => !p.IsBlower && p.Body.mass < 5f);
            var beside = cart.transform.TransformPoint(new Vector3(-1.7f, 0.1f, 0f));
            ape.Teleport(beside);
            yield return Until(() => ape.State == ApeState.Ground, 3f, "Never landed");
            yield return new WaitForSeconds(0.3f);

            // a prop at its feet and the cart a step away: the cart comes first, on screen and under the key
            prop.Body.position = prop.transform.position = ape.transform.position + new Vector3(0f, 0.3f, 0.9f);
            prop.Body.linearVelocity = Vector3.zero;
            yield return Until(() => ape.NearProp == prop && ape.NearCart, 2f, "Not both in reach");
            Assert.Less((prop.Centre - ape.Centre).magnitude, (cart.SeatPosition - ape.Centre).magnitude, "The prop should be the closer one");
            yield return null;
            Assert.AreEqual("[E]  Drive", game.Hud.PromptShown);
            ape.PressInteract();
            Assert.IsNull(ape.Carried, "E picked up a prop under a prompt that says Drive");
            Assert.AreEqual(ApeState.Cart, ape.State);

            // only the prop
            ape.Teleport(new Vector3(-20f, 0.4f, 1.5f));
            yield return Until(() => ape.State == ApeState.Ground, 3f, "Never landed");
            prop.Body.position = prop.transform.position = ape.transform.position + new Vector3(0f, 0.3f, 0.9f);
            prop.Body.linearVelocity = Vector3.zero;
            yield return Until(() => ape.NearProp == prop && !ape.NearCart, 2f, "The prop is not in reach");
            yield return null;
            Assert.AreEqual("[E]  Pick up", game.Hud.PromptShown);
            ape.PressInteract();
            Assert.AreSame(prop, ape.Carried);
        }
    }
}
