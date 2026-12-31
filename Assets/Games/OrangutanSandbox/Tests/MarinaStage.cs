using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The working pier and a player in it, in its own test scene or where it stands in the town. Places are given in the space of the Marina prefab: x along the quay
    /// to the east, y up from the ground of the town, z towards the town. The water begins at z 0.
    /// </summary>
    public sealed class MarinaStage
    {
        public const string ScenePath = "Assets/Games/OrangutanSandbox/Scenes/MarinaCourse.unity";
        public const string Jib = "Bar", Beam = "Beam";
        public const float DeckTop = 2f, DockTop = -0.63f;

        public static readonly Vector3 East = Vector3.right, West = Vector3.left, North = Vector3.forward, South = Vector3.back;

        public MarinaStage(bool isInTown = false) => IsInTown = isInTown;

        /// <summary>In the scene of the game, or alone in the scene it was built in.</summary>
        public bool IsInTown { get; }
        public SandboxGame Game { get; private set; }
        public OrangutanController Ape { get; private set; }
        public Transform Marina { get; private set; }

        public Vector3 Here => Marina.InverseTransformPoint(Ape.transform.position);
        public string Where => Ape.State + " at " + Here.ToString("0.00") + ", speed " + Ape.Velocity.magnitude.ToString("0.0") + ", offer " + Ape.Offer + ", target " + (Ape.Target != null ? Ape.Target.Name : "none");

        public IEnumerator Load(int fps = 60)
        {
            Random.InitState(7);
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
            Marina = Game.Level.transform.Find("Marina");
            Ape = Game.Ape;
            Ape.ExternalInput = true;
            yield return ClimbStage.Wait(0.3f);
        }

        public Vector3 At(float x, float y, float z) => Marina.TransformPoint(new Vector3(x, y, z));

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
        public IEnumerator Go(float x, float z, float seconds, float near = 0.35f, bool keepsRunning = false)
        {
            yield return ClimbStage.Until(() =>
            {
                Vector3 to = new Vector3(x - Here.x, 0f, z - Here.z);
                Ape.ExternalMove = to.magnitude > near ? to.normalized : keepsRunning ? Ape.ExternalMove : Vector3.zero;
                return to.magnitude <= near && Ape.OnFeet;
            }, seconds);
            if (!keepsRunning)
            {
                Ape.ExternalMove = Vector3.zero;
            }
            Assert.LessOrEqual(new Vector2(x - Here.x, z - Here.z).magnitude, near + 0.3f, "On the way to " + x + ", " + z + ": " + Where);
        }

        /// <summary>From standing before a wall to standing on top of it.</summary>
        public IEnumerator Climb(Vector3 towards, float top, float seconds)
        {
            Ape.ExternalMove = towards;
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.Climb, 2f);
            Assert.AreEqual(TraverseOffer.Climb, Ape.Offer, "Nothing to climb: " + Where);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Climb || Ape.State == ApeState.Mantle, 0.6f);
            yield return ClimbStage.Up(Ape, () => Ape.State == ApeState.Ground && Here.y > top, seconds);
            Ape.ExternalMove = Vector3.zero;
            Assert.AreEqual(ApeState.Ground, Ape.State, Where);
            Assert.Greater(Here.y, top, Where);
        }

        /// <summary>Goes on in this direction until that hold is offered, and takes it.</summary>
        public IEnumerator Take(Vector3 way, string hold, float seconds = 2f)
        {
            Ape.ExternalMove = way;
            yield return ClimbStage.Until(() => Ape.Target != null && Ape.Target.Name == hold && Ape.Target.transform.IsChildOf(Marina), seconds);
            Assert.IsNotNull(Ape.Target, "No hold in reach: " + Where);
            Assert.AreEqual(hold, Ape.Target.Name, Where);
            Ape.PressTraverse();
            yield return Holds(hold);
        }

        /// <summary>On the jib of the davit from the start, x from the middle of the pier.</summary>
        public void Hang(float x)
        {
            Ape.ExternalMove = Vector3.zero;
            Ape.HangFrom(Marina.Find("Structures/MarinaDavit_1/Bar").GetComponent<Grip>(), At(x, 5.1f, -8f));
        }

        /// <summary>Makes a piece of the pier go to and fro, the way the kit does it. Only for the test: in the module everything stands still.</summary>
        public IEnumerator Sway(string piece, Vector3 travel, float turnDegrees, float seconds)
        {
            GameObject thing = Marina.Find(piece).gameObject;
            thing.SetActive(false);
            Game.Level.Collect();
            yield return null;                      // its holds get another identity with the support, so they are registered anew
            Rigidbody body = thing.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            SerializedObject support = new SerializedObject(thing.AddComponent<ContactSupport>());
            support.FindProperty("placementId").stringValue = "marina_test_" + thing.name;
            support.FindProperty("motion").enumValueIndex = (int)SupportMotion.Rigidbody;
            support.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject platform = new SerializedObject(thing.AddComponent<MovingPlatform>());
            platform.FindProperty("travel").vector3Value = travel;
            platform.FindProperty("turnDegrees").floatValue = turnDegrees;
            platform.FindProperty("periodSeconds").floatValue = seconds;
            platform.ApplyModifiedPropertiesWithoutUndo();
            thing.SetActive(true);
            Game.Level.Collect();
            yield return null;
        }

        public IEnumerator Holds(string hold)
        {
            yield return ClimbStage.Until(() => Ape.State == ApeState.Swing && Ape.Hold.Name == hold, 2f);
            Assert.AreEqual(ApeState.Swing, Ape.State, "Not on " + hold + ": " + Where);
            Assert.AreEqual(hold, Ape.Hold.Name, Where);
        }

        /// <summary>Lets go at the front of the swing, when the body is that far ahead of the hands.</summary>
        public IEnumerator Leap(Vector3 way, float ahead, string next = null)
        {
            Ape.ExternalMove = way;
            yield return ClimbStage.Until(() => Ape.StateTime > 0.12f && Vector3.Dot(Ape.Centre - Ape.HoldPoint, way) > ahead && Vector3.Dot(Ape.Velocity, way) > 0f
                && (next == null || Ape.Target != null && Ape.Target.Name == next), 6f);
            if (next != null)
            {
                Assert.IsNotNull(Ape.Target, "Nothing to swing to: " + Where);
                Assert.AreEqual(next, Ape.Target.Name, Where);
            }
            Debug.Log("[Marina] leaps towards " + (Ape.Target != null ? Ape.Target.Name : "nothing") + ", way " + way + ": " + Where);
            Ape.PressTraverse();
        }

        /// <summary>Steers through the air to a place, the way a player does with the stick, until it stands.</summary>
        public IEnumerator Land(float x, float z, Vector3 turnTo = default)
        {
            yield return ClimbStage.Until(() =>
            {
                Vector3 to = At(x, 0f, z) - Ape.transform.position;
                Vector3 stop = Vector3.ProjectOnPlane(to, Vector3.up) - Vector3.ProjectOnPlane(Ape.Velocity, Vector3.up) * 0.35f;
                bool isNearlyDown = turnTo != Vector3.zero && Here.y < DockTop + 1.8f && Ape.Velocity.y < 0f;
                Ape.ExternalMove = isNearlyDown ? turnTo : Vector3.ClampMagnitude(stop, 1f);
                return Ape.State == ApeState.Ground && Ape.StateTime > 0.05f;
            }, 3f);
            Ape.ExternalMove = Vector3.zero;
            Assert.AreEqual(ApeState.Ground, Ape.State, Where);
        }
    }
}
