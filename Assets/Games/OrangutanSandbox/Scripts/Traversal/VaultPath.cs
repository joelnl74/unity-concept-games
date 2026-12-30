using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The way over a low obstacle: at a steady speed ahead, rising until the middle of its top, flat to its far edge and then
    /// falling freely. It ends as soon as the body is past that edge; from there on it is an ordinary landing.
    /// </summary>
    public sealed class VaultPath
    {
        private const float FallsBefore = 0.1f;     // m before the far edge
        private const float ClearOfEdge = 0.04f;

        private Vector3 start, over, hand;
        private float speed, gone, middle, fallsAt, endsAt, top, height, falling;

        public Vector3 Over => over;
        /// <summary>On top of the obstacle, where the hand goes.</summary>
        public Vector3 Hand => hand;
        public float Share => endsAt > 0f ? Mathf.Clamp01(gone / endsAt) : 0f;
        public bool IsDone => gone >= endsAt;
        public Vector3 Feet => start + over * gone + Vector3.up * height;
        public Vector3 Velocity { get; private set; }

        /// <param name="centreAboveFeet">Of the body, m.</param>
        /// <param name="crest">Highest spot of the obstacle above the feet, m.</param>
        public void Begin(Vector3 feet, float speedAhead, float centreAboveFeet, float radius, float handSide, in ObstacleInfo found, float crest, ClimbConfig config)
        {
            start = feet;
            over = found.Over;
            speed = speedAhead;
            gone = height = falling = 0f;
            float edge = Mathf.Max(0f, Vector3.Dot(found.Edge - feet, over));
            middle = edge + found.Thickness * 0.5f;
            fallsAt = Mathf.Max(middle, edge + found.Thickness - FallsBefore);
            endsAt = edge + found.Thickness + radius + ClearOfEdge;
            top = Mathf.Max(0f, crest + config.VaultClearance - centreAboveFeet);
            hand = found.Edge + over * Mathf.Min(0.14f, found.Thickness * 0.5f) + Vector3.Cross(Vector3.up, over) * (handSide * 0.16f);
            Velocity = over * speed;
        }

        public void Advance(float dt, float gravity)
        {
            float before = height;
            gone += speed * dt;
            if (gone < fallsAt)
            {
                height = top * Mathf.Sin(Mathf.PI * 0.5f * Mathf.Clamp01(gone / Mathf.Max(middle, 0.01f)));
            }
            else
            {
                falling -= gravity * dt;
                height += falling * dt;
            }
            Velocity = over * speed + Vector3.up * ((height - before) / dt);
        }
    }
}
