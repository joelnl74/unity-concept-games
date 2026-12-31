using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>Measuring only: writes lists and pictures of the town to OSB_SHOTS. Asserts nothing about the game.</summary>
    public partial class TownSurvey
    {
        static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        static string P(Vector3 v) => N(v.x) + "," + N(v.y) + "," + N(v.z);
        static string PathOf(Transform t) { string s = t.name; for (t = t.parent; t != null; t = t.parent) s = t.name + "/" + s; return s; }
        static void Write(string name, string text) { Directory.CreateDirectory(StyleCapture.Folder); File.WriteAllText(Path.Combine(StyleCapture.Folder, name), text); }

        [UnityTest]
        public IEnumerator A_Dump()
        {
            yield return StyleCapture.Load();
            var game = SandboxGame.Instance;
            var sb = new StringBuilder("path,layer,type,min x,y,z,max x,y,z,rendered,tris\n");
            foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(c => c.enabled && !c.isTrigger).OrderBy(c => PathOf(c.transform)))
            {
                var r = c.GetComponent<Renderer>();
                sb.AppendLine(PathOf(c.transform) + "," + c.gameObject.layer + "," + c.GetType().Name + "," + P(c.bounds.min) + "," + P(c.bounds.max) + "," + (r != null && r.enabled) + "," + (c is MeshCollider m ? m.sharedMesh.GetIndexCount(0) / 3 : 0));
            }
            Write("colliders.csv", sb.ToString());
            sb.Clear();
            sb.AppendLine("path,min x,y,z,max x,y,z,collider,materials");
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.enabled).OrderBy(r => PathOf(r.transform)))
                sb.AppendLine(PathOf(r.transform) + "," + P(r.bounds.min) + "," + P(r.bounds.max) + "," + (r.GetComponent<Collider>() != null) + "," + string.Join(";", r.sharedMaterials.Select(m => m == null ? "-" : m.name)));
            Write("renderers.csv", sb.ToString());
            sb.Clear();
            sb.AppendLine("name,path,kind,x,y,z,span,start,end,actions,usable");
            foreach (var g in Object.FindObjectsByType<Grip>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(g => g.name))
                sb.AppendLine(g.Name + "," + PathOf(g.transform) + "," + g.Kind + "," + P(g.Position) + "," + g.IsSpan + "," + P(g.Start).Replace(',', ' ') + "," + P(g.End).Replace(',', ' ') + "," + g.Actions.ToString().Replace(',', '+') + "," + g.IsUsable + "," + game.Level.Grips.Contains(g));
            Write("grips.csv", sb.ToString());
            sb.Clear();
            foreach (var s in Object.FindObjectsByType<ClimbSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None)) sb.AppendLine(PathOf(s.transform) + "," + P(s.transform.position));
            foreach (Transform t in game.Level.Area.transform) sb.AppendLine("area " + t.name + "," + P(t.position) + "," + string.Join(" | ", t.Cast<Transform>().Select(q => P(q.position))));
            Write("other.txt", sb.ToString());
            Assert.Pass();
        }
    }
}
