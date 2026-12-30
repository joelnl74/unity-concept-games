using System;
using ConceptGames;
using UnityEngine;

namespace Orangutan.Playtest
{
    /// <summary>
    /// A run started with -osLocal makes no sound, unless -osSound is given too. The game still starts its sounds as usual. Only the
    /// output of this process is held at zero; the volume the player chose is neither changed nor saved.
    /// A build started the normal way never gets this object.
    /// </summary>
    [DefaultExecutionOrder(32000)]      // after everything that could set the volume in the same frame
    public sealed class SilentTestRun : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            if (!LaunchFlags.Read(Environment.GetCommandLineArgs()).IsSilent)
            {
                return;
            }
            ConceptSettings.Apply();    // reads the saved volume now, so that it is not applied over the silence later
            Hold();
            var holder = new GameObject(nameof(SilentTestRun), typeof(SilentTestRun));
            DontDestroyOnLoad(holder);
            Debug.Log("[os-test] silent run: the output volume is held at 0. Add -osSound to hear it.");
        }

        private static void Hold() => AudioListener.volume = 0f;

        private void OnEnable() => ConceptSettings.Changed += Hold;

        private void OnDisable() => ConceptSettings.Changed -= Hold;

        private void LateUpdate() => Hold();
    }
}
