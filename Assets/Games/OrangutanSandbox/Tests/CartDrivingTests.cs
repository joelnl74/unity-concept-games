using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// How the golf cart drives: the run-up to the cafe, a full lap, kerbs, walls, getting back on its wheels, and what
    /// it does alone during the stunt. Every run logs a "[Cart]" line. The stunt landings are in SignatureStuntTests.
    /// </summary>
    public class CartDrivingTests
    {
        const float AwningX = -45.5f;       // west edge of the cafe awning
        const float Fast = 13.5f;

        SandboxGame game;
        GolfCart cart;
        float dt => Time.fixedDeltaTime;
        static string N(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
        float Up => cart.transform.up.y;
        float SlipAngle
        {
            get
            {
                var v = cart.Body.linearVelocity;
                return Mathf.Abs(Mathf.Atan2(Vector3.Dot(v, cart.transform.right), Mathf.Abs(cart.Speed)) * Mathf.Rad2Deg);
            }
        }

        IEnumerator Load()
        {
            Time.captureFramerate = 50;     // one frame per physics step, as fast as the computer can go
            Random.InitState(1);
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            cart = game.Cart;
            game.Ape.ExternalInput = true;
            game.Ape.Teleport(cart.SeatPosition + Vector3.up * 1.2f);
            float end = Time.time + 3f;
            while (game.Ape.State != ApeState.Cart && Time.time < end) yield return null;
            Assert.AreEqual(ApeState.Cart, game.Ape.State, "Could not get into the cart");
            for (int i = 0; i < 50; i++) yield return new WaitForFixedUpdate();
        }

        [TearDown]
        public void RestoreClock() => Time.captureFramerate = 0;

        float Aim(bool keys)
        {
            var loop = game.Level.Loop;
            float s = loop.Closest(cart.transform.position, out _);
            var to = cart.transform.InverseTransformPoint(loop.At(s + 4f + cart.Speed * 0.45f));
            float a = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            return keys ? (Mathf.Abs(a) < 4f ? 0f : Mathf.Sign(a)) : Mathf.Clamp(a / 20f, -1f, 1f);
        }

        [UnityTest]
        public IEnumerator FullSpeedBeforeTheCafeAwning()
        {
            yield return Load();
            float startX = cart.transform.position.x, atAwning = 0f, t = 0f, lift = 1f, top = 0f;
            while (cart.transform.position.x < 15f && t < 20f)
            {
                cart.Drive(1f, Aim(false), false);
                yield return new WaitForFixedUpdate();
                t += dt;
                top = Mathf.Max(top, cart.Speed);
                lift = Mathf.Min(lift, Up);
                if (atAwning == 0f && cart.transform.position.x + 1.2f >= AwningX) { atAwning = cart.Speed; Debug.Log("[Cart] launch reached the awning after " + N(t) + " s"); }
            }
            Debug.Log("[Cart] launch from x " + N(startX) + ": " + N(atAwning) + " m/s at the awning, top " + N(top) + " m/s, least upright " + N(lift));
            Assert.GreaterOrEqual(atAwning, top * 0.95f, "Not at full speed at the awning");
            Assert.Greater(lift, 0.97f, "The cart rears up when it sets off");
        }

        [UnityTest]
        public IEnumerator FullLap([Values(false, true)] bool keys)
        {
            yield return Load();
            var loop = game.Level.Loop;
            float at = loop.Closest(cart.transform.position, out _), done = 0f, t = 0f, slow = 99f, slip = 0f, slide = 0f, worst = 0f;
            var laps = new List<float>();
            int flips = 0, kerbs = 0;
            bool over = false, onKerb = false;
            float lapStart = 0f;
            while (laps.Count < 2 && t < 120f)
            {
                cart.Drive(1f, Aim(keys), false);
                yield return new WaitForFixedUpdate();
                t += dt;
                float s = loop.Closest(cart.transform.position, out float off);
                done += loop.Gap(at, s);
                at = s;
                worst = Mathf.Max(worst, off);
                bool k = off > 3.4f;
                if (k && !onKerb) kerbs++;
                onKerb = k;
                if (t > 4f) { slow = Mathf.Min(slow, cart.Speed); slip = Mathf.Max(slip, SlipAngle); if (SlipAngle > 4f) slide += dt; }
                bool o = Up < 0.3f;
                if (o && !over) flips++;
                over = o;
                if (done >= loop.Length * (laps.Count + 1)) { laps.Add(t - lapStart); lapStart = t; }
            }
            Debug.Log("[Cart] lap, " + (keys ? "keyboard" : "smooth") + " steering at full throttle: " + (laps.Count > 0 ? N(laps[0]) : "-") + " s from standing, " + (laps.Count > 1 ? N(laps[1]) : "-")
                + " s flying; slowest " + N(slow) + " m/s, biggest slide " + N(slip) + " deg, " + N(slide) + " s sliding, widest " + N(worst) + " m, kerb touches " + kerbs + ", flips " + flips);
            Assert.AreEqual(2, laps.Count, "Did not get round");
            Assert.AreEqual(0, flips);
            Assert.That(slip, Is.InRange(4f, 20f), "The slide should be there, and small");
            Assert.Less(worst, 4.6f, "The cart left the road");
        }

        class Hit { public float Tilt = 1f, Peak, Settled = -1f, Rebound, End; public bool Flipped; }

        IEnumerator Launch(Hit h, Vector3 p, Vector3 dir, float seconds, bool gas)
        {
            cart.Place(p, Quaternion.LookRotation(dir));
            for (int i = 0; i < 25; i++) { cart.Drive(0f, 0f, true); yield return new WaitForFixedUpdate(); }
            cart.Body.linearVelocity = dir * Fast;
            float rest = cart.transform.position.y, calm = 0f;
            for (float t = 0f; t < seconds; t += dt)
            {
                cart.Drive(gas && t < 1f ? 1f : 0f, 0f, t > 1.5f);
                yield return new WaitForFixedUpdate();
                h.Tilt = Mathf.Min(h.Tilt, Up);
                h.Peak = Mathf.Max(h.Peak, cart.transform.position.y - rest);
                h.Rebound = Mathf.Max(h.Rebound, -Vector3.Dot(cart.Body.linearVelocity, dir));
                if (Up < 0.3f) h.Flipped = true;
                bool ok = cart.WheelsDown >= 3 && Up > 0.95f;
                calm = ok ? calm + dt : 0f;
                if (!ok) h.Settled = -1f;
                else if (h.Settled < 0f && calm > 0.2f) h.Settled = t - 0.2f;
            }
            h.End = Up;
        }

        string Describe(Hit h) => "peak " + N(h.Peak) + " m, most tilt " + N(Mathf.Acos(Mathf.Clamp(h.Tilt, -1f, 1f)) * Mathf.Rad2Deg) + " deg, rebound " + N(h.Rebound)
            + " m/s, steady after " + N(h.Settled) + " s" + (h.Flipped ? ", FLIPPED" : "");

        [UnityTest]
        public IEnumerator KerbAtTopSpeed()
        {
            yield return Load();
            int flips = 0;
            string bad = "";
            foreach (float angle in new[] { 12f, 25f, 45f, 90f })
                foreach (int side in new[] { 1, -1 })
                {
                    // the clear stretch of pavement east of the boathouse, reached from both directions
                    float a = angle * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Cos(a) * side, 0f, Mathf.Sin(a));
                    var from = new Vector3(67f, 0.08f, 4f) - dir * Mathf.Min(6.2f / Mathf.Sin(a), 9f);
                    var h = new Hit();
                    yield return Launch(h, from, dir, 3f, true);
                    if (h.Flipped) flips++;
                    Debug.Log("[Cart] kerb at " + angle + " deg going " + (side > 0 ? "east" : "west") + ": " + Describe(h));
                    if (h.Flipped || h.End < 0.9f) bad += angle + "/" + side + " ";
                    if (angle > 20f && h.Peak < 0.25f) bad += "no bounce at " + angle + " ";
                }
            Debug.Log("[Cart] kerb flips " + flips + " of 8");
            Assert.IsEmpty(bad);
        }

        [UnityTest]
        public IEnumerator HeadOnWall()
        {
            yield return Load();
            int flips = 0;
            string bad = "";
            var cases = new (string name, Vector3 from, Vector3 dir)[]
            {
                ("shed", new Vector3(95f, 0.08f, 14f), Vector3.right),
                ("shed, a little askew", new Vector3(95f, 0.08f, 12f), new Vector3(1f, 0f, 0.2f).normalized),
                ("shop front over the kerb", new Vector3(-19f, 0.08f, -2f), Vector3.forward),
            };
            foreach (var c in cases)
            {
                var h = new Hit();
                yield return Launch(h, c.from, c.dir, 4f, true);
                if (h.Flipped) flips++;
                Debug.Log("[Cart] wall, " + c.name + ": " + Describe(h));
                if (h.Flipped || h.End < 0.95f || h.Settled < 0f) bad += c.name + " ";
            }
            Debug.Log("[Cart] wall flips " + flips + " of " + cases.Length);
            Assert.IsEmpty(bad);
        }

        [UnityTest]
        public IEnumerator UpsideDownCartRecovers()
        {
            yield return Load();
            string bad = "";
            foreach (var r in new[] { new Vector3(0, 90, 180), new Vector3(180, 90, 0), new Vector3(0, 90, 90), new Vector3(0, 90, -90), new Vector3(0, 90, 150), new Vector3(90, 90, 0) })
            {
                cart.Place(new Vector3(20f, r.x == 90f ? 1.3f : Mathf.Abs(r.z) == 90f ? 0.7f : 1.8f, 0f), Quaternion.Euler(r));
                float t = 0f, calm = 0f, peak = 0f;
                while (t < 8f && calm < 0.3f)
                {
                    cart.Drive(0f, 0f, false);
                    yield return new WaitForFixedUpdate();
                    t += dt;
                    peak = Mathf.Max(peak, cart.transform.position.y);
                    calm = Up > 0.95f && cart.WheelsDown >= 3 ? calm + dt : 0f;
                }
                bool ok = calm >= 0.3f && t - calm < 2.5f;
                Debug.Log("[Cart] upside down " + r + ": " + (calm >= 0.3f ? "back on its wheels after " + N(t - calm) + " s" : "STUCK") + ", highest " + N(peak) + " m, moved " + N((cart.transform.position - new Vector3(20f, 0f, 0f)).magnitude) + " m");
                if (!ok) bad += r + " ";
            }
            Assert.IsEmpty(bad, "Too slow or stuck: " + bad);
        }

        /// <summary>The whole stunt from the parked cart, watching what the empty cart does.</summary>
        [UnityTest]
        public IEnumerator EmptyCartDuringTheStunt([Values(0.45f, 0.7f, 1f)] float gas)
        {
            yield return Load();
            var ape = game.Ape;
            var loop = game.Level.Loop;
            float limit = Time.time + 20f;
            while (cart.transform.position.x < -47f && Time.time < limit)
            {
                ape.ExternalMove = new Vector3(1f, 0f, 1f).normalized;     // looking up at the cafe
                cart.Drive(Mathf.Clamp((gas * Fast - cart.Speed) * 1.5f + 0.15f, 0f, 1f), Aim(false), false);
                yield return new WaitForFixedUpdate();
            }
            float leap = cart.Speed, t = 0f, min = 99f, max = 0f, brake = 0f, push = 0f, slow = 0f, left = 0f, right = 0f, apart = 0f, inStep = 0f;
            ape.PressTraverse();
            var trace = new System.Text.StringBuilder();
            float next = 0f;
            var speeds = new Queue<float>();
            while (t < 75f)
            {
                ape.ExternalMove = Vector3.right;
                if (ape.State == ApeState.Cart || ape.State == ApeState.Flop || ape.State == ApeState.Ground && ape.transform.position.y < 3f) break;
                if (ape.State == ApeState.Swing)
                {
                    // the same player as in SignatureStuntTests: along the roofs first, the cart once the landing is near
                    bool near = ape.transform.position.x > game.Level.Landing.x - 15f;
                    bool offered = near ? ape.CartTargeted || ape.Target != null : ape.Target != null && !ape.CartTargeted;
                    if (ape.StateTime > 0.35f && (ape.Velocity.x > 1.5f || ape.StateTime > 1.5f) && (offered || ape.StateTime > 6f)) ape.PressTraverse();
                }
                else if (ape.State != ApeState.Reach && ape.StateTime > 0.2f && (ape.CartTargeted || ape.Target != null)) ape.PressTraverse();
                yield return new WaitForFixedUpdate();
                t += dt;
                float v = cart.Speed;
                min = Mathf.Min(min, v);
                max = Mathf.Max(max, v);
                if (v < 1.5f) slow += dt;
                // over a fifth of a second, so that a single bump does not count
                speeds.Enqueue(v);
                if (speeds.Count > 10) { float a = (v - speeds.Dequeue()) / (10 * dt); brake = Mathf.Min(brake, a); push = Mathf.Max(push, a); }
                float z = cart.transform.position.z;
                if (cart.transform.position.x < 60f) { left = Mathf.Max(left, z); right = Mathf.Min(right, z); }
                float g = cart.transform.position.x - ape.transform.position.x;
                apart = Mathf.Max(apart, Mathf.Abs(g));
                if (Mathf.Abs(g) < 1.5f) inStep += dt;
                if (t >= next)
                {
                    next += 2f;
                    trace.Append(" | " + t.ToString("0") + "s v" + N(v) + " gap" + (ape.transform.position.x - cart.transform.position.x).ToString("0.0", CultureInfo.InvariantCulture));
                }
            }
            bool landed = ape.State == ApeState.Cart && game.StuntsDone == 1;
            Debug.Log("[Cart] stunt from " + N(leap) + " m/s: " + (landed ? "LANDED" : "no landing, " + ape.State) + " after " + N(t) + " s at x " + N(cart.transform.position.x) + ", holds " + game.LastHolds
                + "; empty cart speed " + N(min) + " to " + N(max) + " m/s, hardest braking " + N(brake) + ", hardest push " + N(push) + " m/s2, below 1.5 m/s for " + N(slow) + " s, up to " + N(apart) + " m from the orangutan, right under it " + (100f * inStep / t).ToString("0") + "% of the time, road position " + N(right) + " to " + N(left) + " m" + trace);
            Assert.IsTrue(landed, "No landing");
            Assert.Greater(min, 1f, "The cart stands and waits");
            Assert.Less(inStep / t, 0.5f, "The cart is glued to the orangutan");
            Assert.Greater(brake, -5f, "The cart slams on its brakes");
        }
    }
}
