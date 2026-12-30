using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Fixed poses for the rig tests, made only with Plant, AimHand and AimFoot: a four-point stand, a walk on the spot and a
    /// one-handed hang. The real gait and the real swing live with the states.
    /// </summary>
    public partial class OrangutanPose
    {
        const float HipAboveFeet = 0.45f;       // in the rest pose
        const float HandStride = 0.46f, FootStride = 0.36f, StanceShare = 0.6f;         // m, m, share of a cycle on the ground

        /// <summary>Test hook, None in play.</summary>
        [System.NonSerialized] public ExternalPose Proof;
        /// <summary>Walk only: 0 to 1 through one cycle. Left foot lands at 0, left hand at 0.25, right foot at 0.5, right hand at 0.75.</summary>
        [System.NonSerialized] public float ProofPhase;
        /// <summary>Hang: middle of the bar, which runs along its x axis. Stand and walk: what the contacts are attached to, may be null.</summary>
        [System.NonSerialized] public Transform ProofSupport;

        /// <summary>Stand and walk: metres longer than at rest, and degrees the chest is bent forward against the pelvis. Null is the usual back.</summary>
        [System.NonSerialized] public Vector2? ProofSpine;

        ExternalPose shownProof;

        bool DrawExternalPose(float seconds)
        {
            if (Proof != shownProof)
            {
                ClearContacts();
                shownProof = Proof;
            }
            if (Proof == ExternalPose.None || !HasLimbEnds)
            {
                return false;
            }
            visual.localScale = Vector3.one;
            var facing = Quaternion.Euler(0f, ape.Facing, 0f);
            switch (Proof)
            {
                case ExternalPose.Stand:
                    ProofStand(facing);
                    break;
                case ExternalPose.Walk:
                    ProofWalk(facing);
                    break;
                case ExternalPose.Hang:
                    ProofHang(facing);
                    break;
            }
            DrawContacts(seconds);
            DrawEnds(seconds);
            return true;
        }

        /// <summary>Long low back, hips under the shoulders, eyes ahead. Returns how far the shoulders are ahead of the feet, metres.</summary>
        float ProofBody(Quaternion facing, float yaw, float sway)
        {
            visual.rotation = facing * Quaternion.Euler(motion.FourPitch, yaw, 0f);
            var hips = transform.position + facing * new Vector3(sway, motion.FourHipHeight, -motion.FourHipBack);
            visual.position = hips + visual.rotation * Vector3.up * (Pivot - HipAboveFeet);
            float extra = ProofSpine?.x ?? motion.FourSpineExtra, bend = ProofSpine?.y ?? -2f * motion.FourBend;
            Spine(Quaternion.Euler(-0.5f * bend, 0f, 0f), Quaternion.Euler(0.5f * bend, 0f, 0f), extra, 1f);
            SetQ(head, Quaternion.Inverse(model.rotation) * facing * Quaternion.Euler(4f, 0f, 0f), 1f);
            return Vector3.Dot(facing * Vector3.forward, 0.5f * (upperArm[0].T.position + upperArm[1].T.position) - transform.position);
        }

        ContactTarget ProofContact(Quaternion facing, Vector3 ground, float turnOut) => new ContactTarget
        {
            Support = ProofSupport,
            Point = transform.position + facing * ground,
            Normal = Vector3.up,
            Direction = facing * Quaternion.Euler(0f, turnOut, 0f) * Vector3.forward,
            Use = HandUse.Knuckles,
        };

        /// <summary>Elbows straight back, close to the body.</summary>
        Vector3 ProofElbow(Quaternion facing, float side) => Quaternion.Inverse(model.rotation) * facing * new Vector3(side * 0.25f, 0f, -1f);

        void ProofStand(Quaternion facing)
        {
            float shoulders = ProofBody(facing, 0f, 0f);
            for (int i = 0; i < Hands; i++)
            {
                float side = SideOf(i);
                if (!contacts[i].IsPlanted)
                {
                    var hand = ProofContact(facing, new Vector3(side * motion.FourHandSide, 0f, shoulders + motion.FourHandAhead - side * 0.05f), -side * 12f);
                    hand.Hint = ProofElbow(facing, side);
                    Plant((Limb)i, hand, 0f);
                }
                if (!contacts[Hands + i].IsPlanted)
                {
                    Plant((Limb)(Hands + i), ProofContact(facing, new Vector3(side * 0.16f, 0f, 0.06f - motion.FourHipBack + side * 0.09f), side * 14f), 0f);
                }
            }
        }

        void ProofWalk(Quaternion facing)
        {
            const float whole = Mathf.PI * 2f;
            float shoulders = ProofBody(facing, -5f * Mathf.Sin(whole * (ProofPhase + 0.1f)), -0.02f * Mathf.Sin(whole * ProofPhase));
            for (int n = 0; n < Limbs; n++)
            {
                bool isHand = n < Hands;
                int i = isHand ? n : n - Hands;
                float side = SideOf(n), landsAt = (isHand ? 0.25f : 0f) + 0.5f * i;
                float phase = Mathf.Repeat(ProofPhase - landsAt, 1f), stride = isHand ? HandStride : FootStride;
                var middle = isHand ? new Vector3(side * motion.FourHandSide, 0f, shoulders + motion.FourHandAhead + 0.04f) : new Vector3(side * 0.15f, 0f, 0.05f - motion.FourHipBack);
                float turnOut = isHand ? -side * 12f : side * 11f;
                if (phase < StanceShare)
                {
                    // on the spot the ground runs back under the body, so the contact is set anew for every phase
                    float done = phase / StanceShare;
                    var contact = ProofContact(facing, middle + Vector3.forward * (stride * (0.5f - done)), turnOut);
                    contact.Hint = isHand ? ProofElbow(facing, side) : Vector3.zero;
                    contact.HeelDegrees = isHand ? 0f : 38f * Ease(0.55f, 1f, done);
                    Plant((Limb)n, contact, 0f);
                    continue;
                }
                contacts[n].Clear();
                float swing = (phase - StanceShare) / (1f - StanceShare), arc = Mathf.Sin(Mathf.PI * swing);
                var air = ProofContact(facing, middle + new Vector3(0f, arc * (isHand ? 0.16f : 0.10f), stride * (Mathf.SmoothStep(0f, 1f, swing) - 0.5f)), turnOut);
                if (isHand)
                {
                    // the wrist drops as the hand leaves the ground and opens up to land
                    float wrist = -55f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, swing * 1.2f)) * (1f - swing) + 28f * arc * swing;
                    AimHand(i, air.Point, facing * Quaternion.Euler(-wrist, 0f, 0f) * Vector3.up, air.Direction, HandUse.Knuckles, 1f, ProofElbow(facing, side));
                }
                else
                {
                    AimFoot(i, air.Point, Vector3.up, air.Direction, 38f * (1f - Ease(0f, 0.7f, swing)) - 12f * arc * swing, 1f, Vector3.zero);
                }
            }
        }

        void ProofHang(Quaternion facing)
        {
            if (ProofSupport == null)
            {
                return;
            }
            // the left hand holds; the shoulder is straight under it and the other side hangs back
            const int hand = 0, free = 1;
            const float shoulderUnderBar = 0.715f;
            float side = SideOf(hand);
            visual.rotation = facing * Quaternion.Euler(-16f, -side * 20f, side * 17f);
            Torso(new Vector3(-10f, side * 18f, 0f), 1f, motion.SpineAirExtra);
            SetQ(head, Quaternion.Inverse(model.rotation) * facing * Quaternion.Euler(-14f, -side * 14f, 0f), 1f);
            var bar = ProofSupport.position;
            visual.position += bar + Vector3.down * shoulderUnderBar - upperArm[hand].T.position;
            if (!contacts[hand].IsPlanted)
            {
                Plant((Limb)hand, new ContactTarget
                {
                    Support = ProofSupport,
                    Point = bar,
                    Normal = Vector3.up,
                    Direction = ProofSupport.right,
                    Hint = new Vector3(side * 0.4f, 0f, -1f),
                    Use = HandUse.Grip,
                }, 0f);
            }
            AimHand(free, bar + facing * new Vector3(-side * 0.50f, -1.06f, -0.50f), facing * new Vector3(-side * 0.7f, 0.5f, -0.2f),
                facing * new Vector3(-side * 0.35f, -0.75f, -0.55f), HandUse.Palm, 1f, new Vector3(-side * 0.6f, 0.5f, -0.3f));
            Set(thigh[hand], new Vector3(-62f, 0f, side * 12f), 1f);
            Set(shin[hand], new Vector3(-30f, 0f, side * 6f), 1f);
            Set(thigh[free], new Vector3(-38f, 0f, -side * 16f), 1f);
            Set(shin[free], new Vector3(-4f, 0f, -side * 6f), 1f);
        }
    }
}
