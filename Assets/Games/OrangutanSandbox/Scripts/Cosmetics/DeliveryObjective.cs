using System.Collections.Generic;
using ConceptGames;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Bring props of certain kinds to a place: carried, thrown or blown there, that is up to the player. Each one counts once
    /// it has come to rest and keeps counting, even when a gull takes it away again. In co-op everybody who is near when the
    /// last one arrives has done it.
    /// </summary>
    public sealed class DeliveryObjective : CosmeticObjective
    {
        [Header("The delivery")]
        [SerializeField, Tooltip("What is asked for. Any of these.")]
        private PropDefinition[] wanted = { };
        [SerializeField, Range(1, 20), Tooltip("How many.")]
        private int needed = 3;
        [SerializeField, Tooltip("Where they have to go: the middle of a box that turns with this object.")]
        private Transform zone;
        [SerializeField, Tooltip("Size of that box, metres.")]
        private Vector3 zoneSize = Vector3.one;
        [SerializeField, Range(0.1f, 5f), Tooltip("Slower than this is at rest, m/s.")]
        private float restSpeed = 0.6f;
        [SerializeField, Range(0f, 3f), Tooltip("Time at rest before it counts, seconds.")]
        private float restTime = 0.3f;
        [SerializeField, Range(5f, 60f), Tooltip("A player farther away than this had no part in it, metres.")]
        private float nearRange = 25f;
        [SerializeField, Tooltip("Said after each one but the last. {0} is how many there are, {1} how many are needed.")]
        private string countText = "{0} of {1}";

        /// <summary>Metres from which something can be put down in the place it has to go to.</summary>
        private const float PutDownRange = 3f;

        private readonly HashSet<PropItem> delivered = new HashSet<PropItem>();
        private readonly Dictionary<PropItem, float> resting = new Dictionary<PropItem, float>();

        public int Delivered => delivered.Count;
        public int Needed => needed;
        public Vector3 Zone => zone.position;

        /// <summary>True when somebody with these feet stands at a place that still waits for what he carries. The Interact key puts it down there.</summary>
        public static bool IsAwaited(PropItem prop, Vector3 feet)
        {
            foreach (CosmeticObjective objective in Placed)
            {
                if (objective is DeliveryObjective delivery && delivery.isActiveAndEnabled && delivery.delivered.Count < delivery.needed
                    && delivery.IsWanted(prop) && !delivery.delivered.Contains(prop)
                    && (feet - delivery.zone.position).sqrMagnitude < PutDownRange * PutDownRange)
                {
                    return true;
                }
            }
            return false;
        }

        protected override bool Advance(SandboxGame game)
        {
            List<PropItem> props = game.Level.Props;
            for (int i = 0; i < props.Count; i++)
            {
                PropItem prop = props[i];
                if (prop == null || !IsWanted(prop) || delivered.Contains(prop))
                {
                    continue;
                }
                if (prop.Held || prop.Body == null || prop.Body.linearVelocity.sqrMagnitude > restSpeed * restSpeed || !IsInside(prop.Centre))
                {
                    resting.Remove(prop);
                    continue;
                }
                resting.TryGetValue(prop, out float time);
                time += Time.deltaTime;
                resting[prop] = time;
                if (time < restTime)
                {
                    continue;
                }
                delivered.Add(prop);
                if (delivered.Count < needed)
                {
                    game.Toast(string.Format(countText, delivered.Count, needed), ToastKind.Good);
                }
            }
            return delivered.Count >= needed && (game.Ape.transform.position - zone.position).sqrMagnitude < nearRange * nearRange;
        }

        private bool IsWanted(PropItem prop)
        {
            foreach (PropDefinition kind in wanted)
            {
                if (kind == prop.Definition)
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsInside(Vector3 point)
        {
            Vector3 local = Quaternion.Inverse(zone.rotation) * (point - zone.position);
            return Mathf.Abs(local.x) < zoneSize.x * 0.5f && Mathf.Abs(local.y) < zoneSize.y * 0.5f && Mathf.Abs(local.z) < zoneSize.z * 0.5f;
        }

        private void OnDrawGizmos()
        {
            if (zone != null)
            {
                Gizmos.color = Color.green;
                Gizmos.matrix = Matrix4x4.TRS(zone.position, zone.rotation, Vector3.one);
                Gizmos.DrawWireCube(Vector3.zero, zoneSize);
            }
        }
    }
}
