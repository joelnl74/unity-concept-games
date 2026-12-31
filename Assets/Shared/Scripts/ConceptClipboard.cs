using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace ConceptGames
{
    /// <summary>
    /// Text the player copies or pastes. A run without a window, which is a test or a build, keeps it to itself: whoever works on the
    /// same computer meanwhile must not lose what they copied.
    /// </summary>
    public static partial class ConceptClipboard
    {
        [AutoStaticsCleanup] private static string own = "";

        public static string Text
        {
            get => Application.isBatchMode ? own : GUIUtility.systemCopyBuffer;
            set
            {
                if (Application.isBatchMode)
                {
                    own = value;
                }
                else
                {
                    GUIUtility.systemCopyBuffer = value;
                }
            }
        }
    }
}
