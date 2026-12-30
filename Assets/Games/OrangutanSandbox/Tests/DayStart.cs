using NUnit.Framework;
using UnityEngine.SceneManagement;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Every test here plays at the starting hour with the clock standing still, so pictures and measurements stay comparable
    /// however long a test takes. A test about the time lets the clock go itself: SandboxGame.Instance.Day.Release().
    /// </summary>
    [SetUpFixture]
    public class DayStart
    {
        [OneTimeSetUp]
        public void HoldEveryScene() => SceneManager.sceneLoaded += Hold;

        [OneTimeTearDown]
        public void Stop() => SceneManager.sceneLoaded -= Hold;

        static void Hold(Scene scene, LoadSceneMode mode)
        {
            var game = SandboxGame.Instance;
            if (game != null && game.Day != null) game.Day.Hold(game.Day.Config.StartHour);
        }
    }
}
