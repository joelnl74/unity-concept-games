using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Unity.Profiling.Memory;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine.Profiling;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Finds the memory the game's own scripts allocate while it runs, and the method that does it. The Editor and the test
    /// runner allocate in the same frames, so a plain total says nothing; this looks at the call stack of every allocation.
    /// </summary>
    public sealed class GarbageWatch : IDisposable
    {
        private const string Ours = "OrangutanSandbox::", OursShared = "ConceptGames::", Tests = "OrangutanSandbox.Tests";
        private const string Marker = "GC.Alloc";
        private const float Often = 0.05f;  // share of the frames; less is an event, such as the first time a sound is played
        private const int Batch = 60;       // frames looked at together; the profiler keeps some hundred

        private readonly ProfilerMemoryRecordMode oldMode = ProfilerDriver.memoryRecordMode;
        private readonly bool wasOn = ProfilerDriver.enabled, wasEditor = ProfilerDriver.profileEditor;
        private readonly Dictionary<string, long> bytes = new();
        private readonly Dictionary<string, int> framesWith = new();
        private readonly HashSet<string> inThisFrame = new();
        private readonly List<ulong> stack = new();

        /// <summary>Frames that were looked at.</summary>
        public int Frames { get; private set; }

        /// <summary>All allocations with a stack, whoever made them. Zero would mean that nothing was measured at all.</summary>
        public int Seen { get; private set; }

        public double BytesPerFrame => Frames == 0 ? 0d : bytes.Values.Sum() / (double)Frames;

        /// <summary>The methods that allocate again and again, not just when something happens.</summary>
        public IEnumerable<string> Habits => framesWith.Where(f => f.Value > Frames * Often).Select(f => f.Key);

        public void Dispose() => Stop();

        /// <summary>Lets the game run for so many frames, doing this in each, and adds up what it allocated.</summary>
        public IEnumerator Run(int frames, Action everyFrame = null)
        {
            for (int left = frames; left > 0; left -= Batch)
            {
                ProfilerDriver.ClearAllFrames();
                ProfilerDriver.profileEditor = false;
                ProfilerDriver.memoryRecordMode = ProfilerMemoryRecordMode.GCAlloc;
                ProfilerDriver.enabled = true;
                Profiler.enabled = true;
                for (int i = 0; i < Math.Min(left, Batch); i++)
                {
                    everyFrame?.Invoke();
                    yield return null;
                }
                Stop();
                yield return null;
                Read();
            }
        }

        public string Describe() => BytesPerFrame.ToString("0.0") + " B per frame over " + Frames + " frames" +
            string.Concat(bytes.OrderByDescending(b => b.Value).Take(12).Select(b => "\n  " + (b.Value / (double)Frames).ToString("0.0") + " B in " + framesWith[b.Key] + " frames  " + b.Key));

        private void Stop()
        {
            Profiler.enabled = false;
            ProfilerDriver.enabled = wasOn;
            ProfilerDriver.profileEditor = wasEditor;
            ProfilerDriver.memoryRecordMode = oldMode;
        }

        private void Read()
        {
            // the first frame has the start of the profiler in it
            for (int frame = ProfilerDriver.firstFrameIndex + 1; frame >= 1 && frame <= ProfilerDriver.lastFrameIndex; frame++)
            {
                using RawFrameDataView view = ProfilerDriver.GetRawFrameDataView(frame, 0);
                if (view == null || !view.valid)
                {
                    continue;
                }
                Frames++;
                inThisFrame.Clear();
                int marker = view.GetMarkerId(Marker);
                for (int i = 0; i < view.sampleCount; i++)
                {
                    if (view.GetSampleMarkerId(i) != marker)
                    {
                        continue;
                    }
                    view.GetSampleCallstack(i, stack);
                    if (stack.Count > 0)
                    {
                        Seen++;
                        Add(view, view.GetSampleMetadataAsLong(i, 0));
                    }
                }
            }
        }

        private void Add(RawFrameDataView view, long size)
        {
            string first = null;
            foreach (ulong address in stack)
            {
                string method = view.ResolveMethodInfo(address).methodName ?? "";
                if (method.Contains(Tests))
                {
                    break;      // the test asked for it
                }
                if (method.Contains(Ours) || method.Contains(OursShared))
                {
                    first = method;
                    break;
                }
            }
            if (first != null)
            {
                string name = Regex.Replace(first, @"^.*!", "");
                bytes[name] = bytes.TryGetValue(name, out long sum) ? sum + size : size;
                if (inThisFrame.Add(name))
                {
                    framesWith[name] = framesWith.TryGetValue(name, out int count) ? count + 1 : 1;
                }
            }
        }
    }
}
