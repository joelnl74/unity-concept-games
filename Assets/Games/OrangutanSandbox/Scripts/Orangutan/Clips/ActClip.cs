using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// One thing the orangutan does with a clip made by hand: the clip, what it moves, how it starts and stops, and what happens on the
    /// way. Put another clip on the same skeleton in its place and nothing else has to change. Read only while playing.
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Act Clip", fileName = "NewActClip")]
    public sealed class ActClip : ScriptableObject
    {
        [SerializeField, Tooltip("From Art/Animation/Orangutan@<Name>.fbx, on the skeleton of OrangutanRig.fbx.")]
        private AnimationClip clip;
        [SerializeField, Tooltip("What the clip moves. The rest stays calculated; the feet always do.")]
        private BodyParts parts = BodyParts.Torso | BodyParts.Head | BodyParts.LeftArm | BodyParts.RightArm;
        [SerializeField, Range(0, 1), Tooltip("The hand it was made for: 0 left, 1 right. For the other one it is played as in a mirror.")]
        private int hand = 1;
        [SerializeField, Tooltip("It may go on while the player walks: then only head and arms follow it.")]
        private bool mayWalk;

        [SerializeField, Tooltip("It does not do this by itself while something worn lies there.")]
        private BodyCover notWhenCovered;

        [Header("Coming and going, seconds")]
        [SerializeField, Range(0.02f, 1f), Tooltip("From the calculated pose, or from another clip, into this one.")]
        private float blendIn = 0.3f;
        [SerializeField, Range(0.02f, 1f), Tooltip("Back to the calculated pose when it is through or gives way to another act.")]
        private float blendOut = 0.35f;
        [SerializeField, Range(0.02f, 0.2f), Tooltip("The same when it is broken off: walking, jumping, grabbing. Only the look of it, the player has control at once.")]
        private float breakOff = 0.2f;
        [SerializeField, Range(0f, 1f), Tooltip("Broken off by walking or a push: how much of the clip still holds the hand it was made for back while that sets out for the ground. More where the way starts behind or beside the body, less where it is long.")]
        private float holdsBack = 0.35f;

        [Header("On the way")]
        [SerializeField, Range(0f, 1f), Tooltip("How much of where the player looks is added to the head of the clip.")]
        private float followsLook = 1f;
        [SerializeField, Tooltip("Sounds, foam and the empty can.")]
        private ClipMoment[] moments = { };
        [SerializeField] private OpenHand[] openHands = { };
        [SerializeField, Tooltip("From when until when the hand it was made for is in the hair on its head, seconds. The hair goes along. 0 and 0: never.")]
        private Vector2 ruffles;
        [SerializeField, Tooltip("Only for drinking: when the rim comes to the lips, is on them, leaves them and is gone, seconds. In between it is held on the lips exactly.")]
        private Vector4 atLips;

        public AnimationClip Clip => clip;
        public int Hand => hand;
        public bool MayWalk => mayWalk;
        public BodyCover NotWhenCovered => notWhenCovered;
        public bool Ruffles => ruffles.y > 0f;
        public float Seconds => clip.length;
        public float BlendIn => blendIn;
        public float BlendOut => blendOut;
        public float BreakOff => breakOff;
        public float HoldsBack => holdsBack;
        public float FollowsLook => followsLook;

        public bool Moves(BodyParts part) => (parts & part) != 0;

        /// <summary>When this happens for the so-manieth time, from 0. Never when it does not.</summary>
        public float When(ClipEvent what, int number = 0)
        {
            foreach (ClipMoment moment in moments)
            {
                if (moment.What == what && number-- == 0)
                {
                    return moment.At;
                }
            }
            return float.PositiveInfinity;
        }

        public int CountOf(ClipEvent what)
        {
            int count = 0;
            foreach (ClipMoment moment in moments)
            {
                count += moment.What == what ? 1 : 0;
            }
            return count;
        }

        public bool IsOpen(int which, float age)
        {
            foreach (OpenHand open in openHands)
            {
                if (open.Hand == which && age >= open.From && age < open.Until)
                {
                    return true;
                }
            }
            return false;
        }

        public bool IsInHair(float age) => age >= ruffles.x && age < ruffles.y;

        /// <summary>0 the can is somewhere else, 1 its rim is on the lips.</summary>
        public float AtLips(float age)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(atLips.x, atLips.y, age)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(atLips.z, atLips.w, age)));
        }
    }
}
