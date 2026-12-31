using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Taking pictures.</summary>
    public partial class SandboxGame
    {
        [Header("Photos")]
        [OptionalReference("Without it a camera is only something to throw, as in the comparison scene.")]
        [SerializeField] Viewfinder photos;

        public Viewfinder Photos => photos;

        /// <summary>One step back: lowers the camera. False when there is a menu to open instead, also because the controller is gone.</summary>
        private bool PutCameraAway()
        {
            bool wasUp = ape.LowerCamera();
            return wasUp && (localPlayer == null || localPlayer.PauseReason == null);
        }
    }
}
