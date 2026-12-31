using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The treehouse and a player in it, in its own test scene or in the town. Places are given from the middle of the trunk at the height of the
    /// home deck: x east, y up, z north.
    /// </summary>
    public sealed class TreehouseStage
    {
        public const string ScenePath = "Assets/Games/OrangutanSandbox/Scenes/TreehouseCourse.unity";

        /// <summary>What stands on the shelves and on the low deck has its feet here.</summary>
        public const float Low = -1.9f;

        public TreehouseStage(bool isInTown = false) => IsInTown = isInTown;

        /// <summary>In the scene of the game, or alone in the scene it was built in.</summary>
        public bool IsInTown { get; }
        public SandboxGame Game { get; private set; }
        public OrangutanController Ape { get; private set; }
        public Transform Tree { get; private set; }

        public Vector3 Here => Tree.InverseTransformPoint(Ape.transform.position);
        public string Where => Ape.State + " at " + Here.ToString("0.00") + ", offer " + Ape.Offer + ", hold " + (Ape.Hold != null ? Ape.Hold.Name : "none") + ", target " + (Ape.Target != null ? Ape.Target.Name : "none");

        /// <summary>Compass angle round the trunk, degrees: 0 east, 90 north.</summary>
        public float Round => Mathf.Repeat(Mathf.Atan2(Here.z, Here.x) * Mathf.Rad2Deg, 360f);

        public IEnumerator Load(int fps = 60)
        {
            UnityEngine.Random.InitState(7);
            Time.captureFramerate = fps;
            if (IsInTown)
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
            Tree = Game.Level.transform.Find("TreehouseLine");
            Ape = Game.Ape;
            Ape.ExternalInput = true;
            yield return ClimbStage.Wait(0.3f);
        }

        public Vector3 At(float x, float y, float z) => Tree.TransformPoint(new Vector3(x, y, z));

        public Vector3 At(Vector3 p) => Tree.TransformPoint(p);

        public static Vector3 Way(float x, float z) => new Vector3(x, 0f, z).normalized;

        public Grip Hold(string name) => Tree.GetComponentsInChildren<Grip>().First(g => g.Name == name);

        /// <summary>Puts it on its feet there, with the camera behind it.</summary>
        public IEnumerator Stand(float x, float y, float z, Vector3 ahead)
        {
            Ape.ExternalMove = Vector3.zero;
            Ape.Teleport(At(x, y + 0.08f, z));
            Look(ahead);
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground && Ape.GroundedTime > 0.15f, 2f);
            Assert.AreEqual(ApeState.Ground, Ape.State, Where);
            Assert.AreEqual(y, Here.y, 0.35f, "It does not stand where it was put: " + Where);
        }

        public void Look(Vector3 ahead)
        {
            Game.Cam.Yaw = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
            Game.Cam.Pitch = 8f;
            Game.Cam.Snap();
        }

        /// <summary>Walks in a straight line until it is there, measured over the floor.</summary>
        public IEnumerator Go(float x, float z, float seconds, float near = 0.35f, float pace = 1f)
        {
            yield return ClimbStage.Until(() =>
            {
                Vector3 to = new Vector3(x - Here.x, 0f, z - Here.z);
                Ape.ExternalMove = to.magnitude > near ? to.normalized * pace : Vector3.zero;
                return to.magnitude <= near && Ape.OnFeet;
            }, seconds);
            Ape.ExternalMove = Vector3.zero;
            Assert.LessOrEqual(new Vector2(x - Here.x, z - Here.z).magnitude, near + 0.3f, "On the way to " + x + ", " + z + ": " + Where);
        }

        /// <summary>From standing before a wall to standing on top of it.</summary>
        public IEnumerator Climb(Vector3 towards, float top, float seconds)
        {
            yield return OnTheWall(towards);
            yield return ClimbStage.Up(Ape, () => Ape.State == ApeState.Ground && Here.y > top, seconds);
            Ape.ExternalMove = Vector3.zero;
            Assert.AreEqual(ApeState.Ground, Ape.State, Where);
            Assert.Greater(Here.y, top, Where);
        }

        public IEnumerator OnTheWall(Vector3 towards)
        {
            Ape.ExternalMove = towards;
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.Climb, 2f);
            Assert.AreEqual(TraverseOffer.Climb, Ape.Offer, "Nothing to climb: " + Where);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Climb || Ape.State == ApeState.Mantle, 0.6f);
            Assert.IsTrue(Ape.State == ApeState.Climb || Ape.State == ApeState.Mantle, Where);
        }

        /// <summary>Takes that hold with the stick held that way.</summary>
        public IEnumerator Take(Vector3 way, string hold, float seconds = 1.5f)
        {
            Look(way);
            Ape.ExternalMove = way;
            yield return ClimbStage.Until(() => Ape.Target != null && Ape.Target.Name == hold, seconds);
            Assert.AreEqual(hold, Ape.Target != null ? Ape.Target.Name : "none", Where);
            Ape.PressTraverse();
            yield return Holds(hold);
        }

        public IEnumerator Holds(string hold)
        {
            yield return ClimbStage.Until(() => Ape.State == ApeState.Swing && Ape.Hold.Name == hold, 2f);
            Assert.AreEqual(ApeState.Swing, Ape.State, "Not on " + hold + ": " + Where);
            Assert.AreEqual(hold, Ape.Hold.Name, Where);
        }

        /// <summary>Swings and lets go at the front, when the body is that far ahead of the hands and the wanted hold is the target.</summary>
        public IEnumerator Leap(Vector3 way, float ahead, string next = null)
        {
            Look(way);
            Ape.ExternalMove = way;
            yield return ClimbStage.Until(() => Ape.StateTime > 0.12f && Vector3.Dot(Ape.Centre - Ape.HoldPoint, way) > ahead && Vector3.Dot(Ape.Velocity, way) > 0f
                && (next == null || Ape.Target != null && Ape.Target.Name == next), 6f);
            if (next != null)
            {
                Assert.AreEqual(next, Ape.Target != null ? Ape.Target.Name : "none", Where);
            }
            Ape.PressTraverse();
        }

        public Vector3 Towards(Vector3 place)
        {
            Vector3 to = Vector3.ProjectOnPlane(At(place) - Ape.Centre, Vector3.up);
            return to.normalized;
        }

        public IEnumerator Settled(float seconds = 3f)
        {
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground && Ape.GroundedTime > 0.2f, seconds);
            Assert.AreEqual(ApeState.Ground, Ape.State, Where);
        }
    }
}
