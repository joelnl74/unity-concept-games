using System;
using System.Collections;
using System.Globalization;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// The steps of the two-window test that are about the night. Written like those in CoopTestSteps, which passes them on.
    ///   nightwatch                   from now on write down who goes home or comes out, and whether this window shows it
    ///   nightresult                  how many that were
    ///   indoors=n, outdoors          wait until so many are at home here, or everybody is out
    ///   asleep=n, awake              wait until so many gulls sleep here, or none
    ///   rouse=gap                    walk up to a sleeping gull this near, wait until it flies here, go away and wait until it sleeps again
    /// </summary>
    public static partial class CoopNightSteps
    {
        private const float LowEnough = 2.5f, StepsBack = 12f;      // m
        private static readonly string[] Verbs = { "nightwatch", "nightresult", "indoors", "outdoors", "asleep", "awake", "rouse" };

        [AutoStaticsCleanup] private static CoopNightWatch watch;

        public static bool Knows(string verb) => Array.IndexOf(Verbs, verb) >= 0;

        public static IEnumerator Run(string verb, string value)
        {
            SandboxGame game = SandboxGame.Instance;
            switch (verb)
            {
                case "nightwatch":
                    watch = new GameObject(nameof(CoopNightWatch)).AddComponent<CoopNightWatch>();
                    break;
                case "nightresult":
                    CoopTestSteps.Mark(watch.Result + "; now indoors " + Indoors(game) + ", gulls asleep " + Asleep(game));
                    break;
                case "indoors":
                    yield return new WaitUntil(() => Indoors(game) >= int.Parse(value, CultureInfo.InvariantCulture));
                    CoopTestSteps.Mark("indoors " + Indoors(game));
                    break;
                case "outdoors":
                    yield return new WaitUntil(() => Indoors(game) == 0);
                    CoopTestSteps.Mark("everybody is out");
                    break;
                case "asleep":
                    yield return new WaitUntil(() => Asleep(game) >= int.Parse(value, CultureInfo.InvariantCulture));
                    CoopTestSteps.Mark("gulls asleep " + Asleep(game));
                    break;
                case "awake":
                    yield return new WaitUntil(() => Asleep(game) == 0);
                    CoopTestSteps.Mark("no gull sleeps");
                    break;
                case "rouse":
                    yield return Rouse(game, float.Parse(value, CultureInfo.InvariantCulture));
                    break;
            }
        }

        private static int Indoors(SandboxGame game)
        {
            int n = 0;
            foreach (Townsperson person in game.Level.People)
            {
                n += person.IsAway ? 1 : 0;
            }
            return n;
        }

        private static int Asleep(SandboxGame game)
        {
            int n = 0;
            foreach (Gull gull in game.Life.Gulls)
            {
                n += gull.IsAsleep ? 1 : 0;
            }
            return n;
        }

        private static IEnumerator Rouse(SandboxGame game, float gap)
        {
            Gull gull = null;
            Vector3 beside = Vector3.zero;
            while (!FindSleeper(game, gap, out gull, out beside))
            {
                yield return null;
            }
            int number = 0;
            while (game.Life.Gulls[number] != gull)
            {
                number++;
            }
            Vector3 roost = gull.transform.position, before = game.Ape.transform.position;
            CoopTestSteps.Mark("steps up to gull " + number + " at " + roost.ToString("0.0"));
            game.Ape.Teleport(beside + Vector3.up * 0.05f);
            yield return new WaitWhile(() => gull.IsAsleep);
            CoopTestSteps.Mark("gull " + number + " wakes: " + gull.Now);
            yield return new WaitForSeconds(1f);
            game.Ape.Teleport((before - roost).magnitude > StepsBack ? before : roost + (beside - roost).normalized * StepsBack);
            yield return new WaitUntil(() => gull.IsAsleep);
            CoopTestSteps.Mark("gull " + number + " sleeps again, " + (gull.transform.position - roost).magnitude.ToString("0.00", CultureInfo.InvariantCulture) + " m from where it was");
        }

        /// <summary>One low enough to reach, with ground to stand on next to it.</summary>
        private static bool FindSleeper(SandboxGame game, float gap, out Gull found, out Vector3 beside)
        {
            foreach (Gull gull in game.Life.Gulls)
            {
                Vector3 at = gull.transform.position;
                for (int i = 0; gull.IsAsleep && at.y < LowEnough && i < 12; i++)
                {
                    Vector3 stand = at + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * gap;
                    if (Physics.Raycast(stand + Vector3.up, Vector3.down, out RaycastHit ground, 3f, Layers.World, QueryTriggerInteraction.Ignore)
                        && ground.normal.y > 0.95f && ground.point.y > -0.3f && at.y - ground.point.y < 1.6f
                        && !Physics.CheckSphere(ground.point + Vector3.up * 0.7f, 0.4f, Layers.World, QueryTriggerInteraction.Ignore))
                    {
                        found = gull;
                        beside = ground.point;
                        return true;
                    }
                }
            }
            found = null;
            beside = Vector3.zero;
            return false;
        }
    }
}
