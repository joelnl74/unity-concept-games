using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Lying in a beach chair with a can: one hand behind the head, one knee up, now and then a few gulps, a toast to the player or
    /// a scratch. It takes the place of every other pose for as long as it lies there. Numbers are in LoungePoseConfig.
    /// </summary>
    public partial class OrangutanPose
    {
        BeachChair lounger;
        float loungedFor, sipping;              // s; 0 can on the arm of the chair, 1 at the mouth
        Vector3 loungeLook;

        /// <summary>It lies in a beach chair.</summary>
        public bool IsLounging => lounger != null;
        /// <summary>0 the can is somewhere else, 1 it is at the mouth.</summary>
        public float Sipping => sipping;
        /// <summary>Between the lips, where a can is drunk from. World space.</summary>
        public Vector3 Mouth => OnHead(0f, lounger.Pose.Lips.x, lounger.Pose.Lips.y);

        /// <summary>Lies down in this chair at once, or with null leaves it.</summary>
        public void LieIn(BeachChair chair)
        {
            lounger = chair;
            loungedFor = 0f;
            isBodyNew = true;
        }

        bool DrawLounge(float dt)
        {
            if (lounger == null || !HasLimbEnds || !hasSpine)
            {
                return false;
            }
            var how = lounger.Pose;
            float k = loungedFor <= 0f ? 1f : 1f - Mathf.Exp(-16f * dt);
            loungedFor += dt;
            float whole = how.SecondsOf(act);
            if (act != IdleAct.None && (actAge += dt) >= whole)
            {
                EndAct(isFirst: false);
            }

            // how much of everything there is right now
            float age = act == IdleAct.None ? 0f : actAge, show = act == IdleAct.None ? 0f : Ease(0f, 0.6f, age) * (1f - Ease(whole - 0.6f, whole, age));
            float toast = act == IdleAct.Cheer ? show : 0f, scratch = act == IdleAct.ScratchSide ? show : 0f, wave = act == IdleAct.Wave ? show : 0f;
            float drunk = how.LiftSeconds + how.Gulps * how.GulpSeconds, down = drunk + how.LowerSeconds, gulp = 0f, tilt = 0f, sighs = 0f;
            sipping = 0f;
            if (act == IdleAct.Drink)
            {
                sipping = Ease(0f, how.LiftSeconds, age) * (1f - Ease(drunk, down, age));
                gulp = age > how.LiftSeconds && age < drunk ? 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * (age - how.LiftSeconds) / how.GulpSeconds) : 0f;
                tilt = Ease(0.7f * how.LiftSeconds, drunk, age) * (1f - Ease(drunk, drunk + 0.4f * how.LowerSeconds, age));
                sighs = Mathf.Sin(Mathf.PI * Mathf.Clamp01((age - down + 0.3f) / (how.SighSeconds + 0.2f)));
            }

            // the body on the cloth
            var seat = lounger.Crease.rotation;
            float breath = Mathf.Sin(2f * Mathf.PI * Time.time / how.BreathSeconds);
            visual.localScale = Vector3.one;
            visual.rotation = seat * Quaternion.Euler(how.BackDegrees - 90f, 0f, 0f);
            visual.position = InChair(new Vector3(0f, how.Hips.x, how.Hips.y)) + visual.up * (Pivot - HipAboveFeet);
            Spine(Quaternion.Euler(-0.3f * how.Bend, 0f, 0f), Quaternion.Euler(0.7f * how.Bend + how.Breath * breath - how.Sigh * sighs, 0f, 0f), 0.02f, 1f);

            // it looks at what it is interested in as far as a neck goes that lies on a chair
            var to = Quaternion.Inverse(visual.rotation) * ape.AimForward;
            float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -how.MostTurn, how.MostTurn);
            float pitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, 0f, how.HeadForward);
            var look = new Vector3(pitch - how.HeadBack * tilt - 3f * gulp * sipping - 7f * sighs, Mathf.Lerp(yaw, how.HeadAside, sipping), how.HeadTilt * (1f - sipping) + 6f * sighs);
            look += new Vector3(8f, -10f, 0f) * scratch;
            loungeLook = Vector3.Lerp(loungeLook, look, loungedFor <= dt ? 1f : 1f - Mathf.Exp(-9f * dt));
            SetQ(head, Quaternion.Euler(loungeLook), 1f);

            HoldCan(how, sipping, tilt, toast, k);
            FreeHand(how, scratch, wave, age, k);

            // one leg stretched out, the foot sways to a song only it can hear; the other knee is up
            float sway = how.FootSway * Mathf.Sin(1.7f * Time.time) * (1f - sipping);
            Bend(Hands, model.InverseTransformPoint(InChair(how.LeftAnkle)), ModelWay(seat * new Vector3(-0.35f, 1f, 0f)), k, 1f);
            turnNow[Hands] = Quaternion.Slerp(turnNow[Hands], SinceRest(Hands, seat * Quaternion.Euler(-90f + how.LeftToes.x, 0f, 0f) * Quaternion.Euler(0f, -how.LeftToes.y - sway, 0f)), k);
            isAimed[Hands] = true;
            AimFoot(1, InChair(how.RightFoot), seat * Vector3.up, seat * new Vector3(0.22f, 0f, 1f), 0f, k, ModelWay(seat * new Vector3(0.12f, 1f, 0.3f)));
            DrawEnds(dt);
            isOnGround = false;
            return true;
        }

        Vector3 InChair(Vector3 place) => lounger.Crease.TransformPoint(place);

        Vector3 ModelWay(Vector3 world) => Quaternion.Inverse(model.rotation) * world;

        /// <summary>From the arm of the chair to the mouth and back. What it holds hangs on CarryHand, its lid upwards.</summary>
        void HoldCan(LoungePoseConfig how, float sip, float tilt, float toast, float k)
        {
            const int hand = 1;
            var seat = lounger.Crease.rotation;
            var face = model.rotation * head.Now;
            var rest = InChair(how.CanRests);
            var restTurn = seat * Quaternion.Euler(how.CanLean.x, how.CanLean.y, -how.CanLean.z);
            rest = Vector3.Lerp(rest, InChair(how.CanRaised), toast);
            restTurn = Quaternion.Slerp(restTurn, seat * Quaternion.Euler(10f, how.CanLean.y, -6f), toast);
            // the lid meets the lips, the bottom points away from the face
            float tipped = Mathf.Lerp(how.CanTilt.x, how.CanTilt.y, tilt);
            var up = face * Quaternion.Euler(-90f - tipped, 0f, 0f) * Vector3.up;
            var sipTurn = Quaternion.LookRotation(face * Vector3.left, up);      // its front to the side the face is seen from
            float rimAhead = how.LidRadius * Mathf.Max(0f, Mathf.Sin(tipped * Mathf.Deg2Rad));      // so that the rim touches the lips and is not in them
            var atMouth = OnHead(0f, how.LidAtMouth.x, how.LidAtMouth.y + rimAhead) - up * how.GripToLid;
            // on the way it swings out in front of the chest, not through it
            var place = Vector3.Lerp(rest, atMouth, sip) + seat * new Vector3(0.10f, 0.02f, 0.12f) * Mathf.Sin(Mathf.PI * sip);
            var turn = Quaternion.Slerp(restTurn, sipTurn, Mathf.SmoothStep(0f, 1f, sip * sip));
            var bend = Vector3.Lerp(how.Elbow, new Vector3(1f, -0.5f, 0.1f), sip);
            CarryHand.SetPositionAndRotation(place, turn);
            AimHand(hand, place - turn * Vector3.forward * how.HandBehind, turn * Vector3.back, turn * Vector3.up, HandUse.Grip, k, ModelWay(seat * bend));
        }

        /// <summary>Behind the head, on the belly, or up in the air.</summary>
        void FreeHand(LoungePoseConfig how, float scratch, float wave, float age, float k)
        {
            const int hand = 0;
            var seat = lounger.Crease.rotation;
            var face = model.rotation * head.Now;
            var place = OnHead(how.BehindHead.x, how.BehindHead.y, how.BehindHead.z);
            Vector3 out1 = face * Vector3.back, fingers = face * new Vector3(1f, 0.35f, 0f), elbow = how.FreeElbow;
            if (scratch > 0f)
            {
                var belly = Local(how.OnBelly.x, how.OnBelly.y + 0.045f * Mathf.Sin(age * 15f), how.OnBelly.z);
                place = Around(place, belly, scratch);
                out1 = Vector3.Slerp(out1, model.forward, scratch);
                fingers = Vector3.Slerp(fingers, model.rotation * new Vector3(1f, -0.4f, 0f), scratch);
                elbow = Vector3.Lerp(elbow, new Vector3(-1f, -0.2f, 0.1f), scratch);
            }
            if (wave > 0f)
            {
                place = Around(place, InChair(how.WaveAt + Vector3.right * (0.10f * Mathf.Sin(age * 10f))), wave);
                out1 = Vector3.Slerp(out1, seat * Vector3.back, wave);
                fingers = Vector3.Slerp(fingers, seat * new Vector3(0.45f * Mathf.Sin(age * 10f), 1f, 0f), wave);
            }
            AimHand(hand, place, out1, fingers, HandUse.Palm, k, ModelWay(seat * elbow));
        }

        /// <summary>From behind the head to the front, round the side of it.</summary>
        Vector3 Around(Vector3 from, Vector3 to, float share) => Vector3.Lerp(from, to, share) + visual.right * (-0.38f * Mathf.Sin(Mathf.PI * share));
    }
}
