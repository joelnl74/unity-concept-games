using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ConceptGames
{
    /// <summary>
    /// The real window. Fullscreen is always a borderless window over the whole display: no mode change, so no black screen, no
    /// picture the display cannot show, and nothing that has to be confirmed or taken back. Unity itself remembers size and
    /// mode for the next start.
    /// </summary>
    public sealed class GameWindow : IGameWindow
    {
        private const float ChangeTime = 1f;        // seconds; Unity changes the window some frames after it was asked to

        private Vector2Int askedSize;
        private bool askedFullscreen;
        private float askedUntil = -1f;

        private bool IsChanging => Time.realtimeSinceStartup < askedUntil;

        public bool IsFullscreen => IsChanging ? askedFullscreen : Screen.fullScreen;

        public Vector2Int Size => IsChanging ? askedSize : new Vector2Int(Screen.width, Screen.height);

        public Vector2Int Display
        {
            get
            {
                var display = Screen.mainWindowDisplayInfo;
                return new Vector2Int(display.width, display.height);
            }
        }

        public IEnumerable<Vector2Int> Modes => Screen.resolutions.Select(mode => new Vector2Int(mode.width, mode.height));

        public void Change(Vector2Int size, bool fullscreen)
        {
            askedSize = size;
            askedFullscreen = fullscreen;
            askedUntil = Time.realtimeSinceStartup + ChangeTime;
            Screen.SetResolution(size.x, size.y, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
