using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace ConceptGames
{
    /// <summary>Fullscreen or window, and its size. Changes work at once; Unity saves them by itself.</summary>
    [AutoStaticsCleanup]
    public static partial class ConceptScreen
    {
        private const string WidthKey = "concept.windowWidth", HeightKey = "concept.windowHeight";
        private const float NarrowestShape = 1.59f;     // 16:10, the narrowest the menus are made for
        private const float FirstWindowShare = 0.8f;    // of the display, for a player who never had a window before

        private static readonly Vector2Int Smallest = new(1280, 720);
        private static readonly Vector2Int[] WindowSizes =
        {
            new(1280, 720), new(1280, 800), new(1366, 768), new(1600, 900), new(1680, 1050), new(1920, 1080), new(1920, 1200),
            new(2560, 1080), new(2560, 1440), new(2560, 1600), new(3440, 1440), new(3840, 2160)
        };

        private static IGameWindow window;

        /// <summary>For tests, which must not touch a real window.</summary>
        public static IGameWindow Window { get => window ??= new GameWindow(); set => window = value; }

        public static Vector2Int Size => Window.Size;

        public static bool IsFullscreen
        {
            get => Window.IsFullscreen;
            set
            {
                if (value == Window.IsFullscreen)
                {
                    return;
                }
                if (value)
                {
                    PlayerPrefs.SetInt(WidthKey, Window.Size.x);
                    PlayerPrefs.SetInt(HeightKey, Window.Size.y);
                }
                Window.Change(value ? Window.Display : LastWindow(), value);
            }
        }

        /// <summary>The next larger or smaller size. False when there is none.</summary>
        public static bool StepSize(int direction)
        {
            var sizes = Offer(Window.IsFullscreen, Window.Modes, Window.Display);
            int now = Order(Window.Size);
            int next = direction > 0 ? sizes.FindIndex(size => Order(size) > now) : sizes.FindLastIndex(size => Order(size) < now);
            if (next < 0)
            {
                return false;
            }
            Window.Change(sizes[next], Window.IsFullscreen);
            return true;
        }

        /// <summary>The sizes to choose from, smallest first: a window stays smaller than its display, fullscreen always has the display's own size.</summary>
        public static List<Vector2Int> Offer(bool fullscreen, IEnumerable<Vector2Int> modes, Vector2Int display)
        {
            var sizes = fullscreen
                ? modes.Where(size => size.x / (float)size.y >= NarrowestShape && size.x >= Smallest.x && size.y >= Smallest.y).Append(display)
                : WindowSizes.Where(size => size.x < display.x && size.y < display.y).DefaultIfEmpty(Smallest);
            return sizes.Distinct().OrderBy(Order).ToList();
        }

        private static Vector2Int LastWindow()
        {
            var display = Window.Display;
            var last = new Vector2Int(PlayerPrefs.GetInt(WidthKey), PlayerPrefs.GetInt(HeightKey));
            if (last.x > 0 && last.y > 0 && last.x <= display.x && last.y <= display.y)
            {
                return last;
            }
            var sizes = Offer(false, Window.Modes, display);
            int fitting = sizes.FindLastIndex(size => size.x <= display.x * FirstWindowShare && size.y <= display.y * FirstWindowShare);
            return sizes[Mathf.Max(fitting, 0)];
        }

        // more pixels is larger; the width decides between equals
        private static int Order(Vector2Int size) => size.x * size.y + size.x;
    }
}
