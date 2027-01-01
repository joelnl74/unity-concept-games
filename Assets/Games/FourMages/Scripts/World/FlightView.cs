using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ConceptGames.FourMages
{
    /// <summary>A spell in the air: its first element in front, and a mixed spell drags its second element behind it.</summary>
    public sealed class FlightView : MonoBehaviour
    {
        private const float FramesPerSecond = 14f;

        [SerializeField] private SpriteRenderer front;
        [SerializeField] private SpriteRenderer behind;
        [SerializeField] private Light2D glow;

        public void Show(in SpellFlight flight, LookConfig look, float strength, float blend)
        {
            (Element first, Element second) = RecipeRules.Parts(flight.Spell);
            transform.localPosition = Vector2.Lerp(flight.PreviousPosition, flight.Position, blend);
            Vector2 along = flight.Position - flight.PreviousPosition;
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
            var shown = new Color(1f, 1f, 1f, strength);
            front.sprite = look.FlightOf(first).Loop(Time.time, FramesPerSecond);
            front.color = shown;
            behind.enabled = first != second;
            behind.sprite = look.FlightOf(second).Loop(Time.time, FramesPerSecond);
            behind.color = shown;
            glow.color = look.OfElement(first);
        }
    }
}
