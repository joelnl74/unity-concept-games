using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// One moment of a clip, in the space of an orangutan that stands on the origin and faces ahead. Turns are since the rest pose, the way
    /// OrangutanPose keeps them, so the axes and the roll of the bones in the file do not matter.
    /// </summary>
    public sealed class ClipPose
    {
        /// <summary>Order of the turns; of every pair left, then right.</summary>
        public const int Pelvis = 0, Chest = 1, Head = 2, UpperArm = 3, Forearm = 5, Hand = 7, Count = 9;

        public readonly Quaternion[] Turns = new Quaternion[Count];
        /// <summary>Left, then right.</summary>
        public readonly Vector3[] Wrists = new Vector3[2];
        public Vector3 Hips;
        /// <summary>m that the back is longer than at rest.</summary>
        public float Extra;
        /// <summary>How thick the belly is, 1 at rest.</summary>
        public float Belly = 1f;
        /// <summary>Middle of what it holds, and its turn: y through the lid.</summary>
        public Vector3 Can;
        public Quaternion CanTurn = Quaternion.identity;

        /// <summary>Between two of them, every turn the short way round.</summary>
        public void Set(ClipPose from, ClipPose to, float share)
        {
            for (int i = 0; i < Count; i++)
            {
                Turns[i] = Quaternion.Slerp(from.Turns[i], to.Turns[i], share);
            }
            Wrists[0] = Vector3.Lerp(from.Wrists[0], to.Wrists[0], share);
            Wrists[1] = Vector3.Lerp(from.Wrists[1], to.Wrists[1], share);
            Hips = Vector3.Lerp(from.Hips, to.Hips, share);
            Extra = Mathf.Lerp(from.Extra, to.Extra, share);
            Belly = Mathf.Lerp(from.Belly, to.Belly, share);
            Can = Vector3.Lerp(from.Can, to.Can, share);
            CanTurn = Quaternion.Slerp(from.CanTurn, to.CanTurn, share);
        }

        /// <summary>Left becomes right.</summary>
        public void Mirror()
        {
            for (int i = 0; i < Count; i++)
            {
                Turns[i] = Mirrored(Turns[i]);
            }
            for (int i = UpperArm; i < Count; i += 2)
            {
                (Turns[i], Turns[i + 1]) = (Turns[i + 1], Turns[i]);
            }
            (Wrists[0], Wrists[1]) = (Mirrored(Wrists[1]), Mirrored(Wrists[0]));
            Hips = Mirrored(Hips);
            Can = Mirrored(Can);
            CanTurn = Mirrored(CanTurn);
        }

        private static Vector3 Mirrored(Vector3 place) => new Vector3(-place.x, place.y, place.z);

        private static Quaternion Mirrored(Quaternion turn) => new Quaternion(turn.x, -turn.y, -turn.z, turn.w);
    }
}
