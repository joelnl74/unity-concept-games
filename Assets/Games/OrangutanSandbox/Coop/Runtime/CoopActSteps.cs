using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// The steps of the two-window test about what an orangutan does by itself. Written like those in CoopTestSteps, which passes them on.
    ///   acts                         from now on write down whenever one of the two starts or ends something, see CoopActWatch
    ///   act=Wave:0                   the own one does that now, with that arm: 0 left, 1 right
    ///   mateacts=Wave:0.8            wait until the other one is shown doing that for so many seconds
    ///   settled                      wait until the own one does nothing
    ///   emptycans=1                  wait until so many cans in the town are seen to be empty
    /// </summary>
    public static class CoopActSteps
    {
        private static readonly string[] Verbs = { "acts", "act", "mateacts", "settled", "emptycans" };

        public static bool Knows(string verb) => Array.IndexOf(Verbs, verb) >= 0;

        public static IEnumerator Run(string verb, string value)
        {
            SandboxGame game = SandboxGame.Instance;
            OrangutanPose own = game.Ape.GetComponent<OrangutanPose>();
            string[] parts = value.Split(':');
            switch (verb)
            {
                case "acts":
                    new GameObject(nameof(CoopActWatch)).AddComponent<CoopActWatch>();
                    break;
                case "act":
                    own.Play(Read(parts[0]), int.Parse(parts[1], CultureInfo.InvariantCulture));
                    break;
                case "mateacts":
                    float age = float.Parse(parts[1], CultureInfo.InvariantCulture);
                    yield return new WaitUntil(() => game.Everyone.Count > 1 && IsAt(game.Everyone[1].transform.GetComponent<OrangutanPose>(), Read(parts[0]), age));
                    CoopTestSteps.Mark("sees " + value + " of the other");
                    break;
                case "settled":
                    yield return new WaitUntil(() => own.Act == IdleAct.None && own.Seated <= 0f);
                    break;
                case "emptycans":
                    int wanted = int.Parse(value, CultureInfo.InvariantCulture);
                    DrinkCan[] cans = game.Level.Props.Select(p => p.Drink).Where(d => d != null).ToArray();
                    yield return new WaitUntil(() => cans.Count(d => d.IsEmpty) >= wanted);
                    CoopTestSteps.Mark("sees " + cans.Count(d => d.IsEmpty) + " empty of " + cans.Length + " cans");
                    break;
            }
        }

        private static IdleAct Read(string name) => (IdleAct)Enum.Parse(typeof(IdleAct), name);

        private static bool IsAt(OrangutanPose pose, IdleAct act, float age) => pose.Act == act && pose.ActAge >= age;
    }
}
