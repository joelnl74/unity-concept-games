using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace ConceptGames
{
    /// <summary>Short texts that rise from a place in the world and fade. The elements are used again.</summary>
    public sealed class FloatingTexts
    {
        private sealed class Item
        {
            public Label Label;
            public Vector3 World;
            public float Age;
            public bool IsLive;
        }

        private readonly VisualElement layer;
        private readonly VisualTreeAsset template;
        private readonly int most;
        private readonly List<Item> items = new();

        /// <summary>"layer" covers the whole screen, "template" holds one Label.</summary>
        public FloatingTexts(VisualElement layer, VisualTreeAsset template, int most)
        {
            this.layer = layer;
            this.template = template;
            this.most = most;
        }

        /// <summary>Seconds a text stays, and for how many of these at the end it fades.</summary>
        public float Life { get; set; } = 1.3f;
        public float Fade { get; set; } = 0.65f;

        /// <summary>How fast it rises: on the screen in pixels at 1080p, in the world in metres, each per second.</summary>
        public float RisePixels { get; set; }
        public float RiseMetres { get; set; }

        /// <summary>Not shown from further away than this, metres.</summary>
        public float Farthest { get; set; } = float.PositiveInfinity;

        public void Show(Vector3 world, string text, Color colour, float size)
        {
            Item free = null;
            foreach (var item in items)
            {
                if (!item.IsLive)
                {
                    free = item;
                    break;
                }
            }
            if (free == null)
            {
                if (items.Count >= most)
                {
                    return;
                }
                free = new Item { Label = template.Instantiate().Q<Label>() };
                layer.Add(free.Label);
                items.Add(free);
            }
            free.World = world;
            free.Age = 0f;
            free.IsLive = true;
            free.Label.text = text;
            free.Label.style.color = colour;
            free.Label.style.fontSize = size;
            free.Label.style.opacity = 0f;      // Tick puts it in its place first
            free.Label.style.display = DisplayStyle.Flex;
        }

        public void Tick(Camera cam, float seconds)
        {
            foreach (var item in items)
            {
                if (!item.IsLive)
                {
                    continue;
                }
                item.Age += seconds;
                if (item.Age >= Life)
                {
                    item.IsLive = false;
                    item.Label.style.display = DisplayStyle.None;
                    continue;
                }
                var world = item.World + Vector3.up * (item.Age * RiseMetres);
                var from = world - cam.transform.position;
                bool isVisible = Vector3.Dot(from, cam.transform.forward) > 0f && from.sqrMagnitude < Farthest * Farthest;
                item.Label.style.opacity = isVisible ? Mathf.Clamp01((Life - item.Age) / Fade) : 0f;
                if (isVisible && layer.panel != null)
                {
                    var at = RuntimePanelUtils.CameraTransformWorldToPanel(layer.panel, world, cam);
                    item.Label.style.left = at.x;
                    item.Label.style.top = at.y - item.Age * RisePixels;
                }
            }
        }
    }
}
