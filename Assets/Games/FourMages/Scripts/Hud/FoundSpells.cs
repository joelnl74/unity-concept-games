using System.Globalization;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The spells that the player of this computer has made before. Only the screen asks for them: in the fight
    /// every mage can cast everything from the start.
    /// </summary>
    public sealed class FoundSpells
    {
        /// <summary>Every spell there is.</summary>
        public const int Total = RecipeRules.SpellCount;

        private const string Key = "FourMages.SpellsMade";
        private const int ElementCount = 4;

        private readonly bool isKept;
        private ulong found;

        /// <param name="isKept">False for a test: then it starts empty and nothing is saved.</param>
        public FoundSpells(bool isKept)
        {
            this.isKept = isKept;
            if (isKept)
            {
                ulong.TryParse(PlayerPrefs.GetString(Key, "0"), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out found);
            }
            // One element alone is no secret: its picture is on the key
            for (int i = 0; i < ElementCount; i++)
            {
                found |= BitOf(RecipeRules.Single((Element)i));
            }
        }

        public int Count
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Total; i++)
                {
                    count += (int)((found >> i) & 1);
                }
                return count;
            }
        }

        public bool Has(SpellKind spell) => (found & BitOf(spell)) != 0;

        /// <summary>True when it is new.</summary>
        public bool TryAdd(SpellKind spell)
        {
            if (Has(spell))
            {
                return false;
            }
            found |= BitOf(spell);
            if (isKept)
            {
                PlayerPrefs.SetString(Key, found.ToString("X", CultureInfo.InvariantCulture));
                PlayerPrefs.Save();
            }
            return true;
        }

        private static ulong BitOf(SpellKind spell) => 1ul << (int)spell;
    }
}
