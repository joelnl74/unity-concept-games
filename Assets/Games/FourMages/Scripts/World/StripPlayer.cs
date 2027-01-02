using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Plays short animations that run once, like a spell that lands or a skeleton that falls apart.</summary>
    public sealed class StripPlayer
    {
        private readonly ImpactView[] views;
        private int next;

        public StripPlayer(ImpactView prefab, Transform parent, int count)
        {
            views = new ImpactView[count];
            for (int i = 0; i < count; i++)
            {
                views[i] = Object.Instantiate(prefab, parent);
                views[i].gameObject.SetActive(false);
            }
        }

        /// <summary>When all are busy, the oldest one stops.</summary>
        /// <param name="isSunk">Under the figures, even when the picture usually stands over them.</param>
        /// <param name="scale">1 is its own size.</param>
        public void Play(SpriteStrip strip, Vector2 place, Color tint, float seconds, bool isSunk = false, float scale = 1f)
        {
            views[next].Play(strip, place, tint, seconds, isSunk, scale);
            next = (next + 1) % views.Length;
        }

        /// <summary>Everything that already plays here becomes fainter and sinks under the figures.</summary>
        public void Weaken(Vector2 place, float radius, float share)
        {
            foreach (ImpactView view in views)
            {
                if (view.IsShown)
                {
                    view.Weaken(place, radius, share);
                }
            }
        }

        public void Tick(float deltaSeconds)
        {
            foreach (ImpactView view in views)
            {
                if (view.IsShown)
                {
                    view.Tick(deltaSeconds);
                }
            }
        }
    }
}
