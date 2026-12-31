using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The signature stunt at several cart speeds, jump timings and frame rates: leap from the rolling cart, swing over
    /// the roofs, drop back into the cart near MARK_landing. Only uses what a player has: the stick (ExternalMove),
    /// Space (PressTraverse), E (PressInteract) and the pedals (GolfCart.Drive). Nothing is ever placed or teleported.
    /// Every run logs one "[Stunt]" line.
    /// </summary>
    public class SignatureStuntTests
    {
        const float CueX = -47f;            // the leap is on time when the cart gets here, just before the cafe awning
        const float Slip = 0.15f;           // early and late, in seconds
        const float BadSlip = 0.6f;         // a badly timed jump: the stunt is meant to be forgiving, so this may still land
        const float LandingRadius = 15f;    // "near MARK_landing"
        static readonly int[] Rates = { 30, 60, 120 };

        class Grab { public string Name; public float Before, After; }

        /// <summary>Watches the orangutan after every physics step.</summary>
        [DefaultExecutionOrder(10000)]
        class Recorder : MonoBehaviour
        {
            public OrangutanController Ape;
            public GolfCart Cart;
            public readonly List<Grab> Grabs = new List<Grab>();
            public readonly List<string> Missed = new List<string>();
            public float ClosestMissedGrab = float.MaxValue, ClosestToSeat = float.MaxValue;
            public int RoofTouches;

            ApeState was = ApeState.Cart;
            string reaching;
            float speed, reachBest;
            bool settle;

            void FixedUpdate()
            {
                var s = Ape.State;
                if (settle) { Grabs[Grabs.Count - 1].After = Ape.Velocity.magnitude; settle = false; }
                if (s == ApeState.Swing && was != ApeState.Swing)
                {
                    // the first swing step turns the speed onto the arc, so "after" is read one step later
                    Grabs.Add(new Grab { Name = Ape.Hold.Name, Before = speed });
                    settle = true;
                    ClosestToSeat = float.MaxValue;
                }
                if (s == ApeState.Reach && Ape.Hold != null)
                {
                    if (reaching != Ape.Hold.Name) { reaching = Ape.Hold.Name; reachBest = float.MaxValue; }
                    reachBest = Mathf.Min(reachBest, (Ape.Hold.Position + Vector3.down * 0.85f - Ape.Centre).magnitude);
                }
                else
                {
                    if (reaching != null && s != ApeState.Swing && s != ApeState.Cart)
                    {
                        Missed.Add(reaching);
                        ClosestMissedGrab = Mathf.Min(ClosestMissedGrab, reachBest);
                    }
                    reaching = null;
                }
                if (s == ApeState.Ground && was != ApeState.Ground && Ape.transform.position.y > 3f) RoofTouches++;
                if (s != ApeState.Swing && s != ApeState.Cart)
                    ClosestToSeat = Mathf.Min(ClosestToSeat, (Cart.SeatPosition + Vector3.up * 0.5f - Ape.Centre).magnitude);
                speed = Ape.Velocity.magnitude;
                was = s;
            }
        }

        class Run
        {
            public float Speed, Slip, LeapSpeed, LeapX, FromMark, Seconds, CartAhead, CartSpeed;
            public int Fps;
            public bool Landed, IsHeld;     // IsHeld: one press for the whole flight, and off above the cart
            public string End;
            public Recorder Log;

            public string Line()
            {
                string N(float v) => v == float.MaxValue ? "-" : v.ToString("0.00", CultureInfo.InvariantCulture);
                string timing = Slip == 0f ? "on time" : (Slip < 0f ? "early " : "late ") + N(Mathf.Abs(Slip));
                return "[Stunt] | " + Speed + " | " + timing + " | " + Fps + " | " + N(LeapSpeed) + " @ " + N(LeapX) + " | "
                    + Log.Grabs.Count + ": " + string.Join(" > ", Log.Grabs.Select(g => g.Name + " " + N(g.Before) + "/" + N(g.After))) + " | "
                    + (Log.Missed.Count == 0 ? "-" : string.Join(", ", Log.Missed) + " by " + N(Log.ClosestMissedGrab)) + " | "
                    + N(Log.ClosestToSeat) + " | " + (Landed ? "LANDED" : "no") + " | " + End + ", " + N(FromMark) + " m from mark, roof touches " + Log.RoofTouches + ", " + N(Seconds) + " s, cart " + N(CartAhead) + " m ahead at " + N(CartSpeed) + " m/s |";
            }
        }

        SandboxGame game;

        [TearDown]
        public void RestoreClock()
        {
            Time.captureFramerate = 0;
        }

        static float Pursue(GolfCart cart, LoopPath loop)
        {
            float s = loop.Closest(cart.transform.position, out _);
            var to = cart.transform.InverseTransformPoint(loop.At(s + 4f + cart.Speed * 0.45f));
            return Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg / 20f, -1f, 1f);
        }

        IEnumerator Play(Run run)
        {
            Time.captureFramerate = run.Fps;    // every frame lasts exactly 1/fps of game time
            Random.InitState(1);
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            Assert.IsNotNull(game, "The scene did not start the game");
            var ape = game.Ape;
            var cart = game.Cart;
            var loop = game.Level.Loop;
            ape.ExternalInput = true;
            game.Cam.Yaw = 90f;
            game.Cam.Pitch = 8f;

            // walk to the cart and get in
            float limit = Time.time + 8f;
            while (ape.State != ApeState.Cart && Time.time < limit)
            {
                ape.ExternalMove = Vector3.ProjectOnPlane(cart.transform.position - ape.transform.position, Vector3.up).normalized;
                if (ape.NearCart) ape.PressInteract();
                yield return null;
            }
            ape.ExternalMove = Vector3.zero;
            Assert.AreEqual(ApeState.Cart, ape.State, "Could not get into the cart");

            // one lap for a run-up, settling to the wanted speed on the last stretch, until it is time to leap
            float lap = 0f, at = loop.Closest(cart.transform.position, out _);
            limit = Time.time + 90f;
            while (Time.time < limit)
            {
                float s = loop.Closest(cart.transform.position, out _);
                lap += loop.Gap(at, s);
                at = s;
                bool back = lap > loop.Length * 0.5f;
                if (back && cart.transform.position.z < 5f && cart.transform.position.x >= CueX + run.Slip * run.Speed) break;
                float want = lap > loop.Length - 60f ? run.Speed : 11f;
                float hold = want / 13.5f;      // the pedal has to work harder the faster it goes
                // look where the leap should go: ahead and to the cafe side, not to the trees on the bay side
                bool ready = back && cart.transform.position.z < 5f && cart.transform.position.x > CueX + (run.Slip - 0.4f) * run.Speed;
                ape.ExternalMove = ready ? new Vector3(1f, 0f, 1f).normalized : Vector3.zero;
                cart.Drive(Mathf.Clamp((want - cart.Speed) * 1.5f + hold * 0.2f, -1f, 1f), Pursue(cart, loop), false);
                yield return null;
            }
            Assert.Less(Time.time, limit, "The cart never came round to the cafe");
            run.LeapSpeed = cart.Speed;
            run.LeapX = cart.transform.position.x;
            Assert.AreEqual(run.Speed, run.LeapSpeed, 0.5f, "The cart is not at the wanted speed");

            run.Log = game.gameObject.AddComponent<Recorder>();
            run.Log.Ape = ape;
            run.Log.Cart = cart;
            KeepMovingMode before = ape.Input.Options.KeepMoving;
            ape.Input.Options.StopSaving();
            ape.Input.Options.KeepMoving = KeepMovingMode.Hold;
            ape.ExternalTraverse = run.IsHeld;
            ape.PressTraverse();     // the stick is already towards the cafe

            // the same simple player every time: hold east, let go on a forward swing, keep to the holds until the landing is near
            float leapt = Time.time;
            limit = Time.time + 75f;        // as long as the empty cart keeps rolling
            run.End = "out of time";
            var mark = game.Level.Landing;
            while (Time.time < limit)
            {
                ape.ExternalMove = Vector3.right;
                if (ape.State == ApeState.Cart) { run.End = "in the cart"; break; }
                if (ape.State == ApeState.Flop) { run.End = "flopped"; break; }
                if (ape.State == ApeState.Ground && ape.transform.position.y < 3f) { run.End = "on the street"; break; }
                if (run.IsHeld)
                {
                    if (ape.WaitsAboveCart) ape.ExternalTraverse = false;
                    else if (!ape.ExternalTraverse && ape.State == ApeState.Air && ape.CartTargeted) ape.PressTraverse();
                    else if (ape.State == ApeState.Ground && ape.StateTime > 0.2f) { ape.ExternalTraverse = true; ape.PressTraverse(); }
                }
                else if (ape.State == ApeState.Swing)
                {
                    bool near = ape.transform.position.x > mark.x - LandingRadius;
                    bool offered = near ? ape.CartTargeted || ape.Target != null : ape.Target != null && !ape.CartTargeted;
                    bool forward = ape.StateTime > 0.35f && (ape.Velocity.x > 1.5f || ape.StateTime > 1.5f);
                    if (forward && (offered || ape.StateTime > 6f)) ape.PressTraverse();     // stuck for six seconds: press anyway
                }
                else if (ape.State == ApeState.Air && ape.StateTime > 0.2f && (ape.Target != null || ape.CartTargeted)) ape.PressTraverse();
                else if (ape.State == ApeState.Ground && ape.StateTime > (ape.Target != null ? 0.2f : 0.6f)) ape.PressTraverse();     // on a roof: reach, or hop on
                yield return null;
            }
            ape.ExternalTraverse = false;
            ape.Input.Options.KeepMoving = before;
            yield return new WaitForFixedUpdate();
            var off = ape.transform.position - mark;
            off.y = 0f;
            run.FromMark = off.magnitude;
            run.Seconds = Time.time - leapt;
            run.CartAhead = loop.Gap(loop.Closest(ape.transform.position, out _), loop.Closest(cart.transform.position, out _));
            run.CartSpeed = cart.Speed;
            run.Landed = ape.State == ApeState.Cart && game.StuntsDone == 1 && run.FromMark < LandingRadius;
            Debug.Log(run.Line());
            Time.captureFramerate = 0;
        }

        /// <summary>The same flight with one press that stays down until it hangs over the cart.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator CartRooftopCartWithTheButtonHeld([Values(30, 60, 120)] int fps)
        {
            var run = new Run { Speed = 9, Fps = fps, IsHeld = true };
            yield return Play(run);
            Assert.IsTrue(run.Landed, run.Line());
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator CartRooftopCart([Values(6, 9, 12)] int speed)
        {
            var runs = new List<Run>();
            foreach (float slip in new[] { -Slip, 0f, Slip, -BadSlip, BadSlip })
                foreach (int fps in Rates)
                {
                    var run = new Run { Speed = speed, Slip = slip, Fps = fps };
                    yield return Play(run);
                    runs.Add(run);
                }
            string table = "\n" + string.Join("\n", runs.Select(r => r.Line()));
            int Landed(System.Func<Run, bool> which) => runs.Count(r => which(r) && r.Landed);
            string wrong = "";
            if (Landed(r => r.Slip == 0f) < 3) wrong += "On time should land every time. ";
            if (Landed(r => Mathf.Abs(r.Slip) == Slip) < 4) wrong += "Early and late should land most of the time. ";
            if (Landed(r => Mathf.Abs(r.Slip) == BadSlip) < 1) wrong += "A badly timed jump should still have a chance. ";
            Assert.IsEmpty(wrong, wrong + table);
        }
    }
}
