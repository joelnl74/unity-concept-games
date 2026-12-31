using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Hands and feet: planting them on surfaces and bars, letting go, and drawing them at the end of their limbs. Contacts are
    /// drawn after the pose of the current state, so a planted limb always wins from whatever that pose did with it.
    /// See Orangutan_Style_A/CONTRACT_RIG.md.
    /// </summary>
    public partial class OrangutanPose
    {
        const int Limbs = 4, Hands = 2;
        const float ForeBone = 0.31f, PalmOut = 0.11f;                  // elbow to wrist, wrist to the middle of the palm
        const float ThighBone = 0.205f, ShinBone = 0.16f;               // hip to knee, knee to ankle
        const float FingerRadius = 0.080f;                              // from the middle of the held bar to the outside of the fingers
        const float Ball = 0.105f, ToeTip = 0.175f, SoleDown = 0.085f;  // from the ankle to the ball, the toes and the sole
        const float HeelRoll = 15f;                                     // degrees of heel lift after which the weight is on the toes

        // Spots on the hand. Hand space: from the wrist, y out of the back of the hand, z towards the fingers.
        static readonly Vector3 BarSpot = new Vector3(0f, -0.0605f, 0.112f);
        static readonly Vector3 PalmSpot = new Vector3(0f, -0.049f, 0.045f);

        readonly LimbContact[] contacts = { new LimbContact(), new LimbContact(), new LimbContact(), new LimbContact() };
        readonly bool[] isOpen = new bool[Hands];       // which hand to show, chosen again every frame by the pose
        readonly bool[] isAimed = new bool[Limbs];      // turned by a contact or AimHand this frame, not just hanging from its limb
        readonly bool[] isExact = new bool[Limbs];
        readonly float[] relax = new float[Limbs];      // 1 right after it was aimed, 0 when it follows its limb rigidly again

        // everything below is in the space of the model unless it says otherwise
        readonly Vector3[] jointRest = new Vector3[Limbs];              // wrist or ankle in the space of the forearm or shin
        readonly Vector3[] jointNow = new Vector3[Limbs], exactJoint = new Vector3[Limbs];      // the second one in world space
        readonly Vector3[] blendJoint = new Vector3[Limbs];             // where the limb was when it was planted
        readonly Quaternion[] blendTurn = new Quaternion[Limbs];
        readonly Quaternion[] turnNow = new Quaternion[Limbs];          // rotation since the rest pose
        readonly Quaternion[] endRest = new Quaternion[Limbs];          // of the part itself
        readonly Quaternion[] openRest = new Quaternion[Hands];
        readonly Quaternion[] spaceRest = new Quaternion[Limbs];        // of hand space or foot space
        readonly Renderer[] curledLook = new Renderer[Hands], openLook = new Renderer[Hands];

        /// <summary>False when a hand, a foot or the settings are missing in the Inspector. Contacts are off then.</summary>
        public bool HasLimbEnds { get; private set; }

        // ------------------------------------------------------------------ planting and letting go
        /// <summary>
        /// Puts a hand or foot on a point and keeps it there, also when the support moves. Call it once per contact, not every
        /// frame. A negative blendSeconds means the usual time from MotionConfig.
        /// </summary>
        public void Plant(Limb limb, ContactTarget target, float blendSeconds = -1f)
        {
            if (!HasLimbEnds)
            {
                return;
            }
            int n = (int)limb;
            if (target.Normal.sqrMagnitude < 1e-6f)
            {
                target.Normal = Vector3.up;
            }
            if (target.Direction.sqrMagnitude < 1e-6f)
            {
                target.Direction = model.forward;
            }
            if (n < Hands && target.Use == HandUse.Grip)
            {
                target.Direction = GripAxis(n, target.Point, target.Normal, target.Direction);
            }
            if (target.Hint == Vector3.zero)
            {
                target.Hint = UsualHint(n);
            }
            blendJoint[n] = jointNow[n];
            blendTurn[n] = turnNow[n];
            contacts[n].Plant(target, blendSeconds < 0f ? motion.PlantBlendSeconds : blendSeconds);
        }

        /// <summary>Lets go of one contact. A negative blendSeconds means the usual time from MotionConfig.</summary>
        public void Release(Limb limb, float blendSeconds = -1f)
        {
            if (HasLimbEnds)
            {
                contacts[(int)limb].Release(blendSeconds < 0f ? motion.ReleaseBlendSeconds : blendSeconds);
            }
        }

        public void ReleaseAll(float blendSeconds = -1f)
        {
            for (int n = 0; n < Limbs; n++)
            {
                Release((Limb)n, blendSeconds);
            }
        }

        /// <summary>Forgets every contact at once. For teleports and restarts.</summary>
        public void ClearContacts()
        {
            foreach (var contact in contacts)
            {
                contact.Clear();
            }
        }

        /// <summary>Lifts the heel of a planted foot; the foot rolls over its toes.</summary>
        public void SetHeel(Limb foot, float degrees) => contacts[(int)foot].HeelDegrees = degrees;

        /// <summary>What a limb is doing, as it was last drawn.</summary>
        public LimbState Read(Limb limb)
        {
            int n = (int)limb;
            var contact = contacts[n];
            var root = Shaft(n).T.position;
            float extension = !HasLimbEnds ? 0f : (model.InverseTransformPoint(root) - jointNow[n]).magnitude / BoneLength(n);
            var normal = Vector3.up;
            if (!HasLimbEnds)
            {
                return new LimbState(false, 0f, root, root, normal, extension);
            }
            var use = n >= Hands || !isOpen[n] ? HandUse.Grip : HandUse.Palm;
            if (contact.IsActive)
            {
                use = contact.Use;
            }
            var turn = model.rotation * turnNow[n] * spaceRest[n];
            var drawn = End(n).position + turn * Spot(n, use, contact.HeelDegrees);
            var target = drawn;
            if (contact.IsActive && !contact.IsSupportGone)
            {
                contact.Resolve(out target, out normal, out var direction);
                target += RollOffset(n, contact.HeelDegrees, normal, direction);
            }
            return new LimbState(contact.IsPlanted, contact.Weight, target, drawn, normal, extension);
        }

        // ------------------------------------------------------------------ setup
        void InitEnds()
        {
            var missing = new List<string>();
            Need(ends, "ends", missing);
            Need(motion, "motion", missing);
            for (int i = 0; i < Hands; i++)
            {
                Need(handParts[i], "handParts[" + i + "]", missing);
                Need(handOpenParts[i], "handOpenParts[" + i + "]", missing);
                Need(footParts[i], "footParts[" + i + "]", missing);
            }
            HasLimbEnds = missing.Count == 0;
            if (!HasLimbEnds)
            {
                Debug.LogError("OrangutanPose on '" + name + "' has empty fields, so hands and feet stay where they are: " + string.Join(", ", missing)
                    + ". Assign them in Prefabs/Orangutan.prefab, see Orangutan_Style_A/CONTRACT_RIG.md.", this);
                return;
            }
            var toModel = Quaternion.Inverse(model.rotation);
            for (int n = 0; n < Limbs; n++)
            {
                var part = End(n);
                jointRest[n] = Lower(n).T.InverseTransformPoint(part.position);
                jointNow[n] = model.InverseTransformPoint(part.position);
                turnNow[n] = Quaternion.identity;
                endRest[n] = toModel * part.rotation;
                spaceRest[n] = n < Hands ? Quaternion.LookRotation(Vector3.down, Vector3.right * SideOf(n)) : Quaternion.identity;    // hands hang with the palm to the leg
                if (n < Hands)
                {
                    openRest[n] = toModel * handOpenParts[n].rotation;
                    curledLook[n] = part.GetComponent<Renderer>();
                    openLook[n] = handOpenParts[n].GetComponent<Renderer>();
                }
            }
        }

        static void Need(Object reference, string field, List<string> missing)
        {
            if (reference == null)
            {
                missing.Add(field);
            }
        }

        void OnDisable() => ClearContacts();

        // ------------------------------------------------------------------ the parts of a limb
        static float SideOf(int n) => n % 2 == 0 ? -1f : 1f;
        Part Shaft(int n) => n < Hands ? upperArm[n] : thigh[n - Hands];
        Part Lower(int n) => n < Hands ? foreArm[n] : shin[n - Hands];
        Transform End(int n) => n < Hands ? handParts[n] : footParts[n - Hands];
        static float BoneLength(int n) => n < Hands ? Upper + ForeBone : ThighBone + ShinBone;
        static Vector3 UsualHint(int n) => n < Hands ? new Vector3(SideOf(n) * 0.5f, 0.3f, -1f) : new Vector3(SideOf(n) * 0.35f, 0f, 1f);

        /// <summary>The spot of the hand or foot that touches, from the wrist or ankle in hand or foot space.</summary>
        Vector3 Spot(int n, HandUse use, float heelDegrees)
        {
            if (n >= Hands)
            {
                return new Vector3(0f, -SoleDown, Mathf.Lerp(Ball, ToeTip, heelDegrees / HeelRoll));
            }
            switch (use)
            {
                case HandUse.Palm:
                    return PalmSpot;
                case HandUse.Knuckles:
                    float lean = motion.KnuckleLean * Mathf.Deg2Rad;
                    return BarSpot + new Vector3(0f, -Mathf.Sin(lean), Mathf.Cos(lean)) * FingerRadius;
                default:
                    return BarSpot;
            }
        }

        /// <summary>With the heel up the weight is further forward, on the toes.</summary>
        static Vector3 RollOffset(int n, float heelDegrees, Vector3 normal, Vector3 direction)
        {
            return n < Hands ? Vector3.zero : LimbIk.SideOf(direction, normal) * (Mathf.Lerp(Ball, ToeTip, heelDegrees / HeelRoll) - Ball);
        }

        /// <summary>Of both ways along the bar, the one that turns the palm inwards or forwards.</summary>
        Vector3 GripAxis(int n, Vector3 bar, Vector3 normal, Vector3 axis)
        {
            axis.Normalize();
            var palm = Vector3.Cross(axis, TowardsWrist(n, bar, normal, axis));
            var natural = model.rotation * new Vector3(-SideOf(n), 0f, 0.8f);
            return Vector3.Dot(palm, natural) < 0f ? -axis : axis;
        }

        /// <summary>From the bar to the wrist: towards the shoulder, square to the bar. The hand turns round the bar with the swing.</summary>
        Vector3 TowardsWrist(int n, Vector3 bar, Vector3 normal, Vector3 axis)
        {
            var wrist = Vector3.ProjectOnPlane(Shaft(n).T.position - bar, axis);
            return wrist.sqrMagnitude > 1e-4f ? wrist.normalized : LimbIk.SideOf(-normal, axis);
        }

        /// <summary>Where wrist or ankle has to be, and how hand or foot space is turned, to touch point. World space.</summary>
        void Reach(int n, HandUse use, float heelDegrees, Vector3 point, Vector3 normal, Vector3 direction, out Vector3 joint, out Quaternion turn)
        {
            if (n >= Hands)
            {
                turn = Quaternion.LookRotation(LimbIk.SideOf(direction, normal), normal) * Quaternion.Euler(heelDegrees, 0f, 0f);
                point += RollOffset(n, heelDegrees, normal, direction);
            }
            else if (use == HandUse.Palm)
            {
                turn = Quaternion.LookRotation(LimbIk.SideOf(direction, normal), normal);
            }
            else
            {
                // both curled uses are the same hand, leaning over the ground or back under the bar
                bool isGrip = use == HandUse.Grip;
                var wrist = isGrip ? TowardsWrist(n, point, normal, direction) : normal.normalized;
                var back = isGrip ? -Vector3.Cross(direction, wrist).normalized : LimbIk.SideOf(direction, normal);
                float lean = (isGrip ? motion.GripLean : motion.KnuckleLean) * Mathf.Deg2Rad;
                float cos = Mathf.Cos(lean), sin = Mathf.Sin(lean);
                turn = Quaternion.LookRotation(back * sin - wrist * cos, back * cos + wrist * sin);
            }
            joint = point - turn * Spot(n, use, heelDegrees);
        }

        // ------------------------------------------------------------------ every frame
        void BeginEnds()
        {
            for (int n = 0; n < Limbs; n++)
            {
                isAimed[n] = isExact[n] = false;
                if (contacts[n].IsSupportGone)
                {
                    contacts[n].Clear();        // before anything asks where it is
                }
            }
            isOpen[0] = isOpen[1] = false;
        }

        /// <summary>
        /// For poses, inside LateUpdate: brings a hand to a surface without planting it, smoothed by k. The arm bends towards
        /// hint, in the space of the model.
        /// </summary>
        void AimHand(int hand, Vector3 point, Vector3 normal, Vector3 direction, HandUse use, float k, Vector3 hint)
        {
            isOpen[hand] = use == HandUse.Palm;
            Aim(hand, use, 0f, point, normal, direction, k, hint);
        }

        /// <summary>The same for a foot; 0 is left. The usual knee when hint is zero.</summary>
        void AimFoot(int foot, Vector3 ball, Vector3 normal, Vector3 toes, float heelDegrees, float k, Vector3 hint) => Aim(Hands + foot, HandUse.Palm, heelDegrees, ball, normal, toes, k, hint);

        void Aim(int n, HandUse use, float heelDegrees, Vector3 point, Vector3 normal, Vector3 direction, float k, Vector3 hint)
        {
            if (!HasLimbEnds)
            {
                return;
            }
            Reach(n, use, heelDegrees, point, normal, direction, out var joint, out var turn);
            Bend(n, model.InverseTransformPoint(joint), hint == Vector3.zero ? UsualHint(n) : hint, k, 1f);
            turnNow[n] = Quaternion.Slerp(turnNow[n], SinceRest(n, turn), k);
            isAimed[n] = true;
        }

        Quaternion SinceRest(int n, Quaternion worldTurn) => Quaternion.Inverse(model.rotation) * worldTurn * Quaternion.Inverse(spaceRest[n]);

        /// <summary>
        /// Two-bone IK in the space of the model, so it stays right while the body is squashed. Beyond full length an arm
        /// stretches up to maxStretch; legs never do.
        /// </summary>
        void Bend(int n, Vector3 joint, Vector3 hint, float k, float maxStretch)
        {
            bool isArm = n < Hands;
            var to = joint - model.InverseTransformPoint(Shaft(n).T.position);
            float softness = motion.LimbSoftness;
            if (isArm)
            {
                float want = 1f;
                if (maxStretch > 1f)
                {
                    // it begins to give just before it is straight, so the elbow opens slowly instead of snapping to straight
                    want = Mathf.Clamp(to.magnitude / LimbIk.SoftLength(to.magnitude, BoneLength(n), motion.StretchSoftness), 1f, maxStretch);
                    to /= want;
                    softness = 0f;
                }
                stretch[n] = Mathf.Lerp(stretch[n], want, k);
                ScaleArm(n);
            }
            LimbIk.Solve(to, hint, isArm ? Upper : ThighBone, isArm ? ForeBone : ShinBone, softness, false, out var first, out var second);
            float front = isArm ? 1f : -1f;       // the inside of an elbow, but the front of a knee
            var along = to.sqrMagnitude > 1e-8f ? to.normalized : Vector3.down;
            SetQ(Shaft(n), LimbIk.Hanging(first, front * LimbIk.InsideOf(first, along, hint)), k);
            SetQ(Lower(n), LimbIk.Hanging(second, front * LimbIk.InsideOf(second, along, hint)), k);
        }

        /// <summary>Where a limb that has to turn right round passes its joint: in front of the body and below it. In the world.</summary>
        Vector3 Around(int n) => Quaternion.Euler(0f, drawnFacing, 0f) * (n < Hands ? new Vector3(SideOf(n) * 0.3f, -0.6f, 0.8f) : new Vector3(SideOf(n) * 0.3f, -1f, 0.2f));

        /// <summary>
        /// The way from shoulder or hip to where wrist or ankle should be, no further round from the drawn one than a limb turns in
        /// this time. All in the world; behind is what is left, in degrees.
        /// </summary>
        Vector3 Round(int n, Vector3 way, float degreesPerSecond, float seconds, out float behind)
        {
            var drawn = model.TransformPoint(jointNow[n]) - Shaft(n).T.position;
            var now = drawn.sqrMagnitude > 1e-6f && way.sqrMagnitude > 1e-6f ? LimbIk.TurnTo(drawn, way, Around(n), degreesPerSecond * seconds) : way.normalized;
            behind = Vector3.Angle(now, way);
            return now;
        }

        void DrawContacts(float seconds)
        {
            if (!HasLimbEnds)
            {
                return;
            }
            for (int n = 0; n < Limbs; n++)
            {
                var contact = contacts[n];
                if (!contact.IsActive || !contact.Advance(seconds))
                {
                    continue;
                }
                contact.Resolve(out var point, out var normal, out var direction);
                if ((point - Shaft(n).T.position).magnitude > BoneLength(n) * contact.MaxStretch + PalmOut + motion.BreakDistance)
                {
                    contact.Clear();
                    continue;
                }
                Reach(n, contact.Use, contact.HeelDegrees, point, normal, direction, out var worldJoint, out var worldTurn);
                var joint = model.InverseTransformPoint(worldJoint);
                var turn = SinceRest(n, worldTurn);
                float weight = Mathf.SmoothStep(0f, 1f, contact.Weight);
                if (weight < 1f)
                {
                    // on its way in from where it was, on its way out to where the pose underneath has it
                    var from = contact.IsPlanted ? blendJoint[n] : model.InverseTransformPoint(Lower(n).T.TransformPoint(jointRest[n]));
                    var fromTurn = contact.IsPlanted ? blendTurn[n] : isAimed[n] ? turnNow[n] : Lower(n).Now;
                    // round the shoulder or the hip as well, never through it
                    Vector3 root = model.InverseTransformPoint(Shaft(n).T.position), start = from - root, end = joint - root;
                    var way = LimbIk.TurnTo(start, end, Quaternion.Inverse(model.rotation) * Around(n), weight * Vector3.Angle(start, end));
                    joint = root + way * Mathf.Lerp(start.magnitude, end.magnitude, weight);
                    turn = Quaternion.Slerp(fromTurn, turn, weight);
                }
                Bend(n, joint, contact.Hint, 1f, contact.MaxStretch);
                turnNow[n] = turn;
                exactJoint[n] = worldJoint;
                isAimed[n] = true;
                isExact[n] = weight >= 1f;
                if (n < Hands)
                {
                    isOpen[n] = contact.Use == HandUse.Palm;
                }
            }
        }

        /// <summary>Sets hands and feet on the ends of the limbs. Called last, once per frame.</summary>
        void DrawEnds(float seconds)
        {
            if (!HasLimbEnds)
            {
                return;
            }
            // the squash of the body is taken back here, so hands and feet keep their size and stay on their contacts
            var squashed = visual.localScale;
            ends.localScale = new Vector3(1f / squashed.x, 1f / squashed.y, 1f / squashed.z);
            for (int n = 0; n < Limbs; n++)
            {
                relax[n] = isAimed[n] ? 1f : Mathf.MoveTowards(relax[n], 0f, seconds * motion.RelaxRate * 0.2f);
                if (!isAimed[n])
                {
                    turnNow[n] = relax[n] > 0f ? Quaternion.Slerp(turnNow[n], Lower(n).Now, 1f - Mathf.Exp(-motion.RelaxRate * seconds)) : Lower(n).Now;
                }
                var joint = Lower(n).T.TransformPoint(jointRest[n]);
                jointNow[n] = model.InverseTransformPoint(joint);
                if (isExact[n])
                {
                    joint += Vector3.ClampMagnitude(exactJoint[n] - joint, motion.JointPlay);
                }
                var turn = model.rotation * turnNow[n];
                End(n).SetPositionAndRotation(joint, turn * endRest[n]);
                if (n < Hands)
                {
                    handOpenParts[n].SetPositionAndRotation(joint, turn * openRest[n]);
                    curledLook[n].enabled = !isOpen[n];
                    openLook[n].enabled = isOpen[n];
                }
            }
        }

        void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || !HasLimbEnds)
            {
                return;
            }
            for (int n = 0; n < Limbs; n++)
            {
                var state = Read((Limb)n);
                Gizmos.color = state.IsPlanted ? Color.green : Color.grey;
                Gizmos.DrawWireSphere(state.Target, 0.03f);
                Gizmos.DrawLine(state.Target, state.Drawn);
                Gizmos.DrawRay(state.Target, state.Normal * 0.15f);
            }
        }
    }
}
