using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Everything that ends a drink in the middle of a gulp: the player has control at once, and can, hand and head go back to the way it
    /// carries things without a jump. Measured per frame at 60 frames a second, seen from the body. Most of what is left when it walks off is
    /// the body itself, which has to be down on all fours within a quarter of a second, see LifeTests.
    /// </summary>
    public class DrinkStopTests
    {
        private const float MostCan = 0.12f, MostHand = MostCan, MostHead = 12f;  // m, m and degrees in one frame; the hand holds the can
        private const float HandOffCan = 0.02f;                                      // m
        private const float DoneAfter = 0.4f;                                         // s, by then the can is where it is carried: the way back and the few frames until a walk is noticed
        private const float WatchFor = 0.8f;                                         // s

        private OrangutanPose pose;
        private PropItem can;
        private Transform head, hand;
        private Vector3[] handPoints;
        private float usualCan, usualHand, usualHead;         // in one frame, for this move without a drink

        private static SandboxGame Game => SandboxGame.Instance;
        private static OrangutanController Ape => Game.Ape;

        [UnitySetUp]
        public IEnumerator Open()
        {
            yield return StyleCapture.Load();
            pose = Ape.GetComponent<OrangutanPose>();
            can = Game.Level.Props.First(p => p.Drink != null && !p.IsShopStock);
            MeshFilter[] parts = pose.GetComponentsInChildren<MeshFilter>();
            head = parts.First(m => m.name == "Head").transform;
            hand = parts.First(m => m.name == "HandR").transform;
            handPoints = hand.GetComponent<MeshFilter>().sharedMesh.vertices;
            yield return InputStage.Until(() => Ape.State == ApeState.Ground, 5f);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            Ape.ExternalMove = Vector3.zero;
            Time.captureFramerate = 0;
            yield return null;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator NothingJumpsHoweverItStops([Values(false, true)] bool isClip)
        {
            Game.ClipChoice.Drink = isClip;
            var wrong = new List<string>();
            Vector3 start = Ape.transform.position;
            Vector3 ahead = Quaternion.Euler(0f, Ape.Facing, 0f) * Vector3.forward;
            // the same moves while it only carries the can: that much is not because of the drink
            yield return Both("walking off", start, () => Ape.ExternalMove = ahead, wrong);
            yield return Both("turning round", start, () => Ape.ExternalMove = -ahead, wrong);
            yield return Both("jumping", start, () => Ape.PressTraverse(), wrong);
            yield return Both("a push", start, () => Ape.Body.linearVelocity = 5f * Vector3.Cross(Vector3.up, ahead), wrong);
            yield return Both("dropping it", start, () => Ape.PressDrop(), wrong);
            yield return Both("throwing it", start, () => Ape.Throw(), wrong);
            // the longer the leap, the longer its pose pulls at the arm with the can
            foreach (float away in new[] { 1.6f, 2.4f, 3.2f })
            {
                Vector3 below = start;
                yield return FindPlaceBelowAHold(away, at => below = at);
                yield return Both("grabbing a hold " + away.ToString("0.0") + " m away", below, () =>
                {
                    Assert.IsNotNull(Ape.Target, "nothing to grab");
                    Ape.PressTraverse();
                    Assert.AreEqual(ApeState.Reach, Ape.State);
                }, wrong);
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        /// <summary>It stops after a few steps and wants the next gulp while the can is still on its way down.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator DrinkingAgainAtOnceDoesNotJumpEither([Values(false, true)] bool isClip)
        {
            Game.ClipChoice.Drink = isClip;
            can.Drink.Refill();
            Ape.Receive(can);
            yield return StyleCapture.Wait(0.8f);
            Assert.IsTrue(pose.Drink());
            yield return InputStage.Until(() => pose.DrinkAge > Gulp(1), 5f);
            pose.StopDrinking();
            Vector3 was = Seen(Middle());
            float most = 0f, again = -1f;
            bool isAsked = false;
            for (float began = Time.time; Time.time - began < 1.5f;)
            {
                yield return null;
                float age = Time.time - began;
                if (!isAsked && age > 0.12f)
                {
                    isAsked = true;
                    Assert.IsFalse(pose.IsDrinking);
                    Assert.Greater(pose.Drinking.Lift, 0.2f, "the can is down already");
                    pose.Drink();
                }
                if (again < 0f && pose.IsDrinking)
                {
                    again = age;
                }
                Vector3 now = Seen(Middle());
                most = Mathf.Max(most, (now - was).magnitude);
                was = now;
            }
            Debug.Log("[Stop] drinking again at once: begins after " + again.ToString("0.00") + " s, the can moves at most " + Mm(most) + " mm in one frame");
            Assert.That(again, Is.InRange(0f, 0.6f), "it does not begin again");
            Assert.Less(most, MostCan, "the can jumps");
        }

        /// <summary>When it gulps for this time, from 0, whichever way it drinks.</summary>
        private float Gulp(int number) => Game.ClipChoice.Drink == true ? pose.Clips.Drink.When(ClipEvent.Gulp, number) : can.Drink.Config.GulpAt(number);

        private IEnumerator Both(string name, Vector3 place, System.Action how, List<string> wrong)
        {
            usualCan = usualHand = usualHead = 0f;
            yield return Stop(name, place, how, false, wrong);
            yield return Stop(name, place, how, true, wrong);
        }

        /// <summary>Stands somewhere with the can and does this, in the middle of the second gulp when it drinks.</summary>
        private IEnumerator Stop(string name, Vector3 place, System.Action how, bool drinks, List<string> wrong)
        {
            Ape.ExternalMove = Vector3.zero;
            if (Ape.Carried != null)
            {
                Ape.Forget(can);
            }
            Ape.Teleport(place);
            yield return StyleCapture.Wait(0.3f);
            yield return InputStage.Until(() => Ape.State == ApeState.Ground, 5f);
            can.Drink.Refill();
            Ape.Receive(can);
            yield return StyleCapture.Wait(0.8f);
            if (drinks)
            {
                Assert.IsTrue(pose.Drink(), name + ": it does not drink");
                yield return InputStage.Until(() => pose.DrinkAge > Gulp(1), 5f);
                Assert.IsTrue(pose.IsDrinking, name);
            }
            int taken = 0;
            float began = Time.time, mostCan = 0f, canAt = 0f, mostHand = 0f, mostHead = 0f, arrived = -1f, flies = 0f, handOff = 0f;
            Vector3 canWas = Middle(), handWas = Seen(hand.position), canSeen = Seen(canWas);
            Quaternion headWas = Turned();
            bool wasHeld = can.Held;
            how();
            while (Time.time - began < WatchFor)
            {
                yield return null;
                Vector3 now = Middle(), seen = Seen(now), handNow = Seen(hand.position);
                Quaternion headNow = Turned();
                // in the hand it is seen from the body; let go, it flies by itself, and only what is more than that is a jump
                float moved = can.Held ? (seen - canSeen).magnitude : Mathf.Max(0f, (now - canWas).magnitude - (can.Body.linearVelocity.magnitude + 1f) * Time.deltaTime);
                if (!can.Held && wasHeld)
                {
                    moved = Mathf.Max(0f, moved - Ape.Velocity.magnitude * Time.deltaTime);
                }
                wasHeld = can.Held;
                handOff = can.Held ? Mathf.Max(handOff, HandToCan()) : handOff;
                flies = can.Held ? 0f : Mathf.Max(flies, can.Body.linearVelocity.magnitude);
                if (drinks && StyleCapture.Active && taken < 4 && Time.time - began > 0.1f * taken)
                {
                    Picture(name.Replace(' ', '_') + "_" + taken++);
                }
                if (moved > mostCan)
                {
                    mostCan = moved;
                    canAt = Time.time - began;
                }
                mostHand = Mathf.Max(mostHand, (handNow - handWas).magnitude);
                mostHead = Mathf.Max(mostHead, Quaternion.Angle(headWas, headNow));
                if (arrived < 0f && pose.Drinking.Lift < 0.02f)
                {
                    arrived = Time.time - began;
                }
                canWas = now;
                canSeen = seen;
                handWas = handNow;
                headWas = headNow;
            }
            Debug.Log("[Stop] " + name + (drinks ? ", drinking" : ", carrying") + ": in one frame the can moves at most " + Mm(mostCan) + " mm (after " + canAt.ToString("0.00") + " s), the hand " + Mm(mostHand) + " mm and is at most " + Mm(handOff) + " mm off the can, the head turns " + mostHead.ToString("0.0")
                + " degrees; away from the mouth after " + arrived.ToString("0.00") + " s, the can flies at most " + flies.ToString("0.0") + " m/s, " + Ape.State);
            if (!drinks)
            {
                usualHand = mostHand;
                usualCan = can.Held ? mostCan : 0f;         // let go it always starts from in front of the chest, that says nothing
                usualHead = mostHead;
                if (handOff > HandOffCan)
                {
                    wrong.Add(name + ", only carrying: the can floats " + Mm(handOff) + " mm away from the hand");
                }
                if ((name == "jumping" || name == "dropping it") && mostCan > MostCan)
                {
                    wrong.Add(name + ", only carrying: the can jumps " + Mm(mostCan) + " mm in one frame");
                }
                yield break;
            }
            Assert.IsFalse(pose.IsDrinking, name + ": it goes on drinking");
            Assert.IsFalse(can.Drink.IsEmpty, name + ": the can is empty");
            if (mostCan > Mathf.Max(MostCan, 1.25f * usualCan))
            {
                wrong.Add(name + ": the can jumps " + Mm(mostCan) + " mm in one frame");
            }
            if (mostHand > Mathf.Max(MostHand, 1.25f * usualHand))
            {
                wrong.Add(name + ": the hand jumps " + Mm(mostHand) + " mm in one frame");
            }
            if (handOff > HandOffCan)
            {
                wrong.Add(name + ": the can floats " + Mm(handOff) + " mm away from the hand");
            }
            if (mostHead > Mathf.Max(MostHead, 1.1f * usualHead))
            {
                wrong.Add(name + ": the head jerks " + mostHead.ToString("0.0") + " degrees in one frame");
            }
            if (arrived < 0f || arrived > DoneAfter)
            {
                wrong.Add(name + ": the can is at the mouth for " + arrived.ToString("0.00") + " s");
            }
        }

        /// <summary>Some place on the ground from where it can grab a hold.</summary>
        private IEnumerator FindPlaceBelowAHold(float distance, System.Action<Vector3> found)
        {
            foreach (Grip grip in Game.Level.Grips.Where(g => g.Position.y > 2f && g.Position.y < 4.5f).OrderBy(g => (g.Position - Ape.transform.position).sqrMagnitude).Take(25))
            {
                Vector3 away = Vector3.ProjectOnPlane(Ape.transform.position - grip.Position, Vector3.up).normalized;
                Ape.Teleport(grip.Position + away * distance + Vector3.up * (0.3f - grip.Position.y));
                Game.Cam.Yaw = Mathf.Atan2(-away.x, -away.z) * Mathf.Rad2Deg;
                yield return StyleCapture.Wait(0.7f);
                if (Ape.State == ApeState.Ground && Ape.Target != null)
                {
                    found(Ape.transform.position);
                    yield break;
                }
            }
            Assert.Fail("no hold within reach of the ground, " + distance + " m away");
        }

        /// <summary>From the side of the hand with the can, for looking at the way back.</summary>
        private void Picture(string name)
        {
            Quaternion facing = Quaternion.Euler(0f, Ape.Facing, 0f);
            Vector3 middle = pose.transform.position + new Vector3(0f, 0.75f, 0f) + facing * new Vector3(0f, 0f, 0.2f);
            StyleCapture.Frame(middle + facing * new Vector3(2.2f, 0.4f, 1.6f), middle, 40f);
            StyleCapture.Shot("stop_" + name, 700, 545, false);
            StyleCapture.Release();
        }

        private float HandToCan()
        {
            var look = can.Drink.Look.GetComponent<MeshFilter>();
            Bounds shape = look.sharedMesh.bounds;
            Matrix4x4 toCan = look.transform.worldToLocalMatrix * hand.localToWorldMatrix;
            return handPoints.Min(point => Mathf.Sqrt(shape.SqrDistance(toCan.MultiplyPoint3x4(point))));
        }

        private Vector3 Middle() => can.Drink.transform.TransformPoint(can.Drink.Middle);

        private Vector3 Seen(Vector3 world) => Quaternion.Inverse(Quaternion.Euler(0f, Ape.Facing, 0f)) * (world - pose.transform.position);

        private Quaternion Turned() => Quaternion.Inverse(Quaternion.Euler(0f, Ape.Facing, 0f)) * head.rotation;

        private static string Mm(float metres) => (metres * 1000f).ToString("0");
    }
}
