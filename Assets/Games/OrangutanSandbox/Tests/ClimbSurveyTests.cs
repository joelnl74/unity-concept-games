using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Climbs the houses of the real town from a grid of places, with the motor alone: hundreds of climbs without waiting for frames.
    /// ClimbTownTests does a few of them as a player.
    /// </summary>
    public class ClimbSurveyTests
    {
        private const float Dt = 0.02f, Stand = 0.55f;
        private static readonly (string name, float left, float right, float front)[] Houses =
        {
            ("cafe", -46f, -29f, 9f), ("books", -28.5f, -13f, 9.6f), ("outfitter", -8f, 9f, 9f), ("bakery", 9f, 26f, 9.8f), ("boathouse", 31f, 48f, 9f),
        };

        private ClimbConfig config;
        private ClimbMotor motor;
        private BodySize body;

        private IEnumerator Load()
        {
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return new WaitForFixedUpdate();
            OrangutanController ape = SandboxGame.Instance.Ape;
            body = ape.Size;
            ape.Teleport(new Vector3(300f, 5f, 300f));
            Physics.SyncTransforms();
            config = ape.Tuning.Climb;
            motor = new ClimbMotor(config, body);
        }

        /// <summary>Takes hold like somebody who runs at the wall.</summary>
        private bool Start(Vector3 at, Vector3 way, out string why)
        {
            why = "no ground";
            if (!Physics.Raycast(at, Vector3.down, out RaycastHit ground, 6f, Layers.World))
            {
                return false;
            }
            Vector3 centre = ground.point + Vector3.up * Stand;
            why = "nothing to take hold of";
            for (float walked = 0f; walked < 1.6f; walked += 0.1f)
            {
                if (motor.Probe.FindWall(centre, way, config.ReachOnFoot, true, out Vector3 point, out Vector3 normal, out Collider wall))
                {
                    motor.Take(wall, centre, normal, point, Vector3.zero, 1.2f * Vector3.ProjectOnPlane(point - centre, Vector3.up).magnitude + 0.1f);
                    return true;
                }
                if (Physics.CheckSphere(centre + way * 0.1f, 0.3f, Layers.World))
                {
                    // a bench or a rack: it jumps and catches the wall behind it
                    why = "something in front of it";
                    centre += Vector3.up * 0.9f;
                    if (!motor.Probe.FindWall(centre, way, config.ReachInAir, false, out point, out normal, out wall))
                    {
                        return false;
                    }
                    motor.Take(wall, centre, normal, point, Vector3.zero, 1.2f * Vector3.ProjectOnPlane(point - centre, Vector3.up).magnitude + 0.1f);
                    return true;
                }
                centre += way * 0.1f;
            }
            return false;
        }

        private bool ClimbUp(out string why, out int steps)
        {
            why = null;
            for (steps = 0; steps < 900; steps++)
            {
                motor.Follow(Dt);
                if (!motor.Step(Vector2.up, 1f, Dt, -10f))
                {
                    why = "lost the wall";
                    return false;
                }
                if (motor.IsAtTop && OrangutanController.FindRoomAbove(motor.Edge, motor.Towards, body, out _))
                {
                    return true;
                }
                if (motor.Centre.y > 9.5f)
                {
                    return true;        // past the edge, up something that stands on the roof
                }
                if (motor.IsHeldBack && steps > 60)
                {
                    Physics.SphereCast(motor.Centre, 0.09f, Vector3.up, out RaycastHit over, 1.2f, Layers.World);
                    why = (motor.IsAtTop ? "no room above" : "stopped") + " under " + (over.collider != null ? over.collider.name : "-");
                    return false;
                }
            }
            why = "still busy";
            return false;
        }

        private IEnumerable<(string house, string side, Vector3 at, Vector3 way)> Grid()
        {
            foreach ((string name, float left, float right, float front) in Houses)
            {
                float back = Physics.Raycast(new Vector3((left + right) * 0.5f + 1.3f, 2.5f, 60f), Vector3.back, out RaycastHit hit, 60f, Layers.World) ? hit.point.z : front + 9f;
                for (float x = left + 0.5f; x < right - 0.3f; x += 0.75f)
                {
                    yield return (name, "front", new Vector3(x, 1.2f, front - 1.3f), Vector3.forward);
                }
                for (float z = front + 0.6f; z < Mathf.Min(back, front + 14f) - 0.4f; z += 0.75f)
                {
                    if (name != "bakery" && name != "books")        // no room between it and the next house
                    {
                        yield return (name, "west", new Vector3(left - 1.3f, 1.2f, z), Vector3.right);
                    }
                    if (name != "outfitter" && name != "cafe")
                    {
                        yield return (name, "east", new Vector3(right + 1.3f, 1.2f, z), Vector3.left);
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator MostPlacesOnEveryHouseLeadToTheRoof()
        {
            yield return Load();
            int all = 0, up = 0, cloth = 0, clothUp = 0;
            Dictionary<string, Vector2Int> sides = new Dictionary<string, Vector2Int>();
            List<string> stopped = new List<string>();
            float began = Time.realtimeSinceStartup;
            long casts = 0, taken = 0;
            foreach ((string house, string side, Vector3 at, Vector3 way) in Grid())
            {
                motor.Leave();
                bool isUp = false;
                if (Start(at, way, out string why))
                {
                    motor.Probe.Casts = 0;
                    isUp = ClimbUp(out why, out int steps);
                    if (!isUp && why.Contains("Awning"))
                    {
                        // the cloth goes along the whole front. It ends there, and goes on from the top of it
                        cloth++;
                        motor.Leave();
                        Vector3 above = new Vector3(at.x, 7f, at.z + 0.55f);
                        why = "on the awning: ";
                        isUp = Start(above, way, out string start) && ClimbUp(out start, out int more);
                        why += start;
                        clothUp += isUp ? 1 : 0;
                    }
                    casts += motor.Probe.Casts;
                    taken += steps;
                }
                all++;
                up += isUp ? 1 : 0;
                sides.TryGetValue(house + " " + side, out Vector2Int count);
                sides[house + " " + side] = count + new Vector2Int(isUp ? 1 : 0, 1);
                if (!isUp)
                {
                    stopped.Add(house + " " + side + " from " + at.x.ToString("0.0") + "/" + at.z.ToString("0.0") + " at " + (motor.IsOn ? motor.Centre.ToString("0.0") : "-") + ": " + why);
                }
            }
            StringBuilder text = new StringBuilder("[Survey] " + up + " of " + all + " reach the roof, " + (100f * up / all).ToString("0") + "%, " + (casts / Mathf.Max(1f, taken)).ToString("0.0") + " casts a step, under an awning " + cloth + " and on from the top of it " + clothUp + ", "
                + (Time.realtimeSinceStartup - began).ToString("0.0") + " s\n");
            foreach (KeyValuePair<string, Vector2Int> side in sides)
            {
                text.AppendLine("  " + side.Key + " " + side.Value.x + "/" + side.Value.y);
            }
            text.AppendLine(string.Join("\n", stopped));
            Debug.Log(text);
            Assert.GreaterOrEqual(up, 0.9f * all, text.ToString());
        }

        /// <summary>Any direction, on every house: never in a wall, never too fast, never on nothing.</summary>
        [UnityTest]
        public IEnumerator WanderingAboutNeverBreaksIt()
        {
            yield return Load();
            Random.InitState(7);
            var starts = Grid().ToList();
            List<string> wrong = new List<string>();
            float fastest = 0f, moved = 0f;
            int lost = 0;
            for (int run = 0; run < 60; run++)
            {
                (string house, string side, Vector3 at, Vector3 way) = starts[Random.Range(0, starts.Count)];
                motor.Leave();
                if (!Start(at, way, out _))
                {
                    continue;
                }
                Vector2 stick = Vector2.up;
                for (int i = 0; i < 700; i++)
                {
                    if (i > 60 && i % 35 == 0)
                    {
                        stick = Random.value < 0.15f ? Vector2.zero : Random.insideUnitCircle.normalized;
                    }
                    Vector3 before = motor.Centre;
                    motor.Follow(Dt);
                    if (!motor.Step(stick, 1f, Dt, 0.6f))
                    {
                        lost++;
                        wrong.Add(house + " " + side + ": lost the wall at " + before.ToString("0.00") + " with " + stick.ToString("0.0"));
                        break;
                    }
                    float speed = (motor.Centre - before).magnitude / Dt;
                    moved += speed * Dt;
                    fastest = Mathf.Max(fastest, speed);
                    if (speed > config.LargestSpeed + 0.01f)
                    {
                        wrong.Add(house + ": " + speed.ToString("0.0") + " m/s at " + before.ToString("0.00"));
                        break;
                    }
                    if (i > 40 && Physics.CheckCapsule(motor.Centre + Vector3.down * 0.12f, motor.Centre + Vector3.up * 0.34f, 0.15f, Layers.World))
                    {
                        wrong.Add(house + " " + side + ": inside something at " + motor.Centre.ToString("0.00") + " with " + stick.ToString("0.0"));
                        break;
                    }
                }
            }
            Debug.Log("[Survey] wandered " + moved.ToString("0") + " m, fastest " + fastest.ToString("0.0") + " m/s, lost " + lost);
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }
    }
}
