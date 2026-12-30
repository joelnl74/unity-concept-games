using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>
    /// Makes the flat grid that Water.shader bends into waves: two-metre squares round the town, stretching out to the
    /// horizon where nobody can get close. The red vertex colour says how much of the swell a point follows, because the
    /// large squares are too coarse for it.
    /// </summary>
    public static class WaterSheet
    {
        const string Path = SandboxLevelTools.Root + "Materials/BaySheet.asset";
        const float Square = 2f, Growth = 1.22f, FineEnough = 3f, TooCoarse = 9f;

        [MenuItem("Concept Games/Orangutan Sandbox/Rebuild The Sheet Of Water", priority = 63)]
        public static void Rebuild()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = "BaySheet" };
            Fill(mesh, Lines(-130f, 170f, -1500f, 1500f), Lines(-110f, 14f, -1500f, 1100f));
            if (isNew) AssetDatabase.CreateAsset(mesh, Path);
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
        }

        /// <summary>Even steps from a to b, then ever larger ones out to the ends.</summary>
        static List<float> Lines(float a, float b, float first, float last)
        {
            var l = new List<float>();
            for (float v = a; v <= b; v += Square) l.Add(v);
            for (float v = a, s = Square * Growth; v > first; s *= Growth) l.Insert(0, v = Mathf.Max(first, v - s));
            for (float v = l[l.Count - 1], s = Square * Growth; v < last; s *= Growth) l.Add(v = Mathf.Min(last, v + s));
            return l;
        }

        static void Fill(Mesh mesh, List<float> xs, List<float> zs)
        {
            int w = xs.Count, h = zs.Count;
            var points = new Vector3[w * h];
            var swell = new Color[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    points[j * w + i] = new Vector3(xs[i], 0f, zs[j]);
                    float cell = Mathf.Max(i + 1 < w ? xs[i + 1] - xs[i] : TooCoarse, j + 1 < h ? zs[j + 1] - zs[j] : TooCoarse);
                    swell[j * w + i] = new Color(Mathf.InverseLerp(TooCoarse, FineEnough, cell), 0f, 0f);
                }
            var triangles = new int[(w - 1) * (h - 1) * 6];
            for (int j = 0, k = 0; j < h - 1; j++)
                for (int i = 0; i < w - 1; i++)
                {
                    int a = j * w + i;
                    triangles[k++] = a; triangles[k++] = a + w; triangles[k++] = a + 1;
                    triangles[k++] = a + 1; triangles[k++] = a + w; triangles[k++] = a + w + 1;
                }
            mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = points;
            mesh.colors = swell;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }
    }
}
