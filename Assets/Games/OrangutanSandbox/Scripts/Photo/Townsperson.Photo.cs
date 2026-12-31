using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// An orangutan points a camera at them. They wave, strike a pose or hide their face, for as long as they are in the picture,
    /// and try something else when it takes long. Whoever owns that camera is not amused and does what they always do.
    /// </summary>
    public partial class Townsperson
    {
        private const float LensPatience = 0.7f;        // s without the lens on them before they stop
        private const float RemarkFirst = 0.6f;         // s that another small gesture lasts at least

        private const float TurnedAway = -52f;          // degrees, behind the hand that they hold up

        private Vector3 lensAt;         // and not who holds it: the other player may leave in the middle of a pose
        private float lensSeen = -99f, lensAgain, lensPoseAt = -1f;
        private Reaction lensBefore;

        /// <summary>Whether they look into a camera right now, in every window.</summary>
        public bool IsPosing => State == TownState.React && (Reaction == Reaction.Pose || Reaction == Reaction.HideFace || Reaction == Reaction.Wave);

        private bool IsForLens => State == TownState.React && lensPoseAt == stateAt;

        /// <summary>They are in the picture. Called a few times a second, only where people think for themselves.</summary>
        internal void SeesLens(IOrangutan by, PhotoConfig photo)
        {
            lensSeen = Time.time;
            lensAt = by.Centre + Vector3.up * 0.4f;
            if (IsForLens || IsMirror || !Approachable || Time.time < lensAgain || things.Owns(by.Carried))
            {
                return;
            }
            bool isFree = State == TownState.Idle || State == TownState.Notice && pending == Reaction.None
                || State == TownState.React && TownspersonRemarks.IsRemark(Reaction) && StateTime > RemarkFirst;
            if (isFree)
            {
                PoseFor(photo);
            }
        }

        private void PoseFor(PhotoConfig photo)
        {
            TownCharacter character = remarks.Character;
            float wave = lensBefore == Reaction.Wave ? 0f : character.Wave;
            float pose = lensBefore == Reaction.Pose ? 0f : photo.PosingShare + character.Selfie;
            float hide = lensBefore == Reaction.HideFace ? 0f : photo.HidingShare + character.Clutch;
            float pick = Random.value * (wave + pose + hide);
            Reaction next = pick < wave ? Reaction.Wave : pick < wave + pose ? Reaction.Pose : Reaction.HideFace;
            lensBefore = next;
            React(next);
            lensPoseAt = stateAt;
        }

        private Vector3 ActForLens(float age, float dt)
        {
            PhotoConfig photo = game.Photos.Config;
            Vector3 to = lensAt - transform.position;
            look = Reaction == Reaction.HideFace ? transform.position + Quaternion.Euler(0f, TurnedAway, 0f) * to + Vector3.down * 0.7f : lensAt;
            TurnTo(lensAt, 280f, dt);
            if (Time.time - lensSeen > LensPatience)
            {
                lensAgain = Time.time + photo.PosePause;
                Calm(photo.PosePause);
            }
            else if (age > photo.PoseSeconds)
            {
                PoseFor(photo);
            }
            return Vector3.zero;
        }
    }
}
