using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// A spell in the air: its first element in front and its other elements behind it. Something that falls from
    /// the sky shows its place on the floor instead, and comes straight down.
    /// </summary>
    public sealed class FlightView : MonoBehaviour
    {
        private const float FramesPerSecond = 14f;

        [SerializeField, Tooltip("From front to back.")]
        private SpriteRenderer[] parts;
        [SerializeField] private SpriteRenderer falling;
        [SerializeField] private SpriteRenderer target;
        [SerializeField, Min(0f), Tooltip("How fast it comes down, metres per second.")]
        private float fallSpeed = 24f;
        [SerializeField] private Light2D glow;

        public void Show(in SpellFlight flight, LookConfig look, float strength, float blend)
        {
            Element[] elements = RecipeRules.ElementsOf(flight.Spell);
            var shown = new Color(1f, 1f, 1f, strength);
            transform.localPosition = Vector2.Lerp(flight.PreviousPosition, flight.Position, blend);
            SpriteStrip fall = look.MeteorFall;
            SpriteStrip place = look.MeteorTarget;
            if (HiddenRecipes.IsSecret(flight.Spell))
            {
                fall = look.Secrets.Of(flight.Spell).Fall;
                place = look.Secrets.Of(flight.Spell).Target;
            }
            bool isSeen = flight.IsFalling && !fall.IsEmpty;
            falling.enabled = isSeen;
            target.enabled = isSeen;
            glow.enabled = isSeen || !flight.IsFalling;
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].enabled = !flight.IsFalling && i < elements.Length;
                if (parts[i].enabled)
                {
                    parts[i].sprite = look.FlightOf(elements[i]).Loop(Time.time + i * 0.1f, FramesPerSecond);
                    parts[i].color = shown;
                }
            }
            glow.color = look.OfElement(elements[0]);
            if (flight.IsFalling)
            {
                transform.localRotation = Quaternion.identity;
                if (!isSeen)
                {
                    return;
                }
                falling.sprite = fall.Loop(Time.time, FramesPerSecond);
                falling.transform.localPosition = new Vector3(0f, flight.FuseSeconds * fallSpeed);
                target.sprite = place.Loop(Time.time, FramesPerSecond);
                return;
            }
            Vector2 along = flight.Position - flight.PreviousPosition;
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
        }
    }
}
