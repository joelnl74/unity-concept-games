using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// A camera in hand: the key that throws other things raises it and then takes the picture. The driver of the cart has no
    /// more keys than that and Drop; on foot, on a hold and as a passenger there is one to raise and lower it, and one for a selfie.
    /// </summary>
    public partial class OrangutanController
    {
        private bool isCameraUp, isCameraTurned;

        public OrangutanPose Pose => pose;

        /// <summary>It carries one that works. A broken one is thrown like anything else.</summary>
        public bool HoldsCamera => Carried != null && Carried.IsCamera && game.Photos != null && (Carried.Belonging == null || !Carried.Belonging.Broken);

        /// <summary>It looks through the camera. Ends in the same moment as the camera leaves its hand.</summary>
        public bool IsPhotographing => isCameraUp && HoldsCamera && State != ApeState.Flop;

        /// <summary>It holds the camera out and looks into it. AimForward goes from the face to the glass then.</summary>
        public bool IsSelfie => isCameraTurned && IsPhotographing;

        /// <summary>At the wheel, where the feet and both shoulder buttons of a controller are busy.</summary>
        public bool IsDriver => State == ApeState.Cart && !RidesAlong;

        public void RaiseCamera(bool isTurned = false)
        {
            if (!HoldsCamera || State == ApeState.Flop || IsLocal && !game.Photos.Raise())
            {
                return;
            }
            isCameraUp = true;
            isCameraTurned = isTurned;
        }

        /// <summary>False when it was not up.</summary>
        public bool LowerCamera()
        {
            if (!isCameraUp)
            {
                return false;
            }
            isCameraUp = isCameraTurned = false;
            if (IsLocal)
            {
                game.Photos.Lower();
            }
            return true;
        }

        private bool IsLocal => game.Ape == this && game.Photos != null;

        /// <summary>Takes what is meant for the camera out of this frame. Anything else that needs the hands lowers it and still happens.</summary>
        private void ReadCamera(ref InputFrame now, ref ButtonInput use)
        {
            if (!HoldsCamera || isCameraUp && !IsPhotographing)
            {
                LowerCamera();
                if (!HoldsCamera)
                {
                    return;
                }
            }
            bool isAimPressed = now.Aim && !IsDriver, isTurnPressed = now.TurnCamera && !IsDriver, isUsePressed = use.Pressed;
            use = default;
            if (!isCameraUp)
            {
                if (isAimPressed || isUsePressed || isTurnPressed)
                {
                    RaiseCamera(isTurnPressed);
                }
                return;
            }
            if (isAimPressed || now.Drop)
            {
                now.Drop = false;
                LowerCamera();
                return;
            }
            if (now.Traverse.Pressed || now.Interact || now.CallCart)
            {
                LowerCamera();
                return;
            }
            if (isTurnPressed)
            {
                isCameraTurned = !isCameraTurned;
            }
            if (isUsePressed)
            {
                game.Photos.Shoot();
            }
            Vector3 ahead = Vector3.ProjectOnPlane(isCameraTurned ? -AimForward : AimForward, Vector3.up).normalized;
            float share = State == ApeState.Ground ? game.Photos.Config.WalkShare : 1f;
            MoveInput = (ahead * now.Move.y + Vector3.Cross(Vector3.up, ahead) * now.Move.x) * share;
        }
    }
}
