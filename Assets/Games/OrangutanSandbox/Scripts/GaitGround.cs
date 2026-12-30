using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Looks for the real ground under a hand or foot. Only answers questions, keeps nothing and makes no garbage.</summary>
    public static class GaitGround
    {
        const int Solid = Layers.World | (1 << Layers.Cart);
        const float SteepestNormal = 0.5f;      // y of the normal; steeper than this is a wall

        /// <summary>A hand or foot follows a slope, but not the rounded edge of a kerb or stair: there it lies flat.</summary>
        public static Vector3 Tread(Vector3 normal) => normal.y < 0.78f ? Vector3.up : normal;

        /// <summary>The first solid thing below a point.</summary>
        public static bool Below(Vector3 from, float depth, out RaycastHit hit)
        {
            return Physics.Raycast(from, Vector3.down, out hit, depth, Solid, QueryTriggerInteraction.Ignore) && hit.normal.y > SteepestNormal;
        }

        /// <summary>Pulls a point back in front of the wall between it and the body. Both at knee height.</summary>
        public static Vector3 InFrontOfWalls(Vector3 body, Vector3 point, float gap)
        {
            var way = point - body;
            float far = way.magnitude;
            if (far < 0.01f || !Physics.Raycast(body, way / far, out var hit, far + gap, Solid, QueryTriggerInteraction.Ignore) || hit.normal.y > SteepestNormal)
            {
                return point;
            }
            return body + way * (Mathf.Max(0f, hit.distance - gap) / far);
        }

        /// <summary>Metres that are missing between a point and the wall ahead of it, up to the room asked for.</summary>
        public static float Missing(Vector3 from, Vector3 ahead, float room)
        {
            return Physics.Raycast(from, ahead, out var hit, room, Solid, QueryTriggerInteraction.Ignore) && hit.normal.y < SteepestNormal ? room - hit.distance : 0f;
        }

        /// <summary>What a contact has to move along with. Null for the town itself.</summary>
        public static Transform SupportOf(in RaycastHit hit)
        {
            var body = hit.rigidbody;
            return body != null ? body.transform : null;
        }
    }
}
