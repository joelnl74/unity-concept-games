using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Clips made by hand, laid over the calculated pose. Order in every frame, always the same:
    /// 1. UpdateClips: which clip, at what moment, and how much of it there is. By the clock, never by the frame.
    /// 2. The gait calculates the torso and the head; ClipTorso takes them to the clip, every turn the short way round.
    /// 3. The gait puts the feet on the ground under that body, and calculates the arms; Carry does so for the can.
    /// 4. ClipArms takes the arms to the clip, the can to the lips and the hand to the can.
    /// 5. Contacts, hands and feet, and after this script whatever is worn.
    /// What is calculated goes on underneath all the time, so a clip can give way at any moment. An arm that the gait or a hold has taken is
    /// no longer the clip's: those start from where the hand is drawn.
    /// </summary>
    public partial class OrangutanPose
    {
        const float CrushGrip = 0.12f;          // s in which the hand goes to the middle of the smaller can

        [Header("Clips made by hand")]
        [Tooltip("The unseen skeleton they are played on.")]
        [SerializeField, OptionalReference("Without it everything is calculated.")] ClipRig clipRig;
        [SerializeField, OptionalReference("Without it everything is calculated.")] OrangutanClips clips;

        readonly ClipPose clipNow = new ClipPose(), clipBefore = new ClipPose(), clipSample = new ClipPose();
        readonly ClipChoice ownChoice = new ClipChoice();
        ActClip playing;
        bool isPlayingMirrored, drinksByClip, idlesByClip, isClipLeaving;
        const float HurryOut = 1.25f;           // 1: evenly
        float playingAge, clipCross = 1f;
        float clipShare, clipIn, clipOut, clipFrom;     // how much of it is drawn; how far it has come, and gone, and from how much of it

        // what was calculated for the arms before the clip went over it: that goes on from there
        readonly Quaternion[] upperUnder = new Quaternion[Hands], foreUnder = new Quaternion[Hands];
        readonly float[] stretchUnder = new float[Hands];
        readonly bool[] isOver = new bool[Hands];

        /// <summary>What it could do with clips, null when it has none.</summary>
        public OrangutanClips Clips => clipRig != null ? clips : null;
        /// <summary>The clip it follows or has just left, null when there is nothing of it left.</summary>
        public ActClip Playing => clipShare > 0f ? playing : null;
        /// <summary>Seconds into that clip.</summary>
        public float PlayingAge => playingAge;
        /// <summary>0 everything is calculated, 1 everything is from the clip.</summary>
        public float ClipShare => clipShare;
        /// <summary>Clip or calculated, switched while it runs.</summary>
        public ClipChoice Choice => game != null ? game.ClipChoice : ownChoice;

        bool WantsDrinkClip => Clips != null && !IsLounging && (Choice.Drink ?? clips.IsDrinkClip);
        bool MayWalkAndDrink => drink != null && drinksByClip && clips.Drink.MayWalk && ape.State == ApeState.Ground;
        float SecondsOfDrink(DrinkCan can, bool isClip) => isClip ? clips.Drink.Seconds : can.Config.Seconds;
        float WhenDrinking(ClipEvent what, int number, float calculated) => drinksByClip ? clips.Drink.When(what, number) : calculated;

        /// <summary>The clip has the hands: also for a moment after it when nobody is in a hurry, so that they come down with it and not ahead of it.</summary>
        bool IsClipHolding => idlesByClip || isClipLeaving && clipShare > 0.4f;

        /// <summary>It stands and waits as in the clip: up on two feet, both hands free.</summary>
        bool WaitsByClip(bool isResting)
        {
            return isResting && Clips != null && (Choice.Idle ?? clips.IsIdleClip) && waitedFor > clips.IdlesAfter
                && (act == IdleAct.None || IsOnTwoFeet(act) && !isActing) && crowded < 0.05f && Mathf.Abs(slope) < 0.2f;
        }

        void UpdateClips(float dt)
        {
            if (Clips == null)
            {
                return;
            }
            if (!isOnGround)
            {
                idlesByClip = false;
                isOver[0] = isOver[1] = false;      // the other states go on from how the arms are drawn
            }
            isClipLeaving = false;
            ActClip wanted = null;
            float age = 0f;
            bool isMirrored = false;
            if (drink != null && drinksByClip)
            {
                wanted = clips.Drink;
                age = drinkAge;
                isMirrored = wanted.Hand != 1;
            }
            else if (idlesByClip)
            {
                wanted = clips.IdleAt(waitedFor - clips.IdlesAfter, out age, out isMirrored);
            }
            if (wanted != null)
            {
                if (wanted != playing || isMirrored != isPlayingMirrored)
                {
                    clipBefore.Set(clipNow, clipNow, 1f);
                    clipCross = clipShare > 0f ? 0f : 1f;
                    playing = wanted;
                    isPlayingMirrored = isMirrored;
                }
                playingAge = age;
                if (clipOut > 0f)
                {
                    clipIn = 0.5f - Mathf.Sin(Mathf.Asin(1f - 2f * clipShare) / 3f);      // where SmoothStep is as much as is drawn
                    clipOut = 0f;
                }
                clipIn = Mathf.MoveTowards(clipIn, 1f, dt / playing.BlendIn);
                clipShare = Mathf.SmoothStep(0f, 1f, clipIn);
                clipCross = Mathf.MoveTowards(clipCross, 1f, dt / playing.BlendIn);
            }
            else if (clipShare > 0f)
            {
                bool isCalm = isOnGround && !isMoving && ape.MoveInput.sqrMagnitude < 0.01f;
                isClipLeaving = isCalm;
                if (clipOut <= 0f)
                {
                    clipFrom = clipShare;
                }
                clipOut = Mathf.MoveTowards(clipOut, 1f, dt / (isCalm ? playing.BlendOut : playing.BreakOff));
                // in a hurry it is quick at first and gentle at the end: by then the body is on its way and moves the arms itself
                float gone = isCalm ? Mathf.SmoothStep(0f, 1f, clipOut) : 1f - Mathf.Pow(1f - clipOut, HurryOut);
                clipShare = clipOut >= 1f ? 0f : clipFrom * (1f - gone);
            }
            if (clipShare <= 0f)
            {
                clipIn = clipOut = 0f;
                return;
            }
            if (!clipRig.IsReady)
            {
                clipRig.Prepare(clips.Drink.Clip, clips.Idle.Clip, clips.IdleMoment.Clip);
            }
            clipRig.Sample(playing.Clip, playingAge, clipSample);       // broken off it stays at the moment where it was
            if (isPlayingMirrored)
            {
                clipSample.Mirror();
            }
            clipNow.Set(clipBefore, clipSample, Mathf.SmoothStep(0f, 1f, clipCross));
        }

        /// <summary>Hips, back and head, right after they are calculated and before the feet are put on the ground.</summary>
        void ClipTorso(Quaternion facing)
        {
            for (int i = 0; i < Hands; i++)
            {
                if (isOver[i])
                {
                    upperArm[i].Now = upperUnder[i];
                    foreArm[i].Now = foreUnder[i];
                    stretch[i] = stretchUnder[i];
                    isOver[i] = false;
                }
            }
            float share = ClipShare;
            if (share <= 0f)
            {
                return;
            }
            Quaternion headTurn = model.rotation * head.Now;
            float torso = playing.Moves(BodyParts.Torso) ? share * (playing.MayWalk ? 1f - walkAmount : 1f) : 0f;
            if (torso > 0f)
            {
                Quaternion pelvisTurn = Quaternion.Slerp(model.rotation * pelvis.Now, facing * clipNow.Turns[ClipPose.Pelvis], torso);
                Quaternion chestTurn = Quaternion.Slerp(model.rotation * chest.Now, facing * clipNow.Turns[ClipPose.Chest], torso);
                Vector3 hips = Vector3.Lerp(model.TransformPoint(hipsRest), transform.position + Vector3.up * hipLevel + facing * clipNow.Hips, torso);
                visual.rotation = Quaternion.Slerp(visual.rotation, facing * clipNow.Turns[ClipPose.Pelvis], torso);
                visual.position += hips - model.TransformPoint(hipsRest);
                Quaternion toModel = Quaternion.Inverse(model.rotation);
                Spine(toModel * pelvisTurn, toModel * chestTurn, Mathf.Lerp(spineExtra, clipNow.Extra, torso), 1f);
                Vector3 thick = Vector3.one * Mathf.Lerp(1f, clipNow.Belly, torso);
                thick[pelvis.Axis] = 1f;
                pelvis.T.localScale = Vector3.Scale(pelvis.T.localScale, thick);
            }
            ClipHead(facing, share, headTurn);
        }

        /// <summary>Takes the head from this turn in the world to the clip and to where the player looks.</summary>
        void ClipHead(Quaternion facing, float share, Quaternion turn)
        {
            if (playing.Moves(BodyParts.Head))
            {
                Quaternion look = Quaternion.Euler(lookNow.x * playing.FollowsLook, lookNow.y * playing.FollowsLook, 0f);
                turn = Quaternion.Slerp(turn, facing * look * clipNow.Turns[ClipPose.Head], share);
            }
            SetQ(head, Quaternion.Inverse(model.rotation) * turn, 1f);
        }

        /// <summary>The arms and what it holds, after everything calculated and before contacts are drawn.</summary>
        void ClipArms()
        {
            float share = ClipShare;
            if (share <= 0f)
            {
                return;
            }
            var facing = Quaternion.Euler(0f, ape.Facing, 0f);
            if (!isOnGround)
            {
                ClipHead(facing, share, model.rotation * head.Now);      // it does not leave with a jerk, and the can at the lips with it
            }
            DrinkCan can = playing == clips.Drink ? DrinkInHand : null;
            for (int i = 0; i < Hands; i++)
            {
                bool holds = can != null && i == 1;
                bool isFree = holds || !contacts[i].IsActive && (isOnGround ? steps[i].Step == GaitStep.Free : ape.State == ApeState.Air);
                if (!isFree || !playing.Moves(i == 0 ? BodyParts.LeftArm : BodyParts.RightArm))
                {
                    continue;
                }
                upperUnder[i] = upperArm[i].Now;
                foreUnder[i] = foreArm[i].Now;
                stretchUnder[i] = stretch[i];
                isOver[i] = isOnGround;
                Quaternion handTurn = model.rotation * (isAimed[i] ? turnNow[i] : foreArm[i].Now);
                Vector3 wrist = foreArm[i].T.TransformPoint(jointRest[i]);
                Quaternion upper = Quaternion.Slerp(model.rotation * upperArm[i].Now, facing * clipNow.Turns[ClipPose.UpperArm + i], share);
                Quaternion fore = Quaternion.Slerp(model.rotation * foreArm[i].Now, facing * clipNow.Turns[ClipPose.Forearm + i], share);
                stretch[i] = Mathf.Lerp(stretch[i], 1f, share);
                if (holds)
                {
                    HoldByClip(can, i, facing, share, ref handTurn, ref wrist);
                    ArmReach.Correct((wrist - upperArm[i].T.position) / stretch[i], Upper, ForeBone, ref upper, ref fore);
                }
                else
                {
                    handTurn = Quaternion.Slerp(handTurn, facing * clipNow.Turns[ClipPose.Hand + i], share);
                }
                ScaleArm(i);
                Quaternion toModel = Quaternion.Inverse(model.rotation);
                SetQ(upperArm[i], toModel * upper, 1f);
                SetQ(foreArm[i], toModel * fore, 1f);
                turnNow[i] = toModel * handTurn;
                isAimed[i] = true;
                if (share > 0.5f)
                {
                    isOpen[i] = playing.IsOpen(isPlayingMirrored ? 1 - i : i, playingAge);
                }
            }
        }

        /// <summary>
        /// Takes the can from where it is carried to where the clip has it, at the lips exactly onto them whatever way the head is turned,
        /// and says where wrist and hand are that hold it.
        /// </summary>
        void HoldByClip(DrinkCan can, int hand, Quaternion facing, float share, ref Quaternion handTurn, ref Vector3 wrist)
        {
            DrinkConfig steps = can.Config;
            Vector3 carried = carryHand.position;
            Quaternion carriedTurn = carryHand.rotation;
            // how the hand lies round the can: calculated, and in the clip
            Vector3 grip = Quaternion.Inverse(carriedTurn) * (wrist - carried);
            Quaternion gripTurn = Quaternion.Inverse(carriedTurn) * handTurn;
            Quaternion fromCan = Quaternion.Inverse(clipNow.CanTurn);
            Vector3 clipGrip = fromCan * (clipNow.Wrists[hand] - clipNow.Can);
            if (can.IsEmpty)
            {
                clipGrip.y *= 1f - Ease(0f, CrushGrip, playingAge - playing.When(ClipEvent.Empty));
            }

            Quaternion face = model.rotation * head.Now, turn = facing * clipNow.CanTurn;
            Vector3 place = transform.position + Vector3.up * (isOnGround ? hipLevel : 0f) + facing * clipNow.Can;
            float lips = playing.AtLips(playingAge);
            if (lips > 0f)
            {
                Quaternion tipped = face * Quaternion.Inverse(clipNow.Turns[ClipPose.Head]) * clipNow.CanTurn;
                place = Vector3.Lerp(place, head.T.position + face * steps.Lips - tipped * steps.Rim, lips);
                turn = Quaternion.Slerp(turn, tipped, lips);
            }
            // on the way out it first leaves the face, then goes down
            place = Vector3.Lerp(carried, place, share) + face * Vector3.forward * (WayRound * lips * Mathf.Sin(Mathf.PI * share));
            turn = Quaternion.Slerp(carriedTurn, turn, share);
            carryHand.SetPositionAndRotation(place, turn);
            wrist = place + turn * Vector3.Lerp(grip, clipGrip, share);
            handTurn = turn * Quaternion.Slerp(gripTurn, fromCan * clipNow.Turns[ClipPose.Hand + hand], share);
        }
    }
}
