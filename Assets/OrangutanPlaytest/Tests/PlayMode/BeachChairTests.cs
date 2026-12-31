using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using OrangutanSandbox;
using OrangutanSandbox.Tests;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Orangutan.Playtest.Tests
{
    /// <summary>
    /// The orangutan in the beach chair beside the first screen: no part of it goes through chair, jetty or head at any moment of what
    /// it does, and it is all beside the card in every window. With OSB_SHOTS set to a folder it also saves pictures.
    /// </summary>
    public sealed class BeachChairTests
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const float InCloth = 0.02f, InWood = 0.01f, OffCloth = 0.015f, InHead = 0.01f;      // m
        private const float Step = 0.05f;              // s of the game for one frame
        private const int LookEvery = 4;               // frames
        private const int EveryPoint = 4;              // of a model is enough, they are close together
        private static readonly System.Type Runtime = typeof(VisualElement).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility");
        private static readonly (int width, int height)[] Windows = { (1920, 1080), (1280, 800), (2560, 1080), (3440, 1440) };
        private static readonly IdleAct[] Acts = { IdleAct.None, IdleAct.Drink, IdleAct.ScratchSide, IdleAct.Cheer, IdleAct.Wave };

        private readonly Dictionary<Mesh, Vector3[]> points = new Dictionary<Mesh, Vector3[]>();
        private OrangutanPose pose;
        private BeachChair chair;
        private DrinkCan can;
        private MeshFilter look, head;
        private List<MeshFace> cloth, wood, face;

        private static string Folder => System.Environment.GetEnvironmentVariable("OSB_SHOTS");

        [UnityTest]
        public IEnumerator NothingGoesThroughChairJettyOrHead()
        {
            yield return Load();
            var wrong = new List<string>();
            Time.captureDeltaTime = Step;
            try
            {
                foreach (IdleAct act in Acts)
                {
                    pose.Play(act);
                    int frames = 0;
                    var worst = new Dictionary<string, (float deep, float age)>();
                    float contact = 0f;
                    do
                    {
                        yield return null;
                        if (frames++ % LookEvery == 0)
                        {
                            Measure(worst, ref contact);
                        }
                    }
                    while (act == IdleAct.None ? frames < 80 : pose.Act == act && frames < 400);
                    Debug.Log("[Chair] " + act + ", " + frames + " frames: seat at most " + (contact * 1000f).ToString("0") + " mm off the cloth; "
                        + string.Join(", ", worst.OrderByDescending(w => w.Value.deep).Take(8).Select(w => w.Key + " " + (w.Value.deep * 1000f).ToString("0") + " mm at " + w.Value.age.ToString("0.0") + " s")));
                    Check(worst, "in the cloth", InCloth, act, wrong);
                    Check(worst, "in the wood", InWood, act, wrong);
                    Check(worst, "in the jetty", 0f, act, wrong);
                    Check(worst, "in the head", InHead, act, wrong);
                    if (contact > OffCloth)
                    {
                        wrong.Add(act + ": it floats " + (contact * 1000f).ToString("0") + " mm over the cloth");
                    }
                }
            }
            finally
            {
                Time.captureDeltaTime = 0f;
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [UnityTest]
        public IEnumerator AllOfItIsBesideTheCardInEveryWindow()
        {
            yield return Load();
            var wrong = new List<string>();
            foreach (var (width, height) in Windows)
            {
                yield return Wait(0.6f);
                yield return Shot("rest", width, height, wrong);
                yield return Until(IdleAct.Drink, 2.6f);
                yield return Shot("gulp", width, height, wrong);
                yield return Until(IdleAct.Cheer, 1.2f);
                yield return Shot("toast", width, height, wrong);
                pose.Play(IdleAct.None);
            }
            foreach (float age in new[] { 0.5f, 1.4f, 2.7f, 3.5f, 5f })
            {
                yield return Until(IdleAct.Drink, age);
                Near("gulp_near_" + age.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            Time.captureDeltaTime = 0f;       // also after a failure in the middle
            Time.timeScale = 1f;
            foreach (var manager in Object.FindObjectsByType<Unity.Netcode.NetworkManager>(FindObjectsInactive.Include))
            {
                Object.Destroy(manager.gameObject);
            }
            yield return SceneManager.LoadSceneAsync("Hub");
        }

        // ------------------------------------------------------------------ setting up
        private IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("OrangutanPlaytest");
            yield return null;
            yield return null;
            pose = Object.FindObjectsByType<OrangutanPose>(FindObjectsInactive.Exclude).Single(p => p.IsLounging);
            pose.GetComponent<MenuOrangutan>().enabled = false;       // it does only what the test says
            chair = Object.FindAnyObjectByType<BeachChair>();
            can = pose.CarryHand.GetComponentInChildren<DrinkCan>();
            look = chair.GetComponentInChildren<MeshFilter>();
            Mesh mesh = look.sharedMesh;
            Material[] materials = look.GetComponent<Renderer>().sharedMaterials;
            Vector3[] at = mesh.vertices;
            cloth = new List<MeshFace>();
            wood = new List<MeshFace>();
            for (int part = 0; part < mesh.subMeshCount; part++)
            {
                bool isCloth = materials[part].name.Contains("Cloth");
                int[] corners = mesh.GetTriangles(part);
                for (int i = 0; i < corners.Length; i += 3)
                {
                    var one = new MeshFace(at[corners[i]], at[corners[i + 1]], at[corners[i + 2]]);
                    if (!isCloth)
                    {
                        wood.Add(one);
                    }
                    else if (one.Normal.y > 0.3f && one.Normal.z > -0.2f)      // the side it lies on, not the back of the top bar
                    {
                        cloth.Add(one);
                    }
                }
            }
            head = Part("Head");
            face = MeshFace.Of(head.sharedMesh);
            Vector3 lips = head.transform.InverseTransformPoint(pose.Mouth);
            Assert.Less(MeshFace.Nearest(face, lips), 0.015f, "the lips of the pose are not on the face, m");
            Assert.That(MeshFace.Depth(face, lips + Vector3.back * 0.02f), Is.InRange(0.01f, 0.021f), "the measuring is blind: 2 cm behind the lips is inside the head");
            Assert.AreEqual(0f, MeshFace.Depth(face, lips + Vector3.forward * 0.03f), "the measuring is wrong: in front of the lips is outside the head");
            Assert.IsNotEmpty(cloth);
            Assert.IsNotEmpty(wood);
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float end = Time.time + seconds; Time.time < end;)
            {
                yield return null;
            }
        }

        private IEnumerator Until(IdleAct act, float age)
        {
            pose.Play(act);
            while (pose.Act == act && pose.ActAge < age)
            {
                yield return null;
            }
        }

        private MeshFilter Part(string name) => Shown().First(p => p.name == name);

        private IEnumerable<MeshFilter> Shown() => pose.GetComponentsInChildren<MeshFilter>().Where(m => m.TryGetComponent(out Renderer r) && r.enabled);

        private Vector3[] PointsOf(Mesh mesh)
        {
            if (!points.TryGetValue(mesh, out Vector3[] at))
            {
                points[mesh] = at = mesh.vertices;
            }
            return at;
        }

        // ------------------------------------------------------------------ measuring
        private void Measure(Dictionary<string, (float deep, float age)> worst, ref float contact)
        {
            Bounds skull = head.GetComponent<Renderer>().bounds;
            Matrix4x4 toHead = head.transform.worldToLocalMatrix;
            float seat = float.MaxValue;
            foreach (MeshFilter part in Shown())
            {
                bool isArm = part.name.StartsWith("Hand") || part.name.StartsWith("Forearm") || part.name == can.Look.name;
                Matrix4x4 toWorld = part.transform.localToWorldMatrix, toChair = look.transform.worldToLocalMatrix * toWorld;
                Vector3[] all = PointsOf(part.sharedMesh);
                for (int i = 0; i < all.Length; i += EveryPoint)
                {
                    Vector3 p = toChair.MultiplyPoint3x4(all[i]), world = toWorld.MultiplyPoint3x4(all[i]);
                    Note(worst, part.name + " in the jetty", -world.y);
                    if (isArm && skull.Contains(world))
                    {
                        Note(worst, part.name + " in the head", MeshFace.Depth(face, toHead.MultiplyPoint3x4(world)));
                    }
                    if (Mathf.Abs(p.x) > 0.42f || p.z > 0.8f || p.z < -0.7f || p.y > 0.95f)
                    {
                        continue;
                    }
                    float over = OverCloth(p);
                    Note(worst, part.name + " in the cloth", -over);
                    if (part.name == "Pelvis")
                    {
                        seat = Mathf.Min(seat, Mathf.Max(0f, over));
                    }
                    Note(worst, part.name + " in the wood", MeshFace.DepthInClosed(wood, p));
                }
            }
            contact = Mathf.Max(contact, seat);
        }

        /// <summary>How far a point is in front of the cloth it lies on, below 0 behind it, m. Far away counts as in front.</summary>
        private float OverCloth(Vector3 p)
        {
            float near = 0.2f, over = 0.2f;
            foreach (MeshFace side in cloth)
            {
                float d = side.IsNear(p, 0.2f) ? Vector3.Dot(p - side.A, side.Normal) : 1f;
                if (Mathf.Abs(d) < near && side.Holds(p - side.Normal * d))
                {
                    near = Mathf.Abs(d);
                    over = d;
                }
            }
            return over;
        }

        private void Note(Dictionary<string, (float deep, float age)> worst, string what, float deep)
        {
            if (deep > 0.001f && (!worst.TryGetValue(what, out var before) || deep > before.deep))
            {
                worst[what] = (deep, pose.ActAge);
            }
        }

        private static void Check(Dictionary<string, (float deep, float age)> worst, string where, float most, IdleAct act, List<string> wrong)
        {
            wrong.AddRange(worst.Where(w => w.Key.EndsWith(where) && w.Value.deep > most)
                .Select(w => act + ": " + w.Key + " " + (w.Value.deep * 1000f).ToString("0") + " mm after " + w.Value.age.ToString("0.0") + " s"));
        }

        // ------------------------------------------------------------------ the picture
        /// <summary>Stops the time, gives card and camera this size, and looks whether anything of it is behind the card or outside.</summary>
        private IEnumerator Shot(string name, int width, int height, List<string> wrong)
        {
            var page = Object.FindAnyObjectByType<PlaytestPanel>().GetComponent<UIDocument>();
            PanelSettings settings = page.panelSettings;
            var target = new RenderTexture(width, height, 24);
            Camera view = Camera.main;
            Time.timeScale = 0f;
            settings.targetTexture = target;
            Apply(settings);
            view.targetTexture = target;
            yield return null;
            yield return null;
            yield return null;
            string where = name + " " + width + "x" + height;
            Rect window = page.rootVisualElement.panel.visualTree.worldBound, card = page.rootVisualElement.Q("card").worldBound;
            foreach (MeshFilter part in Shown().Append(look))
            {
                Vector2 low = Vector2.one * float.MaxValue, high = Vector2.one * float.MinValue;
                Matrix4x4 toWorld = part.transform.localToWorldMatrix;
                foreach (Vector3 point in PointsOf(part.sharedMesh))
                {
                    Vector2 at = view.WorldToViewportPoint(toWorld.MultiplyPoint3x4(point));
                    low = Vector2.Min(low, at);
                    high = Vector2.Max(high, at);
                }
                Rect box = Rect.MinMaxRect(low.x * window.width, (1f - high.y) * window.height, high.x * window.width, (1f - low.y) * window.height);
                if (box.Overlaps(card))
                {
                    wrong.Add(where + ": " + part.name + " is behind the card, " + (box.xMax - card.xMin).ToString("0") + " of " + window.width.ToString("0"));
                }
                if (box.xMin < 0f || box.yMax > window.height)
                {
                    wrong.Add(where + ": " + part.name + " is outside, " + box);
                }
            }
            if (!string.IsNullOrEmpty(Folder) && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                view.Render();
                view.targetTexture = null;
                Apply(settings);
                Runtime.GetMethod("RenderOffscreenPanels", Any, null, System.Type.EmptyTypes, null).Invoke(null, null);
                Save(target, name + "_" + width + "x" + height);
            }
            view.targetTexture = null;
            settings.targetTexture = null;
            Apply(settings);
            Time.timeScale = 1f;
            yield return null;
            target.Release();
        }

        private void Near(string name)
        {
            if (string.IsNullOrEmpty(Folder) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return;
            }
            Camera view = Camera.main;
            Vector3 place = view.transform.position;
            Quaternion turn = view.transform.rotation;
            float wide = view.fieldOfView;
            view.transform.LookAt(chair.transform.position + new Vector3(0f, 0.6f, 0f));
            view.fieldOfView = 19f;
            var target = new RenderTexture(1000, 900, 24);
            view.targetTexture = target;
            view.Render();
            view.targetTexture = null;
            view.fieldOfView = wide;
            view.transform.SetPositionAndRotation(place, turn);
            Save(target, name);
            target.Release();
        }

        private static void Apply(PanelSettings settings) => typeof(PanelSettings).GetMethod("ApplyPanelSettings", Any).Invoke(settings, null);

        private static void Save(RenderTexture target, string name)
        {
            RenderTexture.active = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), picture.EncodeToPNG());
            Object.Destroy(picture);
        }
    }
}
