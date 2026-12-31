using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Writes down every part of the orangutan in every frame, after its pose and before it is drawn. The numbers are looked at
    /// afterwards, outside Unity, so one run answers many questions.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public sealed class MotionProbe : MonoBehaviour
    {
        public static readonly string[] Names =
        {
            "Pelvis", "Chest", "Head", "UpperArmL", "UpperArmR", "ForearmL", "ForearmR", "HandL", "HandR", "ThighL", "ThighR", "ShinL", "ShinR", "FootL", "FootR",
        };

        private const string PrefabPath = "Assets/Games/OrangutanSandbox/Prefabs/Orangutan.prefab";

        private readonly List<float> numbers = new List<float>();
        private OrangutanPose pose;
        private OrangutanController ape;
        private Transform model;
        private Transform[] parts;
        private Quaternion[] rest;

        /// <summary>After every frame is posed. A test that goes on after "yield return null" sees the next physics step already, but not its pose.</summary>
        public event System.Action Drawn;

        /// <summary>Frames written down since the last Begin.</summary>
        public int Frame { get; private set; }

        public static MotionProbe On(OrangutanController ape)
        {
            var probe = ape.gameObject.AddComponent<MotionProbe>();
            probe.ape = ape;
            probe.pose = ape.GetComponent<OrangutanPose>();
            probe.model = ModelOf(probe.pose);
            probe.parts = Find(probe.model);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Transform still = ModelOf(prefab.GetComponent<OrangutanPose>());
            probe.rest = Find(still).Select(part => Quaternion.Inverse(still.rotation) * part.rotation).ToArray();
            return probe;
        }

        private static Transform ModelOf(OrangutanPose pose) => (Transform)new SerializedObject(pose).FindProperty("model").objectReferenceValue;

        private static Transform[] Find(Transform model)
        {
            Transform[] all = model.GetComponentsInChildren<Transform>(true);
            return Names.Select(name => all.First(part => part.name == name)).ToArray();
        }

        public void Begin()
        {
            numbers.Clear();
            Frame = 0;
        }

        /// <summary>Turn of a part since the rest pose, in the space of the model. At rest arms and legs hang straight down.</summary>
        public Quaternion Turn(int part) => Quaternion.Inverse(model.rotation) * parts[part].rotation * Quaternion.Inverse(rest[part]);

        public Vector3 Place(int part) => parts[part].position;

        /// <summary>Turn of a part in the world.</summary>
        public Quaternion World(int part) => parts[part].rotation;

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f)
            {
                return;
            }
            Frame++;
            Add(Time.time);
            Add(Time.deltaTime);
            Add((float)ape.State);
            Add((float)pose.Act);
            Add(pose.DrinkInHand != null ? pose.Drinking.Lift : 0f);
            Add(ape.Facing);
            Add(transform.position);
            Add(model.rotation);
            Add(pose.Visual.localScale);
            Add(pose.StridePhase);
            for (int i = 0; i < parts.Length; i++)
            {
                Add(Turn(i));
                Add(parts[i].position);
            }
            for (int n = 0; n < 4; n++)
            {
                LimbState limb = pose.Read((Limb)n);
                Add(limb.IsPlanted ? 1f : 0f);
                Add(limb.Weight);
                Add(limb.Extension);
                Add(limb.Target);
                Add(limb.Drawn);
            }
            Drawn?.Invoke();
        }

        /// <summary>One file per move: a line of names, then one line of numbers per frame.</summary>
        public void Save(string file)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            using var stream = new BinaryWriter(File.Create(file));
            stream.Write(Frame == 0 ? 0 : numbers.Count / Frame);
            foreach (float number in numbers)
            {
                stream.Write(number);
            }
        }

        private void Add(float number) => numbers.Add(number);

        private void Add(Vector3 v)
        {
            Add(v.x);
            Add(v.y);
            Add(v.z);
        }

        private void Add(Quaternion q)
        {
            Add(q.x);
            Add(q.y);
            Add(q.z);
            Add(q.w);
        }
    }
}
