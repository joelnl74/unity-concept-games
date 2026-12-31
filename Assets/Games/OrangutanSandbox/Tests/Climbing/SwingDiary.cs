using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Writes down after every physics step what the orangutan says about its speed and how far its body really moved, so that a
    /// jump in speed explains itself. Speeds in m/s in the world.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public sealed class SwingDiary : MonoBehaviour
    {
        public struct Step
        {
            public float Time;
            public ApeState State;
            public string Hold, Target;
            /// <summary>What the controller says.</summary>
            public Vector3 Velocity;
            /// <summary>What the body did in the step before this one.</summary>
            public Vector3 Moved;
            public Vector3 HoldVelocity, HoldPoint, Centre;
        }

        public OrangutanController Ape;
        public readonly List<Step> Steps = new List<Step>(4096);

        private Vector3 last;
        private bool hasLast;

        public static SwingDiary On(OrangutanController ape)
        {
            var diary = new GameObject("Swing diary").AddComponent<SwingDiary>();
            diary.Ape = ape;
            return diary;
        }

        /// <summary>Starts again, for example after a teleport.</summary>
        public void Clear()
        {
            Steps.Clear();
            hasLast = false;
        }

        private void FixedUpdate()
        {
            Vector3 at = Ape.Body.position + Vector3.up * 0.55f;
            var step = new Step
            {
                Time = UnityEngine.Time.fixedTime, State = Ape.State, Hold = Ape.Hold != null ? Ape.Hold.Name : "-", Target = Ape.Target != null ? Ape.Target.Name : Ape.CartTargeted ? "cart" : "none", Velocity = Ape.Velocity,
                Moved = hasLast ? (at - last) / UnityEngine.Time.fixedDeltaTime : Ape.Velocity, HoldVelocity = Ape.HoldVelocity, HoldPoint = Ape.HoldPoint, Centre = at,
            };
            hasLast = true;
            last = at;
            Steps.Add(step);
        }

        public static string N(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);

        public string Line(int i)
        {
            Step s = Steps[i];
            return N(s.Time) + " " + s.State + " " + s.Hold + " says " + N(s.Velocity.magnitude) + " " + s.Velocity.ToString("F1") + " moved " + N(s.Moved.magnitude) + " arm " + N((s.Centre - s.HoldPoint).magnitude) + " from the hold " + (s.Centre - s.HoldPoint).ToString("F2") + " next " + s.Target;
        }

        public string Lines(int from, int to)
        {
            var text = new System.Text.StringBuilder();
            for (int i = Mathf.Max(0, from); i <= to && i < Steps.Count; i++)
            {
                text.Append('\n').Append(Line(i));
            }
            return text.ToString();
        }
    }
}
