using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.VFX;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Every effect once in the real town: particles have to appear, and with OSB_SHOTS set there are pictures of the start,
    /// the middle and the end. The scenes are independent, so they can also run in separate Editors.
    /// </summary>
    public class FxPictureTests
    {
        private static readonly Vector3 Street = new Vector3(-47.5f, 0.05f, -1.2f);

        private SandboxGame game;
        private RenderTexture screen;
        private int most;

        [TearDown]
        public void Restore()
        {
            Time.captureFramerate = 0;
            if (screen != null)
            {
                screen.Release();
            }
        }

        private SandboxFx Fx => game.Fx;

        private IEnumerator Begin(Vector3 ape, Vector3 eye, Vector3 lookAt, float view)
        {
            yield return StyleCapture.Load();
            game = SandboxGame.Instance;
            game.Ape.Teleport(ape);
            StyleCapture.Frame(eye, lookAt, view);
            screen = new RenderTexture(836, 470, 24);
            most = 0;
            yield return Play(0.4f, null);
        }

        /// <summary>The Editor draws nothing by itself without a window, and particles only move when a camera sees them.</summary>
        private IEnumerator Play(float seconds, Action everyFrame)
        {
            for (float end = Time.time + seconds; Time.time < end;)
            {
                everyFrame?.Invoke();
                yield return null;
                Camera cam = game.Cam.Cam;
                cam.targetTexture = screen;
                cam.Render();
                cam.targetTexture = null;
                int alive = 0;
                foreach (VisualEffect fx in Fx.GetComponentsInChildren<VisualEffect>())
                {
                    alive += fx.aliveParticleCount;
                }
                most = Mathf.Max(most, alive);
            }
        }

        private IEnumerator Film(string name, Action start, Action everyFrame, params float[] at)
        {
            start?.Invoke();
            float now = 0f;
            for (int i = 0; i < at.Length; i++)
            {
                yield return Play(at[i] - now, everyFrame);
                now = at[i];
                StyleCapture.Shot("fx_" + name + "_" + (i + 1), false);
            }
            yield return Play(0.3f, everyFrame);
            Assert.Greater(most, 0, name + ": no particles");
        }

        [UnityTest]
        public IEnumerator DustOnTheStreet()
        {
            yield return Begin(Street, Street + new Vector3(0f, 1.5f, -6.5f), Street + Vector3.up * 0.6f, 40f);
            yield return Film("dust", () =>
            {
                Fx.Puff(Street + new Vector3(-2.6f, 0.25f, 0f), 4, 0.2f);
                Fx.Ring(Street, 16, 0.28f, 0.3f);
                Fx.Fling(Street + new Vector3(2.2f, 1.2f, 0f), new Vector3(7f, 3f, 0f), 5, 0.11f);
            }, null, 0.1f, 0.35f, 0.8f);
        }

        [UnityTest]
        public IEnumerator BitsAndPieces()
        {
            yield return Begin(Street + Vector3.forward * 1.2f, Street + new Vector3(0f, 1.1f, -3.4f), Street + Vector3.up * 0.65f, 44f);
            yield return Film("bits", () =>
            {
                Fx.Leaves(Street + new Vector3(-1.9f, 1.7f, 0f));
                Fx.Feathers(Street + new Vector3(-0.7f, 1.3f, 0f), Vector3.up, 9);
                Fx.Break(PropBits.Crumbs, Street + new Vector3(0.6f, 0.15f, 0f), new Vector3(0f, -6f, 0f), new Color(0.93f, 0.60f, 0.66f));
                Fx.Break(PropBits.WoodChips, Street + new Vector3(1.8f, 0.2f, 0f), new Vector3(0f, -6f, 0f), new Color(0.80f, 0.58f, 0.35f));
            }, null, 0.12f, 0.4f, 1.3f);
        }

        [UnityTest]
        public IEnumerator SplashInTheBay()
        {
            Vector3 at = new Vector3(-50f, -1.2f, -24f);
            yield return Begin(Street, at + new Vector3(-6.5f, 2.2f, -2f), at + Vector3.up * 0.8f, 42f);
            yield return Film("splash", () =>
            {
                Fx.Splash(at);
                Fx.Plop(at + new Vector3(0.5f, 0f, -2.6f), 12);
            }, null, 0.1f, 0.35f, 0.6f, 1f);
        }

        [UnityTest]
        public IEnumerator LightAndAir()
        {
            yield return Begin(Street + Vector3.forward * 1.2f, Street + new Vector3(0f, 1.1f, -3.4f), Street + Vector3.up * 0.65f, 44f);
            yield return Film("light", () =>
            {
                Fx.Flash(Street + new Vector3(-0.8f, 1.3f, 0f), 1f);
                Fx.Sparks(Street + new Vector3(-1.8f, 0.4f, 0f));
            }, () => { if (Time.frameCount % 2 == 0) Fx.Gust(Street + new Vector3(0.2f, 1f, 0f), new Vector3(0.9f, -0.42f, 0f).normalized); }, 0.07f, 0.25f, 0.8f);
        }

        [UnityTest]
        public IEnumerator Tools()
        {
            yield return Begin(Street + Vector3.forward * 2f, Street + new Vector3(0f, 1.7f, -7f), Street + Vector3.up * 0.6f, 42f);
            yield return Film("tools", null, () =>
            {
                Fx.Extinguish(Street + new Vector3(-1f, 1f, 0f), new Vector3(-0.95f, -0.3f, 0f).normalized);
                Fx.Hose(Street + new Vector3(1f, 1f, 0f), new Vector3(0.6f, 0.25f, 0f).normalized, 0.02f);
                if (Time.frameCount % 2 == 0) Fx.Saw(Street + new Vector3(0f, 0.7f, -0.5f), Vector3.left);
            }, 0.3f, 1.2f);
        }

        [UnityTest]
        public IEnumerator ChimneyAndFountain()
        {
            Vector3 fountain = new Vector3(-54.6f, 0f, 19.5f);
            yield return Begin(fountain + new Vector3(4f, 0.4f, -4f), fountain + new Vector3(1.5f, 2.6f, -8f), fountain + Vector3.up * 1.5f, 42f);
            yield return Film("fountain", null, null, 2f);
            Transform chimney = null;
            foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>())
            {
                if (t.name.StartsWith("Chimney_", StringComparison.OrdinalIgnoreCase))
                {
                    chimney = t;
                }
            }
            Assert.IsNotNull(chimney, "no chimney");
            StyleCapture.Frame(chimney.position + new Vector3(-6f, 1.5f, -5f), chimney.position + new Vector3(1f, 1.2f, 0f), 42f);
            yield return Film("chimney", null, null, 6f);
        }

        /// <summary>Effects are asked for many times a second, so asking may not leave garbage behind.</summary>
        [UnityTest]
        public IEnumerator AskingForAnEffectAllocatesNothing()
        {
            yield return Begin(Street, Street + new Vector3(0f, 1.5f, -6.5f), Street + Vector3.up * 0.6f, 40f);
            Action all = () =>
            {
                Fx.Puff(Street, 4, 0.28f);
                Fx.Ring(Street, 10, 0.28f, 0.3f);
                Fx.Leaves(Street);
                Fx.Feathers(Street, Vector3.up, 3);
                Fx.Break(PropBits.WoodChips, Street, Vector3.down, Color.white);
                Fx.Drop(Street, Vector3.up, 0f);
                Fx.Gust(Street + Vector3.up, Vector3.down);
                Fx.Smoke(Street);
                Fx.Sparks(Street);
            };
            all();
            Assert.That(() => all(), Is.Not.AllocatingGCMemory());
        }

        /// <summary>The game itself asks for these: a fall from a roof onto the street, then one off the pier.</summary>
        [UnityTest]
        public IEnumerator RealFalls()
        {
            yield return Begin(Street, Street + new Vector3(0f, 1.9f, -8f), Street + Vector3.up, 42f);
            VisualEffect clouds = Fx.transform.Find("Clouds").GetComponent<VisualEffect>();
            int before = clouds.aliveParticleCount;
            game.Ape.Teleport(Street + Vector3.up * 8.5f);
            for (float end = Time.time + 4f; !game.Ape.OnFeet && Time.time < end;)
            {
                yield return Play(0.02f, null);
            }
            yield return Film("real_street", null, null, 0.12f, 0.4f);
            Assert.Greater(most, before + 4, "no dust after a hard landing");

            Vector3 bay = new Vector3(-50f, -1.2f, -24f);
            StyleCapture.Frame(bay + new Vector3(-6.5f, 2.2f, -2f), bay + Vector3.up * 0.8f, 42f);
            VisualEffect water = Fx.transform.Find("Water").GetComponent<VisualEffect>();
            yield return Play(0.3f, null);
            before = water.aliveParticleCount;
            game.Ape.Teleport(bay + Vector3.up * 5f);
            for (float end = Time.time + 4f; water.aliveParticleCount < before + 20 && Time.time < end;)
            {
                yield return Play(0.02f, null);
            }
            Assert.GreaterOrEqual(water.aliveParticleCount, before + 20, "no splash after a fall into the bay");
            yield return Film("real_bay", null, null, 0.1f, 0.35f);
        }
    }
}
