using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace OrangutanSandbox.Tests
{
    /// <summary>The game with the orangutan on an empty floor far from the town, and walls, trunks and boxes to try things on.</summary>
    public sealed class ClimbStage
    {
        public static readonly Vector3 Far = new Vector3(600f, 20f, 600f);

        private const string CoursePath = "Assets/Games/OrangutanSandbox/Prefabs/Testing/TraversalCourse.prefab";

        private readonly List<GameObject> made = new List<GameObject>();

        public SandboxGame Game { get; private set; }
        public OrangutanController Ape { get; private set; }
        public OrangutanPose Pose { get; private set; }

        public void CleanUp()
        {
            Time.captureFramerate = 0;
            foreach (GameObject thing in made)
            {
                if (thing != null)
                {
                    Object.DestroyImmediate(thing);
                }
            }
            made.Clear();
        }

        public IEnumerator Load(int fps = 60)
        {
            Time.captureFramerate = fps;
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            Game = SandboxGame.Instance;
            Game.Level.Area.enabled = false;        // it would fetch the orangutan back
            Ape = Game.Ape;
            Ape.ExternalInput = true;
            Pose = Ape.GetComponent<OrangutanPose>();
            Box("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(120f, 1f, 120f));
            yield return Stand(Vector3.zero, 0f);
        }

        /// <summary>Puts it on the floor at a place seen from the middle of the stage, facing yaw.</summary>
        public IEnumerator Stand(Vector3 at, float yaw)
        {
            Ape.ExternalMove = Vector3.zero;
            Ape.Teleport(Far + at + Vector3.up * 0.05f);
            typeof(OrangutanController).GetProperty(nameof(OrangutanController.Facing)).SetValue(Ape, yaw);
            Game.Cam.Yaw = yaw;
            Game.Cam.Pitch = 5f;
            yield return Until(() => Ape.State == ApeState.Ground && Ape.GroundedTime > 0.1f, 2f);
            Assert.AreEqual(ApeState.Ground, Ape.State, "It has to stand first");
        }

        public GameObject Thing(string name, Vector3 at, Transform parent = null)
        {
            GameObject thing = new GameObject(name);
            thing.transform.SetParent(parent, false);
            thing.transform.position = Far + at;
            made.Add(thing);
            return thing;
        }

        public GameObject Box(string name, Vector3 at, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetPositionAndRotation(Far + at, Quaternion.identity);
            box.transform.localScale = size;
            made.Add(box);
            return box;
        }

        public GameObject Post(string name, Vector3 foot, float height, float radius)
        {
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = name;
            post.transform.position = Far + foot + Vector3.up * (height * 0.5f);
            post.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            made.Add(post);
            return post;
        }

        public Grip Hold(string name, Vector3 at, GripActions actions = GripActions.Hang | GripActions.Swing)
        {
            Grip grip = Thing(name, at, Game.Level.transform).AddComponent<Grip>();
            Set(grip, ("actions", actions));
            return grip;
        }

        /// <summary>The course from the traversal kit, with its walls, trunk, rails and bench.</summary>
        public GameObject Course()
        {
            GameObject course = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CoursePath), Far, Quaternion.identity, Game.Level.transform);
            made.Add(course);
            Game.Level.Collect();
            Physics.SyncTransforms();
            return course;
        }

        public static void Support(GameObject thing, string id, SupportMotion motion)
        {
            thing.SetActive(false);         // as in a saved scene: the fields are there before it wakes up
            Set(thing.AddComponent<ContactSupport>(), ("placementId", id), ("motion", motion));
            thing.SetActive(true);
        }

        public static void Set(Object on, params (string field, object value)[] fields)
        {
            SerializedObject edit = new SerializedObject(on);
            foreach ((string field, object value) in fields)
            {
                SerializedProperty p = edit.FindProperty(field);
                Assert.IsNotNull(p, on.GetType().Name + " has no field " + field);
                switch (value)
                {
                    case Vector3 v: p.vector3Value = v; break;
                    case bool b: p.boolValue = b; break;
                    case string s: p.stringValue = s; break;
                    case float f: p.floatValue = f; break;
                    default: p.intValue = Convert.ToInt32(value); break;
                }
            }
            edit.ApplyModifiedPropertiesWithoutUndo();
        }

        public static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (!done() && Time.time < end)
            {
                yield return null;
            }
        }

        /// <summary>The stick held up while it climbs, whichever way the wall turns it.</summary>
        public static IEnumerator Up(OrangutanController ape, Func<bool> done, float seconds)
        {
            yield return Until(() =>
            {
                if (ape.State == ApeState.Climb)
                {
                    ape.ExternalMove = Vector3.ProjectOnPlane(-ape.WallNormal, Vector3.up).normalized;
                }
                return done();
            }, seconds);
        }

        public static IEnumerator Wait(float seconds) => Until(() => false, seconds);

        /// <summary>A picture from beside and behind it: right, up and back from the middle of its body.</summary>
        public void Picture(string name, Vector3 from, float fov = 38f, bool hud = false)
        {
            if (!StyleCapture.Active)
            {
                return;
            }
            Quaternion turn = Quaternion.Euler(0f, Ape.Facing, 0f);
            StyleCapture.Frame(Ape.Centre + turn * new Vector3(from.x, from.y, -from.z), Ape.Centre + Vector3.up * 0.1f, fov);
            StyleCapture.Shot(name, 960, 720, hud);
            StyleCapture.Release();
        }
    }
}
