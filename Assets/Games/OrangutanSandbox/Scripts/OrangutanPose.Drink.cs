using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Drinks a can: up on two feet, the can to the lips, head back, a few gulps, a happy burp, and the empty can is crushed. The steps are
    /// in the Drink Config of the can. Drink starts it and walking off ends it. It needs no player, no prop and no town: HoldInHand
    /// gives the orangutan of the first screen a can.
    ///
    /// Another way to sit or lie calls BringToLips with the place where that pose keeps the can, and adds DrinkingHead to the head.
    /// </summary>
    public partial class OrangutanPose
    {
        const float LongestThirst = 1.5f;       // s that it waits to stand still before the wish is forgotten
        const float LateSound = 0.4f;           // s; what is longer ago than this is not heard any more
        const float TakeSeconds = 0.3f, MoveOverSeconds = 0.25f;     // until the hand is firmly on a can it took, and from one way to carry it to another
        const float WayRound = 0.07f;           // m that the can keeps clear of the chin on its way

        DrinkCan inHand, drink, thirstFor;
        DrinkShape drinking, brokenOff;         // now, and the moment in which it was broken off
        DrinkCan lowered;                       // on its way back from the mouth after that
        float brokenAt = -10f;
        DrinkCan carriedCan;                    // and since when, in which state, where (seen from the orangutan) and how far from where it should be
        ApeState carriedIn;
        Vector3 carryPlace, carryOffset;
        float carriedSince, carryChangedAt = -10f;
        float drinkAge, thirstAt, toldDrink = -1f;

        /// <summary>From the first move of the hand until the empty can is crushed.</summary>
        public bool IsDrinking => drink != null;
        /// <summary>Seconds since it started.</summary>
        public float DrinkAge => drink != null ? drinkAge : 0f;
        /// <summary>How hand, can and head are right now.</summary>
        public DrinkShape Drinking => drinking;
        /// <summary>What it could drink from: held by itself, or the prop it carries.</summary>
        public DrinkCan DrinkInHand => inHand != null ? inHand : ape?.Carried != null ? ape.Carried.Drink : null;

        /// <summary>Puts a can that is no prop in its right hand, for good. Null takes it away.</summary>
        public void HoldInHand(DrinkCan can)
        {
            inHand = can;
            if (can == null)
            {
                return;
            }
            can.transform.SetParent(carryHand, false);
            can.transform.localRotation = Quaternion.identity;
            can.transform.localPosition = -can.Middle;
        }

        /// <summary>
        /// Drinks what it has in hand: at once, or as soon as it stands still. False when there is nothing in it. While it does, Act is
        /// IdleAct.Drink.
        /// </summary>
        public bool Drink()
        {
            var can = DrinkInHand;
            if (can == null || can.IsEmpty || drink != null)
            {
                return false;
            }
            thirstFor = can;
            thirstAt = Time.time;
            if (StandsStill && lowered == null)      // not while the can is still on its way down from the last time
            {
                BeginDrink();
            }
            return true;
        }

        bool StandsStill => ape.State == ApeState.Ground && !isMoving && ape.MoveInput.sqrMagnitude < 0.01f;

        void BeginDrink()
        {
            drink = thirstFor;
            thirstFor = null;
            drinkAge = 0f;
            drinksByClip = WantsDrinkClip;
        }

        /// <summary>Breaks off. What was not drunk stays in the can. It drinks no more from now on, but can, arm and head take a moment to come back.</summary>
        public void StopDrinking()
        {
            if (drink != null)
            {
                lowered = drink;
                brokenOff = drinking;
                brokenAt = Time.time;
            }
            drink = thirstFor = null;
        }

        /// <summary>Where can, arm and head are after it was broken off.</summary>
        void LowerCan()
        {
            if (drink != null || lowered == null)
            {
                return;
            }
            // nearly even all the way: eased in and out it would be fastest just when the body is too
            float gone = Mathf.InverseLerp(0f, lowered.Config.BreakOffSeconds, Time.time - brokenAt);
            float share = 1f - Mathf.Lerp(gone, Mathf.SmoothStep(0f, 1f, gone), 0.3f);
            drinking = brokenOff.Left(share);
            if (share <= 0f)
            {
                drinking = default;
                lowered = null;
            }
        }

        /// <summary>This one is up in front of the face now, not where things are carried.</summary>
        public bool HoldsUp(DrinkCan can) => can != null && can == Sipped && drinking.Lift > 0.2f;

        /// <summary>
        /// How firmly the arm goes along with the can, 0 to 1. Once taken the hand stays on it whatever the body does: the pose of a leap
        /// pulls the free arm back in every frame, and a can that small shows it.
        /// </summary>
        float GripOnCan => Ease(0f, TakeSeconds, Time.time - carriedSince);

        /// <summary>
        /// On its feet, in the air, on a hold and on a wall a can is carried at different places. When that changes it moves over instead
        /// of being somewhere else in the next frame. Seen from where the orangutan is, so it never trails behind.
        /// </summary>
        void BlendCarrying(ref Vector3 at)
        {
            var facing = Quaternion.Euler(0f, ape.Facing, 0f);
            var origin = ape.transform.position;
            var place = Quaternion.Inverse(facing) * (at - origin);
            if (carriedCan != DrinkInHand)
            {
                carriedCan = DrinkInHand;
                carriedSince = Time.time;
                carryOffset = Vector3.zero;
            }
            else if (carriedIn != ape.State)
            {
                carryOffset = carryPlace - place;
                carryChangedAt = Time.time;
            }
            carriedIn = ape.State;
            carryPlace = place + carryOffset * (1f - Ease(0f, MoveOverSeconds, Time.time - carryChangedAt));
            at = origin + facing * carryPlace;
        }

        /// <summary>The can that is at the mouth or on its way there or back.</summary>
        DrinkCan Sipped => drink != null ? drink : lowered;

        /// <summary>Once per frame, before anything is drawn.</summary>
        void UpdateDrink(float dt)
        {
            if (DrinkInHand == null)
            {
                carriedCan = null;
            }
            RunDrink(dt);
            LowerCan();
        }

        void RunDrink(float dt)
        {
            var can = DrinkInHand;
            if (isTold)
            {
                FollowDrink(can);
                return;
            }
            bool isStill = StandsStill || MayWalkAndDrink;
            if (thirstFor != null)
            {
                if (can != thirstFor || Time.time - thirstAt > LongestThirst)
                {
                    thirstFor = null;
                }
                else if (isStill && lowered == null)
                {
                    BeginDrink();
                }
            }
            if (drink == null)
            {
                return;
            }
            if (!isStill || can != drink || drinkAge >= SecondsOfDrink(drink, drinksByClip))
            {
                StopDrinking();
                return;
            }
            DrinkUntil(drinkAge + dt);
        }

        /// <summary>The same as in the window of its player, at the same point.</summary>
        void FollowDrink(DrinkCan can)
        {
            if (toldDrink < 0f || can == null || toldDrink >= SecondsOfDrink(can, drink != null ? drinksByClip : WantsDrinkClip))
            {
                StopDrinking();
                return;
            }
            if (drink != can)
            {
                lowered = null;
                drink = can;
                drinkAge = Mathf.Max(0f, toldDrink - LateSound);
                drinksByClip = WantsDrinkClip;
            }
            DrinkUntil(Mathf.Max(drinkAge, toldDrink));
        }

        void DrinkUntil(float age)
        {
            var steps = drink.Config;
            float before = drinkAge;
            bool Reached(float at) => before < at && age >= at;
            drinkAge = age;
            drinking = drinksByClip ? new DrinkShape { Lift = clips.Drink.AtLips(age) } : steps.At(age);
            if (Reached(WhenDrinking(ClipEvent.Open, 0, steps.OpensAt)))
            {
                Hear(steps.OpenSound, 0.7f);
                if (game != null)
                {
                    game.Fx.Break(PropBits.Drops, carryHand.position + carryHand.up * steps.Rim.y, Vector3.up * steps.FoamSpeed, steps.FoamColor);
                }
            }
            int gulps = drinksByClip ? clips.Drink.CountOf(ClipEvent.Gulp) : steps.Gulps;
            for (int i = 0; i < gulps; i++)
            {
                if (Reached(WhenDrinking(ClipEvent.Gulp, i, steps.GulpAt(i))))
                {
                    Hear(steps.GulpSound, 0.8f);
                }
            }
            if (Reached(WhenDrinking(ClipEvent.Burp, 0, steps.BurpsAt)))
            {
                Hear(steps.BurpSound, 1f);
                squashVel += steps.BurpKick;
                if (game != null)
                {
                    game.Fx.Break(PropBits.Drops, head.T.position + model.rotation * head.Now * (steps.Lips + Vector3.forward * 0.05f), Vector3.up * steps.FoamSpeed, steps.FoamColor);
                }
            }
            if (Reached(WhenDrinking(ClipEvent.Empty, 0, steps.CrushesAt)))
            {
                Hear(steps.CrushSound, 0.8f);
                if (isTold)
                {
                    drink.Show(true);
                }
                else
                {
                    drink.Empty();
                }
            }
        }

        void Hear(AudioClip clip, float volume)
        {
            if (game != null)       // the first screen is silent
            {
                game.Audio.PlayAt(clip, head.T.position, volume, 0.06f);
            }
        }

        /// <summary>To add to where the head looks, degrees.</summary>
        public Vector3 DrinkingHead
        {
            get
            {
                if (Sipped == null)
                {
                    return Vector3.zero;
                }
                var steps = Sipped.Config;
                return new Vector3(-steps.HeadBack * drinking.Back - 5f * drinking.Gulp + steps.BurpNod * drinking.Burp + 10f * drinking.Crush, 0f, 0f);
            }
        }

        /// <summary>How far aside it may look now, degrees: with the head far to the left the right arm does not reach the can at the mouth.</summary>
        float AsideWhileDrinking(float yaw) => Sipped == null ? yaw : Mathf.Lerp(yaw, Mathf.Max(yaw, -Sipped.Config.MostLeft), drinking.Lift);

        /// <summary>
        /// Takes the can from where a pose holds it to the lips and tips it. The place is the middle of the can. Whatever way the head is
        /// turned, also lying down, the rim stays at the mouth.
        /// </summary>
        void BringToLips(ref Vector3 at, ref Quaternion turn)
        {
            if (Sipped == null || Sipped != DrinkInHand || drinksByClip)       // a clip does this itself: HoldByClip
            {
                return;
            }
            var steps = Sipped.Config;
            var face = model.rotation * head.Now;
            float lift = drinking.Lift;
            at = Vector3.Lerp(at, at + face * steps.CrushAt, drinking.Crush);
            if (lift > 0f)
            {
                var tipped = face * Quaternion.Euler(-drinking.Tip, 0f, 0f);
                var there = head.T.position + face * steps.Lips - tipped * steps.Rim;
                // looking aside, the hand rests behind the face: the can first goes out in front and only then to the side, not through the cheek
                var ahead = face * Vector3.forward;
                float behind = Mathf.Max(0f, Vector3.Dot(there - at, ahead));
                at = Vector3.Lerp(at, there, lift) + ahead * ((WayRound + behind / Mathf.PI) * Mathf.Sin(Mathf.PI * lift));
                turn = Quaternion.Slerp(turn, tipped, lift);
            }
        }

        /// <summary>The middle of the palm: at the side of the can, not inside it.</summary>
        Vector3 PalmAt(DrinkCan can, int hand, Vector3 middle, Quaternion turn)
        {
            var palm = can.Config.Palm;
            return middle + turn * new Vector3(SideOf(hand) * palm.x * (1f - 0.35f * drinking.Crush), can.IsEmpty ? 0f : palm.y, palm.z);
        }

        /// <summary>A can that is no prop, in the hand of one who stands.</summary>
        void CarryInHand(float k)
        {
            isOpen[1] = false;
            var at = OnShoulder(1, motion.CarryPlace);
            var turn = Quaternion.Slerp(carryHand.rotation, Quaternion.Euler(0f, ape.Facing, 0f), k);
            BringToLips(ref at, ref turn);
            ArmTo(1, PalmAt(inHand, 1, at, turn), k * 1.5f, new Vector3(1f, -0.6f, -0.3f));
            carryHand.SetPositionAndRotation(at, turn);
            inHand.transform.localPosition = -inHand.Middle;       // a crushed one has another middle than a full one
        }
    }
}
