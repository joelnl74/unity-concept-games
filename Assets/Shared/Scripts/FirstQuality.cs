using System.Text.RegularExpressions;
using UnityEngine;

namespace ConceptGames
{
    /// <summary>
    /// The quality level for the first start, before the player has chosen one. Only a guess from what the computer says about
    /// itself, on the careful side; the settings page has the choice.
    /// </summary>
    public static class FirstQuality
    {
        public const int Low = 0, Medium = 1, High = 2;

        // MB. Cards sold as 6 GB and 4 GB report a little less.
        private const int MemoryForHigh = 5600, MemoryForMedium = 3000;
        private const int FewThreads = 4;

        // Graphics inside the processor share the computer's memory and report any amount of it, so their names have to tell.
        private static readonly Regex Shared = new(
            @"Intel(?!.*Arc.*\b[AB]\d{3})|Radeon(\(TM\))?( (RX )?Vega)?( \d+)? Graphics|Radeon(\(TM\))? \d{3}M|AMD Custom GPU|Adreno|Basic Render|llvmpipe|SwiftShader",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static int Guess() => Guess(SystemInfo.graphicsDeviceName, SystemInfo.graphicsMemorySize, SystemInfo.processorCount);

        public static int Guess(string card, int memory, int threads)
        {
            if (Shared.IsMatch(card))
            {
                return Low;
            }
            int level = memory >= MemoryForHigh ? High : memory >= MemoryForMedium ? Medium : Low;
            return threads <= FewThreads ? Mathf.Min(level, Medium) : level;
        }
    }
}
