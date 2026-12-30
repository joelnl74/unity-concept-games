using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// What the effects cost by day and by night: none, idle, and everything at once in one view. It only measures; the
    /// numbers go to cost.txt when OSB_SHOTS is set.
    /// </summary>
    public class FxCostTests
    {
        private static readonly Vector3 Bay = new Vector3(-50f, -1.2f, -24f);
        private static readonly Vector3 Street = new Vector3(-47.5f, 0.05f, -1.2f);

        private RenderTexture screen;

        [NUnit.Framework.TearDown]
        public void Restore()
        {
            Time.captureFramerate = 0;
            if (screen != null)
            {
                screen.Release();
            }
        }

        [UnityTest]
        public IEnumerator Cost()
        {
            yield return StyleCapture.Load();
            SandboxGame game = SandboxGame.Instance;
            SandboxFx fx = game.Fx;
            game.Ape.Teleport(Street);
            StyleCapture.Frame(Bay + new Vector3(-6.5f, 2.2f, -2f), Bay + Vector3.up * 0.8f, 42f);
            screen = new RenderTexture(836, 470, 24);
            Vector3 air = Bay + Vector3.up * 1.2f;
            foreach (float hour in new[] { 15f, 23f })
            {
                game.Day.Hold(hour);
                yield return Play(game, 0.5f, null);
                for (int round = 0; round < 5; round++)      // in turns, because other programs take their share
                {
                    fx.gameObject.SetActive(false);
                    StyleCapture.Cost(hour + ":00 none", 60);
                    fx.gameObject.SetActive(true);
                    yield return Play(game, 0.2f, null);
                    StyleCapture.Cost(hour + ":00 idle", 60);
                    int frame = 0;
                    yield return Play(game, 0.6f, () =>
                    {
                        if (frame++ % 4 != 0)
                        {
                            return;
                        }
                        fx.Puff(air, 4, 0.28f);
                        fx.Ring(air, 8, 0.28f, 0.3f);
                        fx.Fling(air, Vector3.right * 6f, 5, 0.11f);
                        fx.Leaves(air + Vector3.up);
                        fx.Gust(air, Vector3.right);
                        fx.Smoke(air);
                        fx.Sparks(air);
                        fx.Flash(air, 1f);
                        fx.Plop(Bay + Vector3.right, 12);
                        if (frame % 16 == 1)
                        {
                            fx.Splash(Bay);
                        }
                    });
                    StyleCapture.Cost(hour + ":00 all at once", 60);
                    if (round == 0)
                    {
                        StyleCapture.Shot("cost_" + hour, false);
                    }
                    yield return Play(game, 2.5f, null);
                }
            }
        }

        private IEnumerator Play(SandboxGame game, float seconds, Action everyFrame)
        {
            for (float end = Time.time + seconds; Time.time < end;)
            {
                everyFrame?.Invoke();
                yield return null;
                Camera cam = game.Cam.Cam;
                cam.targetTexture = screen;
                cam.Render();
                cam.targetTexture = null;
            }
        }
    }
}
