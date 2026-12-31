using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>Walks and climbs through the town to a point with the same buttons as a player, and remembers the way it took.</summary>
    public sealed class TownWalk
    {
        private const float LegSeconds = 20f;
        private const float RunUp = 0.12f;              // before a jump from standing, s

        private readonly SandboxGame game;
        private readonly OrangutanController ape;
        private readonly List<string> trail = new List<string>();

        public string Trail => string.Join(" > ", trail);

        public TownWalk(SandboxGame game)
        {
            this.game = game;
            ape = game.Ape;
        }

        public IEnumerator Start(Vector3 from, Vector3 towards)
        {
            trail.Clear();
            ape.ExternalMove = Vector3.zero;
            if (!ape.OnFeet)
            {
                ape.PressDrop();
            }
            ape.Teleport(from);
            game.Cam.Yaw = Yaw(towards - from);
            game.Cam.Pitch = 8f;
            game.Cam.Snap();
            yield return ClimbStage.Until(() => ape.State == ApeState.Ground && ape.GroundedTime > 0.15f, 2f);
            Note();
        }

        /// <summary>
        /// Towards the point, with a jump first if the way up is an edge overhead. Up whatever is in the way: the traverse button when it
        /// offers a climb or a vault, or when it no longer gets ahead.
        /// </summary>
        public IEnumerator Go(Vector3 to, System.Func<bool> isThere, bool isJumping = false, float seconds = LegSeconds)
        {
            Vector3 first = to - ape.transform.position;
            bool leaps = isJumping && ape.State == ApeState.Ground && first.y > 1f;
            float end = Time.time + seconds, press = 0f, held = 0f, leap = Time.time + (Flat(ape.Velocity).magnitude < 1f ? RunUp : 0f);
            Vector3 before = ape.transform.position;
            while (!isThere() && Time.time < end)
            {
                Vector3 way = Flat(to - ape.transform.position);
                bool isAbove = to.y > ape.transform.position.y + 0.5f;
                ape.ExternalMove = ape.State == ApeState.Climb && isAbove ? Flat(-ape.WallNormal).normalized : way.normalized * Mathf.Clamp(way.magnitude, 0.35f, 1f);
                if (ape.State == ApeState.Climb && way.magnitude > 0.1f && !isAbove)
                {
                    ape.ExternalMove = way.normalized;
                }
                held = (ape.transform.position - before).magnitude / Mathf.Max(Time.deltaTime, 0.001f) < 0.5f ? held + Time.deltaTime : 0f;
                before = ape.transform.position;
                bool isOffered = ape.Offer != TraverseOffer.None && (isAbove || held > 0.2f);
                if (leaps && Time.time > leap)
                {
                    ape.PressTraverse();
                    press = Time.time + 0.15f;
                    leaps = false;
                }
                else if (Time.time > press && (isOffered || ape.State == ApeState.Ground && held > 0.4f))
                {
                    ape.PressTraverse();
                    press = Time.time + 0.25f;
                    held = 0f;
                }
                bool isStuck = ape.State == ApeState.Climb && held > 1f;        // below an eave: let go and try again
                if (ape.State == ApeState.Swing || isStuck)
                {
                    ape.PressDrop();        // a lamp or branch on the way
                    leaps = isJumping;
                    leap = Time.time + 0.5f;
                    held = 0f;
                }
                yield return null;
                Note();
            }
        }

        private void Note()
        {
            string now = ape.State.ToString();
            if (trail.Count == 0 || !trail[trail.Count - 1].StartsWith(now))
            {
                trail.Add(now + " " + ape.transform.position.ToString("F1"));
                if (trail.Count > 40)
                {
                    trail.RemoveAt(1);
                }
            }
        }

        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        public static float Yaw(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
    }
}
