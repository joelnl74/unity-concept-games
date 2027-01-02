using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Which spells on the floor are old news. As soon as something newer lands on one or lies over it, it stays faint
    /// until it is gone, so that the newest spell is the one you see and nothing piles up on the heroes.
    /// </summary>
    public sealed class GroundLayers
    {
        private readonly SpellZone[] known;
        private readonly int[] numbers;
        private readonly bool[] isOlder;
        private int latest;

        public GroundLayers(int capacity)
        {
            known = new SpellZone[capacity];
            numbers = new int[capacity];
            isOlder = new bool[capacity];
        }

        public bool IsUnderNewer(int index) => isOlder[index];

        /// <summary>A spell landed. Call it before <see cref="Show"/>, which adds what this spell itself leaves on the floor.</summary>
        public void Land(SpellKind spell, Vector2 place, float radius)
        {
            for (int i = 0; i < known.Length; i++)
            {
                // A volcano hits again and again, and must not hide itself
                bool isSame = known[i].Spell == spell;
                isOlder[i] |= known[i].IsActive && !isSame && (known[i].Position - place).magnitude < radius + known[i].Radius;
            }
        }

        public void Show(SpellZone[] zones)
        {
            for (int i = 0; i < known.Length; i++)
            {
                if (IsNew(known[i], zones[i]))
                {
                    numbers[i] = ++latest;
                    isOlder[i] = false;
                }
                known[i] = zones[i];
            }
            for (int i = 0; i < known.Length; i++)
            {
                for (int j = 0; j < known.Length && known[i].IsActive && !isOlder[i]; j++)
                {
                    isOlder[i] = known[j].IsActive && numbers[j] > numbers[i] && IsOver(known[j], known[i]);
                }
            }
        }

        private static bool IsNew(in SpellZone before, in SpellZone now)
        {
            return now.IsActive && (!before.IsActive || before.Kind != now.Kind || before.Spell != now.Spell ||
                before.OwnerSlot != now.OwnerSlot || now.RemainingSeconds > before.RemainingSeconds);
        }

        /// <summary>One of them covers the middle of the other. Two that only touch stay as they are.</summary>
        private static bool IsOver(in SpellZone newer, in SpellZone older)
        {
            return !newer.IsCircle && !older.IsCircle &&
                (newer.Position - older.Position).magnitude < Mathf.Max(newer.Radius, older.Radius);
        }
    }
}
