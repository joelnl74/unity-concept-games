using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A spell in the air: the colour of its first element around that of its second.</summary>
    public sealed class FlightView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer outside;
        [SerializeField] private SpriteRenderer inside;

        public void Show(in SpellFlight flight, LookConfig look, float strength, float blend)
        {
            (Element first, Element second) = RecipeRules.Parts(flight.Spell);
            transform.localPosition = Vector2.Lerp(flight.PreviousPosition, flight.Position, blend);
            outside.color = WithStrength(look.OfElement(first), strength);
            inside.color = WithStrength(look.OfElement(second), strength);
        }

        private static Color WithStrength(Color colour, float strength)
        {
            colour.a *= strength;
            return colour;
        }
    }
}
