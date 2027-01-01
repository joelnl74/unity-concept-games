using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>All spells of the slice. An Edit Mode test checks that none is missing.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Spell Book", fileName = "SpellBook")]
    public sealed class SpellBook : ScriptableObject
    {
        [SerializeField, Tooltip("One definition for every spell, in any order.")]
        private SpellDefinition[] spells;

        public int Count => spells.Length;

        public string NameOf(SpellKind kind) => Find(kind).DisplayName;

        /// <summary>The numbers of every spell, at the index of its kind.</summary>
        public SpellSettings[] ToSettings()
        {
            var settings = new SpellSettings[RecipeRules.SpellCount];
            for (int i = 0; i < settings.Length; i++)
            {
                settings[i] = Find((SpellKind)i).ToSettings();
            }
            return settings;
        }

        private SpellDefinition Find(SpellKind kind)
        {
            foreach (SpellDefinition spell in spells)
            {
                if (spell.Kind == kind)
                {
                    return spell;
                }
            }
            throw new MissingReferenceException($"{name} has no spell for {kind}.");
        }
    }
}
