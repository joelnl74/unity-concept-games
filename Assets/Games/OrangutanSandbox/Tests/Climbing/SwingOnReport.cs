using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>What a swing diary says about the flow of a line: how long on every hold, how fast, and how much it slows down.</summary>
    public sealed class SwingOnReport
    {
        public sealed class Part
        {
            public ApeState State;
            public string Hold;
            public float Seconds, First, Last, Least, Most;     // s and m/s
        }

        public readonly List<Part> Parts = new List<Part>();

        /// <summary>From the first to the last step: m along the ground and s.</summary>
        public float Way, Seconds;

        public float MetresPerSecond => Way / Mathf.Max(Seconds, 0.01f);

        public static SwingOnReport Of(SwingDiary diary)
        {
            SwingOnReport report = new SwingOnReport();
            Part part = null;
            SwingDiary.Step last = default;
            foreach (SwingDiary.Step step in diary.Steps)
            {
                float speed = step.Moved.magnitude;
                if (part == null || part.State != step.State || part.Hold != step.Hold)
                {
                    part = new Part { State = step.State, Hold = step.Hold, First = speed, Least = speed };
                    report.Parts.Add(part);
                }
                else
                {
                    Vector3 moved = step.Centre - last.Centre;
                    report.Way += new Vector2(moved.x, moved.z).magnitude;
                    part.Seconds += step.Time - last.Time;
                }
                report.Seconds = step.Time - diary.Steps[0].Time;
                part.Last = speed;
                part.Least = Mathf.Min(part.Least, speed);
                part.Most = Mathf.Max(part.Most, speed);
                last = step;
            }
            return report;
        }

        /// <summary>s on one hold, leaving out this many at the start and the last one, on which it stays.</summary>
        public float LongestHang(int leaveOut) => Hangs(leaveOut).Select(p => p.Seconds).DefaultIfEmpty(0f).Max();

        public float AverageHang(int leaveOut) => Hangs(leaveOut).Select(p => p.Seconds).DefaultIfEmpty(0f).Average();

        /// <summary>The slowest moment on those holds, m/s.</summary>
        public float Slowest(int leaveOut) => Hangs(leaveOut).Select(p => p.Least).DefaultIfEmpty(0f).Min();

        private IEnumerable<Part> Hangs(int leaveOut)
        {
            List<Part> hangs = Parts.Where(p => p.State == ApeState.Swing).ToList();
            return hangs.Skip(leaveOut).Take(Mathf.Max(0, hangs.Count - leaveOut - 1));
        }

        public override string ToString()
        {
            StringBuilder text = new StringBuilder();
            foreach (Part p in Parts)
            {
                text.Append(p.State + " " + p.Hold + ": " + SwingDiary.N(p.Seconds) + " s, " + SwingDiary.N(p.First) + " to " + SwingDiary.N(p.Last) + " m/s, least " + SwingDiary.N(p.Least) + ", most " + SwingDiary.N(p.Most) + "\n");
            }
            return text + SwingDiary.N(Way) + " m in " + SwingDiary.N(Seconds) + " s: " + SwingDiary.N(MetresPerSecond) + " m/s";
        }
    }
}
