using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Turns the holds placed in the scene into snapshots, and finds a hold by its stable ID. Holds that were removed or
    /// switched off drop out by themselves at the next refresh.
    /// </summary>
    public sealed class GripRegistry
    {
        private readonly List<Grip> known = new List<Grip>(128);
        private readonly Dictionary<GripId, Grip> byId = new Dictionary<GripId, Grip>(128);
        private readonly List<GripSnapshot> snapshots = new List<GripSnapshot>(128);

        public List<GripSnapshot> Snapshots => snapshots;

        /// <summary>Takes a snapshot of these holds as they are now. Only makes garbage when the list itself has changed.</summary>
        public void Refresh(List<Grip> grips)
        {
            if (HasChanged(grips))
            {
                Index(grips);
            }
            snapshots.Clear();
            for (int i = 0; i < known.Count; i++)
            {
                Grip grip = known[i];
                if (grip != null && grip.isActiveAndEnabled && byId.TryGetValue(grip.Id, out Grip first) && first == grip)
                {
                    snapshots.Add(grip.Snapshot());
                }
            }
        }

        /// <summary>The hold with this ID, or null when it is unknown, removed or out of use.</summary>
        public Grip Find(GripId id)
        {
            return byId.TryGetValue(id, out Grip grip) && Grip.IsAlive(grip) ? grip : null;
        }

        private bool HasChanged(List<Grip> grips)
        {
            if (grips.Count != known.Count)
            {
                return true;
            }
            for (int i = 0; i < grips.Count; i++)
            {
                if (!ReferenceEquals(grips[i], known[i]))
                {
                    return true;
                }
            }
            return false;
        }

        private void Index(List<Grip> grips)
        {
            known.Clear();
            byId.Clear();
            known.AddRange(grips);
            foreach (Grip grip in known)
            {
                if (grip == null)
                {
                    continue;
                }
                if (!byId.TryAdd(grip.Id, grip))
                {
                    Debug.LogError("[OrangutanSandbox] " + grip.IdText + " is used by two holds, so the second one is ignored. Give it another Contact Id, "
                        + "or its Contact Support another Placement Id.", grip);
                }
            }
        }
    }
}
