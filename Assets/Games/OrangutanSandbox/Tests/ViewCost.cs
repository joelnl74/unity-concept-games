using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrangutanSandbox.Tests
{
    /// <summary>What the game's camera costs to draw from where it is: counts, and the time of each thread and of the graphics card.</summary>
    public static partial class ViewCost
    {
        private const int Frames = 90;

        [AutoStaticsCleanup] private static Texture2D probe;

        /// <summary>Adds a line to views.txt.</summary>
        public static IEnumerator Measure(string name, System.Action<long> draws = null)
        {
            Camera cam = SandboxGame.Instance.Cam.Cam;
            var rt = new RenderTexture(StyleCapture.Width, StyleCapture.Height, 24);
            cam.targetTexture = rt;
            probe = new Texture2D(1, 1, TextureFormat.RGB24, false);
            Light sun = RenderSettings.sun;
            cam.Render();
            long all = Count(cam, out long casters, out long triangles, out long passes);
            LightShadows usual = sun.shadows;
            sun.shadows = LightShadows.None;
            long without = Count(cam, out _, out _, out _);
            sun.shadows = usual;

            var sampler = new ProfilingSampler("ViewCost");
            sampler.enableRecording = true;
            var cmd = new CommandBuffer();
            ProfilingScope scope = default;
            void Begin(ScriptableRenderContext context, Camera c)
            {
                if (c != cam) return;
                scope = new ProfilingScope(cmd, sampler);
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();
            }
            void End(ScriptableRenderContext context, Camera c)
            {
                if (c != cam) return;
                scope.Dispose();
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();
            }
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
            var main = new List<double>();
            var render = new List<double>();
            var card = new List<double>();
            for (int i = 0; i < Frames; i++)
            {
                yield return null;
                if (i < 10) continue;
                main.Add(sampler.cpuElapsedTime);
                render.Add(sampler.inlineCpuElapsedTime);
                card.Add(sampler.gpuElapsedTime);
            }
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            cmd.Release();

            // the same as StyleCapture.Cost, to compare with older numbers
            var call = new List<double>();
            var whole = new List<double>();
            var watch = new System.Diagnostics.Stopwatch();
            for (int i = 0; i < 120; i++)
            {
                watch.Restart();
                cam.Render();
                call.Add(watch.Elapsed.TotalMilliseconds);
                Finish(cam);
                whole.Add(watch.Elapsed.TotalMilliseconds);
            }
            Object.Destroy(probe);
            probe = null;
            cam.targetTexture = null;
            rt.Release();
            string line = string.Format(CultureInfo.InvariantCulture, "{0}\tdraws {1}\tshadow draws {2}\tcasters {3}\tpasses {4}\ttriangles {5}\tmain {6:0.00}\trender {7:0.00}\tcard {8:0.00}\tcall {9:0.00}\twith card {10:0.00}\t{11} {12}",
                name, all, all - without, casters, passes, triangles, Middle(main), Middle(render), Middle(card), Middle(call), Middle(whole), SystemInfo.graphicsDeviceType, SystemInfo.renderingThreadingMode);
            File.AppendAllText(Path.Combine(StyleCapture.Folder, "views.txt"), line + "\n");
            Debug.Log("[Detail] " + line);
            draws?.Invoke(all);
        }

        private static long Count(Camera cam, out long casters, out long triangles, out long passes)
        {
            using var d = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var c = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
            using var t = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            using var p = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            Finish(cam);
            long draws = d.CurrentValue;
            casters = c.CurrentValue;
            triangles = t.CurrentValue;
            passes = p.CurrentValue;
            cam.Render();
            Finish(cam);
            casters = c.CurrentValue - casters;
            triangles = t.CurrentValue - triangles;
            passes = p.CurrentValue - passes;
            return d.CurrentValue - draws;
        }

        /// <summary>Waits for the render thread and the card: the counters are theirs.</summary>
        private static void Finish(Camera cam)
        {
            RenderTexture.active = cam.targetTexture;
            probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            RenderTexture.active = null;
        }

        private static double Middle(List<double> values)
        {
            values.Sort();
            return values.Count == 0 ? 0.0 : values[values.Count / 2];
        }
    }
}
