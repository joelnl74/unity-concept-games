using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Lays the shape of every figure on the floor, away from the strongest light beside it.</summary>
    public sealed class ThrownShadows : MonoBehaviour
    {
        private const float TooClose = 0.5f;
        private const float Weakest = 0.04f;

        [SerializeField] private SpriteRenderer shadowPrefab;
        [SerializeField, Min(1), Tooltip("The most at the same time.")]
        private int capacity = 90;

        private readonly List<ShadowLight> lights = new List<ShadowLight>();
        private LightingConfig config;
        private SpriteRenderer[] shadows;
        private int used;
        private int usedBefore;

        public void Init(LightingConfig lightingConfig)
        {
            config = lightingConfig;
            shadows = new SpriteRenderer[capacity];
            for (int i = 0; i < capacity; i++)
            {
                shadows[i] = Instantiate(shadowPrefab, transform);
                shadows[i].enabled = false;
            }
        }

        public void Begin()
        {
            lights.Clear();
            used = 0;
        }

        public void AddLight(in ShadowLight light)
        {
            if (light.Strength > Weakest)
            {
                lights.Add(light);
            }
        }

        /// <summary>Call after all lights are in.</summary>
        public void AddFigure(SpriteRenderer figure)
        {
            if (used == capacity || lights.Count == 0)
            {
                return;
            }
            Vector2 feet = figure.transform.position;
            float strongest = 0f;
            ShadowLight source = default;
            foreach (ShadowLight light in lights)
            {
                float here = light.At(feet);
                if (here > strongest)
                {
                    strongest = here;
                    source = light;
                }
            }
            Vector2 away = feet - source.Place;
            if (strongest > Weakest && away.sqrMagnitude > TooClose * TooClose)
            {
                Lay(shadows[used++], figure.sprite, feet, away, source.Reach, strongest);
            }
        }

        public void End()
        {
            for (int i = used; i < usedBefore; i++)
            {
                shadows[i].enabled = false;
            }
            usedBefore = used;
        }

        private void Lay(SpriteRenderer shadow, Sprite shape, Vector2 feet, Vector2 away, float reach, float strength)
        {
            float length = Mathf.Lerp(config.ShortestShadow, config.LongestShadow, away.magnitude / reach);
            length = Mathf.Min(length, config.LongestMetres / shape.bounds.size.y);
            shadow.enabled = true;
            shadow.sprite = shape;
            shadow.transform.SetPositionAndRotation(
                feet, Quaternion.Euler(0f, 0f, Mathf.Atan2(away.y, away.x) * Mathf.Rad2Deg - 90f));
            shadow.transform.localScale = new Vector3(1f, length, 1f);
            Color colour = config.ShadowColour;
            colour.a = config.ShadowStrength * Mathf.Clamp01(strength);
            shadow.color = colour;
        }
    }
}
