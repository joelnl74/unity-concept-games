using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What a place pays coins for.</summary>
    public enum RewardKind
    {
        /// <summary>A bin: empty cans.</summary>
        Deposit,
        /// <summary>The hole of the golf course: anything thrown into it from a few steps away.</summary>
        Hole
    }

    /// <summary>A place that pays the player for what they put or throw into it. RewardSpots watches what is thrown; this only knows where the opening is.</summary>
    public sealed partial class RewardSpot : MonoBehaviour
    {
        private const float MostTilt = 0.7f;        // a bin that lies on its side takes nothing: cosine of about 45 degrees

        [AutoStaticsCleanup]
        private static readonly List<RewardSpot> All = new List<RewardSpot>();

        [SerializeField] private RewardKind kind;
        [SerializeField, Tooltip("Middle of the opening, from the foot of this, m.")]
        private Vector3 opening = new Vector3(0f, 0.9f, 0f);
        [SerializeField, Range(0.1f, 2f), Tooltip("As far to the side of it counts, m.")]
        private float radius = 0.45f;
        [SerializeField, Range(0.1f, 2f), Tooltip("As far above and below it counts, m.")]
        private float height = 0.4f;

        /// <summary>Every place that is in the town now.</summary>
        public static IReadOnlyList<RewardSpot> Placed => All;

        public RewardKind Kind => kind;
        public Vector3 Opening => transform.TransformPoint(opening);

        public bool Takes(PropItem prop) => kind == RewardKind.Hole || prop.Drink != null && prop.Drink.IsEmpty;

        public bool Holds(Vector3 point)
        {
            Vector3 from = point - Opening;
            return Mathf.Abs(from.y) < height && from.x * from.x + from.z * from.z < radius * radius && transform.up.y > MostTilt;
        }

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(Opening, new Vector3(radius * 2f, height * 2f, radius * 2f));
        }
    }
}
