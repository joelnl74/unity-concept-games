using System;

namespace ConceptGames.FourMages
{
    /// <summary>The elements you have typed, the spell they make, and the friend's mark it would finish.</summary>
    public readonly struct RunesViewModel : IEquatable<RunesViewModel>
    {
        private readonly Element first;
        private readonly Element second;
        private readonly Element third;
        /// <summary>A bit for every hidden spell that cannot be cast yet.</summary>
        private readonly int resting;

        /// <summary>Nothing typed yet.</summary>
        public RunesViewModel(int closedCount) : this()
        {
            ClosedCount = closedCount;
        }

        public RunesViewModel(Mage mage, in SpellRecipe spell, in SpellRecipe foreseen, int friendSlot, int closedCount = 0)
        {
            ClosedCount = closedCount;
            Count = mage.RuneCount;
            first = mage.RuneAt(0);
            second = mage.RuneAt(1);
            third = mage.RuneAt(2);
            Spell = spell;
            Foreseen = foreseen;
            FriendSlot = friendSlot;
            resting = 0;
            for (int i = 0; i < HiddenRecipes.Count; i++)
            {
                resting |= mage.IsResting(SpellKind.Pressure + i) ? 1 << i : 0;
            }
        }

        /// <summary>How many of the last elements do not work yet.</summary>
        public int ClosedCount { get; }

        /// <summary>0 to 3.</summary>
        public int Count { get; }

        /// <summary>Means nothing while Count is 0.</summary>
        public SpellRecipe Spell { get; }

        /// <summary>What you and a friend make together by casting now. Means nothing without a friend.</summary>
        public SpellRecipe Foreseen { get; }

        /// <summary>The friend whose mark you would finish.</summary>
        public int FriendSlot { get; }

        public bool HasFriend => Count > 0 && FriendSlot >= 0;

        public Element this[int index] => index switch
        {
            0 => first,
            1 => second,
            2 => third,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

        /// <summary>The spell after one more key. With three typed, the first one falls out.</summary>
        public SpellRecipe After(Element next) => Count switch
        {
            0 => new SpellRecipe(RecipeRules.Single(next), false),
            1 => new SpellRecipe(RecipeRules.Combine(first, next), false),
            2 => Settled(RecipeRules.Typed(first, second, next)),
            _ => Settled(RecipeRules.Typed(second, third, next))
        };

        private SpellRecipe Settled(in SpellRecipe typed)
        {
            bool isResting = HiddenRecipes.IsHidden(typed.Spell) && (resting & (1 << HiddenRecipes.IndexOf(typed.Spell))) != 0;
            return isResting ? HiddenRecipes.PlainOf(typed.Spell) : typed;
        }

        public bool Equals(RunesViewModel other)
        {
            return Count == other.Count && ClosedCount == other.ClosedCount && first == other.first && second == other.second && third == other.third &&
                resting == other.resting && Spell.Spell == other.Spell.Spell && FriendSlot == other.FriendSlot && Foreseen.Spell == other.Foreseen.Spell &&
                Foreseen.IsCharged == other.Foreseen.IsCharged;
        }

        public override bool Equals(object obj) => obj is RunesViewModel other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Count, first, second, third, FriendSlot, Foreseen.Spell, ClosedCount);
    }
}
