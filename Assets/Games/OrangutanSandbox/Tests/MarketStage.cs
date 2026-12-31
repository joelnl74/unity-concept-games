using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The supermarket and a player in it, in its own test scene or where it stands in the town. Places are given as seen from the middle of its front on the street:
    /// x along the street, y up, z into the building. The prefab itself faces the street with its forward side.
    /// </summary>
    public sealed class MarketStage
    {
        public const string ScenePath = "Assets/Games/OrangutanSandbox/Scenes/SupermarketCourse.unity";

        public SandboxGame Game { get; private set; }
        public OrangutanController Ape { get; private set; }
        public Transform Market { get; private set; }

        public Vector3 Here => Seen(Ape.transform.position);
        public string Where => Ape.State + " at " + Here.ToString("0.00") + ", offer " + Ape.Offer + ", target " + (Ape.Target != null ? Ape.Target.Name : "none");

        public IEnumerator Load(int fps = 60, bool isInTown = false)
        {
            UnityEngine.Random.InitState(7);
            Time.captureFramerate = fps;
            if (isInTown)
            {
                SceneManager.LoadScene("OrangutanSandbox");
            }
            else
            {
                EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            }
            yield return null;
            yield return null;
            Game = SandboxGame.Instance;
            Market = Game.Level.transform.Find("Supermarket");
            Ape = Game.Ape;
            Ape.ExternalInput = true;
            yield return ClimbStage.Wait(0.3f);
        }

        public Vector3 At(float x, float y, float z) => Market.TransformPoint(new Vector3(-x, y, -z));

        /// <summary>The other way round: a point of the world as seen from the street.</summary>
        public Vector3 Seen(Vector3 world)
        {
            Vector3 p = Market.InverseTransformPoint(world);
            return new Vector3(-p.x, p.y, -p.z);
        }

        public Vector3 Way(float x, float z) => Market.TransformDirection(new Vector3(-x, 0f, -z)).normalized;

        /// <summary>Puts it on its feet there, with the camera behind it.</summary>
        public IEnumerator Stand(float x, float y, float z, Vector3 ahead)
        {
            Ape.ExternalMove = Vector3.zero;
            Ape.Teleport(At(x, y + 0.05f, z));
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

        /// <summary>Walks or runs in a straight line until it is there, measured over the floor.</summary>
        public IEnumerator Go(float x, float z, float seconds, float near = 0.35f, float pace = 1f)
        {
            yield return ClimbStage.Until(() =>
            {
                Vector3 to = new Vector3(x - Here.x, 0f, z - Here.z);
                Ape.ExternalMove = to.magnitude > near ? Way(to.x, to.z) * pace : Vector3.zero;
                return to.magnitude <= near && Ape.OnFeet;
            }, seconds);
            Ape.ExternalMove = Vector3.zero;
            Assert.LessOrEqual(new Vector2(x - Here.x, z - Here.z).magnitude, near + 0.3f, "On the way to " + x + ", " + z + ": " + Where);
        }

        /// <summary>From standing before a wall to standing on top of it.</summary>
        public IEnumerator Climb(Vector3 towards, float top, float seconds)
        {
            Ape.ExternalMove = towards;
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.Climb, 2f);
            Assert.AreEqual(TraverseOffer.Climb, Ape.Offer, "Nothing to climb: " + Where);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Climb || Ape.State == ApeState.Mantle, 0.4f);
            yield return ClimbStage.Up(Ape, () => Ape.State == ApeState.Ground && Here.y > top, seconds);
            Ape.ExternalMove = Vector3.zero;
            Assert.AreEqual(ApeState.Ground, Ape.State, Where);
            Assert.Greater(Here.y, top, Where);
        }

        /// <summary>Runs to the edge of what it stands on and takes that bar.</summary>
        public IEnumerator Take(Vector3 way, string bar)
        {
            Look(way);
            Ape.ExternalMove = way;
            yield return ClimbStage.Until(() => Ape.Target != null && Ape.Target.transform.parent.name == bar, 1.5f);
            Assert.IsNotNull(Ape.Target, "No bar in reach: " + Where);
            Assert.AreEqual(bar, Ape.Target.transform.parent.name, Where);
            Ape.PressTraverse();
            yield return Holds(bar);
        }

        public IEnumerator Holds(string bar)
        {
            yield return ClimbStage.Until(() => Ape.State == ApeState.Swing && Ape.Hold.transform.parent.name == bar, 1.5f);
            Assert.AreEqual(ApeState.Swing, Ape.State, Where);
            Assert.AreEqual(bar, Ape.Hold.transform.parent.name, Where);
        }

        /// <summary>Lets go at the front of the swing, when the body is that far ahead of the hands.</summary>
        public IEnumerator Leap(Vector3 way, float ahead)
        {
            Ape.ExternalMove = way;
            yield return ClimbStage.Until(() => Ape.StateTime > 0.12f && Vector3.Dot(Ape.Centre - Ape.HoldPoint, way) > ahead && Vector3.Dot(Ape.Velocity, way) > 0f, 5f);
            Ape.PressTraverse();
        }

        /// <summary>Steers through the air to a place, the way a player does with the stick, until it stands.</summary>
        public IEnumerator Land(float x, float z)
        {
            yield return ClimbStage.Until(() =>
            {
                Vector3 to = At(x, 0f, z) - Ape.transform.position;
                Vector3 stop = Vector3.ProjectOnPlane(to, Vector3.up) - Vector3.ProjectOnPlane(Ape.Velocity, Vector3.up) * 0.35f;
                Ape.ExternalMove = Vector3.ClampMagnitude(stop, 1f);
                return Ape.State == ApeState.Ground && Ape.StateTime > 0.05f;
            }, 3f);
            Ape.ExternalMove = Vector3.zero;
            Assert.AreEqual(ApeState.Ground, Ape.State, Where);
        }
    }
}
