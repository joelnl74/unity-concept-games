using UnityEditor;
using UnityEngine;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>
    /// What the traversal code sees, drawn in the Scene view. Select the orangutan while the game runs: its reach, every
    /// hold it looked at with the reason for a rejection, where it wants to go and where it would land. Select a ledge or
    /// climb surface, playing or not: the place to stand above it.
    /// </summary>
    internal static class TraversalGizmos
    {
        private static readonly Color Good = new Color(0.3f, 1f, 0.4f);
        private static readonly Color Bad = new Color(1f, 0.35f, 0.3f);
        private static readonly Color Quiet = new Color(0.7f, 0.7f, 0.7f, 0.6f);
        private static readonly Color Picked = new Color(1f, 0.95f, 0.2f);
        private static readonly Color Way = new Color(0.3f, 0.8f, 1f);
        private static readonly BodySize Adult = new BodySize(0.3f, 1.16f);     // the capsule in Orangutan.prefab

        private static GUIStyle label;
        private static OrangutanController explained;

        [InitializeOnLoadMethod]
        private static void Watch()
        {
            Selection.selectionChanged += StopExplaining;
        }

        private static void StopExplaining()
        {
            if (explained != null)
            {
                explained.ExplainsAll = false;
            }
            explained = null;
        }

        [DrawGizmo(GizmoType.Selected | GizmoType.InSelectionHierarchy)]
        private static void DrawOrangutan(OrangutanController ape, GizmoType type)
        {
            if (!Application.isPlaying || ape.Body == null)
            {
                return;
            }
            explained = ape;
            ape.ExplainsAll = true;     // while it is selected every hold is tested, not only those that could still win
            GripQuery query = ape.LastQuery;
            Handles.color = new Color(1f, 1f, 1f, 0.35f);
            Handles.DrawWireDisc(query.ShoulderNow, Vector3.up, query.Reach);
            Handles.DrawWireDisc(query.ShoulderNow, Camera.current != null ? Camera.current.transform.forward : Vector3.forward, query.Reach);
            foreach (GripCandidate candidate in ape.Candidates)
            {
                DrawCandidate(ape, query, candidate);
            }
            Handles.color = Way;
            Handles.DrawDottedLine(query.ShoulderNow, query.ShoulderSoon, 3f);
            if (query.Direction != Vector3.zero)
            {
                Handles.ArrowHandleCap(0, query.ShoulderNow, Quaternion.LookRotation(query.Direction), 1.4f, EventType.Repaint);
            }
            DrawLanding(ape, query.Direction);
        }

        [DrawGizmo(GizmoType.Selected)]
        private static void DrawLedge(Grip grip, GizmoType type)
        {
            if (!grip.Ledge)
            {
                return;
            }
            Vector3 middle = (grip.Start + grip.End) * 0.5f;
            if (grip.SurfaceNormal != Vector3.zero)
            {
                DrawAbove(middle, -grip.SurfaceNormal);
                return;
            }
            // without a wall normal nobody can tell on which side the roof is
            for (int i = 0; i < 4; i++)
            {
                DrawAbove(middle, Quaternion.Euler(0f, 90f * i, 0f) * Vector3.forward);
            }
        }

        [DrawGizmo(GizmoType.Selected)]
        private static void DrawSurface(ClimbSurface surface, GizmoType type)
        {
            if (surface.Top == ClimbTop.Mantle)
            {
                ClimbPoint edge = surface.TopEdge(Vector2.zero);
                DrawAbove(edge.Point, -edge.Normal);
            }
        }

        private static void DrawCandidate(OrangutanController ape, GripQuery query, GripCandidate candidate)
        {
            Grip grip = ape.Registry.Find(candidate.Id);
            Grip chosen = ape.Target != null ? ape.Target : ape.Upcoming;
            Vector3 spot = ape.Target != null ? ape.TargetPoint : ape.UpcomingPoint;
            bool isPicked = grip != null && grip == chosen && (candidate.Point - spot).sqrMagnitude < 0.04f;
            bool isFar = candidate.Rejection == GripRejection.OutOfReach || candidate.Rejection == GripRejection.WrongDirection;
            Handles.color = isPicked ? Picked : candidate.Rejection == GripRejection.None ? Good : isFar ? Quiet : Bad;
            if (!isFar)
            {
                Handles.DrawAAPolyLine(isPicked ? 5f : 2f, query.ShoulderNow, candidate.Point);
            }
            Handles.SphereHandleCap(0, candidate.Point, Quaternion.identity, isPicked ? 0.3f : 0.18f, EventType.Repaint);
            string verdict = candidate.Rejection == GripRejection.None ? (isPicked ? "PICKED " : "ok ") + candidate.Score.ToString("0.0") : candidate.Rejection.ToString();
            DrawLabel(candidate.Point, (grip != null ? grip.Name : candidate.Id.ToString()) + "\n" + verdict, Handles.color);
        }

        private static void DrawLanding(OrangutanController ape, Vector3 direction)
        {
            if (ape.Hold != null)
            {
                Handles.DrawAAPolyLine(4f, ape.Centre, ape.HoldPoint);
                Handles.DrawAAPolyLine(3f, ape.HoldPoint, ape.HoldPoint + ape.HoldVelocity * 0.5f);
                if (LandingQuery.Above(ape.HoldPoint, direction, ape.Size, out ObstacleInfo roof))
                {
                    DrawObstacle(roof, ape.Size);
                }
            }
            else if (ape.OnFeet && LandingQuery.Ahead(ape.transform.position, direction, 2.5f, 0.25f, 1.5f, ape.Size, out ObstacleInfo low))
            {
                DrawObstacle(low, ape.Size);
            }
        }

        private static void DrawAbove(Vector3 lip, Vector3 inward)
        {
            if (LandingQuery.Above(lip, inward, Adult, out ObstacleInfo found))
            {
                DrawObstacle(found, Adult);
            }
        }

        private static void DrawObstacle(ObstacleInfo found, BodySize size)
        {
            Vector3 side = Vector3.Cross(Vector3.up, found.Over) * 0.5f;
            bool hasFarEdge = !float.IsInfinity(found.Thickness);
            Handles.color = Way;
            Handles.DrawAAPolyLine(4f, found.Edge - side, found.Edge + side);
            if (hasFarEdge)
            {
                Vector3 far = found.Edge + found.Over * found.Thickness;
                Handles.DrawAAPolyLine(2f, far - side, far + side);
                Handles.color = found.IsPathClear ? Good : Bad;
                Handles.DrawDottedLine(found.Edge + Vector3.up * 0.4f, far + found.Over * size.Radius + Vector3.up * 0.4f, 3f);
            }
            DrawLabel(found.Edge, found.Height.ToString("0.00") + " m high" + (hasFarEdge ? ", " + found.Thickness.ToString("0.00") + " m thick" : ""), Way);
            DrawSpot(found.Top, size);
            DrawSpot(found.Behind, size);
        }

        private static void DrawSpot(LandingSpot spot, BodySize size)
        {
            if (!spot.HasGround)
            {
                return;
            }
            Handles.color = spot.IsFree ? Good : Bad;
            Vector3 low = spot.Feet + Vector3.up * size.Radius, high = spot.Feet + Vector3.up * (size.Height - size.Radius);
            DrawBall(low, size.Radius);
            DrawBall(high, size.Radius);
            for (int i = 0; i < 4; i++)
            {
                Vector3 out1 = Quaternion.Euler(0f, 90f * i, 0f) * Vector3.forward * size.Radius;
                Handles.DrawLine(low + out1, high + out1);
            }
        }

        private static void DrawBall(Vector3 centre, float radius)
        {
            Handles.DrawWireDisc(centre, Vector3.up, radius);
            Handles.DrawWireDisc(centre, Vector3.right, radius);
            Handles.DrawWireDisc(centre, Vector3.forward, radius);
        }

        private static void DrawLabel(Vector3 at, string text, Color colour)
        {
            label ??= new GUIStyle { fontSize = 11 };
            label.normal.textColor = colour;
            Handles.Label(at + Vector3.up * 0.25f, text, label);
        }
    }
}
