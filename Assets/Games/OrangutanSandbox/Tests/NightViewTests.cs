using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The same places by day and at night, for judging who is about. With OSB_SHOTS set the pictures land in nightlife/.</summary>
    public class NightViewTests
    {
        private static readonly (string name, Vector3 eye, Vector3 at, float fov)[] Views =
        {
            ("street", new Vector3(12f, 3.2f, -1.5f), new Vector3(-24f, 0.8f, 1.5f), 60f),
            ("outfitter", new Vector3(-9f, 2.4f, 0.5f), new Vector3(3f, 1.4f, 8f), 62f),
            ("promenade", new Vector3(-17f, 2.3f, -5.4f), new Vector3(-10.5f, 1f, -4.9f), 55f),
            ("friends", new Vector3(15f, 2.1f, -5f), new Vector3(21f, 1f, -7.6f), 58f),
            ("dock", new Vector3(-40.8f, 2.3f, -10.6f), new Vector3(-39.8f, 0.4f, -20f), 58f),
        };

        [TearDown]
        public void Restore()
        {
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
        }

        [UnityTest]
        public IEnumerator TheSamePlacesByDayAndAtNight()
        {
            yield return StyleCapture.Load();
            SandboxGame game = SandboxGame.Instance;
            game.Ape.Teleport(new Vector3(-20f, 9.5f, 14f));
            game.Day.Hold(15f);
            yield return StyleCapture.Wait(3f);
            Shoot("day");
            int byDay = game.Level.People.Count(p => !p.IsAway);

            // out to sea, so nobody has to wait for the picture to move on
            StyleCapture.Frame(new Vector3(0f, 30f, -60f), new Vector3(0f, 25f, -200f), 60f);
            game.Day.Hold(23f);
            Time.captureFramerate = 15;
            yield return StyleCapture.Wait(80f);
            Time.captureFramerate = 60;
            yield return StyleCapture.Wait(0.5f);
            Shoot("night");
            Assert.Less(game.Level.People.Count(p => !p.IsAway), byDay);
        }

        private static void Shoot(string when)
        {
            foreach (var (name, eye, at, fov) in Views)
            {
                StyleCapture.Frame(eye, at, fov);
                StyleCapture.Shot("nightlife/" + name + "_" + when, 1600, 900, false);
            }
        }
    }
}
