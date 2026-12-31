using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames
{
    /// <summary>The window of the game and the display it is on. The real one is <see cref="GameWindow"/>; tests bring their own.</summary>
    public interface IGameWindow
    {
        bool IsFullscreen { get; }

        /// <summary>Pixels.</summary>
        Vector2Int Size { get; }

        /// <summary>The whole display, pixels.</summary>
        Vector2Int Display { get; }

        /// <summary>What the display says it can show.</summary>
        IEnumerable<Vector2Int> Modes { get; }

        void Change(Vector2Int size, bool fullscreen);
    }
}
