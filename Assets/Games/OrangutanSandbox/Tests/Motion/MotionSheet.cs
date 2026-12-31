using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>Small pictures side by side in one file: a column per moment, a row per view.</summary>
    public sealed class MotionSheet
    {
        private const int Wide = 300, High = 330;

        private readonly List<Color32[][]> columns = new List<Color32[][]>();
        private readonly Vector3[] views;       // right, up and ahead of the middle of the body; zero is the camera of the player

        public MotionSheet(params Vector3[] views) => this.views = views;

        /// <summary>Now, round this place in the world.</summary>
        public void Take(Vector3 middle, float yaw, float fov = 34f)
        {
            var column = new Color32[views.Length][];
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i] != Vector3.zero)
                {
                    StyleCapture.Frame(middle + Quaternion.Euler(0f, yaw, 0f) * views[i], middle, fov);
                }
                Texture2D taken = StyleCapture.Read(Wide, High, false);
                column[i] = taken.GetPixels32();
                Object.Destroy(taken);
                StyleCapture.Release();
            }
            columns.Add(column);
        }

        public void Save(string name)
        {
            if (columns.Count == 0)
            {
                return;
            }
            var sheet = new Texture2D(Wide * columns.Count, High * views.Length, TextureFormat.RGB24, false);
            for (int c = 0; c < columns.Count; c++)
            {
                for (int r = 0; r < views.Length; r++)
                {
                    sheet.SetPixels32(c * Wide, (views.Length - 1 - r) * High, Wide, High, columns[c][r]);
                }
            }
            string file = Path.Combine(StyleCapture.Folder, name + ".png");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllBytes(file, sheet.EncodeToPNG());
            Object.Destroy(sheet);
        }
    }
}
