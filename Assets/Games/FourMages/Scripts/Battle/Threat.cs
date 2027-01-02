using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A part of the floor where an attack is about to land. Everybody can see it and step out of it.</summary>
    public struct Threat
    {
        public bool IsActive;
        public ThreatShape Shape;
        public EnemyKind Kind;
        public Vector2 Place;
        public Vector2 Direction;

        /// <summary>Radius of a circle, length of a cone or a lane.</summary>
        public float Reach;

        /// <summary>Half the opening of a cone in degrees, half the width of a lane in metres.</summary>
        public float Width;
        public float TotalSeconds;
        public float RemainingSeconds;
        public float Damage;

        /// <summary>What it does to other enemies. 0 is nothing.</summary>
        public float EnemyDamage;

        /// <summary>When it stops, the attack stops. Nobody for an attack that comes down by itself.</summary>
        public EnemyId Owner;
        public bool HasOwner;

        /// <summary>Hurts enemies only, so nobody has to be warned.</summary>
        public bool IsHarmless;

        /// <summary>0 when it has just begun, 1 when it lands.</summary>
        public float Share => 1f - Mathf.Clamp01(RemainingSeconds / TotalSeconds);

        /// <summary>1 in the middle, 0 where it is safe. Tells a mage which way is the shortest way out.</summary>
        public float DepthAt(Vector2 point, float room)
        {
            if (!Covers(point, room))
            {
                return 0f;
            }
            Vector2 toPoint = point - Place;
            switch (Shape)
            {
                case ThreatShape.Circle:
                    return 1f - toPoint.magnitude / (Reach + room);
                case ThreatShape.Cone:
                    float fromEdge = (Width - Vector2.Angle(Direction, toPoint)) / Width;
                    return Mathf.Min(1f - toPoint.magnitude / (Reach + room), fromEdge) + 0.1f;
                default:
                    float aside = (toPoint - Direction * Vector2.Dot(toPoint, Direction)).magnitude;
                    return 1f - aside / (Width + room);
            }
        }

        public bool Covers(Vector2 point, float radius)
        {
            Vector2 toPoint = point - Place;
            switch (Shape)
            {
                case ThreatShape.Circle:
                    return toPoint.sqrMagnitude <= (Reach + radius) * (Reach + radius);
                case ThreatShape.Cone:
                    return toPoint.sqrMagnitude <= (Reach + radius) * (Reach + radius) &&
                        Vector2.Angle(Direction, toPoint) <= Width;
                default:
                    float along = Vector2.Dot(toPoint, Direction);
                    float aside = (toPoint - Direction * along).magnitude;
                    return along >= 0f && along <= Reach && aside <= Width + radius;
            }
        }
    }
}
