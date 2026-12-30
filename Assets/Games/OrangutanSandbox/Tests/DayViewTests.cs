using System.Collections;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The same places at five hours, for judging the light. With OSB_SHOTS set the pictures land in day/, named place_hour. The
    /// HUD is in the street and awning pictures, because it has to stay readable at every hour.
    /// </summary>
    public class DayViewTests
    {
        static readonly float[] Hours = { 6.5f, 15f, 18.5f, 20f, 23f };

        [TearDown]
        public void Restore() => Time.captureFramerate = 0;

        [UnityTest]
        public IEnumerator Street()
        {
            yield return StyleCapture.Load();
            var game = SandboxGame.Instance;
            game.Ape.Teleport(new Vector3(-57.2f, 0.1f, -0.3f));
            game.Cart.Place(new Vector3(-53.2f, 0.05f, -1.9f), Quaternion.Euler(0f, 96f, 0f));
            yield return StyleCapture.Wait(1f);
            StyleCapture.Frame("View_Street");
            yield return Shoot("street", true);
        }

        [UnityTest]
        public IEnumerator Close()
        {
            yield return StyleCapture.Load();
            var ape = SandboxGame.Instance.Ape;
            ape.Teleport(new Vector3(-57.2f, 0.1f, -0.3f));
            yield return StyleCapture.Wait(1.5f);
            Vector3 at = ape.transform.position, ahead = ape.transform.forward;
            StyleCapture.Frame(at + ahead * 2.6f + ape.transform.right * 1.1f + Vector3.up * 1.35f, at + Vector3.up * 0.95f, 40f);
            yield return Shoot("close", false);
        }

        [UnityTest]
        public IEnumerator Awning()
        {
            yield return StyleCapture.Load();
            var game = SandboxGame.Instance;
            var hold = game.Level.Grips.First(g => g.Name == "cafe_awning_bar");
            game.Ape.HangFrom(hold, hold.Closest(new Vector3(-31.5f, 3f, 5.82f)));
            game.Cart.Place(new Vector3(-24.3f, 0.05f, 0.2f), Quaternion.Euler(0f, 84f, 0f));
            yield return StyleCapture.Wait(2f);
            Assert.AreEqual(ApeState.Swing, game.Ape.State);
            StyleCapture.Frame("View_Awning");
            yield return Shoot("awning", true);
        }

        [UnityTest]
        public IEnumerator Harbour()
        {
            yield return StyleCapture.Load();
            StyleCapture.Frame(new Vector3(-14f, 4.2f, -5.5f), new Vector3(22f, 0.5f, -44f), 60f);
            yield return Shoot("harbour", false);
        }

        [UnityTest]
        public IEnumerator SunsetAndMoonrise()
        {
            yield return StyleCapture.Load();
            StyleCapture.Frame(new Vector3(-24.5f, 10.6f, 11.6f), new Vector3(-90f, 11f, -14f), 60f);
            foreach (float hour in new[] { 17.5f, 19.1f, 19.6f }) yield return Shoot("west", false, hour);
            StyleCapture.Frame(new Vector3(-30f, 9.6f, 9.6f), new Vector3(40f, 13f, -8f), 60f);
            foreach (float hour in new[] { 6.5f, 19.6f, 20.3f, 21.5f }) yield return Shoot("east", false, hour);
        }

        /// <summary>One set for showing around: the same camera through the day, full HD, without the HUD.</summary>
        [UnityTest]
        public IEnumerator Showcase()
        {
            yield return StyleCapture.Load();
            var game = SandboxGame.Instance;
            game.Ape.Teleport(new Vector3(-57.2f, 0.1f, -0.3f));
            game.Cart.Place(new Vector3(-53.2f, 0.05f, -1.9f), Quaternion.Euler(0f, 96f, 0f));
            yield return StyleCapture.Wait(1f);
            StyleCapture.Frame("View_Street");
            yield return Set("street_");
            StyleCapture.Frame("View_Rooftop");
            game.Ape.Teleport(new Vector3(-18.2f, 8.95f, 11.6f));
            game.Ape.ExternalMove = Vector3.right * 0.01f;
            yield return StyleCapture.Wait(0.4f);
            game.Ape.ExternalMove = Vector3.zero;
            yield return Set("rooftop_");
            StyleCapture.Frame(new Vector3(-14f, 4.2f, -5.5f), new Vector3(22f, 0.5f, -44f), 60f);
            yield return Set("harbour_");
        }

        static IEnumerator Set(string place)
        {
            var game = SandboxGame.Instance;
            foreach (var (name, hour) in new[] { ("1_morning_0630", 6.5f), ("2_midday_1200", 12f), ("3_golden_1830", 18.5f), ("3_sunset_1900", 19f), ("4_dusk_2000", 20f), ("5_night_2300", 23f) })
            {
                game.Day.Hold(hour);
                yield return null;
                yield return null;
                StyleCapture.Shot("showcase/" + place + name, 1920, 1080, false);
            }
        }

        /// <summary>Writes to cost.txt what the street costs at several hours, and to the log what the look and a new reflection take.</summary>
        [UnityTest]
        public IEnumerator Cost()
        {
            yield return StyleCapture.Load();
            var game = SandboxGame.Instance;
            game.Ape.Teleport(new Vector3(-57.2f, 0.1f, -0.3f));
            yield return StyleCapture.Wait(1f);
            StyleCapture.Frame("View_Street");
            var look = Object.FindAnyObjectByType<DayNightLook>();
            var lamps = Object.FindAnyObjectByType<TownLamps>();
            for (int round = 0; round < 2; round++)
            {
                foreach (float hour in new[] { 15f, 12f, 20f, 23f })
                {
                    game.Day.Hold(hour);
                    yield return null;
                    yield return null;
                    yield return null;
                    StyleCapture.Cost("round " + round + " street " + hour.ToString("00.0", CultureInfo.InvariantCulture) + ", " + lamps.LightsOn + " lamps", 240);
                }
            }
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 1000; i++) look.Show(19f + i * 0.00001f);
            double show = watch.Elapsed.TotalMilliseconds / 1000.0;
            var slow = new System.Collections.Generic.List<double>();
            for (int i = 0; i < 12; i++)
            {
                look.Show(10f + i);
                yield return null;
                watch.Restart();
                DynamicGI.UpdateEnvironment();
                slow.Add(watch.Elapsed.TotalMilliseconds);
                yield return null;
            }
            Debug.Log("[D01] look per frame " + show.ToString("0.0000") + " ms, new reflection " + slow.Average().ToString("0.00") + " ms, worst " + slow.Max().ToString("0.00") + " ms");
        }

        /// <summary>The sun turns in small steps. None of them may be seen as a jump, and in between nothing may shimmer.</summary>
        [UnityTest]
        public IEnumerator ShadowsMoveCalmly()
        {
            yield return StyleCapture.Load();
            if (!StyleCapture.Active) Assert.Ignore("needs OSB_SHOTS and a graphics card");
            var look = Object.FindAnyObjectByType<DayNightLook>();
            StyleCapture.Frame("View_Street");
            foreach (float hour in new[] { 9f, 15f, 18f, 23f })
            {
                float most = 0f, still = 0f;
                Color32[] before = null;
                int steps = 0;
                Vector3 turned = default;
                for (int i = 0; i < 60; i++)
                {
                    look.Show(hour + i / 7200f);        // half a minute at normal speed, two pictures a second
                    var picture = StyleCapture.Read(836, 470, false);
                    var now = picture.GetPixels32();
                    Object.Destroy(picture);
                    if (before != null)
                    {
                        int changed = 0;
                        for (int p = 0; p < now.Length; p++)
                        {
                            if (Mathf.Abs(now[p].g - before[p].g) > 24) changed++;
                        }
                        float share = 100f * changed / now.Length;
                        if ((turned - RenderSettings.sun.transform.forward).magnitude > 1e-5f)
                        {
                            steps++;
                            most = Mathf.Max(most, share);
                        }
                        else
                        {
                            still = Mathf.Max(still, share);
                        }
                    }
                    before = now;
                    turned = RenderSettings.sun.transform.forward;
                }
                Debug.Log("[D01] shadows at " + hour + ": " + steps + " steps, at most " + most.ToString("0.000") + "% of the picture changes in one, " + still.ToString("0.000") + "% in between");
                Assert.Less(most, 1f, "one step is seen as a jump at " + hour);
                Assert.Less(still, 0.02f, "it shimmers at " + hour);
            }
        }

        static IEnumerator Shoot(string place, bool hud)
        {
            foreach (float hour in Hours) yield return Shoot(place, hud, hour);
        }

        static IEnumerator Shoot(string place, bool hud, float hour)
        {
            var day = SandboxGame.Instance.Day;
            Assert.IsTrue(day.Hold(hour));
            yield return null;
            yield return null;
            Assert.AreEqual(hour, day.Hour, 0.001f);
            StyleCapture.Shot("day/" + place + "_" + hour.ToString("00.0", CultureInfo.InvariantCulture), hud);
        }
    }
}
