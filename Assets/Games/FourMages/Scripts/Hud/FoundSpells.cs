using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The secret spells that the player of this computer has made before. Only the screen asks for them: in the
    /// fight every mage can cast them from the start.
    /// </summary>
    public sealed class FoundSpells
    {
        private const string Key = "FourMages.FoundSpells";

        private readonly bool isKept;
        private int found;

        /// <param name="isKept">False for a test: then it starts empty and nothing is saved.</param>
        public FoundSpells(bool isKept)
        {
            this.isKept = isKept;
            found = isKept ? PlayerPrefs.GetInt(Key, 0) : 0;
        }

        public int Count
        {
            get
            {
                int count = 0;
                for (int i = 0; i < HiddenRecipes.SecretCount; i++)
                {
                    count += (found >> i) & 1;
                }
                return count;
            }
        }

        public bool Has(SpellKind secret) => (found & BitOf(secret)) != 0;

        /// <summary>True when it is new.</summary>
        public bool TryAdd(SpellKind secret)
        {
            if (Has(secret))
            {
                return false;
            }
            found |= BitOf(secret);
            if (isKept)
            {
                PlayerPrefs.SetInt(Key, found);
                PlayerPrefs.Save();
            }
            return true;
        }

        private static int BitOf(SpellKind secret) => 1 << HiddenRecipes.IndexOf(secret);
    }
}
