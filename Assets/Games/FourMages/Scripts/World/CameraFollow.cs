using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Keeps your mage in view and stops a little past the edge of the floor.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        /// <summary>Floor farther to the side does not count, metres.</summary>
        private const float SideReach = 12f;

        [SerializeField, Tooltip("Who it follows until the game says which hero is yours.")]
        private Transform target;
        [SerializeField, Min(0f), Tooltip("Time to catch up with the mage, seconds.")]
        private float catchUpSeconds = 0.12f;
        [SerializeField, Tooltip("How far past the floor you can see, metres. Keeps a mage by the wall clear of the on-screen info.")]
        private Vector2 edge = new Vector2(9f, 7f);

        [SerializeField, Min(0f), Tooltip("How far the picture moves toward where you aim, as a share of the distance.")]
        private float aimShare = 0.16f;
        [SerializeField, Min(0f), Tooltip("The farthest it moves that way, metres.")]
        private float largestAimShift = 2f;
        [SerializeField, Min(0f), Tooltip("How far you stand above the middle, metres. Keeps the party clear of the key bar.")]
        private float lift = 0.8f;

        [SerializeField, Min(0f), Tooltip("How far the picture moves toward a boss, as a share of the distance.")]
        private float bossShare = 0.4f;
        [SerializeField, Min(0f), Tooltip("The farthest it moves toward a boss, metres.")]
        private float largestBossShift = 4f;
        [SerializeField, Min(0.1f), Tooltip("Metres per second.")]
        private float bossShiftSpeed = 5f;

        [SerializeField, Min(0f), Tooltip("The farthest it moves up to show something tall whole, metres.")]
        private float largestSightShift = 3f;
        [SerializeField, Min(0.1f), Tooltip("How fast it moves up for that, or when the floor below ends, metres per second.")]
        private float floorShiftSpeed = 6f;

        [SerializeField, Min(0f), Tooltip("The strongest shake, metres.")]
        private float largestShake = 0.35f;
        [SerializeField, Min(0.01f), Tooltip("Seconds until a shake is over.")]
        private float shakeSeconds = 0.25f;

        private Camera view;
        private Vector2 limit;
        private Vector2 velocity;
        private Vector2 centre;
        private float shake;
        private Vector2 aimPoint;
        private Vector2? bossPlace;
        private Vector2 bossShift;
        private WalkGrid floor;
        private float belowFloor;
        private float lowestFloor;
        private float? sightTop;
        private float sightShift;

        private void Awake()
        {
            view = GetComponent<Camera>();
            centre = transform.position;
        }

        /// <param name="share">A part of the screen, 0 to 1 from the lower left.</param>
        public Rect PlaceOf(in Rect share)
        {
            Vector2 half = new Vector2(view.orthographicSize * view.aspect, view.orthographicSize);
            Vector2 corner = (Vector2)transform.position - half;
            return new Rect(corner + Vector2.Scale(share.position, half * 2f), Vector2.Scale(share.size, half * 2f));
        }

        /// <summary>The picture jumps there, because the screen is dark between two rooms.</summary>
        /// <param name="grid">Null for a room without a map.</param>
        /// <param name="darknessBelow">How much it shows below the lowest floor in sight, metres.</param>
        public void Enter(Vector2 arenaHalfSize, Vector2 place, WalkGrid grid, float darknessBelow)
        {
            floor = grid;
            belowFloor = darknessBelow;
            lowestFloor = FindLowestFloor(place);
            var visible = new Vector2(view.orthographicSize * view.aspect, view.orthographicSize);
            limit = Vector2.Max(Vector2.zero, arenaHalfSize + edge - visible);
            centre = KeepInside(KeepAboveDarkness(place));
            velocity = Vector2.zero;
            bossShift = Vector2.zero;
            sightShift = 0f;
        }

        /// <summary>Your own hero. In a party that is not always the first one.</summary>
        public void Follow(Transform hero) => target = hero;

        /// <summary>A stronger shake replaces a weaker one. They never add up, so a big fight stays calm.</summary>
        public void Shake(float metres) => shake = Mathf.Max(shake, Mathf.Min(metres, largestShake));

        /// <summary>You see a little more of the side you aim at.</summary>
        public void LookAt(Vector2 point) => aimPoint = point;

        /// <summary>Keeps a boss in the picture as well. Null: there is none.</summary>
        public void KeepInView(Vector2? boss) => bossPlace = boss;

        /// <summary>The picture reaches at least this high, if that is not too far away. Null: no wish.</summary>
        public void ShowUpTo(float? top) => sightTop = top;

        private void LateUpdate()
        {
            Vector2 wanted = target.position;
            wanted += Vector2.ClampMagnitude((aimPoint - wanted) * aimShare, largestAimShift);
            Vector2 wantedShift = bossPlace is Vector2 boss
                ? Vector2.ClampMagnitude((boss - (Vector2)target.position) * bossShare, largestBossShift)
                : Vector2.zero;
            bossShift = Vector2.MoveTowards(bossShift, wantedShift, bossShiftSpeed * Time.deltaTime);
            wanted += bossShift + Vector2.down * lift;
            float missing = sightTop is float top ? Mathf.Clamp(top - view.orthographicSize - wanted.y, 0f, largestSightShift) : 0f;
            sightShift = Mathf.MoveTowards(sightShift, missing, floorShiftSpeed * Time.deltaTime);
            wanted.y += sightShift;
            lowestFloor = Mathf.MoveTowards(lowestFloor, FindLowestFloor(target.position), floorShiftSpeed * Time.deltaTime);
            centre = Vector2.SmoothDamp(centre, KeepInside(KeepAboveDarkness(wanted)), ref velocity, catchUpSeconds);
            shake = Mathf.MoveTowards(shake, 0f, largestShake / shakeSeconds * Time.deltaTime);
            Vector2 shown = Time.deltaTime > 0f ? centre + Random.insideUnitCircle * shake : centre;
            transform.position = new Vector3(shown.x, shown.y, transform.position.z);
        }

        private float FindLowestFloor(Vector2 place)
        {
            return floor == null ? 0f : FloorFrame.LowestFloor(floor, place, new Vector2(SideReach, view.orthographicSize + lift));
        }

        private Vector2 KeepAboveDarkness(Vector2 point)
        {
            if (floor != null)
            {
                point.y = Mathf.Max(point.y, lowestFloor - belowFloor + view.orthographicSize);
            }
            return point;
        }

        private Vector2 KeepInside(Vector2 point)
        {
            return new Vector2(Mathf.Clamp(point.x, -limit.x, limit.x), Mathf.Clamp(point.y, -limit.y, limit.y));
        }
    }
}
