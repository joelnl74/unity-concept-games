using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>Compares two pictures of the same size.</summary>
    public static class PictureDifference
    {
        private const int Cell = 4, Visible = 24;

        /// <summary>
        /// How many pixels across the largest connected patch is that visibly differs, measured as the side of a square of the
        /// same area. share: part of the whole picture that differs, percent. at: where the patch is, from the top left.
        /// </summary>
        public static float LargestPatch(Texture2D a, Texture2D b, out float share, out Vector2Int at)
        {
            Color32[] p = a.GetPixels32(), q = b.GetPixels32();
            int w = a.width, h = a.height, cw = w / Cell, ch = h / Cell, changed = 0;
            var cells = new int[cw * ch];
            for (int i = 0; i < p.Length; i++)
            {
                int d = Mathf.Max(Mathf.Abs(p[i].r - q[i].r), Mathf.Max(Mathf.Abs(p[i].g - q[i].g), Mathf.Abs(p[i].b - q[i].b)));
                if (d <= Visible)
                {
                    continue;
                }
                changed++;
                int x = i % w / Cell, y = i / w / Cell;
                if (x < cw && y < ch)
                {
                    cells[y * cw + x]++;
                }
            }
            share = 100f * changed / p.Length;
            at = default;
            int most = 0;
            var open = new Stack<int>();
            for (int start = 0; start < cells.Length; start++)
            {
                int sum = 0;
                open.Push(start);
                while (open.Count > 0)
                {
                    int c = open.Pop();
                    if (cells[c] < 2)
                    {
                        continue;
                    }
                    sum += cells[c];
                    cells[c] = 0;
                    int x = c % cw, y = c / cw;
                    if (x > 0) open.Push(c - 1);
                    if (x < cw - 1) open.Push(c + 1);
                    if (y > 0) open.Push(c - cw);
                    if (y < ch - 1) open.Push(c + cw);
                }
                if (sum > most)
                {
                    most = sum;
                    at = new Vector2Int(start % cw * Cell, h - 1 - start / cw * Cell);
                }
            }
            return Mathf.Sqrt(most);
        }
    }
}
