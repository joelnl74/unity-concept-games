using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Something that happened in the last step. The fight writes them, everything around it only reads.</summary>
    public struct BattleEvent
    {
        public BattleEventKind Kind;
        public SpellKind Spell;
        public int Slot;
        public Vector2 From;
        public Vector2 To;
        public float Radius;

        /// <summary>Only for an enemy that died: what it was.</summary>
        public EnemyKind Enemy;

        /// <summary>Only for a combo: the mage whose mark was finished.</summary>
        public int SetterSlot;

        /// <summary>Only for a combo: how many marks of friends went into it.</summary>
        public int Marks;

        public bool IsPartyCombo => Kind == BattleEventKind.Combo && SetterSlot != Slot;
    }
}
