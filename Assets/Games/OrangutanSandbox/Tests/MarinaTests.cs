using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The line over the working pier: boardwalk, floating dock, pier wall, davit, front beam of the repair shed, and from there up on
    /// the roof or down on the service deck. Both ways, from rest and at a run, with what goes wrong in between.
    /// </summary>
    [TestFixture(false)]
    [TestFixture(true)]
    public class MarinaTests
    {
        private const float OnTheDeck = MarinaStage.DeckTop - 0.1f, OnTheRoof = MarinaStage.DeckTop + 3.4f;

        private readonly MarinaStage stage;

        /// <summary>Everything here has to work in the town as well as in the test scene of the place.</summary>
        public MarinaTests(bool isInTown) => stage = new MarinaStage(isInTown);

        private OrangutanController Ape => stage.Ape;

        [TearDown]
        public void CleanUp() => Time.captureFramerate = 0;

        [UnityTest]
        public IEnumerator FromTheBoardwalkToTheRoof([Values(false, true)] bool atARun)
        {
            yield return stage.Load();
            float began = Time.time;
            yield return UpFromTheDock();
            yield return ToTheBeam(atARun);
            yield return ClimbStage.Wait(0.4f);
            yield return UpOnTheRoof();
            Debug.Log("[Marina] boardwalk to roof" + (atARun ? " at a run" : " from rest") + ": " + (Time.time - began).ToString("0.0") + " s");
        }

        [UnityTest]
        public IEnumerator FromTheBeamDownToTheServiceDeck()
        {
            yield return stage.Load();
            yield return stage.Stand(1.6f, MarinaStage.DeckTop, -6.6f, MarinaStage.East);
            yield return ToTheBeam(false);
            Ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(1.5f);
            Ape.PressDrop();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground && Ape.StateTime > 0.2f, 2f);
            Assert.AreEqual(ApeState.Ground, Ape.State, stage.Where);
            Assert.AreEqual(MarinaStage.DeckTop, stage.Here.y, 0.15f, "On the service deck: " + stage.Where);
            yield return stage.Go(10.4f, -7.4f, 5f);
            yield return stage.Go(10.5f, -3.8f, 5f);
            yield return stage.Go(11.2f, 0.8f, 4f);
            Assert.Less(stage.Here.y, 0.4f, "Down the stairs to the boardwalk: " + stage.Where);
        }

        [UnityTest]
        public IEnumerator BackFromTheServiceDeckToTheBoardwalk([Values(false, true)] bool atARun)
        {
            yield return stage.Load();
            float began = Time.time;
            yield return stage.Stand(11.0f, MarinaStage.DeckTop, atARun ? -4.2f : -8f, MarinaStage.West);
            if (atARun)
            {
                yield return stage.Go(10.8f, -7f, 2f, 0.4f, true);
            }
            yield return stage.Take(MarinaStage.West, MarinaStage.Beam);
            yield return BackOverTheGap();
            yield return DownToTheDockAndUp();
            Debug.Log("[Marina] service deck to boardwalk" + (atARun ? " at a run" : " from rest") + ": " + (Time.time - began).ToString("0.0") + " s");
        }

        [UnityTest]
        public IEnumerator BackFromTheRoof()
        {
            yield return stage.Load();
            yield return stage.Stand(13.6f, 6.4f, -8f, MarinaStage.West);
            yield return stage.Take(MarinaStage.West, MarinaStage.Jib, 3f);
            yield return OffTheJib();
        }

        /// <summary>
        /// Comes to the jib at a run and lets go on the first swing, at 10 m/s. That carries it up on top of the davit or past it. Wherever
        /// it lands, it gets down on the pier from there on foot, and never into the water.
        /// </summary>
        [UnityTest]
        public IEnumerator LettingGoOfTheJibAtFullSpeedIsNoDeadEnd([Values(0.05f, 0.3f, 0.6f)] float ahead)
        {
            yield return stage.Load();
            yield return stage.Stand(11.0f, MarinaStage.DeckTop, -4.2f, MarinaStage.West);
            yield return stage.Go(10.8f, -7f, 2f, 0.4f, true);
            yield return stage.Take(MarinaStage.West, MarinaStage.Beam);
            yield return stage.Leap(MarinaStage.West, 0.3f, MarinaStage.Jib);
            yield return stage.Holds(MarinaStage.Jib);
            Vector3 way = new Vector3(-0.75f, 0f, 0.66f);
            stage.Look(way);
            yield return stage.Leap(way, ahead);
            yield return stage.Land(0.2f, -5.8f);
            Debug.Log("[Marina] off the jib at full speed: " + stage.Where);
            Assert.Greater(stage.Here.y, MarinaStage.DeckTop - 0.15f, "On the pier or on something that stands on it: " + stage.Where);
            yield return stage.Go(-2f, -6f, 6f, 0.5f);
            Assert.AreEqual(MarinaStage.DeckTop, stage.Here.y, 0.15f, "Down on the pier: " + stage.Where);
        }

        /// <summary>Hangs still on the davit until every swing is gone, and gets on from there in both directions.</summary>
        [UnityTest]
        public IEnumerator AStopOnTheDavitIsNoDeadEnd([Values(false, true)] bool onward)
        {
            yield return stage.Load();
            yield return stage.Stand(1.6f, MarinaStage.DeckTop, -6.6f, MarinaStage.East);
            yield return stage.Take(MarinaStage.East, MarinaStage.Jib);
            Ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(4f);
            Assert.Less(Ape.Velocity.magnitude, 0.6f, "It hangs still: " + stage.Where);
            if (onward)
            {
                yield return stage.Leap(MarinaStage.East, 0.3f, MarinaStage.Beam);
                yield return stage.Holds(MarinaStage.Beam);
            }
            else
            {
                yield return OffTheJib();
            }
        }

        /// <summary>Lets go over the water. It comes out on the low edge of the dock, and both the ladder and the pier are in reach from there.</summary>
        [UnityTest]
        public IEnumerator AMissEndsOnTheLowDock([Values(false, true)] bool upTheLadder)
        {
            yield return stage.Load();
            stage.Hang(5f);
            yield return ClimbStage.Wait(1f);
            float lowest = 9f;
            Ape.PressDrop();
            yield return ClimbStage.Until(() =>
            {
                lowest = Mathf.Min(lowest, stage.Here.y);
                return Ape.State == ApeState.Ground && Ape.StateTime > 0.2f;
            }, 5f);
            Assert.Less(lowest, -1.2f, "It went into the water");
            Assert.AreEqual(MarinaStage.DockTop, stage.Here.y, 0.15f, "On the low dock: " + stage.Where);
            if (upTheLadder)
            {
                yield return stage.Go(8.9f, -11f, 4f, 0.25f);
                yield return stage.Climb(MarinaStage.East, OnTheDeck, 7f);
                Assert.Greater(stage.Here.x, 9.7f, "On the service deck: " + stage.Where);
            }
            else
            {
                yield return stage.Go(7.4f, -15.4f, 4f);
                yield return stage.Go(-5.8f, -15.9f, 5f);
                yield return stage.Go(-5.0f, -9.6f, 4f);
                yield return stage.Climb(MarinaStage.East, OnTheDeck, 7f);
            }
        }

        /// <summary>
        /// The davit turns to and fro. The hand stays where it took hold, the body comes along, and letting go gives it the speed it
        /// had in the world and not that of the jib on top of it.
        /// </summary>
        [UnityTest]
        public IEnumerator ASwayingDavitGivesItsSpeedOnce()
        {
            yield return stage.Load();
            yield return stage.Sway("Structures/MarinaDavit_1", Vector3.zero, 9f, 5f);
            Grip jib = stage.Marina.Find("Structures/MarinaDavit_1/Bar").GetComponent<Grip>();
            stage.Hang(5f);
            Vector3 hand = jib.ToLocal(Ape.HoldPoint);
            float fastest = 0f, longest = 0f, end = Time.time + 6f;
            while (Time.time < end)
            {
                yield return new WaitForFixedUpdate();
                fastest = Mathf.Max(fastest, Ape.HoldVelocity.magnitude);
                longest = Mathf.Max(longest, (Ape.Centre - Ape.HoldPoint).magnitude);
            }
            Assert.AreEqual(ApeState.Swing, Ape.State, stage.Where);
            Assert.Less((jib.ToLocal(Ape.HoldPoint) - hand).magnitude, 1e-3f, "The hand slid along the jib");
            Assert.Less(longest, 1.3f, "The arm got too long");
            Assert.Greater(fastest, 0.6f, "The jib moves");
            yield return ClimbStage.Until(() => Ape.HoldVelocity.magnitude > fastest * 0.9f, 6f);
            Vector3 before = Ape.Velocity, jibSpeed = Ape.HoldVelocity;
            jib.gameObject.SetActive(false);            // not there any more: the case without the support
            yield return ClimbStage.Until(() => Ape.State == ApeState.Air, 0.1f);
            Vector3 change = Vector3.ProjectOnPlane(Ape.Velocity - before, Vector3.up);
            Debug.Log("[Marina] swaying davit: jib " + jibSpeed.ToString("0.00") + " m/s, body " + before.ToString("0.00") + " before and " + Ape.Velocity.ToString("0.00") + " after, arm at most " + longest.ToString("0.00"));
            Assert.AreEqual(ApeState.Air, Ape.State, "A hold that is gone lets go at once");
            Assert.Less(change.magnitude, jibSpeed.magnitude * 0.5f, "Its own speed, once");
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground && Ape.StateTime > 0.2f, 5f);
            Assert.AreEqual(ApeState.Ground, Ape.State, "It gets out of the water without the davit: " + stage.Where);
        }

        [UnityTest]
        public IEnumerator TheLineWorksWithASwayingDavit()
        {
            yield return stage.Load();
            yield return stage.Sway("Structures/MarinaDavit_1", Vector3.zero, 6f, 5f);
            yield return stage.Stand(-1f, MarinaStage.DeckTop, -6.8f, MarinaStage.East);
            yield return ToTheBeam(false);
            yield return ClimbStage.Wait(1f);
            stage.Look(MarinaStage.West);
            yield return BackOverTheGap();
        }

        /// <summary>From the pier onto the floating dock: on hands and feet, and no tumble.</summary>
        [UnityTest]
        public IEnumerator TheLandingOnTheLowDockIsLow()
        {
            yield return stage.Load();
            yield return stage.Stand(1.5f, MarinaStage.DeckTop, -11.4f, MarinaStage.South);
            Ape.ExternalMove = MarinaStage.South;
            yield return ClimbStage.Until(() => stage.Here.z < -12.3f, 2f);
            Ape.PressTraverse();
            yield return stage.Land(1.5f, -15.9f);
            Assert.AreEqual(MarinaStage.DockTop, stage.Here.y, 0.2f, stage.Where);
            Assert.IsTrue(Ape.LandedHard, "The landing is hard enough for the low pose");
        }

        [UnityTest]
        public IEnumerator ASmallThingComesAlong()
        {
            yield return stage.Load();
            PropItem banana = stage.Game.Level.Props.First(p => p.name.StartsWith("Banana"));
            banana.Body.position = stage.At(1.6f, MarinaStage.DeckTop + 0.05f, -5.9f);
            banana.Body.linearVelocity = Vector3.zero;
            yield return stage.Stand(1.6f, MarinaStage.DeckTop, -6.6f, MarinaStage.North);
            yield return ClimbStage.Until(() => Ape.NearProp == banana, 1.5f);
            Ape.PressInteract();
            yield return ClimbStage.Until(() => Ape.Carried == banana, 1.5f);
            Assert.AreEqual(banana, Ape.Carried);
            stage.Look(MarinaStage.East);
            yield return ToTheBeam(false);
            yield return UpOnTheRoof();
            Assert.AreEqual(banana, Ape.Carried, "Still in its hand on the roof");
        }

        /// <summary>The view along the whole way never cuts into something and never loses the orangutan for long.</summary>
        [UnityTest]
        public IEnumerator TheCameraSeesTheWholeLine()
        {
            yield return stage.Load();
            CameraProbe probe = new GameObject("Probe").AddComponent<CameraProbe>();
            probe.Game = stage.Game;
            yield return UpFromTheDock();
            stage.Look(MarinaStage.East);
            yield return ToTheBeam(false);
            yield return UpOnTheRoof();
            yield return stage.Stand(11.0f, MarinaStage.DeckTop, -8f, MarinaStage.West);
            yield return stage.Take(MarinaStage.West, MarinaStage.Beam);
            yield return BackOverTheGap();
            Debug.Log("[Marina] camera: " + probe.Clips + " frames cut into something, " + probe.BodyLost + " without a view, longest " + probe.LongestLost.ToString("0.00") + " s, closest " + probe.Closest.ToString("0.0") + " m; first "
                + probe.FirstClip + " / " + probe.FirstLost);
            Assert.AreEqual(0, probe.Clips, probe.FirstClip);
            Assert.Less(probe.LongestLost, 0.3f, probe.FirstLost);
        }

        [UnityTest]
        public IEnumerator TheLampsComeOnAtNight()
        {
            yield return stage.Load();
            TownLamp[] lamps = stage.Marina.GetComponentsInChildren<TownLamp>();
            Assert.AreEqual(3, lamps.Length, "Two in the shed, one on the pier");
            yield return stage.Stand(10.8f, MarinaStage.DeckTop, -8f, MarinaStage.East);
            stage.Game.Day.Hold(12f);
            yield return ClimbStage.Wait(0.5f);
            float byDay = lamps.Where(l => l.Bulb.enabled).Sum(l => l.Bulb.intensity);
            stage.Game.Day.Hold(20f);
            yield return ClimbStage.Wait(0.5f);
            Assert.IsTrue(lamps.All(l => l.Bulb.enabled), "All lamps are on at 20:00");
            Assert.Greater(lamps.Sum(l => l.Bulb.intensity), byDay * 1.8f);
        }

        [UnityTest]
        public IEnumerator NoReferenceIsEmpty()
        {
            yield return stage.Load();
            List<string> empty = new List<string>();
            foreach (MonoBehaviour c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                if (c == null || c.GetType().Namespace != "OrangutanSandbox")
                {
                    continue;
                }
                foreach (FieldInfo f in c.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                {
                    if (!System.Attribute.IsDefined(f, typeof(SerializeField)) || System.Attribute.IsDefined(f, typeof(OptionalReferenceAttribute)))
                    {
                        continue;
                    }
                    object v = f.GetValue(c);
                    if (typeof(Object).IsAssignableFrom(f.FieldType) ? (Object)v == null : v is Object[] many && many.Any(o => o == null))
                    {
                        empty.Add(c.name + "." + c.GetType().Name + "." + f.Name);
                    }
                }
            }
            foreach (Renderer r in stage.Marina.GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterials.Any(m => m == null) || r is MeshRenderer && r.GetComponent<MeshFilter>().sharedMesh == null)
                {
                    empty.Add(r.name + ": mesh or material");
                }
            }
            Assert.IsEmpty(empty, string.Join("\n", empty));
            Assert.AreEqual(2, stage.Marina.GetComponentsInChildren<Grip>().Count(g => g.IsSpan));
        }

        // ------------------------------------------------------------------ parts of the line
        private IEnumerator UpFromTheDock()
        {
            yield return stage.Stand(-5.8f, 0.14f, 0.9f, MarinaStage.South);
            yield return stage.Go(-5.8f, -7f, 5f);
            Assert.AreEqual(MarinaStage.DockTop, stage.Here.y, 0.15f, "Down the gangway: " + stage.Where);
            yield return stage.Go(-5.0f, -8f, 3f, 0.25f);
            yield return stage.Climb(MarinaStage.East, OnTheDeck, 7f);
            Assert.Greater(stage.Here.x, -4.1f, "On the pier: " + stage.Where);
        }

        private IEnumerator ToTheBeam(bool atARun)
        {
            if (atARun)
            {
                yield return stage.Go(-2.6f, -6.8f, 3f);
            }
            else
            {
                yield return stage.Go(1.8f, -6.8f, 3f);
                yield return ClimbStage.Wait(0.3f);
            }
            yield return stage.Take(MarinaStage.East, MarinaStage.Jib);
            Vector3 took = Ape.HoldPoint;
            yield return stage.Leap(MarinaStage.East, 0.3f, MarinaStage.Beam);
            yield return stage.Holds(MarinaStage.Beam);
            Debug.Log("[Marina] davit to beam: from " + stage.Marina.InverseTransformPoint(took) + " to " + stage.Marina.InverseTransformPoint(Ape.HoldPoint));
        }

        private IEnumerator UpOnTheRoof()
        {
            Ape.ExternalMove = MarinaStage.East;
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.ClimbUp || Ape.StateTime > 1.5f, 2.5f);
            Debug.Log("[Marina] up from the beam: " + stage.Where);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground && stage.Here.y > OnTheRoof, 3f);
            Ape.ExternalMove = Vector3.zero;
            Assert.AreEqual(ApeState.Ground, Ape.State, "Up on the roof: " + stage.Where);
            Assert.Greater(stage.Here.y, OnTheRoof, stage.Where);
        }

        /// <summary>
        /// Back onto the pier, past the side of the davit. Straight along the jib a leap ends on top of it, because the way up from
        /// a hold counts the bar itself as something to stand on.
        /// </summary>
        private IEnumerator OffTheJib()
        {
            Vector3 way = new Vector3(-0.75f, 0f, 0.66f);
            stage.Look(way);                        // the view decides more than the stick which hold is next
            yield return stage.Leap(way, 0.3f);
            yield return stage.Land(0.2f, -5.8f);
            if (stage.Here.y > MarinaStage.DeckTop + 1f)
            {
                // the hand gives the body all the speed it has: at a run that carries it on top of the davit, and from there it walks off
                Debug.Log("[Marina] on top of the davit: " + stage.Where);
                yield return stage.Go(0.2f, -5.8f, 5f);
            }
            Assert.AreEqual(MarinaStage.DeckTop, stage.Here.y, 0.15f, "On the pier: " + stage.Where);
        }

        private IEnumerator BackOverTheGap()
        {
            yield return stage.Leap(MarinaStage.West, 0.3f, MarinaStage.Jib);
            yield return stage.Holds(MarinaStage.Jib);
            yield return OffTheJib();
        }

        private IEnumerator DownToTheDockAndUp()
        {
            yield return stage.Go(-3.4f, -9.8f, 4f, 0.25f);
            Ape.ExternalMove = MarinaStage.West;
            yield return ClimbStage.Until(() => Ape.CanClimbDown || Ape.State != ApeState.Ground, 1.5f);
            Ape.PressDrop();
            Ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Until(() => Ape.State == ApeState.Climb, 1.5f);
            yield return ClimbStage.Until(() =>
            {
                if (Ape.State == ApeState.Climb)
                {
                    Ape.ExternalMove = Vector3.ProjectOnPlane(Ape.WallNormal, Vector3.up).normalized;
                }
                return Ape.State == ApeState.Ground;
            }, 6f);
            Assert.AreEqual(MarinaStage.DockTop, stage.Here.y, 0.2f, "Down on the dock: " + stage.Where);
            yield return stage.Go(-5.8f, -5f, 4f);
            yield return stage.Go(-5.8f, 0.9f, 4f);
            Assert.AreEqual(0.14f, stage.Here.y, 0.15f, "Up the gangway: " + stage.Where);
        }
    }
}
