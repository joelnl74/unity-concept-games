using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace OrangutanSandbox.Tests
{
    /// <summary>The day clock, and that light, sky, lamps and sounds all follow it.</summary>
    public class DayNightTests
    {
        static readonly DayCycle Cycle = new DayCycle(1440f, 20.5f, 5.5f, 2f);      // a minute per hour on average

        DayClock clock;
        DayNightLook look;

        [TearDown]
        public void Restore()
        {
            ConceptRuntime.SetPaused(false);
            ConceptRuntime.SetDebugTimeScale(1f);
            Time.captureFramerate = 0;
        }

        // ---------------------------------------------------------------- arithmetic

        [Test]
        public void AWholeDayTakesAsLongAsTheConfigSays()
        {
            foreach (float start in new[] { 0f, 5.5f, 12f, 20.5f, 23.99f })
            {
                Assert.AreEqual(0f, DayCycle.Gap(start, Cycle.HourAfter(start, 1440.0, 1f)), 0.001f, "from " + start);
            }
        }

        [Test]
        public void TheNightPassesTwiceAsFast()
        {
            float day = Cycle.HourAfter(12f, 60.0, 1f) - 12f, night = DayCycle.Gap(23f, Cycle.HourAfter(23f, 60.0, 1f));
            Assert.AreEqual(2f, night / day, 0.001f);
            double whole = Cycle.SecondsBetween(5.5f, 20.5f) + Cycle.SecondsBetween(20.5f, 5.5f);
            Assert.AreEqual(1440.0, whole, 0.001);
            Assert.Less(Cycle.SecondsBetween(20.5f, 5.5f), Cycle.SecondsBetween(5.5f, 20.5f) * 0.5);
        }

        [Test]
        public void MidnightAndMorningAreNoJump()
        {
            foreach (float start in new[] { 20.4f, 23.9f, 5.4f })
            {
                float before = start;
                for (int i = 1; i <= 200; i++)
                {
                    float hour = Cycle.HourAfter(start, i * 0.25, 1f), step = DayCycle.Gap(before, hour);
                    Assert.GreaterOrEqual(hour, 0f);
                    Assert.Less(hour, 24f);
                    Assert.Greater(step, 0f, "at " + hour);
                    Assert.Less(step, 0.01f, "at " + hour);
                    before = hour;
                }
            }
        }

        [Test]
        public void ItCanBeAskedAboutThePastAndFarAhead()
        {
            Assert.AreEqual(12f, Cycle.HourAfter(Cycle.HourAfter(12f, -500.0, 1f), 500.0, 1f), 0.001f);
            Assert.AreEqual(12f, Cycle.HourAfter(12f, 1440.0 * 1000, 1f), 0.01f);
            Assert.AreEqual(17f, Cycle.HourAfter(17f, 99999.0, 0f), 0.0001f);
        }

        // ---------------------------------------------------------------- the clock in the town

        [UnityTest]
        public IEnumerator ItRunsWithTheGameAndStopsWhenPaused()
        {
            yield return Load();
            Assert.AreEqual(clock.Config.StartHour, clock.Hour, 0.001f, "tests begin at the starting hour");
            Assert.IsTrue(clock.Release());
            Assert.IsTrue(clock.SetSpeed(60f));
            float before = clock.Hour;
            yield return new WaitForSeconds(0.5f);
            float passed = DayCycle.Gap(before, clock.Hour);
            Assert.Greater(passed, 0.2f);
            ConceptRuntime.SetPaused(true);
            yield return null;
            before = clock.Hour;
            for (float end = Time.realtimeSinceStartup + 0.4f; Time.realtimeSinceStartup < end;) yield return null;
            Assert.AreEqual(before, clock.Hour, 0.0001f, "paused");
        }

        [UnityTest]
        public IEnumerator HoldingAndLettingGoKeepsTheSpeed()
        {
            yield return Load();
            clock.Release();
            clock.SetSpeed(30f);
            clock.Hold(21f);
            Assert.IsTrue(clock.IsHeld);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(21f, clock.Hour, 0.0001f);
            clock.SetHour(26.5f);
            Assert.AreEqual(2.5f, clock.Hour, 0.0001f, "past midnight, still held");
            Assert.IsTrue(clock.IsHeld);
            clock.Release();
            Assert.AreEqual(30f, clock.Speed);
            yield return new WaitForSeconds(0.2f);
            Assert.Greater(clock.Hour, 2.5f);
        }

        [UnityTest]
        public IEnumerator NightIsAnnouncedOnceEachWay()
        {
            yield return Load();
            var told = new List<bool>();
            clock.NightChanged += told.Add;
            Assert.AreEqual(0f, clock.NightAmount);
            foreach (float hour in new[] { 19.2f, 20f, 20.4f, 23f, 0.5f, 5.6f, 6.5f, 12f })
            {
                clock.Hold(hour);
                yield return null;
                yield return null;
            }
            CollectionAssert.AreEqual(new[] { true, false }, told);
            clock.Hold(1f);
            Assert.AreEqual(1f, clock.NightAmount);
            Assert.IsTrue(clock.IsNight);
        }

        // ---------------------------------------------------------------- what follows it

        [UnityTest]
        public IEnumerator TheStartingHourLooksLikeTheSunnyDayAlways()
        {
            yield return Load();
            var sun = RenderSettings.sun;
            Assert.AreEqual(0.88f, sun.intensity, 0.001f);
            Assert.Less(Quaternion.Angle(Quaternion.LookRotation(sun.transform.forward), Quaternion.Euler(46f, 42f, 0f)), 0.2f, "sun direction");
            Same(new Color(0.47f, 0.55f, 0.72f), RenderSettings.ambientSkyColor);
            Same(new Color(0.54f, 0.56f, 0.65f), RenderSettings.ambientEquatorColor);
            Same(new Color(0.52f, 0.46f, 0.41f), RenderSettings.ambientGroundColor);
            Same(new Color(0.5f, 0.75f, 0.95f), RenderSettings.fogColor);
            Assert.AreEqual(30f, RenderSettings.fogStartDistance, 0.01f);
            Assert.AreEqual(700f, RenderSettings.fogEndDistance, 0.01f);
            Assert.AreEqual(0f, look.Now.DawnGrade + look.Now.GoldenGrade + look.Now.NightGrade, "no other colour grading by day");
        }

        [UnityTest]
        public IEnumerator TheLightNeverJumpsThroughAWholeDay()
        {
            yield return Load();
            var sun = RenderSettings.sun;
            const float step = 0.02f;
            float strength = -1f, shadows = 0f;
            Color ambient = default, haze = default;
            Vector3 ahead = default;
            for (float hour = 0f; hour < 24.1f; hour += step)
            {
                look.Show(DayCycle.WrapHour(hour));
                if (strength >= 0f)
                {
                    string at = " at " + hour;
                    Assert.Less(Mathf.Abs(sun.intensity - strength), 0.04f, "strength" + at);
                    Assert.Less(Mathf.Abs(sun.shadowStrength - shadows), 0.04f, "shadows" + at);
                    Assert.Less(Apart(ambient, RenderSettings.ambientSkyColor), 0.03f, "ambient" + at);
                    Assert.Less(Apart(haze, RenderSettings.fogColor), 0.03f, "haze" + at);
                    if (Vector3.Angle(ahead, sun.transform.forward) > 1.5f) Assert.Less(strength, 0.03f, "the light may only change over in the dark," + at);
                }
                strength = sun.intensity;
                shadows = sun.shadowStrength;
                ambient = RenderSettings.ambientSkyColor;
                haze = RenderSettings.fogColor;
                ahead = sun.transform.forward;
                Assert.Less(sun.transform.forward.y, 0f, "light from below at " + hour);
                Assert.Greater(ambient.maxColorComponent, 0.35f, "too dark to play at " + hour);
            }
        }

        [UnityTest]
        public IEnumerator LampsGoOnAtDuskOneAfterTheOtherAndOffAtDawn()
        {
            yield return Load();
            var lamps = Object.FindAnyObjectByType<TownLamps>();
            var config = Get<TownLampsConfig>(lamps, "config");
            var groups = config.Groups.ToArray();
            Assert.GreaterOrEqual(groups.Length, 6);
            Assert.Greater(groups.Select(g => g.OnHour).Distinct().Count(), 5, "they must not all go on at once");
            foreach (var group in groups)
            {
                Assert.Greater(group.Glows.Length, 0, group.name + " has no material");
                Assert.AreEqual(0f, group.Level(15f), group.name + " at 15:00");
                Assert.AreEqual(1f, group.Level(23f), group.name + " at 23:00");
                Assert.AreEqual(1f, group.Level(3f), group.name + " at 3:00");
                Assert.AreEqual(0f, group.Level(8f), group.name + " at 8:00");
            }
            var street = groups[0];
            var glow = street.Glows[0];
            Color byDay = glow.Material.GetColor("_EmissionColor");
            clock.Hold(23f);
            yield return null;
            yield return null;
            Assert.Less(Apart(glow.Lit, glow.Material.GetColor("_EmissionColor")), 0.01f);
            int lit = lamps.Lamps.Count(l => l.Bulb.enabled);
            Assert.Greater(lit, 3);
            Assert.LessOrEqual(lit, config.MostLights);
            Assert.AreEqual(lit, lamps.LightsOn);
            Assert.IsTrue(lamps.Lamps.All(l => l.Bulb.shadows == LightShadows.None), "lamps have no shadows, they would cost too much");
            clock.Hold(15f);
            yield return null;
            yield return null;
            Assert.Less(Apart(byDay, glow.Material.GetColor("_EmissionColor")), 0.01f);
            Assert.IsTrue(lamps.Lamps.Where(l => l.Group == street).All(l => !l.Bulb.enabled));
        }

        [UnityTest]
        public IEnumerator NoLampPopsWhenTheCameraMovesOn()
        {
            yield return Load();
            var lamps = Object.FindAnyObjectByType<TownLamps>();
            clock.Hold(23f);
            var before = new Dictionary<TownLamp, float>();
            float most = 0f;
            for (float x = -60f; x < 60f; x += 0.15f)       // 9 m/s at 60 pictures a second
            {
                StyleCapture.Frame(new Vector3(x, 3f, 0f), new Vector3(x + 10f, 2f, 0f), 60f);
                yield return null;
                foreach (var lamp in lamps.Lamps)
                {
                    float now = lamp.Bulb.enabled ? lamp.Bulb.intensity / Get<float>(lamp, "full") : 0f;
                    if (before.TryGetValue(lamp, out float last))
                    {
                        most = Mathf.Max(most, Mathf.Abs(now - last));
                        Assert.Less(Mathf.Abs(now - last), 0.04f, "share of its light in one picture, " + lamp.name + " at " + x);
                    }
                    before[lamp] = now;
                }
            }
            Debug.Log("[D01] a lamp changes by at most " + most.ToString("0.000") + " of its light in one picture");
        }

        [UnityTest]
        public IEnumerator MaterialsAreAsTheyWereAfterTheGame()
        {
            yield return Load();
            var materials = Get<TownLampsConfig>(Object.FindAnyObjectByType<TownLamps>(), "config").Groups.ToArray().SelectMany(g => g.Glows.ToArray()).Select(g => g.Material)
                .Concat(look.Config.DaylightMaterials.ToArray()).ToArray();
            var own = materials.Select(m => m.GetColor("_EmissionColor")).ToArray();
            var queues = materials.Select(m => m.rawRenderQueue).ToArray();
            clock.Hold(23f);
            yield return null;
            yield return null;
            Assert.IsTrue(materials.Select(m => m.GetColor("_EmissionColor")).Where((c, i) => Apart(c, own[i]) > 0.1f).Count() > materials.Length / 2);
            SandboxGame.Instance.gameObject.SetActive(false);
            for (int i = 0; i < materials.Length; i++) Assert.Less(Apart(own[i], materials[i].GetColor("_EmissionColor")), 0.001f, materials[i].name);
            CollectionAssert.AreEqual(queues, materials.Select(m => m.rawRenderQueue).ToArray(), "The order they are drawn in");
        }

        [UnityTest]
        public IEnumerator EachPartOfTheDayHasItsSound()
        {
            yield return Load();
            var ambience = Object.FindAnyObjectByType<DayAmbience>();
            var config = Get<DayAmbienceConfig>(ambience, "config");
            var sources = Get<AudioSource[]>(ambience, "sources");
            Assert.AreEqual(config.Count, sources.Length);
            float loudest = 0f;
            for (float hour = 0f; hour < 24f; hour += 0.1f)
            {
                float all = config.BayShare(hour) * 0.3f;
                for (int i = 0; i < config.Count; i++) all += config.Volume(i, hour);
                Assert.Greater(all, 0.12f, "silence at " + hour);
                loudest = Mathf.Max(loudest, all);
            }
            Assert.Less(loudest, 0.5f, "louder than the action sounds may get");
            float setting = ConceptSettings.Sfx;
            foreach (var (hour, index) in new[] { (6.5f, 0), (15f, -1), (19.2f, 1), (23f, 2) })
            {
                clock.Hold(hour);
                yield return null;
                yield return null;
                for (int i = 0; i < sources.Length; i++)
                {
                    Assert.AreEqual(config.Volume(i, hour) * setting, sources[i].volume, 0.002f, sources[i].name + " at " + hour);
                    if (i == index && setting > 0f) Assert.Greater(sources[i].volume, 0f, sources[i].name + " at " + hour);
                    if (index < 0) Assert.AreEqual(0f, sources[i].volume, sources[i].name + " at " + hour);
                }
            }
        }

        [UnityTest]
        public IEnumerator ItMakesNoGarbage()
        {
            yield return Load();
            clock.Release();
            clock.SetSpeed(20f);
            clock.SetHour(19f);
            yield return new WaitForSeconds(0.3f);
            foreach (var (part, method) in new (MonoBehaviour, string)[]
                { (clock, "Update"), (look, "LateUpdate"), (Object.FindAnyObjectByType<TownLamps>(), "LateUpdate"), (Object.FindAnyObjectByType<DayAmbience>(), "Update") })
            {
                var run = (Action)Delegate.CreateDelegate(typeof(Action), part, part.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic));
                run();
                Assert.That(() => run(), Is.Not.AllocatingGCMemory(), part.GetType().Name);
            }
        }

        [UnityTest]
        public IEnumerator TheDebugPanelCanSetHourSpeedAndPause()
        {
            yield return Load();
            var commands = SandboxGame.Instance.DebugCommands;
            commands.First(c => c.Label == "Time 23:00").Run();
            Assert.AreEqual(23f, clock.Hour, 0.001f);
            commands.First(c => c.Label == "Time speed x60").Run();
            Assert.AreEqual(60f, clock.Speed);
            commands.First(c => c.Label == "Time stop or go").Run();
            Assert.IsTrue(clock.IsHeld);
            StringAssert.Contains("stopped", SandboxGame.Instance.DebugStatus());
            commands.First(c => c.Label == "Time stop or go").Run();
            Assert.AreEqual(60f, clock.Speed);
        }

        IEnumerator Load()
        {
            yield return StyleCapture.Load();
            clock = SandboxGame.Instance.Day;
            look = Object.FindAnyObjectByType<DayNightLook>();
        }

        static T Get<T>(object from, string field) => (T)from.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(from);
        static float Apart(Color a, Color b) => Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b));
        static void Same(Color wanted, Color got) => Assert.Less(Apart(wanted, got), 0.005f, wanted + " is " + got);
    }
}
