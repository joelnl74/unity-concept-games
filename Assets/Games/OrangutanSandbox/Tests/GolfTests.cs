using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The golf course as a place to play: over the fence, along the shelter and the trees, with and without the cart.</summary>
    [TestFixture(false)]
    [TestFixture(true)]
    public class GolfTests
    {
        // on the bank behind the fence
        private static readonly Vector3 Bank = new Vector3(-155.2f, 5f, 17.7f);

        private const float FenceX = -152.75f;      // where that way crosses the fence, between two posts

        private readonly GolfStage stage;

        /// <summary>Everything here has to work in the town as well as in the test scene of the place.</summary>
        public GolfTests(bool isInTown) => stage = new GolfStage(isInTown);

        private OrangutanController Ape => stage.Ape;

        private static string N(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);

        [TearDown]
        public void CleanUp() => Time.captureFramerate = 0;

        /// <summary>The way for everybody: down the fairway, vault the fence, over the path, up to the beam, bough, crossbeam, lookout. No cart.</summary>
        [UnityTest]
        public IEnumerator TheLineFromTheFairwayToTheLookout([Values(0.45f, 1f)] float pace)
        {
            yield return stage.Load();
            stage.NoCart();
            yield return DownTheFairway(pace);
            yield return stage.Take("ShelterBeam_South", GolfStage.Towards(Ape.Centre, stage.Hold("ShelterBeam_South").Position));     // both beams are in reach: the stick says which
            yield return stage.Swing("Bough_0");
            yield return stage.Swing("Crossbeam_1");
            yield return ToTheLookout();
        }

        [UnityTest]
        public IEnumerator TheLineBackFromTheLookoutToTheFairway()
        {
            yield return stage.Load();
            stage.NoCart();
            yield return stage.Stand(GolfStage.Ground(-135.6f, 0.9f), Vector3.left);
            yield return stage.Take("Crossbeam_1", Vector3.left);
            yield return stage.Swing("Bough_0");
            yield return stage.Swing("Crossbeam_0");
            // at the front of the swing, like every other release here: that carries it over the low fence. At the top of the swing it would
            // come down on the beam itself, or on the path before the end post of the fence
            Ape.ExternalMove = GolfStage.North * 0.6f;
            yield return ClimbStage.Until(() => Ape.StateTime > 0.1f && Vector3.Dot(Ape.Centre - Ape.HoldPoint, GolfStage.West) > 0.3f && Vector3.Dot(Ape.Velocity, GolfStage.West) > 0f, 4f);
            Ape.PressDrop();
            yield return stage.Feet();
            yield return stage.Go(-153.6f, 9.4f, 4f);
            yield return stage.Go(-153.6f, 15.4f, 5f);
            Assert.Greater(Ape.transform.position.y, 3.9f, "Up the steps on the bank: " + stage.Where);
        }

        private IEnumerator DownTheFairway(float pace)
        {
            yield return stage.Stand(GolfStage.Ground(-157.5f, 13.6f), Vector3.right);
            yield return stage.Go(-152.6f, 5.9f, 5f, 0.6f, pace);
            Ape.ExternalMove = -GolfStage.West * pace;
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.Vault, 3f);
            Assert.AreEqual(TraverseOffer.Vault, Ape.Offer, "The fence along the path: " + stage.Where);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Vault, 0.4f);
            Assert.AreEqual(ApeState.Vault, Ape.State, stage.Where);
            yield return stage.Feet();
            yield return stage.Go(-146.2f, 10.2f, 6f, 0.4f, pace);
        }

        /// <summary>
        /// Runs at the fence on the stone bank between two posts and vaults it. Right behind it are the round tops of the wall and then a
        /// drop of 2.4 m: it flies over both and comes down on the path.
        /// </summary>
        private IEnumerator OverTheFence(float pace)
        {
            yield return stage.Stand(GolfStage.Ground(Bank.x, Bank.z), -GolfStage.West);
            Ape.ExternalMove = -GolfStage.West * pace;
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.Vault || Ape.transform.position.x > FenceX - 1.0f, 4f);
            Assert.AreEqual(TraverseOffer.Vault, Ape.Offer, "The fence on the bank: " + stage.Where);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State != ApeState.Ground, 0.4f);
            Assert.AreEqual(ApeState.Vault, Ape.State, stage.Where);
            yield return ClimbStage.Until(() => Ape.OnFeet && Ape.transform.position.y < 2.8f, 3f);
            Debug.Log("[Golf] fence, stick at " + N(pace) + ": down at " + Ape.transform.position.ToString("0.00"));
            Assert.Less(Ape.transform.position.y, 2.8f, "Down on the path: " + stage.Where);
            yield return stage.Feet();
        }

        private IEnumerator UnderTheBeam(float pace)
        {
            yield return stage.Go(-148.6f, 15.4f, 6f, 0.5f, pace);
            yield return stage.Go(-146.2f, 10.2f, 6f, 0.4f, pace);
        }

        /// <summary>For whoever has the speed: a leap from the bank to the crossbeam, across the path to the bough, over it again and on to the lookout.</summary>
        [UnityTest]
        public IEnumerator TheLeapFromTheBankAcrossThePath()
        {
            yield return stage.Load();
            stage.NoCart();
            Vector3 beam = stage.Hold("Crossbeam_0").Position, from = GolfStage.Ground(-157.0f, 16.6f);
            Vector3 way = GolfStage.Towards(from, beam);
            yield return stage.Stand(from, way);
            Ape.ExternalMove = way;
            yield return ClimbStage.Until(() => Ape.Target != null, 3f);
            Debug.Log("[Golf] leap from the bank: " + stage.Where + ", " + N(Vector3.Distance(Ape.Centre, beam)) + " m from the beam at " + N(Ape.Velocity.magnitude) + " m/s");
            Ape.PressTraverse();
            yield return stage.Holds("Crossbeam_0");
            yield return stage.Swing("Bough_0");
            yield return stage.Swing("Crossbeam_1");
            yield return ToTheLookout();
        }

        private IEnumerator ToTheLookout()
        {
            Vector3 deck = new Vector3(-134.7f, 2.7f, 0.9f);
            Vector3 way = GolfStage.Towards(Ape.Centre, deck);
            stage.Look(way);
            Ape.ExternalMove = way;
            yield return ClimbStage.Until(() => Ape.StateTime > 0.15f && Vector3.Dot(Ape.Centre - Ape.HoldPoint, way) > 0.4f && Vector3.Dot(Ape.Velocity, way) > 1f, 5f);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() =>
            {
                Vector3 to = GolfStage.Flat(deck - Ape.transform.position) - GolfStage.Flat(Ape.Velocity) * 0.35f;
                Ape.ExternalMove = Vector3.ClampMagnitude(to, 1f);
                return Ape.State == ApeState.Ground && Ape.StateTime > 0.1f;
            }, 4f);
            Assert.AreEqual(ApeState.Ground, Ape.State, stage.Where);
            Assert.Greater(Ape.transform.position.y, 2.4f, "On the deck: " + stage.Where);
        }

        // ------------------------------------------------------------------ cart
        /// <summary>From the seat to the beam at two speeds: the hand reaches it and the cart keeps its own speed.</summary>
        [UnityTest]
        public IEnumerator FromTheCartToTheBeam([Values(5f, 11f)] float speed, [Values(false, true)] bool north)
        {
            yield return stage.Load();
            yield return FromTheCart(north ? new Vector3(-143.6f, 0f, 0.2f) : new Vector3(-151.8f, 0f, 26.4f), north, speed, north ? "ShelterBeam_South" : "ShelterBeam_North");
        }

        [UnityTest]
        public IEnumerator FromTheCartToTheBough([Values(5f, 11f)] float speed)
        {
            yield return stage.Load();
            yield return FromTheCart(new Vector3(-149.7f, 0f, 18.8f), false, speed, "Bough_0");
        }

        private IEnumerator FromTheCart(Vector3 from, bool north, float speed, string hold)
        {
            yield return stage.Drive(from, north, speed);
            yield return ClimbStage.Until(() =>
            {
                stage.Steer(north, speed);
                return Ape.Target != null && GolfStage.NameOf(Ape.Target) == hold && Vector3.Distance(Ape.Centre, stage.Hold(hold).Position) < 7f;
            }, 6f);
            Assert.IsTrue(Ape.Target != null && GolfStage.NameOf(Ape.Target) == hold, hold + " is not offered from the seat: " + stage.Where);
            float went = stage.Cart.Speed, away = Vector3.Distance(Ape.Centre, stage.Hold(hold).Position);
            Ape.PressTraverse();
            yield return stage.Holds(hold);
            float after = stage.Cart.Speed;
            Debug.Log("[Golf] cart " + (north ? "north" : "south") + " at " + N(went) + " m/s: pressed " + N(away) + " m from " + hold + ", caught, cart then at " + N(after) + " m/s");
            Assert.Greater(went, speed * 0.75f, "The run was meant to be at that speed");
            Assert.Greater(after, went * 0.6f, "The cart goes on by itself, in either direction");
            yield return ClimbStage.Wait(1.2f);
            Assert.AreEqual(ApeState.Swing, Ape.State, "It stays on the hold: " + stage.Where);
        }

        /// <summary>Out of the cart to the beam, one swing on to the bough, and down into the cart that has rolled on through the bend.</summary>
        [UnityTest]
        public IEnumerator LettingGoIntoTheMovingCart()
        {
            yield return stage.Load();
            yield return FromTheCart(new Vector3(-151.8f, 0f, 26.4f), false, 8f, "ShelterBeam_South");
            yield return stage.Swing("Bough_0");
            Ape.ExternalMove = Vector3.zero;
            float start = Time.time;
            yield return ClimbStage.Until(() => Ape.CartTargeted && Ape.StateTime > 0.2f, 120f);
            Assert.IsTrue(Ape.CartTargeted, "The cart did not come by: cart " + stage.Cart.transform.position + ", " + stage.Where);
            float speed = stage.Cart.Speed, away = Vector3.Distance(stage.Cart.SeatPosition, Ape.Centre);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Cart, 2f);
            Debug.Log("[Golf] let go after " + N(Time.time - start) + " s on the bough, " + N(away) + " m from the seat, cart at " + N(speed) + " m/s, ended " + Ape.State);
            Assert.AreEqual(ApeState.Cart, Ape.State, "It meets the cart: " + stage.Where);
            Assert.Greater(speed, 1f, "The cart was moving");
        }

        /// <summary>Lets go after the cart has passed: down on the path or the verge, unhurt, and up again on foot.</summary>
        [UnityTest]
        public IEnumerator LettingGoTooLateBehindTheCart()
        {
            yield return stage.Load();
            yield return FromTheCart(new Vector3(-149.7f, 0f, 18.8f), false, 8f, "Bough_0");
            yield return ClimbStage.Until(() => Vector3.Distance(stage.Cart.transform.position, Ape.Centre) > 14f, 20f);
            Assert.IsFalse(Ape.CartTargeted, "Too far to be offered");
            Ape.ExternalMove = Vector3.zero;
            Ape.PressDrop();
            yield return stage.Feet();
            Debug.Log("[Golf] late release: on its feet at " + Ape.transform.position.ToString("0.0"));
            yield return stage.Go(-146.0f, 9.9f, 5f);
            yield return stage.Take("ShelterBeam_South", Vector3.zero);
        }

        // ------------------------------------------------------------------ missing
        /// <summary>No cart anywhere: it lets go over the verge, runs on down to the lower fence, over it, and has two ways back up.</summary>
        [UnityTest]
        public IEnumerator AMissEndsOnTheVergeAndGoesOn()
        {
            yield return stage.Load();
            stage.NoCart();
            Ape.HangFrom(stage.Hold("ShelterBeam_South"));
            Vector3 way = GolfStage.Towards(stage.Hold("ShelterBeam_South").Position, stage.Hold("Bough_0").Position);
            stage.Look(way);
            Ape.ExternalMove = way;
            // too early and with the wrong button: it falls short of the bough
            yield return ClimbStage.Until(() => Ape.StateTime > 0.3f && Vector3.Dot(Ape.Centre - Ape.HoldPoint, way) > 0.2f && Vector3.Dot(Ape.Velocity, way) > 0f, 4f);
            Ape.PressDrop();
            yield return stage.Feet();
            Debug.Log("[Golf] miss without a cart: down at " + Ape.transform.position.ToString("0.00"));
            yield return stage.Go(-146.8f, 1.4f, 4f, 0.6f);
            yield return stage.Go(-149.6f, 1.2f, 4f, 0.6f);
            Ape.ExternalMove = Vector3.left;
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.Vault, 2f);
            Assert.AreEqual(TraverseOffer.Vault, Ape.Offer, "The lower fence: " + stage.Where);
            Ape.PressTraverse();
            yield return stage.Feet();
            Assert.Less(Ape.transform.position.x, -153.3f, "Over the lower fence: " + stage.Where);
            yield return stage.Go(-154.6f, -3.2f, 4f, 0.6f);
            yield return stage.Go(-146.2f, -3.4f, 5f, 0.6f);
            yield return stage.Go(-146.0f, 9.9f, 6f);
            yield return stage.Take("ShelterBeam_South", Vector3.zero);
        }

        [UnityTest]
        public IEnumerator StoppingOnTheFirstHoldIsFine()
        {
            yield return stage.Load();
            yield return OverTheFence(1f);
            yield return UnderTheBeam(1f);
            yield return stage.Take("ShelterBeam_South", Vector3.zero);
            Ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(4f);
            Assert.AreEqual(ApeState.Swing, Ape.State, stage.Where);
            Ape.PressDrop();
            yield return stage.Feet();
            Assert.Less(Ape.transform.position.y, 2.4f, stage.Where);
        }

        /// <summary>The post of the shelter can be climbed as well, for whoever does not trust the jump.</summary>
        [UnityTest]
        public IEnumerator TheShelterPostCanBeClimbed()
        {
            yield return stage.Load();
            // the northern post of the front, from the path
            yield return stage.Stand(GolfStage.Ground(-148.4f, 16.2f, 4f), -GolfStage.West);
            Ape.ExternalMove = -GolfStage.West;
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.Climb, 2f);
            Assert.AreEqual(TraverseOffer.Climb, Ape.Offer, stage.Where);
            Ape.PressTraverse();
            float top = 0f;
            yield return ClimbStage.Up(Ape, () => { top = Mathf.Max(top, Ape.Centre.y); return Ape.Centre.y > 4.4f; }, 5f);
            Debug.Log("[Golf] shelter post: body up to " + N(top) + ", " + stage.Where);
            Assert.Greater(top, 4.0f, stage.Where);
        }

        [UnityTest]
        public IEnumerator TheLineWithSomethingInHand()
        {
            yield return stage.Load();
            PropItem thing = stage.Game.Level.Props.FirstOrDefault(p => p.name.StartsWith("Banana"));
            if (thing == null)
            {
                Assert.Ignore("Nothing to carry in this scene");
            }
            yield return stage.Stand(GolfStage.Ground(-147f, 12f, 4f), -GolfStage.West);
            thing.Body.position = Ape.transform.position + Vector3.up * 0.1f + GolfStage.West * -0.6f;
            yield return ClimbStage.Until(() => Ape.NearProp == thing, 1.5f);
            Ape.PressInteract();
            yield return ClimbStage.Until(() => Ape.Carried == thing, 1.5f);
            Assert.AreEqual(thing, Ape.Carried, stage.Where);
            yield return stage.Go(-146.0f, 9.9f, 4f);
            yield return stage.Take("ShelterBeam_South", Vector3.zero);
            yield return stage.Swing("Bough_0");
            yield return stage.Swing("Crossbeam_1");
            Assert.AreEqual(thing, Ape.Carried, "Still in its hand");
        }

        // ------------------------------------------------------------------ what must not be a hold, and what must stay free
        /// <summary>None of them carries a hold, and neither the flagstick nor a parked cart nor a golf bag can be climbed.</summary>
        [UnityTest]
        public IEnumerator FlagCartsAndBagsAreNoHolds()
        {
            yield return stage.Load();
            List<string> wrong = new List<string>();
            foreach (Grip grip in Object.FindObjectsByType<Grip>())
            {
                string root = grip.transform.parent.name;
                Assert.IsFalse(root.Contains("Flag") || root.Contains("Cart") || root.Contains("BagStand"), root + " has a hold");
            }
            foreach (string name in new[] { "Flag_0", "BagStand_0", "CartParked_0", "CartParked_1", "CartParked_2" })
            {
                Transform thing = stage.Game.Level.transform.Find("GolfCourse/" + name);
                foreach (Collider c in thing.GetComponentsInChildren<Collider>())
                {
                    if (c.gameObject.layer == 0 && c.GetComponentInParent<NotClimbable>() == null)
                    {
                        wrong.Add(name);
                        break;
                    }
                }
            }
            Assert.IsEmpty(wrong, "Climbable: " + string.Join(", ", wrong));
        }

        /// <summary>A box as wide and high as the cart with its driver goes along the whole path past the line.</summary>
        [UnityTest]
        public IEnumerator NothingOfTheLineStandsInTheCartPath()
        {
            yield return stage.Load();
            LoopPath loop = stage.Path;
            List<string> found = new List<string>();
            for (float s = 0f; s < loop.Length; s += 0.25f)
            {
                Vector3 at = loop.At(s);
                Quaternion turn = Quaternion.LookRotation(loop.At(s + 0.5f) - at);
                foreach (Collider c in Physics.OverlapBox(at + Vector3.up * 1.45f, new Vector3(1.6f, 1.05f, 0.2f), turn, Layers.World, QueryTriggerInteraction.Ignore))
                {
                    if (c.transform.IsChildOf(stage.Line) && !found.Contains(c.name))
                    {
                        found.Add(c.name + " at " + at.ToString("0.0"));
                    }
                }
            }
            Assert.IsEmpty(found, string.Join("; ", found));
            foreach (Grip grip in stage.Line.GetComponentsInChildren<Grip>())
            {
                loop.Closest(grip.Position, out float side);
                float over = grip.Position.y - loop.At(loop.Closest(grip.Position, out _)).y;
                Debug.Log("[Golf] " + GolfStage.NameOf(grip) + ": " + N(side) + " m beside the middle of the path, " + N(over) + " m above it");
                Assert.IsTrue(side > 2.2f || over > 2.5f, GolfStage.NameOf(grip) + " hangs in the way");
            }
        }

        // ------------------------------------------------------------------ slope
        /// <summary>On the fairway below the bank, 15 to 30 degrees steep: no more speed than on the flat, no slipping away, feet that stay.</summary>
        [UnityTest]
        public IEnumerator TheSlopeGivesNoFreeSpeed([Values(0.45f, 1f)] float pace)
        {
            yield return stage.Load();
            OrangutanPose pose = Ape.GetComponent<OrangutanPose>();
            Vector3 high = GolfStage.Ground(-157f, 17f), low = GolfStage.Ground(-157f, 11.4f), side = GolfStage.Ground(-163f, 14f), other = GolfStage.Ground(-156f, 14f);
            yield return stage.Stand(high, Vector3.back);
            Vector3 stood = Ape.transform.position;
            yield return ClimbStage.Wait(2f);
            float crept = Vector3.Distance(stood, Ape.transform.position);
            Vector3 flatA = GolfStage.Ground(-176f, 20f), flatB = GolfStage.Ground(-169f, 20f);
            List<string> lines = new List<string>();
            float[] top = new float[5], slips = new float[5];
            (string name, Vector3 from, Vector3 to)[] runs = { ("on the green, nearly flat", flatA, flatB), ("down", high, low), ("up", low, high), ("across", side, other), ("across back", other, side) };
            for (int i = 0; i < runs.Length; i++)
            {
                yield return stage.Stand(runs[i].from, runs[i].to - runs[i].from);
                Dictionary<Limb, Vector3> foot = new Dictionary<Limb, Vector3>();
                string at = "";
                float began = Time.time, slip = 0f, fastest = 0f;
                Vector3 way = GolfStage.Towards(runs[i].from, runs[i].to);
                float length = GolfStage.Flat(runs[i].to - runs[i].from).magnitude;
                Ape.ExternalMove = way * pace;
                int frames = 0, airborne = 0;
                while (Vector3.Dot(Ape.transform.position - runs[i].from, way) < length && Time.time < began + 6f)
                {
                    yield return null;
                    frames++;
                    if (Ape.State != ApeState.Ground)
                    {
                        airborne++;
                    }
                    fastest = Mathf.Max(fastest, Ape.Velocity.magnitude);
                    foreach (Limb limb in new[] { Limb.HandL, Limb.HandR, Limb.FootL, Limb.FootR })
                    {
                        if (!pose.Read(limb).IsPlanted)
                        {
                            foot.Remove(limb);
                            continue;
                        }
                        Vector3 now = pose.Standing(limb);
                        if (!foot.TryGetValue(limb, out Vector3 was))
                        {
                            foot[limb] = now;
                        }
                        else if ((now - was).magnitude > slip)
                        {
                            slip = (now - was).magnitude;
                            at = limb + " at " + Ape.transform.position.ToString("0.0") + ", " + pose.Supports + " supports, limb " + N(pose.Read(limb).Extension);
                        }
                    }
                }
                float took = Time.time - began;
                top[i] = fastest;
                slips[i] = slip;
                Assert.Less(took, 6f, runs[i].name + ": did not arrive, " + stage.Where);
                lines.Add(runs[i].name + ": " + N(length / took) + " m/s over the ground, top " + N(fastest) + ", slip " + N(slip * 1000f) + " mm (" + at + "), " + airborne + " of " + frames + " frames off the ground");
            }
            Debug.Log("[Golf] slope, stick at " + N(pace) + ": crept " + N(crept * 1000f) + " mm in 2 s standing\n" + string.Join("\n", lines));
            Assert.Less(crept, 0.02f, "It slides away while standing");
            for (int i = 1; i < runs.Length; i++)
            {
                Assert.Less(top[i], top[0] * 1.12f, runs[i].name + " is faster than the flat");
            }
            Assert.Less(slips.Max(), 0.06f, "Feet skate: " + string.Join("; ", lines));
        }

        // ------------------------------------------------------------------ camera
        /// <summary>The camera of the player along the whole line: never inside scenery, never long behind it.</summary>
        [UnityTest]
        public IEnumerator TheCameraStaysClearAlongTheLine()
        {
            yield return stage.Load();
            CameraProbe probe = new GameObject("Probe").AddComponent<CameraProbe>();
            probe.Game = stage.Game;
            stage.NoCart();
            yield return DownTheFairway(1f);
            yield return stage.Take("ShelterBeam_South", GolfStage.Towards(Ape.Centre, stage.Hold("ShelterBeam_South").Position));     // both beams are in reach: the stick says which
            yield return stage.Swing("Bough_0");
            yield return stage.Swing("Crossbeam_1");
            yield return ToTheLookout();
            Debug.Log("[Golf] camera: " + probe.Clips + " frames in scenery (" + probe.FirstClip + "), hidden " + probe.BodyLost + " frames, longest " + N(probe.LongestLost) + " s (" + probe.FirstLost + "), closest " + N(probe.Closest));
            Assert.AreEqual(0, probe.Clips, probe.FirstClip);
            Assert.Less(probe.LongestLost, 0.6f, probe.FirstLost);
        }
    }
}
