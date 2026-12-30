using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Checks the swing camera and photographs the stunt. Set OSB_SHOTS to a folder to get the pictures and the
    /// measurements: camera_run.txt (every moment of the stunt) and camera_survey.txt (every hold in the level).
    /// </summary>
    public class SandboxCameraTests
    {
        const float FirstPress = 0.10f;     // earliest moment after a grab at which Space lets go
        SandboxGame game;
        CameraProbe probe;

        IEnumerator Load()
        {
            Time.captureFramerate = 60;     // same run every time, however long a picture takes
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            game.Ape.ExternalInput = true;
            probe = new GameObject("Probe").AddComponent<CameraProbe>();
            probe.Game = game;
            probe.Folder = System.Environment.GetEnvironmentVariable("OSB_SHOTS");
            yield return new WaitForSeconds(0.5f);
        }

        [TearDown]
        public void Restore() => Time.captureFramerate = 0;

        static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (!done() && Time.time < end) yield return null;
        }

        Vector3 Ahead => Vector3.ProjectOnPlane(game.Cam.Forward, Vector3.up).normalized;

        /// <summary>For the log: what stops the holds within reach when there is no target.</summary>
        void Why(List<string> log)
        {
            var from = game.Ape.Hold.Position + Vector3.down * 0.45f;
            foreach (var g in game.Level.Grips.Where(g => g != game.Ape.Hold && (g.Position - from).magnitude < 11.5f))
            {
                string By(Vector3 a) { var d = g.Position - a; return Physics.SphereCast(a, 0.16f, d.normalized, out var h, d.magnitude - 0.6f, Layers.World) ? h.collider.name + " at " + h.point : "free"; }
                log.Add("      " + g.Name + " " + (g.Position - from).magnitude.ToString("0.0") + " m: " + By(from) + " / over the hold: " + By(game.Ape.Hold.Position + Vector3.up * 0.6f));
            }
        }

        [UnityTest]
        public IEnumerator StuntCameraShowsEveryTarget()
        {
            yield return Load();
            var ape = game.Ape;
            var log = new List<string>();
            var bad = new List<string>();
            game.Cam.Yaw = 90f;
            ape.Teleport(game.Cart.SeatPosition + Vector3.up * 1.2f);
            yield return Until(() => ape.State == ApeState.Cart, 3f);
            yield return Until(() => { game.Cart.Drive(1f, 0f, false); return game.Cart.transform.position.x > -47f && ape.Target != null; }, 8f);

            int shot = 0, grabs = 0;
            int decisions = 0;
            bool cartSeen = false;
            bool leapt = false, early = false, half = false;
            float t0 = Time.time, reachFrom = 0f;
            Grip hold = null;
            var was = ape.State;
            void Note(string what, bool picture, string file)
            {
                log.Add((Time.time - t0).ToString("0.00") + "  " + what + "  |  " + probe.Line() + "  |  fov " + game.Cam.Cam.fieldOfView.ToString("0.0")
                        + "  camera distance " + (game.Cam.transform.position - ape.Centre).magnitude.ToString("0.0") + "  speed " + ape.Velocity.magnitude.ToString("0.0"));
                if (picture) probe.Shot((++shot).ToString("00") + "_" + file);
            }
            probe.EachFrame = _ =>
            {
                if (!leapt) { if (ape.State == ApeState.Cart) { Note("takeoff, Space pressed", true, "takeoff"); if (probe.Sight != Sight.Clear) bad.Add("takeoff: " + probe.Line()); } leapt = true; }
                if (ape.State == ApeState.Swing)
                {
                    if (ape.Hold != hold) { hold = ape.Hold; grabs++; early = false; cartSeen = false; Note("grab " + hold.Name, false, null); }
                    if (!early && ape.StateTime >= FirstPress)
                    {
                        early = true;
                        Note("  can press at " + hold.Name, true, "grab_" + hold.Name);
                    }
                    if (ape.CartTargeted && !cartSeen) { cartSeen = true; Note("  cart becomes the target", true, "cart_target"); }
                    if (ape.StateTime >= FirstPress) decisions++;
                    if (ape.StateTime >= FirstPress && probe.Sight != Sight.Clear && probe.Sight != Sight.None)
                        bad.Add(hold.Name + " +" + ape.StateTime.ToString("0.00") + "s: " + probe.Line());
                }
                if (ape.State == ApeState.Reach && was != ApeState.Reach) { half = false; reachFrom = Time.time; }
                if (ape.State == ApeState.Reach && !half && Time.time - reachFrom > 0.3f)
                {
                    half = true;
                    Note("  in flight to " + (ape.ReachingCart ? "cart" : ape.Hold.Name), ape.Centre.y > 9f || ape.ReachingCart, ape.ReachingCart ? "drop" : "roof_to_" + (ape.Hold?.Name ?? ""));
                }
                if (was == ApeState.Reach && ape.State == ApeState.Air) log.Add("      MISSED the grab");
                was = ape.State;
            };
            yield return null;
            probe.ResetTurn();
            ape.PressTraverse();
            float end = Time.time + 50f;
            while (ape.State != ApeState.Cart && Time.time < end)
            {
                ape.ExternalMove = Ahead;       // the player only holds W and taps Space
                if (ape.State == ApeState.Swing)
                {
                    // the hoist is where the cart comes by: wait for it, as a player would
                    bool wait = ape.Hold.Name == "hoist" && !ape.CartTargeted && ape.StateTime < 8f;
                    if (!wait && ape.StateTime > 0.35f && (Vector3.Dot(ape.Velocity, Ahead) > 1.5f || ape.StateTime > 1.5f)) { Note("  release " + ape.Hold.Name, false, null); if (ape.Target == null && !ape.CartTargeted) Why(log); ape.PressTraverse(); }
                }
                else if (ape.State == ApeState.Air && ape.StateTime > 0.2f && (ape.CartTargeted || ape.Target != null)) ape.PressTraverse();
                yield return null;
            }
            probe.EachFrame = null;
            bool landing = false;
            probe.EachFrame = _ => { if (landing) return; landing = true; Note("landed", true, "landing"); };
            yield return null;
            yield return new WaitForSeconds(0.6f);
            landing = false;
            yield return null;
            yield return null;

            var groups = bad.GroupBy(b => b.Split(' ')[0]).Select(g => g.Key + "  " + g.Count() + " frames, first " + g.First() + ", last " + g.Last());
            log.Add("");
            log.Add("NOT CLEARLY VISIBLE WHILE SPACE WORKS: " + bad.Count + " of " + decisions + " frames");
            log.AddRange(groups);
            log.Add("camera closer than 1.5 m in " + probe.Close + " frames " + probe.FirstClose);
            log.Add("body hidden " + probe.BodyLost + " frames, at most " + probe.LongestLost.ToString("0.00") + "s in one go " + probe.FirstLost + "  clips " + probe.Clips + " " + probe.FirstClip + "  closest camera " + probe.Closest.ToString("0.00") + "  fastest turn " + probe.WorstTurn.ToString("0") + " deg/s  wrong highlights " + probe.WrongHighlights);
            log.Add("largest camera jolt " + probe.WorstJolt.ToString("0.00") + " m at " + probe.WorstJoltAt + " " + probe.WorstJoltWhere + ", over 0.3 m in " + probe.Jolts + " frames");
            probe.Save("camera_run.txt", log);
            Debug.Log("[CameraRun]\n" + string.Join("\n", log));

            Assert.AreEqual(ApeState.Cart, ape.State, "Holding W and tapping Space did not lead back to the cart");
            Assert.AreEqual(1, game.StuntsDone, "The stunt was not recognised");
            Assert.GreaterOrEqual(grabs, 4);
            Assert.AreEqual(0, probe.Clips, "The camera went into scenery: " + probe.FirstClip);
            Assert.AreEqual(0, probe.WrongHighlights, "The highlight did not match what Space would do");
            // the body may swing across the ring for a moment, but the player never has to search for the target
            Assert.IsFalse(bad.Any(b => b.Contains("OffScreen")), string.Join("\n", bad.Where(b => b.Contains("OffScreen"))));
            Assert.Less(bad.Count, decisions / 10, string.Join("\n", bad.Take(20)));
            Assert.Less(probe.LongestLost, 0.3f, "Scenery hid the orangutan: " + probe.FirstLost);
        }

        /// <summary>Hangs from every hold, facing four ways, without touching the mouse, and reports what the player can see.</summary>
        [UnityTest]
        public IEnumerator SurveyOfEveryHold()
        {
            yield return Load();
            var ape = game.Ape;
            var lines = new List<string>();
            var inWall = new List<string>();
            var close = new List<string>();
            int cases = 0, off = 0, hidden = 0, body = 0, none = 0, pictures = 0;
            foreach (var g in game.Level.Grips)
                foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
                {
                    ape.ExternalMove = Vector3.zero;
                    ape.HangFrom(g);
                    game.Cam.Yaw = yaw;
                    game.Cam.Pitch = 9f;
                    game.Cam.Snap();
                    yield return new WaitForSeconds(1.0f);
                    if (ape.State != ApeState.Swing) { lines.Add(g.Name + " yaw " + yaw + ": fell off"); continue; }
                    cases++;
                    if (yaw == 0f && ChaseCamera.Enclosed(ape.Centre)) inWall.Add(g.Name);
                    if (game.Cam.BodyHidden) close.Add(g.Name + "/" + yaw);
                    switch (probe.Sight)
                    {
                        case Sight.None: none++; continue;
                        case Sight.Clear: continue;
                        case Sight.OffScreen: off++; break;
                        case Sight.Hidden: hidden++; break;
                        case Sight.BehindBody: body++; break;
                    }
                    lines.Add(g.Name + " starting yaw " + yaw + ": " + probe.Line() + ", camera distance " + (game.Cam.transform.position - ape.Centre).magnitude.ToString("0.0"));
                    if (pictures++ < 12) probe.Shot("survey_" + g.Name + "_" + yaw);
                }
            lines.Insert(0, "cases " + cases + ", no target " + none + ", off screen " + off + ", hidden " + hidden + ", behind the orangutan " + body + ", body hidden " + probe.BodyLost + " frames " + probe.FirstLost + ", clips " + probe.Clips + " " + probe.FirstClip + ", closest camera " + probe.Closest.ToString("0.00") + ", body hangs inside a wall at: " + string.Join(" ", inWall) + ", too close to draw the orangutan (hold/starting yaw) " + close.Count + ": " + string.Join(" ", close));
            probe.Save("camera_survey.txt", lines);
            Debug.Log("[CameraSurvey]\n" + string.Join("\n", lines));
            Assert.AreEqual(0, probe.Clips, "The camera went into scenery: " + probe.FirstClip);
            Assert.AreEqual(0, probe.WrongHighlights);
            Assert.Less(off + hidden + body, cases / 20, string.Join("\n", lines));
        }

        [UnityTest]
        public IEnumerator MouseLookWinsAndCameraEasesBack()
        {
            yield return Load();
            var ape = game.Ape;
            ape.HangFrom(game.Level.Grips.First(g => g.Name == "pergola_0"));
            game.Cam.Yaw = 90f;
            game.Cam.Snap();
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(game.Cam.Leading, "The camera does not lead towards the next hold");

            // turn away by hand: every degree has to arrive and nothing may pull against it
            float yaw = game.Cam.Yaw;
            game.Cam.ExternalLook = new Vector2(1.5f, 0f);
            for (int i = 0; i < 40; i++)
            {
                yield return null;
                Assert.IsFalse(i > 0 && game.Cam.Leading, "The camera fights the mouse");
            }
            game.Cam.ExternalLook = Vector2.zero;
            float moved = game.Cam.Yaw - yaw;
            Assert.AreEqual(60f, moved, 3f, "Mouse look was changed by the camera");
            float held = game.Cam.Yaw;
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(held, game.Cam.Yaw, 1.6f, "The camera eased back too early");
            probe.ResetTurn();
            yield return new WaitForSeconds(0.25f);
            Assert.Less(probe.WorstTurn, 45f, "The camera snaps back instead of easing");
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(game.Cam.Leading || ape.Target == null && !ape.CartTargeted);
            Assert.That(probe.Sight, Is.EqualTo(Sight.Clear).Or.EqualTo(Sight.None));
        }

        /// <summary>Looks in every direction from places right beside walls and under roofs.</summary>
        [UnityTest]
        public IEnumerator CameraNeverEntersScenery()
        {
            yield return Load();
            var ape = game.Ape;
            foreach (var g in game.Level.Grips)
            {
                ape.HangFrom(g);
                for (int i = 0; i < 48; i++)
                {
                    game.Cam.ExternalLook = new Vector2(15f, i == 0 ? -80f : i % 24 == 0 ? 35f : 0f);
                    yield return null;
                }
                game.Cam.ExternalLook = Vector2.zero;
            }
            Debug.Log("[CameraWalls] clips " + probe.Clips + " closest " + probe.Closest.ToString("0.00") + " " + probe.FirstClip);
            Assert.AreEqual(0, probe.Clips, "The camera went into scenery: " + probe.FirstClip);
        }
    }
}
