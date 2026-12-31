using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// Display and accessibility settings of this game. Saved at once, so the start screen and the pause menu each make
    /// their own and see the same values. Sound, quality, fullscreen and screen shake stay in ConceptSettings.
    /// </summary>
    public sealed class SandboxOptions
    {
        public const int SmallestText = 100, LargestText = 150, TextStep = 10;
        public const int DefaultEdge = 5, WidestEdge = 10;
        private const string Prefix = "osb.";
        private const string TextClass = "osb-text-";

        private bool saves = true;
        private int textSize;
        private int screenEdge;
        private bool highContrast;
        private bool reduceMotion;
        private bool reduceFlashes;
        private HudShow map;
        private HudShow job;

        public SandboxOptions()
        {
            textSize = Snap(PlayerPrefs.GetInt(Prefix + "text", SmallestText));
            screenEdge = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "edge", DefaultEdge), 0, WidestEdge);
            highContrast = PlayerPrefs.GetInt(Prefix + "contrast", 0) == 1;
            reduceMotion = PlayerPrefs.GetInt(Prefix + "calm", 0) == 1;
            reduceFlashes = PlayerPrefs.GetInt(Prefix + "flashes", 0) == 1;
            map = (HudShow)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "map", 0), 0, 2);
            job = (HudShow)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "job", 0), 0, 2);
        }

        public event Action Changed;

        /// <summary>Percent.</summary>
        public int TextSize { get => textSize; set { textSize = Snap(value); Save("text", textSize); } }

        /// <summary>Distance of the HUD and menus from each side of the screen, percent.</summary>
        public int ScreenEdge { get => screenEdge; set { screenEdge = Mathf.Clamp(value, 0, WidestEdge); Save("edge", screenEdge); } }

        public bool HighContrast { get => highContrast; set { highContrast = value; Save("contrast", value ? 1 : 0); } }

        /// <summary>No pop, pulse or sway, and no screen shake whatever the shake setting says.</summary>
        public bool ReduceMotion { get => reduceMotion; set { reduceMotion = value; Save("calm", value ? 1 : 0); } }

        /// <summary>No camera flashes, on the screen or in the street.</summary>
        public bool ReduceFlashes { get => reduceFlashes; set { reduceFlashes = value; Save("flashes", value ? 1 : 0); } }

        public HudShow Map { get => map; set { map = value; Save("map", (int)value); } }

        public HudShow Job { get => job; set { job = value; Save("job", (int)value); } }

        /// <summary>From here on changes stay in this object. For tests and for a guest on someone else's machine.</summary>
        public void StopSaving() => saves = false;

        public void Reset()
        {
            TextSize = SmallestText;
            ScreenEdge = DefaultEdge;
            HighContrast = ReduceMotion = ReduceFlashes = false;
            Map = Job = HudShow.WhenNeeded;
        }

        /// <summary>
        /// Gives one screen the chosen text size, contrast and motion. The sizes and colours are in Theme/StyleA.uss.
        /// "safe" is the part of the screen that keeps away from the edges.
        /// </summary>
        public void ApplyTo(VisualElement root, VisualElement safe)
        {
            for (int size = SmallestText; size <= LargestText; size += TextStep)
            {
                root.EnableInClassList(TextClass + size, size == textSize);
            }
            root.EnableInClassList("osb-high-contrast", highContrast);
            root.EnableInClassList("osb-calm", reduceMotion);
            var edge = Length.Percent(screenEdge);
            safe.style.left = edge;
            safe.style.right = edge;
            safe.style.top = edge;
            safe.style.bottom = edge;
        }

        private static int Snap(int percent) => Mathf.Clamp(Mathf.RoundToInt(percent / (float)TextStep) * TextStep, SmallestText, LargestText);

        private void Save(string key, int value)
        {
            if (saves)
            {
                PlayerPrefs.SetInt(Prefix + key, value);
            }
            Changed?.Invoke();
        }
    }
}
