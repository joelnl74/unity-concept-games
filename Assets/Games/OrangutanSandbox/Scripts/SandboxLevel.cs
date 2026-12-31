using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The block, as laid out in the scene. The scenery is the Level model from Blender; the holds, props, people, chain
    /// reactions and cart loop are ordinary scene objects below this one. They are collected when the game starts, so
    /// adding one is a matter of duplicating it.
    /// </summary>
    public class SandboxLevel : MonoBehaviour
    {
        [Tooltip("The street the empty cart follows, and the lap. A location may bring along a loop of its own: any Loop Path below this object counts for the cart.")]
        [SerializeField] LoopPath loop;

        [SerializeField] WaterSurface water;
        [SerializeField] PlayArea area;

        [Header("Places")]
        [Tooltip("Where the valet job wants the cart.")]
        [SerializeField] Transform parking;
        [Tooltip("On the road, below the last hold of the signature stunt.")]
        [SerializeField] Transform landing;
        [Tooltip("The debug panel can go here.")]
        [SerializeField] Transform treehouse;
        [Tooltip("The debug panel can go here.")]
        [SerializeField] Transform roofs;

        [Tooltip("Where swimmers climb out. Two points make a stretch of quay: first and second, third and fourth, and so on.")]
        [SerializeField] Transform[] shore = new Transform[0];

        [Tooltip("Where Player 1 and Player 2 start in co-op, facing the way these are turned. Playing alone does not use them.")]
        [SerializeField] Transform[] starts = new Transform[0];

        public readonly List<Grip> Grips = new List<Grip>();
        /// <summary>Things with a lasting name that move and can carry an orangutan.</summary>
        public readonly List<ContactSupport> Movers = new List<ContactSupport>();
        public readonly List<PropItem> Props = new List<PropItem>();
        public readonly List<Townsperson> People = new List<Townsperson>();
        /// <summary>Everything the empty cart can follow. The street comes first.</summary>
        public readonly List<LoopPath> Loops = new List<LoopPath>();
        public StreetChain[] Chains { get; private set; }
        public LoopPath Loop => loop;
        public WaterSurface Water => water;
        public PlayArea Area => area;
        public IReadOnlyList<Transform> Starts => starts;
        public Vector3 Parking => parking.position;
        public Vector3 Landing => landing.position;
        public Vector3 Treehouse => treehouse.position;
        public Vector3 Roofs => roofs.position;

        /// <summary>The road the cart is put back on from there.</summary>
        public LoopPath NearestLoop(Vector3 p)
        {
            var best = loop;
            loop.Closest(p, out float least);
            foreach (var other in Loops)
            {
                other.Closest(p, out float off);
                if (off < least) { least = off; best = other; }
            }
            return best;
        }

        /// <summary>The closest spot on any stretch of quay.</summary>
        public Vector3 NearestShore(Vector3 p)
        {
            var best = p;
            float bestGap = float.MaxValue;
            for (int i = 0; i + 1 < shore.Length; i += 2)
            {
                Vector3 a = shore[i].position, ab = shore[i + 1].position - a;
                var at = a + ab * Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude));
                float gap = new Vector2(at.x - p.x, at.z - p.z).sqrMagnitude;
                if (gap < bestGap) { bestGap = gap; best = at; }
            }
            return best;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.6f);
            for (int i = 0; i + 1 < shore.Length; i += 2)
                if (shore[i] != null && shore[i + 1] != null) Gizmos.DrawLine(shore[i].position, shore[i + 1].position);
            Gizmos.color = new Color(1f, 0.78f, 0.17f);
            foreach (var s in starts)
            {
                if (s == null) continue;
                Gizmos.DrawWireSphere(s.position + Vector3.up * 0.35f, 0.35f);
                Gizmos.DrawWireSphere(s.position + Vector3.up * 0.85f, 0.35f);
                Gizmos.DrawRay(s.position + Vector3.up * 0.6f, s.forward * 0.9f);
            }
        }

        /// <summary>Looks up the holds, props, people and cart loops below this object.</summary>
        public void Collect()
        {
            GetComponentsInChildren(Grips);
            GetComponentsInChildren(Movers);
            Movers.RemoveAll(m => !m.CanMove);
            GetComponentsInChildren(Props);
            GetComponentsInChildren(People);
            GetComponentsInChildren(Loops);
            Loops.Remove(loop);
            Loops.Insert(0, loop);
            foreach (var l in Loops) l.Rebuild();
        }

        /// <summary>Collects everything in the scene and gets it ready: props first, because chains and people look at them.</summary>
        public void Init(SandboxGame game)
        {
            water.Init();
            area.Init(game);
            Collect();
            foreach (var p in Props) p.Init(game);
            Chains = GetComponentsInChildren<StreetChain>();
            foreach (var c in Chains) c.Init();
            foreach (var p in People) p.Init(game);
        }
    }
}
