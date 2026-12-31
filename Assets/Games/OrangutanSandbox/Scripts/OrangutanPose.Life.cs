using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// What makes the orangutan look awake: things it does while it waits, looking at whoever is near, greeting and laughing at
    /// people, and other ways to jump, land and hang. None of it changes the game, and any input ends it.
    /// </summary>
    public partial class OrangutanPose
    {
        const float LookEvery = 0.2f;           // s between looks around, which go through everybody in town
        const float LongestWish = 3f;           // s that something it wants to do waits until it stands still
        const float LongestStepOut = 1.2f;       // s, then it sits down wherever its feet are
        const float FeetToSit = 0.27f;          // m ahead of the hips, where the feet go before it sits down
        const float DrawLegsIn = 0.7f;          // s before it gets up
        const float GreetAgain = 25f;           // s before it greets the same one or bats again
        const float GreetNext = 6f;             // s before it greets somebody else
        const float LowerArms = 0.4f;           // s before it goes down on all fours that the arms come down
        const int LongLeap = 0, TuckedLeap = 1, StarLeap = 2, Somersault = 3;

        readonly System.Random whims = new System.Random(23);       // its own, so that ways to hang come in the same order as ever

        // waiting
        IdleAct act, lastAct, actBefore, wishedAct;
        float actAge, actSeconds, waitedFor, wishedAt = -10f, seated, nibble;
        bool isActing;                          // the act itself, without going down again afterwards
        int actHand = 1;
        Vector3 actLook, actTurn;               // of the head and of the whole body, degrees
        float actRise;                          // of the hips, m

        // the orangutan of the other player only does what that player's window tells
        const float AnotherOne = 0.5f;          // s that the told age is behind the shown one, then it is the same act once more
        const float GreetedWithin = 2f;         // times the greeting range; both may have moved on a little since
        bool isTold;
        IdleAct toldAct;
        int toldHand;
        float toldAge;

        // looking at somebody
        Transform interest, greeted;
        float lookAroundAt, boredAt, watching, greetedAt = -100f, swattedAt = -100f, aimedAt = -10f, interestHeight;
        Vector3 watchNow, lastAim;
        Townsperson fallen;                     // the last one it laughed at

        // in the air, landing and hanging
        int leapStyle;
        float leapShow, flipFor = -1f, landedAt = -10f, landSide, dangling;

        /// <summary>What it is doing by itself right now.</summary>
        public IdleAct Act => IsDrinking ? IdleAct.Drink : act;
        /// <summary>Seconds since that began.</summary>
        public float ActAge => IsDrinking ? drinkAge : actAge;
        /// <summary>The arm it does that with: 0 left, 1 right.</summary>
        public int ActHand => IsDrinking ? 1 : actHand;
        /// <summary>0 standing, 1 sitting on the ground.</summary>
        public float Seated => seated;
        /// <summary>Whom or what it looks at by itself, null when it looks where its player looks.</summary>
        public Transform Interest => watching > 0f ? interest : null;
        /// <summary>A wide brim is in the way of a hand above the eyes.</summary>
        public bool HasWideHat { get; set; }
        /// <summary>Test hook: 0 long, 1 tucked, 2 star, 3 somersault. Below 0 it chooses.</summary>
        [System.NonSerialized] public int ExternalLeap = -1;

        /// <summary>Starts one of its idle moves now. For pictures and tests; any input still ends it.</summary>
        public void Play(IdleAct wanted, int hand = 1)
        {
            if (wanted == IdleAct.Drink && !IsLounging)       // in the beach chair it takes a few gulps and keeps the can
            {
                Drink();
                return;
            }
            act = wanted;
            actAge = 0f;
            actSeconds = SecondsOf(wanted);
            actHand = hand;
        }

        /// <summary>
        /// For the orangutan of somebody else: this is what it does now, for so long already. From the first call on it does nothing
        /// by itself any more, also when it is told that there is nothing.
        /// </summary>
        public void Follow(IdleAct told, int hand, float age)
        {
            isTold = true;
            toldAct = told == IdleAct.Drink ? IdleAct.None : told;     // that is no whim: it goes with the can in its hand
            toldDrink = told == IdleAct.Drink ? age : -1f;
            toldHand = hand;
            toldAge = age;
        }

        // ------------------------------------------------------------------ choosing
        void EndAct(bool isFirst)
        {
            if (act != IdleAct.None)
            {
                actBefore = lastAct;
                lastAct = act;
            }
            act = IdleAct.None;
            restedFor = 0f;
            float spread = isFirst ? 0f : 0.35f * motion.RestSeconds.y * ((float)whims.NextDouble() * 2f - 1f);
            restUntil = isFirst ? motion.RestSeconds.x : motion.RestSeconds.y + spread;
            isActing = isRising = isScratching = false;
        }

        float SecondsOf(IdleAct wanted)
        {
            if (wanted == IdleAct.Scratch)
            {
                return motion.ScratchSeconds;
            }
            foreach (var move in motion.IdleMoves)
            {
                if (move.Act == wanted)
                {
                    return move.Seconds;
                }
            }
            return 2f;
        }

        /// <summary>From the start until it is down again or back on all fours.</summary>
        float WholeOf(IdleAct a) => SecondsOf(a) + (IsOnTwoFeet(a) ? 2f * motion.RiseSeconds : a == IdleAct.Sit ? 2f * motion.SitDownSeconds : 0.2f);

        static bool IsOnTwoFeet(IdleAct a) => a == IdleAct.Scratch || a == IdleAct.LookOut || a == IdleAct.Stretch || a == IdleAct.Wave || a == IdleAct.Cheer || a == IdleAct.Swat;

        /// <summary>Something happened that it wants to react to. It does so as soon as it stands still, or not at all.</summary>
        void Wish(IdleAct wanted)
        {
            if (isTold)
            {
                return;     // its own window decides that
            }
            wishedAct = wanted;
            wishedAt = Time.time;
        }

        IdleAct ChooseAct()
        {
            // no room or no level ground: only what it can do on all fours
            bool isRoomy = crowded < 0.05f && Mathf.Abs(slope) < 0.2f;
            float all = 0f;
            foreach (var move in motion.IdleMoves)
            {
                all += ChanceOf(move, isRoomy);
            }
            float roll = (float)whims.NextDouble() * all;
            foreach (var move in motion.IdleMoves)
            {
                float chance = ChanceOf(move, isRoomy);
                if (chance > 0f && (roll -= chance) <= 0f)
                {
                    return move.Act;
                }
            }
            return IdleAct.Scratch;
        }

        float ChanceOf(in IdleMove move, bool isRoomy)
        {
            bool isOut = move.Act == lastAct || move.Act == actBefore || move.Act == IdleAct.Sit && waitedFor < motion.SitAfterSeconds
                || move.Act == IdleAct.LookOut && HasWideHat
                || move.Act == IdleAct.Scratch && WantsIdleClip      // the clip does that better
                || !isRoomy && (move.Act == IdleAct.Sit || IsOnTwoFeet(move.Act));
            return isOut ? 0f : move.Chance;
        }

        /// <summary>Somebody else, such as HatTip, has put this hand somewhere. Idle moves give way to that.</summary>
        bool IsBorrowed(int hand) => contacts[hand].IsPlanted && !(steps[hand].Step == GaitStep.Planted && contacts[hand].Planting == steps[hand].Planting);

        /// <summary>Both feet stand where they belong when it sits, so the body can go down between them.</summary>
        bool AreFeetOut
        {
            get
            {
                for (int n = Hands; n < Limbs; n++)
                {
                    if (steps[n].Step != GaitStep.Planted || !contacts[n].IsPlanted)
                    {
                        return false;
                    }
                    contacts[n].Resolve(out var point, out _, out _);
                    var off = Vector3.ProjectOnPlane(point - transform.position - Quaternion.Euler(0f, ape.Facing, 0f) * Usual(n), Vector3.up);
                    if (off.magnitude > 0.12f)
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        /// <summary>The same act as in the window of its player, at the same point.</summary>
        void FollowAct()
        {
            if (toldAct == IdleAct.None || toldAge > WholeOf(toldAct))
            {
                isQuick |= (isActing || isMoving) && (upright > 0f || seated > 0f);     // broken off
                EndAct(isFirst: true);
                return;
            }
            if (act != toldAct || toldAge < actAge - AnotherOne)
            {
                EndAct(isFirst: true);
                Play(toldAct, toldHand);
                if (act == IdleAct.Wave)
                {
                    FindGreeted();
                }
                if (isBodyNew && toldAge > motion.SitDownSeconds)
                {
                    // seen for the first time in the middle of it
                    seated = act == IdleAct.Sit ? 1f : 0f;
                    upright = IsOnTwoFeet(act) ? 1f : 0f;
                }
            }
            actHand = toldHand;
            actAge = toldAge;
        }

        /// <summary>Starts, runs and ends what it does while it stands still.</summary>
        void UpdateRest(float dt)
        {
            bool isStill = !isMoving && !hasStick && ape.enabled && ape.State == ApeState.Ground;
            bool isResting = isStill && ape.Carried == null && inHand == null && !IsBorrowed(0) && !IsBorrowed(1);
            waitedFor = isStill ? waitedFor + dt : 0f;
            if (isTold)
            {
                FollowAct();
            }
            else if (!isResting)
            {
                isQuick |= upright > 0f || seated > 0f;
                EndAct(isFirst: true);
            }
            else if (act == IdleAct.None)
            {
                restedFor += dt;
                if (Time.time - wishedAt < LongestWish && wishedAct != IdleAct.None && restedFor > 0.25f)
                {
                    Play(wishedAct, wishedAct == IdleAct.Wave || wishedAct == IdleAct.Swat ? HandTowards(interest) : 1);
                    wishedAct = IdleAct.None;
                }
                else if (restedFor > RestsFor)
                {
                    Play(ChooseAct());
                }
            }
            bool isTall = IsOnTwoFeet(act), isLow = act == IdleAct.Sit;
            float rise = isLow ? motion.SitDownSeconds : motion.RiseSeconds;
            if (act != IdleAct.None)
            {
                actAge += isTold ? 0f : dt;
                float whole = isTall || isLow ? rise + actSeconds : actSeconds;
                isActing = actAge < whole;
                isRising = isTall && isActing;
                isScratching = isRising && act == IdleAct.Scratch && actAge > 0.4f * rise;
                if (actAge > WholeOf(act))
                {
                    EndAct(isFirst: false);
                }
            }
            bool wasByClip = idlesByClip;
            idlesByClip = WaitsByClip(isResting, dt);
            isClipLeaving |= wasByClip && !idlesByClip && isResting;       // from this frame on, or the gait has the hands for one frame
            bool isUp = isRising || ape.CarriesHeavy || IsDrinking || IsClipHolding, isDown = isLow && isActing && (seated > 0f || AreFeetOut || actAge > LongestStepOut);
            isQuick &= (upright > 0f || seated > 0f) && !isUp && !isDown;
            // with a can on its way down from the mouth the body does not drop away under it
            float drop = lowered != null ? lowered.Config.BodyDownSeconds : motion.DropSeconds;
            upright = Mathf.MoveTowards(upright, isUp ? 1f : 0f, dt / (isQuick ? drop : motion.RiseSeconds));
            seated = Mathf.MoveTowards(seated, isDown ? 1f : 0f, dt / (isQuick ? 1.4f * motion.DropSeconds : motion.SitDownSeconds));

            bool eats = isStill && ape.Carried != null && ape.Carried.Definition.Food && waitedFor > motion.NibbleAfterSeconds && Mathf.Repeat(waitedFor - motion.NibbleAfterSeconds, 6f) < 3.4f;
            nibble = Mathf.MoveTowards(nibble, eats ? 1f : 0f, dt * (isStill ? 2.4f : 8f));
            MoveInAct(dt, isStill);
        }

        int HandTowards(Transform who)
        {
            return who != null && Vector3.Dot(who.position - transform.position, Quaternion.Euler(0f, ape.Facing, 0f) * Vector3.right) < 0f ? 0 : 1;
        }

        // ------------------------------------------------------------------ moving
        /// <summary>How the act turns head and body right now. Eased, so that starting and breaking off never jerk.</summary>
        void MoveInAct(float dt, bool isStill)
        {
            Vector3 look = Vector3.zero, turn = Vector3.zero;
            float high = 0f, age = actAge, ease = 14f;
            if (isActing)
            {
                float on = Ease(0f, 0.3f, age) * (1f - Ease(actSeconds - 0.25f, actSeconds, age)), side = SideOf(actHand);
                switch (act)
                {
                    case IdleAct.LookOut:
                        look = new Vector3(-6f, 52f * Mathf.Sin((age - motion.RiseSeconds) * 1.7f), 0f);
                        turn = new Vector3(4f, 0.25f * look.y, 0f);
                        break;
                    case IdleAct.Stretch:
                        look = new Vector3(-24f, 0f, 6f * Mathf.Sin(age * 3f));
                        turn = new Vector3(-9f, 0f, 5f * Mathf.Sin(age * 2.2f));
                        break;
                    case IdleAct.Sit:
                        // now and then it looks up from its belly
                        look = Mathf.Repeat(age, 5f) < 2.6f ? new Vector3(20f, 6f, 5f) : new Vector3(-4f, 34f * Mathf.Sin(age * 0.9f), 0f);
                        turn = new Vector3(0f, 0f, 2.5f * Mathf.Sin(age * 1.3f));
                        break;
                    case IdleAct.Shake:
                        float much = Mathf.Sin(Mathf.PI * Mathf.Clamp01(age / actSeconds));
                        turn = new Vector3(0f, 0f, 9f * much * Mathf.Sin(age * 30f));
                        look = new Vector3(8f * much, 0f, 20f * much * Mathf.Sin(age * 30f - 1.1f));
                        ease = 60f;
                        break;
                    case IdleAct.ScratchSide:
                        turn = new Vector3(-4f, 0f, 6f * side) * on;
                        look = new Vector3(10f, 22f * side, -12f * side) * on;
                        break;
                    case IdleAct.Sniff:
                        turn = new Vector3(11f, 5f * Mathf.Sin(age * 1.6f), 0f) * on;
                        look = new Vector3(34f + 4f * Mathf.Sin(age * 11f), 20f * Mathf.Sin(age * 1.6f), 0f) * on;
                        high = -0.02f * on;
                        break;
                    case IdleAct.Wave:
                        look = new Vector3(-4f, 0f, -9f * side);
                        break;
                    case IdleAct.Cheer:
                        turn = new Vector3(-3f, 0f, 5f * Mathf.Sin(age * 8f));
                        look = new Vector3(-12f + 6f * Mathf.Sin(age * 16f), 0f, 8f * Mathf.Sin(age * 8f));
                        high = -0.045f * (0.5f + 0.5f * Mathf.Cos(age * 16f));
                        ease = 30f;
                        break;
                    case IdleAct.Swat:
                        look = new Vector3(-14f, 0f, 0f);
                        turn = new Vector3(-4f, 10f * side * Mathf.Sin(age * 7f), 0f);
                        break;
                }
            }
            if (nibble > 0f)
            {
                look += new Vector3(12f + 4f * Mathf.Sin(Time.time * 13f), 6f, 0f) * nibble;
            }
            look += DrinkingHead;
            turn.x -= 5f * drinking.Back;
            float k = 1f - Mathf.Exp(-(isStill ? ease : 24f) * dt);
            actLook = Vector3.Lerp(actLook, look, k);
            actTurn = Vector3.Lerp(actTurn, turn, k);
            actRise = Mathf.Lerp(actRise, high, k);
        }

        BodyKey OnSeat => new BodyKey { HipHeight = motion.SeatHeight, HipBack = motion.FourHipBack, Pitch = motion.SeatPitch, Bend = 20f, Extra = 0.02f };

        /// <summary>Not for walking on: it carries or throws something, or it is up on two feet, sitting or scratching.</summary>
        bool IsHandBusy(int hand) => isRising || ape.CarriesHeavy || IsDrinking || IsClipHolding || isActing && (act == IdleAct.Sit || act == IdleAct.ScratchSide && hand == actHand)
            || hand == 1 && (ape.Carried != null || inHand != null || Time.time - throwAt < ThrowTime);

        /// <summary>A place on the head, whichever way it is turned: to the right, up, and out of the face.</summary>
        Vector3 OnHead(float x, float y, float z) => head.T.position + model.rotation * head.Now * new Vector3(x, y, z);

        /// <summary>The free hands on the ground. False when this act has nothing for this one, which then just hangs.</summary>
        bool PoseActHand(int hand, float k, float t)
        {
            float side = SideOf(hand), age = actAge;
            if (!isActing)
            {
                return false;
            }
            k *= act == IdleAct.Sit ? 1f : Ease(-0.1f, 0.4f, age);        // the arm starts slowly; before it sits down the hands have to be off the ground
            if (IsOnTwoFeet(act) && age > motion.RiseSeconds + actSeconds - LowerArms)
            {
                return false;       // down beside the body first, then the body follows
            }
            switch (act)
            {
                case IdleAct.Scratch when hand == 1 && isScratching:
                    ArmTo(1, head.T.position + model.rotation * new Vector3(0.13f, 0.17f + Mathf.Sin(t * 22f) * 0.025f, -0.02f), k * 0.8f, new Vector3(1f, -0.2f, 0.1f));
                    return true;
                case IdleAct.LookOut when hand == 1:
                    isOpen[1] = true;
                    ArmTo(1, OnHead(0.13f, 0.215f, 0.17f), k * 0.7f, new Vector3(1f, 0.1f, 0.2f));
                    return true;
                case IdleAct.Stretch:
                    isOpen[hand] = true;
                    ArmTo(hand, OnShoulder(hand, new Vector3(0.20f + 0.05f * Mathf.Sin(age * 3f), 0.62f, -0.08f)), k * 0.45f, new Vector3(side, -0.2f, -0.4f));
                    return true;
                case IdleAct.Sit:
                    bool rubs = hand == actHand && Mathf.Repeat(age, 5f) < 2.6f;
                    var place = rubs ? Local(side * 0.07f + 0.05f * Mathf.Cos(age * 9f), 0.60f + 0.05f * Mathf.Sin(age * 9f), 0.30f) : Lower(Hands + hand).T.position + Vector3.up * 0.07f;
                    ArmTo(hand, place, k * 0.5f, new Vector3(side, -0.4f, -0.3f));
                    return true;
                case IdleAct.ScratchSide when hand == actHand:
                    ArmTo(hand, Local(side * 0.27f, 0.62f + 0.05f * Mathf.Sin(age * 24f), 0.14f), k * 0.7f, new Vector3(side, -0.3f, -0.2f));
                    return true;
                case IdleAct.Wave when hand == actHand:
                    isOpen[hand] = true;
                    ArmTo(hand, OnShoulder(hand, new Vector3(0.28f + 0.15f * Mathf.Sin(age * 11f), 0.52f, 0.14f)), k * 0.8f, new Vector3(side, -0.8f, -0.2f));
                    return true;
                case IdleAct.Cheer:
                    isOpen[hand] = true;
                    ArmTo(hand, OnShoulder(hand, new Vector3(0.26f, 0.50f + 0.14f * Mathf.Sin(age * 16f + hand * 1.2f), 0.08f)), k * 0.8f, new Vector3(side, -0.6f, -0.3f));
                    return true;
                case IdleAct.Swat when hand == actHand:
                    isOpen[hand] = true;
                    var shoulder = upperArm[hand].T.position;
                    var towards = interest != null ? (interest.position - shoulder).normalized : Vector3.up;
                    towards = (towards + Vector3.up * 0.5f + Quaternion.Euler(0f, ape.Facing, 0f) * new Vector3(0.55f * Mathf.Sin(age * 13f), 0f, 0.3f)).normalized;
                    ArmTo(hand, shoulder + towards * 0.62f, k * 0.9f, new Vector3(side, -0.6f, -0.3f));
                    return true;
                default:
                    return false;
            }
        }

        // ------------------------------------------------------------------ looking
        /// <summary>
        /// The head follows somebody near by while the player lets the camera rest. Turning the camera takes it back at once: then
        /// it looks where the player looks.
        /// </summary>
        Vector3 Watch(Vector3 look, float dt)
        {
            float t = Time.time;
            var aim = ape.AimForward;
            if (Vector3.Angle(aim, lastAim) > 25f * dt)
            {
                aimedAt = t;
            }
            lastAim = aim;
            if (t >= lookAroundAt)
            {
                lookAroundAt = t + LookEvery;
                LookAround(t);
            }
            float speed = groundSpeed.magnitude;
            bool isFree = interest != null && t - aimedAt > motion.AimSeconds && speed < motion.BoundFromSpeed && (ape.Carried == null || !ape.Carried.IsBlower) && !ape.IsPhotographing
                && act != IdleAct.LookOut && act != IdleAct.Stretch && act != IdleAct.Sniff && act != IdleAct.Shake;
            var wish = watchNow;
            if (interest != null)
            {
                var to = Quaternion.Inverse(Quaternion.Euler(0f, ape.Facing, 0f)) * (interest.position + Vector3.up * interestHeight - head.T.position);
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                isFree &= Mathf.Abs(yaw) < motion.WatchAngle;
                if (isFree)
                {
                    wish = new Vector3(Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -40f, 35f), Mathf.Clamp(yaw, -75f, 75f), 0f);
                }
            }
            if (watching <= 0f)
            {
                watchNow = wish;
            }
            watchNow = Vector3.Lerp(watchNow, wish, 1f - Mathf.Exp(-7f * dt));
            watching = Mathf.MoveTowards(watching, isFree ? 1f : 0f, dt * 2.5f);
            return Vector3.Lerp(look, watchNow, Mathf.SmoothStep(0f, 1f, watching) * (isMoving ? 0.6f : 1f));
        }

        /// <summary>Picks somebody to look at for a while, and notices what is worth a reaction.</summary>
        void LookAround(float t)
        {
            if (game == null)
            {
                return;     // nobody is around on the first screen
            }
            var here = transform.position;
            Transform best = null;
            float score = 0f, height = 0f;
            foreach (var person in game.Level.People)
            {
                float far = Consider(person.transform, motion.WatchRange.x, 1f, 1.5f, ref best, ref score, ref height);
                if (far > 1.4f * motion.WatchRange.x)
                {
                    continue;
                }
                if (person.Tumbling)
                {
                    if (person != fallen)
                    {
                        fallen = person;
                        Wish(IdleAct.Cheer);
                        Stare(person.transform, 0.3f, t);
                        return;
                    }
                }
                else if (person == fallen)
                {
                    fallen = null;
                }
                else if (far < motion.GreetRange && MayGreet(person.transform, t))
                {
                    Greet(person.transform, 1.5f, t);
                    return;
                }
            }
            var everyone = game.Everyone;
            for (int i = 0; i < everyone.Count; i++)      // foreach would make garbage here
            {
                var other = everyone[i];
                if (ReferenceEquals(other, ape))
                {
                    continue;
                }
                float far = Consider(other.transform, 1.5f * motion.WatchRange.x, 1.5f, 0.8f, ref best, ref score, ref height);
                if (far < 1.5f * motion.GreetRange && MayGreet(other.transform, t))
                {
                    Greet(other.transform, 0.8f, t);
                    return;
                }
            }
            var gulls = game.Life.Gulls;
            for (int i = 0; i < gulls.Count; i++)
            {
                var gull = gulls[i];
                float far = Consider(gull.transform, motion.WatchRange.y, 1.2f, 0f, ref best, ref score, ref height);
                if (far < motion.SwatRange && (gull.Now == Gull.Mode.Burst || gull.Now == Gull.Mode.Swoop) && t - swattedAt > GreetAgain && waitedFor > 0.2f)
                {
                    swattedAt = t;
                    Wish(IdleAct.Swat);
                    Stare(gull.transform, 0f, t);
                    return;
                }
            }
            foreach (var prop in game.Level.Props)
            {
                if (!prop.Definition.Food || prop.Held)
                {
                    continue;
                }
                float far = Consider(prop.transform, motion.FoodRange, 2f, 0f, ref best, ref score, ref height);
                if (far < motion.FoodRange && lastAct != IdleAct.Sniff && act == IdleAct.None && waitedFor > 1.2f && IsInFront(prop.transform.position))
                {
                    Wish(IdleAct.Sniff);
                }
            }
            if (t < boredAt && interest != null && (interest.position - here).sqrMagnitude < 400f)
            {
                return;
            }
            // it looks at the same one only for a while, then away for a moment
            bool isSame = best == interest;
            interest = isSame && best != null && t < boredAt + 2f ? null : best;
            interestHeight = height;
            boredAt = t + (interest == null ? 1.5f : 2f + 2.5f * (float)whims.NextDouble());
        }

        /// <summary>Distance to one candidate, who becomes the best when it is nearer, weighed by how interesting it is.</summary>
        float Consider(Transform one, float range, float interesting, float up, ref Transform best, ref float score, ref float height)
        {
            float far = (one.position - transform.position).magnitude, value = interesting * (1f - far / range);
            if (value > score)
            {
                score = value;
                best = one;
                height = up;
            }
            return far;
        }

        bool MayGreet(Transform one, float t) => !isTold && act == IdleAct.None && waitedFor > 0.6f && t - greetedAt > (one == greeted ? GreetAgain : GreetNext) && IsInFront(one.position);

        void Greet(Transform one, float up, float t)
        {
            greeted = one;
            greetedAt = t;
            Wish(IdleAct.Wave);
            Stare(one, up, t);
        }

        /// <summary>Whom the orangutan of the other player waves at is not told: whoever is nearest on the side of that arm, and it looks there.</summary>
        void FindGreeted()
        {
            if (game == null)
            {
                return;
            }
            Transform best = null;
            float score = 0f, height = 0f, range = GreetedWithin * motion.GreetRange;
            foreach (var person in game.Level.People)
            {
                if (IsInFront(person.transform.position) && HandTowards(person.transform) == toldHand)
                {
                    Consider(person.transform, range, 1f, 1.5f, ref best, ref score, ref height);
                }
            }
            var everyone = game.Everyone;
            for (int i = 0; i < everyone.Count; i++)
            {
                var other = everyone[i];
                if (!ReferenceEquals(other, ape) && IsInFront(other.transform.position) && HandTowards(other.transform) == toldHand)
                {
                    Consider(other.transform, range, 1f, 0.8f, ref best, ref score, ref height);
                }
            }
            if (best != null)
            {
                Stare(best, height, Time.time);
            }
        }

        void Stare(Transform one, float up, float t)
        {
            interest = one;
            interestHeight = up;
            boredAt = t + 4f;
        }

        bool IsInFront(Vector3 place) => Vector3.Angle(Vector3.ProjectOnPlane(place - transform.position, Vector3.up), Quaternion.Euler(0f, ape.Facing, 0f) * Vector3.forward) < 65f;

        // ------------------------------------------------------------------ landing
        /// <summary>No two landings are the same: it leans to one side as it catches itself.</summary>
        void VaryLanding()
        {
            landedAt = Time.time;
            landSide = (whims.Next(2) == 0 ? -1f : 1f) * (0.5f + 0.5f * (float)whims.NextDouble());
        }

        /// <summary>Roll and turn of the body after a landing, degrees. Starts and ends at nothing.</summary>
        Vector3 LandingTurn(float run)
        {
            float age = (Time.time - landedAt) / 0.5f;
            if (age >= 1f)
            {
                return Vector3.zero;
            }
            float wave = Mathf.Sin(Mathf.PI * age) * (1f - age) * 1.7f * landSide * (1f - 0.6f * run);
            return new Vector3(0f, motion.LandTwist.y * wave, motion.LandTwist.x * wave);
        }

        // ------------------------------------------------------------------ in the air
        void ChooseLeap(ApeState from)
        {
            flipFor = -1f;
            leapShow = 0f;
            var v = ape.Velocity;
            bool isFlung = from == ApeState.Swing || from == ApeState.Cart;
            leapStyle = LongLeap;
            if (ExternalLeap >= 0)
            {
                leapStyle = ExternalLeap;
            }
            else if (isFlung && ape.Target == null && !ape.CartTargeted && ape.Carried == null && v.y > motion.FlipFromSpeed && AirSeconds(v.y) > 2f * motion.FlipSeconds && whims.NextDouble() < motion.FlipChance)
            {
                leapStyle = Somersault;
            }
            else if (from != ApeState.Climb && from != ApeState.Mantle && from != ApeState.Vault && v.y > 1f && whims.NextDouble() < motion.LeapVariety)      // off a wall it reaches for the next one
            {
                leapStyle = whims.Next(2) == 0 ? TuckedLeap : StarLeap;
            }
            if (leapStyle == Somersault)
            {
                flipFor = 0f;
            }
        }

        /// <summary>Seconds until it is back on the ground if nothing gets in the way.</summary>
        float AirSeconds(float up)
        {
            float gravity = ape.Tuning.Gravity, high = Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 30f, Layers.World, QueryTriggerInteraction.Ignore) ? hit.distance - 0.3f : 30f;
            return (up + Mathf.Sqrt(up * up + 2f * gravity * Mathf.Max(0f, high))) / gravity;
        }

        /// <summary>With a hold in reach it stretches out for it, so the player sees that. Only without one it plays about.</summary>
        void UpdateLeap(float dt)
        {
            bool isFree = flipFor >= 0f || ape.Target == null && !ape.CartTargeted && ape.Carried == null;
            leapShow = Mathf.MoveTowards(leapShow, isFree && leapStyle != LongLeap ? 1f : 0f, dt * 6f);
            if (flipFor >= 0f && (flipFor += dt) > motion.FlipSeconds)
            {
                flipFor = -1f;
                leapStyle = LongLeap;       // out of the roll it stretches again
            }
        }

        /// <summary>Degrees of the somersault, 0 when there is none.</summary>
        float FlipAngle => flipFor < 0f ? 0f : 360f * Mathf.SmoothStep(0f, 1f, flipFor / motion.FlipSeconds);

        /// <summary>Changes the arms and legs of the usual leap into those of the variant.</summary>
        void ShapeLeap(int i, float side, ref Vector3 hand, ref Vector3 upper, ref Vector3 lower)
        {
            if (leapShow <= 0f)
            {
                return;
            }
            float show = Mathf.SmoothStep(0f, 1f, leapShow);
            bool isStar = leapStyle == StarLeap;
            hand = Vector3.Lerp(hand, isStar ? OnShoulder(i, new Vector3(0.52f, 0.36f, 0.06f)) : Local(side * 0.27f, 0.50f, 0.50f), show);
            upper = Vector3.Lerp(upper, isStar ? new Vector3(-14f, 0f, side * 46f) : new Vector3(-126f, 0f, side * 12f), show);
            lower = Vector3.Lerp(lower, isStar ? new Vector3(-4f, 0f, side * 34f) : new Vector3(-6f, 0f, side * 6f), show);
        }

        // ------------------------------------------------------------------ hanging
        /// <summary>
        /// Hangs still for a while: the legs dangle one after the other, it looks about, and the free hand scratches its belly
        /// now and then. Returns how much, 0 to 1.
        /// </summary>
        float Dangle(float speed, float top, float dt)
        {
            bool isIdle = ape.StateTime > motion.DangleAfterSeconds && speed < 1.2f && top < 0.1f && ape.Target == null;
            dangling = Mathf.MoveTowards(dangling, isIdle ? 1f : 0f, dt * (isIdle ? 1f : 4f));
            return Mathf.SmoothStep(0f, 1f, dangling);
        }

        static float DangleLeg(int i, float t) => 13f * Mathf.Sin(t * 2.6f + i * Mathf.PI) + 5f * Mathf.Sin(t * 1.1f);

        static bool ScratchesHanging(float t) => Mathf.Repeat(t, 6f) < 2.2f;
    }
}
