using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The pictures and lights of the spells that players have to find themselves.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Secret Looks", fileName = "SecretLooks")]
    public sealed class SecretLooks : ScriptableObject
    {
        [SerializeField, Tooltip("In the order of SpellKind, from Pressure on.")]
        private SecretSpellLook[] spells;
        [SerializeField, Tooltip("In the order of ZoneKind, from FireWhirl on.")]
        private SecretZoneLook[] zones;

        public SecretSpellLook Of(SpellKind spell) => spells[HiddenRecipes.IndexOf(spell)];

        public SecretZoneLook Of(ZoneKind zone) => zones[zone - ZoneKind.FireWhirl];

        public static bool Has(ZoneKind zone) => zone >= ZoneKind.FireWhirl;
    }
}
