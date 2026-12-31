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

        /// <summary>
        /// Counted in seconds and not as a share of the stunt: a faster swing makes the stunt shorter, and the share would rise
        /// although the player sees the target for longer. The limit is what it was before the swing got its momentum: 0.95 to 1.05 s
        /// in five rounds, and 0.75 to 0.83 s since.
        /// </summary>
        const float LongestUnclear = 1f;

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
            float canPress = 0f, unclear = 0f;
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
                    if (ape.StateTime >= FirstPress) canPress += Time.deltaTime;
                    if (ape.StateTime >= FirstPress && probe.Sight != Sight.Clear && probe.Sight != Sight.None)
                    {
                        unclear += Time.deltaTime;
                        bad.Add(hold.Name + " +" + ape.StateTime.ToString("0.00") + "s: " + probe.Line());
                    }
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
            log.Add("NOT CLEARLY VISIBLE WHILE SPACE WORKS: " + unclear.ToString("0.00") + " of " + canPress.ToString("0.00") + " s, " + bad.Count + " frames");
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
            Assert.Less(unclear, LongestUnclear, string.Join("\n", bad.Take(20)));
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

        /// <summary>What the player sees of the orangutan on the way over some holds.</summary>
        class View
        {
            public int Frames, Half;                    // Half: frames in which at least half of the body is hidden
            public float Cover, Front, LongestHalf, WorstJolt;
            float halfFor;

            public void Add(CameraProbe p)
            {
                Frames++;
                Cover += p.BodyCover;
                Front += p.Foreground;
                WorstJolt = Mathf.Max(WorstJolt, p.Jolt);
                if (p.BodyCover >= 0.5f) { Half++; halfFor += Time.deltaTime; } else halfFor = 0f;
                LongestHalf = Mathf.Max(LongestHalf, halfFor);
            }

            public override string ToString() => Frames + " frames, hidden on average " + (Cover / Frames).ToString("P0") + ", at least half hidden in " + Half + " frames and " + LongestHalf.ToString("0.00")
                + " s in one go, foreground " + (Front / Frames).ToString("P0") + ", largest jolt " + WorstJolt.ToString("0.00") + " m";
        }

        /// <summary>Swings on from one hold to another with W held down, and watches while it is at or flying to one of the holds in between.</summary>
        IEnumerator Route(string from, string to, string watched, float wait, View view)
        {
            var ape = game.Ape;
            ape.ExternalMove = Vector3.zero;
            ape.HangFrom(game.Level.Grips.First(g => g.Name == from));
            game.Cam.Yaw = 90f;
            game.Cam.Pitch = 9f;
            game.Cam.Snap();
            yield return new WaitForSeconds(0.5f);
            probe.EachFrame = p => { if (ape.Hold != null && ape.Hold.Name.StartsWith(watched)) view.Add(p); };
            yield return Until(() =>
            {
                ape.ExternalMove = Ahead;
                bool swinging = ape.State == ApeState.Swing && ape.StateTime > wait && (Vector3.Dot(ape.Velocity, Ahead) > 1.5f || ape.StateTime > wait + 1.5f);
                if ((swinging || ape.State == ApeState.Air && ape.StateTime > 0.2f) && ape.Target != null) ape.PressTraverse();
                return ape.State == ApeState.Swing && ape.Hold.Name == to;
            }, 14f);
            probe.EachFrame = null;
            Assert.AreEqual(to, ape.Hold?.Name, "Never got from " + from + " to " + to);
        }

        /// <summary>Places where scenery stands between lens and orangutan: beams across the view, a railing along it.</summary>
        [UnityTest]
        public IEnumerator SceneryLeavesTheOrangutanInView([Values("pergola", "balcony", "balcony from the tree")] string place)
        {
            yield return Load();
            var all = new View();
            var log = new List<string>();
            foreach (float wait in new[] { 0.12f, 0.35f, 0.6f, 0.9f, 1.4f })
            {
                var view = new View();
                if (place == "pergola") yield return Route("alley_west", "roof_bakery_0", "pergola", wait, view);
                else yield return Route(place == "balcony" ? "balcony_cafe_0" : "tree_4", "beam_books", "balcony_cafe", wait, view);
                log.Add("let go after " + wait.ToString("0.00") + " s: " + view);
                all.Frames += view.Frames; all.Half += view.Half; all.Cover += view.Cover; all.Front += view.Front;
                all.LongestHalf = Mathf.Max(all.LongestHalf, view.LongestHalf); all.WorstJolt = Mathf.Max(all.WorstJolt, view.WorstJolt);
            }
            log.Add("ALL: " + all);
            probe.Save("cover_" + place + ".txt", log);
            // the beam it hangs from crosses the body on every swing, but only for an instant; so do the thin bars of the railing
            float limit = place == "pergola" ? 0.16f : place == "balcony" ? 0.2f : 0.5f;
            Assert.Less(all.LongestHalf, limit, "Scenery hid at least half of the orangutan for too long at the " + place + "\n" + string.Join("\n", log));
            Assert.Less(all.WorstJolt, 0.5f, "The camera jumped at the " + place + "\n" + string.Join("\n", log));
        }

        /// <summary>Drops from the hoist into the cart at many moments. The camera has to come down past the beam without a jump.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator DropFromTheHoistIsSmooth([Values(6f, 9f, 12f)] float speed) =>
            DropFromTheHoist("drops_" + speed + ".txt", speed, 60, 16, i => i / 2 * 0.15f, i => 60f + i % 4 * 20f, i => i % 2 == 0 ? 3.1f : 3.6f);

        /// <summary>
        /// The same around the moment at which the beam comes in between while the orangutan already falls: half a second after the
        /// offer, frame by frame, with the cart arriving a little later each time. At 30 pictures a second
        /// also in the finest steps where the lower bar of the hoist once held the camera up for a fifth of a second.
        /// </summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator DropPastTheHoistBeamIsSmooth([Values(60, 30)] int fps) =>
            DropFromTheHoist("drops_beam_" + fps + ".txt", 6f, fps, fps == 30 ? 176 : 88, i => i < 88 ? 0.4f + i % 8 / 60f : i % 2 == 0 ? 0.48f : 0.5167f,
                i => 120f, i => i < 88 ? 3.5f + i / 8 * 0.02f : 3.6f + (i - 88) * 0.0015f);

        IEnumerator DropFromTheHoist(string file, float speed, int fps, int count, System.Func<int, float> after, System.Func<int, float> yaw, System.Func<int, float> start)
        {
            yield return Load();
            Time.captureFramerate = fps;
            float limit = 0.5f * 60f / fps;     // for one picture, so it is the same speed at every rate
            var ape = game.Ape;
            var cart = game.Cart;
            var loop = game.Level.Loop;
            var hoist = game.Level.Grips.First(g => g.Name == "hoist");
            float below = loop.Closest(new Vector3(hoist.Position.x, 0f, hoist.Position.z), out _);
            var log = new List<string>();
            float worst = 0f;
            int drops = 0, jumps = 0;
            for (int i = 0; i < count; i++)
            {
                float delay = after(i);
                ape.ExternalMove = Vector3.zero;
                ape.Teleport(game.Level.Roofs);      // out of the cart first
                yield return new WaitForSeconds(0.2f);
                ape.HangFrom(game.Level.Grips.First(g => g.Name == "roof_boathouse"));
                game.Cam.Yaw = yaw(i);
                game.Cam.Pitch = 9f;
                game.Cam.Snap();
                cart.SetOccupied(true, false);
                cart.ResetNear(loop.At(below - speed * start(i)));
                yield return null;
                cart.Body.linearVelocity = cart.transform.forward * speed;
                cart.SetOccupied(false, true);
                float offered = -1f, inCart = 0f, most = 0f, end = Time.time + 9f;
                bool dropped = false;
                string at = null;
                probe.EachFrame = p =>
                {
                    if (!dropped || p.Jolt <= most) return;
                    most = p.Jolt;
                    at = ape.State + " +" + ape.StateTime.ToString("0.00") + "s camera " + game.Cam.transform.position;
                };
                while (Time.time < end && inCart < 0.5f)
                {
                    ape.ExternalMove = Ahead;
                    if (ape.State == ApeState.Swing && ape.Hold.Name == "roof_boathouse" && ape.StateTime > 0.35f && Vector3.Dot(ape.Velocity, Ahead) > 1.5f && ape.Target != null) ape.PressTraverse();
                    if (!dropped && ape.State == ApeState.Swing && ape.Hold.Name == "hoist" && ape.CartTargeted)
                    {
                        if (offered < 0f) offered = Time.time;
                        if (Time.time >= offered + delay) { ape.PressTraverse(); dropped = ape.ReachingCart; }
                    }
                    if (dropped && ape.State == ApeState.Cart) inCart += Time.deltaTime;
                    yield return null;
                }
                probe.EachFrame = null;
                if (dropped) { drops++; if (most > limit) jumps++; }
                worst = Mathf.Max(worst, most);
                log.Add("drop " + delay.ToString("0.00") + " s after the offer: " + (dropped ? "largest jolt " + most.ToString("0.00") + " m at " + at : "no drop, offered " + (offered >= 0f)));
            }
            log.Add("ALL: " + drops + " drops, over " + limit.ToString("0.0") + " m in " + jumps + ", worst " + worst.ToString("0.00") + " m");
            probe.Save(file, log);
            Assert.GreaterOrEqual(drops, count * 5 / 8, "Too few drops to judge\n" + string.Join("\n", log));
            Assert.Less(worst, limit, "The camera jumped past the beam\n" + string.Join("\n", log));
        }

        /// <summary>Leaps out of the driving cart to the awnings, at many moments. The camera ends up below them and may not lose the orangutan on the way.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator LeapFromTheCartStaysInView([Values(60, 30)] int fps)
        {
            yield return Load();
            Time.captureFramerate = fps;
            var ape = game.Ape;
            var cart = game.Cart;
            var log = new List<string>();
            float longest = 0f, worst = 0f;
            int leaps = 0, rough = 0, caught = 0;
            foreach (float speed in new[] { 8f, 9f, 10f, 12f })
                foreach (string awning in new[] { "StreetAwning15_01", "CafeAwning_02" })      // of the bookshop and the bakery
                foreach (float before in new[] { 4f, 3.25f, 2.5f, 1.75f, 1f })
                {
                    // the cloth itself is climbed: two metres in from its near corner, on the front edge
                    var cloth = GameObject.Find(awning).GetComponentInChildren<Collider>().bounds;
                    var hold = new Vector3(cloth.min.x + 2f, cloth.min.y, cloth.min.z);
                    float x = hold.x - before;
                    var loop = game.Level.Loop;
                    ape.ExternalMove = Vector3.zero;
                    ape.Teleport(game.Level.Roofs);
                    yield return new WaitForSeconds(0.2f);
                    cart.SetOccupied(true, false);
                    cart.ResetNear(loop.At(loop.Closest(new Vector3(x - speed * 2f, 0f, hold.z - 3f), out _)));
                    ape.Teleport(cart.SeatPosition + Vector3.up * 1.2f);
                    yield return Until(() => ape.State == ApeState.Cart, 3f);
                    game.Cam.Yaw = cart.transform.eulerAngles.y;
                    game.Cam.Pitch = 13f;
                    game.Cam.Snap();
                    yield return Until(() => { cart.Drive(1f, 0f, false); cart.Body.linearVelocity = cart.transform.forward * speed; return cart.transform.position.x > x; }, 6f);
                    float hiddenFor = 0f, most = 0f, jolt = 0f;
                    string by = "", joltAt = "";
                    if (ape.State != ApeState.Cart) { log.Add("speed " + speed + " from x " + x + ": not in the cart at " + cart.transform.position + " " + ape.State); continue; }
                    string to = ape.Target != null ? ape.Target.Name : awning;
                    ape.PressTraverse();
                    probe.EachFrame = p =>
                    {
                        hiddenFor = p.BodyCover > 0.9f ? hiddenFor + Time.deltaTime : 0f;
                        if (hiddenFor > most)
                        {
                            most = hiddenFor;
                            by = Physics.Linecast(game.Cam.transform.position, ape.Centre, out var hit, Layers.World, QueryTriggerInteraction.Ignore) ? hit.collider.name + " " + game.Cam.transform.position + " " + ape.Centre + " " + ape.State + " +" + ape.StateTime.ToString("0.00") + "s" : "";
                        }
                        if (p.Jolt > jolt)
                        {
                            jolt = p.Jolt;
                            joltAt = ape.State + " +" + ape.StateTime.ToString("0.00") + "s" + (game.Cam.Leading ? ", looking at " + (ape.Target != null ? ape.Target.Name : ape.Upcoming != null ? ape.Upcoming.Name : "the cart") : "") + ", yaw " + game.Cam.Yaw.ToString("0");
                        }
                    };
                    yield return Until(() =>
                    {
                        ape.ExternalMove = Vector3.ProjectOnPlane(hold - ape.Centre, Vector3.up).normalized;
                        if (ape.State == ApeState.Air && ape.Offer == TraverseOffer.Climb) ape.PressTraverse();
                        return ape.State != ApeState.Air && ape.State != ApeState.Reach && ape.StateTime > 0.5f;
                    }, 3f);
                    probe.EachFrame = null;
                    leaps++;
                    if (ape.State == ApeState.Climb || ape.State == ApeState.Swing) caught++;
                    to += " > " + ape.State + " " + ape.Centre.ToString("F1");
                    if (most > 0.15f || jolt > 0.5f * 60f / fps) rough++;
                    longest = Mathf.Max(longest, most);
                    worst = Mathf.Max(worst, jolt);
                    log.Add("speed " + speed + " from x " + x + " to " + to + ": out of sight for " + most.ToString("0.00") + " s " + by + ", largest jolt " + jolt.ToString("0.00") + " m " + joltAt);
                }
            log.Add("ALL: " + leaps + " leaps, " + caught + " caught hold, " + rough + " rough, out of sight for at most " + longest.ToString("0.00") + " s, largest jolt " + worst.ToString("0.00") + " m");
            probe.Save("leaps_" + fps + ".txt", log);
            Assert.GreaterOrEqual(leaps, 20, "Too few leaps to judge\n" + string.Join("\n", log));
            Assert.LessOrEqual(longest, 0.2f, "The orangutan went out of sight\n" + string.Join("\n", log));
            // most of these end below the cloth, and a camera that was above it has to come down through it once. Where the cart is
            // when it lets go differs a little every run
            Assert.LessOrEqual(rough, 8, "The camera jumped or lost the orangutan at the awnings\n" + string.Join("\n", log));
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
