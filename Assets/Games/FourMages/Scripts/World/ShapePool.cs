using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Keeps a fixed number of fading shapes. When all are busy, the next one in the row is used again.</summary>
    public sealed class ShapePool
    {
        private readonly List<FadingShape> shapes;
        private int next;

        public ShapePool(FadingShape prefab, Transform parent, int count)
        {
            shapes = new List<FadingShape>(count);
            for (int i = 0; i < count; i++)
            {
                FadingShape shape = Object.Instantiate(prefab, parent);
                shape.gameObject.SetActive(false);
                shapes.Add(shape);
            }
        }

        public FadingShape Take()
        {
            FadingShape shape = shapes[next];
            next = (next + 1) % shapes.Count;
            return shape;
        }

        public void Tick(float deltaSeconds)
        {
            foreach (FadingShape shape in shapes)
            {
                if (shape.IsShown)
                {
                    shape.Tick(deltaSeconds);
                }
            }
        }
    }
}
