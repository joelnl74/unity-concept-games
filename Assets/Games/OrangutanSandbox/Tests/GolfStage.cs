using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The golf course and a player in it, in its own test scene or in the town. Places are the same in both.
    /// The cart path runs from the fork in the south past the shelter to the north; the loop of the cart runs the other way, down through the bend.
    /// </summary>
    public sealed class GolfStage
    {
        public const string ScenePath = "Assets/Games/OrangutanSandbox/Scenes/GolfCourse.unity";
        public const string TownPath = "Assets/Games/OrangutanSandbox/OrangutanSandbox.unity";

        /// <summary>Along the path at the shelter, and from the shelter over the path to the bank.</summary>
        public static readonly Vector3 North = new Vector3(-0.2425f, 0f, 0.970f), West = new Vector3(-0.970f, 0f, -0.2425f);

        public GolfStage(bool isInTown = false) => IsInTown = isInTown;

        /// <summary>In the scene of the game, or alone in the scene it was built in.</summary>
        public bool IsInTown { get; }
        public SandboxGame Game { get; private set; }
        public OrangutanController Ape { get; private set; }
        public GolfCart Cart { get; private set; }
        public Transform Line { get; private set; }
        /// <summary>The loop of the golf course, which the prefab brings along.</summary>
        public LoopPath Path { get; private set; }

        public string Where => Ape.State + " at " + Ape.transform.position.ToString("0.00") + ", offer " + Ape.Offer + ", target " + (Ape.Target != null ? NameOf(Ape.Target) : "none") + (Ape.CartTargeted ? " and the cart" : "");

        public static string NameOf(Grip hold) => hold.transform.parent.name;

        public IEnumerator Load(int fps = 60)
        {
            Random.InitState(7);
            Time.captureFramerate = fps;
            EditorSceneManager.LoadSceneInPlayMode(IsInTown ? TownPath : ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            Game = SandboxGame.Instance;
            Line = Game.Level.transform.Find("GolfLine");
            Path = Line.GetComponentInChildren<LoopPath>();
            Ape = Game.Ape;
            Cart = Game.Cart;
            Ape.ExternalInput = true;
            yield return ClimbStage.Wait(0.3f);
        }

        public Grip Hold(string name) => Line.Find(name).GetComponentInChildren<Grip>();

        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        public static Vector3 Towards(Vector3 from, Vector3 to) => Flat(to - from).normalized;

        /// <summary>Where the ground is there. Looks down from a height, below which roofs and boughs do not count.</summary>
        public static Vector3 Ground(float x, float z, float from = 40f)
        {
            Assert.IsTrue(Physics.Raycast(new Vector3(x, from, z), Vector3.down, out RaycastHit hit, 60f, Layers.World, QueryTriggerInteraction.Ignore), "No ground at " + x + ", " + z);
            return hit.point;
        }

        /// <summary>Puts it on its feet there, with the camera behind it.</summary>
        public IEnumerator Stand(Vector3 at, Vector3 ahead)
        {
            Ape.ExternalMove = Vector3.zero;
            Ape.Teleport(at + Vector3.up * 0.05f);
            Look(ahead);
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground && Ape.GroundedTime > 0.15f, 2f);
            Assert.AreEqual(ApeState.Ground, Ape.State, Where);
        }

        public void Look(Vector3 ahead)
        {
            Game.Cam.Yaw = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
            Game.Cam.Pitch = 8f;
            Game.Cam.Snap();
        }

        /// <summary>Walks or runs in a straight line until it is there, measured over the ground.</summary>
        public IEnumerator Go(float x, float z, float seconds, float near = 0.4f, float pace = 1f)
        {
            Vector3 there = new Vector3(x, 0f, z);
            yield return ClimbStage.Until(() =>
            {
                Vector3 to = Flat(there - Ape.transform.position);
                Ape.ExternalMove = to.magnitude > near ? to.normalized * pace : Vector3.zero;
                return to.magnitude <= near && Ape.OnFeet;
            }, seconds);
            Ape.ExternalMove = Vector3.zero;
            Assert.LessOrEqual(Flat(there - Ape.transform.position).magnitude, near + 0.3f, "On the way to " + x + ", " + z + ": " + Where);
        }

        /// <summary>Presses once this hold is what the ring marks, and waits until it hangs there.</summary>
        public IEnumerator Take(string name, Vector3 way, float seconds = 2f)
        {
            Ape.ExternalMove = way;
            yield return Press(name, () => true, seconds);
            yield return Holds(name);
        }

        /// <summary>
        /// Presses in the frame in which the ring marks this hold. The stick of a test counts from the next physics step on, that of a player
        /// at once. In between he runs on as before, and a frame after the look the ring may already be on the next hold.
        /// </summary>
        private IEnumerator Press(string name, System.Func<bool> isTime, float seconds)
        {
            bool isPressed = false;
            yield return ClimbStage.Until(() =>
            {
                if (Ape.Target != null && NameOf(Ape.Target) == name && isTime())
                {
                    Ape.PressTraverse();
                    isPressed = true;
                }
                return isPressed;
            }, seconds);
            Assert.IsTrue(isPressed, name + " is not offered: " + Where);
        }

        public IEnumerator Holds(string name)
        {
            yield return ClimbStage.Until(() => Ape.State == ApeState.Swing && NameOf(Ape.Hold) == name, 1.8f);
            Assert.AreEqual(ApeState.Swing, Ape.State, "Did not reach " + name + ": " + Where);
            Assert.AreEqual(name, NameOf(Ape.Hold), Where);
        }

        /// <summary>Swings towards the next hold and lets go in front, as a player does, once the ring is on it and not on the cart below.</summary>
        public IEnumerator Swing(string name, float ahead = 0.35f)
        {
            Vector3 way = Towards(Ape.Centre, Hold(name).Position);
            Look(way);
            Ape.ExternalMove = way;
            yield return Press(name, () => Ape.StateTime > 0.15f && !Ape.CartTargeted && Vector3.Dot(Ape.Centre - Ape.HoldPoint, way) > ahead && Vector3.Dot(Ape.Velocity, way) > 0f, 5f);
            yield return Holds(name);
        }

        /// <summary>Climbs what is in front of it until it stands on top, higher than that.</summary>
        public IEnumerator Climb(Vector3 towards, float top, float seconds)
        {
            Ape.ExternalMove = towards;
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.Climb, 2f);
            Assert.AreEqual(TraverseOffer.Climb, Ape.Offer, "Nothing to climb: " + Where);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Climb || Ape.State == ApeState.Mantle, 0.5f);
            yield return ClimbStage.Up(Ape, () => Ape.State == ApeState.Ground && Ape.transform.position.y > top, seconds);
            Ape.ExternalMove = Vector3.zero;
            Assert.AreEqual(ApeState.Ground, Ape.State, Where);
            Assert.Greater(Ape.transform.position.y, top, Where);
        }

        public IEnumerator Feet(float seconds = 4f)
        {
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground && Ape.StateTime > 0.1f, seconds);
            Assert.AreEqual(ApeState.Ground, Ape.State, "Not back on its feet: " + Where);
        }

        // ------------------------------------------------------------------ cart
        /// <summary>Takes the cart to the far side of the course, so that nothing here depends on it.</summary>
        public void NoCart()
        {
            LoopPath loop = Path;
            float s = loop.Closest(new Vector3(-189f, 0f, 14f), out _);
            Cart.Place(loop.At(s) + Vector3.up * 0.3f, Quaternion.LookRotation(loop.At(s + 1f) - loop.At(s)));
        }

        /// <summary>The cart on the path near there, with the orangutan at the wheel, heading north or south.</summary>
        public IEnumerator Drive(Vector3 from, bool north, float speed)
        {
            LoopPath loop = Path;
            float s = loop.Closest(from, out _);
            Vector3 way = (loop.At(s + 0.5f) - loop.At(s - 0.5f)).normalized * (north ? -1f : 1f);
            Cart.Place(loop.At(s) + Vector3.up * 0.3f, Quaternion.LookRotation(way));
            Ape.Teleport(Cart.SeatPosition + Vector3.up * 1.2f);
            yield return ClimbStage.Until(() => Ape.State == ApeState.Cart, 2f);
            Assert.AreEqual(ApeState.Cart, Ape.State, "Could not get into the cart");
            Cart.Body.linearVelocity = way * speed;
        }

        /// <summary>One frame at the wheel along the middle of the path, holding that speed.</summary>
        public void Steer(bool north, float speed)
        {
            LoopPath loop = Path;
            float s = loop.Closest(Cart.transform.position, out _);
            Vector3 to = Cart.transform.InverseTransformPoint(loop.At(s + (north ? -1f : 1f) * (3f + Cart.Speed * 0.4f)));
            Cart.Drive(Mathf.Clamp((speed - Cart.Speed) * 1.5f, -0.6f, 1f), Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg / 20f, -1f, 1f), false);
        }

        /// <summary>How far the cart is past a point of the path, in the direction it drives.</summary>
        public float Past(Vector3 point) => Vector3.Dot(Cart.transform.position - point, Flat(Cart.transform.forward).normalized);
    }
}
