#if UNITY_EDITOR
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The parts come out of the import as they were made in Blender: joints in the same places, no turn and no scale of their own.
    /// Poses are written on top of that, and clips made in Blender will rely on it.
    /// </summary>
    public sealed class RigRestTests
    {
        private const string Model = "Assets/Games/OrangutanSandbox/Resources/OrangutanSandbox/Models/Orangutan.fbx";

        // joints in Blender, metres, z up; the left side is at +x and it looks along -y (Art/OrangutanSandbox/osb_actors.py)
        private static readonly (string name, Vector3 joint)[] Parts =
        {
            ("Pelvis", new Vector3(0f, 0f, 0.46f)), ("Chest", new Vector3(0f, 0f, 0.63f)), ("Head", new Vector3(0f, 0f, 0.89f)),
            ("UpperArmL", new Vector3(0.245f, 0f, 0.8f)), ("ForearmL", new Vector3(0.245f, 0f, 0.5f)), ("HandL", new Vector3(0.245f, 0f, 0.19f)),
            ("UpperArmR", new Vector3(-0.245f, 0f, 0.8f)), ("ForearmR", new Vector3(-0.245f, 0f, 0.5f)), ("HandR", new Vector3(-0.245f, 0f, 0.19f)),
            ("ThighL", new Vector3(0.115f, 0f, 0.45f)), ("ShinL", new Vector3(0.115f, 0f, 0.245f)), ("FootL", new Vector3(0.115f, 0f, 0.085f)),
            ("ThighR", new Vector3(-0.115f, 0f, 0.45f)), ("ShinR", new Vector3(-0.115f, 0f, 0.245f)), ("FootR", new Vector3(-0.115f, 0f, 0.085f)),
            ("HeadSocket", new Vector3(0f, -0.03f, 1.055f)),
        };

        [Test]
        public void ThePartsRestAsTheyDidInBlender()
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            Assert.IsNotNull(model, Model);
            Matrix4x4 toRoot = model.transform.worldToLocalMatrix;
            var log = new StringBuilder("[Rig] part, joint (m), turn (degrees), scale, box of the mesh in Unity axes\n");
            var wrong = new StringBuilder();
            foreach ((string name, Vector3 joint) in Parts)
            {
                Transform part = System.Array.Find(model.GetComponentsInChildren<Transform>(true), t => t.name == name);
                Assert.IsNotNull(part, name);
                Matrix4x4 at = toRoot * part.localToWorldMatrix;
                Vector3 place = at.GetPosition(), scale = at.lossyScale, wanted = new Vector3(-joint.x, joint.z, -joint.y);
                MeshFilter mesh = part.GetComponent<MeshFilter>();
                log.AppendLine(name + ";" + place.ToString("F4") + ";" + at.rotation.eulerAngles.ToString("F3") + ";" + scale.ToString("F4") + ";"
                    + (mesh == null ? "" : mesh.sharedMesh.bounds.min.ToString("F4") + ";" + mesh.sharedMesh.bounds.max.ToString("F4")));
                if ((place - wanted).magnitude > 0.0005f || (scale - Vector3.one).magnitude > 0.001f)
                {
                    wrong.AppendLine(name + " at " + place.ToString("F4") + ", expected " + wanted.ToString("F4") + ", scale " + scale.ToString("F4"));
                }
            }
            Debug.Log(log.ToString());
            Assert.IsEmpty(wrong.ToString());
        }
    }
}
#endif
