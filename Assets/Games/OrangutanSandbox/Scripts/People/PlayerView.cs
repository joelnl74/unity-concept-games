using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What a player's camera shows: from where, which way and how wide.</summary>
    public readonly struct PlayerView
    {
        private const float Nearest = 0.1f;

        public readonly Vector3 Eye;
        public readonly Quaternion Turn;
        /// <summary>From top to bottom, degrees.</summary>
        public readonly float FieldOfView;
        /// <summary>Width by height.</summary>
        public readonly float Aspect;

        public PlayerView(Vector3 eye, Quaternion turn, float fieldOfView, float aspect)
        {
            Eye = eye;
            Turn = turn;
            FieldOfView = fieldOfView;
            Aspect = aspect;
        }

        public static PlayerView Of(Camera camera)
        {
            return new PlayerView(camera.transform.position, camera.transform.rotation, camera.fieldOfView, camera.aspect);
        }

        /// <summary>The six sides of the picture, up to this far away.</summary>
        public void Frame(Plane[] sides, float farthest)
        {
            // a camera looks along its negative z
            Matrix4x4 toCamera = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(Eye, Turn, Vector3.one).inverse;
            GeometryUtility.CalculateFrustumPlanes(Matrix4x4.Perspective(FieldOfView, Aspect, Nearest, farthest) * toCamera, sides);
        }
    }
}
