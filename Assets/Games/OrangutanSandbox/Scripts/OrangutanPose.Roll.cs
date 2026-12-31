using System.Linq;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The forward roll out of a hard landing at a run: over the hands and one shoulder, and on into the stride. It is only drawn.
    /// The orangutan is on the ground and runs on as always, so nothing waits for it, and any other state takes over at once. It
    /// needs nothing but what the other window knows as well, so the other player sees it too. A clip can take its place here.
    /// </summary>
    public partial class OrangutanPose
    {
        const float RollSeconds = 0.52f;
        const float RollFromSpeed = 3.8f, RollFromStick = 0.5f;     // m/s ahead; and how far the stick is pushed, 1 is all the way
        const float RollRoom = 1.7f;                                // m of free and level ground ahead
        const float HandsLeave = 0.24f, Unrolls = 0.70f;            // share of the roll

        float rollFor = -1f, rolledAt = -10f, flownAt = -10f, rollSide = 1f;
        bool isRollNew;
        Vector3 rollOff;                                            // m, left over from the pose before it
        Quaternion rollOffTurn = Quaternion.identity;
        Renderer[] rollSkin;                                        // of everything but hands and feet

        /// <summary>Rolling out of a landing right now.</summary>
        public bool IsRolling => rollFor >= 0f && isOnGround;

        /// <summary>Every frame on the ground. True while it rolls: then this has drawn it, and the gait goes on afterwards.</summary>
        bool PoseLandingRoll(Quaternion facing, float dt)
        {
            const float JustNow = 0.1f;         // s; in the other window the last frames of the fall may not be drawn on the ground
            bool wasHere = Time.time - rolledAt < 1.5f * dt, isInAir = ape.State != ApeState.Ground, isLanding = !isInAir && Time.time - flownAt < JustNow;
            rolledAt = Time.time;
            flownAt = isInAir ? Time.time : -10f;
            if (rollFor >= 0f && !wasHere)
            {
                rollFor = -1f;      // something else came in between
            }
            if (rollFor < 0f)
            {
                if (!isLanding || !CanRoll(facing))
                {
                    return false;
                }
                BeginRoll(facing);
            }
            rollFor += dt;
            float share = rollFor / RollSeconds;
            if (share >= 1f)
            {
                rollFor = -1f;
                EnterGround(facing);
                StandUp(facing);
                return false;
            }
            DrawRoll(facing, share, dt);
            return true;
        }

        /// <summary>Hard, but at a run, with both hands free and room ahead. Anything else stays the slap on the ground.</summary>
        bool CanRoll(Quaternion facing)
        {
            var ahead = facing * Vector3.forward;
            if (!ape.LandedHard || ape.Carried != null || inHand != null || !game.Feedback.IsOn(Moment.HardLanding, Feel.Body)
                || Vector3.Dot(ape.Velocity - ape.GroundVelocity, ahead) < RollFromSpeed || Vector3.Dot(ape.MoveInput, ahead) < RollFromStick)
            {
                return false;
            }
            var there = transform.position + ahead * RollRoom;
            return !Physics.SphereCast(transform.position + Vector3.up * 0.55f, 0.25f, ahead, out _, RollRoom, Layers.World, QueryTriggerInteraction.Ignore)
                && GaitGround.Below(there + Vector3.up * MostLevel, 2f * MostLevel, out _);
        }

        void BeginRoll(Quaternion facing)
        {
            // with the hair, or the hat that is on it now
            rollSkin = new[] { head, chest, pelvis }.Concat(upperArm).Concat(foreArm).Concat(thigh).Concat(shin).Select(part => part.T.GetComponent<Renderer>()).Where(skin => skin != null)
                .Concat(headSocket.GetComponentsInChildren<Renderer>()).Append(headCrown).Where(skin => skin.enabled && skin.gameObject.activeInHierarchy).ToArray();
            rollFor = 0f;
            rollSide = -rollSide;
            isRollNew = true;
            squash *= 0.4f;             // it gives way by rolling instead
            squashVel *= 0.4f;
            EndAct(isFirst: true);
            ReleaseAll(0.05f);
            for (int i = 0; i < Hands; i++)
            {
                float side = SideOf(i);
                var place = transform.position + facing * new Vector3(side * 0.24f, MostLevel, 0.62f);
                if (GaitGround.Below(place, 2f * MostLevel, out var hit))
                {
                    Plant((Limb)i, new ContactTarget { Point = hit.point, Normal = hit.normal, Direction = facing * Vector3.forward, Hint = new Vector3(side, 0.2f, -0.4f), Use = HandUse.Palm, MaxStretch = 1.1f, Support = GaitGround.SupportOf(hit) }, 0.02f);
                    // it opens at once, and open it is longer: flat from the start, or the fingers go into the ground
                    Reach(i, HandUse.Palm, 0f, hit.point, hit.normal, facing * Vector3.forward, out _, out var flat);
                    blendTurn[i] = SinceRest(i, flat);
                }
            }
        }

        /// <summary>It comes up on its feet, so the stride goes on from there. After a fall it would start with the hands.</summary>
        void StandUp(Quaternion facing)
        {
            isMoving = true;
            clock.Start(motion.BoundFeetLand + motion.BoundLead, 1f);      // both feet have just landed
            for (int n = Hands; n < Limbs; n++)
            {
                var sole = Read((Limb)n).Drawn;
                sole.y = transform.position.y;
                if (GaitGround.Below(sole + Vector3.up * MostLevel, 2f * MostLevel, out var hit))
                {
                    var step = steps[n];
                    step.Hint = DrawnHint(n);
                    Plant((Limb)n, new ContactTarget { Point = hit.point, Normal = GaitGround.Tread(hit.normal), Direction = facing * Quaternion.Euler(0f, TurnOut(n), 0f) * Vector3.forward, Hint = step.Hint, MaxStretch = 1f, Support = GaitGround.SupportOf(hit) }, 0.03f);
                    step.Go(GaitStep.Planted);
                    step.Planting = contacts[n].Planting;
                    step.Heel = 0f;
                    step.IsEarly = false;
                }
            }
        }

        /// <summary>From all fours once round, a little over one shoulder.</summary>
        Quaternion RollTurn(float share)
        {
            float round = Mathf.Lerp(share, Mathf.SmoothStep(0f, 1f, share), 0.5f), over = Mathf.Sin(Mathf.PI * share);
            return Quaternion.Euler(0f, 0f, rollSide * 16f * over) * Quaternion.Euler(motion.FourPitch + 360f * round, 0f, 0f) * Quaternion.Euler(0f, rollSide * 14f * over, 0f);
        }

        void DrawRoll(Quaternion facing, float share, float dt)
        {
            float k = 1f - Mathf.Exp(-24f * dt), fade = Mathf.Exp(-dt / 0.05f);
            float ball = Ease(0.02f, 0.25f, share) * (1f - Ease(Unrolls, 1f, share)), open = Ease(Unrolls, 0.95f, share);
            var before = visual.position;
            var turn = facing * RollTurn(share);
            rollOffTurn = isRollNew ? visual.rotation * Quaternion.Inverse(turn) : Quaternion.Slerp(Quaternion.identity, rollOffTurn, fade);
            visual.SetPositionAndRotation(transform.position + Vector3.up * Pivot, rollOffTurn * turn);
            shift = Vector3.zero;
            Torso(new Vector3(34f * ball, 0f, 0f), k);
            if (open < 0.5f)
            {
                Set(head, new Vector3(Mathf.Lerp(10f, 62f, ball), rollSide * 12f * ball, 0f), k);
            }
            else
            {
                SetQ(head, Quaternion.Inverse(model.rotation) * facing, k);
            }
            for (int i = 0; i < 2; i++)
            {
                float side = SideOf(i);
                if (share > HandsLeave && contacts[i].IsPlanted)
                {
                    contacts[i].Clear();      // the free arm goes on from how it is drawn
                }
                ArmTo(i, Vector3.Lerp(Local(side * 0.25f, 0.40f, 0.44f), Local(side * 0.25f, 0.68f, 0.60f), open), k, new Vector3(side, -0.5f, -0.2f), isFree: true);
                TurnLeg(thigh[i], new Vector3(Mathf.Lerp(-122f, -74f, open), 0f, side * 9f), k, dt);
                TurnLeg(shin[i], new Vector3(Mathf.Lerp(18f, 26f, open), 0f, side * 5f), k, dt);
            }
            for (int n = 0; n < Limbs; n++)
            {
                turnNow[n] = Quaternion.Slerp(turnNow[n], Lower(n).Now, k);
                isAimed[n] = true;
            }
            // whatever is lowest lies on the ground
            visual.position -= Vector3.up * LowestOfRoll(facing);
            rollOff = isRollNew ? before - visual.position : rollOff * fade;
            rollOff.y = Mathf.Max(rollOff.y, 0f);       // at a low frame rate the fall would go on into the ground for one frame
            isRollNew = false;
            visual.position += rollOff;
        }

        /// <summary>No faster than a leg turns in a running stride.</summary>
        void TurnLeg(Part part, Vector3 euler, float k, float dt)
        {
            var to = Quaternion.Euler(euler);
            SetQ(part, to, Mathf.Min(k, motion.LimbTurn.y * dt / Mathf.Max(Quaternion.Angle(part.Now, to), 1f)));
        }

        /// <summary>How far the lowest part is over the ground under it, m. Every part counts as the round shape that fits its box.</summary>
        float LowestOfRoll(Quaternion facing)
        {
            const float Apart = 0.35f, Fur = 0.015f;    // m
            var ahead = facing * Vector3.forward;
            float back = LevelAt(transform.position - ahead * Apart), front = LevelAt(transform.position + ahead * Apart), lowest = 10f;
            void Look(Matrix4x4 at, Bounds box)
            {
                var from = at.MultiplyPoint3x4(box.center) - transform.position;
                float down = Vector3.Scale(at.GetRow(1), box.extents).magnitude + Fur;
                lowest = Mathf.Min(lowest, from.y - down - Mathf.LerpUnclamped(back, front, 0.5f + 0.5f * Vector3.Dot(from, ahead) / Apart));
            }
            foreach (var skin in rollSkin)
            {
                Look(skin.transform.localToWorldMatrix, skin.localBounds);
            }
            for (int n = 0; n < Limbs; n++)
            {
                if (!contacts[n].IsPlanted)     // a hand that stands somewhere stays there, whatever the body does
                {
                    Look(Matrix4x4.TRS(Lower(n).T.TransformPoint(jointRest[n]), model.rotation * turnNow[n] * endRest[n], End(n).lossyScale), End(n).GetComponent<Renderer>().localBounds);
                }
            }
            return lowest;
        }
    }
}
