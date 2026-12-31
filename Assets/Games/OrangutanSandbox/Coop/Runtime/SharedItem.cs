using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>What a window knows about one prop of a shared town.</summary>
    public sealed class SharedItem
    {
        public readonly int Index;
        public readonly PropItem Prop;
        public readonly SnapshotTrack<ItemSnapshot> Track = new SnapshotTrack<ItemSnapshot>(CoopTime.Partner);

        /// <summary>See Turn. Goes up each time somebody touches it that did not move it already.</summary>
        public byte Turn;
        /// <summary>This window moves it. One at rest belongs to the host.</summary>
        public bool IsMine;
        /// <summary>It is held or moves, so its place is worth telling.</summary>
        public bool IsActive;
        /// <summary>See ItemEvent.</summary>
        public byte Holder;

        /// <summary>With its owner. That is no hand: it can be taken from there.</summary>
        public static bool IsWorn(byte holder) => holder >= ItemEvent.Worn;
        public static bool IsInHand(byte holder) => holder != ItemEvent.Nobody && holder < ItemEvent.Worn;

        /// <summary>The other window took it or put it down, but that moment is not shown yet.</summary>
        public ItemEvent Pending;
        public double PendingAt;
        public bool HasPending;
        /// <summary>Told that it was drunk, or that there is a new one, but that moment is not shown yet.</summary>
        public bool HasPendingDrink, IsDrunk;
        public double DrunkAt;
        /// <summary>Somebody had it in hand until just now.</summary>
        public bool WasInHand;
        /// <summary>When the newest of those happened. Whatever left before that is old news.</summary>
        public double Since = double.MinValue;

        public Handover Handover;
        public Vector3 RestPosition;
        public Quaternion RestRotation;
        /// <summary>See PropItem.Handled, as both windows know it while it rests.</summary>
        public bool RestHandled;
        /// <summary>How long it has been away from its place without anybody having touched it, s.</summary>
        public float StrayFor;

        public SharedItem(int index, PropItem prop)
        {
            Index = index;
            Prop = prop;
            RestHere();
            if (prop.Belonging != null && prop.Belonging.Worn)
            {
                Holder = WornNow;
                IsActive = true;
            }
        }

        /// <summary>Where its owner has it at this moment, as a holder. Nobody when it is out in the town.</summary>
        public byte WornNow
        {
            get
            {
                var b = Prop.Belonging;
                return b == null || !b.Worn ? ItemEvent.Nobody : (byte)(ItemEvent.Worn + (int)b.Owner.PlaceOf(b) + (b.Broken ? ItemEvent.BrokenFlag : 0));
            }
        }

        public void RestHere()
        {
            RestPosition = Prop.transform.position;
            RestRotation = Prop.transform.rotation;
            RestHandled = Prop.Handled;
            StrayFor = 0f;
        }
    }
}
