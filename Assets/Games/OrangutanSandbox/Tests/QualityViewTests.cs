using System.Collections;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The main street at every quality level: one picture each and what it costs, three times in turns, because other
    /// programs take their share. The numbers go to cost.txt when OSB_SHOTS is set.
    /// </summary>
    public class QualityViewTests
    {
        private const int Repeats = 3;

        private KeptDisplay kept;

        [SetUp]
        public void Keep() => kept = new KeptDisplay();

        [TearDown]
        public void PutBack()
        {
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            kept.Dispose();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Street()
        {
            yield return StyleCapture.Load();
            SandboxGame game = SandboxGame.Instance;
            game.Ape.Teleport(new Vector3(-57.2f, 0.1f, -0.3f));
            game.Cart.Place(new Vector3(-53.2f, 0.05f, -1.9f), Quaternion.Euler(0f, 96f, 0f));
            yield return StyleCapture.Wait(1f);
            StyleCapture.Frame("View_Street");
            Time.timeScale = 0f;        // the same moment in every picture
            for (int round = 0; round < Repeats; round++)
            {
                for (int level = 0; level < QualitySettings.count; level++)
                {
                    ConceptSettings.Quality = level;
                    yield return null;
                    yield return null;
                    string name = "quality_" + QualitySettings.names[level];
                    if (round == 0)
                    {
                        StyleCapture.Shot(name, 1920, 1080, false);
                        yield return null;      // the draws of a frame are counted together
                    }
                    StyleCapture.Cost(name, 90);
                }
            }
            Time.timeScale = 1f;
        }
    }
}
