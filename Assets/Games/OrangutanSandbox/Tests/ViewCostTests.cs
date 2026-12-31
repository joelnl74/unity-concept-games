using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// What it costs that things thin out before the lens, and what the camera itself costs in a frame. It only measures; the
    /// numbers go to camera_cost.txt when OSB_SHOTS is set.
    /// </summary>
    public class ViewCostTests
    {
        private const int Frames = 16;
        private const int Turns = 6;
        private const int Late = 6;         // the graphics card reports this many frames later at most

        private readonly List<string> log = new List<string>();

        private int level;

        [SetUp]
        public void Highest()
        {
            level = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(FirstQuality.High, true);
        }

        [TearDown]
        public void CleanUp()
        {
            Time.captureFramerate = 0;
            QualitySettings.SetQualityLevel(level, true);
        }

        /// <summary>The same views with the shaders the models have now, and with the same surfaces without the test for thinning.</summary>
        [UnityTest]
        public IEnumerator ThinningCost()
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("Only measures, so it needs a folder for the numbers");
            }
            yield return StyleCapture.Load();
            SandboxGame game = SandboxGame.Instance;
            // copies, because some of these materials are files of the project
            Dictionary<Material, Material> plain = Object.FindObjectsByType<Renderer>().SelectMany(r => r.sharedMaterials).Distinct()
                .Where(m => m != null && Plain(m.shader) != null).ToDictionary(m => m, m => new Material(m) { shader = Plain(m.shader) });
            log.Add(plain.Count + " materials thin out: " + string.Join(", ", plain.Keys.GroupBy(m => m.shader.name).Select(g => g.Key + " " + g.Count())));
            List<(Renderer thing, Material[] thins, Material[] plain)> looks = Object.FindObjectsByType<Renderer>().Where(r => r.sharedMaterials.Any(m => m != null && plain.ContainsKey(m)))
                .Select(r => (r, r.sharedMaterials, r.sharedMaterials.Select(m => m != null && plain.TryGetValue(m, out Material p) ? p : m).ToArray())).ToList();
            game.Ape.HangFrom(game.Level.Grips.First(g => g.Name == "tree_4"));
            game.Cam.Yaw = 0f;
            game.Cam.Snap();
            yield return ClimbStage.Wait(1f);
            Vector3 lens = game.Cam.transform.position, ahead = game.Cam.transform.forward;
            Vector4 body = Shader.GetGlobalVector("_ThinBody");
            (string name, Vector3 eye, Vector3 at, float fov)[] views =
            {
                ("street", new Vector3(-43f, 1.9f, -0.6f), new Vector3(0f, 3f, 9f), 60f),
                ("trees", new Vector3(-103f, 4f, -4f), new Vector3(-85f, 5f, 6f), 60f),
                ("in_a_tree", lens, lens + ahead, 60f),
                ("market", new Vector3(72f, 2f, 16f), new Vector3(56f, 2f, 20f), 60f),
                ("cafe", new Vector3(-38f, 2f, 13f), new Vector3(-30f, 1.5f, 9f), 60f),
            };
            for (int round = 0; round < 3; round++)
            {
                foreach ((string name, Vector3 eye, Vector3 at, float fov) in views)
                {
                    StyleCapture.Frame(eye, at, fov);
                    Shader.SetGlobalVector("_ThinEye", new Vector4(eye.x, eye.y, eye.z, 2.8f));
                    Shader.SetGlobalVector("_ThinBody", name == "in_a_tree" ? body : new Vector4(at.x, at.y, at.z, 1.5f));
                    yield return Measure(name, game.Cam.Cam, looks);
                    if (round == 0)
                    {
                        StyleCapture.Shot("cost_" + name, 1280, 720, false);
                    }
                }
            }
            foreach (Material m in plain.Values)
            {
                Object.Destroy(m);
            }
            Save();
        }

        /// <summary>The same surface without the test, or null when there is none. Plants have a shader of their own, so they are the same in both.</summary>
        private static Shader Plain(Shader s) => s.name == "OrangutanSandbox/ThinOut" ? Shader.Find("Universal Render Pipeline/Lit") : null;

        /// <summary>In turns of a few frames, because other programs take their share of the graphics card as well.</summary>
        private IEnumerator Measure(string name, Camera cam, List<(Renderer thing, Material[] thins, Material[] plain)> looks)
        {
            RenderTexture into = new RenderTexture(1920, 1080, 24);
            Texture2D probe = new Texture2D(1, 1, TextureFormat.RGB24, false);
            cam.targetTexture = into;
            CustomSampler sampler = CustomSampler.Create("Thinning", true);
            Recorder recorder = sampler.GetRecorder();
            recorder.enabled = true;
            CommandBuffer begin = new CommandBuffer(), end = new CommandBuffer();
            begin.BeginSample(sampler);
            end.EndSample(sampler);
            List<float>[] gpu = { new List<float>(), new List<float>() }, cpu = { new List<float>(), new List<float>() };
            long[] draws = new long[2], passes = new long[2];
            Stopwatch watch = new Stopwatch();
            for (int turn = 0; turn < Turns * 2; turn++)
            {
                int thins = turn % 2;       // ends with the shaders the models have
                foreach ((Renderer thing, Material[] asIs, Material[] without) in looks)
                {
                    thing.sharedMaterials = thins == 1 ? asIs : without;
                }
                for (int i = 0; i < Frames; i++)
                {
                    using (ProfilerRecorder d = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
                    using (ProfilerRecorder p = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"))
                    {
                        watch.Restart();
                        Graphics.ExecuteCommandBuffer(begin);
                        cam.Render();
                        Graphics.ExecuteCommandBuffer(end);
                        float time = (float)watch.Elapsed.TotalMilliseconds;
                        RenderTexture.active = into;
                        probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);       // waits for the graphics card
                        RenderTexture.active = null;
                        draws[thins] = d.CurrentValue;
                        passes[thins] = p.CurrentValue;
                        if (i >= Late)
                        {
                            cpu[thins].Add(time);
                        }
                    }
                    yield return null;
                    if (i >= Late && recorder.gpuElapsedNanoseconds > 0)
                    {
                        gpu[thins].Add(recorder.gpuElapsedNanoseconds / 1e6f);
                    }
                }
            }
            recorder.enabled = false;
            begin.Release();
            end.Release();
            cam.targetTexture = null;
            into.Release();
            Object.Destroy(probe);
            log.Add(name + ": GPU " + Middle(gpu[0]) + " > " + Middle(gpu[1]) + " ms, CPU " + Middle(cpu[0]) + " > " + Middle(cpu[1]) + " ms, draws " + draws[0] + " > " + draws[1] + ", setpass " + passes[0] + " > " + passes[1] + " (whole > thinning)");
        }

        private static string Middle(List<float> values) => values.Count == 0 ? "?" : values.OrderBy(v => v).ElementAt(values.Count / 2).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>One frame of the camera script: along the street, behind a counter, and on a branch among leaves.</summary>
        [UnityTest]
        public IEnumerator CameraCost()
        {
            yield return StyleCapture.Load();
            SandboxGame game = SandboxGame.Instance;
            System.Action late = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), game.Cam, "LateUpdate");
            for (int round = 0; round < 3; round++)
            {
                game.Ape.Teleport(new Vector3(-40f, 0.3f, 3.5f));
                game.Cam.Yaw = 90f;
                game.Cam.Snap();
                yield return Clock("street", game, late, Vector3.right);
                game.Ape.Teleport(new Vector3(36.1f, 0.25f, 12.2f));
                game.Cam.Yaw = 180f;
                game.Cam.Snap();
                yield return Clock("counter", game, late, Vector3.zero);
                game.Ape.HangFrom(game.Level.Grips.First(g => g.Name == "tree_4"));
                game.Cam.Yaw = 0f;
                game.Cam.Snap();
                yield return Clock("tree", game, late, Vector3.zero);
            }
            Save();
        }

        private IEnumerator Clock(string name, SandboxGame game, System.Action late, Vector3 way)
        {
            List<float> times = new List<float>();
            Stopwatch watch = new Stopwatch();
            game.Cam.enabled = false;
            for (int i = 0; i < 300; i++)
            {
                game.Ape.ExternalMove = way;
                watch.Restart();
                late();
                times.Add((float)watch.Elapsed.TotalMilliseconds);
                yield return null;
            }
            game.Cam.enabled = true;
            game.Ape.ExternalMove = Vector3.zero;
            log.Add("camera " + name + ": average " + times.Average().ToString("0.000") + " ms, middle " + Middle(times) + " ms, worst twentieth " + times.OrderBy(t => t).ElementAt(285).ToString("0.000") + " ms");
        }

        private void Save()
        {
            Debug.Log("[Cost]\n" + string.Join("\n", log));
            if (StyleCapture.Active)
            {
                File.AppendAllLines(Path.Combine(StyleCapture.Folder, "camera_cost.txt"), log);
            }
            log.Clear();
        }
    }
}
