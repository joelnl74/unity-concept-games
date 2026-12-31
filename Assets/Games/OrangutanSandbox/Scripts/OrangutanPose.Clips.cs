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
        const int FacingSteps = 2048;           // round, as in the reports to the other window
        const float LateStart = 0.4f;           // s that a scratch may have begun already
        const float RuffleShare = 0.6f, MostRuffled = 3.5f, RuffleSettles = 5f;     // of the way of the hand; degrees; a second
        const float CrownAbove = 0.28f;         // m from the neck to the top of the head
        const float HoldsBack = 0.35f;         // of the clip: a hand that only hung there and has to go to the ground in a hurry, at the start of its way
        const float HoldsUntil = 0.3f;          // of the clip: then the gait takes the hands to the ground
        const float CrushGrip = 0.12f;          // s in which the hand goes to the middle of the smaller can

        [Header("Clips made by hand")]
        [Tooltip("The unseen skeleton they are played on.")]
        [SerializeField, OptionalReference("Without it everything is calculated.")] ClipRig clipRig;
        [SerializeField, OptionalReference("Without it everything is calculated.")] OrangutanClips clips;

        readonly ClipPose clipNow = new ClipPose(), clipBefore = new ClipPose(), clipSample = new ClipPose();
        readonly ClipChoice ownChoice = new ClipChoice();
        readonly IdleRounds rounds = new IdleRounds();
        ActClip playing, idleClip;
        bool hasRounds, isIdleMirrored, isRuffling;
        float idleFor, idleAge;
        Vector3 ruffledFrom, ruffled;           // where the hand is on its head on average, and how far from there, m
        Quaternion crownRest;
        bool isPlayingMirrored, drinksByClip, idlesByClip, isClipLeaving;
        const float HurryOut = 1.25f;           // 1: evenly
        float playingAge, clipCross = 1f;
        float clipShare, clipIn, clipOut, clipFrom;     // how much of it is drawn; how far it has come, and gone, and from how much of it

        // what was calculated for the arms before the clip went over it: that goes on from there
        readonly Quaternion[] upperUnder = new Quaternion[Hands], foreUnder = new Quaternion[Hands];
        readonly float[] stretchUnder = new float[Hands];
        readonly bool[] isOver = new bool[Hands];
        // between the two: the turns of shoulder, elbow and wrist in the frame before
        readonly bool[] isTurning = new bool[Hands];
        readonly float[] armShare = new float[Hands];
        readonly Quaternion[] turnedFrom = new Quaternion[3 * Hands], turnedTo = new Quaternion[3 * Hands];

        /// <summary>What it could do with clips, null when it has none.</summary>
        public OrangutanClips Clips => clipRig != null ? clips : null;
        /// <summary>The clip it follows or has just left, null when there is nothing of it left.</summary>
        public ActClip Playing => clipShare > 0f ? playing : null;
        /// <summary>Seconds into that clip.</summary>
        public float PlayingAge => playingAge;
        /// <summary>0 everything is calculated, 1 everything is from the clip.</summary>
        public float ClipShare => clipShare;
        /// <summary>The same for one arm in this frame, 0 left and 1 right: the gait may have it already.</summary>
        public float ClipShareOf(int arm) => armShare[arm];
        /// <summary>Clip or calculated, switched while it runs.</summary>
        public ClipChoice Choice => game != null ? game.ClipChoice : ownChoice;

        bool WantsDrinkClip => Clips != null && !IsLounging && (Choice.Drink ?? clips.IsDrinkClip);
        bool MayWalkAndDrink => drink != null && drinksByClip && clips.Drink.MayWalk && ape.State == ApeState.Ground;
        float SecondsOfDrink(DrinkCan can, bool isClip) => isClip ? clips.Drink.Seconds : can.Config.Seconds;
        float WhenDrinking(ClipEvent what, int number, float calculated) => drinksByClip ? clips.Drink.When(what, number) : calculated;

        /// <summary>The clip has the hands: also for a moment after it when nobody is in a hurry, so that they come down with it and not ahead of it.</summary>
        bool IsClipHolding => idlesByClip || isClipLeaving && clipShare > HoldsUntil;

        bool WantsIdleClip => Clips != null && (Choice.Idle ?? clips.IsIdleClip);
        /// <summary>In the middle of a scratch, or never on all fours: then what is calculated has to wait longer.</summary>
        float RestsFor => !idlesByClip ? restUntil : idleClip == clips.Idle && clips.StandingShare >= 1f ? Mathf.Max(restUntil, clips.RestSeconds) : float.PositiveInfinity;

        /// <summary>What something worn lies over. Whoever dresses it says so.</summary>
        public BodyCover Covered { get; set; }

        /// <summary>For pictures and tests: it stands and looks round for so long, then does this once. Null: only that. Any input still ends it.</summary>
        public void WaitNow(ActClip moment, bool isOtherHand, float standing)
        {
            waitedFor = Mathf.Max(waitedFor, clips.IdlesAfter + 0.001f);
            StartRounds();
            rounds.Put(moment, isOtherHand, idleFor, standing);
        }

        void StartRounds()
        {
            if (!hasRounds)
            {
                // which way it faces is what every window knows, in the steps in which it is told
                rounds.Begin(Mathf.RoundToInt(Mathf.Repeat(ape.Facing, 360f) / 360f * FacingSteps) % FacingSteps, clips, Covered);
                hasRounds = true;
            }
        }

        /// <summary>
        /// How long it waits, without what is calculated in between, and what it does at that point by a clip: nothing while it is on all
        /// fours. A scratch is seen from its start or not at all.
        /// </summary>
        bool WaitsByClip(bool isResting, float dt)
        {
            ActClip before = idlesByClip ? idleClip : null;
            idleClip = null;
            if (!WantsIdleClip || waitedFor <= clips.IdlesAfter)
            {
                idleFor = 0f;
                hasRounds = false;
                return false;
            }
            StartRounds();
            bool isFree = act == IdleAct.None || IsOnTwoFeet(act) && !isActing;
            idleFor += act == IdleAct.None ? dt : 0f;
            if (!isResting || !isFree || crowded >= 0.05f || Mathf.Abs(slope) >= 0.2f)
            {
                return false;
            }
            ActClip wanted = rounds.At(idleFor, clips, Covered, out idleAge, out isIdleMirrored);
            idleClip = wanted == null || wanted == clips.Idle || wanted == before || idleAge < LateStart ? wanted : null;
            if (before != null && idleClip == null)
            {
                restedFor = 0f;         // down on all fours it first rests
            }
            return idleClip != null;
        }

        void UpdateClips(float dt)
        {
            if (Clips == null)
            {
                return;
            }
            Ruffle(dt);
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
                wanted = idleClip;
                age = idleAge;
                isMirrored = isIdleMirrored;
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
                clipRig.Prepare(clips.AllClips());
                crownRest = headCrown.transform.localRotation;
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
            float whole = ClipShare;
            if (whole <= 0f)
            {
                isTurning[0] = isTurning[1] = false;
                armShare[0] = armShare[1] = 0f;
                return;
            }
            var facing = Quaternion.Euler(0f, ape.Facing, 0f);
            if (!isOnGround)
            {
                ClipHead(facing, whole, model.rotation * head.Now);      // it does not leave with a jerk, and the can at the lips with it
            }
            DrinkCan can = playing == clips.Drink ? DrinkInHand : null;
            for (int i = 0; i < Hands; i++)
            {
                bool holds = can != null && i == 1;
                bool isFree = holds || !contacts[i].IsActive && (isOnGround ? steps[i].Step != GaitStep.Planted : ape.State == ApeState.Air);
                if (!isFree || !playing.Moves(i == 0 ? BodyParts.LeftArm : BodyParts.RightArm))
                {
                    isTurning[i] = false;
                    armShare[i] = 0f;
                    continue;
                }
                float share = whole;
                if (isOnGround && !holds && steps[i].Step == GaitStep.Swinging)
                {
                    float left = 1f - steps[i].Progress;
                    share *= isClipLeaving ? 0f : left * left * (playing.Hand == (isPlayingMirrored ? 1 - i : i) ? playing.HoldsBack : HoldsBack);
                }
                upperUnder[i] = upperArm[i].Now;
                foreUnder[i] = foreArm[i].Now;
                stretchUnder[i] = stretch[i];
                isOver[i] = isOnGround;
                Quaternion handTurn = model.rotation * (isAimed[i] ? turnNow[i] : foreArm[i].Now);
                Vector3 wrist = foreArm[i].T.TransformPoint(jointRest[i]);
                Quaternion upper = OneWay(i, 0, model.rotation * upperArm[i].Now, facing * clipNow.Turns[ClipPose.UpperArm + i], share);
                Quaternion fore = OneWay(i, 1, model.rotation * foreArm[i].Now, facing * clipNow.Turns[ClipPose.Forearm + i], share);
                stretch[i] = Mathf.Lerp(stretch[i], 1f, share);
                if (holds)
                {
                    HoldByClip(can, i, facing, share, ref handTurn, ref wrist);
                    ArmReach.Correct((wrist - upperArm[i].T.position) / stretch[i], Upper, ForeBone, ref upper, ref fore);
                }
                else
                {
                    handTurn = OneWay(i, 2, handTurn, facing * clipNow.Turns[ClipPose.Hand + i], share);
                }
                isTurning[i] = share < 1f;
                armShare[i] = share;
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

        /// <summary>The hair on its head goes a little to and fro with the hand that scratches there.</summary>
        void Ruffle(float dt)
        {
            bool isOnIt = clipShare > 0.9f && playing.IsInHair(playingAge);
            if (isOnIt)
            {
                int hand = isPlayingMirrored ? 1 - playing.Hand : playing.Hand;
                Vector3 at = Quaternion.Inverse(model.rotation * head.Now) * (foreArm[hand].T.TransformPoint(jointRest[hand]) - head.T.position);
                ruffledFrom = isRuffling ? Vector3.Lerp(ruffledFrom, at, 1f - Mathf.Exp(-RuffleSettles * dt)) : at;
                ruffled = at - ruffledFrom;
            }
            else if (ruffled != Vector3.zero)
            {
                ruffled = Vector3.MoveTowards(ruffled, Vector3.zero, 0.15f * dt);
            }
            if (isOnIt || isRuffling || ruffled != Vector3.zero)
            {
                Vector2 turn = Vector2.ClampMagnitude(new Vector2(ruffled.x, ruffled.z) * (RuffleShare / CrownAbove * Mathf.Rad2Deg), MostRuffled);
                headCrown.transform.localRotation = crownRest * Quaternion.Euler(turn.y, 0f, -turn.x);
            }
            isRuffling = isOnIt || ruffled != Vector3.zero;
        }

        /// <summary>
        /// From what is calculated to the clip on the way round that was the shorter one when it began. With a hand on its head or behind
        /// it the two are half a turn apart, and the shorter way can change while it comes down.
        /// </summary>
        Quaternion OneWay(int arm, int joint, Quaternion from, Quaternion to, float share)
        {
            int n = arm * 3 + joint;
            if (isTurning[arm])
            {
                from = Quaternion.Dot(from, turnedFrom[n]) < 0f ? Negative(from) : from;
                to = Quaternion.Dot(to, turnedTo[n]) < 0f ? Negative(to) : to;
            }
            else if (Quaternion.Dot(from, to) < 0f)
            {
                to = Negative(to);
            }
            turnedFrom[n] = from;
            turnedTo[n] = to;
            float angle = Mathf.Acos(Mathf.Clamp(Quaternion.Dot(from, to), -1f, 1f)), all = Mathf.Sin(angle);
            if (all < 0.01f)
            {
                return Quaternion.Slerp(from, to, share);
            }
            float a = Mathf.Sin((1f - share) * angle) / all, b = Mathf.Sin(share * angle) / all;
            return new Quaternion(from.x * a + to.x * b, from.y * a + to.y * b, from.z * a + to.z * b, from.w * a + to.w * b).normalized;
        }

        static Quaternion Negative(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, -q.w);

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
