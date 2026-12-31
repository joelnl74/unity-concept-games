using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Holding a camera in front of the eyes, or out at the end of the arm.</summary>
    public partial class OrangutanPose
    {
        /// <summary>The button goes down, and the rest of it for a moment too.</summary>
        public void ReactPhoto() => squashVel -= 1.5f;

        /// <summary>Where the camera is and which way its glass points. Follows the aim only as far as the arm goes.</summary>
        private void HoldCamera(ref Vector3 at, ref Quaternion turn)
        {
            PhotoConfig photo = game != null && game.Photos != null ? game.Photos.Config : null;
            if (photo == null || !ape.IsPhotographing)
            {
                return;
            }
            Vector3 way = ape.AimForward;
            if (ape.IsSelfie)
            {
                at = head.T.position + way * photo.SelfieReach + Vector3.up * photo.SelfieHeight;
                turn = Quaternion.LookRotation(head.T.position - at);
            }
            else
            {
                at = head.T.position + way * photo.HeldAhead;
                turn = Quaternion.LookRotation(way);
            }
        }
    }
}
