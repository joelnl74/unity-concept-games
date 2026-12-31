using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>
    /// The lost objects that lie in the town: every one lies there once, under a name that can go into saves, on or under
    /// something solid, and can be seen from close by. A part of ProjectCheck. Nothing is ever moved here.
    /// </summary>
    public static class FindChecks
    {
        /// <summary>More air than this between a find and what it lies on shows, m.</summary>
        public const float MostGap = 0.03f;

        private const string Definitions = SandboxLevelTools.Root + "Config/Finds";
        private const string Shelf = "FindsShelf";
        private const float MostSunk = 0.12f;           // m, for most of its foot. A part of it may go deeper: a spike, a rope
        private const float FootHeight = 0.03f;         // what is lower than this belongs to the foot, m
        private const float LeastFoot = 0.08f, FootWidthAt = 0.05f;     // narrower than this, 5 cm up, it does not stand: the chains under a clock, m
        private const float NearCollision = 0.2f;       // drawn slates and ropes lie a little above the collision, m
        private const float LookFrom = 2.1f, LookUp = 0.7f;
        private const int Directions = 16, LeastDirections = 3;

        private static readonly Regex PlaceId = new Regex("^[a-z0-9_]+(\\.[a-z0-9_]+)+$");

        public static void CheckPlaces(List<Finding> found)
        {
            Dictionary<GameObject, FindDefinition> finds = AssetDatabase.FindAssets("t:" + nameof(FindDefinition), new[] { Definitions })
                .Select(g => AssetDatabase.LoadAssetAtPath<FindDefinition>(AssetDatabase.GUIDToAssetPath(g))).Where(f => f.Prefab != null).ToDictionary(f => f.Prefab);
            List<(FindDefinition find, MeshFilter item)> placed = new List<(FindDefinition, MeshFilter)>();
            MeshFilter[] all = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude);
            foreach (MeshFilter item in all)
            {
                GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(item.gameObject);
                if (source != null && finds.TryGetValue(source, out FindDefinition find) && !IsOnShelf(item.transform))
                {
                    placed.Add((find, item));
                }
            }
            if (placed.Count == 0)
            {
                return;     // not the town
            }
            Physics.SyncTransforms();
            HashSet<MeshFilter> items = new HashSet<MeshFilter>(placed.Select(p => p.item));
            foreach ((FindDefinition find, MeshFilter item) in placed.OrderBy(p => p.item.name, System.StringComparer.Ordinal))
            {
                CheckName(item, placed, found);
                if (IsAtRest(find, item, all, items, found))
                {
                    CheckSight(find, item, found);      // one that is sunk in is out of sight too, which is no news
                }
            }
            foreach (FindDefinition find in finds.Values)
            {
                int count = placed.Count(p => p.find == find);
                if (count != 1)
                {
                    found.Add(Finding.On(find, nameof(FindDefinition), FindingSeverity.Error, "", find.DisplayName + " lies in the town " + count + " times.", "place its prefab exactly once."));
                }
            }
        }

        private static bool IsOnShelf(Transform item)
        {
            for (Transform t = item.parent; t != null; t = t.parent)
            {
                if (t.name.StartsWith(Shelf))
                {
                    return true;
                }
            }
            return false;
        }

        private static void CheckName(MeshFilter item, List<(FindDefinition find, MeshFilter item)> placed, List<Finding> found)
        {
            if (!PlaceId.IsMatch(item.name))
            {
                found.Add(Finding.On(item.gameObject, FindingSeverity.Error, "its name is not a place ID, and saves need one.", "name it after the place, such as docks.east.end."));
            }
            else if (placed.Any(p => p.item != item && p.item.name == item.name))
            {
                found.Add(Finding.On(item.gameObject, FindingSeverity.Error, "another find has the same place ID.", "name it after its own place."));
            }
        }

        /// <summary>Compares its foot, and its top, with what is drawn there. What it touches also has to be solid.</summary>
        private static bool IsAtRest(FindDefinition find, MeshFilter item, MeshFilter[] all, HashSet<MeshFilter> finds, List<Finding> found)
        {
            const float above = 0.35f;
            Bounds bounds = item.GetComponent<MeshRenderer>().bounds;
            Bounds around = bounds;
            around.Expand(new Vector3(0.1f, 1f, 0.1f));
            List<Vector3> triangles = Triangles(around, all, finds);

            Mesh mesh = item.sharedMesh;
            float top = mesh.bounds.max.y - FootHeight;
            List<float> below = new List<float>();
            Rect foot = Rect.MinMaxRect(float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
            float over = float.PositiveInfinity;
            foreach (Vector3 corner in mesh.vertices)
            {
                if (corner.y < FootWidthAt)
                {
                    foot = Rect.MinMaxRect(Mathf.Min(foot.xMin, corner.x), Mathf.Min(foot.yMin, corner.z), Mathf.Max(foot.xMax, corner.x), Mathf.Max(foot.yMax, corner.z));
                }
                if (corner.y < FootHeight)
                {
                    below.Add(Distance(item.transform.TransformPoint(corner) + Vector3.up * above, Vector3.down, triangles) - above);
                }
                else if (corner.y > top)
                {
                    over = Mathf.Min(over, Distance(item.transform.TransformPoint(corner) + Vector3.down * MostSunk, Vector3.up, triangles) - MostSunk);
                }
            }
            below.Sort();
            int before = found.Count;
            float gap = below[0], usual = below[below.Count / 2];
            bool canStand = Mathf.Min(foot.width, foot.height) >= LeastFoot;
            if (over > MostGap && (gap > MostGap || !canStand))
            {
                string air = !canStand ? "it has no foot to stand on, and nothing above holds it" : float.IsInfinity(gap) ? "more than " + above + " m above what is below it" : gap.ToString("0.00") + " m above what is below it";
                found.Add(Finding.On(item.gameObject, FindingSeverity.Error, find.DisplayName + " hangs in the air: " + air + ".", canStand ? "set it down, or hang it from something." : "hang it from something."));
            }
            else if (usual < -MostSunk)
            {
                found.Add(Finding.On(item.gameObject, FindingSeverity.Error, find.DisplayName + " is " + (-usual).ToString("0.00") + " m inside what it lies on.", "move it up."));
            }
            else if (!Physics.CheckBox(bounds.center, bounds.extents + Vector3.one * NearCollision, Quaternion.identity, Layers.World, QueryTriggerInteraction.Ignore))
            {
                found.Add(Finding.On(item.gameObject, FindingSeverity.Error, find.DisplayName + " lies on something without collision.", "move it to something an orangutan can stand on or hold."));
            }
            return found.Count == before;
        }

        /// <summary>From two metres away, a little above it, all the way round.</summary>
        private static void CheckSight(FindDefinition find, MeshFilter item, List<Finding> found)
        {
            Bounds bounds = item.GetComponent<MeshRenderer>().bounds;
            Vector3 centre = bounds.center;
            float inside = Mathf.Min(bounds.extents.x, bounds.extents.z);      // the look ends at its outside: something may run up through its middle
            int open = 0;
            for (int i = 0; i < Directions; i++)
            {
                Vector3 eye = centre + Quaternion.Euler(0f, 360f * i / Directions, 0f) * Vector3.forward * LookFrom + Vector3.up * LookUp;
                open += Physics.Linecast(eye, Vector3.MoveTowards(centre, eye, inside), Layers.World, QueryTriggerInteraction.Ignore) ? 0 : 1;
            }
            if (open < LeastDirections)
            {
                found.Add(Finding.On(item.gameObject, FindingSeverity.Error, find.DisplayName + " can be seen from " + open + " of " + Directions + " sides only.", "move it out into the open."));
            }
        }

        /// <summary>Corners of every drawn triangle that comes into the box, three by three.</summary>
        private static List<Vector3> Triangles(Bounds box, MeshFilter[] all, HashSet<MeshFilter> except)
        {
            List<Vector3> triangles = new List<Vector3>();
            foreach (MeshFilter other in all)
            {
                MeshRenderer drawn = other.GetComponent<MeshRenderer>();
                if (other.sharedMesh == null || except.Contains(other) || drawn == null || !drawn.enabled || !drawn.bounds.Intersects(box))
                {
                    continue;
                }
                Matrix4x4 toWorld = other.transform.localToWorldMatrix;
                Vector3[] corners = other.sharedMesh.vertices.Select(v => toWorld.MultiplyPoint3x4(v)).ToArray();
                int[] order = other.sharedMesh.triangles;
                for (int i = 0; i < order.Length; i += 3)
                {
                    Vector3 a = corners[order[i]], b = corners[order[i + 1]], c = corners[order[i + 2]];
                    Vector3 low = Vector3.Min(a, Vector3.Min(b, c)), high = Vector3.Max(a, Vector3.Max(b, c));
                    if (low.x <= box.max.x && high.x >= box.min.x && low.y <= box.max.y && high.y >= box.min.y && low.z <= box.max.z && high.z >= box.min.z)
                    {
                        triangles.Add(a);
                        triangles.Add(b);
                        triangles.Add(c);
                    }
                }
            }
            return triangles;
        }

        /// <summary>To the first triangle along the ray, whichever side of it is drawn. Infinity if there is none.</summary>
        private static float Distance(Vector3 from, Vector3 way, List<Vector3> triangles)
        {
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Vector3 ab = triangles[i + 1] - triangles[i], ac = triangles[i + 2] - triangles[i];
                Vector3 across = Vector3.Cross(way, ac);
                float area = Vector3.Dot(ab, across);
                if (Mathf.Abs(area) < 1e-9f)
                {
                    continue;
                }
                Vector3 to = from - triangles[i];
                float u = Vector3.Dot(to, across) / area;
                Vector3 up = Vector3.Cross(to, ab);
                float v = Vector3.Dot(way, up) / area;
                float distance = Vector3.Dot(ac, up) / area;
                if (u >= 0f && v >= 0f && u + v <= 1f && distance >= 0f && distance < nearest)
                {
                    nearest = distance;
                }
            }
            return nearest;
        }
    }
}
