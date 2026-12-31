using System.Collections.Generic;
using ConceptGames;
using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>A window that does what it is told at once, on a display of any size.</summary>
    public sealed class FakeWindow : IGameWindow
    {
        public bool IsFullscreen { get; set; }
        public Vector2Int Size { get; set; } = new(1280, 800);
        public Vector2Int Display { get; set; } = new(1920, 1080);
        public IEnumerable<Vector2Int> Modes { get; set; } = new Vector2Int[]
        {
            new(640, 480), new(1024, 768), new(1280, 720), new(1280, 720), new(1280, 1024), new(1600, 900), new(1920, 1080)
        };

        public void Change(Vector2Int size, bool fullscreen)
        {
            Size = size;
            IsFullscreen = fullscreen;
        }
    }
}
